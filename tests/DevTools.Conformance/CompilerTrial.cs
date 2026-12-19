namespace DevTools.Conformance;

internal static class CompilerTrial
{
    internal static async Task VerifyAsync()
    {
        string root = Directory.CreateTempSubdirectory("devtools-compiler-").FullName;
        string directory = Directory.CreateDirectory(Path.Combine(root, "src", "DevTools.Probe")).FullName;
        foreach (string file in new[] { ".editorconfig", "Directory.Build.props", "Directory.Packages.props", "global.json" })
        {
            File.Copy(file, Path.Combine(root, file));
        }

        File.WriteAllText(Path.Combine(directory, "DevTools.Probe.csproj"), """
            <Project Sdk="Microsoft.NET.Sdk" />
            """);
        File.WriteAllText(Path.Combine(root, "NuGet.Config"),
            "<configuration><packageSources><clear /></packageSources></configuration>");
        await SdkProbe.RunAsync(directory, ["restore", "--disable-parallel", "-m:1", "-nr:false", "-p:RestoreLockedMode=false"]);
        string source = Path.Combine(directory, "Example.cs");
        string[] build = ["build", "--no-restore", "-c", "Release", "-m:1", "-nr:false"];
        File.WriteAllText(source, "namespace DevTools.Probe; public static class Example { public static int Read() => 42; }");
        await SdkProbe.RunAsync(directory, build);
        const string Correct = """
            using System.Threading.Tasks;
            namespace DevTools.Probe;
            public static class Example
            {
                public static async Task ReadAsync() => await Task.Yield();
            }
            """;
        File.WriteAllText(source, Correct);
        await SdkProbe.RunAsync(directory, build);
        Console.WriteLine("Synchronous and correctly named async controls compiled.");
        File.WriteAllText(source, Correct.Replace("ReadAsync", "Read", StringComparison.Ordinal));
        await SdkProbe.ExpectErrorAsync(directory, build, "IDE1006");
        File.WriteAllText(source, "namespace DevTools.Probe; internal class Example { }");
        await SdkProbe.ExpectErrorAsync(directory, build, "CA1852");

        // Change only the lock's target. A permissive restore silently rewrites it.
        string path = Path.Combine(directory, "packages.lock.json");
        string original = File.ReadAllText(path);
        string changed = original.Replace("net11.0", "net10.0", StringComparison.Ordinal);
        if (changed == original)
        {
            throw new InvalidDataException("No net11.0 lock to mutate.");
        }

        File.WriteAllText(path, changed);
        await SdkProbe.ExpectErrorAsync(directory,
            ["restore", "--disable-parallel", "-m:1", "-nr:false"], "NU1004");

        File.WriteAllText(Path.Combine(directory, "Directory.Build.props"), "<Project />");
        string evaluated = await SdkProbe.RunAsync(directory,
            ["msbuild", "-nologo", "-nr:false", "-m:1", "-getProperty:DirectoryBuildPropsPath"]);
        if (evaluated != Path.Combine(directory, "Directory.Build.props") || RepositoryTrial.AcceptsImport(root, evaluated))
        {
            throw new InvalidDataException("Shadow import was not observed and rejected.");
        }

        Console.WriteLine("Rejected the evaluated shadow import.");
    }
}
