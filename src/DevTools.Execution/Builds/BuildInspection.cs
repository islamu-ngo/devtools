using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Execution.Journal;
using DevTools.Execution.Membership;

namespace DevTools.Execution.Builds;

/// <summary>Read the post-target observation only after exit and both pipe closures.</summary>
[SupportedOSPlatform("linux")]
internal sealed class BuildInspection(SdkBuild build, RunStore store)
{
    private readonly BuildFiles _files = new(store.Scratch);
    internal string Entry { get; private set; } = string.Empty;

    internal OutputBinding Inspect()
    {
        var bytes = BuildFiles.ReadLocal(Path.Combine(store.Scratch, SdkBuild.Evaluation));
        using JsonDocument document = Parse(bytes);
        BuildEvaluation result = document.RootElement.Deserialize(ExecutionJsonContext.Default.BuildEvaluation)
            ?? throw new InvalidDataException("Missing SDK result.");
        BuildProperties properties = result.Properties;
        CheckProperties(properties);
        JsonElement targets = result.TargetResults;
        if (targets.EnumerateObject().Count() != 1 || !targets.TryGetProperty("Build", out var target) ||
            Text(target, "Result") != "Success" || target.GetProperty("Items").GetArrayLength() != 1 ||
            Text(target.GetProperty("Items")[0], "FullPath") != properties.TargetPath)
        {
            throw new InvalidDataException("No matching Build target result.");
        }
        CheckRestore(properties);
        CheckItems(result.Items, properties.OutDir);
        Entry = _files.Resolve(properties.TargetPath);
        return new OutputBinding(_files.Resolve(properties.OutDir));
    }

    private void CheckProperties(BuildProperties observed)
    {
        if (observed.ProjectPath != $"{SdkBuild.Source}/{build.Project}" ||
            observed.SdkVersion != build.Registration.Sdk.ToString() ||
            observed.WorkingDirectory != SdkBuild.Source || observed.RestoreConfig != SdkBuild.Config ||
            observed.Configuration != "Release" || observed.OutputType != build.Registration.OutputType ||
            observed.TargetFramework != build.Root.Framework.Id ||
            observed.TargetFrameworkMoniker != build.Registration.Framework.FullName ||
            observed.RuntimeIdentifier != (build.Root.Runtime?.Id ?? "") ||
            observed.ArtifactsPath != SdkBuild.Artifacts || observed.UseArtifactsOutput != "true" ||
            observed.RestoreLockedMode != "true" ||
            Path.GetDirectoryName(observed.TargetPath) != Path.TrimEndingDirectorySeparator(observed.OutDir) ||
            !observed.TargetPath.EndsWith(".dll", StringComparison.Ordinal))
        {
            throw new InvalidDataException("Unreconciled SDK project, configuration or target.");
        }
        _files.RequireDirectory(observed.BaseIntermediateOutputPath);
        _files.RequireDirectory(observed.IntermediateOutputPath);
        _files.RequireDirectory(observed.OutDir);
        _ = _files.Read(observed.TargetPath);
        string directory = Path.GetDirectoryName(observed.ProjectPath)!;
        RequireSource(Path.GetFullPath(observed.LockFile.Length == 0 ? "packages.lock.json" : observed.LockFile, directory));
        RequireNearest(directory, "Directory.Build.props", observed.BuildProps);
        RequireNearest(directory, "Directory.Build.targets", observed.BuildTargets);
        RequireNearest(directory, "Directory.Packages.props", observed.CentralVersions);
    }

    private void RequireNearest(string directory, string name, string observed)
    {
        while (directory != "/")
        {
            string path = Path.Combine(directory, name);
            if (IsSource(path))
            {
                if (path != observed)
                {
                    throw new InvalidDataException("Wrong effective import.");
                }
                return;
            }
            directory = Path.GetDirectoryName(directory)!;
        }
        if (observed.Length != 0)
        {
            throw new InvalidDataException("Unexpected import.");
        }
    }

    private void CheckRestore(BuildProperties properties)
    {
        using JsonDocument assets = Parse(_files.Read(properties.Assets));
        JsonElement restore = assets.RootElement.GetProperty("project").GetProperty("restore");
        JsonElement configs = restore.GetProperty("configFilePaths");
        if (Text(restore, "projectPath") != properties.ProjectPath ||
            !restore.GetProperty("restoreLockProperties").GetProperty("restoreLockedMode").GetBoolean() ||
            !restore.GetProperty("frameworks").TryGetProperty(properties.TargetFramework, out _) ||
            configs.GetArrayLength() != 1 || configs[0].GetString() != SdkBuild.Config ||
            restore.GetProperty("sources").EnumerateObject().Any(source => source.Name != "/runtime/library-packs" &&
                (build.Feed is null || source.Name != SdkBuild.FeedPath)))
        {
            throw new InvalidDataException("Unapproved restore graph.");
        }
        if (build.Feed is not null)
        {
            string[] libraries = [.. assets.RootElement.GetProperty("libraries").EnumerateObject()
                .Where(item => Text(item.Value, "type") == "package").Select(item => item.Name)];
            if (Text(restore, "packagesPath").TrimEnd('/') != SdkBuild.Packages ||
                !DiscoveryProfile.Libraries.SetEquals(libraries))
            {
                throw new InvalidDataException("Unexpected discovery producer closure.");
            }
        }
    }

