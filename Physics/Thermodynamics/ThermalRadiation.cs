namespace TheSingularityWorkshop.Physics.Thermodynamics;

/// <summary>
/// Calculates net thermal radiation exchange between two large, parallel, diffuse-gray surfaces.
/// </summary>
/// <remarks>
/// This pairwise model uses the Stefan-Boltzmann law with an effective emissivity for two
/// facing gray surfaces whose view factor is one. It assumes uniform surface temperatures,
/// constant hemispherical emissivities, and a transparent, non-participating gap. It does not
/// model spectral bands, atmospheric absorption/emission, reflection from a surrounding enclosure,
/// finite-surface view factors, transient surface gradients, or radiation pressure.
/// Positive power is transferred from the first surface to the second surface.
/// </remarks>
public static class ThermalRadiation
{
    /// <summary>Stefan-Boltzmann constant, W/(m²·K⁴).</summary>
    public const double StefanBoltzmannConstantWattsPerSquareMeterKelvinFourth =
        5.670374419e-8d;

    /// <summary>
    /// Calculates net radiant heat-transfer power between two facing, large parallel surfaces.
    /// </summary>
    /// <param name="firstSurfaceId">Stable identity of the first surface.</param>
    /// <param name="secondSurfaceId">Stable identity of the second surface.</param>
    /// <param name="firstTemperatureKelvin">First absolute surface temperature, in kelvin.</param>
    /// <param name="secondTemperatureKelvin">Second absolute surface temperature, in kelvin.</param>
    /// <param name="firstEmissivityFraction">First surface hemispherical emissivity, in [0, 1].</param>
    /// <param name="secondEmissivityFraction">Second surface hemispherical emissivity, in [0, 1].</param>
    /// <param name="exchangeAreaSquareMeters">Common facing exchange area, in square metres.</param>
    /// <returns>An immutable signed power observation in watts.</returns>
    public static ThermalRadiationExchangeSample CalculateParallelSurfaceExchange(
        string firstSurfaceId,
        string secondSurfaceId,
        double firstTemperatureKelvin,
        double secondTemperatureKelvin,
        double firstEmissivityFraction,
        double secondEmissivityFraction,
        double exchangeAreaSquareMeters)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(firstSurfaceId);
        ArgumentException.ThrowIfNullOrWhiteSpace(secondSurfaceId);
        if (StringComparer.Ordinal.Equals(firstSurfaceId, secondSurfaceId))
            throw new ArgumentException("The two radiating surfaces must have distinct identities.",
                nameof(secondSurfaceId));

        ValidateNonNegativeFinite(firstTemperatureKelvin, nameof(firstTemperatureKelvin));
        ValidateNonNegativeFinite(secondTemperatureKelvin, nameof(secondTemperatureKelvin));
        ValidateUnitFraction(firstEmissivityFraction, nameof(firstEmissivityFraction));
        ValidateUnitFraction(secondEmissivityFraction, nameof(secondEmissivityFraction));
        ValidatePositiveFinite(exchangeAreaSquareMeters, nameof(exchangeAreaSquareMeters));

        var effectiveEmissivity = firstEmissivityFraction == 0d || secondEmissivityFraction == 0d
            ? 0d
            : 1d / (1d / firstEmissivityFraction + 1d / secondEmissivityFraction - 1d);

        var firstTemperatureSquared = firstTemperatureKelvin * firstTemperatureKelvin;
        var secondTemperatureSquared = secondTemperatureKelvin * secondTemperatureKelvin;
        var fourthPowerDifference =
            (firstTemperatureSquared * firstTemperatureSquared)
            - (secondTemperatureSquared * secondTemperatureSquared);
        var netPower = StefanBoltzmannConstantWattsPerSquareMeterKelvinFourth
            * exchangeAreaSquareMeters * effectiveEmissivity * fourthPowerDifference;

        if (!double.IsFinite(effectiveEmissivity) || !double.IsFinite(netPower))
            throw new ArithmeticException("Thermal radiation exchange exceeded the finite numeric range.");

        return new ThermalRadiationExchangeSample(
            firstSurfaceId,
            secondSurfaceId,
            firstTemperatureKelvin,
            secondTemperatureKelvin,
            firstEmissivityFraction,
            secondEmissivityFraction,
            effectiveEmissivity,
            exchangeAreaSquareMeters,
            netPower);
    }

    private static void ValidateNonNegativeFinite(double value, string name)
    {
        if (!double.IsFinite(value) || value < 0d)
            throw new ArgumentOutOfRangeException(name, "Value must be finite and non-negative.");
    }

    private static void ValidatePositiveFinite(double value, string name)
    {
        if (!double.IsFinite(value) || value <= 0d)
            throw new ArgumentOutOfRangeException(name, "Value must be finite and positive.");
    }

    private static void ValidateUnitFraction(double value, string name)
    {
        if (!double.IsFinite(value) || value < 0d || value > 1d)
            throw new ArgumentOutOfRangeException(name, "Emissivity must be finite and within [0, 1].");
    }
}

/// <summary>Immutable signed radiant power observation between two identified surfaces.</summary>
/// <param name="FirstSurfaceId">Stable identity of the first surface.</param>
/// <param name="SecondSurfaceId">Stable identity of the second surface.</param>
/// <param name="FirstTemperatureKelvin">First surface temperature, in kelvin.</param>
/// <param name="SecondTemperatureKelvin">Second surface temperature, in kelvin.</param>
/// <param name="FirstEmissivityFraction">First surface hemispherical emissivity.</param>
/// <param name="SecondEmissivityFraction">Second surface hemispherical emissivity.</param>
/// <param name="EffectiveEmissivityFraction">Effective pairwise emissivity for the facing surfaces.</param>
/// <param name="ExchangeAreaSquareMeters">Common facing exchange area, in square metres.</param>
/// <param name="NetPowerFromFirstToSecondWatts">Signed net radiant power; positive means first to second.</param>
public sealed record ThermalRadiationExchangeSample(
    string FirstSurfaceId,
    string SecondSurfaceId,
    double FirstTemperatureKelvin,
    double SecondTemperatureKelvin,
    double FirstEmissivityFraction,
    double SecondEmissivityFraction,
    double EffectiveEmissivityFraction,
    double ExchangeAreaSquareMeters,
    double NetPowerFromFirstToSecondWatts);
