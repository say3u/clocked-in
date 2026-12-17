# Clocked In: After Midnight

## Group Members
- Brandon Tse
- Isabelle Lee
- David Nguyen
- Brady Santos
- Omar Kassim

## Description
A first person horror game set in an office after hours. You wake up at your desk just before midnight. When the clock hits 12, the power cuts out, the exits lock, and something starts hunting you through the building.

Search the office with your flashlight for clues: notes, emails, an incident report, an employee ID and more. Together they point you to a hidden lab, the code for its keypad, and the keycard that lets you take the elevator out. The monster wanders the floor, screeches when it spots you, chases you, and searches where it lost you. It gets faster with every clue you find. If it catches you, it's game over. Escape in the elevator to win.

## Controls

| Key | Action |
|---|---|
| WASD | Move |
| Mouse | Look around |
| Shift | Sprint (uses stamina) |
| C | Crouch |
| E | Interact / pick up clues |
| F | Flashlight on/off |
| Esc | Pause |
| Space | Skip the intro cutscene |

## Roles

**David Nguyen – Player Programmer**
- Player movement, sprint and stamina, crouching, and the first-person businessman body with idle/walk/run animations
- Flashlight, intro cutscene (waking up at the desk as the lock screen hits midnight), head bob, camera shake when the monster is close
- Player sounds: footsteps, heavy breathing, a heartbeat that speeds up near the monster
- Tuning the monster AI (wandering, screeching, chasing, searching, getting faster per clue), its animations, sounds and the jumpscare
- City skyline outside the office windows, office textures, crosshair, hints, NavMesh bakes
- *Covers: Camera Movement*

**Brady Santos – Monster Programmer**
- Monster prefab, NavMesh chasing and links between rooms
- Field of view with walls blocking its sight, wandering when it can't see you, following for a few seconds after losing you
- Monster hitboxes and audio slots
- *Covers: Enemies*

**Brandon Tse – Level Designer**
- Built the office map in Blender (rooms, bathroom, server room, lab, posters and paintings)
- Wrote and placed the clues in story order, the notes hotbar, the locked manager office and storage master key
- Lab keypad and animated lab door, animated elevator escape, ceiling lights, first-person hand and flashlight model
- *Covers: Animation (doors, elevator)*

**Omar Kassim – Lighting + Atmosphere**
- Power outage at midnight with the lights flickering first
- Pulsing red emergency lights
- Claw marks, hand prints and blood around the office and lab
- *Covers: Lighting (2+ types: office lights, emergency lights, flashlight)*

**Isabelle Lee – UI**
- Main menu, instructions panel, pause menu
- In-game HUD: stamina bar, interaction prompt, clock counting to midnight
- Game over screen with retry and main menu buttons
- *Covers: Menus*

## Gameplay Video
[link]

## Gameplay Photos

## Extra

### Credits
Sounds and other outside assets are listed in [CREDITS.md](CREDITS.md).

### Opening the project

Open this project in Unity **6000.6.2f1**, open `Assets/Scenes/MainMenu.unity`, and press Play (the game itself is `Assets/Scenes/SampleScene.unity`). Blender is not required: the office map used by Unity is `Assets/HorrorGame_Office.fbx`, with its materials and textures in `Assets/OfficeAssetPack`.

### Editing the office map

The editable Blender files are in `SourceArt/Blender`, outside Unity's `Assets` folder. After editing and saving `HorrorGame_Office.blend`, export the Unity version from the project root:

```sh
blender --background --python SourceArt/Blender/export_for_unity.py
```

Only the person editing the map needs Blender. Commit the updated `.blend` source and `.fbx` export together. Keep the existing `.fbx.meta` file so Unity preserves the map's scene references and material assignments.