    private void CheckItems(BuildItems items, string output)
    {
        if (items.Compile.Length == 0 || (build.Feed is null ? items.PackageReference.Length != 0 :
            items.PackageReference.Length != 2 || !items.PackageReference.Select(item => Text(item, "Identity"))
                .Order(StringComparer.Ordinal).SequenceEqual(["TUnit.Assertions", "TUnit.Engine"])))
        {
            throw new InvalidDataException("Unsupported compilation or package profile.");
        }
        var required = build.Helpers.Select(path => $"{SdkBuild.Source}/{path}").ToHashSet(StringComparer.Ordinal);
        if (!required.SetEquals(items.ProjectReference.Select(item => Text(item, "FullPath"))))
        {
            throw new InvalidDataException("Missing or unexpected helper.");
        }
        foreach (var item in items.ReferenceCopyLocalPaths)
        {
            string path = Text(item, "FullPath");
            if (build.Feed is not null && path.StartsWith(SdkBuild.Packages + "/", StringComparison.Ordinal))
            {
                if (!DiscoveryProfile.Libraries.Contains(Text(item, "NuGetPackageId") + "/" + Text(item, "NuGetPackageVersion")))
                {
                    throw new InvalidDataException("Unknown package runtime asset.");
                }
                string destination = item.TryGetProperty("DestinationSubDirectory", out var folder) ? folder.GetString() ?? "" : "";
                string relative = destination + Path.GetFileName(path);
                if (!Core.Policy.RepositoryInput.TryCreate(relative, out _) ||
                    !_files.Read(path).Span.SequenceEqual(_files.Read(Path.Combine(output, relative)).Span))
                {
                    throw new InvalidDataException("Missing package runtime asset.");
                }
                continue;
            }
            string project = Text(item, "MSBuildSourceProjectFile");
            RequireSource(project);
            if (path.EndsWith(".dll", StringComparison.Ordinal))
            {
                required.Remove(project);
            }
            CheckCopy(item, output, _files.Read(path));
        }
        if (required.Count != 0)
        {
            throw new InvalidDataException("A helper runtime assembly is missing.");
        }
        foreach (var item in items.Compile.Concat(items.EmbeddedResource).Concat(items.None).Concat(items.Content))
        {
            string path = Text(item, "FullPath");
            if (!IsSource(path))
            {
                _ = _files.Read(path);
            }
            if (item.TryGetProperty("CopyToOutputDirectory", out var copy) && copy.GetString() != "Never")
            {
                if (copy.GetString() is not ("Always" or "PreserveNewest" or "IfDifferent"))
                {
                    throw new InvalidDataException("Unsupported copy disposition.");
                }
                CheckCopy(item, output, IsSource(path)
                    ? BuildFiles.ReadLocal(Path.Combine(store.Payload, "source", path[(SdkBuild.Source.Length + 1)..]))
                    : _files.Read(path));
            }
        }
    }

    private void CheckCopy(JsonElement item, string output, ReadOnlyMemory<byte> source)
    {
        string path = Text(item, "FullPath");
        string relative = item.TryGetProperty("TargetPath", out var target) ? target.GetString() ?? ""
            : item.TryGetProperty("Link", out var link) ? link.GetString() ?? ""
            : item.TryGetProperty("ReferenceSourceTarget", out _) ? Path.GetFileName(path) : Text(item, "Identity");
        if (!Core.Policy.RepositoryInput.TryCreate(relative, out _) ||
            !source.Span.SequenceEqual(_files.Read(Path.Combine(output, relative)).Span))
        {
            throw new InvalidDataException("Missing or substituted runtime dependency.");
        }
    }

    private bool IsSource(string path) => path.StartsWith(SdkBuild.Source + "/", StringComparison.Ordinal) &&
        build.Snapshot.Paths.Contains(path[(SdkBuild.Source.Length + 1)..]);

    private void RequireSource(string path)
    {
        if (!IsSource(path))
        {
            throw new InvalidDataException("File outside the admitted input set.");
        }
    }

    private static string Text(JsonElement item, string name) =>
        item.GetProperty(name).GetString() ?? throw new InvalidDataException("Missing build metadata.");

    private static JsonDocument Parse(ReadOnlyMemory<byte> content) =>
        JsonDocument.Parse(content, new JsonDocumentOptions { AllowDuplicateProperties = false, MaxDepth = 32 });
}
