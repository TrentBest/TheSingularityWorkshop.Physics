using System.Text.Json;
using TheSingularityWorkshop.Physics.Combustion;
using TheSingularityWorkshop.Physics.Materials;

if (args.Length is < 1 or > 2 || (args.Length == 2 && args[1] != "--check"))
{
    Console.Error.WriteLine("Usage: SurfaceCombustionRunRecordGenerator <output.json> [--check]");
    return 2;
}

const double durationSeconds = 2d;
var initialCells = new[]
{
    new SurfaceCombustionCellState("hot-source", "material:illustrative-surface", 0.01d,
        0.1d, 0.1d, 500d, 0d, 0d, 1d),
    new SurfaceCombustionCellState("receiving-cell", "material:illustrative-surface", 0.01d,
        0.1d, 0.1d, 0d, 0d, 0d, 1d)
};

var parameters = new Dictionary<string, SurfaceCombustionCellParameters>(StringComparer.Ordinal)
{
    ["hot-source"] = new(0.01d, 1d, 1000d, 1000d, 10d, 300d),
    ["receiving-cell"] = new(0.01d, 1d, 1000d, 305d, 10d, 300d)
};

var conductivity = new MaterialPropertyDefinition(
    "material:illustrative-surface",
    "thermal-conductivity",
    1d,
    "W/(m*K)",
    PropertyEvidenceStatus.Illustrative,
    "surface-combustion-reference-scenario",
    "1",
    "temperature",
    "K",
    300d,
    400d,
    "Illustrative conductivity used only to exercise deterministic coupled-step accounting.");

var thermalConnections = new[]
{
    new SurfaceThermalTransportConnection(
        "hot-source", "receiving-cell", conductivity, 1d, 1d)
};

var result = SurfaceCombustionSimulationStepper.Step(
    initialCells,
    parameters,
    thermalConnections,
    [],
    [],
    durationSeconds);

var finalCells = result.FinalCells;
var initialFuel = initialCells.Sum(cell => cell.FuelMassKilograms);
var finalFuel = finalCells.Sum(cell => cell.FuelMassKilograms);
var initialOxygen = initialCells.Sum(cell => cell.OxygenMassKilograms);
var finalOxygen = finalCells.Sum(cell => cell.OxygenMassKilograms);
var initialThermalEnergy = initialCells.Sum(cell => cell.ThermalEnergyJoules);
var finalThermalEnergy = finalCells.Sum(cell => cell.ThermalEnergyJoules);
var fuelResidual = initialFuel - finalFuel - result.Combustion.TotalFuelConsumedKilograms;
var oxygenResidual = initialOxygen + result.Combustion.TotalOxygenSuppliedByBoundariesKilograms
    - finalOxygen - result.Combustion.TotalOxygenConsumedKilograms;
var heatResidual = initialThermalEnergy + result.Combustion.TotalHeatReleasedJoules - finalThermalEnergy;
var conductionResidual = result.ThermalTransport.NetEnergyChangeJoules;
var sourceRevision = Environment.GetEnvironmentVariable("PHYSICS_SOURCE_REVISION")
    ?? Environment.GetEnvironmentVariable("GITHUB_SHA")
    ?? "working-tree";

