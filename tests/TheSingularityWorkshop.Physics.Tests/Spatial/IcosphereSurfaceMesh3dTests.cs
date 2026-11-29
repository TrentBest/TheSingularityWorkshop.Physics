using NUnit.Framework;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Spatial;

[TestFixture]
public sealed class IcosphereSurfaceMesh3dTests
{
    [TestCase(0, 12, 20)]
    [TestCase(1, 42, 80)]
    [TestCase(2, 162, 320)]
    [TestCase(3, 642, 1280)]
    public void Create_ProducesExpectedGeodesicTopology(int level, int vertices, int cells)
    {
        var mesh = IcosphereSurfaceMesh3d.Create(100d, level);

        Assert.That(mesh.VertexCount, Is.EqualTo(vertices));
        Assert.That(mesh.CellCount, Is.EqualTo(cells));
        Assert.That(mesh.TriangleIndices.Count, Is.EqualTo(cells * 3));
        Assert.That(mesh.CellNeighborIndices.Count, Is.EqualTo(cells * 3));
    }

    [Test]
    public void Create_PlacesEveryVertexOnRequestedSphere()
    {
        const double radius = 6_371_000d;
        var mesh = IcosphereSurfaceMesh3d.Create(radius, 3);

        Assert.That(mesh.Vertices.All(vertex => Math.Abs(vertex.Magnitude - radius) <= radius * 1e-12d), Is.True);
        Assert.That(mesh.CellCenterDirections.All(direction =>
            Math.Abs(direction.Magnitude - 1d) < 1e-12d), Is.True);
    }

    [Test]
    public void Create_ProducesOutwardNormalsAndThreeDistinctNeighborsPerCell()
    {
        var mesh = IcosphereSurfaceMesh3d.Create(10d, 2);

        for (var cell = 0; cell < mesh.CellCount; cell++)
        {
            Assert.That(mesh.CellOutwardNormals[cell].Dot(mesh.CellCenterDirections[cell]), Is.GreaterThan(0d));
            var neighbors = mesh.CellNeighborIndices.Skip(cell * 3).Take(3).ToArray();
            Assert.That(neighbors.Distinct().Count(), Is.EqualTo(3));
            Assert.That(neighbors.All(index => index >= 0 && index < mesh.CellCount && index != cell), Is.True);
            Assert.That(mesh.CellAreasSquareMeters[cell], Is.GreaterThan(0d));
        }
    }

    [Test]
    public void Create_CellAreasConvergeToSphereArea()
    {
        const double radius = 25d;
        var mesh = IcosphereSurfaceMesh3d.Create(radius, 4);
        var expected = 4d * Math.PI * radius * radius;

        Assert.That(mesh.CellAreasSquareMeters.Sum(), Is.EqualTo(expected).Within(expected * 1e-10d));
    }

    [Test]
    public void Create_RejectsInvalidRadiusAndExcessiveSubdivision()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => IcosphereSurfaceMesh3d.Create(0d, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => IcosphereSurfaceMesh3d.Create(1d, 8));
    }
}
