# window glue

keep two windows together on windows. put youtube on the left and a chat on the right, jump into a fullscreen game, then alt+tab back: both windows come up together, already in place. one alt+tab, no extra click.

![window glue holding two windows](docs/screen_midnight.png)

## download

1. go to [**releases**](../../releases/latest) and download `WindowGlue-windows.zip`.
2. unzip it somewhere you'll keep it, like `documents\windowglue`.
3. double-click `WindowGlue.exe`. an icon appears in the tray near the clock.

> **"windows protected your pc"?** window glue is new and not code-signed, so smartscreen warns about it. click **more info**, then **run anyway**. you can also build it yourself from the source (see below).

## glue two windows in one second

put your two windows side by side the way you like them (windows snap works great), then press **ctrl+alt+g**. done: they're glued, and the box wraps around them.

prefer clicking? press **1** on the box and click a window, then **2** and click the other.

## what it does

- **glued alt+tab:** switch to either window and the other comes up right behind it. minimize one and both go.
- **drag either window, the box follows:** move or resize one of the glued windows and everything moves with it.
- **a box you control:** drag the bar to move it, drag edges to resize, drag the strip in the middle to change the split.
- **never an empty hole:** if a window is minimized, closed or maximized, its side shows a card. click the card to bring the window back.
- **side by side or stacked:** next to each other or one above the other.
- **pin on top:** keep the pair above everything else, handy for a video while you work.
- **fill this screen:** one shortcut makes the box fill the monitor it's on.
- **see what's glued:** the bar shows both windows' icons and names, and updates when you change tabs.
- **hide the box:** the frame disappears, the glue stays.
- **skins:** four built in, and you can make your own from png pictures.
- **sharp on any screen:** sizes itself for 125%, 150% and mixed-scaling monitors.

## shortcuts

| shortcut | what it does |
| --- | --- |
| `ctrl+alt+g` | glue the two windows in front |
| `ctrl+alt+b` | show or hide the box (the windows stay glued) |
| `ctrl+alt+p` | pick both windows by clicking them |
| `ctrl+alt+l` | switch between side by side and stacked |
| `ctrl+alt+s` | swap the two windows |
| `ctrl+alt+f` | fill the screen the box is on |
| `ctrl+alt+=` / `ctrl+alt+-` | make the first window bigger or smaller |
| `ctrl+alt+u` | release (unglue) both windows |

buttons on the bar, right to left: hide, snap back, pin on top, layout, swap, pick 2, pick 1. double-click the bar to snap everything back into place. double-click the middle strip for 50/50.

right-click the bar or the tray icon for split presets, **fit box around windows**, **lock box in place**, **pause glue**, **minimize together**, **box follows when i drag a window**, **skin** and **start with windows**.

## skins

| midnight | neon |
| --- | --- |
| ![midnight](docs/screen_midnight.png) | ![neon](docs/screen_neon.png) |
| **ember** | **paper** |
| ![ember](docs/screen_ember.png) | ![paper](docs/screen_paper.png) |

stacked layout:

<img src="docs/screen_midnight_stacked.png" alt="stacked layout" width="420">

### make your own

tray menu, **skin**, **open skins folder**. copy a folder like `midnight`, rename it, swap in your own pictures and edit `skin.ini`. then pick it from the skin menu, or use **reload skin** after an edit. every picture is optional: if one is missing, the colour from `skin.ini` is used.

| file | where it shows | good size |
| --- | --- | --- |
| `bar.png` | top bar background, stretched | 800 x 36 |
| `border.png` | left, right and bottom edges, tiled | 8 x 8 |
| `divider.png` | grip in the middle of the strip between the windows | 8 x 48 |
| `logo.png` | small picture at the left of the bar | 48 x 48 |
| `btn_left.png` `btn_right.png` `btn_swap.png` `btn_layout.png` `btn_pin.png` `btn_snap.png` `btn_hide.png` | button icons | 40 x 40 |
| `empty.png` | shown in a side with no window yet | 96 x 96 |
| `tray.ico` | tray icon | 16 to 256 |

