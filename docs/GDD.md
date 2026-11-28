# BUNNY TRAIL
## Clear the Way. Find the Carrot.
### Game Design Document (GDD)

**Document Version:** 1.0  
**Genre:** Casual 2D Puzzle / Brain Teaser  
**Platform:** Android (Google Play Store)  
**Engine:** Unity 6  
**Programming Language:** C#  
**Camera:** 2D Orthographic  
**Business Model:** Free-to-play with optional advertisements and in-app purchases  
**Target Audience:** Casual mobile gamers, puzzle enthusiasts and family audiences  
**Estimated Session Duration:** 1–3 minutes per level

> Production steps live in [WORKFLOW.md](WORKFLOW.md). Where the workflow's Decisions Register refines something below, the confirmed decision wins.

---

# 1. Game Overview

## 1.1 High Concept

Bunny Trail is a charming 2D puzzle game in which players must help a little rabbit reach its favorite carrot.

The rabbit is trapped in different environments, and its path to the carrot is blocked by various obstacles such as wooden logs, rocks, crates, thorn bushes, ice blocks and other environmental objects.

The player's objective is to remove, move, rearrange or interact with these obstacles to create a clear path.

Once the path is clear, the player presses the GO button, allowing the rabbit to automatically travel towards the carrot.

Each level introduces new obstacles, interactions and increasingly challenging puzzle combinations.

The game combines straightforward puzzle mechanics with a charming storybook visual identity and satisfying character animations.

## 1.2 Core Concept

The central gameplay objective is simple:

**Clear every obstacle blocking the rabbit's path and help it reach the carrot.**

However, the challenge comes from understanding how different obstacles behave and determining the correct sequence of actions.

Some obstacles can be moved freely. Others can only move in specific directions. Certain objects can be destroyed, while others must be used to activate mechanisms or create bridges.

Players must think before making their moves.

## 1.3 Design Philosophy

Bunny Trail should follow four core principles:

1. **Simple:** Players should understand the objective within seconds.
2. **Clever:** Levels should require logical thinking rather than random tapping.
3. **Satisfying:** Moving obstacles and watching the rabbit travel should feel rewarding.
4. **Charming:** The rabbit, environments and animations should give the game personality.

## 1.4 Unique Selling Points

- An adorable and recognizable rabbit protagonist.
- Handcrafted storybook-inspired 2D art direction.
- Grid-based obstacle manipulation.
- Different obstacle behaviors and interaction rules.
- Short, progressively challenging puzzle levels.
- Three-star level completion system.
- Expressive rabbit animations.
- Expandable environments and puzzle mechanics.

---

# 2. Core Gameplay

## 2.1 Main Gameplay Loop

Every level follows a consistent gameplay sequence:

1. The player enters a puzzle level.
2. The rabbit appears at its starting position.
3. The carrot is visible at the destination.
4. Several obstacles block the rabbit's path.
5. The player examines the board and identifies possible movements.
6. The player moves, removes or interacts with obstacles.
7. The game checks whether the route is clear.
8. The player presses GO.
9. The rabbit automatically travels along the available route.
10. The rabbit reaches the carrot and completes the level.
11. The player receives stars and rewards.

If the route is still blocked, the rabbit cannot complete the journey. The player can return to the puzzle and make additional changes.

The game should encourage experimentation without heavily punishing mistakes.

## 2.2 Game Board

The playing area uses a fixed grid system.

Every level contains:

- A defined playable area.
- A rabbit starting position.
- A carrot destination.
- Movable obstacles.
- Static environmental objects.
- Empty spaces.
- Optional special mechanisms.

The initial version should use a consistent grid size, with level dimensions adjusted to fit different mobile screens.

Recommended initial grid sizes:

- Small puzzles: 5 × 5.
- Medium puzzles: 6 × 6.
- Large puzzles: 7 × 7 or 8 × 8.

The grid should remain visually subtle rather than appearing as a conventional spreadsheet-like board.

## 2.3 Player Objective

The primary objective is to create a valid path between the rabbit and the carrot.

A level is considered complete when:

