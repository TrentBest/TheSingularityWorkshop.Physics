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
    string PositiveVerticalDirection,
    double SurfaceOffset,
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
    public static TerrainDrapedPolyline Drape(
        TerrainHeightField2D heightField,
        IReadOnlyList<TerrainPolylineVertex2D> routeVertices,
        string coordinateFrameId,
        double surfaceOffset = 0d,
        bool requireVerifiedVerticalDatum = false)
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

        var verticalDatumVerified =
            !heightField.VerticalDatum.StartsWith("UNVERIFIED:", StringComparison.OrdinalIgnoreCase)
            && !heightField.VerticalDatum.StartsWith("UNKNOWN", StringComparison.OrdinalIgnoreCase);
        if (requireVerifiedVerticalDatum && !verticalDatumVerified)
            throw new InvalidOperationException(
                $"Terrain vertical datum '{heightField.VerticalDatum}' is not verified.");

        var vertices = new TerrainDrapedPolylineVertex[routeVertices.Count];
        var horizontalMeasure = 0d;
        var minimumElevation = double.PositiveInfinity;
        var maximumElevation = double.NegativeInfinity;
        for (var index = 0; index < routeVertices.Count; index++)
        {
            var point = routeVertices[index];
            if (!double.IsFinite(point.X) || !double.IsFinite(point.Y))
                throw new ArgumentException($"Route vertex {index} contains a non-finite coordinate.", nameof(routeVertices));
            if (index > 0)
            {
                var previous = routeVertices[index - 1];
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
            heightField.PositiveVerticalDirection,
            surfaceOffset,
            horizontalMeasure,
            minimumElevation,
            maximumElevation,
            Array.AsReadOnly(vertices));
    }
}
