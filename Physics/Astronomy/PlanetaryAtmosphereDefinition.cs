namespace TheSingularityWorkshop.Physics.Astronomy;

/// <summary>A constituent of a well-mixed ideal-gas atmosphere.</summary>
/// <param name="SpeciesId">Stable chemical/species identity.</param>
/// <param name="MolarMassKilogramsPerMole">Molar mass in kg/mol.</param>
/// <param name="MoleFraction">Mole fraction in the mixture, from zero to one.</param>
public sealed record AtmosphericConstituent(
    string SpeciesId,
    double MolarMassKilogramsPerMole,
    double MoleFraction)
{
    /// <summary>Validates the constituent's identity and physical values.</summary>
    public AtmosphericConstituent EnsureValid()
    {
        if (string.IsNullOrWhiteSpace(SpeciesId))
            throw new ArgumentException("A stable species ID is required.", nameof(SpeciesId));
        if (!double.IsFinite(MolarMassKilogramsPerMole) || MolarMassKilogramsPerMole <= 0d)
            throw new ArgumentOutOfRangeException(nameof(MolarMassKilogramsPerMole));
        if (!double.IsFinite(MoleFraction) || MoleFraction < 0d || MoleFraction > 1d)
            throw new ArgumentOutOfRangeException(nameof(MoleFraction));
        return this;
    }
}

/// <summary>Immutable spherical planet and well-mixed, ideal-gas atmospheric boundary conditions.</summary>
/// <remarks>
/// This is a deterministic first-order planetary atmosphere model, not a global climate solver.
/// Gravity is derived from the planet's mass and radius using Newtonian spherical symmetry.
/// Temperature follows a caller-declared linear lapse rate with a lower temperature bound.
/// Pressure is integrated hydrostatically with fourth-order Runge-Kutta steps and the ideal-gas
/// equation of state. Composition is well mixed and does not yet diffuse, condense, escape, or
/// react. Rotation, latitude, weather, terrain elevation, tides, stellar heating, and winds are
/// intentionally not inferred by this radial reference profile.
/// </remarks>
public sealed class PlanetaryAtmosphereDefinition
{
    /// <summary>Universal molar gas constant, J/(mol K).</summary>
    public const double UniversalGasConstantJoulesPerMoleKelvin = 8.31446261815324d;

    /// <summary>Planet mass in kilograms.</summary>
    public double PlanetMassKilograms { get; }
    /// <summary>Mean spherical planet radius in metres.</summary>
    public double PlanetRadiusMeters { get; }
    /// <summary>Gravitational constant in m³/(kg s²).</summary>
    public double GravitationalConstant { get; }
    /// <summary>Surface pressure in pascals.</summary>
    public double SurfacePressurePascals { get; }
    /// <summary>Surface temperature in kelvin.</summary>
    public double SurfaceTemperatureKelvin { get; }
    /// <summary>Temperature lapse rate in kelvin per metre.</summary>
    public double TemperatureLapseRateKelvinPerMeter { get; }
    /// <summary>Minimum temperature used by the declared lapse-rate profile, in kelvin.</summary>
    public double MinimumTemperatureKelvin { get; }
    /// <summary>Normalized, stable-ID-sorted atmospheric composition.</summary>
    public IReadOnlyList<AtmosphericConstituent> Composition { get; }
    /// <summary>Mixture mean molar mass in kg/mol.</summary>
    public double MeanMolarMassKilogramsPerMole { get; }

    /// <summary>Creates a spherical planet and a well-mixed ideal-gas atmosphere.</summary>
    public PlanetaryAtmosphereDefinition(
        double planetMassKilograms,
        double planetRadiusMeters,
        double surfacePressurePascals,
        double surfaceTemperatureKelvin,
        IEnumerable<AtmosphericConstituent> composition,
        double gravitationalConstant = 6.67430e-11d,
        double temperatureLapseRateKelvinPerMeter = -0.0065d,
        double minimumTemperatureKelvin = 120d)
    {
        ValidatePositive(planetMassKilograms, nameof(planetMassKilograms));
        ValidatePositive(planetRadiusMeters, nameof(planetRadiusMeters));
        ValidatePositive(surfacePressurePascals, nameof(surfacePressurePascals));
        ValidatePositive(surfaceTemperatureKelvin, nameof(surfaceTemperatureKelvin));
        ValidatePositive(gravitationalConstant, nameof(gravitationalConstant));
        ValidatePositive(minimumTemperatureKelvin, nameof(minimumTemperatureKelvin));
        if (!double.IsFinite(temperatureLapseRateKelvinPerMeter))
            throw new ArgumentOutOfRangeException(nameof(temperatureLapseRateKelvinPerMeter));

        ArgumentNullException.ThrowIfNull(composition);
        var constituents = composition.Select(item =>
        {
            ArgumentNullException.ThrowIfNull(item);
            return item.EnsureValid();
        }).OrderBy(item => item.SpeciesId, StringComparer.Ordinal).ToArray();
        if (constituents.Length == 0)
            throw new ArgumentException("At least one atmospheric constituent is required.", nameof(composition));
        for (var i = 1; i < constituents.Length; i++)
            if (StringComparer.Ordinal.Equals(constituents[i - 1].SpeciesId, constituents[i].SpeciesId))
                throw new ArgumentException("Atmospheric species IDs must be unique.", nameof(composition));

        var fractionSum = constituents.Sum(item => item.MoleFraction);
        if (!double.IsFinite(fractionSum) || Math.Abs(fractionSum - 1d) > 1e-9d)
            throw new ArgumentException("Atmospheric mole fractions must sum to one within 1e-9.", nameof(composition));

        PlanetMassKilograms = planetMassKilograms;
        PlanetRadiusMeters = planetRadiusMeters;
        SurfacePressurePascals = surfacePressurePascals;
        SurfaceTemperatureKelvin = surfaceTemperatureKelvin;
        GravitationalConstant = gravitationalConstant;
        TemperatureLapseRateKelvinPerMeter = temperatureLapseRateKelvinPerMeter;
        MinimumTemperatureKelvin = minimumTemperatureKelvin;
        Composition = Array.AsReadOnly(constituents);
        MeanMolarMassKilogramsPerMole = constituents.Sum(
            item => item.MolarMassKilogramsPerMole * item.MoleFraction);
    }

