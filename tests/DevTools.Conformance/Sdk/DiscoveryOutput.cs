using System.Text;

namespace DevTools.Conformance.Sdk;

/// <summary>Capture one complete UTF-8 machine document. Never interpret a diagnostic prefix as discovery.</summary>
internal static class DiscoveryOutput
{
    internal const int MaximumBytes = 32 * 1024 * 1024;
    private static readonly UTF8Encoding _strict = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    internal static async Task<string> ReadAsync(Stream source, CancellationToken cancellation)
    {
        using var content = new MemoryStream();
        byte[] chunk = new byte[16 * 1024];
        bool excess = false;
        int count;
        while ((count = await source.ReadAsync(chunk, cancellation)) != 0)
        {
            if (excess || content.Length + count > MaximumBytes)
            {
                excess = true;
                continue;
            }
            content.Write(chunk, 0, count);
        }
        return excess ? throw new InvalidDataException("Discovery document exceeded its byte bound.")
            : _strict.GetString(content.GetBuffer(), index: 0, count: checked((int)content.Length));
    }
}
