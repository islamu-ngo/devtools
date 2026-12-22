using System.Collections.Immutable;

namespace DevTools.Conformance.Sdk;

/// <summary>Only the lab's serial, noninteractive SDK operations can be constructed.</summary>
internal sealed class SdkCommand
{
    private SdkCommand(FileInfo project, ImmutableArray<string> arguments)
    {
        Project = project;
        Arguments = arguments;
    }

    internal FileInfo Project { get; }
    internal ImmutableArray<string> Arguments { get; }

    internal static SdkCommand CreateFixtureLock(FileInfo project) =>
        Restore(project: project, createLock: true);

    internal static SdkCommand CheckCiRestore(FileInfo project) =>
        Restore(project: project, createLock: false);

    internal static SdkCommand BuildRelease(FileInfo project) =>
        new(project: project, arguments: ["build", project.FullName, "-c", "Release", "--no-restore", "-m:1", "-nr:false"]);

    internal static SdkCommand InspectImport(FileInfo project) =>
        new(project: project, arguments: ["msbuild", project.FullName, "-nologo", "-m:1", "-nr:false",
            "-getProperty:DirectoryBuildPropsPath"]);

    internal static SdkCommand InspectModule(FileInfo project) =>
        new(project: project, arguments: ["msbuild", project.FullName, "-nologo", "-m:1", "-nr:false",
            "-p:Configuration=Release", "-getProperty:TargetPath,TargetFramework,AssemblyName,Configuration,OutputType"]);

    internal static SdkCommand EvaluateRelease(FileInfo project, IEnumerable<string> properties, FileInfo result) =>
        new(project: project, arguments: ["msbuild", project.FullName, "-nologo", "-m:1", "-nr:false",
            "-p:Configuration=Release", $"-getProperty:{string.Join(',', properties)}",
            "-getItem:ProjectReference,PackageReference,Compile,Reference,FrameworkReference",
            $"-getResultOutputFile:{result.FullName}"]);

    private static SdkCommand Restore(FileInfo project, bool createLock)
    {
        ImmutableArray<string> arguments = ["restore", project.FullName, "--disable-parallel", "-m:1", "-nr:false"];
        // The negative control must inherit the CI lock policy, not force it on the command line.
        return new SdkCommand(project: project, arguments: createLock ? arguments.Add("-p:RestoreLockedMode=false") : arguments);
    }
}
