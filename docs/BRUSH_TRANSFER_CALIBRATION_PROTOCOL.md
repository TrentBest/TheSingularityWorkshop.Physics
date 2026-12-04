# Brush transfer calibration protocol

**Status:** proposed measurement protocol; no experiment has been performed and no transfer coefficients are asserted.

This protocol defines the evidence needed before Physics can implement or fit a brush-to-substrate transfer model. It is a measurement plan, not a constitutive equation. The first objective is to obtain repeatable, mass-accounted transfer observations under controlled conditions, then determine which inputs explain the result.

## 1. Questions the experiment must answer

Keep these questions separate:
1. **Pickup/loading:** how much wet mixture is carried by the brush after a defined loading procedure?
2. **Transfer:** how much of that carried mass leaves the brush during a defined contact/stroke?
3. **Retention:** how much remains on the substrate after a specified observation interval?
4. **Redistribution/loss:** how much reaches fixtures, masks, the environment, or other unintended surfaces?
5. **Time dependence:** how do transfer and retained mass change with a declared delay after loading or deposition?

The initial calibration target is question 2. Questions 3–5 require separate observations and must not be collapsed into a single deposited-mass number.

## 2. Measurement boundary and mass balance

For a single trial, record at minimum brush mass immediately before and after contact, substrate mass before and after, catch/guard/mask mass before and after where practical, and blank-trial mass changes under the same environmental and timing conditions.

The brush inventory difference is a candidate estimate of material removed from the brush:

m_brush_loss = m_brush,before - m_brush,after

The substrate gain is a separate measurement:

m_substrate_gain = m_substrate,after - m_substrate,before

Do not assume these are equal. The difference may include material retained on the brush holder, transferred to guards, lost during handling, or lost by evaporation between weighing operations. Record the complete accounting boundary and report an unexplained residual rather than forcing closure.

A trial-level accounting residual can be reported as:

r = m_brush_loss - (m_substrate_gain + m_catch_gain + m_other_measured_gain)

The equation is only as complete as the measured destinations. A nonzero residual is evidence to investigate, not a term to silently distribute.

## 3. Required observables and units

| Observable | Unit | Measurement method / notes |
|---|---|---|
| Brush mass before and after | kg (store raw balance units too) | Calibrated balance; same holder, orientation, and timing protocol |
| Substrate mass before and after | kg | Calibrated balance; controlled conditioning and handling |
| Mixture composition | mass fraction | Gravimetric formulation record or traceable supplier composition; record uncertainty and batch |
| Normal contact force over time | N | Calibrated force sensor/load cell; preserve time series, not only peak |
| Stroke path and speed over time | m, m/s | Encoder or calibrated motion tracking; record actual trajectory |
| Contact duration | s | Synchronized acquisition clock |
| Brush geometry | m | Filament material/grade, length, diameter distribution, tuft layout, trim, packing, and condition |
| Substrate identity and state | declared metadata | Material, surface preparation, roughness method/value, orientation, temperature, and conditioning |
| Mixture state | declared metadata | Batch, temperature, elapsed time since mixing, density if measured, and rheology method if available |
| Ambient conditions | °C, % RH | Calibrated sensors; record during each trial |
| Weighing delay | s | Time from end of stroke to each weighing; essential for volatile mixtures |
| Deposition footprint | m² / image coordinates | Optional calibrated imaging; do not infer mass or film thickness from appearance alone |

All raw instrument readings, calibration certificates/IDs, resolution, repeatability, uncertainty, acquisition rates, clock synchronization, and processing steps must be retained. Convert to SI for model interchange while preserving original readings and conversion metadata.

## 4. Apparatus and controls

Use a repeatable fixture that constrains the brush mount and substrate while allowing the intended degrees of freedom. The fixture must not conceal force components or introduce unmeasured compliance.

Before collecting transfer data:
- verify balance calibration and check repeatability with traceable check masses spanning the expected measurement range;
- verify force-sensor calibration, zero drift, cross-axis sensitivity, and dynamic response;
- calibrate stroke-position measurement against a traceable length reference;
- synchronize force, motion, and event timestamps;
- characterize fixture compliance with and without the brush installed;
- define a consistent brush conditioning, cleaning, drying, and replacement procedure;
- define a substrate preparation and environmental conditioning procedure;
- conduct no-contact and no-paint blank trials to characterize drift, handling loss, and fixture contamination;
- conduct mixture-only evaporation blanks over the same weighing delays.

Select instrument capacity and resolution only after a pilot establishes the expected mass and force ranges. The uncertainty and resolution must be small enough to resolve the intended transfer differences; do not select or report arbitrary precision in advance.

## 5. Trial definition

