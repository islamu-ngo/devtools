namespace DevTools.Execution.Policy.Files;

internal sealed record PolicyFile(ReadOnlyMemory<byte> Content, LinuxFileStatus Status);
