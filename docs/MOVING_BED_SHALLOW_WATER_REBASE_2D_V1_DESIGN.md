# Moving-Bed Shallow-Water Rebase 2D — V1 Design

## Status

Design decision recorded before implementation. This contract is a candidate-first state transfer between two immutable geological terrain revisions. It does not change the fixed-bed semantics of `BathymetricShallowWaterBasin2D`.

## Physical policy: quasi-static hydrostatic remap

V1 interprets a terrain revision as an instantaneous bed change followed by idealized hydrostatic re-equilibration. It is not a time-resolved moving-bed simulation and does not model the transient flow, waves, bed shear, erosion, sediment transport, or sediment mass exchange that could accompany a real bed change.

For target bed elevations (b_i'), cell plan area (A = \Delta x\Delta y), and source water volume (V_0), solve for one common target free-surface elevation \(\eta'\):

\[
V_0 = A\sum_i \max(0,\eta' - b_i')
\]

The target depth is:

\[
h_i' = \max(0,\eta' - b_i')
\]

This preserves total basin water volume, subject to an explicit numerical tolerance. It does not preserve each cell's prior free-surface elevation. A no-bed-change fast path preserves the exact source depth field rather than needlessly re-solving it. A uniform bed translation therefore translates the common free surface by the same amount and preserves each depth.

The solve must handle fully dry/zero-volume states explicitly, bracket the solution from finite target bed extrema and source volume, converge deterministically, and reject non-finite arithmetic or a failed volume residual check. No arbitrary water level or implicit water source/sink is permitted.

## Momentum policy: preserve cell discharge, reject stranded momentum

The source snapshot exposes depth-averaged velocities. V1 reconstructs each cell's depth-integrated momentum/discharge per unit width:

\[
q_{x,i}=h_i u_{x,i},\qquad q_{y,i}=h_i u_{y,i}
\]

For a wet target cell, retain these per-cell momentum values and recover target velocity as \(u'_{x,i}=q_{x,i}/h_i'\) and \(u'_{y,i}=q_{y,i}/h_i'\). This is a deliberate local momentum-preservation policy, not a claim that the quasi-static hydrostatic remap conserves the full dynamical momentum of the basin.

If a target cell is dry while its reconstructed source momentum exceeds the declared momentum tolerance, reject the candidate. V1 does not redistribute stranded momentum, silently discard it, or invent a flow path. Dry cells with negligible source momentum remain dry with zero momentum.

The restored state must pass the existing solver's finite-state and 2D CFL validation for the source snapshot's timestep and the solver's gravity. A candidate that would require an unstable timestep is rejected; the rebase does not silently alter timestep, gravity, or momentum.

## Geometry and revision identity

- Reuse `TerrainHydrodynamicsGridAlignment2D` for the exact source mapping and its frame, datum, units, dimensions, spacing, and bed checks.
- The target terrain must be an uncommitted `GeologicalTerrainCandidate2D` derived from the exact source revision held by that alignment. The same explicit basin-to-terrain integer offsets map the target bed.
- The candidate records source and target revision IDs, source snapshot reference, grid offsets, policy identity/version, source and target water volumes, volume residual, and momentum accounting.
- No candidate operation mutates the source terrain, source snapshot, source solver, target candidate, or revision store.
- A separate state-restoration seam initializes a new fixed-bed solver instance from validated depth and momentum arrays. Existing solver instances and their bed arrays remain untouched.

## Numerical contract

- Inputs and computed bed, depth, velocity, and momentum values must be finite.
- Source and target grid geometry must match exactly under the existing alignment contract.
- Depths must be non-negative; the hydrostatic level solve must be monotone and deterministic.
- The volume residual must be within caller-declared absolute tolerance plus a small scale-aware floating-point allowance.
- Momentum-to-depth division must remain finite; the existing solver CFL check is authoritative for the restored state.
- All validations complete before a candidate can produce a new solver instance. Rejected candidates leave all existing state unchanged.

## Explicit V1 exclusions

No bed movement is integrated into `BathymetricShallowWaterBasin2D.Advance`. No erosion, deposition physics, sediment transport, bed shear, morphodynamic coupling, transient moving-boundary flux, momentum redistribution, resampling, rotated-grid transform, or multi-basin water exchange is included.

## Implemented API surface

- `BathymetricShallowWaterRebase2D.CreateCandidate` accepts the exact source `TerrainHydrodynamicsGridAlignment2D`, a `GeologicalTerrainCandidate2D` derived from that exact source revision, and explicit volume/momentum tolerances.
- `BathymetricShallowWaterRebaseCandidate2D` exposes source/target revision identities, the exact source snapshot and mapping, target bed/depth/velocity/momentum observations, policy identity/version, target geological-event provenance, volume residual/tolerance, and negligible-momentum accounting.
- `CreateBasin()` creates a new fixed-bed `BathymetricShallowWaterBasin2D` from the validated state. It retains the source timestep, gravity, and step count. It does not mutate or replace the source basin.
- Snapshot gravity is captured explicitly so restoration does not silently substitute the solver default.

The candidate builder invokes the same solver-state restoration seam before returning, which applies the fixed-bed solver's existing finite-state and CFL checks. Callers still decide when to commit the terrain revision and adopt the new basin as authoritative state; this library operation performs neither action.

## Required verification

Tests cover unchanged-bed exact identity; uniform uplift/deposition; spatially varying bed changes; partially wet and fully dry states; zero water volume; per-cell momentum preservation; rejection of stranded non-zero momentum; volume residual and convergence failures; CFL rejection; stale/mismatched source and target revisions; mapping mismatches; deterministic repeated results; and source immutability.

## Caller commit and adoption sequence

The library deliberately does not own a combined terrain-and-water transaction. The application that owns the authoritative world state must coordinate the existing revision store and basin reference. The supported successful sequence is:

1. Retain the exact source alignment and build the terrain candidate from its source revision.
2. Build the `BathymetricShallowWaterRebaseCandidate2D` from that same alignment and terrain candidate. Candidate construction performs the target-state restoration/CFL validation before any terrain commit.
3. Commit the terrain candidate through the existing `GeologicalTerrainRevisionStore2D.TryCommit`, using the expected source revision ID. If optimistic commit fails, discard the water candidate; do not adopt its basin.
4. Create the new fixed-bed basin from the already validated water candidate.
5. Capture its snapshot and construct a new `TerrainHydrodynamicsGridAlignment2D` using the exact committed terrain revision and that new snapshot.
6. Only after the new alignment succeeds, let the application publish/adopt the committed terrain, basin, and alignment as one coordinated world-state transition.

The integration regression test `CreateCandidate_CommittedTerrainAndRestoredBasinAlignToTheSameExactRevision` exercises this complete successful path, including source immutability, revision parentage, target bed equality, preserved water volume, gravity, and solver clock. The stale-snapshot regression separately proves that the pre-commit snapshot cannot be rebound to the committed revision.

`GeologicalTerrainRevisionStore2D` is an in-memory optimistic terrain commit point, not a transaction coordinator for the water solver or an application-wide world-state swap. Applications with concurrent readers/writers must serialize or otherwise coordinate publication of the terrain/basin/alignment tuple. This V1 API does not promise rollback of an already committed terrain revision if an application fails to publish its corresponding basin; callers should complete all candidate validation first and keep the commit/adoption operation inside their own world-state coordination boundary.
