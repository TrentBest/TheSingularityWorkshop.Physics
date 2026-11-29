namespace TheSingularityWorkshop.Physics.Spatial;

/// <summary>
/// Deterministic geodesic triangulation of a spherical surface, derived by subdividing an icosahedron.
/// </summary>
/// <remarks>
/// Vertices are unit directions scaled by the requested radius. Each triangle is also a regional
/// surface cell with a spherical centroid direction, spherical area, outward normal, and three
/// neighboring cell indices. This is a topology and geometric sampling primitive; it does not
/// prescribe atmospheric, terrain, climate, or rendering resolution.
/// </remarks>
public sealed class IcosphereSurfaceMesh3d
{
    private readonly Vector3d[] _vertices;
    private readonly int[] _triangleIndices;
    private readonly Vector3d[] _cellCenterDirections;
    private readonly double[] _cellAreas;
    private readonly Vector3d[] _cellNormals;
    private readonly int[] _cellNeighbors;

    /// <summary>Creates an icosphere surface with the requested radius and subdivision level.</summary>
    public static IcosphereSurfaceMesh3d Create(double radius, int subdivisionLevel)
    {
        if (!double.IsFinite(radius) || radius <= 0d)
            throw new ArgumentOutOfRangeException(nameof(radius));
        if (subdivisionLevel < 0 || subdivisionLevel > 7)
            throw new ArgumentOutOfRangeException(nameof(subdivisionLevel),
                "Subdivision level must be between zero and seven.");

        var t = (1d + Math.Sqrt(5d)) / 2d;
        var vertices = new List<Vector3d>
        {
            new(-1, t, 0), new(1, t, 0), new(-1, -t, 0), new(1, -t, 0),
            new(0, -1, t), new(0, 1, t), new(0, -1, -t), new(0, 1, -t),
            new(t, 0, -1), new(t, 0, 1), new(-t, 0, -1), new(-t, 0, 1)
        };
        for (var i = 0; i < vertices.Count; i++)
            vertices[i] = vertices[i].Normalized() * radius;

        var faces = new List<Triangle>
        {
            new(0,11,5), new(0,5,1), new(0,1,7), new(0,7,10), new(0,10,11),
            new(1,5,9), new(5,11,4), new(11,10,2), new(10,7,6), new(7,1,8),
            new(3,9,4), new(3,4,2), new(3,2,6), new(3,6,8), new(3,8,9),
            new(4,9,5), new(2,4,11), new(6,2,10), new(8,6,7), new(9,8,1)
        };
        OrientOutward(vertices, faces);

        for (var level = 0; level < subdivisionLevel; level++)
        {
            var midpointCache = new Dictionary<(int Low, int High), int>();
            var refined = new List<Triangle>(checked(faces.Count * 4));
            foreach (var face in faces)
            {
                var a = Midpoint(face.A, face.B);
                var b = Midpoint(face.B, face.C);
                var c = Midpoint(face.C, face.A);
                refined.Add(new Triangle(face.A, a, c));
                refined.Add(new Triangle(face.B, b, a));
                refined.Add(new Triangle(face.C, c, b));
                refined.Add(new Triangle(a, b, c));
            }
            faces = refined;

            int Midpoint(int first, int second)
            {
                var key = first < second ? (first, second) : (second, first);
                if (midpointCache.TryGetValue(key, out var existing))
                    return existing;
                var direction = (vertices[first] + vertices[second]).Normalized();
                var index = vertices.Count;
                vertices.Add(direction * radius);
                midpointCache.Add(key, index);
                return index;
            }
        }

        return new IcosphereSurfaceMesh3d(radius, vertices, faces);
    }

