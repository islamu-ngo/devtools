namespace DevTools.Cli.Output;

/// <summary>Stage a complete document in private memory, reserving one byte for the final LF.</summary>
internal sealed class ResultBuffer : MemoryStream
{
    internal const int MaximumContent = 256 * 1024 - 1;

    public override void Write(byte[] buffer, int offset, int count)
    {
        Reserve(count);
        base.Write(buffer, offset, count);
    }

    public override void Write(ReadOnlySpan<byte> buffer)
    {
        Reserve(buffer.Length);
        base.Write(buffer);
    }

    public override void WriteByte(byte value)
    {
        Reserve(1);
        base.WriteByte(value);
    }

    private void Reserve(int length)
    {
        if (length > MaximumContent - Position)
        {
            throw new ResultLimitException();
        }
    }
}