`skin.ini` also sets the title, bar height, border width, gap, the glowing accent line under the bar (fades from `accentcolor` to `accent2color`), frame opacity, font and colours. sizes are for 100% scaling; the app scales them up on bigger settings.

don't use pure magenta (`#ff00ff`) in a picture. that exact colour is the see-through hole where the windows sit.

## build it yourself

double-click `build.bat`. it uses the c# compiler that ships with windows (.net framework 4), so there's nothing to install. it makes `WindowGlue.exe` and starts it.

## something not working?

tray menu, **open log (for bug reports)**. copy what's there into an issue on this page.

- it can't move a window that runs as administrator unless window glue also runs as administrator.
- some exclusive fullscreen games flicker for a moment when you alt+tab out. that's the game switching modes.
- after a restart it finds your two apps again by program name. if it grabs the wrong browser window, press ctrl+alt+g again with the right two in front.
- settings and the log are in `%APPDATA%\WindowGlue`.



---

# window glue quad (4 windows)

a separate app for when two isn't enough. glue up to **four** windows together: switch to any one of them and the other three come up with it. the two-window window glue above stays exactly as it is, and both can run at the same time.

![window glue quad in a 2 by 2 grid](docs/quad_midnight_grid.png)

## download

1. go to [**releases**](../../releases/latest) and download `WindowGlueQuad-windows.zip`.
2. unzip it somewhere you'll keep it, like `documents\windowgluequad`.
3. double-click `WindowGlueQuad.exe`. an icon appears in the tray near the clock.

> same smartscreen note as above: click **more info**, then **run anyway**.

## glue four windows in one second

arrange up to four windows on your screen, then press **ctrl+shift+alt+g**. they're glued in the order you see them: top row left to right, then the bottom row. three windows works too, and it switches to "one big + three".

prefer clicking? press **1**, **2**, **3** or **4** on the box and click a window for that spot. **ctrl+shift+alt+p** walks you through all four.

## layouts

| grid, 2 by 2 | one big + three |
| --- | --- |
| ![grid](docs/quad_midnight_grid.png) | ![one big plus three](docs/quad_ember_main.png) |

there are also **four columns** and **four rows**. press **ctrl+shift+alt+l** to step through them. in the grid you can drag both middle strips; double-click a strip to even it out.

## what it does

- **glued switching:** switch to any window in the group and the rest line up right behind it. minimize one and they all go.
- **drag one, the box follows:** move any glued window and the whole group moves with it.
- **never an empty hole:** a minimized, closed or moved window leaves a card you can click to bring it back.
- **rotate:** shift every window one spot along.
- **pin on top**, **fill this screen**, **lock box**, **pause glue** and **start with windows**, same as window glue.
- **skins:** the same skins and skin folder format as window glue.

## shortcuts

all of them use **ctrl+shift+alt**, so they never clash with the two-window version.

| shortcut | what it does |
| --- | --- |
| `ctrl+shift+alt+g` | glue the windows in front (up to four) |
| `ctrl+shift+alt+b` | show or hide the box (the windows stay glued) |
| `ctrl+shift+alt+p` | pick all four by clicking, one after another |
| `ctrl+shift+alt+l` | next layout |
| `ctrl+shift+alt+s` | rotate the windows one spot |
| `ctrl+shift+alt+f` | fill the screen the box is on |
| `ctrl+shift+alt+u` | release all windows |

buttons on the bar, right to left: hide, snap back, pin on top, next layout, rotate, then 4, 3, 2, 1 to pick a spot.

![neon skin](docs/quad_neon_grid.png)

## build it yourself

open the `quad` folder and double-click `build.bat`. it makes `WindowGlueQuad.exe` and starts it.

settings and the log are in `%APPDATA%\WindowGlueQuad`.

---

## license

mit. see [LICENSE](LICENSE).
