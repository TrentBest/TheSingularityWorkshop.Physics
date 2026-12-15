using NUnit.Framework;
using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Collision;

[TestFixture]
public sealed class ContactSpaceEffectiveMassMatrixTests
{
    [Test]
    public void Create_CentralContact_MatchesScalarTranslationalInverseMass()
    {
        var a = Body("a", Vector3d.Zero, Quaterniond.Identity);
        var b = Body("b", Vector3d.Zero, Quaterniond.Identity);

        var matrix = ContactSpaceEffectiveMassMatrix.Create(
            a, 2d, Inertia(), b, 3d, Inertia(),
            Vector3d.Zero, new Vector3d(1d, 0d, 0d));

        Assert.Multiple(() =>
        {
            Assert.That(matrix.K00, Is.EqualTo(1d / 2d + 1d / 3d).Within(1e-12));
            Assert.That(matrix.K11, Is.EqualTo(1d / 2d + 1d / 3d).Within(1e-12));
            Assert.That(matrix.K22, Is.EqualTo(1d / 2d + 1d / 3d).Within(1e-12));
            Assert.That(matrix.K01, Is.EqualTo(0d).Within(1e-12));
            Assert.That(matrix.K02, Is.EqualTo(0d).Within(1e-12));
            Assert.That(matrix.K12, Is.EqualTo(0d).Within(1e-12));
        });
    }

    [Test]
    public void MultiplyAndSolve_AreMutualInversesForOffCentreAnisotropicContact()
    {
        var rotationA = new Quaterniond(Math.Cos(0.31d), 0d, 0d, Math.Sin(0.31d));
        var rotationB = new Quaterniond(Math.Cos(-0.47d), Math.Sin(-0.47d), 0d, 0d);
        var a = Body("a", new Vector3d(-0.5d, 0d, 0d), rotationA);
        var b = Body("b", new Vector3d(0.5d, 0d, 0d), rotationB);
        var matrix = ContactSpaceEffectiveMassMatrix.Create(
            a, 2d, new DiagonalInertia(2d, 3d, 5d),
            b, 4d, new DiagonalInertia(7d, 11d, 13d),
            new Vector3d(0.1d, 0.8d, 0.6d),
            new Vector3d(1d, 2d, -1d));

        var expectedImpulse = new Vector3d(0.7d, -0.4d, 1.2d);
        var velocityChange = matrix.Multiply(expectedImpulse);
        var actualImpulse = matrix.Solve(velocityChange);

        Assert.Multiple(() =>
        {
            Assert.That(actualImpulse.X, Is.EqualTo(expectedImpulse.X).Within(1e-11));
            Assert.That(actualImpulse.Y, Is.EqualTo(expectedImpulse.Y).Within(1e-11));
            Assert.That(actualImpulse.Z, Is.EqualTo(expectedImpulse.Z).Within(1e-11));
            Assert.That(Math.Abs(matrix.K01) + Math.Abs(matrix.K02) + Math.Abs(matrix.K12),
                Is.GreaterThan(1e-8), "The off-centre anisotropic fixture should exercise coupled contact axes.");
        });
    }

    [Test]
    public void Multiply_MatchesIndependentlyAppliedWorldImpulseAndPointVelocityResponse()
    {
        var rotationA = new Quaterniond(Math.Cos(0.31d), 0d, 0d, Math.Sin(0.31d));
        var rotationB = new Quaterniond(Math.Cos(-0.47d), Math.Sin(-0.47d), 0d, 0d);
        var a = Body("a", new Vector3d(-0.5d, 0.1d, -0.2d), rotationA);
        var b = Body("b", new Vector3d(0.5d, -0.2d, 0.3d), rotationB);
        var inertiaA = new DiagonalInertia(2d, 3d, 5d);
        var inertiaB = new DiagonalInertia(7d, 11d, 13d);
        var point = new Vector3d(0.1d, 0.8d, 0.6d);
        var matrix = ContactSpaceEffectiveMassMatrix.Create(
            a, 2d, inertiaA, b, 4d, inertiaB,
            point, new Vector3d(1d, 2d, -1d));
        var coordinates = new Vector3d(0.7d, -0.4d, 1.2d);

        var impulseWorld = (matrix.Normal * coordinates.X) +
            (matrix.Tangent1 * coordinates.Y) + (matrix.Tangent2 * coordinates.Z);
        var offsetA = point - a.Pose.Position;
        var offsetB = point - b.Pose.Position;
        var deltaLinearA = impulseWorld * (-1d / 2d);
        var deltaLinearB = impulseWorld * (1d / 4d);
        var deltaAngularA = ApplyInverseInertia(a, inertiaA, offsetA.Cross(impulseWorld)) * -1d;
        var deltaAngularB = ApplyInverseInertia(b, inertiaB, offsetB.Cross(impulseWorld));
        var deltaRelativePointVelocity =
            (deltaLinearB + deltaAngularB.Cross(offsetB)) -
            (deltaLinearA + deltaAngularA.Cross(offsetA));
        var independentlyCalculated = new Vector3d(
            deltaRelativePointVelocity.Dot(matrix.Normal),
            deltaRelativePointVelocity.Dot(matrix.Tangent1),
            deltaRelativePointVelocity.Dot(matrix.Tangent2));

        var actual = matrix.Multiply(coordinates);

        Assert.Multiple(() =>
        {
            Assert.That(actual.X, Is.EqualTo(independentlyCalculated.X).Within(1e-11));
            Assert.That(actual.Y, Is.EqualTo(independentlyCalculated.Y).Within(1e-11));
            Assert.That(actual.Z, Is.EqualTo(independentlyCalculated.Z).Within(1e-11));
        });
    }

