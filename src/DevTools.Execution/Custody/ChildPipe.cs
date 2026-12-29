using DevTools.Core.Execution;

namespace DevTools.Execution.Custody;

/// <summary>Drain to EOF even after the protocol limit. Only the bounded response prefix stays in memory.</summary>
internal sealed class ChildPipe(int capacity = 64 * 1024)
{
    private readonly byte[] _buffer = new byte[capacity];
    private int _length;
    private bool _excess;

    internal bool Empty => _length == 0;
    internal bool Overflow => _excess;
    internal ReadOnlyMemory<byte> Content => _excess ? default : _buffer.AsMemory(0, _length);

    internal CheckerReply Reply => Content.Span.SequenceEqual("audit-v1 pass\n"u8) ? CheckerReply.Accepted :
        Content.Span.SequenceEqual("audit-v1 fail\n"u8) ? CheckerReply.Failed : CheckerReply.None;

    internal async Task DrainAsync(Stream source, CancellationToken cancellation)
    {
        byte[] overflow = new byte[8192];
        while (true)
        {
            Memory<byte> slice = _length == _buffer.Length ? overflow : _buffer.AsMemory(_length);
            int count = await source.ReadAsync(slice, cancellation);
            if (count == 0)
            {
                return;
            }
            if (_length == _buffer.Length)
            {
                _excess = true;
            }
            else
            {
                _length += count;
            }
        }
    }
}
