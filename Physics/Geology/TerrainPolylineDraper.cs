namespace TheSingularityWorkshop.Physics.Geology;

/// <summary>A horizontal vertex expressed in the coordinate frame of a terrain height field.</summary>
public readonly record struct TerrainPolylineVertex2D(double X, double Y);

/// <summary>A route/reference vertex sampled against a terrain surface.</summary>
/// <param name="X">Horizontal X in the height field's coordinate frame.</param>
/// <param name="Y">Horizontal Y in the height field's coordinate frame.</param>
/// <param name="HorizontalMeasure">Cumulative horizontal distance from the start, in the height field's linear unit.</param>
/// <param name="TerrainElevation">Sampled terrain elevation in the height field's vertical datum and linear unit.</param>
/// <param name="OffsetSurfaceElevation">Terrain elevation plus the requested display offset in the positive vertical direction.</param>
public sealed record TerrainDrapedPolylineVertex(
    double X,
    double Y,
    double HorizontalMeasure,
    double TerrainElevation,
    double OffsetSurfaceElevation);

/// <summary>
/// Immutable surface-draped reference polyline with explicit coordinate frame and vertical-datum provenance.
/// </summary>
/// <remarks>
/// This is a terrain-sampled geographic/reference trace, not a surveyed rail elevation profile.
/// An unverified vertical datum remains unverified in the returned result.
/// </remarks>
public sealed record TerrainDrapedPolyline(
    string CoordinateFrameId,
    string VerticalDatum,
    bool IsVerticalDatumVerified,
    string LinearUnit,
    string VerticalUnit,
    string PositiveVerticalDirection,
    double SurfaceOffset,
    int SourceVertexCount,
    double MaximumHorizontalStep,
    double HorizontalLength,
    double MinimumTerrainElevation,
    double MaximumTerrainElevation,
    IReadOnlyList<TerrainDrapedPolylineVertex> Vertices);

