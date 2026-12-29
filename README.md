# Hard RimWorld Optimization

Aggressive, individually configurable performance optimizations for RimWorld 1.6 and 1.7. The goal is high TPS in established colonies; some changes intentionally trade minor simulation responsiveness for speed. Test with your mod list and back up your saves before using debug cleanup actions.

## Installation

Download the mod ZIP from Releases, the successful **Build and release** workflow artifact, or Code → Download ZIP in the repository. The repository includes the two verified mod DLLs. Extract its contents as a mod folder and enable the official [Harmony mod](https://github.com/pardeike/HarmonyRimWorld) before HRWO. Do not copy a second Harmony DLL into HRWO.

The two game versions use separate compiled assemblies and share the same package ID and settings. The quest generation/selection patch and its settings were removed; vanilla quest generation and compatibility guards around quest-related pawns/items remain.

## Build

Install the .NET 10 SDK, then run:

```sh
dotnet restore MyRimWorldMod.sln
dotnet build MyRimWorldMod.sln -c Release --no-restore
python3 scripts/package_mod.py staging/HardRimWorldOptimization.zip
```

The two version-specific outputs are `1.6/Assemblies/MyRimWorldMod.dll` (`net472`) and `1.7/Assemblies/MyRimWorldMod.dll` (`net10.0`). Dependencies are pinned compile-time references; a local installation is not needed to build. The game and Harmony mod provide runtime assemblies. The verified mod DLLs are tracked for direct installation from the repository; other build output is ignored. CI always rebuilds both DLLs for its package.

CI builds both targets, checks the Harmony target metadata and verifies the output frameworks and absence of quest patch classes, packages only the mod DLLs and common assets, and uploads a ZIP. Metadata verification and compilation do not substitute for launching RimWorld and measuring gameplay/TPS in both versions.
