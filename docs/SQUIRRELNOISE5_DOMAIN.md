# SquirrelNoise5: separately versioned 32-bit noise hash

**Domain owner:** The Singularity Workshop Physics  
**Implementation:** `Physics/Math/SquirrelNoise5.cs`  
**Focused tests:** `tests/TheSingularityWorkshop.Physics.Tests/SquirrelNoise5Tests.cs`  
**Status:** canonical 1D hash implemented with signed 32-bit position semantics and reference-vector tests; statistical and throughput evaluation remains in progress.

## Attribution and license

SquirrelNoise5 was written by **Squirrel Eiserloh** as the fifth iteration of his 1D raw noise function. The published reference is [SquirrelNoise5.hpp](https://gist.github.com/kevinmoran/0198d8e9de0da7057abe8b8b34d50f86), which identifies its license as **Creative Commons Attribution 3.0 United States (CC BY 3.0 US)**. The Workshop implementation is a C# translation of the published 1D operation sequence. Attribution is retained here and in source comments. The original reference notes that the implementation is work in progress and should be used at the user's own risk.

SquirrelNoise5 followed analysis by Peter Schmidt-Nielsen that identified a high-position input-bit influence weakness in SquirrelNoise3. Eiserloh describes version 5 as ensuring every input bit influences every output bit to a statistically acceptable degree; this is the author's characterization, not an independent statistical certification by Physics.

## Implemented contract

`SquirrelNoise5.Hash(int position, uint seed)` is a stateless function over the complete signed 32-bit position domain and a 32-bit unsigned seed. The signed position is reinterpreted as its two's-complement 32-bit pattern before mixing. All arithmetic wraps modulo (2^{32}).

The constants and exact operation order are compatibility-sensitive:

| Step | Operation |
|---:|---|
| 1 | Multiply by `0xD2A80A3F` |
| 2 | Add seed |
| 3 | XOR with right shift 9 |
| 4 | Add `0xA884F197` |
| 5 | XOR with right shift 11 |
| 6 | Multiply by `0x6C736F4B` |
| 7 | XOR with right shift 13 |
| 8 | Add `0xB79F3ABB` |
| 9 | XOR with right shift 15 |
| 10 | Multiply by `0x1B56C4F5` |
| 11 | XOR with right shift 17 |

`UnitDouble(position, seed)` maps the unsigned result to ([0,1)) by dividing by (2^{32}). This deliberately gives a half-open interval and a consistent 32-bit source-precision contract.

## Compatibility boundary

SquirrelNoise5 is **not** a replacement or alias for `Squirrel3`. Existing Squirrel3 constants, output values, streams, keyed sampling, and saved simulation data remain unchanged. Algorithm identity must be recorded with reproducible experiment inputs. A future stream wrapper, keyed composition, multidimensional coordinate API, or wider-output design must be added as an explicitly named and separately tested contract; none is implied by this 1D implementation.

## Initial verification

The focused NUnit tests include fixed vectors evaluated independently from the published C++ operation sequence, negative and boundary positions, deterministic random-access repetition, half-open unit-double bounds, and targeted high-position-bit probes. A reproducible finite-sample diagnostic now evaluates five fixed seeds over 16,384 sequential positions per seed: distinct-output ratio, 16 top-nibble buckets (chi-square, 15 degrees of freedom), 32 per-bit balance ratios, and a 32 × 32 input/output avalanche matrix sampled across 256 baseline positions. The diagnostic checks that every input/output bit path is observed at least once and that the measured summaries remain within deliberately broad regression bounds. These tests establish implementation parity for the listed vectors and bounded behavior on this fixed probe set. They do **not** establish distribution quality, collision behavior at scale, cryptographic suitability, or comparative speed. The browser proving ground carries a separate JavaScript translation of this 1D contract and a controlled comparison using the same seed, position range, sample count, output buckets, bit balance, and avalanche probes as Squirrel3. Browser parity is checked against the same fixed reference vectors; the browser comparison is diagnostic only and is not a throughput benchmark or statistical certification.

## Collision budget and identity boundary

A 32-bit output space has only 4,294,967,296 possible values. For (n) independently and uniformly distributed outputs, the birthday approximation is

[
P(\text{at least one collision}) \approx 1-e^{-n(n-1)/(2\cdot 2^{32})}.
]

This is a reference model for understanding a finite output space, **not a measured prediction or guarantee for SquirrelNoise5**. Actual collision behavior depends on the algorithm and the sampled key/position set.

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

## Remaining evaluation

- [x] Add reproducible fixed-seed bit-balance, output-bucket, avalanche, and distinct-output diagnostics with recorded sample sizes (five seeds; 16,384 sequential positions; 256 baseline positions for the 32 × 32 influence matrix).
- [x] Add a multi-seed high-position-bit influence probe over fixed baseline positions, including the former Squirrel3 weak region. Broader full-domain repetition studies remain future work.
- [ ] Execute the new [deterministic-noise BenchmarkDotNet suite](../benchmarks/TheSingularityWorkshop.Physics.Benchmarks/Program.cs) on the same runtime/hardware and retain its JSON/Markdown output. It compares raw Squirrel3 and SquirrelNoise5 over identical 4,096- and 65,536-position loops, alongside Squirrel3 sequential-stream and keyed-composition costs. The existing [Physics Benchmarks workflow](../.github/workflows/benchmark.yml) captures runner, .NET, CPU, memory, source revision, and timestamp and uploads raw artifacts. SquirrelNoise5 has no stream or keyed wrapper yet, so those wrapper timings are intentionally not fabricated.
- [ ] Benchmark stream and keyed wrappers only after equivalent, separately named SquirrelNoise5 contracts are designed.
- [ ] Evaluate multidimensional coordinate composition and collision implications before exposing it as an API.
- [x] Update the interactive proving ground with a separately labelled Squirrel3 / SquirrelNoise5 comparison; browser parity is checked against the C# reference vectors.

Neither Squirrel3 nor SquirrelNoise5 is cryptographically secure. Neither should be described as a validated physical probability distribution or a source of unique identifiers.
