using System.Text.Json;
using TheSingularityWorkshop.Physics.Chemistry;
using TheSingularityWorkshop.Physics.Radiation;

if (args.Length != 1)
{
    Console.Error.WriteLine("Usage: GraySurfaceAbsorptionRunRecordGenerator <output.json>");
    return 2;
}

const string sourceId = "source:fixture/broadband-lamp";
const string sourceRevision = "lamp-r3";
const string surfaceId = "surface:fixture/panel-01";
const string materialId = "material:fixture/ceramosteel-panel";
const double incidentIrradianceWattsPerSquareMeter = 850d;
const double surfaceAreaSquareMeters = 1.5d;

var sourceProvenance = new PropertyProvenance(
    "physics-pages-illustrative-source",
    "1",
    "fixture://physics-pages/gray-irradiance",
    "illustrative-only",
    PropertyEvidenceClass.Illustrative);
var absorptanceProvenance = new PropertyProvenance(
    "physics-pages-illustrative-material",
    "1",
    "fixture://physics-pages/gray-absorptance",
    "illustrative-only",
    PropertyEvidenceClass.Illustrative);
var conditions = new PropertyConditions(
    TemperatureKelvin: 293.15d,
    Phase: "solid",
    Method: "declared gray-band demonstration input",
    Notes: "Illustrative Pages fixture; not a measured or sourced material property.");
var absorptanceFact = new PropertyValueRecord(
    materialId,
    GraySurfaceAbsorption.GrayAbsorptancePropertyId,
    PropertyValueStatus.Known,
    0.24d,
    0.28d,
    GraySurfaceAbsorption.FractionUnit,
    conditions,
    0.02d,
    absorptanceProvenance);
var observation = GraySurfaceAbsorption.Calculate(
    "observation:gray-absorption/pages-001",
    sourceId,
    sourceRevision,
    surfaceId,
    materialId,
    1,
    incidentIrradianceWattsPerSquareMeter,
    surfaceAreaSquareMeters,
    sourceProvenance,
    absorptanceFact);

var sourceCommit = Environment.GetEnvironmentVariable("PHYSICS_SOURCE_REVISION") ?? "working-tree";
var document = new
{
    schemaVersion = "1",
    status = "computed-from-physics-model",
    modelId = observation.ModelId,
    sourceRevision = sourceCommit,
    units = new
    {
        irradiance = "W/m^2",
        area = "m^2",
        power = "W",
        absorptance = "1",
        temperature = "K",
        logicalTick = "tick"
    },
    inputs = new
    {
        source = new
        {
            id = observation.SourceId,
            revision = observation.SourceRevision,
            provenance = new
            {
                sourceId = observation.SourceProvenance.SourceId,
                sourceVersion = observation.SourceProvenance.SourceVersion,
                sourceReference = observation.SourceProvenance.SourceReference,
                licenseId = observation.SourceProvenance.LicenseId,
                evidenceClass = observation.SourceProvenance.EvidenceClass.ToString()
            }
        },
        surface = new { id = observation.SurfaceId, areaSquareMeters = observation.SurfaceAreaSquareMeters },
        material = new
        {
            id = observation.MaterialId,
            absorptance = new
            {
                propertyId = GraySurfaceAbsorption.GrayAbsorptancePropertyId,
                status = absorptanceFact.Status.ToString(),
                minimum = observation.MinimumAbsorptanceFraction,
                maximum = observation.MaximumAbsorptanceFraction,
                uncertainty = observation.AbsorptanceUncertainty,
                unit = GraySurfaceAbsorption.FractionUnit,
                conditions = new
                {
                    temperatureKelvin = observation.Conditions.TemperatureKelvin,
                    phase = observation.Conditions.Phase,
                    method = observation.Conditions.Method,
                    notes = observation.Conditions.Notes
                },
                provenance = new
                {
                    sourceId = observation.AbsorptanceProvenance.SourceId,
                    sourceVersion = observation.AbsorptanceProvenance.SourceVersion,
                    sourceReference = observation.AbsorptanceProvenance.SourceReference,
                    licenseId = observation.AbsorptanceProvenance.LicenseId,
                    evidenceClass = observation.AbsorptanceProvenance.EvidenceClass.ToString()
                }
            }
        },
        incidentIrradianceWattsPerSquareMeter = observation.IncidentIrradianceWattsPerSquareMeter,
        logicalTick = observation.LogicalTick
    },
    observation = new
    {
        id = observation.ObservationId,
        modelId = observation.ModelId,
        incidentPowerWatts = observation.IncidentPowerWatts,
        minimumAbsorbedPowerWatts = observation.MinimumAbsorbedPowerWatts,
        maximumAbsorbedPowerWatts = observation.MaximumAbsorbedPowerWatts
    },
    validation = new
    {
        incidentPowerMatchesAnalyticalExpectation =
            Math.Abs(observation.IncidentPowerWatts - 1275d) <= 1e-12,
        lowerBoundMatchesAnalyticalExpectation =
            Math.Abs(observation.MinimumAbsorbedPowerWatts - 306d) <= 1e-12,
        upperBoundMatchesAnalyticalExpectation =
            Math.Abs(observation.MaximumAbsorbedPowerWatts - 357d) <= 1e-12,
        sourceProvenancePreserved =
            observation.SourceProvenance.EvidenceClass == PropertyEvidenceClass.Illustrative,
        materialProvenancePreserved =
            observation.AbsorptanceProvenance.EvidenceClass == PropertyEvidenceClass.Illustrative,
        absorptanceUncertaintyPreserved = observation.AbsorptanceUncertainty == 0.02d,
        rangePreserved =
            observation.MinimumAbsorbedPowerWatts <= observation.MaximumAbsorbedPowerWatts
    },
    limitations = new[]
    {
        "Illustrative source and material inputs only; no empirical property is asserted.",
        "Incident gray irradiance is already resolved at the receiving surface.",
        "No source geometry, visibility, incidence angle, spectrum, reflection, transmission, or scattering is calculated.",
        "The unabsorbed remainder is not labeled reflected energy.",
        "No thermal state is advanced and no browser-side solver is present."
    }
};

var outputPath = Path.GetFullPath(args[0]);
Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
var json = JsonSerializer.Serialize(document, new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine;
File.WriteAllText(outputPath, json);
Console.WriteLine($"Wrote Physics-generated gray absorption observation {observation.ObservationId} to {outputPath}");
return 0;
