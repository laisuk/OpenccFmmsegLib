# Release conversion benchmarks

Baseline is commit `616e5a2`, the previous managed implementation. Both builds used the same
bundled v0.13.3.1 native library and the `netstandard2.0` managed target. The harness ran in
Release on Windows x64 with .NET 10.0.15 and tiered compilation disabled.
Each cell averages the medians from two process runs per build, in current/baseline/baseline/current
order. Each process uses one warm-up round and seven measured rounds per case. Times are in µs per
call. S2T runs with punctuation off and converter construction outside the timed loop.

| Corpus | Input bytes | Convert before → after | ConvertCfg before → after | ConvertCfgToUtf8Z before → after |
|--------|------------:|-----------------------:|--------------------------:|---------------------------------:|
| Mixed  |          42 |          0.844 → 0.723 |             0.819 → 0.719 |                    1.177 → 0.620 |
| Mixed  |       1,344 |        14.614 → 13.277 |           13.514 → 13.039 |                  23.229 → 11.889 |
| Mixed  |     172,032 |      825.882 → 762.385 |         811.267 → 772.675 |               1192.602 → 629.398 |
| ASCII  |          22 |          0.539 → 0.452 |             0.503 → 0.458 |                    0.685 → 0.387 |
| ASCII  |         704 |          3.701 → 3.374 |             3.702 → 3.353 |                    6.287 → 3.221 |
| ASCII  |      90,112 |      348.278 → 315.910 |         345.485 → 303.460 |                569.360 → 292.995 |

The repeated comparison showed 8–16% lower time for `Convert`, 4–12% for `ConvertCfg`, and
44–49% for `ConvertCfgToUtf8Z` (rounded). An initial single comparison included slower mixed-text
string cases, so the string timings are sensitive to run conditions.

Managed allocation per call matched the baseline in every case. The allocation counter covers
the calling managed thread. The benchmark does not measure Rust allocator traffic.

## Reproduce

From the repository root in PowerShell, using the .NET 10 SDK:

```powershell
$comparison = "$PWD/benchmarks/bin/comparison"
New-Item -ItemType Directory -Force $comparison | Out-Null
git archive --format=zip --output="$comparison/baseline.zip" 616e5a2 OpenccFmmsegLib README.md LICENSE
Expand-Archive "$comparison/baseline.zip" "$comparison/source" -Force

dotnet build benchmarks/ConversionBenchmarks.csproj -c Release --artifacts-path "$comparison/current"
dotnet build benchmarks/ConversionBenchmarks.csproj -c Release --artifacts-path "$comparison/baseline" "-p:OpenccProject=$comparison/source/OpenccFmmsegLib/OpenccFmmsegLib.csproj"

$env:DOTNET_TieredCompilation = '0'
foreach ($candidate in 'current', 'baseline', 'baseline', 'current') {
    dotnet "$comparison/$candidate/bin/ConversionBenchmarks/release/ConversionBenchmarks.dll"
}
```
