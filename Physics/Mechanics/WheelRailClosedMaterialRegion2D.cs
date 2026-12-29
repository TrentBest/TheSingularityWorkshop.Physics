using TheSingularityWorkshop.Physics.Spatial;

namespace TheSingularityWorkshop.Physics.Mechanics;

/// <summary>Classifies a point against an explicitly declared wheel/rail material region.</summary>
public enum WheelRailMaterialRegionPointLocation
{
    /// <summary>The point lies outside the declared material region.</summary>
    Outside,
    /// <summary>The point lies on the closed material boundary.</summary>
    Boundary,
    /// <summary>The point lies strictly inside the declared material region.</summary>
    Inside
}

/// <summary>An immutable simple polygon whose interior is explicitly declared as wheel or rail material.</summary>
/// <remarks>
/// Vertices define a closed boundary in the wheel/rail cross-section plane. The supplied interior witness
/// must lie strictly inside that boundary; it is not inferred from vertex winding. Reversing vertex order
/// while retaining the same witness preserves the declared material side and outward normal directions.
/// Coordinates are metres in the profile-local lateral/vertical plane. This geometry does not itself
/// calculate contact patches, penetration response, forces, loads, friction, support, or derailment.
/// </remarks>
public sealed class WheelRailClosedMaterialRegion2D
{
    private readonly IReadOnlyList<Vector2d> _vertices;
    private readonly double _signedAreaSquareMetres;

    /// <summary>Ordered vertices of the closed material boundary, without a repeated closing vertex.</summary>
    public IReadOnlyList<Vector2d> Vertices => _vertices;

    /// <summary>A caller-supplied point strictly inside the declared material.</summary>
    public Vector2d InteriorWitness { get; }

    /// <summary>Signed polygon area in square metres; its sign records boundary winding only.</summary>
    public double SignedAreaSquareMetres => _signedAreaSquareMetres;

    /// <summary>Number of boundary edges.</summary>
    public int EdgeCount => _vertices.Count;

    /// <summary>Creates a simple closed material region from an explicit boundary and interior witness.</summary>
    /// <param name="vertices">At least three distinct vertices in boundary order; do not repeat the first vertex at the end.</param>
    /// <param name="interiorWitness">A point strictly inside the polygon, declaring which side contains material.</param>
    /// <exception cref="ArgumentNullException">A required argument is null.</exception>
    /// <exception cref="ArgumentException">The boundary is repeated, degenerate, non-simple, or the witness is not strictly inside.</exception>
    /// <exception cref="ArithmeticException">Area or edge arithmetic cannot be represented as finite binary64 values.</exception>
    public WheelRailClosedMaterialRegion2D(
        IEnumerable<Vector2d> vertices,
        Vector2d interiorWitness)
    {
        ArgumentNullException.ThrowIfNull(vertices);
        var copy = vertices.ToArray();
        if (copy.Length < 3)
            throw new ArgumentException("A closed material boundary requires at least three vertices.", nameof(vertices));
        if (copy[0] == copy[^1])
            throw new ArgumentException("Do not repeat the first vertex as a closing vertex.", nameof(vertices));
        if (!Geometry2dPolygon.IsSimple(copy))
            throw new ArgumentException("The material boundary must be a simple polygon with distinct vertices and no non-adjacent touches.", nameof(vertices));

        var area = Geometry2dPolygon.SignedArea(copy);
        if (!double.IsFinite(area) || area == 0d)
            throw new ArgumentException("The material boundary must have a finite, representable, nonzero signed area.", nameof(vertices));

        if (Geometry2dPolygon.LocatePoint(copy, interiorWitness) != PointPolygonRelation2d.Inside)
            throw new ArgumentException("The interior witness must lie strictly inside the material boundary.", nameof(interiorWitness));

        _vertices = Array.AsReadOnly(copy);
        InteriorWitness = interiorWitness;
        _signedAreaSquareMetres = area;
    }

    /// <summary>Classifies a point using exact represented-coordinate polygon predicates.</summary>
    public WheelRailMaterialRegionPointLocation Locate(Vector2d point) =>
        Geometry2dPolygon.LocatePoint(_vertices, point) switch
        {
            PointPolygonRelation2d.Inside => WheelRailMaterialRegionPointLocation.Inside,
            PointPolygonRelation2d.Boundary => WheelRailMaterialRegionPointLocation.Boundary,
            _ => WheelRailMaterialRegionPointLocation.Outside
        };

    /// <summary>Returns the unit normal pointing out of the explicitly declared material region for one edge.</summary>
    /// <param name="edgeIndex">Zero-based edge index; the final edge joins the last vertex to the first.</param>
    /// <exception cref="ArgumentOutOfRangeException">The edge index is outside the boundary.</exception>
    /// <exception cref="ArithmeticException">The edge direction or unit normal cannot be represented.</exception>
    public Vector2d GetOutwardUnitNormal(int edgeIndex)
    {
        if ((uint)edgeIndex >= (uint)_vertices.Count)
            throw new ArgumentOutOfRangeException(nameof(edgeIndex));

        var start = _vertices[edgeIndex];
        var end = _vertices[(edgeIndex + 1) % _vertices.Count];
        var dx = end.X - start.X;
        var dy = end.Y - start.Y;
        if (!double.IsFinite(dx) || !double.IsFinite(dy))
            throw new ArithmeticException("The boundary edge direction is outside the finite binary64 range.");

        var scale = Math.Max(Math.Abs(dx), Math.Abs(dy));
        if (scale <= 0d)
            throw new ArithmeticException("The boundary edge length cannot be represented as a positive finite value.");
        var scaledX = dx / scale;
        var scaledY = dy / scale;
        var length = scale * Math.Sqrt((scaledX * scaledX) + (scaledY * scaledY));
        if (!double.IsFinite(length) || length <= 0d)
            throw new ArithmeticException("The boundary edge length cannot be represented as a positive finite value.");

        // The explicit interior witness establishes which side is material. Winding only
        // selects the perpendicular sign needed to point away from that validated interior.
        return _signedAreaSquareMetres > 0d
            ? new Vector2d(dy / length, -dx / length)
            : new Vector2d(-dy / length, dx / length);
    }
}