- The rabbit can reach the carrot.
- The path does not cross blocking obstacles.
- All required environmental conditions are satisfied.
- The rabbit successfully completes its movement.

Some levels may require additional objectives, such as activating a switch or collecting a key before the rabbit can reach the destination.

## 2.4 Obstacle Interaction

Obstacles are the central gameplay elements.

Each obstacle has predefined properties and movement rules.

Players interact with obstacles through touch controls.

Depending on the obstacle type, the player may:

- Slide it horizontally.
- Slide it vertically.
- Push it.
- Drag it to another location.
- Remove it.
- Activate it.
- Use it to interact with another object.

Not every obstacle should be freely movable.

This limitation is essential for creating meaningful puzzles.

## 2.5 Movement and Move Limits

The player can move obstacles using tap-and-swipe controls.

For example:

- Tap an obstacle to select it.
- Swipe in a permitted direction.
- The obstacle moves to the next valid grid position.
- The game updates the board.

Some obstacles can move multiple cells until they encounter another object.

Other obstacles move only one cell per action.

Each level can define a recommended move limit.

Players can experiment freely, but using fewer moves earns additional stars.

## 2.6 Rabbit Movement

The rabbit does not require direct player control during normal gameplay.

Once the puzzle is ready, the player presses GO.

The rabbit follows the calculated route automatically.

Movement should use a series of short hops rather than ordinary walking.

The rabbit should pause briefly at certain positions and react to environmental elements.

The movement system should support:

- Horizontal movement.
- Vertical movement.
- Direction changes.
- Small jumping animations.
- Special animations for bridges and tunnels.
- Carrot arrival animation.

The rabbit should not move through obstacles or leave the designated playable area.

---

# 3. Obstacle and Interaction System

The game should introduce different obstacle types progressively.

Each obstacle must have a clear visual identity and a predictable interaction rule.

## 3.1 Wooden Logs

**Behavior:** Sliding obstacle.

Wooden logs can only move along their orientation.

Examples:

- Horizontal logs move horizontally.
- Vertical logs move vertically.

They stop when they encounter another obstacle or the edge of the board.

Logs are the primary obstacle in the early levels.

## 3.2 Heavy Rocks

**Behavior:** Restricted movement.

Heavy rocks cannot be moved freely.

They can be pushed in specific directions, depending on the level design.

Some rocks are completely static and act as permanent barriers.

Rocks can also be used to block moving obstacles or alter their movement paths.

## 3.3 Wooden Crates

**Behavior:** Pushable object.

Crates can be moved into empty grid spaces.

They can serve multiple purposes:

- Clear a blocked route.
- Activate pressure plates.
- Fill small holes.
- Create temporary bridges.
- Block the movement of another object.

Crates introduce environmental problem-solving.

## 3.4 Thorn Bushes

**Behavior:** Removable obstacle.

Thorn bushes block the rabbit's path.

They can be removed by:

- Using special tools.
- Activating nearby switches.
- Triggering environmental mechanisms.
- Using designated destructive objects.

Thorn bushes should not always be directly removable.

The player must understand the correct removal method.

## 3.5 Explosive Acorns

**Behavior:** Destructive obstacle interaction.

Explosive acorns can destroy nearby breakable obstacles.

Players must position them correctly before activating them.

The explosion should affect only designated destructible objects.

Possible applications:

- Destroy wooden barriers.
- Remove thorn bushes.
- Break fragile stones.
- Open blocked passages.

## 3.6 Ice Blocks

**Behavior:** Sliding obstacle.

Ice blocks slide in a selected direction until they encounter another object or a wall.

They cannot stop freely in the middle of an open path.

This creates more complex movement puzzles.

## 3.7 Pressure Plates

**Behavior:** Environmental mechanism.

Pressure plates activate when a suitable object is placed on them.

They can:

- Open gates.
- Remove barriers.
- Activate bridges.
- Change the position of mechanical objects.

The rabbit can also activate selected pressure plates.

## 3.8 Bridges

**Behavior:** Path creation.

Some levels contain gaps that the rabbit cannot cross.

A bridge can be created by moving a crate, log or designated object into the correct position.

The rabbit can then travel across the newly created route.

