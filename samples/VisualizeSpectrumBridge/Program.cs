using System.Numerics;
using SingularitySFX.Core.Analysis;
using SingularitySFX.Core.Synthesis;
using TheSingularityWorkshop.Visualize;
using TheSingularityWorkshop.Visualize.GPU;

const int sampleRateHz = 48_000;
const int barCount = 256;
const ulong spectrumGeometryId = 6_101;
const ulong spectrumMaterialId = 6_102;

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
    var top = bottom + (1.60f * normalized);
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

var resources = new VisualizerResourceCatalog();
var spectrumGeometry = new VisualizerResourceId(spectrumGeometryId);
var spectrumMaterial = new VisualizerResourceId(spectrumMaterialId);
resources.SetGeometry(spectrumGeometry, new VisualizerGeometry(1, vertices, indices));
resources.SetMaterial(spectrumMaterial, new VisualizerMaterial(
    revision: 1,
    baseColor: new Vector4(0.10f, 0.72f, 0.88f, 1.0f)));

// A bounded first-person room specimen: a floor, three walls, a spectrum display,
// and three distinct instrument workstations. This is presentation geometry only;
// collision/reachability remain Physics-owned and the station markers are not live devices.
var commands = new List<VisualizerDrawCommand>();
var nextGeometryId = 6_200UL;
var nextMaterialId = 6_300UL;

VisualizerResourceId AddBox(
    Vector3 center,
    Vector3 size,
    Vector4 color,
    ulong entityId,
    VisualizerRepresentation representation = VisualizerRepresentation.Near)
{
    var half = size * 0.5f;
    var positions = new[]
    {
        new Vector3(center.X-half.X, center.Y-half.Y, center.Z-half.Z),
        new Vector3(center.X+half.X, center.Y-half.Y, center.Z-half.Z),
        new Vector3(center.X+half.X, center.Y+half.Y, center.Z-half.Z),
        new Vector3(center.X-half.X, center.Y+half.Y, center.Z-half.Z),
        new Vector3(center.X-half.X, center.Y-half.Y, center.Z+half.Z),
        new Vector3(center.X+half.X, center.Y-half.Y, center.Z+half.Z),
        new Vector3(center.X+half.X, center.Y+half.Y, center.Z+half.Z),
        new Vector3(center.X-half.X, center.Y+half.Y, center.Z+half.Z)
    };
    var boxVertices = positions.Select(position =>
        new VisualizerVertex(position, Vector3.UnitY, Vector2.Zero, Vector4.One)).ToArray();
    uint[] boxIndices =
    [
        0,2,1, 0,3,2, 4,5,6, 4,6,7,
        0,1,5, 0,5,4, 3,7,6, 3,6,2,
        0,4,7, 0,7,3, 1,2,6, 1,6,5
    ];
    var geometryId = new VisualizerResourceId(nextGeometryId++);
    var materialId = new VisualizerResourceId(nextMaterialId++);
    resources.SetGeometry(geometryId, new VisualizerGeometry(1, boxVertices, boxIndices));
    resources.SetMaterial(materialId, new VisualizerMaterial(1, color, isDoubleSided: true));
    commands.Add(new VisualizerDrawCommand(
        geometryId, materialId, Matrix4x4.Identity, boxIndices.Length, 0, 0,
        representation, entity: new VisualizerEntityId(entityId),
        partId: new VisualizerEntityPartId(1)));
    return geometryId;
}

// Floor and room boundaries. The rear wall doubles as the acoustic/visual backdrop.
AddBox(new Vector3(0, -0.16f, -3), new Vector3(12, 0.3f, 16),
    new Vector4(0.12f, 0.17f, 0.19f, 1), 6_401);
AddBox(new Vector3(0, 2.8f, -10.85f), new Vector3(12, 5.6f, 0.3f),
    new Vector4(0.10f, 0.14f, 0.17f, 1), 6_402);
AddBox(new Vector3(-5.85f, 2.8f, -3), new Vector3(0.3f, 5.6f, 16),
    new Vector4(0.08f, 0.12f, 0.15f, 1), 6_403);
AddBox(new Vector3(5.85f, 2.8f, -3), new Vector3(0.3f, 5.6f, 16),
    new Vector4(0.08f, 0.12f, 0.15f, 1), 6_404);

// Three distinct workstations: synthesis, instrument response, and acoustic analysis.
// Their semantic identities are local proof-fixture IDs, not StoryBuilder canonical IDs.
AddBox(new Vector3(-3.5f, 0.58f, -3.2f), new Vector3(1.6f, 1.16f, 1.25f),
    new Vector4(0.12f, 0.42f, 0.50f, 1), 6_411);
AddBox(new Vector3(0, 0.58f, -3.2f), new Vector3(1.6f, 1.16f, 1.25f),
    new Vector4(0.48f, 0.32f, 0.14f, 1), 6_412);
AddBox(new Vector3(3.5f, 0.58f, -3.2f), new Vector3(1.6f, 1.16f, 1.25f),
    new Vector4(0.18f, 0.42f, 0.28f, 1), 6_413);

// Keep the measured .NET spectrum as the display surface, positioned on the far wall.
commands.Add(new VisualizerDrawCommand(
    spectrumGeometry,
    spectrumMaterial,
    Matrix4x4.CreateScale(2.0f, 2.0f, 1.0f) * Matrix4x4.CreateTranslation(0, 3.45f, -10.55f),
    indexCount: indices.Count,
    firstIndex: 0,
    baseVertex: 0,
    VisualizerRepresentation.Interactive,
    entity: new VisualizerEntityId(spectrumGeometryId),
    partId: new VisualizerEntityPartId(1)));

var eye = new Vector3(0, 1.65f, 5.0f);
var target = new Vector3(0, 1.8f, -5.0f);
var viewMatrix = Matrix4x4.CreateLookAt(eye, target, Vector3.UnitY);
var projectionMatrix = Matrix4x4.CreatePerspectiveFieldOfView(
    0.86f, 16.0f / 9.0f, 0.1f, 100.0f);
var frame = new VisualizerFrame(
    new VisualizerView(eye, viewMatrix, projectionMatrix),
    commands);

var provenance = new VisualizerFrameProvenance(
    sourceId: "singularitysfx.spectrum-analysis",
    sourceRevision: 3,
    sourceRevisionId: "singularitysfx.spectrum-analysis:440hz-first-person-room-fixture:v3");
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
    $"BAR_COUNT={barCount} VERTICES={vertices.Count} INDICES={indices.Count} " +
    $"DRAW_COMMANDS={commands.Count} ROOM_BOUNDARIES=4 WORKSTATIONS=3");