Each trial must have a machine-readable protocol identity and record:
1. Brush specimen ID and full geometry/conditioning record.
2. Mixture batch ID, composition basis, constituent mass fractions, and preparation history.
3. Substrate specimen ID, material, surface preparation, orientation, and conditioning.
4. Initial brush loading procedure and measured pre-contact brush mass.
5. Contact approach and withdrawal trajectory.
6. Measured normal/tangential force time series.
7. Measured stroke path, speed, and duration.
8. Time from loading to contact and time from contact to each weighing.
9. Measured post-contact brush mass and substrate/catch masses.
10. Ambient temperature and relative humidity.
11. Deviations, rejected samples, instrument flags, and operator notes.
12. Raw-data locations, checksums, calibration references, and processing-software version.

A stroke is not adequately specified by a nominal speed or nominal force alone. Preserve the measured time histories and define the summary features derived from them.

## 6. Experimental sequence

### Phase A — metrology and blank characterization
1. Establish balance and force-sensor calibration records.
2. Run repeated weighing checks to quantify instrument repeatability and drift.
3. Run no-contact handling trials.
4. Run mixture evaporation blanks at the same timing intervals used by the contact trials.
5. Verify that fixture and substrate handling do not produce unexplained mass changes above the measurement system's declared uncertainty.

Do not proceed to model fitting if the blank variability is comparable to or larger than the transfer signal.

### Phase B — repeatability pilot
Choose one brush, one mixture batch, one substrate preparation, and one fully specified stroke procedure. Repeat the same condition to estimate within-condition variation and determine whether the apparatus can reproduce the force and motion histories.

The pilot is for estimating variance, identifying procedural defects, and selecting a defensible sample size. It is not a basis for claiming a universal transfer coefficient.

### Phase C — controlled factor study
Only after the pilot is stable, vary one factor or use a predeclared designed experiment. Candidate factors include normal-force history, stroke speed and acceleration, contact duration, brush loading mass, brush geometry and filament condition, mixture viscosity/rheology at measured temperature and shear history, substrate surface state and orientation, and delay between loading and contact.

Randomize trial order where practical. Block by mixture batch, brush specimen, substrate batch, and session when these cannot be held constant. Include repeated reference conditions across blocks to detect drift.

Do not change multiple uncontrolled factors and then attribute the result to one variable.

### Phase D — independent validation
Reserve complete specimens, sessions, or batches as holdout data. Do not split adjacent time samples from one stroke between training and validation. Compare predictions with measured transfer and mass-balance residuals on holdout trials. Report systematic bias, residual distribution, uncertainty, and the tested domain.

## 7. Replication and uncertainty

Determine replicate count from the pilot variance and the smallest effect or prediction precision that matters to the intended application. State the chosen confidence/coverage target and analysis before examining the final factor-study outcomes.

Propagate uncertainty from balance calibration, resolution, repeatability, drift, and handling; force and motion calibration and synchronization; evaporation and timing corrections; specimen-to-specimen geometry variation; mixture composition and batch variation; environmental variation; and processing and model fitting.

Keep instrument uncertainty separate from trial-to-trial variability and model discrepancy. Report raw trial data and exclusions; never remove an outlier solely because it disagrees with the proposed model.

## 8. Model admission criteria

A future Physics transfer model may be admitted only when:
- its input variables are observable in the intended runtime or explicitly supplied as assumptions;
- every fitted parameter has traceable training-data provenance and a stated validity domain;
- its output is dimensionally valid and bounded by available material inventory;
- it cannot deposit more mass than the declared available brush inventory;
- mass accounting residuals and uncertainty are reported rather than hidden;
- limiting cases behave plausibly and are covered by tests;
- independent holdout trials demonstrate predictive performance against a predeclared acceptance criterion;
- extrapolation outside the tested domain is rejected or explicitly marked unsupported.

Start with the simplest model justified by the data. Do not assume a linear relation between force, contact area, stroke speed, and transferred mass. If the data do not identify a parameter independently, do not fit it as though they did.

## 9. Relationship to the runtime contract

BrushDepositionObservation remains the event/accounting boundary. A future transfer solver should consume validated contact, brush, mixture, and substrate state and produce a deposition observation plus a model-specific diagnostic record.

Keep the ownership split:
- **Experiences:** artist intent, authored stroke path, editable stroke history.
- **Physics:** contact mechanics, transfer model, material/mass accounting, physical validity.
- **Visualize:** retained surface updates and image/texture payloads.
- **Renderer:** presentation.

Pixel coverage, color blending, and visual opacity are not substitutes for measured deposited mass. Conversely, the physical mass model should not own pixel storage or rendering.

## 10. Evidence status and next action

No calibrated brush-transfer dataset is currently established by this document. The WYTEX 6.12 manufacturer data in BRISTLE_MATERIAL_EVIDENCE.md is candidate single-filament material evidence only; it does not calibrate a brush assembly or paint transfer. The analytical cantilever fixture remains an approximation.

The next action is to define the actual available apparatus, instruments, brush specimen, mixture, and substrate. If no physical apparatus is available, keep the transfer contract observational and pursue literature-backed constitutive research without presenting synthetic fixtures as measured behavior.