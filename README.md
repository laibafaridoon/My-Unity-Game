# Whisper Woods: The Forest That Remembers

An educational fantasy adventure and environmental puzzle game for children (ages 6–12), developed in Unity for **CSC495 – Game Development** at **COMSATS University Islamabad, Abbottabad Campus** (Instructor: Dr. Syed Faraz Ahmad).

---

## Group Roster
- **Malaika Khushal**
- **Laiba Faridoon** (`SP24-BSE-037`)

---

## Engine & Technical Info
- **Unity Version:** `6000.6.5f1` (Unity 6, Universal Render Pipeline / URP)
- **Language:** C#
- **Platform:** Windows PC Prototype (60% Milestone – Polluted Pond Vertical Slice)

---

## Scenes to Demonstrate (Build Order)
1. `Assets/Scenes/Main menu.unity` – Whisper Woods main menu with background music, Play, Options (volume slider & music toggle), and Quit buttons.
2. `Assets/Scenes/LoadingScreen.unity` – Asynchronous scene loader with progress bar and percentage display.
3. `Assets/Scenes/Level1.unity` – Playable Polluted Pond mission featuring:
   - Third-person explorer player with `CharacterController`, `CapsuleCollider`, animations, and Cinemachine follow camera
   - **Lumi** (`LumiCompanion`) – Magical fox companion that follows the player, gives context-aware hints, and reacts to progress
   - **Tiko** (`TikoNPC`) – Worried turtle near the pond who celebrates when the pond is restored
   - **Realistic Polluted Pond** (`PondEnvironment` + `SimpleWaterURP`) surrounded by river stones, swaying grass/wildflowers, and floating pollution sludge that transitions visibly from *Polluted → Recovering → Restored*
   - **Waste Collection & Sorting Puzzle** – 6 waste items (`Plastic Bottle`, `Plastic Cup`, `Newspaper Roll`, `Cardboard Box`, `Apple Core`, `Banana Peel`) and 3 color-coded sorting bins (`PLASTIC`, `PAPER`, `ORGANIC`)
   - **Progression & Rewards** – Forest Health bar, XP, Magic Crystals, unlocked Forest Gate, Heart Tree preview area, HUD, Dialogue Box, and audio feedback

---

## Gameplay Controls
| Key | Action |
|-----|--------|
| `W A S D` / Arrow Keys | Move Explorer |
| `Left / Right Shift` | Run |
| `Space` | Jump |
| `E` | Interact (Talk to Tiko/Lumi, Pick Up Waste, Sort into Bin, Collect Crystal) |
| `H` | Ask Lumi for a Hint |
| `Esc` | Pause / Resume Menu |

---

## How to Open & Run in Unity
1. Clone this repository (`git lfs pull` if Git LFS assets are not automatically fetched).
2. Open the project folder in **Unity Hub** using **Unity `6000.6.5f1`**.
3. Open `Assets/Scenes/Main menu.unity` (to play from the menu flow) or `Assets/Scenes/Level1.unity` (to jump straight into gameplay).
4. Press the **Play** button in the Unity Editor.

---

## Known Limitations (60% Milestone)
- Only the **Polluted Pond** mission (and teaser **Heart Tree** gate unlock) is playable in this 60% milestone; remaining areas from the GDD (*Forgotten Grove*, *Animal Habitat*, full *Heart Tree* restoration) are planned for the final 100% submission.
- Stylized procedural 3D models are used for Lumi, Tiko, waste props, and sorting bins in the prototype.
