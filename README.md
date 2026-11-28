# COMBAT SHOOTING

**Can you escape all seasons' waves?**

A top-down 2D zombie shooter made in **Unity 6** (6000.6.11f1, URP 2D) for **Windows, Web and Android**: keyboard and mouse, gamepad, or touch controls.

Made by **Ayush Pankaj** · [GitHub](https://github.com/ayushpankaj20-tech)

Play In Browser - (https://ayushpankaj20-tech.itch.io/combat-shooting-a-2d-game) - LINK.

![Main menu](Screenshots/menu_main.png)

---

## Gameplay

- **5 levels, one for each season:** January (day), March (night with flashlight), July (rain), September (desert) and December (snow). Each has its own map, weather, lighting and music.
- **3 waves per level.** Wave 3 is a **BOSS FIGHT** against that season's boss: The Butcher, Night Stalker, Hive Queen, The Warlord and Frost Titan, each with its own attacks.
- **5 starting guns:** pistol, SMG, shotgun, minigun (spin-up) and bomb launcher.
- **5 legendary guns** that replace them: flamethrower, laser rifle, homing rocket launcher, chain-lightning Tesla gun and freeze gun.
- **40 different upgrades**, rated Common, Rare, Epic and **Legendary**. You pick 1 of 3 cards before each wave, with a 10-second timer.
- **12 enemy types**, including runners, armoured brutes, gunmen, acid-spitting bugs, charging bugs, Bloaters that explode, Eaters that ambush, Headless zombies that keep running after death and Splitter bugs.
- **Power-up drops:** DAMAGE x2, SUPER SPRINT and GOD MODE.
- **Endless mode:** 30 waves, the map changes every wave and bosses arrive in groups. You can continue from the wave you died on.
- Per-level difficulty, save progress, a PC/Mobile control switch, and audio settings (music 0–200%).

| | |
|---|---|
| ![Boss fight](Screenshots/boss_fight_banner.png) | ![Legendary upgrade](Screenshots/upgrade_legendary.png) |
| ![Frost Titan](Screenshots/boss_frost_flamethrower.png) | ![Mobile controls](Screenshots/mobile_controls.png) |
| ![Endless mode](Screenshots/endless_info.png) | ![HUD](Screenshots/hud_new.png) |

## Controls

| PC | Mobile |
|---|---|
| **WASD** move · **Mouse** aim · **Left click** shoot | Left stick move |
| **Shift** sprint · **R** reload | Right stick aim + shoot |
| **G / 1–5 / Mouse wheel / Q** switch gun | SPRINT · RELOAD · SWAP buttons |
| **Esc / P** pause · **F2** show/hide touch controls | Gamepad is also supported |

---

## Code overview (for reviewers)

About **6,500 lines of C#** in 51 scripts (`Assets/Scripts`). Everything, including every scene and the whole UI, is **built from code**, so the game can be rebuilt with one menu click.

| Area | Scripts |
|---|---|
| **Scene building (editor tools)** | `LevelBuilder` builds all 5 level maps from a seeded random layout (roads, camps, wrecks, forests, weather) and the main menu. `GameSceneBuilder` builds the player, guns, enemy and boss prefabs. `AudioBuilder` wires up the sound library. `ArtImportRules` sets sprite import settings automatically. Menu: **ZS > Rebuild ALL**. |
| **Game flow** | `WaveManager` is a state machine (Upgrade → Intro → Fighting → Cleared → Complete / GameOver) with per-level difficulty, boss groups and endless wave generation. `EndlessRun` keeps the run going across map changes and supports continue-on-death. `Progress` handles saves. |
| **Player** | `PlayerController` handles movement, sprint and stamina, mouse/gamepad/touch aim, and walking through cover. `PlayerShooter` runs the gun system (spread, pellets, spin-up, grenades, flame, hitscan laser, homing rockets, chain lightning, freeze). `PlayerHealth` and `PlayerStats` handle health and the upgrade effects. |
| **Enemies** | `EnemyChase` covers steering, obstacle avoidance with sticky side choice, separation, sprint bursts, charge wind-ups and ranged attacks. `EnemyHealth` covers burning, chilling and freezing, knockback, death animations and drops. `Boss` has the 5 boss AIs. `Bloater`, `Eater`, `Headless` and `Splitter` are the special zombies. |
| **Upgrades** | `Upgrades`: 40 upgrades with rarity-weighted offers. |
| **Effects** | `Projectile` (pooled), `Fx` (explosions, beams, lightning, blood, decals), `WeatherFX` (rain and lightning, snow), `CameraFollow` (screen shake). |
| **UI** | `UIKit`, a small library for building styled TextMeshPro UI from code. `GameUI` (HUD, boss bar, upgrade cards, pause), `MainMenuUI`, `MobileControls` / `VirtualJoystick`, and `CurvedText`, which bends text along an arc. |
| **Audio** | `SoundLibrary` (pooled 2D audio, death sounds by enemy type, zombie groans), `MusicPlayer`, and `EndlessMusic` (a playlist that keeps playing across scene loads). |

---

## Note on art files

Some sprites can be **used in the game but not shared as files**, so they are **not included in this repository**:

- **tokka – Top Down Basic Set:** the player, the officer/gunman zombie and the brute zombie (`Assets/Art/Player`, `Assets/Art/Enemies/Officer`, `Assets/Art/Enemies/Brute`).
- **CraftPix.net – Free Battle Location Top Down Tileset:** ground and road tiles, barrels, rocks, tires, logs, stumps and cacti (`Assets/Art/Env/Ground`, `Assets/Art/Env/Props`, `Assets/Art/Ground`, `Assets/Art/Env/Desert/cactus_*`).

To run the project yourself, download those free packs from the links below and place the images in the folders listed above. All the code, scenes, other art, music and sounds are included.

---

## Credits

**Game design and programming:** Ayush Pankaj

### Art
| Asset | Author | License |
|---|---|---|
| Player, officer and brute zombie: "Top Down Basic Set" | **tokka** ([tokka.itch.io](https://tokka.itch.io/top-down-basic-set)) | Free for free and commercial projects *(files not included)* |
| Zombie sprite: "Top Down Animated Zombie Set" | **Riley Gombart** ([OpenGameArt](https://opengameart.org)) | OGA-BY 3.0: *"Zombie Sprite by Riley Gombart"* |
| Runner zombie: "Animated Top Down Zombie" | OpenGameArt | CC0 |
| Alien bugs: "Top-down Alien Bug Sprites" | **W_K_Studio** ([whiteknightstudios.itch.io](https://whiteknightstudios.itch.io)) | CC0 |
| Camp props, tents, logs, crate, boulders, stones, grass, shrubs, mud ground, snowy pines: "Top-down Tiled RPG Assets" and "Seamless 64px RPG Tiles" | **CodeSpree** ([codespree.itch.io](https://codespree.itch.io/top-down-tiled-rpg-assets)) | CC BY-SA 4.0 |
| Ground tiles, rocks, barrels, tires, logs, stumps, cacti: "Free Battle Location Top Down Tileset" | **CraftPix.net** ([license](https://craftpix.net/file-licenses/)) | CraftPix free license *(files not included)* |
| Trees, bushes and palms: "Top down foliage collection" (snow versions edited for this game) | **Warlock's Gauntlet artists:** rAum, jackFlower, DrZoliparia, Neil2D | CC-BY 3.0 |
| Trees with shadow: "Trees Top-down fake shadow" | **Prime_8** (OpenGameArt) | CC0 |
| Cars: "Free Top Down Car Sprites" | **Unlucky Studio** (sujit1717, OpenGameArt) | CC0 |
| Effects (bullets, glow, smoke, explosions, health orb) and UI panels | Made for this game | – |

### Music
**Music by Tanner Helland**: [tannerhelland.com/music](https://tannerhelland.com/music) · [github.com/tannerhelland/free-music](https://github.com/tannerhelland/free-music)
Licensed under [Creative Commons Attribution 4.0](https://creativecommons.org/licenses/by/4.0/). Volume was normalized and the tracks re-encoded to MP3.
Tracks: *Dark Knight* (main menu), *Defiance* (Level 1), *Retribution* (Level 2), *Deeper* (Level 3), *King of the Desert* (Level 4), *Assault on Mist Castle* (Level 5).

### Sound
- All gun, reload, explosion, zombie, boss and wave sounds are **original**, generated for this game.
- Upgrade pick sound: "Interface Sounds" by **Kenney** ([kenney.nl](https://kenney.nl)), CC0.

### Tools
Unity 6 · Universal Render Pipeline 2D · TextMesh Pro · Unity Input System

The full credits list is also in [`CREDITS.txt`](CREDITS.txt) and on the in-game **CREDITS** screen.

---

© 2026 Ayush Pankaj. The code is shared so it can be viewed. Third-party assets remain under their own licenses, listed above.
