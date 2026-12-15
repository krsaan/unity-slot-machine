# Jackpot Slots

A playable 3-reel slot machine built in **Unity 6** (UGUI), with smooth scrolling reels, a weighted RNG,
a progressive jackpot and a one-click WebGL build.

## Game Overview

Pull the lever (or press **SPIN**) to spin three reels. The reels stop one after another.
**You win when all three symbols on the middle line match.**

| Symbols on the middle line | Pays (x bet) | Odds of this line |
|---|---|---|
| 7 7 7 | x100 **+ the jackpot pool** | 1 in 1,728 |
| BAR BAR BAR | x25 | 1 in 216 |
| Bell Bell Bell | x10 | 1 in 64 |
| Cherry Cherry Cherry | x3 | 1 in 8 |
| Cherry Cherry (anything) | x1 (bonus) | 1 in 8 |

You start with 1,000 credits and can bet 10 / 25 / 50 / 100 with the arrow buttons.
Run out of credits and a YES / NO popup offers a fresh start.

## Run the WebGL Build

Browsers block WebGL games opened by double-clicking `index.html`, so serve the folder locally.
From the repository root run:

```bash
python serve.py
```

Then open <http://localhost:8000> in Chrome, Edge or Firefox.
(`serve.py` also sends the headers needed for compressed Unity builds. For an uncompressed build,
`cd Build/WebGL && python -m http.server 8000` works too.)

## Run / Edit the Project

1. Install **Unity 6** and open this folder with Unity Hub.
2. Open `Assets/Scenes/Main.unity` and press **Play**.
3. Rebuild the WebGL player with **Slot Game > Build WebGL**.

## Controls

| Action | Mouse | Keyboard |
|---|---|---|
| Spin | Click the red lever or **SPIN** | Space |
| Change bet | Arrow buttons in the BET box | Left / Right arrow |
| Auto-spin on / off | **AUTO** button | A |
| Music on / off | **MUSIC** button | M |
| Paytable | **PAYTABLE** button | |

## Bonus Features

- **Progressive jackpot** - 5% of every bet feeds a pool that 7-7-7 pays out on top of its normal prize.
- **Cherry-pair bonus** - two cherries on the first two reels return your bet, softening near-misses.
- **Auto-spin** - keeps spinning until you switch it off, open the paytable or run out of credits.
- **Win feedback** - the payline glows, the win amount counts up with a pulse, and a jackpot shakes the machine.
- **Background music and sound effects** - a looping chiptune track plus lever, spin, reel-stop, win and jackpot sounds. Music can be toggled and the choice is remembered.
- **Best win tracker** - your biggest win is remembered between sessions (browser storage).
- **Keyboard controls** - everything playable without the mouse.
- **Adjustable bet** with a live balance, win and jackpot display.
- **Paytable popup** generated from the game data, so it can never disagree with the real rules.
- **Game-over popup** with restart.

## Thought Process / Approach

**Logic and visuals are separate.** The rules live in plain C# classes (`Assets/Scripts/Core`) with no
dependency on scenes or animation, and the Views only display what the controller tells them.

| Folder | Responsibility |
|---|---|
| `Core/` | `Wallet`, `JackpotPool`, `PayoutEvaluator`, `WeightedSymbolPicker`, and the data assets `SymbolData` / `SlotMachineConfig` |
| `Gameplay/` | `Reel` (animation), `LeverView`, `SlotMachineController` (runs one spin start-to-finish) |
| `UI/` | `HudView`, `PaytablePopup`, `GameOverPopup` |
| `Audio/` | `SlotAudio` (effects + music) |
| `Editor/` | One-click scene builder and WebGL build script |

**Fair, unpredictable outcomes.** The result of a spin is rolled *before* the reels move, using a
weighted pick from a `System.Random` seeded from a fresh GUID (hidden behind an `IRandomSource` interface so it can
be swapped or unit-tested). The animation only *reveals* that result, so it can never cheat or desync.
Each of the 9 visible cells is an independent roll; only the middle row counts.

**Smooth reels with 5 images.** A reel is a ring of 5 symbol images (3 visible + 1 hidden above and below).
Spinning slides them down by a fraction of a symbol; each time a whole symbol has passed, they shift one slot and a
new symbol appears at the top. To stop, the reel queues the winning symbols to be the next ones to enter, then eases
out over *exactly* the distance needed for them to slide into place, matching the spin speed at the start of the
slow-down so there is no jolt. A small damped bounce on landing makes it feel heavy.

**Tunable without code.** Odds, payouts, bets, jackpot seed and reel timings are `ScriptableObject` assets in
`Assets/Data`. Current odds give a return-to-player of roughly **88%** (70% from 3-of-a-kind, 12.5% from the cherry
bonus, ~5% recycled through the jackpot pool) and about 27% of spins pay something.

**Scene generation.** `Slot Game > Build Everything` assembles the prefabs, data, animation clip and scene
from the art so the project can be rebuilt from scratch reproducibly.

## Credits

Art provided with the assignment. The music loop and sound effects are synthesised for this project (no third-party audio).
