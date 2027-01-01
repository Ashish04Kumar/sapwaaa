# How the game is put together

State: 1 January 2027, during the graphics pass before milestone 6. What the game *is* stands in `GAME_DESIGN.md`; this file says how the code does it.

## The idea in five sentences

1. **Words, missions, prices and looks are data** (`Data/*.json`), and the code only plays them.
2. **The scene is made by code** (menu Sapuwa), never by hand, so it can always be made again.
3. **The parts do not know the story.** Pump, bucket, bull and rickshaw report what happens (events); only the mission scripts know what it means.
4. **One script, one thing**, in the folder of its part.
5. **Speed is a rule, not a last step:** nothing makes garbage while playing, and everything costly can be taken away (see Graphics).

## From files to the phone

```
Data/*.json, Audio/voice/      --DataBuilder-->      Data/GameData.asset     (one file, no text parsing on the phone)
Art/**/materials.json          --MaterialBuilder-->  Materials/*.mat
village_layout.json, models    --WorldBuilder-->     scene root "World"      (does not move; light baked)
characters, props, missions    --CastBuilder-->      scene root "Cast"       (everything that lives)
quality, phone, layers         --ProjectSetup-->     Settings/, ProjectSettings/
                               --Build-->            Builds/Sapuwa.apk, Builds/Test/
```

`CastBuilder` is one class in several files: `CastBuilder` (characters, rickshaw, shop, screen), `CastMissions` (5 to 7), `CastBazaar` (8), `CastMela` (9 to 12), `CastWear` (clothes), `CastBorrow` (one character learns a motion of another), `CastLooks` (glow, water, dust in the air).

## The running game (`Scripts/`)

| Folder | Holds |
|---|---|
| `Core` | `Game` (who is in the scene), `Quality` (frame rate and heat), `Async` (waits that end with the scene) |
| `Data` | `GameData`: the types behind the JSON |
| `Save` | `Save`: money, missions, counts, clothes, in one file |
| `Player`, `Camera` | moving, steering, the camera on its arm |
| `Characters` | `Body`, `Face`, `SapuwaLimbs`, and `Hero`, `Sheru`, `Bull`, `Keeper`, `Amma` built on them |
| `Interaction` | `Interactable` (a place to use), `Interactor` (finds the nearest), `Goal` (what the arrow points at, by name) |
| `Dialogue` | `Dialogue` (one voice at a time, by rank), `Chatter` (what he says to himself) |
| `Missions` | `Missions` (which one, which step) and one script for each mission |
| `Story` | `Feats` (achievements), `Deeds` (counts) |
| `Props`, `Vehicles`, `Shop`, `Ludo` | things that work without any mission |
| `UI` | `Hud` (the only place where fingers land), and one script for each panel |
| `World`, `Audio` | far trees, layers, `Looks` (effects in steps), volumes |

## Patterns in use

| Pattern | Where | Why |
|---|---|---|
| One meeting point | `Game.I` | holds references, no rules |
| Events (observer) | `Save.Counted`, `Missions.StepChanged`, `HandPump.Pumped`, `AutoRickshaw.Crashed` | parts need not know who listens. Static events must be unsubscribed in `OnDestroy` |
| Steps (state machine) | `Missions.Go("give")`, `IsOn("M01", "give")` | the steps are data, the scene script only moves between them |
| Who comes last, wins | `spot.instead` with `DefaultExecutionOrder` | several missions want the same character |
| Rules without pictures | `LudoRules` beside `LudoTable` | can be tested without a scene |
| Common interface | `IActor` | dialogue drives every character the same way |
| A share of each frame | `FarTrees`, `Marbles` | one script for many things instead of one each |

Order inside a frame: `Game` -1000, `Hud` -90, missions 50, characters 100, later missions 150 to 162, camera 200.

## Adding a mission

1. `Data/missions/m13_….json`: id, title, who gives it, money, steps with text and target, the `tale` for the journal.
2. `Data/dialogue/m13_….json`: the lines. Ids such as `SAP_M13_001`; the id ties words, voice and mouth together.
3. `Scripts/Missions/Mission….cs`: listens to the parts, calls `Missions.Start / Go / Complete / Fail`. It must put everything back, because every mission can be played again.
4. Build what it needs in a `Cast….cs`, with a `Goal` for every target.
5. Temporary voices (`Tools/voice/make_lines.py <ids>`), then `DataBuilder.Run`, then `CastBuilder.Run`.
6. A play test that wins, one that loses; then the list in `GAME_DESIGN.md` and the numbers in the tests.

## Graphics and speed

Three levels, chosen by `Quality` from memory, processor and graphics chip:

| | Low (old phones) | Medium | High |
|---|---|---|---|
| Size of the 3D picture | 80 % | 100 % | 100 % |
| Shadows | near, hard | soft | soft, farther |
| `Looks` level | 0 | 1 | 2 |

`Looks` switches the keyword `SAPUWA_RICH` and the glow. While playing, `Quality` first takes away effects, then makes the 3D picture smaller. On a hot phone (Android 10 and later tell us) it does so at once, and from "severe" on it draws 30 pictures a second. This has been written but **not tried on a real phone**.

Left out on purpose, because they made the game heavy: fog worked out in the air (the shader versions grew from 672 to 2592 for each of two graphics systems) and a second camera for mirrors in the water.

## Tests

`Tests/Edit`: rules, content, weight of models. `Tests/Play`: a robot plays the built game through touches. `view` takes the same eleven pictures every time, `speed` measures; both take `-tier 0`, `1` or `2`. Results: `TESTING.md`.
