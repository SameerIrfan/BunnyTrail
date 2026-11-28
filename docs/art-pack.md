# Bunny Trail graphics pack

The artwork follows Bunny Trail's Whimsical Paper Garden direction. Paper edges, warm shadows, stitched trims, and a forest-green primary action connect the ten illustrated worlds to the interface.

## Install in your checkout

Extract the ZIP at the **outer repository root** that contains `BunnyTrail/`, `art/`, `docs/`, and `store/`. The Unity project is the inner `BunnyTrail/` folder. Apply the replacements to a clean branch or merge any local edits to the listed UI and presentation files. [Reference revision](https://github.com/SameerIrfan/BunnyTrail/tree/529dd0fb74bbc73dcacd31764ca2a269a2b08a21)

Open the project in Unity 6000.3.29f1 and let it import the sprites. Keep the existing `.meta` files for replaced assets. The existing art importer will create settings for the new sprites.

## Graphics included

| Area | Graphics |
| --- | --- |
| Home | Illustrated meadow, animated cut-paper rabbit with a garden mound, logo, currency and gift controls, and primary navigation |
| Worlds and levels | Ten illustrated world cards, matching gameplay scenery and board trims, and distinct completed, available, current, and locked nodes |
| Puzzle | Rabbit parts and expressions, terrain and obstacle sprites, goal and bitten carrot, selection indicators, tutorial graphics, particles, and HUD controls |
| Wardrobe | Live cosmetic preview, six costume sprites, wardrobe artwork, and purchase and equip states |
| Menus and rewards | Pause, settings, shop, daily gift, locked world, hint, extra undo, confirmation and exit dialogs, blocked-path feedback, and an illustrated victory panel |
| Android and store | 192 px and 512 px launcher icons, adaptive foreground and background, 512 × 512 store icon, and 1024 × 500 feature graphic |

The menu uses the existing rabbit rig in front of the new background. Bree Serif is used for headings and the wordmark. Its SIL Open Font License is included with the font. The puzzle rules and level data come from the existing game.

## Regenerate the graphics

The ZIP includes the ready-to-import PNGs. To regenerate them, install Pillow and NumPy and run these scripts in order from the repository root.

```sh
python art/gen_board.py
python art/gen_rabbit.py
python art/gen_ui.py
python art/gen_themes.py
python art/gen_illustrations.py
```

## Original illustrations

The four source images were generated with the built-in ImageGen tool. The version shipped in Unity uses crops from the two world atlases and the home meadow. The store feature graphic combines the generated cover with the production wordmark.
+
### Home meadow

> Use case: stylized-concept. Illustration for Bunny Trail, a cozy children's picture-book puzzle. Art direction: handcrafted layered cut-paper, painted gouache-on-cardstock texture, rounded cut edges, soft offset paper shadows, legible silhouettes, cheerful colors, refined editorial art. No lettering, typography, symbols, logos, UI or watermarks. Portrait 2:3 game HOME BACKDROP with no animals or characters. Sunny Meadow at early morning, pale buttercream sky, muted mint and spring-sage hills, little rounded trees, wild daisies and clover and tiny orange blossoms, with cream paper clouds, warm sunlight. The upper 38% stays very light, calm, nearly empty ivory-peach sky for the actual logo. Far hillside and three layers of foliage gather along left and right margins down to a flat grassy clearing. The center between 43% and 66% height and middle 46% width is intentionally a relatively plain grassy clearing where the game will draw a separate real animated small rabbit and its platform in front of the artwork. At bottom, darker pine-green paper-ground layers span full width as a simple mostly solid region for UI. Full bleed. Whimsical premium children's nature picture book, natural pastel mint sage, apricot and butter, easy to read.

### World atlas from Sunny Meadow to Blossom Orchard

> Use case: stylized-concept. Illustration for Bunny Trail, a cozy children's picture-book puzzle. Art direction: handcrafted layered cut-paper, painted gouache-on-cardstock texture, rounded cut edges, soft offset paper shadows, legible silhouettes, cheerful colors, refined editorial art. No lettering, typography, symbols, logos, UI or watermarks. One image atlas, 2 columns by 3 rows, all six rectangular cells exactly equal, splitting at x=50% and y=33.33% and 66.67%, each full-bleed independent landscape around 3:2. Work across then down. Top-left Sunny Meadow: butter sky, meadow hills, daisies, carrots and a welcoming forest path. Top-right Enchanted Forest: jade, deep teal layered canopy, bright stream and mushrooms. Middle-left Mushroom Valley: lavender landscape, playful oversized lilac and coral mushrooms. Middle-right Autumn Grove: golden ochre trees, orange fallen leaves, little winding path. Bottom-left Frozen Hills: blue ice, snow hills, pale mint winter firs and distant peaks. Bottom-right Orchard: spring apple trees with rosy apples, cream clouds and pink blossom. NO borders, dividers, frames, people or rabbits. Place visual focal point near center of each tile, sufficient negative space around the edges for cropping. Entire atlas near square. Rich tactile sunlit storybook layers.

### World atlas from Sunny Shore to Carrot Kingdom

> Use case: stylized-concept. Illustration for Bunny Trail, a cozy children's picture-book puzzle. Art direction: handcrafted layered cut-paper, painted gouache-on-cardstock texture, rounded cut edges, soft offset paper shadows, legible silhouettes, cheerful colors, refined editorial art. No lettering, typography, symbols, logos, UI or watermarks. One image atlas, 2 columns by 3 rows, six rectangular cells exactly equal, splitting at x=50% and y=33.33% and 66.67%, each full-bleed independent picture-book landscape around 3:2. Work across then down. Top-left Sunny Beach: turquoise bay, layered paper waves, sand, seashells. Top-right Moonlit Woods: luminous large crescent moon, periwinkle and deep indigo pines, little fireflies. Middle-left Candy world: bubblegum and mint candy-cane trees, toffee hills, candy shapes, all made from colored cardstock. Middle-right Carrot Kingdom: small garden castle with carrot-shaped terracotta turrets, golden path and leafy garden. Bottom-left cozy wardrobe artwork: cream bunny wearing a warm amber bow, tiny clothesline with colorful leaf and flower accessories. Bottom-right reward celebration vignette: cream bunny with two long floppy ears, warm dark eyes and small rose nose hugging a huge orange carrot, surrounded by warm yellow flowers. NO borders, dividers or frames. Place focal point near each tile center leaving quiet outer margins for cropping. Entire atlas near square. Charming subtle paper edges and quiet layered light.

### Store cover

> Use case: stylized-concept. Illustration for Bunny Trail, a cozy children's picture-book puzzle. Art direction: handcrafted layered cut-paper, painted gouache-on-cardstock texture, rounded cut edges, soft offset paper shadows, legible silhouettes, cheerful colors, refined editorial art. No lettering, typography, symbols, logos, UI or watermarks. Wide landscape ~ 2.05:1 feature art for game store. Right half a recognizable cream rabbit with two tall softly floppy ears and dusty pink inner ears, large dark glossy expressive eyes, tiny pink nose, pillowy cream cheeks, and little paws holding a big warm orange carrot. Give the bunny an eager smile, tactile rounded hand-cut paper edges and soft cheeks. Set on pretty pastel spring meadow with little white daisies, grass tufts and paper rolling hills, shallow layers. Composition: bunny on right centered around x=73%, entirely contained with neither ears nor carrot chopped. Left 51% is calm light buttercream or pale warm sky and softly muted low foliage underneath, unobstructed to place the real wordmark later. Bright softly shadowed, thoughtful children's picture-book cover art, no extra characters.
