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
- Player movement, flashlight, picking up clues, win/lose
- Camera effects like head bob and shake
- *Covers: Camera Movement*

**Brady Santos – Monster Programmer**
- Monster AI: following the player, speeding up after clues, catching the player
- Scare moments like phones ringing or lights going out
- *Covers: Enemies*

**Brandon Tse – Level Designer + Lighting**
- Builds the office map, places clues and lights
- Fog, flickering lights, making it dark and creepy
- *Covers: Lighting (2+ types)*

**Omar Kassim – Art + Animation**
- Finds or makes the monster and office models
- Animations: monster walking and attacking, doors opening
- *Covers: Animation*

**Isabelle Lee – UI + Sound + Story**
- Main menu, pause menu, game over screen, clue text
- All sounds and music
- Editing the final video
- *Covers: Menus*

## Gameplay Video
[Watch the gameplay video](https://drive.google.com/file/d/1LFUmxOeA0hoCB-ShCBfSuuDp6XASLZB8/view?usp=sharing)

## Gameplay Photos

| | |
|---|---|
| ![Main menu](Screenshots/01_main_menu.jpg) Main menu | ![Employee handbook](Screenshots/02_handbook.jpg) Instructions (employee handbook) |
| ![Midnight cutscene](Screenshots/03_midnight_cutscene.jpg) Intro cutscene: the clock hits midnight | ![Security incident clue](Screenshots/04_clue.jpg) Reading a clue |
| ![Emergency lights](Screenshots/05_emergency_lights.jpg) Blackout with emergency lights and the flashlight | ![Game over](Screenshots/06_game_over.jpg) Game over |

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
