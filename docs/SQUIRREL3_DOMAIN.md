# Squirrel3: deterministic noise and random-access sampling

**Domain owner:** The Singularity Workshop Physics  
**Implementation:** `Physics/Math/Squirrel3Random.cs`, `Physics/Math/Squirrel3Keyed.cs`  
**Focused tests:** `tests/TheSingularityWorkshop.Physics.Tests/Math/Squirrel3RandomTests.cs`, `tests/TheSingularityWorkshop.Physics.Tests/Squirrel3KeyedTests.cs`  
**Interactive proving ground:** [Squirrel3 Proving Ground](../site/squirrel3.html)  
**Status:** implemented deterministic 32-bit primitive and convenience APIs; statistical/security properties remain deliberately bounded.

## Attribution and origin

This implementation follows **Squirrel3**, the noise-based random-access hash presented by **Squirrel Eiserloh** in the 2017 Game Developers Conference session *Math for Game Programmers: Noise-Based RNG*.

- [GDC Vault session](https://www.gdcvault.com/play/1024365/Math-for-Game-Programmers-Noise)
- [Session video](https://youtu.be/LWFzPP8ZbdU)
- [Squirrel Eiserloh's later SquirrelNoise5 improvement](https://gist.github.com/kevinmoran/0198d8e9de0da7057abe8b8b34d50f86)

The Workshop implementation preserves the Squirrel3 constants and operation order from the GDC algorithm. The source uses explicit unchecked 32-bit arithmetic. This is an attribution and algorithm reference, not a claim that Squirrel Eiserloh authored the Workshop's stream wrapper, keyed tuple composition, or test harness.

## What this domain owns

Physics owns the algorithm implementation, stable numeric contract, deterministic wrappers, test vectors, limitations, and evidence. Consumers should use the public Physics API rather than copy the bit-mixing routine into their own repositories.

The algorithm's central property is random access: a value is a deterministic function of a position and seed. A caller can request a sample without advancing a shared global generator or depending on which entity happened to run first.

### Three related contracts

| API | Contract | Appropriate use |
|---|---|---|
| `Squirrel3.Hash(position, seed)` | Stateless 32-bit hash/noise sample | Stable indexed samples and deterministic procedural inputs |
| `Squirrel3Random(seed)` | Mutable sequence; same seed and call order reproduce the stream | Algorithms whose ordered consumption is intentional |
| `Squirrel3Keyed.Hash(seed, entityId, logicalTick, purposeId)` | Stateless sample from a stable four-part identity | Parallel, reordered, replayable per-entity decisions |

The keyed API is a Workshop composition over the Squirrel3 primitive. It mixes entity, logical tick, and purpose through distinct domain constants. It is not the canonical N-dimensional coordinate API shown in some other SquirrelNoise implementations.

## Exact algorithm contract

The 32-bit hash applies the following operations in order:

1. Multiply the unsigned position by `0xB5297A4D`.
2. Add the seed.
3. XOR with a right shift of 8.
4. Add `0x68E31DA4`.
5. XOR with a left shift of 8.
6. Multiply by `0x1B56C4E9`.
7. XOR with a right shift of 8.

All additions and multiplications wrap modulo (2^{32}). The result is an unsigned 32-bit value. A unit sample divides by (2^{32}), producing ([0,1)).

The constants and operation order are compatibility-sensitive. Changing them changes every generated value and must be treated as a new algorithm identity, not a harmless refactor.

## Guarantees and non-guarantees

**Guaranteed by the API and focused tests**

- Same position and seed produce the same 32-bit result.
- Sequential streams reproduce when seed and call order match.
- Keyed results do not depend on evaluation order for an unchanged key.
- Bounded integer selection uses rejection sampling rather than naïve modulo reduction.
- Unit-double output is half-open ([0,1)).
- Stable IDs and logical ticks make keyed decisions addressable across replay.

**Not guaranteed**

- Cryptographic unpredictability, secrecy, or suitability for security decisions.
- Collision-free identity: a 32-bit output must collide when enough distinct keys are sampled.
- A mathematically perfect independent random process or a validated probability distribution.
- Automatic determinism of a larger simulation whose other operations, inputs, scheduling, or floating-point behavior are nondeterministic.
- An unlimited period or an unbounded unique stream.

Use stable numeric IDs, never runtime object hashes, memory addresses, thread IDs, allocation order, or wall-clock time, as keyed identity.

## Evaluation plan and known algorithm-generation caveat

The proving ground exposes golden-vector parity, a seeded point field, keyed schedule reordering, output-bin counts, per-bit balance, and an input-bit avalanche sample. These are transparent diagnostics, not a certification of statistical quality. Record the sample size and seed when comparing results.

The browser diagnostic now retains the full 32 × 32 input-bit-to-output-bit flip matrix for the first 256 base positions. In the Squirrel3 contract, input position bits 24–31 produce **zero flips** in output bits 0–7 across all 64 bit-pair paths; the regression test repeats this check with seeds `0`, `12345`, and `0xFFFFFFFF`. This is a reproducible structural observation of the current Squirrel3 mixing sequence, not a broad statistical certification. The 3D point field remains a separate visualization of `Squirrel3Keyed` entity samples; the matrix is the diagnostic evidence that motivates a high-index comparison.

Squirrel Eiserloh later published **SquirrelNoise5** after analysis found an input-bit influence/repetition weakness in SquirrelNoise3 at extremely high position values. That matters for large-coordinate procedural generation. Physics must not silently replace Squirrel3 or relabel a different algorithm under the same API. A separately named SquirrelNoise5 1D candidate is now implemented at [SquirrelNoise5.cs](../Physics/Math/SquirrelNoise5.cs), with signed 32-bit position semantics, the upstream five-constant sequence, and focused golden-vector tests. Its exact contract, attribution, license, and remaining evidence gates are recorded in [SquirrelNoise5 domain documentation](SQUIRRELNOISE5_DOMAIN.md). This is an implementation milestone, not a statistical or performance verdict. Existing Squirrel3 values remain stable; no consumer migration is implied.

## Collision budget and identity boundary

A 32-bit output space has only 4,294,967,296 possible values. For (n) independently and uniformly distributed outputs, the birthday approximation is

[
P(\text{at least one collision}) \approx 1-e^{-n(n-1)/(2\cdot 2^{32})}.
]

This is a reference model for understanding a finite output space, **not a measured prediction or guarantee for Squirrel3**. Actual collision behavior depends on the algorithm and the sampled key/position set.

| Distinct samples | Approximate chance of at least one collision in an ideal 32-bit uniform model |
|---:|---:|
| 1,000 | 0.0116% |
| 10,000 | 1.16% |
| 100,000 | 68.8% |
| 1,000,000 | effectively 100% |

Consequences:

- A 32-bit sample is suitable as deterministic variation, not as a unique entity ID, persistent key, ownership token, or collision-free coordinate identity.
- A low collision count in a finite diagnostic does not establish collision safety at larger scale.
- If a consumer needs a stable unique identity, use an explicit identity allocation/registry or a wider collision-managed key; do not rely on this hash output.
- A future 64-bit design would materially change the birthday budget, but it must be an explicitly versioned algorithm/API with reference vectors, tests, and measured evidence. It is not a widening cast of this 32-bit result.

## Browser proving ground boundary

The Pages experience is a browser-side parity probe: its JavaScript implementation uses explicit 32-bit operations and is checked against the same golden vectors as the C# implementation. Its native WebGL scene has two inspectable modes: a keyed entity point field, and a 32 × 32 bit-influence field in which X is the input position bit, Z is the output bit, and height is the measured flip rate. The latter visualizes all 1,024 input/output bit pairs and makes the zero-influence high-to-low paths physically visible as flat markers. The proving ground also offers a controlled Squirrel3-versus-SquirrelNoise5 comparison: both browser translations receive the same seed and 16,384 sequential positions, and report distinct-output ratio, mean avalanche distance, high-input/low-output zero-influence paths, and mean per-bit balance deviation. The SquirrelNoise5 implementation is a separate 1D contract with signed 32-bit position semantics. The comparison is a finite-sample diagnostic, not a quality certification, cryptographic assessment, or performance benchmark. It does **not** execute the C# library in the browser, call the Workshop Renderer, or simulate physical motion; it is an interactive visualization of generated sample data, not a physics solver.

## Next validation work

Tracked follow-up: [issue #74 — evaluate SquirrelNoise5 and publish reproducible quality/throughput evidence](https://github.com/TrentBest/TheSingularityWorkshop.Physics/issues/74). This is a separate evaluation, not authorization to replace Squirrel3.

1. Expand reference-vector coverage and systematic high-index comparisons across fixed seeds; keep Squirrel3 and SquirrelNoise5 identities separate.
2. Add repeatable statistical reports with fixed seeds, sample counts, bit-balance, bucket distribution, collision rate, and full avalanche metrics.
3. Benchmark raw hash throughput and equivalent wrapper overhead on supported runtimes; report hardware/runtime and methodology.
4. Evaluate multidimensional coordinate composition, keyed sampling, and wider-output options as separately named contracts.
5. Update the proving ground only after browser parity and generated evidence can be tied to the C# implementation.
6. Keep all published numeric claims tied to source revision, test output, and reproducible fixtures.

## Workshop consumer boundary

Physics owns the deterministic sampling contract. Other repositories may request keyed values for their own stable entity/tick/purpose identities, but they own their consuming model and state. No consumer should assume Squirrel3 replaces a physics solver, a distribution model, a cryptographic random source, or a full determinism strategy.
