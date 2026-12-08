using NUnit.Framework;
using TheSingularityWorkshop.Physics.Chemistry;
using TheSingularityWorkshop.Physics.Materials;

namespace TheSingularityWorkshop.Physics.Tests.Materials;

[TestFixture]
public sealed class MaterialPropertyProfileTests
{
    private static MaterialDefinition CreateMaterial() =>
        new(
            "material:workshop/test-alloy",
            "Test alloy",
            "2",
            MaterialIdentityKind.Alloy,
            "workshop-test-fixture",
            "1",
            "fixture:material/test-alloy",
            "test-only",
            PropertyEvidenceStatus.Illustrative,
            Description: "Illustrative test identity; not an empirical alloy.");

    private static PropertyValueRecord CreateFact(
        string propertyId = "thermal.conductivity",
        PropertyValueStatus status = PropertyValueStatus.Known,
        double? minimum = 12d,
        double? maximum = 12d,
        double? temperature = 293.15d,
        double? relativeHumidity = null) =>
        new(
            "material:workshop/test-alloy",
            propertyId,
            status,
            minimum,
            maximum,
            "fixture-unit",
            new PropertyConditions(
                TemperatureKelvin: temperature,
                RelativeHumidityFraction: relativeHumidity),
            0.5d,
            new PropertyProvenance(
                "workshop-test-fixture",
                "1",
                "fixture:property/test-alloy",
                "test-only",
                PropertyEvidenceClass.Illustrative));

    [Test]
    public void ProfileCapturesMaterialIdentityVersionAndValidatedFacts()
    {
        var profile = new MaterialPropertyProfile(
            CreateMaterial(), "profile:workshop/test-alloy/thermal", "1",
            [CreateFact()]);

        Assert.That(profile.MaterialId, Is.EqualTo("material:workshop/test-alloy"));
        Assert.That(profile.MaterialVersion, Is.EqualTo("2"));
        Assert.That(profile.ProfileId, Is.EqualTo("profile:workshop/test-alloy/thermal"));
        Assert.That(profile.Version, Is.EqualTo("1"));
        Assert.That(profile.Properties, Has.Count.EqualTo(1));
        Assert.That(profile.Properties[0].MinimumValue, Is.EqualTo(12d));
    }

    [Test]
    public void ProfileRejectsFactsForAnotherSubject()
    {
        var fact = CreateFact() with { SubjectId = "material:other" };

        Assert.Throws<ArgumentException>(() =>
            new MaterialPropertyProfile(CreateMaterial(), "profile:test", "1", [fact]));
    }

    [Test]
    public void ProfileRejectsInvalidPropertyFacts()
    {
        var fact = CreateFact() with { Unit = "" };

        Assert.Throws<ArgumentException>(() =>
            new MaterialPropertyProfile(CreateMaterial(), "profile:test", "1", [fact]));
    }

    [Test]
    public void ProfileRejectsDuplicatePropertyAndConditionPairs()
    {
        Assert.Throws<ArgumentException>(() =>
            new MaterialPropertyProfile(
                CreateMaterial(), "profile:test", "1",
                [CreateFact(), CreateFact() with
                {
                    Provenance = new PropertyProvenance(
                        "other-source", "1", "fixture:other", "test-only",
                        PropertyEvidenceClass.Illustrative)
                }]));
    }

    [Test]
    public void ProfileAllowsSamePropertyAtDifferentConditions()
    {
        var profile = new MaterialPropertyProfile(
            CreateMaterial(), "profile:test", "1",
            [
                CreateFact(temperature: 293.15d),
                CreateFact(minimum: 14d, maximum: 14d, temperature: 373.15d)
            ]);

        Assert.That(profile.Properties, Has.Count.EqualTo(2));
        Assert.That(profile.Properties[0].Conditions.TemperatureKelvin, Is.EqualTo(293.15d));
        Assert.That(profile.Properties[1].Conditions.TemperatureKelvin, Is.EqualTo(373.15d));
    }

    [Test]
    public void ProfileAllowsSameTemperatureAtDifferentHumidityAndOrdersItDeterministically()
    {
        var profile = new MaterialPropertyProfile(
            CreateMaterial(), "profile:test", "1",
            [
                CreateFact(relativeHumidity: 0.5d),
                CreateFact(minimum: 14d, maximum: 14d, relativeHumidity: 0d)
            ]);

        Assert.That(profile.Properties, Has.Count.EqualTo(2));
        Assert.That(profile.Properties[0].Conditions.RelativeHumidityFraction, Is.EqualTo(0d));
        Assert.That(profile.Properties[1].Conditions.RelativeHumidityFraction, Is.EqualTo(0.5d));
    }

    [Test]
    public void ProfilePreservesExplicitUnknownStateInsteadOfInventingZero()
    {
        var unknown = CreateFact(
            status: PropertyValueStatus.Unknown,
            minimum: null,
            maximum: null);
        var profile = new MaterialPropertyProfile(
            CreateMaterial(), "profile:test", "1", [unknown]);

        Assert.That(profile.Properties[0].Status, Is.EqualTo(PropertyValueStatus.Unknown));
        Assert.That(profile.Properties[0].MinimumValue, Is.Null);
        Assert.That(profile.Properties[0].MaximumValue, Is.Null);
    }

    [Test]
    public void ProfileCanonicalizesFactOrder()
    {
        var conductivity = CreateFact("thermal.conductivity");
        var density = CreateFact("mechanical.density", minimum: 7800d, maximum: 7800d);
        var profile = new MaterialPropertyProfile(
            CreateMaterial(), "profile:test", "1", [conductivity, density]);

        Assert.That(profile.Properties.Select(fact => fact.PropertyId),
            Is.EqualTo(new[] { "mechanical.density", "thermal.conductivity" }));
    }

    [Test]
    public void ProfileRequiresAtLeastOneExplicitFact()
    {
        Assert.Throws<ArgumentException>(() =>
            new MaterialPropertyProfile(
                CreateMaterial(), "profile:test", "1",
                Array.Empty<PropertyValueRecord>()));
    }

    [Test]
    public void ProfileRejectsInvalidMaterialIdentity()
    {
        var invalid = CreateMaterial() with { MaterialId = "" };

        Assert.Throws<ArgumentException>(() =>
            new MaterialPropertyProfile(invalid, "profile:test", "1", [CreateFact()]));
    }

    [Test]
    public void ExposedFactsCannotBeMutatedThroughTheProfile()
    {
        var profile = new MaterialPropertyProfile(
            CreateMaterial(), "profile:test", "1", [CreateFact()]);
        var facts = (IList<PropertyValueRecord>)profile.Properties;

        Assert.Throws<NotSupportedException>(() => facts[0] = CreateFact("other.property"));
    }
}
