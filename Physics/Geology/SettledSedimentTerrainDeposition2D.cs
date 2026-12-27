using System.Globalization;
using System.Text.Json;

namespace TheSingularityWorkshop.Physics.Geology;

/// <summary>Returns the immutable terrain candidate and audit totals produced by sediment deposition.</summary>
public sealed class SettledSedimentTerrainDepositionResult2D
{
    internal SettledSedimentTerrainDepositionResult2D(
        GeologicalTerrainCandidate2D candidate,
        SettledSedimentLayerGeometry2D geometry,
        double totalMassKilograms,
        double totalSolidVolumeCubicMetres,
        double totalPoreVolumeCubicMetres,
        double totalBulkVolumeCubicMetres)
    {
        Candidate = candidate;
        Geometry = geometry;
        TotalMassKilograms = totalMassKilograms;
        TotalSolidVolumeCubicMetres = totalSolidVolumeCubicMetres;
        TotalPoreVolumeCubicMetres = totalPoreVolumeCubicMetres;
        TotalBulkVolumeCubicMetres = totalBulkVolumeCubicMetres;
    }

    /// <summary>Gets the uncommitted immutable terrain revision candidate.</summary>
    public GeologicalTerrainCandidate2D Candidate { get; }
    /// <summary>Gets the exact material-resolved geometry used for the terrain update.</summary>
    public SettledSedimentLayerGeometry2D Geometry { get; }
    /// <summary>Gets the total deposited material mass, kg.</summary>
    public double TotalMassKilograms { get; }
    /// <summary>Gets the total deposited solid volume, m³.</summary>
    public double TotalSolidVolumeCubicMetres { get; }
    /// <summary>Gets the total implied pore volume, m³.</summary>
    public double TotalPoreVolumeCubicMetres { get; }
    /// <summary>Gets the total bulk deposit volume, m³.</summary>
    public double TotalBulkVolumeCubicMetres { get; }
}

/// <summary>Applies an already-settled, evidence-backed sediment layer to an immutable terrain candidate.</summary>
/// <remarks>
/// V1 treats each terrain sample as the representative centre of its corresponding plan-area cell.
/// It raises that sample by the cell's bulk deposit volume divided by cell plan area. It preserves
/// the source terrain's grid and spatial conventions, and does not compact, mix, sort, erode, or
/// displace substrate. The operation creates a candidate only; a revision store must commit it.
/// Increasing elevation must be declared as positive up. This is not a sediment transport solver.
/// </remarks>
public static class SettledSedimentTerrainDeposition2D
{
    /// <summary>Stable identity of this terrain-deposition model.</summary>
    public const string ModelIdentity = "physics.geology.settled-sediment-terrain-deposition-2d";
    /// <summary>Version of this terrain-deposition model contract.</summary>
    public const string ModelVersion = "1.0.0";
    /// <summary>Stable identity of the cell-average bulk-thickness elevation mapping.</summary>
    public const string AlgorithmIdentity = "cell-centred-bulk-thickness-addition";
    /// <summary>Stable event taxonomy identity.</summary>
    public const string EventTypeIdentity = "geology.sediment.deposition";

    /// <summary>Builds a revisioned terrain candidate without mutating the source terrain or revision store.</summary>
    public static SettledSedimentTerrainDepositionResult2D CreateCandidate(
        SettledSedimentInventory2D inventory,
        string resultRevisionId,
        string eventId,
        GeologicalTimeInterval time)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        RequireText(resultRevisionId, nameof(resultRevisionId));
        RequireText(eventId, nameof(eventId));

        var source = inventory.TerrainRevision;
        var terrain = source.Terrain;
        if (!string.Equals(terrain.LinearUnit, "m", StringComparison.Ordinal))
            throw new ArgumentException("Sediment terrain deposition requires metre-based terrain.", nameof(inventory));
        if (!string.Equals(terrain.PositiveVerticalDirection, "up", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Sediment terrain deposition requires increasing elevation to be declared as positive up.");
        if (inventory.Fractions.Count == 0)
            throw new ArgumentException("A terrain-deposition event requires at least one settled sediment fraction.", nameof(inventory));

        var geometry = SettledSedimentLayerGeometry2D.Project(inventory);
        var totalMass = Sum(inventory.Fractions.Select(fraction => fraction.MassKilograms));
        var totalSolid = Sum(geometry.SolidVolumeCubicMetresByCell);
        var totalPore = Sum(geometry.PoreVolumeCubicMetresByCell);
        var totalBulk = Sum(geometry.BulkVolumeCubicMetresByCell);

        var parameters = JsonSerializer.Serialize(new
        {
            inventorySchema = inventory.Schema,
            geometrySchema = SettledSedimentLayerGeometry2D.SchemaId,
            algorithm = AlgorithmIdentity,
            cellCount = inventory.Width * inventory.Height,
            depositedFractionCount = inventory.Fractions.Count,
            totalMassKilograms = totalMass,
            totalSolidVolumeCubicMetres = totalSolid,
            totalPoreVolumeCubicMetres = totalPore,
            totalBulkVolumeCubicMetres = totalBulk,
            verticalMapping = "sampleElevation += bulkVolume / cellPlanArea"
        });

        var geologicalEvent = new GeologicalEventRecord(
            eventId,
            EventTypeIdentity,
            time,
            source.RevisionId,
            resultRevisionId,
            ModelIdentity,
            ModelVersion,
            AlgorithmIdentity,
            ModelVersion,
            parameters,
            $"Deposited {totalMass.ToString("R", CultureInfo.InvariantCulture)} kg of settled sediment across {inventory.Fractions.Count} material/cell fractions.");

        var candidate = GeologicalTerrainCandidate2D.Create(
            source,
            resultRevisionId,
            geologicalEvent,
            sourceTerrain =>
            {
                var elevations = sourceTerrain.SnapshotElevations();
                for (var cell = 0; cell < elevations.Length; cell++)
                {
                    var next = elevations[cell] + geometry.ThicknessMetresByCell[cell];
                    if (!double.IsFinite(next))
                        throw new ArithmeticException($"Sediment deposition overflowed terrain elevation at cell {cell}; no candidate was produced.");
                    elevations[cell] = next;
                }

                return new TerrainHeightField2D(
                    sourceTerrain.Width,
                    sourceTerrain.Height,
                    sourceTerrain.CellWidth,
                    sourceTerrain.CellHeight,
                    sourceTerrain.OriginX,
                    sourceTerrain.OriginY,
                    sourceTerrain.CoordinateFrameId,
                    sourceTerrain.VerticalDatum,
                    sourceTerrain.LinearUnit,
                    sourceTerrain.PositiveVerticalDirection,
                    elevations);
            });

        return new SettledSedimentTerrainDepositionResult2D(
            candidate, geometry, totalMass, totalSolid, totalPore, totalBulk);
    }

    private static double Sum(IEnumerable<double> values)
    {
        var total = 0d;
        foreach (var value in values)
        {
            total += value;
            if (!double.IsFinite(total))
                throw new ArithmeticException("Sediment deposition total overflowed.");
        }
        return total;
    }

    private static void RequireText(string value, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("A non-empty value is required.", parameterName);
    }
}
