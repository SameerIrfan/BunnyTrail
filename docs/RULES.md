# Bunny Trail — Rules Specification (v1.0)

This is the authoritative rulebook implemented by `Assets/_Project/Scripts/Core`. Every level, the solver, hints and tests follow it exactly.

## 1. Board
- A board is `W × H` cells (W 4–7, H 5–9, portrait friendly). `(0,0)` is the **bottom-left** cell; `x` grows right, `y` grows up.
- Each cell has one **terrain** and at most one **object** (a log occupies 2–3 cells).
- The **rabbit** and **carrot** each occupy one cell. Objects can never enter either cell.

## 2. Terrain
| Code | Terrain | Rabbit walks | Objects enter | Notes |
|---|---|---|---|---|
| `.` | Grass | yes | yes | |
| `#` | Wall (tree, hedge, stump) | no | no | Permanent |
| `~` | Water gap | no | crate only | A crate pushed in sinks and becomes a **Bridge** (crate removed) |
| — | Bridge | yes | yes | Created from a gap; permanent until Undo/Reset |
| `a b c` | Pressure plate (channel a/b/c) | yes | yes | Pressed while **any object** rests on it |
| `D E F` | Wooden gate (channel a/b/c) | when open | when open | |
| `X Y Z` | Thorn gate (channel a/b/c) | when open | when open | Bramble hedge that retracts when its channel is on |

**Channels.** A channel is **on** when **every** plate of that channel is pressed. A gate is **open** when its channel is on, **or** when an object currently stands in the gate cell (a gate can't close on an object). Gate state is derived from the board, never stored.

## 3. Objects
| Code | Object | Player action | Movement |
|---|---|---|---|
| `1`–`9` | Log (cells with the same digit; straight, length 2–3) | Swipe along its length | **Slides** cell by cell until the next cell is blocked. Must move at least one cell. |
| `B` | Crate | Swipe any direction | Exactly **1 cell**. Into a water gap → sinks, gap becomes Bridge. |
| `O` | Rock | — | Never moves. |
| `H` | Rock with ↔ carving | Swipe left/right | Exactly 1 cell. |
| `V` | Rock with ↕ carving | Swipe up/down | Exactly 1 cell. |
| `P` | Rock with ✥ carving | Swipe any direction | Exactly 1 cell. |
| `T` | Thorn bush | — | Never moves. **Destructible.** |
| `K` | Cracked stone | — | Never moves. **Destructible.** |
| `I` | Ice block | Swipe any direction | **Slides** until blocked (like a log, but in all four directions). Water blocks it. |
| `A` | Explosive acorn | Swipe any direction / Ignite | Moves exactly 1 cell. **Ignite** destroys every destructible object in the 4 orthogonally adjacent cells; the acorn is consumed. Other objects are unaffected. |

**A cell is blocked for a moving object** if it is outside the board, a Wall, a Gap (except crate → sinks), a closed gate, the rabbit cell, the carrot cell, or holds another object.

## 4. Turns and moves
- One action at a time. Every successful action (a move or an ignite) counts as **1 move**, no matter how far a log slides.
- An invalid action changes nothing and doesn't count (the object bumps).
- **Undo** restores the board exactly as it was before the last action and reduces the move count by one. Undo is limited to **5 per level visit** (more via coins or a rewarded video).
- **Reset** restores the starting board, move count 0. Always free.

## 5. GO and winning
- Pressing **GO** searches a 4-directional path (BFS, shortest) from the rabbit to the carrot through walkable cells: Grass, Bridge, Plate, open Gate — and no object.
- Path found → the rabbit hops along it and eats the carrot → level complete.
- No path → the rabbit looks confused, a friendly message appears, the board is unchanged, nothing is lost.
- The board never changes while the rabbit walks (rabbit-pressed plates are deferred to v1.1).

## 6. Stars
- `optimal` = minimum number of moves (computed by the solver).
- `par` = `optimal + max(2, ceil(optimal × 0.3))`.
- **3★** moves ≤ optimal · **2★** moves ≤ par · **1★** completed.
- Hints never reduce stars.

## 7. Level file format
See `Assets/_Project/Resources/Levels/*.txt`. Header lines `key: value` (`id`, `name`, `tutorial`, `optimal`, `par`), then `grid:` followed by rows written **top to bottom**, one character per cell (spaces ignored).
