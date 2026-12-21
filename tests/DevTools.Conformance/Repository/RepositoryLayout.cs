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
    internal string BaselinePath => Path.Combine(LabDirectory.FullName, "RequiredGates.json");
    internal string AdverseLockPath => Path.Combine(LabDirectory.FullName, "Repository", "Fixtures", "blocked.lock.json");
    internal DirectoryInfo Fixtures => new(Path.Combine(Root.FullName, "tests", "fixtures"));
    internal DirectoryInfo Tests => LabDirectory.Parent ?? throw new InvalidDataException("Missing tests directory.");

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
        string[] expected = [.. Projects(baseline)
            .Select(project => Path.GetRelativePath(Root.FullName, project.File.FullName).Replace('\\', '/'))];
        if (expected.Distinct(StringComparer.OrdinalIgnoreCase).Count() != expected.Length ||
            !actual.Order(StringComparer.Ordinal).SequenceEqual(expected.Order(StringComparer.Ordinal)))
        {
            throw new InvalidDataException("The solution does not match the reviewed project inventory.");
        }
    }

    internal IEnumerable<ProjectContract> Projects(QualificationBaseline baseline)
    {
        yield return new ProjectContract(File: Laboratory, Role: ProjectRole.Laboratory);
        var source = new DirectoryInfo(Path.Combine(Root.FullName, "src"));
        FileInfo core = Project(directory: source, name: baseline.CoreProject);
        FileInfo execution = Project(directory: source, name: baseline.ExecutionProject);
        FileInfo cli = Project(directory: source, name: baseline.CliProject);
        yield return new ProjectContract(File: core, Role: ProjectRole.Core);
        yield return new ProjectContract(File: execution, Role: ProjectRole.Execution) { References = [core] };
        yield return new ProjectContract(File: cli, Role: ProjectRole.Cli) { References = [core, execution] };
        yield return new ProjectContract(File: Project(directory: Tests, name: baseline.TestProject), Role: ProjectRole.Tests)
        {
            References = [core, execution],
            BuildOnly = cli,
        };
        yield return new ProjectContract(File: Project(directory: Fixtures, name: baseline.ChildProject), Role: ProjectRole.Child);
        foreach (string name in baseline.FixtureModules)
        {
            yield return new ProjectContract(File: Project(directory: Fixtures, name: name), Role: ProjectRole.Fixture);
        }

        static FileInfo Project(DirectoryInfo directory, string name) =>
            new(Path.Combine(directory.FullName, name, $"{name}.csproj"));
    }

    internal static bool IsRootImport(DirectoryInfo root, string evaluatedPath) =>
        evaluatedPath == Path.Combine(root.FullName, BuildDefaults);
}