var record = new
{
    schemaVersion = 1,
    modelId = "combustion.coupled-surface-conduction-and-oxygen-limited-reaction",
    modelVersion = 1,
    status = "computed-from-physics-model",
    units = new
    {
        time = "s",
        temperature = "K",
        fuelMass = "kg",
        oxygenMass = "kg",
        thermalEnergy = "J",
        thermalConductivity = "W/(m*K)",
        thermalConductance = "W/K"
    },
    definition = new
    {
        durationSeconds,
        integrationOrder = "explicit conductive heat transport, then threshold/max-rate oxygen-limited surface reaction",
        cells = initialCells.Select(cell => new
        {
            cellId = cell.CellId,
            materialId = cell.MaterialId,
            areaSquareMeters = cell.AreaSquareMeters,
            fuelMassKilograms = cell.FuelMassKilograms,
            oxygenMassKilograms = cell.OxygenMassKilograms,
            thermalEnergyJoules = cell.ThermalEnergyJoules,
            parameters = parameters[cell.CellId]
        }),
        thermalConnections = thermalConnections.Select(connection => new
        {
            firstCellId = connection.FirstCellId,
            secondCellId = connection.SecondCellId,
            thermalConductivityWattsPerMeterKelvin = connection.ThermalConductivity.Value,
            evidenceStatus = connection.ThermalConductivity.EvidenceStatus,
            contactAreaSquareMeters = connection.ContactAreaSquareMeters,
            separationMeters = connection.SeparationMeters,
            isBlocked = connection.IsBlocked
        }),
        oxygenConnections = Array.Empty<object>(),
        oxygenBoundaries = Array.Empty<object>()
    },
    result = new
    {
        thermalTransport = new
        {
            durationSeconds = result.ThermalTransport.DurationSeconds,
            transfers = result.ThermalTransport.Transfers,
            netEnergyChangeJoules = result.ThermalTransport.NetEnergyChangeJoules
        },
        combustion = new
        {
            durationSeconds = result.Combustion.DurationSeconds,
            totalFuelConsumedKilograms = result.Combustion.TotalFuelConsumedKilograms,
            totalOxygenConsumedKilograms = result.Combustion.TotalOxygenConsumedKilograms,
            totalHeatReleasedJoules = result.Combustion.TotalHeatReleasedJoules,
            oxygenTransportResidualKilograms = result.Combustion.OxygenTransportResidualKilograms,
            totalOxygenSuppliedByBoundariesKilograms = result.Combustion.TotalOxygenSuppliedByBoundariesKilograms,
            cells = result.Combustion.Cells.Select(cell => new
            {
                cellId = cell.InitialState.CellId,
                initialTemperatureKelvin = cell.InitialTemperatureKelvin,
                finalTemperatureKelvin = cell.FinalTemperatureKelvin,
                oxygenAfterTransportKilograms = cell.OxygenAfterTransportKilograms,
                fuelConsumedKilograms = cell.FuelConsumedKilograms,
                oxygenConsumedKilograms = cell.OxygenConsumedKilograms,
                heatReleasedJoules = cell.HeatReleasedJoules,
                finalFuelMassKilograms = cell.FinalState.FuelMassKilograms,
                finalOxygenMassKilograms = cell.FinalState.OxygenMassKilograms,
                finalThermalEnergyJoules = cell.FinalState.ThermalEnergyJoules
            })
        },
        finalCells
    },
    accounting = new
    {
        initialFuelMassKilograms = initialFuel,
        finalFuelMassKilograms = finalFuel,
        fuelConsumedKilograms = result.Combustion.TotalFuelConsumedKilograms,
        fuelResidualKilograms = fuelResidual,
        initialOxygenMassKilograms = initialOxygen,
        oxygenSuppliedKilograms = result.Combustion.TotalOxygenSuppliedByBoundariesKilograms,
        finalOxygenMassKilograms = finalOxygen,
        oxygenConsumedKilograms = result.Combustion.TotalOxygenConsumedKilograms,
        oxygenResidualKilograms = oxygenResidual,
        initialThermalEnergyJoules = initialThermalEnergy,
        heatReleasedJoules = result.Combustion.TotalHeatReleasedJoules,
        finalThermalEnergyJoules = finalThermalEnergy,
        heatResidualJoules = heatResidual,
        conductionResidualJoules = conductionResidual
    },
    validation = new
    {
        allFinalCellsValid = finalCells.All(cell => cell.IsValid),
        receivingCellCrossedIgnitionThreshold = result.Combustion.Cells
            .Single(cell => cell.InitialState.CellId == "receiving-cell").InitialTemperatureKelvin >=
            parameters["receiving-cell"].IgnitionTemperatureKelvin,
        receivingCellConsumedFuel = result.Combustion.Cells
            .Single(cell => cell.InitialState.CellId == "receiving-cell").FuelConsumedKilograms > 0d,
        sourceCellDidNotReactBelowItsDeclaredThreshold = result.Combustion.Cells
            .Single(cell => cell.InitialState.CellId == "hot-source").FuelConsumedKilograms == 0d,
        fuelBalanceWithinTolerance = Math.Abs(fuelResidual) <= 1e-12d,
        oxygenBalanceWithinTolerance = Math.Abs(oxygenResidual) <= 1e-12d,
        conductionEnergyWithinTolerance = Math.Abs(conductionResidual) <= 1e-9d,
        heatBalanceWithinTolerance = Math.Abs(heatResidual) <= 1e-9d
    },
    provenance = new
    {
        repository = "TrentBest/TheSingularityWorkshop.Physics",
        sourceRevision,
        generator = "tools/SurfaceCombustionRunRecordGenerator",
        deterministicScenario = true
    },
    assumptions = new[]
    {
        "All material and reaction parameters in this fixture are illustrative, not sourced material predictions.",
        "Each cell uses a declared lumped heat capacity and reference temperature.",
        "Thermal connectivity is the one explicit edge in the fixture; no adjacency is inferred from geometry or rendering.",
        "Oxygen graph transport and ambient oxygen supply are absent in this fixture; the initial oxygen inventory limits reaction."
    },
    limitations = new[]
    {
        "The source model is a bounded CPU reference step with explicit sequential conduction followed by threshold/max-rate reaction.",
        "This record does not validate Arrhenius kinetics, reaction products, pyrolysis, gas-phase flame, convection, radiation, smoke, or fire-front propagation.",
        "The conductivity and reaction parameters are illustrative and must not be used as material-general predictions.",
        "The model does not infer physical mass or specific heat from the cell area or material identity.",
        "This is a deterministic accounting fixture, not a calibrated fire-safety or engineering prediction."
    }
};

var json = JsonSerializer.Serialize(record, new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine;
var outputPath = Path.GetFullPath(args[0]);
if (args.Length == 2)
{
    if (!File.Exists(outputPath) || !string.Equals(File.ReadAllText(outputPath), json, StringComparison.Ordinal))
    {
        Console.Error.WriteLine("Run record is missing or stale relative to the current Physics model output.");
        return 1;
    }

    Console.WriteLine("Surface combustion run record matches the current Physics model output.");
    return 0;
}

Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
File.WriteAllText(outputPath, json);
Console.WriteLine($"Wrote coupled surface-combustion record to {outputPath}");
Console.WriteLine($"Fuel residual: {fuelResidual:R} kg; oxygen residual: {oxygenResidual:R} kg; heat residual: {heatResidual:R} J.");
return 0;