## 3.9 Special Objects for Future Updates

Additional mechanics can include:

- Teleporting mushrooms.
- Underground tunnels.
- Water streams that move objects.
- Ropes connecting objects.
- Rotating platforms.
- Keys and locked gates.
- Moving platforms.
- Directional fans.

These should be introduced gradually rather than overwhelming players with too many rules.

---

# 4. Puzzle Rules and Validation

## 4.1 Basic Rules

1. The rabbit cannot pass through blocking obstacles.
2. Obstacles cannot overlap.
3. Every movable obstacle has predefined movement restrictions.
4. Some obstacles are static.
5. Certain objects can interact with other objects.
6. The rabbit follows a valid route when GO is pressed.
7. A level is completed when the rabbit reaches the carrot.
8. The player can undo moves and reset the puzzle.

## 4.2 Pathfinding

The game uses grid-based pathfinding.

Recommended algorithm: A* or Breadth-First Search.

The pathfinding system checks:

- Rabbit starting position.
- Carrot destination.
- Occupied grid cells.
- Walkable cells.
- Special terrain.
- Active and inactive gates.
- Valid connections between different areas.

The path should be calculated after the player presses GO.

If a valid path exists, the rabbit follows it.

If no valid path exists, the game displays a friendly message and returns control to the player.

## 4.3 Move Validation

Before an obstacle moves, the game checks whether:

- The destination cells are empty.
- The movement direction is allowed.
- The obstacle is movable.
- The movement does not violate special rules.

Invalid movements should provide visual feedback without changing the board.

## 4.4 Undo and Reset

Undo reverses the player's previous action.

Reset restores the original level configuration.

These features are important because puzzle players should be able to experiment without restarting the entire level.

## 4.5 Level Difficulty

Difficulty should increase through:

- More obstacles.
- Smaller available spaces.
- More restrictive movement.
- Additional interaction rules.
- Multiple mechanisms.
- Limited move counts.
- More complicated obstacle combinations.

Difficulty should come from logical planning, not arbitrary restrictions.

---

# 5. Level Progression

The game should contain themed worlds, each introducing new environments and obstacle types.

The initial release should target 40 levels across two worlds.

## 5.1 World 1: Sunny Meadow

**Levels:** 1–20

Visual theme:

- Green grass.
- Colorful flowers.
- Small wooden fences.
- Soft hills.
- Bright blue skies.
- Paper-cut trees.

Introduced mechanics:

- Rabbit movement.
- Carrot destination.
- Basic grid movement.
- Wooden logs.
- Wooden crates.
- Basic obstacle removal.

The objective is to teach the fundamental puzzle mechanics.

The first five levels should be particularly simple.

## 5.2 World 2: Enchanted Forest

**Levels:** 21–40

Visual theme:

- Large illustrated trees.
- Mushrooms.
- Wooden bridges.
- Forest pathways.
- Small streams.
- Hidden garden areas.

Introduced mechanics:

- Heavy rocks.
- Thorn bushes.
- Pressure plates.
- Explosive acorns.
- Multiple obstacle combinations.

Players should now need to think several moves ahead.

## 5.3 Future Worlds

### World 3: Mushroom Valley

Introduces:
- Teleporting mushrooms.
- Tunnels.
- Hidden pathways.
- Multi-stage puzzles.

### World 4: Frozen Hills

Introduces:
- Ice blocks.
- Sliding movement.
- Frozen gates.
- Slippery terrain.

### World 5: Carrot Kingdom

Introduces:
- Advanced obstacle combinations.
- Complex mechanisms.
- Larger puzzle boards.
- Multi-stage challenges.

---

# 6. Example Level Designs

## Level 1: The First Carrot

**Difficulty:** Tutorial

The rabbit is on the left, and the carrot is on the right.

One wooden log blocks the path.

The player swipes the log away from the route and presses GO.

The rabbit hops towards the carrot.

Purpose:
- Introduce the objective.
- Teach obstacle movement.
- Introduce the GO button.

## Level 3: The Narrow Passage

Multiple wooden logs block the route.

Some logs are horizontal, while others are vertical.

The player must move them in the correct order to create an open passage.

