# Coupled CPU-world friction benchmark review

**Review date:** 2026-12-19  
**Repository:** `TrentBest/TheSingularityWorkshop.Physics`  
**Benchmark workflow:** [Physics Benchmarks run #50416400365](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/50416400365)  
**Actual benchmark source / harness commit:** `951acc6a4bf8e657f1327078cbe9cd54774cd24d`  
**Implementation validation:** [Build and Tests run #50416615943](https://github.com/TrentBest/TheSingularityWorkshop.Physics/actions/runs/50416615943), source `7db8d35c2785eee968ef3111ad8cd82067fc403a`

## Scope and evidence

The workflow completed successfully: Release build, correctness tests, full BenchmarkDotNet suite, and raw artifact upload. The artifact's `results/environment/manifest.txt` is authoritative for the checked-out benchmark source; it records `951acc6a4bf8e657f1327078cbe9cd54774cd24d`. The workflow was triggered by a push at a different SHA, but its checkout step follows `development`; the manifest therefore records the exact source actually benchmarked.

The benchmark `DeterministicCpuWorldCoupledFrictionScalingBenchmarks` times the complete opt-in world step with spatially independent contact pairs. Its setup correctness-gates contact count, static/dynamic regime, linear/angular momentum residuals, and total translational-plus-rotational kinetic energy. Results are reported separately for static sticking and dynamic sliding.

## Results

| Independent pairs | Static sticking mean | Dynamic sliding mean | Allocated per operation |
| ---: | ---: | ---: | ---: |
| 1 | 8.220 μs | 8.380 μs | 10.13 KB |
| 4 | 27.885 μs | 30.669 μs | 29.82 KB |
| 16 | 106.355 μs | 113.103 μs | 90.85 KB |
| 64 | 423.551 μs | 451.573 μs | 378.18 KB |

From 1 to 64 pairs, mean time increases about 51.5× for static sticking and 53.9× for dynamic sliding, while pair count increases 64×. This is consistent with near-linear growth for the tested sparse, disjoint-contact cases. Allocation increases about 37.3×, from 10.13 KB to 378.18 KB per operation, and is the most visible optimization opportunity.

## Environment and interpretation

- Ubuntu 24.04.5 LTS.
- AMD EPYC 9V74; the hosted allocation reported 1 CPU, 4 logical and 2 physical cores.
- BenchmarkDotNet 0.15.2.
- .NET SDK 10.0.405 and .NET runtime 10.0.16, x64 RyuJIT AVX-512.
- Means and allocation are observations from this runner, not portable performance guarantees.

The complete suite reported a bimodal-distribution warning for an unrelated volumetric-terrain benchmark and could not set elevated process priority in the hosted environment. The coupled-friction report itself contains no corresponding distribution warning. These environment details should accompany any future comparison.

## Decision

The bounded performance-evidence acceptance criterion for Physics issue #76 is met: the correctness-gated benchmark ran, its raw report was inspected, and its results are retained in source documentation. No correctness regression or scaling cliff is indicated in this workload. The allocation curve warrants a future profiling/optimization task, but it is not a reason to hold the completed integration open.

This evidence does **not** establish dense-contact performance, simultaneous contact-island behavior, piles/chains, CCD, or a general rigid-body solver. The implementation remains an opt-in isolated sphere-pair path with explicit contact-material provenance and homogeneous-solid-sphere inertia.