    [Test]
    public void Multiply_NormalImpulse_CanProduceTangentialVelocityAtOffCentreContact()
    {
        var rotationA = new Quaterniond(Math.Cos(0.31d), 0d, 0d, Math.Sin(0.31d));
        var rotationB = new Quaterniond(Math.Cos(-0.47d), Math.Sin(-0.47d), 0d, 0d);
        var a = Body("a", new Vector3d(-0.5d, 0.1d, -0.2d), rotationA);
        var b = Body("b", new Vector3d(0.5d, -0.2d, 0.3d), rotationB);
        var matrix = ContactSpaceEffectiveMassMatrix.Create(
            a, 2d, new DiagonalInertia(2d, 3d, 5d),
            b, 4d, new DiagonalInertia(7d, 11d, 13d),
            new Vector3d(0.1d, 0.8d, 0.6d),
            new Vector3d(1d, 2d, -1d));

        var response = matrix.Multiply(new Vector3d(1d, 0d, 0d));

        Assert.That(Math.Sqrt((response.Y * response.Y) + (response.Z * response.Z)),
            Is.GreaterThan(1e-8),
            "A normal impulse at an off-centre anisotropic contact should be able to create tangential relative velocity.");
    }

    [Test]
    public void Multiply_TangentialImpulse_CanProduceNormalVelocityAtOffCentreContact()
    {
        var rotationA = new Quaterniond(Math.Cos(0.31d), 0d, 0d, Math.Sin(0.31d));
        var rotationB = new Quaterniond(Math.Cos(-0.47d), Math.Sin(-0.47d), 0d, 0d);
        var a = Body("a", new Vector3d(-0.5d, 0.1d, -0.2d), rotationA);
        var b = Body("b", new Vector3d(0.5d, -0.2d, 0.3d), rotationB);
        var matrix = ContactSpaceEffectiveMassMatrix.Create(
            a, 2d, new DiagonalInertia(2d, 3d, 5d),
            b, 4d, new DiagonalInertia(7d, 11d, 13d),
            new Vector3d(0.1d, 0.8d, 0.6d),
            new Vector3d(1d, 2d, -1d));

        var tangentImpulse = Math.Abs(matrix.K01) >= Math.Abs(matrix.K02)
            ? new Vector3d(0d, 1d, 0d)
            : new Vector3d(0d, 0d, 1d);
        var response = matrix.Multiply(tangentImpulse);

        Assert.That(Math.Abs(response.X), Is.GreaterThan(1e-8),
            "A tangential impulse at an off-centre anisotropic contact should be able to change normal relative velocity.");
    }

    [Test]
    public void Create_OffCentreContact_ProducesSymmetricPositiveDefiniteOperator()
    {
        var a = Body("a", new Vector3d(-0.5d, 0d, 0d), Quaterniond.Identity);
        var b = Body("b", new Vector3d(0.5d, 0d, 0d), Quaterniond.Identity);
        var matrix = ContactSpaceEffectiveMassMatrix.Create(
            a, 1.5d, new DiagonalInertia(1d, 2d, 3d),
            b, 2.5d, new DiagonalInertia(4d, 5d, 6d),
            new Vector3d(0.2d, 0.7d, -0.4d),
            new Vector3d(1d, 0.3d, -0.2d));

        var probe = new Vector3d(0.3d, -0.8d, 1.1d);
        var response = matrix.Multiply(probe);
        var energy = probe.Dot(response);
        var recovered = matrix.Solve(response);

        Assert.Multiple(() =>
        {
            Assert.That(energy, Is.GreaterThan(0d));
            var axisN = new Vector3d(1d, 0d, 0d);
            var axisT = new Vector3d(0d, 1d, 0d);
            Assert.That(axisN.Dot(matrix.Multiply(axisT)),
                Is.EqualTo(axisT.Dot(matrix.Multiply(axisN))).Within(1e-12),
                "The effective-mass operator must be symmetric.");
            Assert.That(recovered.X, Is.EqualTo(probe.X).Within(1e-11));
            Assert.That(recovered.Y, Is.EqualTo(probe.Y).Within(1e-11));
            Assert.That(recovered.Z, Is.EqualTo(probe.Z).Within(1e-11));
        });
    }