Purpose:
- Introduce orientation-based movement.
- Teach planning.
- Introduce move limits.

## Level 7: The Little Bridge

A gap separates the rabbit from the carrot.

A wooden crate is positioned nearby.

The player must push the crate into the gap to create a crossing.

Purpose:
- Introduce environmental interaction.
- Teach the use of obstacles as puzzle solutions.

## Level 12: The Thorny Garden

A thorn bush blocks the only available route.

A nearby mechanism controls the thorn bush.

The player must move a crate onto a pressure plate to activate the mechanism.

Purpose:
- Introduce pressure plates.
- Introduce multi-step puzzle solving.

## Level 20: The Great Escape

A larger puzzle combines:

- Wooden logs.
- Heavy rocks.
- Crates.
- Thorn bushes.
- Pressure plates.

The player must plan a sequence of actions to open the route.

Completing this level unlocks the Enchanted Forest.

---

# 7. Star and Reward System

Each level awards between one and three stars.

### One Star

Complete the level and help the rabbit reach the carrot.

### Two Stars

Complete the level within the recommended move limit.

### Three Stars

Complete the level using the optimal or designated minimum move count.

The star system encourages replayability without making completion dependent on perfection.

Stars are used to unlock additional worlds and progression rewards.

Players should always be able to complete the basic level without watching advertisements.

---

# 8. Art Direction

## 8.1 Visual Identity

**Art Style Name: Whimsical Paper Garden**

Bunny Trail should resemble a beautifully illustrated children's storybook brought to life.

The visual style combines:

- Layered paper-cut environments.
- Hand-painted textures.
- Soft pastel colors.
- Rounded shapes.
- Slightly imperfect outlines.
- Gentle shadows.
- Expressive character animation.

The game should have a warm, friendly and handcrafted appearance.

Avoid generic flat vector graphics or overly simplistic cartoon assets.

## 8.2 Character Design

The rabbit is the central character and the main visual identity of the game.

Recommended characteristics:

- Soft white or cream-colored fur.
- Large expressive eyes.
- Long slightly floppy ears.
- Small pink nose.
- Rounded body.
- Short paws.
- Small fluffy tail.

The rabbit should be recognizable even when displayed at a small mobile screen size.

## 8.3 Rabbit Animations

Required animations:

- Idle.
- Looking around.
- Ear movement.
- Sniffing.
- Excited reaction.
- Confused reaction.
- Hopping.
- Turning.
- Jumping.
- Eating carrot.
- Happy celebration.
- Disappointed reaction.

The carrot-eating animation should be the signature completion moment.

After reaching the carrot, the rabbit should take a bite, close its eyes happily and wiggle its ears.

## 8.4 Obstacle Art

All obstacles should have a consistent handcrafted appearance.

### Wooden Logs
- Rounded edges.
- Visible wood grain.
- Small knots.
- Warm brown colors.

### Rocks
- Soft irregular silhouettes.
- Painted stone textures.
- Muted grey and earthy colors.

### Crates
- Wooden plank construction.
- Slightly imperfect edges.
- Visible nails and wood details.

### Thorn Bushes
- Rich green leaves.
- Rounded thorn silhouettes.
- Small decorative berries.

### Explosive Acorns
- Oversized cartoon acorn shape.
- Small fuse or glowing indicator.
- Friendly rather than frightening appearance.

## 8.5 Environment Design

### Sunny Meadow

Bright green grass, flowers, trees and blue skies.

### Enchanted Forest

Layered trees, mushrooms, streams and decorative woodland objects.

### Mushroom Valley

Oversized mushrooms, unusual plants and colorful pathways.

### Frozen Hills

Snow-covered hills, frozen ponds and icy structures.

Each world should have its own palette while maintaining the same illustration style.

## 8.6 Camera

The game uses a 2D orthographic camera.

Characteristics:

- Fixed camera.
- Clear board visibility.
- No unnecessary camera rotation.
- Subtle camera movement during important animations.
- Automatic scaling for different mobile screen sizes.

The playable grid should remain readable on smaller Android devices.

---

# 9. User Interface and User Experience

## 9.1 Main Menu

