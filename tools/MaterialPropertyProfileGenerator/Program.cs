using System.Text.Json;
using TheSingularityWorkshop.Physics.Chemistry;
using TheSingularityWorkshop.Physics.Materials;

const string materialId = "fictional:constructorbots/ceramosteel";
const string sourceId = "physics-pages-illustrative-fixture";
const string sourceVersion = "1";
const string sourceReference = "fictional://physics-pages/ceramosteel";
const string licenseId = "illustrative-only";
var material = new MaterialDefinition(materialId, "Ceramosteel", "1", MaterialIdentityKind.Fictional,
    sourceId, sourceVersion, sourceReference, licenseId, PropertyEvidenceStatus.Illustrative,
    Description: "Fictional construction material used only to demonstrate the material evidence contract.");
var provenance = new PropertyProvenance(sourceId, sourceVersion, sourceReference, licenseId, PropertyEvidenceClass.Illustrative);
var conditions = new PropertyConditions(Phase: "illustrative demonstration scope", Notes: "No physical conditions are claimed.");
var facts = new[]
{
    new PropertyValueRecord(materialId, "illustrative.demo-index", PropertyValueStatus.Known, 1d, 1d, "illustrative-unit", conditions, null, provenance),
    new PropertyValueRecord(materialId, "thermal.conductivity", PropertyValueStatus.Unknown, null, null, "not-reported", conditions, null, provenance)
};
var profile = new MaterialPropertyProfile(material, "profile:fictional:constructorbots/ceramosteel", "1", facts);
var document = new
{
    schemaVersion = "1",
    fixtureKind = "fictional-illustrative-material-profile",
    material = new
    {
        id = material.MaterialId, displayName = material.DisplayName, version = material.Version,
        identityKind = material.Kind.ToString(), evidenceStatus = material.EvidenceStatus.ToString(),
        source = new { id = material.SourceId, version = material.SourceVersion, reference = material.SourceReference, license = material.LicenseId },
        description = material.Description
    },
    profile = new { id = profile.ProfileId, version = profile.Version, materialId = profile.MaterialId, materialVersion = profile.MaterialVersion },
    facts = profile.Properties.Select(fact => new
    {
        propertyId = fact.PropertyId, status = fact.Status.ToString(),
        minimumValue = fact.MinimumValue, maximumValue = fact.MaximumValue, unit = fact.Unit,
        conditions = new
        {
            temperatureKelvin = fact.Conditions.TemperatureKelvin, pressurePascals = fact.Conditions.PressurePascals,
            phase = fact.Conditions.Phase, composition = fact.Conditions.Composition,
            method = fact.Conditions.Method, notes = fact.Conditions.Notes
        },
        uncertainty = fact.Uncertainty,
        provenance = new
        {
            sourceId = fact.Provenance.SourceId, sourceVersion = fact.Provenance.SourceVersion,
            sourceReference = fact.Provenance.SourceReference, licenseId = fact.Provenance.LicenseId,
            evidenceClass = fact.Provenance.EvidenceClass.ToString()
        }
    }).ToArray(),
    limitations = new[]
    {
        "This is a fictional material identity with illustrative-only evidence.",
        "The demo index is not a physical property and has no engineering interpretation.",
        "Unknown conductivity is represented by an explicit Unknown state and null bounds, never zero.",
        "The profile does not condition-match, interpolate, estimate, reconcile sources, mix composition, or evaluate material behavior."
    }
};
var generated = JsonSerializer.Serialize(document, new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine;
if (args.Length == 0) { Console.Error.WriteLine("Usage: MaterialPropertyProfileGenerator <output.json> [--check]"); return 2; }
var outputPath = Path.GetFullPath(args[0]);
var options = args.Skip(1).ToArray();
if (options.Any(option => option != "--check") || options.Count(option => option == "--check") > 1)
{ Console.Error.WriteLine("Only one optional --check argument is supported."); return 2; }
if (options.Contains("--check", StringComparer.Ordinal))
{
    if (!File.Exists(outputPath)) { Console.Error.WriteLine($"Missing fixture: {outputPath}"); return 1; }
    using var expected = JsonDocument.Parse(File.ReadAllText(outputPath));
    using var actual = JsonDocument.Parse(generated);
    if (!JsonElement.DeepEquals(expected.RootElement, actual.RootElement))
    { Console.Error.WriteLine("Fixture differs from current Physics source output."); return 1; }
    Console.WriteLine("Material profile fixture matches validated Physics source types.");
    return 0;
}
Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
File.WriteAllText(outputPath, generated);
Console.WriteLine($"Wrote {profile.Properties.Count} validated facts for {profile.MaterialId} to {outputPath}");
return 0;
