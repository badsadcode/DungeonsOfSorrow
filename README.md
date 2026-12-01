# Dungeons of Sorrow

A dark fantasy first-person game with hub worlds, character classes and grief made flesh.
It's a spiritual successor to the 90s fantasy shooters, with its own story, built in
**Godot 4.7.2 (C#, Forward+)** by Bad Ideas Works.

> The Weeping Saint carried the world's sorrow so mortals wouldn't have to. Then it was murdered,
> and every tear it held came back as something with claws.

**Devlog:** https://badsadcode.github.io/DungeonsOfSorrow/ (sources in `devlog/`, see `devlog/WRITING.md`)

## Running it

1. Install the .NET 8 SDK and Godot 4.7.2 **.NET/mono** edition.
2. Open `project.godot`, press **Build**, then **Play**.

| Key | Does |
|---|---|
| WASD, Space | move, jump (hold to hop, Quake style) |
| Left mouse | strike (hold to keep swinging) |
| Right mouse | the weapon's Penance ability |
| 1-4, mouse wheel | weapons |
| F1 | cycle the look: **1996**, **Remembered**, **Modern** |
| F5 | new level |
| F12 | save the Sorrow palette to `user://sorrow_palette.png` |
| Esc | release the mouse (click to grab it again) |

Command line, after `--`: `--seed 7 --preset dungeon --style castle --profile 0..2 --smoke-test --shots [--clean]`.

## What's in Milestone 0

- **Levels from NoorLevel** (the C# BadLevel), generated live on a worker thread: the `dungeon`
  preset in castle stone, with flooded crypts, spiked chasms, grates open to the sky and wall
  torches. Every torch is a real flickering light. Lifts and ladders are switched off for now,
  and doors are open (keys come with the hub work).
- **The retro look** (`scripts/Rendering`): a low-resolution 3D render stretched with nearest
  filtering, the 256-colour **Sorrow palette** with optional Bayer dithering, Quake-style stepped
  light falloff, light styles written as text (`"mmnmmommommnonmmonqnmmo"`), turbulent water
  and lava, a two-layer scrolling sky, square particles. On top of that: volumetric fog,
  moonlight shafts through grates, glow, SSAO, SDFGI, and shadows on the nearest torches. It's all
  driven by one **VisualProfile** resource (`visual_profiles/*.tres`).
- **The Flagellant** with Quake-flavoured movement (friction, air strafing, stair stepping,
  swimming), Health and **Penance** (gained by taking damage, spent on abilities).
- **Four placeholder weapons** built in code, swung procedurally (no animation files):
  Scourge (Flay), Censer-Flail with a simulated chain (Incense), Penitent's Maul (Contrition
  slam), The Grief Bell (Toll: spends all Penance to stun everything around you).
- **Sorrows**: weeping wraiths that float, hunt you by sight and claw. Their animation can
  run at a choppy 10 fps like original Quake models (the 1996 profile).

## Layout

```
scripts/Core       Game (sets everything up), input defaults, smoke test
scripts/Rendering  palette, VisualProfile, RetroScreen (post), materials, textures, light styles
scripts/World      NoorLevel -> Godot builder, torches, shadow budget, exit
scripts/Player     PlayerController (movement, health, penance)
scripts/Weapons    melee swing system, the Flagellant's four, smoke cloud
scripts/Enemies    Sorrow, spawner
scripts/UI         HUD
shaders/           world_lit, viewmodel, liquid, sky_portal, retro_post (+ shared stepped lighting)
libs/NoorLevel     vendored copy of NoorLevel (see below)
```

## NoorLevel

`libs/NoorLevel` is a copy of `NoorLevel/src/NoorLevel` from
[BadLevel](https://github.com/badsadcode/BadLevel), which is about 1 MB. A submodule would drag
in the whole ~560 MB repository. `libs/NoorLevel/VENDORED_FROM.txt` records the commit. To
update it:

```bash
tools/sync_noorlevel.sh ../BadLevel
```

## Replacing placeholders with real models

Weapons: a `.glb` with the grip at the origin and the handle pointing up (+Y in Godot, which is
+Z in Blender's default export). Swap it in for `BuildModel()` in
`scripts/Weapons/FlagellantWeapons.cs`. The swing poses stay the same.

## Testing

```bash
godot --headless -- --smoke-test
```

This walks, swings every weapon, uses every ability, flips through the looks, regenerates a
level and exits with code 0 if all went well. Run it without `--headless` to also save a
screenshot per look to `user://`.

---
*Studio motto #001: Code shall remain understandable to whichever AI inherits this mess.*
