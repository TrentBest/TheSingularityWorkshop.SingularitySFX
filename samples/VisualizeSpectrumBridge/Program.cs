using System.Numerics;
using SingularitySFX.Core.Analysis;
using SingularitySFX.Core.Synthesis;
using TheSingularityWorkshop.Visualize;
using TheSingularityWorkshop.Visualize.GPU;

const int sampleRateHz = 48_000;
const int barCount = 256;
const ulong geometryResourceId = 6_101;
const ulong materialResourceId = 6_102;

var signal = new SineToneRenderer().Render(
    new SineToneRequest(sampleRateHz, FrequencyHz: 440.0, DurationSeconds: 0.25, Amplitude: 0.5));
var spectrum = SpectrumAnalyzer.Analyze(signal, transformSize: 16_384);
var selectedBins = spectrum.Bins.Skip(1).Take(barCount).ToArray();
var maximumAmplitude = selectedBins.Max(bin => bin.PeakAmplitude);
if (!double.IsFinite(maximumAmplitude) || maximumAmplitude <= 0)
    throw new InvalidOperationException("The spectrum fixture must contain positive finite energy.");

var vertices = new List<VisualizerVertex>(barCount * 4);
var indices = new List<uint>(barCount * 6);
for (var bar = 0; bar < selectedBins.Length; bar++)
{
    var bin = selectedBins[bar];
    var normalized = (float)Math.Clamp(bin.PeakAmplitude / maximumAmplitude, 0.0, 1.0);
    var left = -0.92f + (1.84f * bar / barCount);
    var right = -0.92f + (1.84f * (bar + 0.82f) / barCount);
    const float bottom = -0.88f;
    var top = bottom + (1.68f * normalized);
    var firstVertex = checked((uint)vertices.Count);

    vertices.Add(new VisualizerVertex(new Vector3(left, bottom, 0), Vector3.UnitZ, Vector2.Zero, Vector4.One));
    vertices.Add(new VisualizerVertex(new Vector3(right, bottom, 0), Vector3.UnitZ, Vector2.UnitX, Vector4.One));
    vertices.Add(new VisualizerVertex(new Vector3(right, top, 0), Vector3.UnitZ, Vector2.One, Vector4.One));
    vertices.Add(new VisualizerVertex(new Vector3(left, top, 0), Vector3.UnitZ, Vector2.UnitY, Vector4.One));
    indices.Add(firstVertex);
    indices.Add(firstVertex + 1);
    indices.Add(firstVertex + 2);
    indices.Add(firstVertex);
    indices.Add(firstVertex + 2);
    indices.Add(firstVertex + 3);
}

var geometryId = new VisualizerResourceId(geometryResourceId);
var materialId = new VisualizerResourceId(materialResourceId);
var resources = new VisualizerResourceCatalog();
resources.SetGeometry(geometryId, new VisualizerGeometry(1, vertices, indices));
resources.SetMaterial(materialId, new VisualizerMaterial(
    revision: 1,
    baseColor: new Vector4(0.10f, 0.72f, 0.88f, 1.0f)));

var frame = new VisualizerFrame(
    new VisualizerView(new Vector3(0, 0, 3), Matrix4x4.Identity, Matrix4x4.Identity),
    [
        new VisualizerDrawCommand(
            geometryId,
            materialId,
            Matrix4x4.Identity,
            indexCount: indices.Count,
            firstIndex: 0,
            baseVertex: 0,
            VisualizerRepresentation.Interactive,
            entity: new VisualizerEntityId(6_101),
            partId: new VisualizerEntityPartId(1))
    ]);

var provenance = new VisualizerFrameProvenance(
    sourceId: "singularitysfx.spectrum-analysis",
    sourceRevision: 1,
    sourceRevisionId: "singularitysfx.spectrum-analysis:440hz-fixture:v1");
var json = VisualizerFrameSubmissionExporter.Export(frame, resources, provenance);

var outputPath = args.Length > 0
    ? args[0]
    : Path.Combine("artifacts", "singularitysfx-spectrum.visualize.json");
var fullOutputPath = Path.GetFullPath(outputPath);
Directory.CreateDirectory(Path.GetDirectoryName(fullOutputPath)!);
await File.WriteAllTextAsync(fullOutputPath, json);

Console.WriteLine($"EXPORTED_SFX_VISUALIZE_FRAME={fullOutputPath}");
Console.WriteLine(
    $"SOURCE={provenance.SourceId}@{provenance.SourceRevision} " +
    $"SAMPLE_RATE_HZ={sampleRateHz} SOURCE_FRAMES={signal.FrameCount} " +
    $"FFT_SIZE={spectrum.TransformSize} BIN_COUNT={spectrum.Bins.Count} " +
    $"BAR_COUNT={barCount} VERTICES={vertices.Count} INDICES={indices.Count}");
