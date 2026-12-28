using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using NUnit.Framework;
using TheSingularityWorkshop.Physics.Geology;

namespace TheSingularityWorkshop.Physics.Tests.Geology;

[TestFixture]
public sealed class DonnerSummitTerrainHeightFieldTests
{
    private static (TerrainHeightField2D Field, JsonDocument Document, byte[] Compressed)
        LoadFixture()
    {
        var path = Path.Combine(
            TestContext.CurrentContext.TestDirectory,
            "Fixtures",
            "donner-summit-heightfield.v1.json");
        var document = JsonDocument.Parse(File.ReadAllText(path));
        var root = document.RootElement;
        var grid = root.GetProperty("heightField");
        var width = grid.GetProperty("width").GetInt32();
        var height = grid.GetProperty("height").GetInt32();
        var compressed = Convert.FromBase64String(grid.GetProperty("dataBase64").GetString()!);
        using var compressedStream = new MemoryStream(compressed);
        using var zlib = new ZLibStream(compressedStream, CompressionMode.Decompress);
        using var decodedStream = new MemoryStream();
        zlib.CopyTo(decodedStream);
        var raw = decodedStream.ToArray();
        if (raw.Length != checked(width * height * sizeof(ushort)))
            throw new InvalidDataException("Decoded Donner heightfield byte count does not match its dimensions.");

        var baseElevation = grid.GetProperty("baseElevationMetres").GetDouble();
        var quantization = grid.GetProperty("quantizationMetres").GetDouble();
        var elevations = new double[checked(width * height)];
        for (var index = 0; index < elevations.Length; index++)
        {
            var quantized = BinaryPrimitives.ReadUInt16LittleEndian(
                raw.AsSpan(index * sizeof(ushort), sizeof(ushort)));
            elevations[index] = baseElevation + (quantized * quantization);
        }

        var field = new TerrainHeightField2D(
            width,
            height,
            grid.GetProperty("cellWidth").GetDouble(),
            grid.GetProperty("cellHeight").GetDouble(),
            grid.GetProperty("originX").GetDouble(),
            grid.GetProperty("originY").GetDouble(),
            grid.GetProperty("coordinateFrameId").GetString()!,
            grid.GetProperty("verticalDatum").GetString()!,
            grid.GetProperty("linearUnit").GetString()!,
            grid.GetProperty("positiveVerticalDirection").GetString()!,
            elevations);
        return (field, document, compressed);
    }

    [Test]
    public void AcquiredUsGs3DepGridLoadsIntoExistingPhysicsHeightFieldContract()
    {
        var (field, document, compressed) = LoadFixture();
        using (document)
        {
            var root = document.RootElement;
            var grid = root.GetProperty("heightField");
            var expectedHash = grid.GetProperty("dataSha256").GetString();
            var actualHash = Convert.ToHexString(SHA256.HashData(compressed)).ToLowerInvariant();

            Assert.Multiple(() =>
            {
                Assert.That(actualHash, Is.EqualTo(expectedHash));
                Assert.That(field.Width, Is.EqualTo(64));
                Assert.That(field.Height, Is.EqualTo(64));
                Assert.That(field.CoordinateFrameId, Is.EqualTo("EPSG:26910"));
                Assert.That(field.VerticalDatum, Does.StartWith("UNVERIFIED:"));
                Assert.That(field.LinearUnit, Is.EqualTo("metre"));
                Assert.That(field.PositiveVerticalDirection, Is.EqualTo("up"));
                Assert.That(field.CellWidth, Is.EqualTo(84.55664388786084).Within(1e-9));
                Assert.That(field.CellHeight, Is.EqualTo(90.84461349204713).Within(1e-9));
                var sampleBounds = grid.GetProperty("sampleBounds");
                Assert.That(sampleBounds.GetProperty("minX").GetDouble(), Is.EqualTo(field.OriginX).Within(1e-9));
                Assert.That(sampleBounds.GetProperty("minY").GetDouble(), Is.EqualTo(field.OriginY).Within(1e-9));
                Assert.That(sampleBounds.GetProperty("maxX").GetDouble(), Is.EqualTo(field.OriginX + (field.Width - 1) * field.CellWidth).Within(1e-9));
                Assert.That(sampleBounds.GetProperty("maxY").GetDouble(), Is.EqualTo(field.OriginY + (field.Height - 1) * field.CellHeight).Within(1e-9));
            });
        }
    }

    [Test]
    public void RealHeightSamplesSupportBilinearQueriesAndFiniteSurfaceNormals()
    {
        var (field, document, _) = LoadFixture();
        using (document)
        {
            Assert.That(field.TrySampleElevation(field.OriginX, field.OriginY, out var origin), Is.True);
            Assert.That(origin, Is.EqualTo(field.SampleCell(0, 0)).Within(1e-9));

            var centreX = field.OriginX + ((field.Width - 1) * field.CellWidth / 2d);
            var centreY = field.OriginY + ((field.Height - 1) * field.CellHeight / 2d);
            Assert.That(field.TrySampleElevation(centreX, centreY, out var centre), Is.True);

            var samples = field.SnapshotElevations();
            Assert.That(centre, Is.InRange(samples.Min(), samples.Max()));
            Assert.That(samples.Min(), Is.EqualTo(1815.9).Within(0.1));
            Assert.That(samples.Max(), Is.EqualTo(2515.4).Within(0.1));

            var normal = field.GetSurfaceNormal(field.Width / 2, field.Height / 2);
            Assert.Multiple(() =>
            {
                Assert.That(double.IsFinite(normal.X), Is.True);
                Assert.That(double.IsFinite(normal.Y), Is.True);
                Assert.That(double.IsFinite(normal.Z), Is.True);
                Assert.That(normal.Z, Is.GreaterThan(0d));
            });
        }
    }

    [Test]
    public void HeightFieldRejectsSamplesOutsideTheAcquiredRasterBounds()
    {
        var (field, document, _) = LoadFixture();
        using (document)
        {
            Assert.That(field.TrySampleElevation(field.OriginX - 0.01, field.OriginY, out _), Is.False);
            Assert.That(field.TrySampleElevation(
                field.OriginX + field.Width * field.CellWidth,
                field.OriginY,
                out _), Is.False);
        }
    }

    [Test]
    public void FixtureKeepsTheUnverifiedVerticalDatumVisible()
    {
        var (_, document, _) = LoadFixture();
        using (document)
        {
            var source = document.RootElement.GetProperty("source");
            Assert.That(
                source.GetProperty("sourceVerticalDatum").GetString(),
                Does.Contain("confirmation pending"));
            Assert.That(
                document.RootElement.GetProperty("status").GetString(),
                Does.Contain("vertical-datum-confirmation-pending"));
        }
    }
}