    /// <summary>Samples the radial atmospheric state at an altitude above the mean spherical surface.</summary>
    public PlanetaryAtmosphereSample Sample(double altitudeMeters, double integrationStepMeters = 250d)
    {
        if (!double.IsFinite(altitudeMeters) || altitudeMeters < 0d)
            throw new ArgumentOutOfRangeException(nameof(altitudeMeters));
        ValidatePositive(integrationStepMeters, nameof(integrationStepMeters));

        var temperature = TemperatureAt(altitudeMeters);
        var pressure = SurfacePressurePascals;
        var requestedSteps = Math.Ceiling(altitudeMeters / integrationStepMeters);
        if (!double.IsFinite(requestedSteps) || requestedSteps > 2_000_000d)
            throw new ArgumentOutOfRangeException(nameof(altitudeMeters), "Requested altitude requires too many integration steps.");
        var stepCount = (int)requestedSteps;
        var step = stepCount == 0 ? 0d : altitudeMeters / stepCount;
        var height = 0d;

        for (var i = 0; i < stepCount; i++)
        {
            var k1 = PressureDerivative(height, pressure);
            var k2 = PressureDerivative(height + step * 0.5d, pressure + step * k1 * 0.5d);
            var k3 = PressureDerivative(height + step * 0.5d, pressure + step * k2 * 0.5d);
            var k4 = PressureDerivative(height + step, pressure + step * k3);
            pressure += step * (k1 + (2d * k2) + (2d * k3) + k4) / 6d;
            height += step;
            if (!double.IsFinite(pressure) || pressure < 0d)
                throw new ArithmeticException("Hydrostatic integration produced an invalid pressure.");
        }

        var gravity = SurfaceGravityMetersPerSecondSquared(altitudeMeters);
        var specificGasConstant = UniversalGasConstantJoulesPerMoleKelvin / MeanMolarMassKilogramsPerMole;
        var density = pressure / (specificGasConstant * temperature);
        var numberDensity = pressure / (UniversalGasConstantJoulesPerMoleKelvin * temperature)
            * 6.02214076e23d;
        var scaleHeight = specificGasConstant * temperature / gravity;

        return new PlanetaryAtmosphereSample(
            altitudeMeters, gravity, temperature, pressure, density, numberDensity,
            MeanMolarMassKilogramsPerMole, scaleHeight, Composition);
    }

    /// <summary>Returns spherical Newtonian gravity magnitude at altitude, in m/s².</summary>
    public double SurfaceGravityMetersPerSecondSquared(double altitudeMeters)
    {
        if (!double.IsFinite(altitudeMeters) || altitudeMeters < 0d)
            throw new ArgumentOutOfRangeException(nameof(altitudeMeters));
        var radius = PlanetRadiusMeters + altitudeMeters;
        return GravitationalConstant * PlanetMassKilograms / (radius * radius);
    }

    private double TemperatureAt(double altitudeMeters) =>
        Math.Max(MinimumTemperatureKelvin,
            SurfaceTemperatureKelvin + (TemperatureLapseRateKelvinPerMeter * altitudeMeters));

    private double PressureDerivative(double altitudeMeters, double pressurePascals)
    {
        var temperature = TemperatureAt(altitudeMeters);
        var gravity = SurfaceGravityMetersPerSecondSquared(altitudeMeters);
        return -pressurePascals * MeanMolarMassKilogramsPerMole * gravity
            / (UniversalGasConstantJoulesPerMoleKelvin * temperature);
    }

    private static void ValidatePositive(double value, string name)
    {
        if (!double.IsFinite(value) || value <= 0d)
            throw new ArgumentOutOfRangeException(name, "Value must be finite and positive.");
    }
}

/// <summary>Thermodynamic and gravitational state sampled from a planetary atmosphere.</summary>
public sealed record PlanetaryAtmosphereSample(
    double AltitudeMeters,
    double GravityMetersPerSecondSquared,
    double TemperatureKelvin,
    double PressurePascals,
    double MassDensityKilogramsPerCubicMeter,
    double MolecularNumberDensityPerCubicMeter,
    double MeanMolarMassKilogramsPerMole,
    double PressureScaleHeightMeters,
    IReadOnlyList<AtmosphericConstituent> Composition);
