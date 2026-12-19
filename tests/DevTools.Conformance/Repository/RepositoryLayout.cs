using System.Xml.Linq;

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

    internal static RepositoryLayout Open(DirectoryInfo root)
    {
        FileInfo solution = root.EnumerateFiles("*.slnx").Single();
        XElement project = XElement.Load(solution.FullName).Descendants("Project").Single();
        string name = typeof(RepositoryLayout).Assembly.GetName().Name
            ?? throw new InvalidDataException("Unknown laboratory assembly.");
        string relativePath = $"tests/{name}/{name}.csproj";
        var laboratory = new FileInfo(Path.Combine(root.FullName, relativePath));
        if (!laboratory.Exists || (string?)project.Attribute("Path") != relativePath)
        {
            throw new InvalidDataException("The solution must select the standalone laboratory.");
        }

        return new RepositoryLayout(root: root, laboratory: laboratory);
    }

    internal static bool IsRootImport(DirectoryInfo root, string evaluatedPath) =>
        evaluatedPath == Path.Combine(root.FullName, BuildDefaults);
}
