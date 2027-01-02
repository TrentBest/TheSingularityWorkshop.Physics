using NUnit.Framework;
using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Collision;

[TestFixture]
public sealed class FixedSurfaceContactSpaceEffectiveMassMatrixTests
{
    [Test]
    public void Create_CentralContact_ContainsOnlyDynamicBodyInverseMass()
    {
        var body = Body(Vector3d.Zero, Quaterniond.Identity);
        var matrix = FixedSurfaceContactSpaceEffectiveMassMatrix.Create(
            body, 4d, new DiagonalInertia(2d, 3d, 5d),
            Vector3d.Zero, new Vector3d(1d, 0d, 0d));

        Assert.Multiple(() =>
        {
            Assert.That(matrix.K00, Is.EqualTo(0.25d).Within(1e-12));
            Assert.That(matrix.K11, Is.EqualTo(0.25d).Within(1e-12));
            Assert.That(matrix.K22, Is.EqualTo(0.25d).Within(1e-12));
            Assert.That(matrix.K01, Is.EqualTo(0d).Within(1e-12));
            Assert.That(matrix.K02, Is.EqualTo(0d).Within(1e-12));
            Assert.That(matrix.K12, Is.EqualTo(0d).Within(1e-12));
        });
    }

    [Test]
    public void MultiplyAndSolve_AreMutualInversesForOffCentreContact()
    {
        var body = Body(new Vector3d(0.4d, -0.2d, 0.3d),
            new Quaterniond(Math.Cos(0.31d), 0d, 0d, Math.Sin(0.31d)));
        var matrix = FixedSurfaceContactSpaceEffectiveMassMatrix.Create(
            body, 3d, new DiagonalInertia(2d, 5d, 7d),
            new Vector3d(0.1d, 0.8d, 0.6d),
            new Vector3d(1d, 2d, -1d).Normalized());
        var expected = new Vector3d(0.7d, -0.4d, 1.2d);
        var recovered = matrix.Solve(matrix.Multiply(expected));

        Assert.Multiple(() =>
        {
            Assert.That(recovered.X, Is.EqualTo(expected.X).Within(1e-11));
            Assert.That(recovered.Y, Is.EqualTo(expected.Y).Within(1e-11));
            Assert.That(recovered.Z, Is.EqualTo(expected.Z).Within(1e-11));
            Assert.That(Math.Abs(matrix.K01) + Math.Abs(matrix.K02) + Math.Abs(matrix.K12),
                Is.GreaterThan(1e-8));
        });
    }

    private static RigidBodyState Body(Vector3d position, Quaterniond orientation) =>
        new("dynamic", new Pose3d(position, orientation),
            Vector3d.Zero, Vector3d.Zero, 0, 0d);
}