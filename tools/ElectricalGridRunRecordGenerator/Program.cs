using System.Text.Json;
using System.Text.Json.Nodes;
using TheSingularityWorkshop.Physics.Electricity;

if (args.Length is < 1 or > 2 || (args.Length == 2 && args[1] != "--check"))
{
    Console.Error.WriteLine("Usage: ElectricalGridRunRecordGenerator <output-directory> [--check]");
    return 2;
}

const double busVoltageVolts = 120d;
const double generationCapacityWatts = 1500d;
var baseLoads = new[]
{
    new ResistiveElectricalLoad("lighting", 24d),
    new ResistiveElectricalLoad("workshop-heater", 12d)
};
var scenarios = new[]
{
    (Id: "all-loads-enabled", Title: "All loads enabled", Loads: baseLoads),
    (Id: "heater-isolated", Title: "Workshop heater isolated", Loads: baseLoads.Select(load => load.WithEnabled(load.Id != "workshop-heater")).ToArray())
};

var outputDirectory = Path.GetFullPath(args[0]);
Directory.CreateDirectory(outputDirectory);
foreach (var scenario in scenarios)
{
    var observation = ElectricalGrid.Observe(busVoltageVolts, generationCapacityWatts, scenario.Loads);
    var record = new
    {
        schemaVersion = 1,
        modelId = "electricity.ideal-fixed-voltage-resistive-dc-grid",
        modelVersion = 1,
        status = "computed-from-physics-model",
        scenarioId = scenario.Id,
        title = scenario.Title,
        units = new { voltage = "V DC", resistance = "ohm", current = "A", power = "W" },
        definition = new { busVoltageVolts, generationCapacityWatts },
        observation = new
        {
            demandWatts = observation.DemandWatts,
            totalCurrentAmperes = observation.TotalCurrentAmperes,
            remainingCapacityWatts = observation.RemainingCapacityWatts,
            isOverloaded = observation.IsOverloaded,
            loads = observation.Loads.Select(load => new
            {
                id = load.LoadId,
                isEnabled = load.IsEnabled,
                resistanceOhms = load.ResistanceOhms,
                currentAmperes = load.CurrentAmperes,
                powerWatts = load.PowerWatts
            }).ToArray()
        },
        limitations = new[]
        {
            "Ideal fixed-voltage DC bus with independent resistive loads.",
            "No voltage droop, generator dynamics, AC behavior, protection, load shedding, thermal response, or equipment damage."
        }
    };
    var json = JsonSerializer.Serialize(record, new JsonSerializerOptions { WriteIndented = true }) + Environment.NewLine;
    var path = Path.Combine(outputDirectory, $"electrical-grid-{scenario.Id}.run.json");
    if (args.Length == 2 && args[1] == "--check")
    {
        if (!File.Exists(path) || !JsonNode.DeepEquals(JsonNode.Parse(File.ReadAllText(path)), JsonNode.Parse(json)))
        {
            Console.Error.WriteLine($"Electrical grid record does not match Physics output: {path}");
            return 1;
        }
        Console.WriteLine($"PASS: {Path.GetFileName(path)} matches ElectricalGrid.Observe.");
    }
    else
    {
        File.WriteAllText(path, json);
        Console.WriteLine($"Wrote {path}");
    }
}
return 0;
