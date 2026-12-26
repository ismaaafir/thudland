# Thudland 1.0 — production plan (written 20 Dec 2026)

Pre-registration was submitted for review on 20 Dec 2026, 14:12. Once Google approves, there are 90 days to ship production. Target: **1.0 within 30 days of approval, never later than day 60** (owner brief §3). Production ships as **1.0**, one listing, only after both gates pass (ASO and App, average ≥ 9.0 with no item below 8, scored by a fresh reviewer) and a crash-free run on three emulator profiles.

## Launch content (binding: named in the live listing)
| Area | Content |
|---|---|
| Toy weapons and gadgets (12) | foam bat, spring boxing glove, toy hammer, bouncy party bomb, confetti cannon, water-balloon slingshot, pillow mace, rubber-chicken flail, plunger launcher, bubble wand, magnet glove, leaf-blower fan |
| Disasters (4) | tornado, tsunami wave, meteor rain, black hole |
| Animals (3) | bull, goat, ostrich |
| Vehicles (3) | go-kart, monster truck, rocket cart |
| Maps (4) | Toy Park, Farm, Beach Town, Snow Town; weather and time of day on each |
| Props | foam blocks, domino slabs, ramp, trampoline, beach ball, hay bales, target board, beach huts, playground set, toy pedestal (stack, topple, smash) |
| Modes | free sandbox, save and load scenes, one goal mode (hit the target / knock-down challenges) |
| Skins | a free starter set; more unlock by playing or by choosing a rewarded ad |

