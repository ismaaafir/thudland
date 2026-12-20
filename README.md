# Thudland: Ragdoll Sandbox 3D

`online.vibeskill.ragdoll.sandbox` · Vibeskill LLC · Unity 6000.3.20f1 (URP, IL2CPP, ARM64 + ARMv7, min API 25 (Unity 6.3 floor), target 36).

3D grab-swing-throw ragdoll sandbox with an original hero, "Thud". Style bible and art sources live outside this repo (`D:\MyProjects\vibeskill\games\Thudland\ArtSource\`).

## How the project is built
- `ThudlandSetup.Setup()` (menu **Thudland → Setup Project**, or `exec:Vibeskill.Thudland.EditorTools.ThudlandSetup.Setup` through the editor bridge) generates everything from source assets: player identity, URP asset, materials, the hero ragdoll prefab, the room prefab, the main scene and the launcher icons. CI runs it before every build.
- Release AABs are built and signed **only** in GitHub Actions (`.github/workflows/release.yml`, `workflow_dispatch` with version, code, x86test). The signed AAB lands on branch `out-release` (`out-test` for x86 emulator builds, never uploaded). Keystores never enter the repo.
- Ads (Google Mobile Ads + UMP) and IAP (remove_ads) are injected in CI only and compiled behind `THUD_ADS` / `THUD_IAP`; Google test IDs unless the `ADMOB_IDS_JSON` secret is set.
- Clean-room: nothing from competitor APKs enters this repo; CI greps the AAB for competitor ids and names.

Third-party assets and licences: `THIRD_PARTY_ASSETS.md`.
