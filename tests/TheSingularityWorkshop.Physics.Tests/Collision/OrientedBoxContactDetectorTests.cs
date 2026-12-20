using NUnit.Framework;
using TheSingularityWorkshop.Physics.Collision;
using TheSingularityWorkshop.Physics.Dynamics;
using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Tests.Collision;

[TestFixture]
public sealed class OrientedBoxContactDetectorTests
{
    private static readonly Vector3d UnitHalfExtents = new(0.5d, 0.5d, 0.5d);

    [Test]
    public void Detect_FaceTouchingBoxes_ReportsUnitNormalAndZeroSeparation()
    {
        var a = Body("a", Vector3d.Zero, Quaterniond.Identity);
        var b = Body("b", new Vector3d(1d, 0d, 0d), Quaterniond.Identity);

        var contact = OrientedBoxContactDetector.Detect("a-b", a, UnitHalfExtents, b, UnitHalfExtents, 2, 0.2d);

        Assert.That(contact, Is.Not.Null);
        Assert.Multiple(() =>
        {
            Assert.That(contact!.Value.NormalFromAToB, Is.EqualTo(new Vector3d(1d, 0d, 0d)));
            Assert.That(contact.Value.SignedSeparation, Is.EqualTo(0d).Within(1e-12));
            Assert.That(contact.Value.Point, Is.EqualTo(new Vector3d(0.5d, 0.5d, 0.5d)));
            Assert.That(contact.Value.IsValid, Is.True);
        });
    }

    [Test]
    public void Detect_SeparatedBoxesWithinTolerance_ReportsPositiveGap()
    {
        var a = Body("a", Vector3d.Zero, Quaterniond.Identity);
        var b = Body("b", new Vector3d(1.05d, 0d, 0d), Quaterniond.Identity);

        var contact = OrientedBoxContactDetector.Detect("a-b", a, UnitHalfExtents, b, UnitHalfExtents, 0, 0d, 0.1d);

        Assert.That(contact, Is.Not.Null);
        Assert.That(contact!.Value.SignedSeparation, Is.EqualTo(0.05d).Within(1e-12));
    }

    [Test]
    public void Detect_SeparatedBoxesBeyondTolerance_ReturnsNull()
    {
        var a = Body("a", Vector3d.Zero, Quaterniond.Identity);
        var b = Body("b", new Vector3d(1.2d, 0d, 0d), Quaterniond.Identity);

        Assert.That(OrientedBoxContactDetector.Detect("a-b", a, UnitHalfExtents, b, UnitHalfExtents, 0, 0d, 0.1d), Is.Null);
    }

    [Test]
    public void Detect_RotatedThinBox_UsesOrientedGeometry()
    {
        var a = Body("a", Vector3d.Zero, Quaterniond.Identity);
        var angle = Math.PI / 4d;
        var rotation = new Quaterniond(Math.Cos(angle / 2d), 0d, 0d, Math.Sin(angle / 2d));
        var b = Body("b", new Vector3d(0.2d, 0.2d, 0d), rotation);
        var thin = new Vector3d(0.5d, 0.05d, 0.05d);

        var contact = OrientedBoxContactDetector.Detect("a-b", a, thin, b, thin, 0, 0d);

        Assert.That(contact, Is.Not.Null);
        Assert.That(contact!.Value.IsValid, Is.True);
        Assert.That(contact.Value.NormalFromAToB.Magnitude, Is.EqualTo(1d).Within(1e-12));
    }

    [Test]
    public void Detect_RejectsNonPositiveHalfExtentsAndSameBody()
    {
        var a = Body("a", Vector3d.Zero, Quaterniond.Identity);

        Assert.Multiple(() =>
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                OrientedBoxContactDetector.Detect("a-b", a, new Vector3d(0.5d, 0d, 0.5d),
                    Body("b", Vector3d.Zero, Quaterniond.Identity), UnitHalfExtents, 0, 0d));
            Assert.Throws<ArgumentException>(() =>
                OrientedBoxContactDetector.Detect("a-a", a, UnitHalfExtents, a, UnitHalfExtents, 0, 0d));
        });
    }

    private static RigidBodyState Body(string id, Vector3d position, Quaterniond orientation) =>
        new(id, new Pose3d(position, orientation), Vector3d.Zero, Vector3d.Zero, 0, 0d);
}
