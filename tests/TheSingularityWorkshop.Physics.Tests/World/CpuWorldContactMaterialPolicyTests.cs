using NUnit.Framework;
using TheSingularityWorkshop.Physics.Spatial;
using TheSingularityWorkshop.Physics.World;

namespace TheSingularityWorkshop.Physics.Tests.World;

[TestFixture]
public sealed class CpuWorldContactMaterialPolicyTests
{
    [Test]
    public void ContactIdentity_IsStableForEitherBodyEnumerationOrder()
    {
        var forward = CpuWorldContactMaterialAssignment.CreateContactId("body-a", "body-b");
        var reverse = CpuWorldContactMaterialAssignment.CreateContactId("body-b", "body-a");

        Assert.That(forward, Is.EqualTo(reverse));
        Assert.That(forward, Is.EqualTo("6:body-a6:body-b"));
    }

    [Test]
    public void HomogeneousSolidSphere_UsesTwoFifthsMassRadiusSquared()
    {
        var inertia = CpuWorldSphereInertia.HomogeneousSolidSphere(5d, 0.2d);
        var expected = 0.4d * 5d * 0.2d * 0.2d;

        Assert.Multiple(() =>
        {
            Assert.That(inertia.Ixx, Is.EqualTo(expected).Within(1e-15));
            Assert.That(inertia.Iyy, Is.EqualTo(expected).Within(1e-15));
            Assert.That(inertia.Izz, Is.EqualTo(expected).Within(1e-15));
        });
    }

    [TestCase(0d, 1d)]
    [TestCase(1d, 0d)]
    [TestCase(double.NaN, 1d)]
    [TestCase(1d, double.PositiveInfinity)]
    public void HomogeneousSolidSphere_RejectsInvalidMassOrRadius(double mass, double radius)
    {
        Assert.Throws<System.ArgumentOutOfRangeException>(
            () => CpuWorldSphereInertia.HomogeneousSolidSphere(mass, radius));
    }

    [Test]
    public void HomogeneousSolidSphere_RejectsInertiaOverflow()
    {
        Assert.Throws<System.ArithmeticException>(
            () => CpuWorldSphereInertia.HomogeneousSolidSphere(double.MaxValue, 2d));
    }
}
