# BUNNY TRAIL — Production Workflow
### From empty folder to live on Google Play (v1.0)

**Source of truth for design:** [GDD.md](GDD.md) (Game Design Document v1.0)
**This document:** the exact, ordered sequence of steps we follow to build, monetize, package and publish the game.
**Engine:** Unity 6 (latest LTS) · C# · URP 2D · Android (AAB) · Google AdMob · Unity IAP

---

## How to use this document

1. We work **strictly in order**, phase by phase, step by step. Each step has an ID (e.g. `3.4`).
2. To resume in a new session, say: **"Continue Bunny Trail from step X.Y"** (or "next step").
3. Every step ends with a **Done when** check. A step is not done until that check passes.
4. Every phase ends with a **Phase Gate**. We only move on when every gate item passes, then we make a git tag (`phase-N-done`).
5. Decisions marked **D#** are listed in the [Decisions Register](#decisions-register). Confirm them before the step that needs them.
6. When a step is finished, its box in the [Progress Tracker](#progress-tracker) gets ticked.

### Who does what

| Tag | Meaning |
|---|---|
| **[YOU]** | Only you can do it: creating accounts, paying fees, identity verification, clicking in the Unity Editor/Play Console/AdMob, testing on physical phones, legal decisions. |
| **[CLAUDE]** | I do it: C# code, editor tools, tests, config files, level data, build scripts, docs, store text drafts. |
| **[BOTH]** | I prepare / instruct, you execute or verify (e.g. I write the code, you press Play and report what you see). |

### Ground rules

- **Logic first, art later.** Gameplay is built with placeholder graphics so we never block on art.
- **Puzzle logic is pure C#** (no `MonoBehaviour`), so it can be unit-tested, solved by a solver, undone, and hinted.
- **Ads never touch puzzle logic.** All ad/IAP code lives behind interfaces in a `Services` layer.
- **Test ads only** until the production release step. Never click your own live ads (AdMob will ban the account).
- **Commit after every step**, tag after every phase.
- **Back up the upload keystore** in at least two places the moment it's created (step 8.6). Losing it is painful.

---

## Timeline overview (solo developer + Claude, realistic estimates)

| Phase | Name | Estimate | Can overlap with |
|---|---|---|---|
| 0 | Accounts, tools & project setup | 2–5 days (account verification waits) | — |
| 1 | Rules spec & core puzzle model | 3–5 days | Art sourcing (6.1) |
| 2 | Playable prototype | 4–6 days | Art production |
| 3 | Full mechanics, undo, solver, level tools | 7–10 days | Art production |
| 4 | Game flow, progression, save, economy | 5–7 days | Art production |
| 5 | Monetization: AdMob, consent, rewarded, interstitial, IAP | 5–7 days | Art production |
| 6 | Art & audio integration | 1–4 weeks (depends on D4) | Phases 2–5 |
| 7 | Level production (40 levels) & tutorial | 8–12 days | — |
| 8 | Release preparation (legal, Play Console, signing) | 3–5 days | — |
| 9 | Closed testing (≥14 days, ≥12 testers) + polish & QA | 14–21 days | — |
| 10 | Production access & launch | 2–10 days (Google review) | — |
| 11 | Post-launch | ongoing | — |

**Total: roughly 12–16 weeks.** The biggest fixed waits are Google account verification (Phase 0), the 14-day closed test (Phase 9) and Google's review (Phase 10). Start Phase 0 accounts **today**.

---

## Progress Tracker

- [x] **Phase 0** — Accounts, tools & project setup *(project/tooling done; accounts deferred by owner until after device testing)*
- [x] **Phase 1** — Rules spec & core puzzle model
- [x] **Phase 2** — Playable prototype
- [x] **Phase 3** — Full mechanics, undo/reset, solver & level tools
- [x] **Phase 4** — Game flow, progression, save & economy
- [x] **Phase 5** — Monetization (AdMob + consent + IAP) *(Google test ad IDs until the owner creates the AdMob app)*
- [x] **Phase 6** — Art & audio production and integration
- [x] **Phase 7** — Level production & interactive tutorial *(owner device playtest pending)*
- [ ] **Phase 8** — Release preparation *(build pipeline, docs, store assets done; owner steps in docs/RELEASE.md)*
- [ ] **Phase 9** — Closed testing, polish & QA
- [ ] **Phase 10** — Production access & launch
- [ ] **Phase 11** — Post-launch

Current step: **Owner device test of `Builds/Android/BunnyTrail-1.0.0-test.apk`**, then docs/RELEASE.md

---

## Build Log & deviations (kept by Claude)

- **2026-11-24 — Owner direction:** build everything autonomously through Phase 7 + packaging (Phase 8 build steps only). Owner creates Google Play / AdMob accounts and publishes after testing on device. All art and audio designed by Claude in one consistent style. All decisions use the recommended defaults below unless noted.
- **Engine:** Unity **6000.3.29f1** (Unity 6.3 LTS), URP 2D template, project at `BunnyTrail/`.
- **Art (D4):** original "Paper & Felt Garden" style generated procedurally by `art/*.py` (cut-paper layers, cream cut edges, soft shadows, paper grain, stitched accents). Rabbit is a cut-out rig animated in code (no Animator assets).
- **Audio (D5):** original music & SFX synthesized by `art/gen_audio.py`.
- **Font:** Roboto Black/Bold (Apache 2.0) for UI text; logo lettering hand-built in the art generator.
- **D16 changed:** no DOTween — a tiny in-house tween engine (`Tween.cs`) avoids an Asset Store dependency.
- **D11 deferred:** Firebase needs an account/config file; analytics calls go through `Analytics.Log` so Firebase can be plugged in later.
- **Structure deviations:** one scene (`Main.unity`) built entirely from code; assemblies are Core / Runtime / Editor / Tests (UI, Game and Services live in Runtime). Levels are text assets parsed at runtime (still data-driven; Level Editor window + validator provided) instead of one ScriptableObject per level.
- **Undo:** snapshot history (boards are tiny) instead of diff commands — exact restore guaranteed by tests.
- **Ads:** one rewarded ad unit (`rv_main`) serves all five rewarded placements (placement tracked in analytics) plus one interstitial unit — fewer units to set up, better fill. Test ad IDs in `AdConfig.cs` until the owner's AdMob app exists.
- **IAP:** Unity IAP 5.5.1 (Google Play Billing). Grant-then-confirm; unconfirmed orders re-delivered on launch. Local receipt validation skipped for v1.0 (needs the Play Console licence key).
- **Levels:** 40 levels (W1 1→11 moves, W2 3→13 moves) built from hand-made templates with solver-assisted placement (`tools/levels_design.py`), every level validated and scored by the solver; a test checks all shipped levels.
- **Hints:** solution precomputed in the background at level start; hints are never consumed when one can't be shown.
- **Signing:** the upload keystore is the owner's to create (docs/RELEASE.md step 5); builds use the debug key until `keystore.properties` exists.
- **QA:** a Windows dev build with `-autoshot` walks the game and saves screenshots for visual checks.

---

## Decisions Register

Confirm each before the step listed. Recommended defaults are chosen to keep v1.0 lean, policy-safe and shippable.

| ID | Decision | Recommended default | Needed by | Status |
|---|---|---|---|---|
| D1 | Android package name (permanent, can never change after first upload) | `com.<yourstudio>.bunnytrail` | 0.6 | Confirmed: `com.papergarden.bunnytrail` (change in `ProjectSetup.cs` before the first upload if you want another) |
| D2 | Play developer account type | **Personal** (cheaper/faster). Note: new personal accounts must run a closed test with ≥12 testers for ≥14 days before production. Organization accounts need a D-U-N-S number but skip that rule. | 0.2 | Confirmed (default) |
| D3 | Target audience (Play "Target audience" + Families policy) | **Ages 13+ (general audience)**, store text not aimed at children, AdMob max ad content rating **G**. Choosing under-13 is possible but triggers the Families Policy (child-directed ad requests, no personalized ads, extra review). The GDD says "family audiences" — this resolves that. | 5.1 | Confirmed (default) |
| D4 | Art source (Whimsical Paper Garden) | Commission one 2D artist for rabbit + obstacle kit + 2 backgrounds + UI kit, rigged with Unity 2D Animation (cut-out/bone animation suits the paper-cut style). Alternatives: draw it yourself, licensed asset packs, AI-assisted art cleaned up by hand (check the tool's commercial license). | 6.1 | Confirmed (default) |
| D5 | Audio source | Licensed royalty-free music (2 tracks + menu) and SFX packs; keep license receipts in `docs/licenses/`. | 6.6 | Confirmed (default) |
| D6 | Undo policy | **5 free undos per level visit.** Reset is always free and unlimited (but doesn't refill undos). Out of undos → "+5 Undos" via rewarded ad or 20 coins. | 3.6 | Confirmed (default) |
| D7 | Hint policy | Start with **3 free hints**. Each hint costs **40 coins** or **1 rewarded ad**. Hints do **not** reduce stars. | 4.6 | Confirmed (default) |
| D8 | Coin economy values | See [Appendix B](#appendix-b--economy-rewards--ad-placements). | 4.6 | Confirmed (default) |
| D9 | Interstitial frequency | Every **4** completed levels, never before level 8 is completed, ≥120 s between interstitials, ≥90 s after any rewarded ad, never in the first session's first 3 minutes. | 5.6 | Confirmed (default) |
| D10 | IAP scope for v1.0 | **Remove Ads** (non-consumable, removes interstitials only) + **3 coin packs**. Rabbit cosmetics bought with coins. Garden themes / premium level packs deferred to post-launch. | 5.8 | Confirmed (default) |
| D11 | Analytics & crash reporting | **Firebase Analytics + Crashlytics** (free) for level funnel (where players quit) and ad-frequency tuning. Alternative: none, rely on Play Console + AdMob reports. | 5.10 | Confirmed (default) |
| D12 | Screen orientation | **Portrait only** (one-handed play). | 0.7 | Confirmed (default) |
| D13 | Minimum Android version | **API 24 (Android 7.0)**. Target API = latest required by Play (API 36+ as of late 2026). | 0.7 | Confirmed (default) |
| D14 | Daily reward in v1.0 | **Yes, simple**: one free coin gift per day, rewarded ad doubles it. | 4.6 | Confirmed (default) |
| D15 | Languages | **English only** for v1.0; text kept in a string table so localization is cheap later. | 4.1 | Confirmed (default) |
| D16 | Tween library | **DOTween (free)** for obstacle slides, UI pops, camera nudges. | 2.1 | Confirmed (default) |
| D17 | Rabbit-activated pressure plates | **Defer to v1.1.** v1.0 plates are activated only by objects (crate/rock/acorn). Keeps pathfinding a simple BFS. | 1.1 | Confirmed (default) |
| D18 | Studio / developer name shown on Play | Your choice (also used in package name and privacy policy) | 0.2 | Placeholder: "Paper Garden Games" |

---

# PHASE 0 — Accounts, Tools & Project Setup

**Goal:** Every account, tool and empty project is ready, and the slow external verifications are already running.

### 0.1 Confirm decisions D1, D2, D12, D13, D16, D18 — [YOU]
- Read the Decisions Register; accept defaults or change them. I update the table.
- **Done when:** those rows say "Confirmed".

### 0.2 Create the Google Play Developer account — [YOU] ⏱ start immediately
- Go to Play Console sign-up, pick account type (D2), pay the one-time US$25 fee.
- Complete **identity verification** (government ID; for organizations also D-U-N-S). This can take several days.
- Verify the contact email and phone number.
- Use a Google account you will keep forever (ideally a dedicated one for the studio).
- **Done when:** Play Console home page loads with no pending verification banner (it's fine to continue other steps while waiting).

### 0.3 Create the Google AdMob account — [YOU]
- Sign in to AdMob with the same Google account, accept terms, fill in payment/tax info later (needed before payouts, not before testing).
- Don't create the app yet (step 5.2).
- **Done when:** AdMob dashboard loads.

### 0.4 Create a Google Payments merchant profile — [YOU]
- Play Console → Setup → Payments profile → create merchant account (needed to sell IAP).
- Note: for monetized apps Google may show the developer's address on the store page — decide what address you're comfortable using.
- **Done when:** merchant profile is active.

### 0.5 Install tools — [YOU]
1. **Unity Hub** → install the newest **Unity 6.x release marked LTS**, with modules: **Android Build Support** (+ OpenJDK + Android SDK & NDK Tools).
2. **Git for Windows** + **Git LFS** (`git lfs install`).
3. An IDE: **Visual Studio 2022 Community** (with "Game development with Unity" workload) or **JetBrains Rider**.
4. Android phone with **Developer options + USB debugging** enabled (ideally one low-end and one mid/high-end device).
5. Image editor (Krita / Photoshop / Affinity) for art handling.
- **Done when:** `git --version`, `git lfs version` work in a terminal, and Unity Hub shows the LTS editor with Android modules.

### 0.6 Create the Unity project — [BOTH]
- [YOU] Unity Hub → New project → template **"Universal 2D"** → location `D:\BunnyTrail`, name `BunnyTrail` (Unity will create `D:\BunnyTrail\BunnyTrail` — we'll keep the Unity project in that subfolder and docs in `D:\BunnyTrail\docs`).
- [YOU] Edit → Project Settings → Player: Company Name (D18), Product Name `Bunny Trail`, Package Name (D1).
- **Done when:** the empty project opens without errors.

### 0.7 Configure Android build target & player settings — [BOTH]
- [YOU] File → Build Profiles → Android → **Switch Platform**.
- [YOU] Apply the settings in [Appendix D](#appendix-d--android-player-settings-cheat-sheet) (I'll walk you through each field).
- **Done when:** an empty development build installs and runs on your phone (Build And Run with USB).

### 0.8 Version control — [CLAUDE] + [YOU]
- [CLAUDE] `git init` at `D:\BunnyTrail`, add Unity `.gitignore`, `.gitattributes` with LFS rules (`*.psd *.png *.wav *.mp3 *.ogg *.ttf *.fbx`), and `README.md`.
- [YOU] Optional but recommended: create a **private** GitHub repository and push (off-site backup).
- **Done when:** first commit exists and `git lfs ls-files` tracks binary types.

### 0.9 Project folder structure & assemblies — [CLAUDE]
```
Assets/_Project/
  Scripts/
    Core/        BunnyTrail.Core.asmdef      (pure C#: grid, rules, pathfinding, undo, solver)
    Game/        BunnyTrail.Game.asmdef      (MonoBehaviours: board view, input, rabbit, puzzle flow)
    UI/          BunnyTrail.UI.asmdef        (screens, HUD, popups)
    Services/    BunnyTrail.Services.asmdef  (save, ads, IAP, audio, analytics, haptics)
    Editor/      BunnyTrail.Editor.asmdef    (level editor, solver window, validator, build script)
  Tests/EditMode/  BunnyTrail.Tests.asmdef
  Levels/World1/ Levels/World2/
  Art/  Audio/  Prefabs/  Scenes/  Settings/  Fonts/
```
- Scenes: `Boot` (consent, SDK init, load save) → `Menu` (main menu, world/level select, store, collection, settings) → `Game` (puzzle).
- [YOU] Install packages via Package Manager: **Input System**, **2D Animation**, **2D PSD Importer**, **2D Sprite**, **Test Framework**, **TextMeshPro** (bundled in uGUI), **DOTween** (Asset Store, D16).
- **Done when:** project compiles, Test Runner shows the empty EditMode test assembly.

### 0.10 Command-line build & test scripts — [CLAUDE]
- `Editor/BuildScript.cs` with `BuildDevApk()` and `BuildReleaseAab()` entry points, plus a `tools/` PowerShell script to run Unity in batchmode for tests and builds, so I can run tests/builds from the terminal.
- **Done when:** `tools/run-tests.ps1` runs EditMode tests headless and reports results.

### ✅ Phase 0 Gate
- [ ] Play developer account created (verification may still be pending)
- [ ] AdMob account created
- [ ] Unity project builds and runs on a phone
- [ ] Git repo with LFS, first commit, tag `phase-0-done`

---

# PHASE 1 — Rules Specification & Core Puzzle Model

**Goal:** A precise, unambiguous rulebook and a fully unit-tested pure-C# puzzle engine. No visuals yet.

### 1.1 Write the Rules Spec — [CLAUDE], approve [YOU]
- Expand [Appendix A](#appendix-a--rules-spec-proposed-defaults) into `docs/RULES.md`: coordinate system, every tile & obstacle type, what blocks whom, move definitions, move counting, explosion pattern, plate/gate links, win condition, star formula.
- Confirm D17.
- **Done when:** you approve `RULES.md`. Every later step implements exactly this.

### 1.2 Grid & board state model — [CLAUDE]
- `GridPos`, `Direction`, `TerrainType` (Grass, Wall, Gap, BridgedGap, Plate), `BoardState` (terrain layer + object list + mechanism states), deterministic `Clone()` and `GetHash()` (needed by undo, solver and hints).
- **Done when:** unit tests for bounds, occupancy, cloning, hashing pass.

### 1.3 Obstacle model (data + behaviour) — [CLAUDE]
- `ObstacleType`: Log (len 2–3, H/V), Crate, Rock (static or pushable with allowed directions), ThornBush, Acorn; mechanism types: PressurePlate, Gate.
- One `IMoveRule` per type: `TryMove(BoardState, obstacleId, Direction) → MoveResult` (success/fail + list of changes).
- **Done when:** tests cover each rule incl. edges: blocked by wall, by other object, by board edge; log slides until blocked; crate fills gap; plate activation/deactivation opens/closes gate; acorn explosion destroys only destructibles.

### 1.4 Move commands & move counting — [CLAUDE]
- `PuzzleCommand` (move / detonate) with `Execute` and `Undo` storing exact diffs; history stack; move count = history depth.
- **Done when:** property test: random legal sequences then full undo always restores the exact initial hash.

### 1.5 Pathfinding — [CLAUDE]
- BFS over walkable cells (4-directional) from rabbit to carrot; returns shortest path or `null`; walkable = Grass, BridgedGap, Plate, open Gate; blocked = Wall, Gap, closed Gate, any obstacle.
- Also returns "furthest reachable cell toward carrot" for the failure animation.
- **Done when:** tests for reachable, unreachable, bridge, gate-open/closed cases pass.

### 1.6 Win check & star calculation — [CLAUDE]
- `PuzzleResult Evaluate(BoardState)`; `Stars(moves, optimal, par)`: 3★ if moves ≤ optimal, 2★ if ≤ par, else 1★.
- **Done when:** tests pass.

### ✅ Phase 1 Gate
- [ ] `RULES.md` approved
- [ ] All Core tests green (target ≥ 90% coverage of Core)
- [ ] Core assembly has **no** `UnityEngine` dependency except `Vector2Int` conversion helpers
- [ ] Tag `phase-1-done`

---

# PHASE 2 — Playable Prototype (placeholder art)

**Goal:** GDD Phase 1 deliverable — "a playable puzzle with a working rabbit and carrot", on a real phone.

### 2.1 Placeholder art kit — [CLAUDE]
- Generate simple placeholder sprites (colored rounded squares with letters/arrows) for every tile and obstacle so the game is readable before real art.
- **Done when:** sprites imported with correct Pixels-Per-Unit (e.g. 128 PPU = 1 cell).

### 2.2 Camera & board fitting — [CLAUDE]
- Orthographic camera auto-sizes so the board (5×5 … 8×8) fits width with margins, between top HUD and bottom HUD, honoring `Screen.safeArea` (notches, punch-holes, 18:9 → 21:9 aspect ratios).
- **Done when:** board fits correctly in Game view at 1080×1920, 1080×2400, 1440×3200 and a 4:3 tablet.

### 2.3 Board view — [CLAUDE]
- `BoardView` builds tiles and obstacle views from a `BoardState`; views listen to `MoveResult` change events and animate (DOTween) — **logic never waits on animation**; input is locked while animations play.
- **Done when:** a hard-coded test level renders correctly.

### 2.4 Touch input: tap-select & swipe — [CLAUDE]
- Input System (EnhancedTouch): tap selects obstacle (highlight + direction arrows for legal moves), swipe on/near obstacle moves it, tap on arrow also moves it (accessibility). Swipe threshold in DPI-scaled units. Mouse support in Editor.
- Invalid move → obstacle "bumps" and shakes, no state change, soft SFX hook.
- **Done when:** on the phone, moving logs/crates feels responsive with one thumb.

### 2.5 Rabbit controller (placeholder) — [CLAUDE]
- States: Idle, Hopping (per-cell hop arc with squash/stretch), Turning, Confused, Celebrating, Eating. Uses the path from 1.5. Speed tunable.
- **Done when:** rabbit hops along the path cell by cell and never passes through obstacles.

### 2.6 GO flow & feedback — [CLAUDE]
- GO → path found: lock input, rabbit hops to carrot → eat → level complete event. Path not found: rabbit hops to furthest reachable cell (optional, short), shows confused "?" bubble + toast "The path is still blocked!", returns to start, control restored. No penalty.
- **Done when:** both outcomes work on the phone.

### 2.7 Minimal HUD — [CLAUDE]
- Top: back, level number, move counter, pause. Bottom: Undo, Reset, Hint (disabled for now), big GO. Graybox styling.
- **Done when:** buttons function; move counter updates.

### 2.8 Prototype playtest — [YOU]
- Play the 3 sample levels on your phone; write down anything confusing or unpleasant.
- **Done when:** feedback is recorded in `docs/playtest-notes.md` and the must-fix items are fixed.

### ✅ Phase 2 Gate
- [ ] Sample level 1 (single log) is solvable on device start-to-carrot
- [ ] Invalid moves give feedback and don't change state
- [ ] Rabbit never clips through obstacles
- [ ] Tag `phase-2-done`

---

# PHASE 3 — Full Mechanics, Undo/Reset, Solver & Level Tooling

**Goal:** GDD Phase 2 deliverable — "a reusable puzzle framework" plus the tools to build 40 validated levels quickly.

### 3.1 Level data ScriptableObject — [CLAUDE]
- `LevelData : ScriptableObject` with every field from GDD §11.3 (id, size, rabbit, carrot, terrain, obstacles with orientation/length/allowed directions, mechanism links, par, optimal, theme, tutorial id). See [Appendix C](#appendix-c--level-data-format).
- `WorldData` (ordered list of levels, theme, stars required to unlock).
- **Done when:** a level asset loads into the Game scene via `LevelLoader`.

### 3.2 ASCII level import/export — [CLAUDE]
- Text format (Appendix C) ↔ `LevelData`. Lets me author/edit levels as text, and you can read them in diffs.
- **Done when:** round-trip text → asset → text is lossless.

### 3.3 Visual level editor (Editor window) — [CLAUDE]
- Paint terrain, place/rotate obstacles, set links (plate → gate/thorns), set rabbit & carrot, "Play this level" button that opens it in the Game scene.
- **Done when:** you can build a level in the editor without touching text.

### 3.4 Remaining mechanics in views — [CLAUDE]
- Rocks (static + pushable variant with carved arrows), thorn bushes (shake when tapped + hint tooltip), acorns (select → "ignite" button or double-tap → fuse → plus-shaped explosion), pressure plates (press-down animation, link line flash), gates (open/close), gaps & bridges (crate drops into gap → becomes walkable plank).
- **Done when:** each mechanic has a test level that plays correctly on device.

### 3.5 Solver & validator — [CLAUDE]
- BFS over board states (state = hash of movable objects + destroyed set + filled gaps); goal = rabbit path exists. Returns **optimal move count** and the **solution sequence**. Node cap + timeout.
- `Validate Level` checks: no overlaps, rabbit/carrot on walkable cells, carrot not reachable at start (unless tutorial), solvable, optimal ≥ intended minimum.
- Batch menu item **"Bunny Trail → Validate All Levels"** writes `optimal` and suggested `par = optimal + max(2, ceil(optimal × 0.3))` into each asset and prints a report.
- **Done when:** validator rejects deliberately broken test levels and passes good ones; runs headless via `tools/run-tests.ps1` (CI-style gate).

### 3.6 Undo, Reset & undo budget — [CLAUDE]
- Undo reverts last command (including explosion, plate/gate state, bridge fill) and decrements move count; Reset restores initial state and clears history. Apply D6 (5 undos per visit; out-of-undos state exposes the "+5 Undos" offer hook used in Phase 5).
- **Done when:** undo/reset tests pass and feel right on device.

### 3.7 Hint engine — [CLAUDE]
- From the **current** state run the solver (background thread, budget ~50k states / 300 ms). Result → highlight the obstacle + ghost arrow for the next optimal move. If over budget or unsolvable from here (e.g. acorn wasted) → hint says "Try Reset" and, after reset, shows the stored solution's first step.
- **Done when:** hint gives a correct next move on every test level from random mid-states.

### ✅ Phase 3 Gate
- [ ] All 5 obstacle types + plates, gates, gaps/bridges working on device
- [ ] Undo/Reset restore exact state (tests green)
- [ ] Solver validates all test levels; hint engine works
- [ ] Tag `phase-3-done`

---

# PHASE 4 — Game Flow, Progression, Save & Economy (graybox UI)

**Goal:** A complete game loop from launch to level 40 with placeholder UI.

### 4.1 UI framework — [CLAUDE]
- `UIManager` with screen stack (push/pop, back-button handling — Android back button closes popup / goes back / asks to quit on main menu), popup queue, transitions, string table (D15).
- **Done when:** navigation between dummy screens works incl. Android back button.

### 4.2 Save system — [CLAUDE]
- `SaveData` (version, unlocked levels, stars per level, best moves, coins, hints, cosmetics owned/equipped, settings, daily-reward timestamp, ad counters, removeAds flag, tutorial flags). JSON in `Application.persistentDataPath`, atomic write (temp file + replace), backup copy, migration by version. Save on level complete, purchase, settings change, and `OnApplicationPause(true)`.
- Android Auto Backup left enabled so progress survives reinstall on the same Google account.
- **Done when:** tests for save/load/migration/corruption fallback pass; killing the app mid-game doesn't lose earned progress.

### 4.3 Level Manager & progression — [CLAUDE]
- Linear unlock within a world; World 2 unlocks after completing level 20 **and** having ≥ N stars (default N = 30 of 60; tune in Phase 9). Level select shows lock/stars; replay allowed; best stars kept.
- **Done when:** progression rules tested.

### 4.4 Screens (graybox) — [CLAUDE]
- Boot/loading, Main Menu (Play, Worlds, Rabbit Collection, Store, Settings, Free Coins button), World Select, Level Select (path of nodes), Gameplay HUD, Pause, Victory, "Path blocked" toast, Out-of-undos popup, Hint popup, Store, Rabbit Collection, Settings (music, SFX, haptics, privacy options, restore purchases, privacy policy link, credits, version number).
- **Done when:** every screen reachable and functional with placeholder visuals.

### 4.5 Victory flow — [CLAUDE]
- Rabbit eats carrot → stars pop in one by one → coins counted up → buttons: **Next**, **Replay**, **Level Select**, and the rewarded **"×3 Coins"** offer hook (wired in Phase 5). Keep it under ~4 seconds before buttons are usable.
- **Done when:** victory → next level loop works for 40 dummy levels.

### 4.6 Economy & daily reward — [CLAUDE]
- Confirm D7, D8, D14. Implement coin wallet, hint inventory, coin rewards on first clear / star improvement, hint purchase with coins, undo refill with coins, daily gift, cosmetic shop (prices from Appendix B).
- **Done when:** economy tests pass (no negative balances, no double grants, reward idempotency).

### 4.7 Audio & haptics services — [CLAUDE]
- `AudioService` (music per world with crossfade, pooled SFX, volume settings persisted, mute when app paused / ad showing), `HapticsService` (light tick on move, success pattern on win; toggle).
- **Done when:** placeholder sounds play at the right events; settings persist.

### ✅ Phase 4 Gate
- [ ] Fresh install → play levels → close app → reopen: progress, coins, stars intact
- [ ] Android back button behaves correctly everywhere
- [ ] Tag `phase-4-done`

---

# PHASE 5 — Monetization: AdMob, Consent, Rewarded Video, Interstitials, IAP

**Goal:** Ads and purchases fully working with **test** ads/products, never interrupting gameplay. Rewards granted reliably when a video is watched.

### 5.1 Confirm D3 (audience) and D9 (interstitial frequency) — [YOU]
- **Done when:** both rows say "Confirmed". D3 decides ad request configuration in 5.4.

### 5.2 AdMob app & ad units — [YOU] (I give you the exact list)
- AdMob → Apps → Add app → Android → "Is the app listed on a supported app store?" → **No** (we link it after launch, step 10.4).
- Create ad units (separate units per placement → clean reporting):

| Ad unit name | Format | Reward setting (in AdMob) |
|---|---|---|
| `rv_hint` | Rewarded | 1 × Hint |
| `rv_victory_bonus` | Rewarded | 1 × CoinMultiplier |
| `rv_undo` | Rewarded | 5 × Undo |
| `rv_free_coins` | Rewarded | 30 × Coins |
| `rv_daily_double` | Rewarded | 1 × DailyDouble |
| `int_level_break` | Interstitial | — |

- AdMob → Blocking controls → **Max ad content rating: G** (D3).
- Copy the **App ID** and each **ad unit ID** into `docs/admob-ids.md` (not secret, but keep out of public repos anyway).
- **Done when:** all units exist and IDs are recorded.

### 5.3 Install Google Mobile Ads Unity plugin — [BOTH]
- [YOU] Import the latest **Google Mobile Ads Unity plugin** (official GitHub release `.unitypackage` or OpenUPM). It brings the **External Dependency Manager (EDM4U)** and the **User Messaging Platform (UMP)** consent SDK.
- [YOU] Assets → Google Mobile Ads → Settings → enter the AdMob **Android App ID**.
- [YOU] Assets → External Dependency Manager → Android Resolver → **Force Resolve**. Enable custom Gradle templates if prompted.
- [CLAUDE] Verify Gradle templates and fix dependency conflicts.
- **Done when:** a development build with the plugin installs and launches without crashing.

### 5.4 Consent (GDPR / US state privacy) with UMP — [BOTH]
- [YOU] AdMob → **Privacy & messaging** → create a **GDPR** message (European regulations) and a **US states** message; publish them. Add your privacy policy URL (from 8.1 — a placeholder URL is OK until then).
- [CLAUDE] In `Boot` scene: `ConsentInformation.Update()` → `ConsentForm.LoadAndShowConsentFormIfRequired()` → only then `MobileAds.Initialize()`. If `CanRequestAds()` is false, the game runs normally with no ads (rewarded buttons show "Ads unavailable").
- [CLAUDE] Settings → **"Privacy options"** button shown when `PrivacyOptionsRequirementStatus == Required` (mandatory for GDPR).
- [CLAUDE] Request configuration per D3: max ad content rating G; if D3 = children, also `TagForChildDirectedTreatment = True` and under-age tag.
- [CLAUDE] Debug settings to force EEA geography on test devices.
- **Done when:** on device with forced-EEA debug, the consent form appears on first launch, choices persist, and the privacy options button re-opens it.

### 5.5 Ads service & rewarded video — [CLAUDE]
- `IAdService` with `AdMobAdService` (device) and `FakeAdService` (Editor: shows a 3-second fake "ad" popup with Complete/Close-early buttons so we can test reward logic without a device).
- `MobileAds.RaiseAdEventsOnUnityMainThread = true`.
- Preload one rewarded ad per placement at boot; reload after each show/failure with exponential back-off (max 1 load attempt per placement per ~30 s).
- **Reward is granted only in the `OnUserEarnedReward` callback**, applied via the economy service, saved immediately. Closing early = no reward, polite message.
- Rewarded buttons: show the "▶ Ad" icon and the reward amount before the user taps (policy: reward must be clear and opt-in); disabled with "No video available right now" when not loaded.
- Pause audio and lock input while an ad is on screen; resume on close.
- Use **Google's test ad unit IDs** in development builds (switched automatically by build type):
  - Test App ID: `ca-app-pub-3940256099942544~3347511713`
  - Test rewarded: `ca-app-pub-3940256099942544/5224354917`
  - Test interstitial: `ca-app-pub-3940256099942544/1033173712`
- Also register your phone as a **test device** in AdMob (Settings → Test devices) for when real IDs are used.
- **Done when:** in Editor (fake) and on device (test ads) every rewarded placement grants exactly its reward once, and none when closed early.

### 5.6 Wire all rewarded placements — [CLAUDE]
| Placement | Where | Reward |
|---|---|---|
| Hint | Hint button when 0 hints (also offered next to the coin option) | +1 hint, used immediately |
| Victory bonus | Victory screen, first-time clear only | Level coin reward ×3 |
| Extra undos | Out-of-undos popup | +5 undos for this level visit |
| Free coins | Main menu, max 5 per day | +30 coins |
| Daily double | Daily gift popup | Daily gift ×2 |
- **Done when:** each placement verified on device with test ads.

### 5.7 Interstitials — [CLAUDE]
- Shown **only** after tapping **Next** or **Level Select** on the Victory screen (a natural break), and only if: not Remove Ads, levels completed since last interstitial ≥ 4, total levels completed ≥ 8, ≥120 s since last interstitial, ≥90 s since last rewarded ad, not in the first 3 minutes of the first session (D9).
- Never on app launch, never during puzzle solving or rabbit movement, never on top of a popup.
- Preload in background; if not loaded at the break, skip silently (never make the player wait).
- **Done when:** frequency rules unit-tested with a fake clock; verified on device.

### 5.8 In-App Purchases (Unity IAP) — [BOTH]
- Confirm D10. [YOU] Install **In-App Purchasing** package; enable Unity Gaming Services for the project if the package version requires it.
- [CLAUDE] `IIapService` with Unity IAP implementation + fake for Editor. Products:

| Product ID | Type | Grants |
|---|---|---|
| `remove_ads` | Non-consumable | No interstitials forever + 500 bonus coins |
| `coins_small` | Consumable | 500 coins |
| `coins_medium` | Consumable | 1,500 coins |
| `coins_large` | Consumable | 4,000 coins |

- Local receipt validation (Google Play public key obfuscation via Unity IAP's tooling), grant-then-confirm pattern so a crash never loses a purchase, "Restore purchases" button (Google restores non-consumables at init; button re-checks).
- Prices are set in Play Console (step 8.8); Store screen shows localized prices from Google.
- **Done when:** Editor fake purchases work; real purchase testing happens in 8.8 / 9.x with license testers.

### 5.9 Remove Ads behaviour — [CLAUDE]
- Removes interstitials only. Rewarded videos stay available (they are player-chosen and give rewards); Store text says exactly this.
- **Done when:** after fake purchase, interstitials never appear; rewarded still work.

### 5.10 Analytics & crash reporting (D11) — [BOTH]
- If confirmed: [YOU] create a Firebase project, add Android app with package name, download `google-services.json`; [CLAUDE] integrate Firebase Analytics + Crashlytics via EDM4U, respect consent, log: `level_start`, `level_complete` (stars, moves, hints used), `level_fail_go`, `hint_used`, `undo_out`, `ad_rewarded_shown/completed` (per placement), `ad_interstitial_shown`, `purchase`.
- **Done when:** events visible in Firebase DebugView from a dev build; test crash appears in Crashlytics.

### ✅ Phase 5 Gate
- [ ] Consent flow correct (EEA-forced test) and privacy options button works
- [ ] Every rewarded placement grants its reward exactly once with test ads
- [ ] Interstitial rules verified; never shown during gameplay
- [ ] App works fully with ads unavailable (airplane mode)
- [ ] Tag `phase-5-done`

---

# PHASE 6 — Art & Audio Production and Integration

**Goal:** GDD Phase 3 deliverable — the Whimsical Paper Garden look and sound. *Art creation (6.1–6.4) can start any time after Phase 1 and run in parallel.*

### 6.1 Art plan & brief — [BOTH]
- Confirm D4. [CLAUDE] writes `docs/ART_BRIEF.md`: style references in words, palette per world, exact asset list with pixel sizes, layer/naming conventions for the rabbit PSD rig, export settings.
- Asset list (v1.0): rabbit (layered for rig) · carrot (+ bitten state) · log (2-cell & 3-cell, H & V) · crate · rock (static) · pushable rock (with arrow carvings) · thorn bush (+ removal frames/particles) · acorn (+ fuse glow) · pressure plate (up/down) · gate (open/closed) · gap/stream tile + bridge plank · grass tiles & edges per world · decorative props · 2 backgrounds (parallax layers) · menu garden scene · world map illustrations ×2 · level-node icons · UI kit (buttons, panels, stars, coin, icons) · 6 rabbit cosmetics · app icon · feature graphic.
- **Done when:** brief approved and art source arranged.

### 6.2 Rabbit rig & animations — [BOTH]
- [YOU/artist] Layered PSD (`.psb`) of the rabbit. [CLAUDE] guide/import via PSD Importer, rig with 2D Animation bones, create clips: Idle, LookAround, EarTwitch, Sniff, Excited, Confused, Hop, Turn, Jump, EatCarrot (signature: bite → eyes close happily → ear wiggle), Celebrate, Disappointed. Animator controller wired to `RabbitController` states.
- **Done when:** rabbit plays all animations in-game and reads clearly at small phone size.

### 6.3 Obstacle, tile & environment integration — [CLAUDE]
- Replace placeholders; sprite atlases per world + UI atlas; consistent PPU and pivot; soft drop-shadow sprites; subtle grid (grass variation, not lines).
- **Done when:** both worlds look finished in-game.

### 6.4 UI skin — [CLAUDE]
- Apply UI kit to every screen; storybook-opening transition for main menu; world map + winding path level select; consistent fonts (licensed for commercial/app use).
- **Done when:** no graybox UI left.

### 6.5 VFX & juice — [CLAUDE]
- Lightweight particles: dust puff on slide, wood chips, leaf burst on thorn removal, acorn pop (friendly, not scary), plate click sparkle, carrot sparkle, star burst, coin fly-to-counter. Subtle camera nudge on explosion and on win.
- **Done when:** effects run at 60 FPS on the low-end test phone.

### 6.6 Audio integration — [BOTH]
- Confirm D5. [YOU] acquire/commission music & SFX (keep licenses in `docs/licenses/`). [CLAUDE] import with mobile settings (music: Vorbis, streaming; SFX: ADPCM/Vorbis, decompress on load for short clips), hook every event in GDD §10.2.
- **Done when:** all SFX/music present, mixed, and volume controls work.

### ✅ Phase 6 Gate
- [ ] No placeholder art or audio remains
- [ ] Rabbit readable and charming at small sizes (check on smallest test phone)
- [ ] All third-party assets have recorded licenses permitting commercial mobile use
- [ ] Tag `phase-6-done`

---

# PHASE 7 — Level Production (40 levels) & Interactive Tutorial

**Goal:** GDD Phase 4 deliverable — complete MVP content, every level validated by the solver.

### 7.1 Level plan (difficulty curve) — [CLAUDE], approve [YOU]
- `docs/LEVEL_PLAN.md`: one line per level — id, name, board size, mechanics used, new concept taught, target optimal moves. Curve with "breather" levels after spikes. Follows GDD §5–6:
  - **World 1 — Sunny Meadow (1–20):** 1–5 very simple (single log → two logs → orientation → crate → move-count intro); 6–10 crates, gaps & bridges (L7 "The Little Bridge"); 11–15 static rocks as stoppers, pressure plates + gates/thorns (L12 "The Thorny Garden"); 16–19 combinations; **20 "The Great Escape"** capstone.
  - **World 2 — Enchanted Forest (21–40):** pushable rocks, thorn bushes, explosive acorns, plate chains, combos; larger 7×7 / 8×8 boards; ends with a capstone.
- **Done when:** plan approved.

### 7.2 Build levels 1–20 — [CLAUDE] + review [YOU]
- I author levels in the ASCII format, import, run the validator (solvable, optimal/par written). You play each on device and rate: fun 1–5, difficulty 1–5, notes.
- **Done when:** 20 levels validated and rated ≥3 fun; weak ones redesigned.

### 7.3 Build levels 21–40 — [CLAUDE] + review [YOU]
- Same process.
- **Done when:** 40 levels validated and rated.

### 7.4 Interactive tutorial — [CLAUDE]
- Data-driven tutorial steps attached to levels: L1 hand pointer "swipe the log" (only that move allowed) → "Press GO!"; L2 undo/reset; L3 move counter & stars; first crate, first gap, first plate, first thorns, first acorn, first hint (free) each get a one-time contextual tip. Skippable after first time.
- **Done when:** a person who has never seen the game completes level 1–5 without verbal help.

### 7.5 Fresh-eyes playtest — [YOU]
- 3–5 people unfamiliar with the game play levels 1–15 while you watch silently. Note where they get stuck or confused (GDD §16).
- **Done when:** notes in `docs/playtest-notes.md`; top issues fixed.

### ✅ Phase 7 Gate
- [ ] "Validate All Levels" passes 40/40 headless
- [ ] Every level has optimal & par set by the solver
- [ ] Tutorial verified with new players
- [ ] Tag `phase-7-done`

---

# PHASE 8 — Release Preparation

**Goal:** Everything Google requires for testing tracks is in place, and the first signed AAB is uploaded to internal testing.

### 8.1 Website, privacy policy & app-ads.txt — [BOTH]
- [CLAUDE] Draft a privacy policy covering: no account / no personal data collected by the game itself; local save; AdMob (advertising ID, IP-based approximate location, device info, ad interactions); UMP consent; Firebase (if D11); Google Play Billing; children's statement per D3; contact email; data deletion (uninstall clears local data; how to request deletion of SDK data).
- [YOU] Host it on a simple free site you control (e.g. GitHub Pages **user site** `https://<username>.github.io/` — it must be the **domain root** so `app-ads.txt` can live at `/app-ads.txt`). Include a small game landing page.
- [CLAUDE] Create `app-ads.txt` with the line AdMob gives you (AdMob → Apps → app-ads.txt).
- **Done when:** privacy policy URL and `https://<domain>/app-ads.txt` both load publicly.

### 8.2 Create the app in Play Console — [YOU]
- Create app → name "Bunny Trail", default language English (US), **Game**, **Free**, accept declarations.
- **Done when:** app dashboard exists.

### 8.3 App content declarations — [YOU] (I draft every answer)
- Privacy policy URL · **Ads: Yes, contains ads** · App access: all functionality available without login · **Content rating** (IARC questionnaire; expected Everyone/PEGI 3, with "In-app purchases" notice) · **Target audience** per D3 · **Data safety** form (I prepare the answers from the actual SDK list: AdMob, UMP, Play Billing, Firebase if used — device/other IDs, approximate location, app interactions, diagnostics; encrypted in transit; no account) · **Advertising ID: Yes** (used for advertising/analytics) · Government apps: No · Financial features: None · Health: No · News: No.
- **Done when:** all App content sections show complete.

### 8.4 Store listing (draft, finalized in 9.6) — [BOTH]
- [CLAUDE] Write: app name (≤30 chars), short description (≤80), full description (≤4000), keywords naturally in text, no "best/#1" claims.
- [YOU/artist] Graphics: **app icon 512×512** PNG; **feature graphic 1024×500**; **phone screenshots** (min 2, recommend 6–8, 9:16 portrait, with short captions); optional 7" & 10" tablet screenshots; optional promo video (YouTube).
- Category: Puzzle. Tags: puzzle, logic, casual. Contact email + website.
- **Done when:** listing saved without errors.

### 8.5 Release build configuration — [CLAUDE]
- Build script switches to: real AdMob unit IDs (only in release), no debug logging, development build off, IL2CPP ARM64, `minify` (R8) with keep rules for AdMob/Firebase/IAP if enabled, app bundle (AAB) output, `bundleVersionCode` auto-increment, `bundleVersion` = `1.0.0`.
- Check **16 KB page-size** compatibility (required for new apps targeting Android 15+): use the latest Unity 6 LTS patch and latest SDK versions; verify in Play Console's App bundle explorer after upload.
- **Done when:** release AAB builds headlessly via `tools/build-release.ps1`.

### 8.6 Upload keystore & Play App Signing — [YOU] ⚠️ critical
- Unity → Publishing Settings → Keystore Manager → create `bunnytrail-upload.keystore` (strong passwords, validity 50+ years) **outside the git repo**.
- **Back it up** (password manager + offline drive + cloud). Never commit it.
- Play App Signing is enabled by default for new apps: Google holds the app signing key; you sign uploads with this upload key.
- **Done when:** keystore backed up in ≥2 places and the release AAB is signed with it.

### 8.7 First upload → Internal testing — [YOU]
- Play Console → Testing → **Internal testing** → create release → upload AAB → release notes → roll out. Add yourself (and close team) as internal testers via email list; open the opt-in link on your phone and install from Play.
- **Done when:** the Play-installed build runs on your phone.

### 8.8 IAP products & license testers — [YOU]
- Now that an AAB with the billing permission is uploaded, Play Console → Monetize → Products → In-app products: create `remove_ads`, `coins_small`, `coins_medium`, `coins_large` with prices (suggested: $2.99, $0.99, $2.99, $5.99) and activate them.
- Setup → **License testing** → add tester Gmail accounts (test purchases aren't charged).
- **Done when:** test purchases succeed on the internal build and grants persist after reinstall (non-consumable restores).

### ✅ Phase 8 Gate
- [ ] Privacy policy + app-ads.txt live
- [ ] All App content declarations complete
- [ ] Signed release AAB on internal testing, installed from Play
- [ ] Keystore backed up in ≥2 places
- [ ] Test purchases work
- [ ] Tag `phase-8-done`

---

# PHASE 9 — Closed Testing (≥14 days, ≥12 testers) + Polish, Performance & QA

**Goal:** Satisfy Google's testing requirement for new personal accounts while finishing quality work. The 14-day clock runs while we polish.

### 9.1 Recruit testers — [YOU] (start recruiting during Phase 7)
- Need **at least 12 testers opted in continuously for 14 days** (recruit 15–20 to be safe; people drop out). Friends, family, game-dev communities. Use a Google Group or email list.
- **Done when:** ≥15 committed people with Gmail addresses.

### 9.2 Start closed testing — [YOU]
- Testing → **Closed testing** → create track → add testers (Google Group/email list) → promote the internal build → roll out → share the opt-in link. Ask testers to install, **keep it installed**, and play a few levels several times during the two weeks.
- Record the start date here: `Closed test start: ____-__-__` → earliest production application: `____-__-__`.
- **Done when:** Play Console shows ≥12 opted-in testers.

### 9.3 Collect and act on feedback — [BOTH]
- [CLAUDE] Prepare a short feedback form (Google Form questions) — clarity of tutorial, hardest/most frustrating level, ad experience, bugs. [YOU] send it at day ~5 and day ~12.
- Upload updated builds to the closed track as fixes land (updating builds does **not** reset the 14-day clock; testers must stay opted in).
- **Done when:** feedback summarized in `docs/closed-test-report.md` (you'll need it for the production-access questionnaire).

### 9.4 Performance pass — [CLAUDE] + [YOU] device profiling
- Targets: stable 60 FPS, cold start to menu < 5 s on low-end, level load < 1 s, memory < 300 MB, AAB download size as small as reasonable.
- Unity Profiler (connected to device): no per-frame GC allocations during gameplay, sprite atlases batching, overdraw check, texture compression ASTC, audio load types, object pooling for particles/popups, `Application.targetFrameRate = 60`.
- **Done when:** targets met on the low-end phone.

### 9.5 QA test matrix — [BOTH]
- [CLAUDE] writes `docs/QA_CHECKLIST.md` from GDD §16 and this workflow; [YOU] executes on ≥2 devices (low-end + modern; one with a notch/punch-hole; one tablet if possible). Covers:
  - Every level solvable on device; solution replay matches solver.
  - Obstacles obey rules; no illegal overlaps; rabbit never passes obstacles.
  - Undo/Reset exact; undo budget & refills.
  - Save: kill app at random moments, reboot phone, low storage; reinstall → Auto Backup.
  - Ads: airplane mode, slow network, ad fails to load, close rewarded early, rotate/lock screen during ad, incoming call during ad, app background/foreground during ad.
  - Interstitial rules; never during gameplay; Remove Ads respected.
  - IAP: purchase, cancel, pending payment, restore, reinstall.
  - Consent: EEA forced, decline all (game still works), privacy options.
  - Settings persist; audio pauses in background; Android back button everywhere.
  - Different resolutions/aspect ratios, font scaling, dark mode irrelevant.
- **Done when:** all items pass or have an accepted known-issue note.

### 9.6 Finalize store listing & screenshots — [BOTH]
- Capture final screenshots from the polished build, finalize description, upload.
- Check **Pre-launch report** (runs automatically on testing tracks) — fix crashes, accessibility and security warnings.
- **Done when:** pre-launch report has no crashes/ANRs; listing final.

### 9.7 Release candidate — [CLAUDE] + [YOU]
- Bump to `1.0.0` (versionCode N), switch to **real ad unit IDs** (release only), verify on device that real ads appear (**don't click them**; your phone is registered as a test device so you'll see test-labelled real ads).
- Upload RC to closed testing.
- **Done when:** RC passes the QA checklist smoke test.

### ✅ Phase 9 Gate
- [ ] ≥12 testers opted in for ≥14 consecutive days
- [ ] Feedback report written
- [ ] QA checklist passed; performance targets met; pre-launch report clean
- [ ] Tag `v1.0.0-rc`

---

# PHASE 10 — Production Access & Launch

### 10.1 Apply for production access — [YOU] (I draft answers)
- Dashboard → **Apply for production** → questionnaire about the closed test (how testers were recruited, engagement, feedback received, what changed). Use `docs/closed-test-report.md`.
- Google review typically takes up to ~7 days.
- **Done when:** production access granted.

### 10.2 Countries & pricing — [YOU]
- Production → Countries/regions: select target countries (recommend all available, or start with a few to soft-launch).
- **Done when:** saved.

### 10.3 Production release (staged rollout) — [YOU]
- Promote the RC (or upload the final AAB) to **Production**, release notes "Welcome to Bunny Trail!", **staged rollout 20%** → monitor 48 h (Android vitals: crash rate, ANR rate) → 50% → 100%.
- **Done when:** app is live on Google Play and installable from the public store link.

### 10.4 Link AdMob to the store listing & verify app-ads.txt — [YOU]
- AdMob → App settings → **Add app store details** → find "Bunny Trail" on Play → link.
- Make sure the **developer website** in the Play listing is the domain hosting `app-ads.txt`; AdMob will crawl it (can take up to ~24 h+).
- AdMob → Payments: complete tax info and payment method so revenue pays out.
- **Done when:** AdMob shows the app as linked and app-ads.txt "Verified".

### 10.5 Launch-day checks — [BOTH]
- Install from the public store on a clean device; play through level 1–5, watch one rewarded ad, see an interstitial after level 8+ (when eligible), make one test purchase with a license tester account.
- **Done when:** everything works for a real user. 🎉 Tag `v1.0.0`.

---

# PHASE 11 — Post-Launch

### 11.1 First 2 weeks monitoring — [BOTH]
- Daily: Play Console Android vitals (keep crash rate < ~1% and ANR < ~0.5% of users — Google's "bad behavior" thresholds), reviews (reply to every one), AdMob fill rate & eCPM per placement, Firebase level funnel (D11).
- **Done when:** a short `docs/post-launch-week2.md` report with findings.

### 11.2 Tuning update (v1.0.x) — [CLAUDE]
- Adjust: levels where many players quit, World 2 star requirement, interstitial frequency vs retention, reward values, rewarded placement visibility.

### 11.3 Content roadmap (v1.1+) — [BOTH]
- World 3 Mushroom Valley (teleporting mushrooms, tunnels), rabbit-activated plates (D17), World 4 Frozen Hills (ice blocks — the sliding rule is already supported by the move-rule system), more cosmetics, garden themes, daily puzzle mode, localization, optional AdMob mediation.

---

# Appendix A — Rules Spec (proposed defaults)

These become `docs/RULES.md` in step 1.1.

**Board:** W×H cells, (0,0) = bottom-left. Each cell has one terrain type and at most one object (logs occupy 2–3 cells).

**Terrain**

| Terrain | Rabbit can walk | Objects can enter | Notes |
|---|---|---|---|
| Grass | ✓ | ✓ | Default |
| Wall (tree, fence, static boulder) | ✗ | ✗ | Permanent |
| Gap / stream | ✗ | Only crate (fills it) | Crate entering a gap is consumed → becomes Bridge |
| Bridge (filled gap) | ✓ | ✓ | Permanent once made |
| Pressure plate | ✓ | ✓ | Active while an object (crate, rock, acorn, log segment) rests on it |
| Gate | ✓ only when open | ✓ only when open | Linked to plate(s); closing on top of an object is impossible → the plate stays logically "held" (rule: gate cannot close while occupied) |

**Objects**

| Object | Blocks rabbit | Player action | Movement |
|---|---|---|---|
| Log (len 2–3, H or V) | ✓ | Swipe along its axis | Slides until blocked by wall/object/edge/gap/closed gate. 1 action = 1 move regardless of distance |
| Crate | ✓ | Swipe any direction | Exactly 1 cell. Into a gap → fills it (bridge). Can't push other objects |
| Rock (static) | ✓ | — (tap: wiggle feedback) | Never moves |
| Rock (pushable) | ✓ | Swipe in an allowed direction (shown by carved arrows) | Exactly 1 cell |
| Thorn bush | ✓ | — (tap: shake + tip "Thorns! Find a way to clear them") | Removed by acorn explosion or retracts while its linked plate is active |
| Explosive acorn | ✓ | Swipe: move 1 cell. Tap selected + Ignite (or double-tap): explode | Explosion hits the 4 orthogonal neighbours: destroys thorn bushes and cracked stones/wooden barriers; logs, crates, rocks unaffected. Acorn is consumed. Counts as 1 move |

**Turn rules:** one action at a time; input locked during animation; invalid action = feedback only, no move counted.
**Win:** after GO, BFS finds a 4-directional path rabbit → carrot over walkable cells; rabbit walks it. Board doesn't change during the walk (D17).
**Move count:** number of actions in history (undo decrements).
**Stars:** 3★ moves ≤ optimal (solver) · 2★ moves ≤ par · 1★ completed.

---

# Appendix B — Economy, Rewards & Ad Placements

**Starting wallet:** 100 coins, 3 hints.

| Source | Coins |
|---|---|
| First clear 1★ / 2★ / 3★ | 10 / 15 / 20 |
| Improving stars on replay | the difference |
| Replay without improvement | 0 |
| Victory bonus video (first clear) | ×3 level reward |
| Free coins video (menu, max 5/day) | 30 |
| Daily gift | 25 (video doubles → 50) |
| World completed (all 20 levels) | 200 |

| Sink | Cost |
|---|---|
| Hint | 40 coins (or 1 video) |
| +5 undos | 20 coins (or 1 video) |
| Rabbit cosmetic (6 in v1.0: flower crown, scarf, straw hat, bow tie, acorn cap, carrot backpack) | 300–800 coins |

**Rewarded video rules (all placements):** always optional · reward shown before watching · granted only on `OnUserEarnedReward` · saved immediately · never required to finish any level (a level is always solvable with Reset alone).

**Interstitial rules:** see D9 / step 5.7.

**IAP:** see step 5.8.

---

# Appendix C — Level Data Format

ASCII import format (one file per level, `Levels/World1/W1_L07.txt`), rows listed **top to bottom**:

```
id: W1-L07
name: The Little Bridge
world: 1
size: 6x5
theme: SunnyMeadow
tutorial: first_gap
terrain:
  # # # # # #
  . . . . . .
  R . ~ . . C
  . . . . . .
  # # # # # #
objects:
  crate  at=1,3
  log    at=3,1 len=2 dir=H
links:
  # plate P1 -> gate G1   (example syntax)
# optimal / par are written by the validator — do not edit by hand
optimal: 2
par: 4
```

Legend: `.` grass · `#` wall · `~` gap · `P` plate · `G` gate · `R` rabbit start · `C` carrot. Coordinates in `objects` are `x,y` from bottom-left; logs list their bottom-left cell.

---

# Appendix D — Android Player Settings Cheat Sheet

| Setting | Value |
|---|---|
| Company / Product name | D18 / Bunny Trail |
| Package name | D1 |
| Version | 1.0.0 (versionCode auto-incremented by build script) |
| Default orientation | Portrait (D12) |
| Render pipeline | URP 2D Renderer |
| Color space | Linear (or Gamma if low-end devices show issues — decide in 9.4) |
| Graphics APIs | Vulkan + OpenGLES3 (auto) |
| Minimum API level | API 24 (D13) |
| Target API level | Automatic (highest installed) — must be ≥ Play's current requirement (API 36 as of late 2026) |
| Scripting backend | IL2CPP |
| Target architectures | ARM64 (required); ARMv7 optional for very old devices |
| API compatibility | .NET Standard 2.1 |
| Managed stripping | Medium (Low if AdMob/IAP reflection issues appear) |
| Application entry point | GameActivity (Unity 6 default) |
| Build output | Android App Bundle (AAB) for release, APK for dev installs |
| Split APKs by architecture | Enabled |
| Texture compression | ASTC |
| Internet access | Require (ads) |
| Custom Gradle templates | Main, Base, Properties, Settings (enabled for EDM4U) |
| Minify (release) | R8 enabled with keep rules |
| Splash screen | Unity 6 doesn't require the Unity logo; show our own short logo/storybook intro |
| Optimized frame pacing | Enabled |
| Target frame rate | 60 (set in code) |
| Keystore | Custom upload keystore (step 8.6), stored outside repo |

---

*Workflow version 1.0 — 2026-11-24. Update this file whenever a decision or step changes, and tick the Progress Tracker as we go.*