The main menu should display:

- Play.
- World Selection.
- Rabbit Collection.
- Settings.
- Store.

The rabbit should appear in an animated garden environment.

The main menu should feel like opening a storybook.

## 9.2 World Selection

Worlds should be represented by illustrated landscape maps.

Each world displays:

- World name.
- Unlock status.
- Total available levels.
- Earned stars.
- Completion percentage.

## 9.3 Level Selection

Levels should be displayed as numbered nodes along a winding garden path.

Each node displays:

- Level number.
- Completion state.
- Star rating.
- Lock status.

Completed levels should remain replayable.

## 9.4 Gameplay HUD

### Top Section
- Back button.
- Level number.
- Move counter.
- Pause button.

### Main Section
- Puzzle board.
- Rabbit.
- Carrot.
- Obstacles.
- Environmental mechanisms.

### Bottom Section
- Undo.
- Reset.
- Hint.
- GO button.

The GO button should be visually prominent.

## 9.5 Player Controls

| Interaction | Action |
|---|---|
| Tap obstacle | Select obstacle |
| Swipe | Move obstacle |
| Tap selected obstacle | Show movement options |
| Undo | Reverse previous move |
| Reset | Restore original level |
| Hint | Reveal a useful action |
| GO | Start rabbit movement |
| Pause | Pause game |

Controls should be responsive and comfortable for one-handed play.

## 9.6 Victory Screen

When the rabbit reaches the carrot:

- The rabbit celebrates.
- A completion animation plays.
- Stars appear.
- The player receives coins or rewards.
- The next-level button becomes available.

The completion screen should be short and satisfying.

## 9.7 Failure Feedback

If the rabbit cannot reach the carrot:

- The rabbit looks confused.
- A small message explains that the path is blocked.
- The player can return to the board.
- The player can undo or reset.

Avoid harsh failure screens.

---

# 10. Audio Design

## 10.1 Background Music

Each environment should have gentle background music.

Sunny Meadow:
- Cheerful acoustic sounds.
- Light melodies.
- Soft outdoor ambience.

Enchanted Forest:
- Gentle woodland ambience.
- Soft bells.
- Whimsical melodies.

Frozen Hills:
- Calm atmospheric music.
- Soft wind effects.
- Delicate chimes.

## 10.2 Sound Effects

Required sound effects:

- Obstacle selection.
- Wooden log movement.
- Rock movement.
- Crate movement.
- Thorn bush removal.
- Switch activation.
- Button interactions.
- Rabbit hopping.
- Rabbit sniffing.
- Carrot eating.
- Level completion.

The audio should be friendly, satisfying and consistent with the storybook art direction.

---

# 11. Technical Architecture

## 11.1 Engine

Unity 6 with C#.

Recommended project configuration:

- 2D Renderer or standard URP 2D.
- Orthographic camera.
- Sprite-based rendering.
- 2D Animation package where useful.
- Android build target.

## 11.2 Main Systems

### A. Grid Manager

Responsibilities:

- Create the grid.
- Track cell occupancy.
- Convert world coordinates to grid positions.
- Handle object snapping.
- Validate movement positions.
- Support different level dimensions.

### B. Obstacle Manager

Responsibilities:

- Maintain obstacle positions.
- Process player input.
- Validate movement rules.
- Handle collisions.
- Support different obstacle behaviors.
- Update grid occupancy.

Each obstacle should be a reusable component with configurable properties.

### C. Rabbit Controller

Responsibilities:

- Handle idle animations.
- Follow calculated paths.
- Play hopping animations.
- Handle direction changes.
- Detect arrival at the carrot.
- Trigger completion animations.

### D. Pathfinding System

Use A* or BFS.

Responsibilities:

- Find a valid route.
- Check blocked cells.
- Account for gates and special terrain.
- Generate a movement path.
- Detect unreachable destinations.

### E. Puzzle Manager

Responsibilities:

- Track puzzle state.
- Validate level objectives.
- Manage the GO action.
- Handle success and failure.
- Calculate move counts.
- Award stars.

### F. Undo System

Store previous puzzle states or reversible movement commands.