    private IcosphereSurfaceMesh3d(double radius, List<Vector3d> vertices, List<Triangle> faces)
    {
        Radius = radius;
        _vertices = vertices.ToArray();
        _triangleIndices = new int[faces.Count * 3];
        _cellCenterDirections = new Vector3d[faces.Count];
        _cellAreas = new double[faces.Count];
        _cellNormals = new Vector3d[faces.Count];
        _cellNeighbors = Enumerable.Repeat(-1, faces.Count * 3).ToArray();

        var edgeOwners = new Dictionary<(int Low, int High), (int Face, int Edge)>();
        for (var i = 0; i < faces.Count; i++)
        {
            var face = faces[i];
            var a = _vertices[face.A];
            var b = _vertices[face.B];
            var c = _vertices[face.C];
            _triangleIndices[i * 3] = face.A;
            _triangleIndices[(i * 3) + 1] = face.B;
            _triangleIndices[(i * 3) + 2] = face.C;

            var normal = (b - a).Cross(c - a).Normalized();
            _cellNormals[i] = normal;
            _cellCenterDirections[i] = (a.Normalized() + b.Normalized() + c.Normalized()).Normalized();
            _cellAreas[i] = SphericalTriangleArea(a, b, c, radius);

            Connect(face.A, face.B, i, 0);
            Connect(face.B, face.C, i, 1);
            Connect(face.C, face.A, i, 2);
        }

        for (var i = 0; i < _cellNeighbors.Length; i++)
            if (_cellNeighbors[i] < 0)
                throw new InvalidOperationException("Icosphere topology contains an unpaired edge.");

        Vertices = Array.AsReadOnly(_vertices);
        TriangleIndices = Array.AsReadOnly(_triangleIndices);
        CellCenterDirections = Array.AsReadOnly(_cellCenterDirections);
        CellAreasSquareMeters = Array.AsReadOnly(_cellAreas);
        CellOutwardNormals = Array.AsReadOnly(_cellNormals);
        CellNeighborIndices = Array.AsReadOnly(_cellNeighbors);

        void Connect(int first, int second, int faceIndex, int edgeIndex)
        {
            var key = first < second ? (first, second) : (second, first);
            if (edgeOwners.Remove(key, out var owner))
            {
                _cellNeighbors[(faceIndex * 3) + edgeIndex] = owner.Face;
                _cellNeighbors[(owner.Face * 3) + owner.Edge] = faceIndex;
            }
            else
            {
                edgeOwners.Add(key, (faceIndex, edgeIndex));
            }
        }
    }

    /// <summary>Gets the sphere radius in the caller's world units.</summary>
    public double Radius { get; }
    /// <summary>Gets unique sphere-surface vertices.</summary>
    public IReadOnlyList<Vector3d> Vertices { get; }
    /// <summary>Gets flattened outward-wound triangle vertex indices.</summary>
    public IReadOnlyList<int> TriangleIndices { get; }
    /// <summary>Gets the normalized direction from the sphere center to each cell centroid.</summary>
    public IReadOnlyList<Vector3d> CellCenterDirections { get; }
    /// <summary>Gets the spherical area of each triangular cell in squared world units.</summary>
    public IReadOnlyList<double> CellAreasSquareMeters { get; }
    /// <summary>Gets the outward normal of each triangle, parallel to cell order.</summary>
    public IReadOnlyList<Vector3d> CellOutwardNormals { get; }
    /// <summary>Gets three adjacent cell indices per cell, in AB, BC, CA edge order.</summary>
    public IReadOnlyList<int> CellNeighborIndices { get; }
    /// <summary>Gets the number of triangular surface cells.</summary>
    public int CellCount => _cellAreas.Length;
    /// <summary>Gets the subdivision level's expected vertex count.</summary>
    public int VertexCount => _vertices.Length;

    private static void OrientOutward(List<Vector3d> vertices, List<Triangle> faces)
    {
        for (var i = 0; i < faces.Count; i++)
        {
            var face = faces[i];
            var a = vertices[face.A];
            var b = vertices[face.B];
            var c = vertices[face.C];
            if ((b - a).Cross(c - a).Dot(a + b + c) < 0d)
                faces[i] = new Triangle(face.A, face.C, face.B);
        }
    }

    private static double SphericalTriangleArea(Vector3d a, Vector3d b, Vector3d c, double radius)
    {
        var ua = a.Normalized();
        var ub = b.Normalized();
        var uc = c.Normalized();
        var determinant = Math.Abs(ua.Dot(ub.Cross(uc)));
        var denominator = 1d + ua.Dot(ub) + ub.Dot(uc) + uc.Dot(ua);
        var excess = 2d * Math.Atan2(determinant, denominator);
        return excess * radius * radius;
    }

    private readonly record struct Triangle(int A, int B, int C);
}
