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
    internal const int MaximumBytes = 32 * 1024 * 1024;
    private readonly RepositoryRoot _root;
    private readonly Dictionary<RepositoryInput, PolicyFile> _files = [];
    private readonly HashSet<string> _resolutionDirectories = new(StringComparer.Ordinal);

    internal static bool Supports(RepositoryPolicy declarations, BuildRegistration registration)
    {
        var declared = declarations.Inputs.ToFrozenSet();
        return registration.Inputs.Keys.Any(path => path.Value == "global.json") &&
            registration.Inputs.Keys.Any(path => path.Value == "NuGet.Config") &&
            registration.Inputs.Keys.All(path => declared.Contains(path) && BuildIntent.SupportsInput(path));
    }

    internal InputSnapshot(PolicySnapshot policy, BuildRegistration registration)
    {
        _root = policy.Root;
        long remaining = MaximumBytes;
        foreach (var (path, approved) in registration.Inputs)
        {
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
            !_files.TryGetValue(global, out var pin) || !MatchesSdk(pin.Content, registration.Sdk.ToString()))
        {
            throw new IOException("Missing or inconsistent SDK or source policy.");
        }
    }

    internal static bool MatchesSdk(ReadOnlyMemory<byte> content, string expected)
    {
        using JsonDocument document = JsonDocument.Parse(content,
            new JsonDocumentOptions { AllowDuplicateProperties = false, MaxDepth = 32 });
        return document.RootElement.ValueKind == JsonValueKind.Object &&
            document.RootElement.TryGetProperty("sdk", out var sdk) && sdk.ValueKind == JsonValueKind.Object &&
            sdk.TryGetProperty("version", out var version) && version.ValueKind == JsonValueKind.String &&
            version.ValueEquals(expected) &&
            sdk.TryGetProperty("rollForward", out var roll) && roll.ValueKind == JsonValueKind.String &&
            roll.ValueEquals("disable") && !sdk.TryGetProperty("paths", out _);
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
            const UnixFileMode Private = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;
            string directory = Directory.CreateDirectory(Path.GetDirectoryName(path)!, Private).FullName;
            DurableFiles.Publish(directory: directory, name: Path.GetFileName(path), content: file.Content.Span);
        }
    }
}