Responsibilities:

- Reverse obstacle movements.
- Restore object positions.
- Restore mechanism states.
- Maintain consistent grid occupancy.

The initial implementation can use a command-history system, with full snapshots reserved for complex interactions.

### G. Level Manager

Responsibilities:

- Load levels.
- Manage level progression.
- Unlock worlds.
- Store completion status.
- Handle level transitions.

### H. Save Manager

Store:

- Unlocked levels.
- Completed levels.
- Star ratings.
- Currency.
- Rabbit cosmetics.
- Settings.
- Daily rewards.

Use local persistence for the initial release.

### I. UI Manager

Handles:

- Main menu.
- World selection.
- Level selection.
- Gameplay HUD.
- Victory screen.
- Pause menu.
- Store.
- Settings.

### J. Ads Manager

Handles:

- Rewarded advertisements.
- Interstitial advertisements.
- Ad frequency limits.
- Reward verification.
- Advertising availability.

Keep advertising logic separate from puzzle logic.

## 11.3 Level Data Architecture

Use ScriptableObjects for level configuration.

Each level should contain:

- Level ID.
- Grid width and height.
- Rabbit starting coordinates.
- Carrot destination coordinates.
- Obstacle definitions.
- Obstacle positions.
- Obstacle orientations.
- Movement restrictions.
- Special mechanisms.
- Move limit.
- Star thresholds.
- Environment theme.

This enables the creation of new levels without writing additional gameplay code.

## 11.4 Automated Level Validation

A level validation tool should check:

- The initial board is valid.
- Obstacles do not overlap.
- The rabbit and carrot occupy valid cells.
- At least one valid solution exists.
- The level can be completed within its intended constraints.

For small puzzle boards, a solver can search possible obstacle configurations and movement sequences.

Every level should be tested before being included in a release.

## 11.5 Performance Optimization

Target:

- Stable 60 FPS on supported devices.
- Scalable performance for lower-end Android devices.
- Short level loading times.
- Low memory consumption.

Optimization priorities:

- Sprite atlases.
- Shared materials.
- Object pooling.
- Efficient animations.
- Lightweight particle effects.
- Limited overdraw.
- Minimal unnecessary physics calculations.

The puzzle logic should be independent of frame rate.

---

# 12. Monetization Strategy

Bunny Trail will be free to download.

The monetization strategy should prioritize player retention and avoid interrupting the puzzle experience.

## 12.1 Rewarded Advertisements

### Hint Advertisement

Players can watch an advertisement to receive a useful hint.

A hint might:
- Highlight an obstacle.
- Show a suggested movement.
- Explain a mechanism.

### Additional Reward

Players can watch an advertisement after completing a level to receive bonus coins.

### Extra Undo

Players can watch an advertisement to receive an additional undo opportunity when needed.

All rewarded ads must be optional.

## 12.2 Interstitial Advertisements

Interstitial advertisements can appear:

- After several completed levels.
- At appropriate transitions between gameplay sessions.

Initial recommendation:

- Approximately one interstitial after every 4–5 completed levels.
- Never during active puzzle-solving.
- Never during rabbit movement.
- Avoid immediately showing an interstitial after a rewarded ad.

Actual frequency should be adjusted using retention and advertising performance data.

## 12.3 In-App Purchases

Potential purchases:

| Item | Type |
|---|---|
| Remove Ads | One-time purchase |
| Rabbit Skins | Cosmetic purchase |
| Garden Themes | Cosmetic purchase |
| Coin Packs | Optional purchase |
| Premium Level Packs | Optional purchase |

Purchases should not be necessary to complete the main game.

## 12.4 Advertising SDK

Recommended integration:

- Google AdMob.
- Rewarded advertisements.
- Interstitial advertisements.
- Consent management where required.

Use test advertisements during development.

---

# 13. MVP Scope

The first release should focus on a polished and complete puzzle experience.

## Initial Release: Version 1.0

