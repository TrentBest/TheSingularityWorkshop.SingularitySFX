using Xunit;
using System.Buffers.Binary;
using System.Security.Cryptography;
using SingularitySFX.Core.Encoding;
using SingularitySFX.Core.Synthesis;

namespace SingularitySFX.Core.Tests.Encoding;

public sealed class Pcm16WaveEncoderTests
{
    private readonly SineToneRenderer _renderer = new();
    private readonly Pcm16WaveEncoder _encoder = new();

    [Fact]
    public void Encode_WritesCanonicalMonoPcm16WaveHeader()
    {
        var signal = _renderer.Render(new SineToneRequest(48_000, 440.0, 0.1));
        var artifact = _encoder.Encode(signal);
        var bytes = artifact.Bytes.Span;

        Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(bytes[..4]));
        Assert.Equal("WAVE", System.Text.Encoding.ASCII.GetString(bytes.Slice(8, 4)));
        Assert.Equal("fmt ", System.Text.Encoding.ASCII.GetString(bytes.Slice(12, 4)));
        Assert.Equal("data", System.Text.Encoding.ASCII.GetString(bytes.Slice(36, 4)));
        Assert.Equal(1, BinaryPrimitives.ReadInt16LittleEndian(bytes.Slice(20, 2)));
        Assert.Equal(1, BinaryPrimitives.ReadInt16LittleEndian(bytes.Slice(22, 2)));
        Assert.Equal(48_000u, BinaryPrimitives.ReadUInt32LittleEndian(bytes.Slice(24, 4)));
        Assert.Equal(16, BinaryPrimitives.ReadInt16LittleEndian(bytes.Slice(34, 2)));
        Assert.Equal(9_600u, BinaryPrimitives.ReadUInt32LittleEndian(bytes.Slice(40, 4)));
        Assert.Equal(44 + 9_600, bytes.Length);
        Assert.Equal("audio/wav", artifact.ContentType);
        Assert.Equal(".wav", artifact.FileExtension);
        Assert.Equal(4_800, artifact.FrameCount);
    }

    [Fact]
    public void Encode_QuantizesNegativeAndPositiveFullScaleToPcm16Limits()
    {
        var signal = _renderer.Render(new SineToneRequest(
            SampleRateHz: 48_000,
            FrequencyHz: 12_000.0,
            DurationSeconds: 4.0 / 48_000,
            Amplitude: 1.0,
            PhaseRadians: Math.PI / 2.0));

        var artifact = _encoder.Encode(signal);
        var samples = artifact.Bytes.Span[44..];

        Assert.Equal(short.MaxValue, BinaryPrimitives.ReadInt16LittleEndian(samples[..2]));
        Assert.Equal(short.MinValue, BinaryPrimitives.ReadInt16LittleEndian(samples.Slice(4, 2)));
    }

    [Fact]
    public void Encode_SilenceProducesZeroPcmPayload()
    {
        var signal = _renderer.Render(new SineToneRequest(48_000, 440.0, 0.01, Amplitude: 0.0));

        var artifact = _encoder.Encode(signal);

        Assert.All(artifact.Bytes.Span[44..].ToArray(), value => Assert.Equal(0, value));
    }

    [Fact]
    public void Encode_ProducesStableContentDigest()
    {
        var signal = _renderer.Render(new SineToneRequest(44_100, 330.0, 0.02));
        var first = _encoder.Encode(signal);
        var second = _encoder.Encode(signal);
        var expected = Convert.ToHexString(SHA256.HashData(first.Bytes.Span)).ToLowerInvariant();

        Assert.Equal(first.Bytes.ToArray(), second.Bytes.ToArray());
        Assert.Equal(expected, first.Sha256);
        Assert.Equal(first.Sha256, second.Sha256);
    }
}
