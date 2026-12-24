namespace TheSingularityWorkshop.Physics.Spatial;

/// <summary>
/// Immutable orthonormal track-local coordinate frame for a rail route sample.
/// </summary>
/// <remarks>
/// The frame origin is in world-frame metres. Tangent points along increasing route
/// coordinate, normal points upward from the local track plane, and binormal is
/// tangent cross normal. These axes form a right-handed basis. Local coordinates
/// are (longitudinal, vertical, lateral) metres in (tangent, normal, binormal) order.
/// This type describes a frame at one sample; it does not interpolate track geometry,
/// calculate curvature, or prescribe vehicle motion.
/// </remarks>
public sealed record TrackLocalFrame
{
    /// <summary>Maximum accepted absolute basis dot product and unit-length error.</summary>
    public const double OrthonormalTolerance = 1e-9d;

    /// <summary>World-frame frame origin, in metres.</summary>
    public Vector3d Origin { get; }

    /// <summary>Unit world-frame tangent along increasing route coordinate.</summary>
    public Vector3d Tangent { get; }

    /// <summary>Unit world-frame normal pointing upward from the track plane.</summary>
    public Vector3d Normal { get; }

    /// <summary>Unit world-frame binormal equal to tangent cross normal.</summary>
    public Vector3d Binormal { get; }

    /// <summary>Creates a validated, right-handed orthonormal track frame.</summary>
    public TrackLocalFrame(
        Vector3d origin,
        Vector3d tangent,
        Vector3d normal,
        Vector3d binormal)
    {
        ValidateBasis(tangent, normal, binormal);
        Origin = origin;
        Tangent = tangent;
        Normal = normal;
        Binormal = binormal;
    }

    /// <summary>Projects a world-frame point in metres into local (tangent, normal, binormal) coordinates.</summary>
    public Vector3d ToLocalPoint(Vector3d worldPoint)
    {
        var relative = worldPoint - Origin;
        return new Vector3d(
            relative.Dot(Tangent),
            relative.Dot(Normal),
            relative.Dot(Binormal));
    }

    /// <summary>Projects a world-frame direction/vector into local (tangent, normal, binormal) components.</summary>
    public Vector3d ToLocalDirection(Vector3d worldDirection) =>
        new(
            worldDirection.Dot(Tangent),
            worldDirection.Dot(Normal),
            worldDirection.Dot(Binormal));

    /// <summary>Transforms a local (tangent, normal, binormal) point in metres into world-frame metres.</summary>
    public Vector3d ToWorldPoint(Vector3d localPoint) =>
        Origin + ToWorldDirection(localPoint);

    /// <summary>Transforms local (tangent, normal, binormal) vector components into a world-frame vector.</summary>
    public Vector3d ToWorldDirection(Vector3d localDirection) =>
        (Tangent * localDirection.X) +
        (Normal * localDirection.Y) +
        (Binormal * localDirection.Z);

    /// <summary>True when the stored basis remains right-handed and orthonormal within the declared tolerance.</summary>
    public bool IsValid => IsValidBasis(Tangent, Normal, Binormal);

    private static void ValidateBasis(Vector3d tangent, Vector3d normal, Vector3d binormal)
    {
        if (!IsValidBasis(tangent, normal, binormal))
            throw new ArgumentException(
                "Track frame axes must be unit length, mutually orthogonal, and right-handed (tangent cross normal = binormal).");
    }

    private static bool IsValidBasis(Vector3d tangent, Vector3d normal, Vector3d binormal)
    {
        try
        {
            return Math.Abs(tangent.Magnitude - 1d) <= OrthonormalTolerance &&
                Math.Abs(normal.Magnitude - 1d) <= OrthonormalTolerance &&
                Math.Abs(binormal.Magnitude - 1d) <= OrthonormalTolerance &&
                Math.Abs(tangent.Dot(normal)) <= OrthonormalTolerance &&
                Math.Abs(tangent.Dot(binormal)) <= OrthonormalTolerance &&
                Math.Abs(normal.Dot(binormal)) <= OrthonormalTolerance &&
                (tangent.Cross(normal) - binormal).Magnitude <= OrthonormalTolerance;
        }
        catch (ArithmeticException)
        {
            return false;
        }
    }
}
