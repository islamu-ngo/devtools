using System.Xml.Linq;
using DevTools.Conformance.Contracts;

namespace DevTools.Conformance.Repository;

internal sealed class RepositoryLayout
{
    internal const string BuildDefaults = "Directory.Build.props";
    internal const string LockFile = "packages.lock.json";
    internal const string SdkPin = "global.json";

    private RepositoryLayout(DirectoryInfo root, FileInfo laboratory)
    {
        Root = root;
        Laboratory = laboratory;
        LabDirectory = laboratory.Directory ?? throw new InvalidDataException("Missing laboratory directory.");
    }

    internal DirectoryInfo Root { get; }
    internal FileInfo Laboratory { get; }
    internal DirectoryInfo LabDirectory { get; }
    internal string LaboratoryName => Path.GetFileNameWithoutExtension(Laboratory.Name);
    internal string BaselinePath => Path.Combine(LabDirectory.FullName, "RequiredGates.json");
    internal string LockPath => Path.Combine(LabDirectory.FullName, LockFile);
    internal string AdverseLockPath => Path.Combine(LabDirectory.FullName, "Repository", "Fixtures", "blocked.lock.json");
    internal string AssetsPath => Path.Combine(LabDirectory.FullName, "obj", "project.assets.json");
    internal DirectoryInfo Fixtures => new(Path.Combine(Root.FullName, "tests", "fixtures"));

    internal static RepositoryLayout Open(DirectoryInfo root)
    {
        string name = typeof(RepositoryLayout).Assembly.GetName().Name
            ?? throw new InvalidDataException("Unknown laboratory assembly.");
        string relativePath = $"tests/{name}/{name}.csproj";
        var laboratory = new FileInfo(Path.Combine(root.FullName, relativePath));
        if (!laboratory.Exists)
        {
            throw new InvalidDataException("The solution must select the standalone laboratory.");
        }

        return new RepositoryLayout(root: root, laboratory: laboratory);
    }

    internal void VerifySolution(QualificationBaseline baseline)
    {
        FileInfo solution = Root.EnumerateFiles("*.slnx").Single();
        IEnumerable<string?> actual = XElement.Load(solution.FullName).Descendants("Project")
            .Select(project => (string?)project.Attribute("Path"));
        IEnumerable<string> expected = baseline.FixtureModules
            .Select(name => $"tests/fixtures/{name}/{name}.csproj")
            .Append(Path.GetRelativePath(Root.FullName, Laboratory.FullName).Replace('\\', '/'));
        if (!actual.Order(StringComparer.Ordinal).SequenceEqual(expected.Order(StringComparer.Ordinal)))
        {
            throw new InvalidDataException("The solution does not match the reviewed project inventory.");
        }
    }

    internal static bool IsRootImport(DirectoryInfo root, string evaluatedPath) =>
        evaluatedPath == Path.Combine(root.FullName, BuildDefaults);
}
