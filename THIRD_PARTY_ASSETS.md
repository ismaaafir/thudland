# Third-party assets — Thudland

Everything not listed here is original work for this game (hero "Thud", room, textures, UI, code, the 12 toy weapons in `Art/Toys`, the bull, goat and ostrich in `Art/Animals`, the ramp, foam block, domino, beach ball, target board and hay bale in `Art/Props`, the projectiles, the rocket booster on the rocket cart, the item-bar thumbnails, and every sound in `Resources/Sfx` (synthesized by `Tools/Blender/sfx.py`)). Those are built procedurally by the scripts in `Tools/Blender/`.

| Asset | Files | Source | Licence |
|---|---|---|---|
| Unbounded (display font) | `Assets/Thudland/Resources/Fonts/Unbounded-Black.ttf` | Google Fonts, github.com/google/fonts `ofl/unbounded` | SIL OFL 1.1 (`Assets/Thudland/Licenses/Unbounded-OFL.txt`) |
| Nunito (UI font) | `Nunito-ExtraBold.ttf`, `Nunito-Black.ttf` | Google Fonts `ofl/nunito` | SIL OFL 1.1 (`Licenses/Nunito-OFL.txt`) |
| Kanit (Thai script) | `Kanit-Black.ttf` | Google Fonts `ofl/kanit` | SIL OFL 1.1 (`Licenses/Kanit-OFL.txt`) |
| Impact Sounds 1.0 (Kenney) | `Assets/Thudland/Audio/Thud/*.ogg` (impactSoft_heavy 0–4, impactPunch_medium 0–2, renamed) | kenney.nl/assets/impact-sounds, downloaded 19 Dec 2026 | CC0 1.0 (`Licenses/Kenney-ImpactSounds-License.txt`) |
| Car Kit 3.1 (Kenney) | `Art/Vehicles/go_kart.fbx` (from kart-oopi, driver removed), `Art/Vehicles/rocket_cart.fbx` (from kart-oozi, driver removed, our booster added); repainted with `Tools/Blender/kitmat.py` | opengameart.org/content/car-kit (Kenney upload), downloaded 20 Dec 2026 | CC0 1.0 (`Licenses/Kenney-CarKit-License.txt`) |
| Toy Car Kit (Kenney) | `Art/Vehicles/monster_truck.fbx` (from vehicle-monster-truck, repainted) | opengameart.org/content/toy-car-kit, downloaded 20 Dec 2026 | CC0 1.0 (`Licenses/Kenney-ToyCarKit-License.txt`) |
| Platformer Kit 4.1 (Kenney) | `Art/Props/crate.fbx`, `barrel.fbx`, `trampoline.fbx` (from spring), `tree.fbx`, `tree_pine_snow.fbx` (repainted) | opengameart.org/content/platformer-kit-0, downloaded 20 Dec 2026 | CC0 1.0 (`Licenses/Kenney-PlatformerKit-License.txt`) |
| Holiday Kit (Kenney) | `Art/Props/present.fbx` (from present-a-round, repainted) | opengameart.org/content/holiday-kit, downloaded 20 Dec 2026 | CC0 1.0 (`Licenses/Kenney-HolidayKit-License.txt`) |
| Nature Kit 2.1, Holiday Kit, City Kit (Suburban) 2.0, Car Kit 3.1 tractor (Kenney) | `Art/Scenery/sc_*.fbx` except sc_slide, sc_swings, sc_barn, sc_beach_hut, sc_umbrella, sc_pedestal (ours); repainted with `Tools/Blender/kitmat.py` | opengameart.org uploads of each kit, downloaded 20 Dec 2026 | CC0 1.0 (`Licenses/Kenney-*-License.txt`) |

Static fonts were instanced from the variable fonts with fontTools (weights 900/800); OFL permits this.
