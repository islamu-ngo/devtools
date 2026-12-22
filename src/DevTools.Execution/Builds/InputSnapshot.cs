using System.Collections.Frozen;
using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Core.Identity;
using DevTools.Core.Policy;
using DevTools.Execution.Journal;
using DevTools.Execution.Policy;
using DevTools.Execution.Policy.Files;

namespace DevTools.Execution.Builds;

/// <summary>Capture the externally approved subset, never a recursive copy of the checkout.</summary>
[SupportedOSPlatform("linux")]
internal sealed class InputSnapshot
{
    private readonly RepositoryRoot _root;
    private readonly Dictionary<RepositoryInput, PolicyFile> _files = [];
    private readonly HashSet<string> _resolutionDirectories = new(StringComparer.Ordinal);

    internal InputSnapshot(PolicySnapshot policy, BuildRegistration registration)
    {
        _root = policy.Root;
        var declared = policy.Declarations.Inputs.ToFrozenSet();
        long remaining = 32 * 1024 * 1024;
        foreach (var (path, approved) in registration.Inputs)
        {
            if (!declared.Contains(path) || path.Value.Length > 1024 || path.Value.Count(c => c == '/') > 32 ||
                path.Value.EndsWith(".rsp", StringComparison.OrdinalIgnoreCase) ||
                path.Value.EndsWith("/global.json", StringComparison.OrdinalIgnoreCase))
            {
                throw new IOException("Unapproved input or SDK override.");
            }
            PolicyFile file = _root.ReadInput(path);
            remaining -= file.Content.Length;
            Size += file.Content.Length;
            if (remaining < 0 || Sha256Digest.Compute(file.Content.Span) != approved)
            {
                throw new IOException("Input differs from its approval.");
            }
            _files.Add(path, file);
        }
        Paths = _files.Keys.Select(input => input.Value).ToFrozenSet(StringComparer.Ordinal);
        foreach (string project in Paths.Where(path => path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase)))
        {
            string? parent = Path.GetDirectoryName(project);
            while (parent is not null && _resolutionDirectories.Add(parent))
            {
                _root.RequireResolutionFiles(parent, Paths);
                parent = Path.GetDirectoryName(parent);
            }
        }
        if (!Paths.Contains("NuGet.Config") || !RepositoryInput.TryCreate("global.json", out var global) ||
            !_files.TryGetValue(global, out var pin))
        {
            throw new IOException("Missing SDK or source policy.");
        }
        using JsonDocument document = JsonDocument.Parse(pin.Content,
            new JsonDocumentOptions { AllowDuplicateProperties = false, MaxDepth = 32 });
        if (!document.RootElement.TryGetProperty("sdk", out var sdk) ||
            !sdk.TryGetProperty("version", out var version) || version.GetString() != registration.Sdk.ToString() ||
            !sdk.TryGetProperty("rollForward", out var roll) || roll.GetString() != "disable" ||
            sdk.TryGetProperty("paths", out _))
        {
            throw new IOException("Inconsistent SDK resolution.");
        }
    }

    internal FrozenSet<string> Paths { get; }
    internal long Size { get; }

    internal bool Unchanged()
    {
        foreach (string directory in _resolutionDirectories)
        {
            _root.RequireResolutionFiles(directory, Paths);
        }
        return _files.All(pair =>
        {
            PolicyFile current = _root.ReadInput(pair.Key);
            return pair.Value.Status.SameVersion(current.Status) && pair.Value.Content.Span.SequenceEqual(current.Content.Span);
        });
    }

    internal void Materialize(string payload)
    {
        foreach (var (input, file) in _files)
        {
            string path = Path.Combine(payload, input.Value);
            string directory = Directory.CreateDirectory(Path.GetDirectoryName(path)!).FullName;
            DurableFiles.Publish(directory: directory, name: Path.GetFileName(path), content: file.Content.Span);
        }
    }
}
