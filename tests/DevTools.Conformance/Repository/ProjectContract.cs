namespace DevTools.Conformance.Repository;

/// <summary>One reviewed solution root, including its sole permitted outgoing project edge.</summary>
internal sealed record ProjectContract(FileInfo File, ProjectRole Role, FileInfo? Reference = null)
{
    internal string Name => Path.GetFileNameWithoutExtension(File.Name);
    internal DirectoryInfo Directory => File.Directory ?? throw new InvalidDataException("Missing project directory.");
    internal bool IsTestApplication => Role is ProjectRole.Tests or ProjectRole.Fixture;

    internal bool MatchesReferences(IEnumerable<string> paths) =>
        Reference is null ? !paths.Any() : paths.SequenceEqual([Reference.FullName], StringComparer.Ordinal);
}
