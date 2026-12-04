# Brush contact and deposition observation

`BrushDepositionObservation` is a deterministic, provenance-bearing record of a transfer result produced by a caller's supported brush/contact model. It is deliberately an accounting contract, not a paint-transfer solver.

## Contract

- Stable deposition, brush, contact, and substrate identities.
- A versioned `MaterialMixtureDefinition` with **mass fractions**. Mole and volume fractions are rejected because they cannot be multiplied by deposited mass without an additional conversion model.
- Substrate-local 2D position in metres and an explicit coordinate-frame identity. The frame owner must define origin and axes; the type does not silently convert world, canvas, or pixel coordinates.
- Logical step and elapsed time, plus producer model identity/version, evidence class, source/version, and validity conditions.
- Wet brush inventory before and after transfer in kg. Deposited wet-mixture mass is derived as the positive difference, so the event cannot contain contradictory independent transfer and inventory-delta values.
- Per-constituent deposited masses are derived in canonical material order from the declared mass fractions. Their sum is checked against the deposited wet-mixture mass.

## Conservation boundary

For one event, the recorded inventory accounting is:

`m_deposited = m_brush,before - m_brush,after`

For constituent (i):

`m_i,deposited = x_i,mass × m_deposited`

The constituent masses are checked to sum to the declared deposited mass within the mixture's fraction-sum tolerance, with a small absolute floor for floating-point arithmetic. This is a local transfer accounting identity; it is not a complete brush + substrate + environment system balance. A future coupled solver must account separately for material remaining on the brush, deposited on the substrate, material lost to other surfaces, and any mass exchanged with the environment.

## Explicit limitations

This observation does not calculate transfer from force, bristle deflection, contact area, stroke speed, pressure, viscosity, wetting, surface energy, porosity, or loading history. It does not model spatial spreading, film thickness, absorption, capillary uptake, evaporation, pigment migration, or drying. A caller must not label an illustrative transfer fixture as empirical paint behavior.

## Ownership and next composition

- Experiences owns authored stroke path, artist intent, and editable history.
- Physics owns the physical transfer result and its material/mass accounting.
- Visualize owns retained surface updates and pixel/image payloads.
- Renderer owns presentation.

The next defensible step is a separately validated transfer law or bounded transfer experiment whose inputs are actually supported by evidence. The observation contract can remain stable while that solver evolves; no Physics dependency on consumer projects is introduced.