/// <summary>Samples a horizontal polyline against a Physics-owned terrain height field.</summary>
public static class TerrainPolylineDraper
{
    /// <summary>
    /// Samples every route vertex against the height field and returns an immutable terrain-draped trace.
    /// </summary>
    /// <param name="heightField">The authoritative terrain snapshot.</param>
    /// <param name="routeVertices">Ordered route vertices in the height field's horizontal coordinate frame.</param>
    /// <param name="coordinateFrameId">Explicit coordinate-frame identity supplied by the route source.</param>
    /// <param name="surfaceOffset">Optional display offset along the height field's positive vertical direction.</param>
    /// <param name="requireVerifiedVerticalDatum">When true, rejects fields whose datum is explicitly unverified.</param>
    /// <param name="maximumHorizontalStep">Optional maximum distance between sampled vertices; zero preserves the source vertices.</param>
    public static TerrainDrapedPolyline Drape(
        TerrainHeightField2D heightField,
        IReadOnlyList<TerrainPolylineVertex2D> routeVertices,
        string coordinateFrameId,
        double surfaceOffset = 0d,
        bool requireVerifiedVerticalDatum = false,
        double maximumHorizontalStep = 0d)
    {
        ArgumentNullException.ThrowIfNull(heightField);
        ArgumentNullException.ThrowIfNull(routeVertices);
        if (routeVertices.Count < 2)
            throw new ArgumentException("A draped polyline requires at least two ordered vertices.", nameof(routeVertices));
        if (string.IsNullOrWhiteSpace(coordinateFrameId))
            throw new ArgumentException("A coordinate-frame identity is required.", nameof(coordinateFrameId));
        if (!string.Equals(heightField.CoordinateFrameId, coordinateFrameId, StringComparison.Ordinal))
            throw new ArgumentException(
                $"Route frame '{coordinateFrameId}' does not match terrain frame '{heightField.CoordinateFrameId}'.",
                nameof(coordinateFrameId));
        if (!double.IsFinite(surfaceOffset))
            throw new ArgumentOutOfRangeException(nameof(surfaceOffset));
        if (!double.IsFinite(maximumHorizontalStep) || maximumHorizontalStep < 0d)
            throw new ArgumentOutOfRangeException(nameof(maximumHorizontalStep));

        var verticalDatumVerified =
            !heightField.VerticalDatum.StartsWith("UNVERIFIED:", StringComparison.OrdinalIgnoreCase)
            && !heightField.VerticalDatum.StartsWith("UNKNOWN", StringComparison.OrdinalIgnoreCase);
        if (requireVerifiedVerticalDatum && !verticalDatumVerified)
            throw new InvalidOperationException(
                $"Terrain vertical datum '{heightField.VerticalDatum}' is not verified.");

        var sampleVertices = maximumHorizontalStep > 0d
            ? Densify(routeVertices, maximumHorizontalStep)
            : routeVertices;
        var vertices = new TerrainDrapedPolylineVertex[sampleVertices.Count];
        var horizontalMeasure = 0d;
        var minimumElevation = double.PositiveInfinity;
        var maximumElevation = double.NegativeInfinity;
        for (var index = 0; index < sampleVertices.Count; index++)
        {
            var point = sampleVertices[index];
            if (!double.IsFinite(point.X) || !double.IsFinite(point.Y))
                throw new ArgumentException($"Route vertex {index} contains a non-finite coordinate.", nameof(routeVertices));
            if (index > 0)
            {
                var previous = sampleVertices[index - 1];
                var dx = point.X - previous.X;
                var dy = point.Y - previous.Y;
                horizontalMeasure += Math.Sqrt((dx * dx) + (dy * dy));
                if (!double.IsFinite(horizontalMeasure))
                    throw new ArithmeticException("Draped route horizontal measure overflowed.");
            }

            if (!heightField.TrySampleElevation(point.X, point.Y, out var elevation))
                throw new ArgumentOutOfRangeException(
                    nameof(routeVertices),
                    $"Route vertex {index} ({point.X:R}, {point.Y:R}) is outside the terrain height field.");

            var offsetElevation = elevation + surfaceOffset;
            if (!double.IsFinite(offsetElevation))
                throw new ArithmeticException($"Draped route vertex {index} produced a non-finite offset elevation.");
            minimumElevation = Math.Min(minimumElevation, elevation);
            maximumElevation = Math.Max(maximumElevation, elevation);
            vertices[index] = new TerrainDrapedPolylineVertex(
                point.X, point.Y, horizontalMeasure, elevation, offsetElevation);
        }

        return new TerrainDrapedPolyline(
            heightField.CoordinateFrameId,
            heightField.VerticalDatum,
            verticalDatumVerified,
            heightField.LinearUnit,
            heightField.VerticalUnit,
            heightField.PositiveVerticalDirection,
            surfaceOffset,
            routeVertices.Count,
            maximumHorizontalStep,
            horizontalMeasure,
            minimumElevation,
            maximumElevation,
            Array.AsReadOnly(vertices));
    }
    private static IReadOnlyList<TerrainPolylineVertex2D> Densify(
        IReadOnlyList<TerrainPolylineVertex2D> source,
        double maximumHorizontalStep)
    {
        const int maximumGeneratedVertices = 1_000_000;
        var result = new List<TerrainPolylineVertex2D>(source.Count);
        result.Add(source[0]);
        for (var index = 1; index < source.Count; index++)
        {
            var start = source[index - 1];
            var end = source[index];
            var dx = end.X - start.X;
            var dy = end.Y - start.Y;
            var length = Math.Sqrt((dx * dx) + (dy * dy));
            if (!double.IsFinite(length))
                throw new ArithmeticException($"Route segment {index - 1} has a non-finite horizontal length.");
            var requiredSubdivisions = Math.Ceiling(length / maximumHorizontalStep);
            if (!double.IsFinite(requiredSubdivisions) || requiredSubdivisions > maximumGeneratedVertices)
                throw new ArgumentOutOfRangeException(
                    nameof(maximumHorizontalStep),
                    $"Densification would exceed {maximumGeneratedVertices} vertices.");
            var subdivisions = Math.Max(1, (int)requiredSubdivisions);
            if ((long)result.Count + subdivisions > maximumGeneratedVertices)
                throw new ArgumentOutOfRangeException(
                    nameof(maximumHorizontalStep),
                    $"Densification would exceed {maximumGeneratedVertices} vertices.");
            for (var step = 1; step <= subdivisions; step++)
            {
                var fraction = step / (double)subdivisions;
                result.Add(new TerrainPolylineVertex2D(
                    start.X + (dx * fraction),
                    start.Y + (dy * fraction)));
            }
        }
        return result;
    }

}
