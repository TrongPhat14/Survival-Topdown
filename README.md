# Survival Top-down

Survival Top-down is a single-player Unity action game built for mobile. Fight through five waves using a spread shot, a delayed bomb, and an explosive dash. Earn upgrades and collect orbiting swords as you fight toward the final Stone Golem encounter.

## Gameplay loop

1. Move through the arena and keep distance from melee and ranged enemies.
2. Use the basic attack, bomb, and repulse dash to control each wave.
3. Defeat enemies to gain EXP, choose upgrades, and collect sword drops.
4. Defeat the Stone Golem after the fifth wave and reach the exit.

## Key features

### Player combat

- Mobile joystick, keyboard/mouse, and gamepad input through Unity Input System.
- Auto-targeting selects a valid enemy within the configured attack range.
- Movement keeps control of the player's facing direction; pressing attack instantly faces the target for the shot, then returns rotation control to movement.
- Aim-aligned projectile spawning prevents shots from crossing through the player model during fast direction changes.
- Three-projectile spread attack with fixed three-charge resource and timed charge recovery.
- Bomb skill with delayed area damage and a Repulse dash that leaves fading 3D afterimages before the impact explosion.
- World-space range indicators are reused for the basic attack, bomb, and dash.

### Enemies and status effects

- Melee enemies chase with NavMesh and validate distance plus a `50` degree attack cone at the damage frame.
- Ranged enemies fire green homing poison projectiles that can be blocked by obstacles.
- Reapplying poison refreshes its duration. A ground aura, green bubbles that rise and pop, and colored damage numbers signal the effect.
- Enemy animation states cover idle, movement, attack, death, and victory.

### Waves and progression

- Five ScriptableObject-driven waves with increasing enemy count and spawn pressure.
- Melee and ranged enemies provide different EXP rewards.
- Level-ups offer a choice of upgrades while preserving excess EXP.
- Defeated enemies can drop sword pickups. Up to three swords orbit the player with their tips facing outward and damage enemies on contact.
- The Stone Golem appears after the final wave's regular enemies. It telegraphs its slam and charge, pauses between attacks, and unlocks the exit when defeated.
- The HUD shows wave progress, remaining enemies, EXP, and boss health. Players can retry after defeat or start a new run after victory.
- The settings panel pauses combat and saves separate volume levels for music and sound effects.

### Feedback and performance

- Camera shake, hit effects, skill VFX, damage popups, sound effects, and background music.
- Object pools reuse enemies, projectiles, dash afterimages, sword pickups, and damage popups.
- `Physics.OverlapSphereNonAlloc` is used for repeated target queries.
- Combat and progression values are separated into ScriptableObjects for quick balancing.

## Architecture

Gameplay responsibilities are split into focused components such as movement, facing, targeting, weapons, skills, health, progression, enemy movement, and wave control. Event-driven UI components observe gameplay state without owning combat logic, while factories manage pooled runtime objects.

Settings and level-up choices share a pause controller. Each releases its own pause request, and gameplay resumes when all requests are released. The wave and boss HUDs subscribe to wave state changes. Damage feedback listens to health events on the player and enemy prefabs.

## Technology

| Technology | Version / use |
|---|---|
| Unity | `6000.3.10f1` |
| Universal Render Pipeline | `17.3.0` |
| Input System | `1.18.0` |
| Cinemachine | `3.1.7` |
| AI Navigation | `2.0.10` |
| Language | C# |
| Primary build target | Android |

## Controls

### Mobile / Unity Editor UI

| Control | Action |
|---|---|
| Left joystick | Move |
| Main attack button | Fire spread shot |
| Blast | Place bomb |
| Repulse | Dash and explode |
| Play Again / Retry | Restart the current arena |
| Settings | Pause and adjust music and effects volume |

### Keyboard and mouse

| Input | Action |
|---|---|
| `WASD` | Move |
| `Space` or left mouse button | Basic attack |
| `Q` | Blast |
| `E` | Repulse |

### Gamepad

| Input | Action |
|---|---|
| Left Stick | Move |
| Button South | Basic attack |
| Button West | Blast |
| Button North | Repulse |

## Project structure

| Path | Responsibility |
|---|---|
| `Assets/Input` | Input Action assets, generated wrapper, and gameplay input adapter |
| `Assets/Scripts/Player` | Movement, facing, targeting, weapons, skills, and progression |
| `Assets/Scripts/Enemy` | Enemy pool, NavMesh movement, and melee, ranged, and boss behaviour |
| `Assets/Scripts/Combat` | Health, area damage, bombs, projectiles, statuses, and orbiting swords |
| `Assets/Scripts/Feedback` | World-space indicators, combat VFX, damage popups, and camera shake |
| `Assets/Scripts/UI` | HUD, upgrade choices, settings, boss health, and results |
| `Assets/Scripts/Wave`, `Assets/Scripts/GameFlow` | Wave sequencing, boss spawn, and exit sequence |
| `Assets/Scripts/Audio` | Music and sound effects |
| `Assets/Scripts/Data` | ScriptableObject definitions |
| `Assets/Data` | Tunable combat, enemy, progression, skill, and wave values |
| `Assets/Resources/Upgrades` | Upgrade assets loaded at runtime by the level-up menu |
| `Assets/Prefabs/Characters` | Player, enemies, and character models |
| `Assets/Prefabs/Combat`, `Assets/Prefabs/Projectiles` | Bomb, sword, pickup, and projectile prefabs |
| `Assets/Prefabs/Environment` | Arena walls and door pieces |
| `Assets/Prefabs/UI`, `Assets/Prefabs/VFX` | Canvas widgets and world-space feedback prefabs |
| `Assets/UI`, `Assets/Sprites`, `Assets/Materials` | UI artwork, gameplay sprites, and render materials |
| `Assets/Scenes/SampleScene.unity` | Main gameplay scene |

## Run the project

1. Clone the repository.
2. Add the project folder through Unity Hub using **Add project from disk**.
3. Open it with Unity `6000.3.10f1` and wait for package import and script compilation to finish.
4. Open `Assets/Scenes/SampleScene.unity`.
5. Enter Play Mode. The first wave begins automatically after a short delay.

`SampleScene` is already enabled in **Build Profiles > Scene List**.

## Build

1. Open **File > Build Profiles**.
2. Select Android and confirm `SampleScene` is enabled.
3. Wait until Unity finishes compiling and the Console contains no errors.
4. Choose **Build** and select an output location outside the `Assets` folder.

## Asset dependencies

The project references external Asset Store packages. Reimport the corresponding packages from **Window > Package Manager > My Assets** if models, materials, or animations are missing after cloning.

- Tiny Bird Duo PBR Polyart
- Elementary Dungeon Pack Lite
- Golem character and animation package used by the enemy prefabs

The repository includes the gameplay code, scenes, prefab configuration, custom materials, Input Actions, NavMesh data, Animator Controllers, and project-authored documentation.

## Current scope

- One arena and one complete five-wave run.
- Local single-player gameplay.
- Mobile-first UI with desktop and gamepad controls for development and testing.
