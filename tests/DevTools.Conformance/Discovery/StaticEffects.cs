namespace DevTools.Conformance.Discovery;

[Flags]
internal enum StaticEffects
{
    None = 0,
    AdditionalExecutable = 1,
    ProjectRead = 2,
    Connection = 4,
    FileMutation = 8,
    StandardInput = 16,
    ResponseFileOpen = 32,
    ResponseFileRead = 64,
}