| Feature | Scope |
|---|---|
| Platform | Android |
| Game mode | Single-player |
| Worlds | 2 |
| Levels | 40 |
| Rabbit characters | 1 |
| Obstacle types | 5 initial types |
| Grid system | Configurable |
| Pathfinding | A* or BFS |
| Undo | Included |
| Reset | Included |
| Hint system | Included |
| Star system | 3 stars |
| Save system | Local |
| Ads | AdMob |
| Graphics | Whimsical Paper Garden |
| Audio | Music and SFX |
| Tutorial | Interactive |

## Features Excluded From MVP

- Multiplayer.
- Online leaderboards.
- User-generated levels.
- Procedural level generation.
- Complex physics simulation.
- Online cloud progression.
- Daily competitions.
- Advanced social features.

These can be considered after the first release.

---

# 14. Production Roadmap

## Phase 1: Core Prototype

Develop:

- Grid system.
- Rabbit and carrot placement.
- Basic obstacle movement.
- Obstacle collision rules.
- GO button.
- Rabbit pathfinding.

**Deliverable:** A playable puzzle with a working rabbit and carrot.

## Phase 2: Puzzle Mechanics

Develop:

- Different obstacle types.
- Restricted movement.
- Crates and bridges.
- Pressure plates.
- Undo.
- Reset.
- Level validation.

**Deliverable:** A reusable puzzle framework.

## Phase 3: Character and Art Production

Develop:

- Rabbit character.
- Rabbit animations.
- Obstacle sprite library.
- Environment backgrounds.
- UI illustrations.
- Visual effects.

**Deliverable:** A polished playable level.

## Phase 4: Level Production

Develop:

- 40 levels.
- Two worlds.
- Interactive tutorial.
- Star system.
- Progression.
- Level selection.

**Deliverable:** Complete MVP content.

## Phase 5: UI and Monetization

Develop:

- Main menu.
- World selection.
- Gameplay HUD.
- Victory and failure screens.
- Coin rewards.
- AdMob integration.
- Optional purchases.

**Deliverable:** Feature-complete release candidate.

## Phase 6: Testing and Release

Perform:

- Android device testing.
- Performance optimization.
- Puzzle validation.
- User experience testing.
- Ad testing.
- Google Play release preparation.

**Deliverable:** Google Play-ready Android build.

---

# 15. Future Expansion

After launch, Bunny Trail can receive new content updates.

## New Environments

- Mushroom Valley.
- Frozen Hills.
- Carrot Kingdom.
- Autumn Woods.
- Candy Garden.

## New Obstacles

- Teleporting mushrooms.
- Moving platforms.
- Water currents.
- Ropes.
- Rotating barriers.
- Directional fans.
- Locked gates.
- Special switches.

## New Gameplay Modes

### Daily Puzzle
A new puzzle every day with a unique solution.

### Challenge Mode
Complete puzzles within a strict move limit.

### Time Trial
Solve puzzles before the timer runs out.

### Perfect Escape
Complete a series of puzzles with a limited number of total moves.

### Endless Garden
A sequence of increasingly difficult puzzles.

These modes should be introduced after the main game has established a strong player base.

---

# 16. Quality Standards

Before release, verify:

- Every level has a valid solution.
- Obstacles follow their defined movement rules.
- Objects never overlap illegally.
- The rabbit never moves through blocking obstacles.
- The rabbit reaches the carrot correctly.
- Undo restores the previous puzzle state.
- Reset restores the original board.
- All level progress is saved correctly.
- The game supports different mobile resolutions.
- Animations remain smooth.
- Sound and music controls work.
- Ads never interrupt active gameplay.
- All touch controls are responsive.

The game should also be tested with players unfamiliar with the mechanics to ensure that tutorials and obstacle behaviors are understandable.

---

# 17. Final Product Vision

Bunny Trail is designed to be a charming, accessible and progressively challenging mobile puzzle game.

Its appeal comes from combining a simple objective with clever obstacle interactions and a lovable character.

The rabbit is not simply a marker that moves across the board. It is the personality of the game.

Every level presents a small problem. Every obstacle has a purpose. Every successful solution creates a satisfying journey towards the carrot.

The long-term objective is to create a recognizable casual puzzle franchise with new worlds, characters, obstacles and level packs.

**BUNNY TRAIL — Clear the Way. Find the Carrot.**