    [Test]
    public void Create_FullSymmetricInertia_ProducesPositiveDefiniteContactOperator()
    {
        var a = Body("a", new Vector3d(-0.5d, 0.1d, -0.2d),
            new Quaterniond(Math.Cos(0.31d), 0d, 0d, Math.Sin(0.31d)));
        var b = Body("b", new Vector3d(0.5d, -0.2d, 0.3d),
            new Quaterniond(Math.Cos(-0.47d), Math.Sin(-0.47d), 0d, 0d));
        var matrix = ContactSpaceEffectiveMassMatrix.Create(
            a, 2d, new SymmetricInertiaTensor(2d, 3d, 5d, 0.2d, 0.1d, -0.15d),
            b, 4d, new SymmetricInertiaTensor(7d, 11d, 13d, -0.3d, 0.2d, 0.1d),
            new Vector3d(0.1d, 0.8d, 0.6d),
            new Vector3d(1d, 2d, -1d));
        var diagonalOnly = ContactSpaceEffectiveMassMatrix.Create(
            a, 2d, new DiagonalInertia(2d, 3d, 5d),
            b, 4d, new DiagonalInertia(7d, 11d, 13d),
            new Vector3d(0.1d, 0.8d, 0.6d),
            new Vector3d(1d, 2d, -1d));

        var probe = new Vector3d(0.3d, -0.8d, 1.1d);
        var response = matrix.Multiply(probe);
        var recovered = matrix.Solve(response);

        Assert.Multiple(() =>
        {
            Assert.That(probe.Dot(response), Is.GreaterThan(0d));
            Assert.That(Math.Abs(matrix.K01 - diagonalOnly.K01) +
                Math.Abs(matrix.K02 - diagonalOnly.K02) +
                Math.Abs(matrix.K12 - diagonalOnly.K12), Is.GreaterThan(1e-8),
                "Products of inertia must influence the contact-space operator.");
            Assert.That(recovered.X, Is.EqualTo(probe.X).Within(1e-10));
            Assert.That(recovered.Y, Is.EqualTo(probe.Y).Within(1e-10));
            Assert.That(recovered.Z, Is.EqualTo(probe.Z).Within(1e-10));
        });
    }

    [Test]
    public void Vector3d_RejectsNonFiniteContactGeometry()
    {
        var a = Body("a", Vector3d.Zero, Quaterniond.Identity);
        var b = Body("b", Vector3d.Zero, Quaterniond.Identity);
        var inertia = Inertia();

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => ContactSpaceEffectiveMassMatrix.Create(
                a, 1d, inertia, b, 1d, inertia,
                new Vector3d(double.NaN, 0d, 0d), new Vector3d(1d, 0d, 0d)));
            Assert.Throws<ArgumentOutOfRangeException>(() => ContactSpaceEffectiveMassMatrix.Create(
                a, 1d, inertia, b, 1d, inertia,
                Vector3d.Zero, new Vector3d(double.PositiveInfinity, 0d, 0d)));
        });
    }

    [Test]
    public void Vector3d_RejectsNonFiniteImpulseCoordinates()
    {
        var a = Body("a", Vector3d.Zero, Quaterniond.Identity);
        var b = Body("b", Vector3d.Zero, Quaterniond.Identity);
        var matrix = ContactSpaceEffectiveMassMatrix.Create(
            a, 1d, Inertia(), b, 1d, Inertia(),
            Vector3d.Zero, new Vector3d(1d, 0d, 0d));

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                matrix.Multiply(new Vector3d(double.NaN, 0d, 0d)));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                matrix.Solve(new Vector3d(0d, double.PositiveInfinity, 0d)));
        });
    }

    private static Vector3d ApplyInverseInertia(
        RigidBodyState body, IRigidBodyInertia inertia, Vector3d angularImpulseWorld)
    {
        var orientation = body.Pose.Orientation.Normalized();
        var bodyImpulse = orientation.Conjugate().Rotate(angularImpulseWorld);
        return orientation.Rotate(inertia.Solve(bodyImpulse));
    }

    private static RigidBodyState Body(string id, Vector3d position, Quaterniond orientation) =>
        new(id, new Pose3d(position, orientation), Vector3d.Zero, Vector3d.Zero, 0, 0d);

    private static DiagonalInertia Inertia() => new(1d, 1d, 1d);
}
