# What a picture costs

No graphics card has drawn this game yet. Everything here comes from software rendering, or from AMD's shader compiler set to an RX 5600 without the card. Read it as a ranking, not as frame rates.

## How to measure
- `tools/bench.sh --race works1 --at 20` prints what each part costs, in processor time of software rendering. `--players 4`, `--quality 1`, `--only x` for the total alone, `--ssr` for the old reflections. The machine must be quiet. On a busy one single lines swing by 250 ms.
- `--stats` with `--shot` prints draws, triangles, quality, scale, the card's time, card memory, build time, and parts that stand in the road.
- `--bench --pace` runs the frame governor against seven made-up cards.
- `--without world_road,craft_paint --shot out.png` saves the picture once without each shader. It finds out what a mark on the screen is.

## Geometry, one view, High, on the grid
| Course | Draws + shadow | Triangles + shadow | World built in |
|---|---|---|---|
| `stacks1` | 227 + 16 | 218,000 + 27,000 | 1.1 s |
| `works2` | 259 + 16 | 1,021,000 + 29,000 | 0.9 s |
| `works3` | 300 + 14 | 650,000 + 29,000 | 1.1 s |
| `sump1` | 46 + 21 | 497,000 + 48,000 | 0.9 s |
| `haul` | 413 + 21 | 735,000 + 30,000 | 3.5 s |

Draws are few. The Coil is the only course where triangles deserve a look with four views, about four million if all look down the grid.

## Card memory at 1920x1080
307 to 325 MB on the short courses, 375 MB on The Long Haul, 318 to 337 MB with four views. Software rendering reports it, so a real card will differ somewhat. The limit was 1.5 GB.
The two world textures stay uncompressed. They are 11 MB together. Compressed, they made every software picture four times slower.

## Totals in software, processor time per picture, 1080p
| Scene | ms |
|---|---|
| `stacks1` at 20 s, High, with the old screen-space reflections | 2,193 |
| the same, now | 1,565 |
| the same, two views | 1,976 |
| `stacks1` at 12 s: High, Medium, Low | 1,669, 1,675, 936 |
| `stacks1` at 12 s, four views | 2,313 |
| `works2` at 34 s | 1,911 |
| `sump1` at 34 s, four views | 2,746 |

High and Medium cost the same here. The software renderer does little of the work that Medium saves, so this says nothing about a card.

Ranked by share of the picture on `stacks1`: road about 20 to 25%, sun and shadow 5 to 15%, glow 6 to 16%, craft and metal paint about 6% each, edge smoothing 3 to 7%, lens 5%. Rain, wires, flames and halos are within the noise.

## Shaders on an RX 5600, by AMD's compiler
- 1080p full screen costs about 0.3 ms for each 1,000 cycles of a shader. This leaves out overdraw and waiting for memory.
- Lens: 980 cycles. Halos, rain and effects: 120 to 440. The sea: 8,500 cycles and 4,400 instructions.
- Road, buildings, metal and craft: 8,600 to 9,800 instructions. Most of that is the engine's own light code. The compiler guesses that its loops run many times, so its cycle count for them is no use.

## What was cut
- Screen-space reflections are gone. They took 29% of the picture and side by side nobody could tell. Road and sea paint their own.
- The new sea shading reads no extra textures. `sump1` with four views took 1,662 to 1,885 ms with it and 1,704 to 1,807 without, so the difference is noise.
- The sea leaves out the engine's light loops and works out its own light. Far water uses fewer samples.
- Far road counts four lamps beyond 110 m and two beyond 220 m. Craft light stops at 260 m.
- Lens samples: 14 alone, 11 with two views, 7 with three or four, 6 on Low.
- Three or four views share a simpler shadow, one map each, 80 m deep.
- The sky no longer rebuilds its reflection maps every frame.
- A window smaller than 1080 lines draws fewer pixels.

## Quality by itself
- The first race measures behind the curtain: High, then Medium, then Low, until one fits. It takes at most a few seconds and happens once. Choosing quality or resolution by hand ends it for good.
- High may draw up to 2160 lines, Medium 1440, Low 1080, and never more than the window has. The panes stay on their canvas of 1080 lines. Only the view behind them gets more pixels (`WorldEnv.Size`).
- On a big screen the first race prefers High at about 1080 lines to Medium at more. A picture needs 85% of 1080 lines to be good enough for Medium.
- "Hold the speed" lowers the resolution when the card needs too long, in one step sized to fit. It comes back 5% at a time, after 5 quiet seconds, and waits twice as long after each step that had to be taken back. The floor is 65%, or 60% with three or four views, of 1080 lines. On a bigger screen it may go further down, to the same number of lines.
- Against made-up cards it settles in one or two changes. A card that is slow for 40 s in every 120 gets five changes per cycle.
- In a real run on software rendering it chose Low, went to the floor and stayed there.

## Not known
- Any frame rate on a real card, so also whether 60 with two views and 45 with four holds.
- What native 4K costs on a card. In software a picture at 2160 lines took 2.5 times as long as one at 1080.
- Next saving to try: the road without the engine's light loops. It would have to paint its own sun shadows.