## Rules carried from the brief and the Console declarations
- Fully offline. No banner over play. Interstitials only on map change, ≥ 90 s apart, never in the first 3 minutes. Rewarded ads for items and skins. In-app review prompt after a good moment in session 3.
- Target audience 13+ (Console). The age screen stays. Under-13 answers still get child-directed, non-personalised, G-rated ads.
- **No IAP in 1.0** (owner, 20 Dec). If IAP is added later, use a Unity IAP version with Play Billing 8+, and fix the content-rating "digital purchases" answer and the Data-safety Unity IAP row.
- Original characters only. Art follows the style bible (palette #FF7A1A / #22B8E0 / #FFD23F / #1B2A4A / #FFF4E2, Unbounded + Nunito, Kanit for Thai).
- CC0 packs first (Quaternius, Kenney, OpenGameArt CC0). Paid image-to-3D only for the three animals and a few signature props, at most 16 attempts in total. fal spend so far ≈ $2.71 of the $25 budget.
- Release AABs are built only in GitHub Actions. The repo goes public for the build, then private again.

## Milestones (days counted from start)
1. **Art base (d1–3).** Source CC0 weapons, vehicles, props and environment kits. Build one shared material set and a showcase-scene render checked against the moodboard. Animals via Tripo (≤16 tries). Hero skins (6 free, 12 unlockable).
2. **Core sandbox (d3–8).** Grab, swing and throw polish: hit reactions, face expressions on impact, impact sound by speed. Spawn menu with an item bar. All 12 weapons with their behaviours. Destructible props. Scene save and load (JSON, local).
3. **Systems (d8–13).** The 4 disasters (forces, VFX, sound), animal AI (wander, charge, kick), the 3 drivable vehicles with one-thumb controls.
4. **World and flow (d13–17).** 4 maps plus a weather and day/night system. Goal mode. Progression: a first reward within 30 s, then a new unlock every 60–90 s for the first 10 minutes. Rewarded unlock UI, interstitial pacing, review prompt, settings (privacy options, sound, haptics).
5. **Quality (d17–22).** 60 fps on the Pixel 6 profile, cold start under 5 s, AAB under 120 MB. A 30-minute scripted session with no crash or ANR. Offline check. Ads-rule recording. Clean Play pre-launch report via the closed track.
6. **Store refresh and gates (d22–26).**
   - Replace the concept screenshots with real captures; title and icon stay frozen.
   - Gameplay trailer (Remotion/ffmpeg) for YouTube and the listing.
   - ASO and App gates run by a fresh reviewer; fix and re-score.
7. **Ship 1.0 (d26–30).** Production upload with real AdMob IDs (secret set 20 Dec), link AdMob to Play, check app-ads.txt.

## Test loop
- Fast loop: open `games\Thudland` in Unity on the laptop. Its own `Assets/Thudland/Editor/Bridge` lets the cloud session compile, enter play mode, screenshot and build x86 test APKs. Release builds stay in CI.
- Emulators: ES_GAPI_36 (sideload), ES_PLAY_36 (Play installs), plus Pixel_7 / Starline 7" / 10" for the three-profile run.

## Fixed after the 0.0.1 (2) emulator test (commits b76ca7c, 2f74862)
- Age screen: the card's drop shadow was drawn over the card, hiding "How old are you?" (navy on navy).
- Title "THUDLAND" wrapped onto two lines at 1080 width.
- Camera too close in portrait (FOV 40 → 52°, distance 6.2 → 8.5 m).

## Progress log
- **20 Dec, M1 art base (day 1).** 12 toy weapons built procedurally (`Tools/Blender/build_toys.py`). Bull, goat and ostrich built as segmented vinyl toys with cream ball joints, like Thud, so they can walk and go ragdoll (`build_animals.py`). This replaces the planned Tripo image-to-3D route: it matches the hero better and needs no rigging, and fal spend stays at about $2.71. Vehicles: go-kart, monster truck and rocket cart from CC0 Kenney kits, repainted onto the shared material set (`kitmat.py`, `build_vehicles.py`). Props: crate, barrel, trampoline, ramp, two trees, present (`build_props.py`). Showcase render checked against the moodboard (`showcase.py`). Quaternius Google Drive files return "quota exceeded" to every download, so the Kenney uploads on OpenGameArt are used instead.
- **20 Dec, M2 core sandbox (day 1).** Item bar with four tabs (Toys, Animals, Cars, Props) and 30 thumbnails; tap a tile to drop the item in front of the camera. Tap any item (short press without dragging) to use it: all 12 toy weapons have their own trick aimed at Thud; the bull charges, the goat headbutts, the ostrich circles him; the cars race at him and the rocket cart fires its booster; crates, barrels and presents smash (a present drops a random toy). Animals are active ragdolls: they stand, wander, go floppy on hard hits and get back up. Scene save/load with three local slots. 25 synthesized sound effects, pooled particles (confetti, puff, splash, boom) and camera shake. Every prefab is generated by `Editor/ThudlandItems.cs` during Setup, so CI and the laptop build the same items. Fixed: RESET exploded the ragdoll through the floor (stale physics pose). An editor-only play test (`DevTest`, run through the bridge) spawns and fires everything, checks results and saves 1080x1920 frames; the last run had 0 errors.
- **20 Dec, M3 systems (day 1).** The 4 disasters work: a tornado that lifts and spins everything, a tsunami wave that sweeps across toward the camera, meteor rain, and a black hole that pulls things into orbit and spits them out. They have their own models, thumbnails, sounds and a DISASTERS tab. Drive mode: tap a car and Thud sits in it (on the roof of the monster truck); drag anywhere for a one-thumb stick (up = gas, sideways = steer); a hard hit on a wall throws him out ("THUD FLEW OUT!"); EXIT hops him out. The chase camera pulls in front of walls. Full play test: 0 errors. Open: cars are fast for the 12 m room, which is fine for the bigger maps in M4; animal wander/charge tuning.
- **20 Dec, M4 world (day 1).** Four maps built by `Editor/ThudlandMaps.cs` (34 x 34 m play area each, invisible walls, scenery beyond them): Toy Park (foam floor and foam walls, two slides, swings, pedestals), Farm (barn, fences, corn and wheat fields, tractor, pumpkins), Beach Town (sea, beach huts, umbrellas, palms, houses), Snow Town (coloured houses with snowy roofs, pines, snowmen, lanterns, sleds). Scenery comes from the Kenney Nature, Holiday, Suburban and Car kits (CC0) repainted, plus our own slide, swings, barn, hut, umbrella and pedestal; ground textures are generated. Each map starts with its own props. MAP picker with rendered cards; DAY / DUSK / NIGHT and SUNNY / RAIN / SNOW buttons. Still to do in M4: goal mode, progression and unlocks, rewarded unlocks, interstitial pacing, review prompt, settings.
- **20 Dec, M4 flow.**
  - **Progression:** XP from play time, throws, toy tricks, disasters and goals. 22 things unlock in a fixed order; the first arrives at about 25 s, then the gaps grow 70, 78, 86 ... XP. Locked tiles and maps carry an AD pill, and an opt-in rewarded video unlocks them at once. A NEXT bar shows progress, and a NEW TOY / ANIMAL / CAR / DISASTER / MAP card has TRY IT.
  - **Goal mode** (GOAL): fling high, hit the target, topple dominoes, knock down a tower, launch far. Each gives +25 XP and a star.
  - **MENU:** save and load, sound, vibration, privacy options (UMP), privacy policy.
  - **Ads** rebuilt on the unity-admob-ads skill reference:
    - consent first, then the SDK;
    - just-in-time rewarded and interstitial loads, backoff and 55-min expiry;
    - the only interstitial point is a map change, at 3 min or later and 90 s or more after any full-screen ad;
    - under-13 answers are child-directed and G-rated; 13–17 are non-personalised;
    - an editor stub keeps the flows testable.
  - **Review ask:** once, from session 3, after an unlock, 30 s or more after an ad; it opens the store page.
  - **Still open (then):** hero skins and the M5 quality work.
- **20 Dec, hero skins.**
  - 9 vinyl hats modelled in Blender (party, cap, crown, cowboy, viking, chef, beanie, propeller, top hat). Each has its origin at Thud's neck pivot and sits under the Head node at local identity.
  - 18 skins = hat + shorts and boots colours. 6 are free; 12 unlock at 2, 4 ... 24 goal stars, or at once with an opt-in rewarded video.
  - SKINS picker in MENU with rendered portraits. The choice is saved; the hat stays on through hard flings.
  - SkinsSuite: 0 errors.
  - **Still open (then):** M5 quality work.
- **20 Dec, promo video (M6 early).**
  - `DevTest.Trailer` / `TrailerWide` record frame-locked clips in the editor at 30 fps: punch into dominoes, bull charge, kart crash, tornado, meteor rain, black hole, tsunami, plus one clip with the real HUD.
  - `Tools/Trailer/compose.py` cuts them on the laptop VM with ffmpeg. It adds brand-font captions, an end card ("Search THUDLAND on Google Play"), original synthesised music (`music.py`) and the game's own SFX.
  - Output: `PLAY-UPLOAD/release-1.0/video/` (1080x1920, 29.7 s and 1920x1080, 26.5 s). Not uploaded to YouTube yet.
  - Local Android builds on the laptop fail: Unity misreads platform-tools 37.0.1 as 0.0 and tries an elevated sdkmanager run. Device test builds stay on GitHub Actions (x86test).
  - **Still open:** M5 device QA (needs a CI build), store screenshot refresh with real captures, ASO and App gates.
- **24 Dec, broken bodies found and fixed (the owner had spotted it on 20 Dec).**
  - Cause: Blender's `bake_space_transform` rotates nested parts once per level. Thud, bull, goat and ostrich were in pieces in every build so far, 0.0.1 (2) included.
  - Fix: `Tools/Blender/fbx_hier.py` converts the axes by hand; `fix_hier_export.py` checks every part against the .blend (0.00 mm). `DevTest.Bodies` checks it in game.
  - Thud now balances: he stands facing the player, goes limp when hit, grabbed, blasted or caught by a disaster, then gets up. `DevTest.Balance`.
  - Rebalanced for the real body: all 12 toys hit; bull, goat and ostrich hit 3/3; seated pose held in cars; camera 7.5 m / 26 degrees; Thud spawns facing the camera.
  - Also fixed: map pictures were imported as empty sprites (map picker and NEXT bar); animals no longer knock themselves out by running.
  - All trailer clips and store shots taken before this date show the broken body and must be redone.

## Real phones (Firebase Test Lab, 26 Dec, build 17, self-playing test, ads off)
All three runs passed, no crash or ANR. "Busy" = about 40 things, a disaster and Thud being thrown.
| Phone | Memory | Level it settles on | Automatic play, 4 maps | Busy | App on screen after |
|---|---|---|---|---|---|
| Google Pixel 8, Android 15 | 7.6 GB | 0 (full) | 59.3–59.6 fps | 59.6 | – |
| Samsung Galaxy A32, Android 13 | 3.6 GB | 2 | 39.6–45.0 fps (90 Hz screen: 60 is not possible, so it locked at 45) | 44.4 | 0.8–1.3 s |
| Motorola moto g play (2021), Android 11 | 2.7 GB | 4 (light) | 34.4 on the first map while stepping down, then 59.5–60.0 | 54.2 | 0.8–1.3 s |

Changes for build 18: the game asks the screen for 60 Hz (or follows 90/72), and phones under 3.3 GB start on level 4, under 5 GB on level 2. Repeat with `Tools/Lab/lab.sh` (5 real-phone runs a day are free).

### Build 18, same test, 26 Dec (both passed, no crash or ANR)
| Phone | Screen | Level | Automatic play, 4 maps | Busy (about 40 things) |
|---|---|---|---|---|
| Samsung Galaxy A32, Android 13, 4 GB | 60 Hz after our request, 810x1800 (the lab had it at 1080x2400 in the first run) | 2 | 59.9 / 60.0 / 60.0 / 59.8 fps | 58.1 at level 2 |
| Motorola moto g play (2021), Android 11, 3 GB | 60 Hz, 720x1600 | 4 | 58.9 / 60.0 / 60.0 / 59.9 fps | 51.5 at level 4 |
