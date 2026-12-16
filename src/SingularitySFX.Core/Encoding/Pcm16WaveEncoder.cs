using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace SingularitySFX.Core.Encoding;

/// <summary>
/// A finalized mono PCM16 RIFF/WAVE artifact.
/// </summary>
public sealed class WaveAudioArtifact
{
    private readonly byte[] _bytes;

    internal WaveAudioArtifact(int sampleRateHz, int frameCount, byte[] bytes)
    {
        SampleRateHz = sampleRateHz;
        FrameCount = frameCount;
        _bytes = bytes;
        Sha256 = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }

    public string ContentType => "audio/wav";

    public string FileExtension => ".wav";

    public int SampleRateHz { get; }

    public int ChannelCount => 1;

    public int BitsPerSample => 16;

    public int FrameCount { get; }

    public double DurationSeconds => (double)FrameCount / SampleRateHz;

    public string Sha256 { get; }

    public ReadOnlyMemory<byte> Bytes => _bytes;
}

/// <summary>
/// Encodes a rendered mono float signal as canonical little-endian PCM16 RIFF/WAVE.
/// </summary>
public sealed class Pcm16WaveEncoder
{
    private const int HeaderLength = 44;
    private const short PcmFormat = 1;
    private const short ChannelCount = 1;
    private const short BitsPerSample = 16;

    public WaveAudioArtifact Encode(SingularitySFX.Core.Synthesis.RenderedSignal signal)
    {
        ArgumentNullException.ThrowIfNull(signal);

        var samples = signal.Samples.Span;
        var dataLength = checked(samples.Length * sizeof(short));
        var fileLength = checked(HeaderLength + dataLength);
        var bytes = new byte[fileLength];

        WriteAscii(bytes, 0, "RIFF");
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(4, 4), checked((uint)(fileLength - 8)));
        WriteAscii(bytes, 8, "WAVE");
        WriteAscii(bytes, 12, "fmt ");
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(16, 4), 16);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(20, 2), PcmFormat);
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(22, 2), ChannelCount);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(24, 4), checked((uint)signal.SampleRateHz));
        BinaryPrimitives.WriteUInt32LittleEndian(
            bytes.AsSpan(28, 4),
            checked((uint)(signal.SampleRateHz * ChannelCount * (BitsPerSample / 8))));
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(32, 2), ChannelCount * (BitsPerSample / 8));
        BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(34, 2), BitsPerSample);
        WriteAscii(bytes, 36, "data");
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(40, 4), checked((uint)dataLength));

        for (var frame = 0; frame < samples.Length; frame++)
        {
            var sample = Math.Clamp((double)samples[frame], -1.0, 1.0);
            var scaled = sample < 0.0 ? sample * 32_768.0 : sample * 32_767.0;
            var quantized = (short)Math.Clamp(
                Math.Round(scaled, MidpointRounding.AwayFromZero),
                short.MinValue,
                short.MaxValue);
            BinaryPrimitives.WriteInt16LittleEndian(
                bytes.AsSpan(HeaderLength + (frame * sizeof(short)), sizeof(short)),
                quantized);
        }

        return new WaveAudioArtifact(signal.SampleRateHz, samples.Length, bytes);
    }

    private static void WriteAscii(byte[] destination, int offset, string value)
    {
        Encoding.ASCII.GetBytes(value, destination.AsSpan(offset, value.Length));
    }
}
