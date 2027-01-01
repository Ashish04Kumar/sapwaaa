# Tests

Two kinds, both run by themselves. Results: see the table at the end.

## Editor tests: rules and content (39)

Unity > Window > General > Test Runner > EditMode > Run All. They check:

- **Ludo rules:** opening with a six, three sixes, capturing, stars, the exact number for home; then 6,000 whole games against each other.
- **Words:** every line has a voice, mouth timing and as many timed words as written words; every talk finds its lines; everybody who speaks is somebody in the game; the eight missions follow each other.
- **Own recordings:** a file in `Audio/voice/custom` is found, the mouth is fitted to a slower voice with a pause (words within a quarter of a second), and deleting it brings the temporary voice back.
- **Weight:** triangles of Sapuwa, Bholu, the shopkeeper and Sheru; every texture packed for phones and no larger than 2048.
- **Scene:** no missing script, no broken material, no empty reference, no shape without triangles, baked light present.
- **Faces:** no movement of a character holds a curve for the face; it would wipe every look away.
- **Talks:** the order of versions, ranks, answers that lead somewhere and fit their row, every talk the code asks for exists, everybody has a face for the subtitles, the voice manifest is complete.
- **Performance preview:** saving changes only the one line, a word stays between its neighbours, "Align" finds a shifted mouth, the picture shows a moving mouth.
- **Later movements:** the clips added afterwards fit the skeleton of their character.

## Play tests: a robot plays the real game

Sapuwa > Build > Test player (Linux), then

```
Builds/Test/Sapuwa_Test.x86_64 -batchmode -playtest walk -seed 3 -logFile -
```

It touches the screen as a thumb would, and never uses your own saved game. Add `-shots folder` for pictures.

| Name | What it plays |
|---|---|
| `walk` | walking, running, sprint and its lock, walls, camera, two minutes of random running, all round every house |
| `porch` | onto the porches of three houses from twenty places |
| `talk` | Bholu, pump, string bed: hands, seat, mouth, skipping |
| `mission` | Bholu Ki Pyaas with spilling, refilling, reward, restart, a broken save file |
| `drive` | rickshaw: getting in, steering, crashing, backing out, getting out |
| `matka` | Matka Express: broken pots, failure, second try, three houses, reward |
| `ludo` | Ludo Ka Raja: whole games against Bholu until it is won |
| `sheru` | Sheru stands, is solid, four talks, his face free in every shot, hair; with `-shots` also glasses and looks |
| `race` | Sher Ki Race: his way is free, rickshaw in the way, lost by only running, second try won by sprinting, reward, friend afterwards |
| `race_lazy` | the player walks off in the middle of the race |
| `glasses`, `glasses_early` | Chashma Gayab: every clue in order; and straight to Bholu, with the bonus (needs `-shots`, because the glasses vanish only when nobody sees it) |
| `vip`, `vip_bad` | VIP Savaari: gentle with the bonus; and so wild that Sheru walks home |
| `pots`, `pots_lost` | Matka Phod: won; and lost, then a second try |
| `bazaar`, `bazaar_lost` | Bazaar Mein Bholu: three times SHOO, his way is free, chillies, water, bonus; and everything eaten, second try, the rickshaw stays outside the gate |
| `dialogue` | who may speak when, waiting, no repetition too soon, answers by touch, Dada's riddle, faces beside the words, what he says to himself |
| `shop` | Chunni Dada calls, tells his name, answers and says goodbye; tea, paan, pot, no money, putting the pot down, still there after a restart |
| `controls` | moving and scaling every control, and playing with them afterwards |
| `look` | pictures only |
| `speed` | frame rate, draws, triangles, memory; without `-batchmode`, in a window |

A mistake in the log also counts as a failure. One message is left out, and only in tests without a window: "Screen position out of view frustum (… inf …)". It comes from Unity itself, which looks for the mouse over a window that is not there.

## Results, 1 January 2027, later: talks (milestone 3)

39 of 39 editor tests, and seed 3 of all 21 play tests, no failure. `dialogue` has 18 checks, `ludo` now 19, the others as below. The preview window was opened once in the real editor and photographed. The new lines were checked by the tests, but nobody has listened to their temporary voices yet.

## Results, 1 January 2027: missions 5 to 8 and the market

Same laptop. On the final code: 24 of 24 editor tests, and seed 3 of all 20 play tests below, no failure.

| Test | Checks | | Test | Checks |
|---|---|---|---|---|
| `walk` | 34 | | `sheru` | 9 (11 with `-shots`) |
| `porch` | 3 | | `race` | 25 |
| `talk` | 20 | | `race_lazy` | 7 |
| `mission` | 22 | | `glasses` | 29 |
| `drive` | 21 | | `glasses_early` | 15 |
| `matka` | 38 | | `vip` | 16 |
| `ludo` | 17 | | `vip_bad` | 12 |
| `shop` | 37 | | `pots` | 7 |
| `controls` | 29 | | `pots_lost` | 10 |
| | | | `bazaar` | 30 |
| | | | `bazaar_lost` | 16 |

One mistake was found only by reading the code, not by a test: the market held Bholu's head up all the time, so he would not have bent over the Ludo board. It is repaired, and `ludo` checks it now.

Speed, window of 1920 x 1080, level Medium, full resolution, other programs were running beside it:

| Place | At 60 | Slowest 1 % | Without limit | Draws | Triangles |
|---|---|---|---|---|---|
| Start, with Sheru | 58.1 (a run before: 59.6) | 26.9 ms (16.9) | 90 | 311 | 399,000 |
| Lane | 59.9 | 16.8 ms | 84 | 270 | 335,000 |
| Shop | 59.9 | 16.8 ms | 106 | 206 | 250,000 |
| Behind the houses | 59.7 | 16.8 ms | 98 | 305 | 389,000 |
| Market | 59.9 | 16.8 ms | 107 | 168 | 288,000 |

414 MB of memory, about 15 bytes of garbage a picture. Without limit it was 124 to 144 two days earlier; draws and triangles are nearly the same, so most of the difference is probably the busy laptop, but that was not proved.

## Results, 30 December 2026

Linux, Intel i5-1235U with Iris Xe graphics. Seed 3 of every test (and 4 of `walk`, `talk`, `shop`) ran on the final state; the other seeds ran the same day, before the last change to plants and picture effects. After the shopkeeper got his lines (evening of the same day) the editor tests, seed 3 of every test and 4 and 5 of `shop` ran again; the last change after that was only the camera at the shop, followed by `shop` 3 and 5. That time the speed was not measured again.

Late in the evening Sheru and his mission came. After that the editor tests, seed 3 of every test, `race` 4 and 5 and the speed ran again, all on the final game; only the test `race_lazy` was added after them.

| Test | Seeds | Checks | Result |
|---|---|---|---|
| Editor tests | | 23 | all pass |
| `walk` | 3, 4, 5 | 28 each | pass |
| `talk` | 3, 4 | 20 each | pass |
| `mission` | 3, 4 | 22 each | pass |
| `matka` | 3, 4 | 38 each | pass |
| `drive` | 3, 6 | 21 each | pass |
| `ludo` | 3, 5 | 16 and 18 | pass |
| `shop` | 3, 4, 5 | 37 (4: 36) | pass |
| `sheru` | 3 | 11 | pass |
| `race` | 3, 4, 5 | 24 each | pass |
| `race_lazy` | 3 | 7 | pass |
| `controls` | 3 | 29 | pass |
| `porch` | 3 | 3 | pass |

### Speed

Window of 1920 x 1080, level Medium, full resolution. "Without limit" shows how much room is left.

| Place | At 60 | Slowest 1 % | Without limit | Draws | Triangles |
|---|---|---|---|---|---|
| Start, with Sheru | 59.8 | 16.9 ms | 144 | 309 | 400,000 |
| Lane | 59.9 | 16.8 ms | 124 | 267 | 334,000 |
| Shop | 59.9 | 16.9 ms | 139 | 206 | 250,000 |
| Behind the houses | 59.7 | 16.9 ms | 129 | 272 | 346,000 |

About 419 MB of memory, 10 to 140 bytes of garbage a picture. Before Sheru came it was 132 to 153 without limit, and 411 MB. The race itself was not measured. A run some hours earlier, with nearly the same build, held 60 just as well but reached only 96 to 110 without limit: a laptop is not equally fast at all times.

### Pictures

`godot_vs_unity.png` shows the same place through the same lens, above from the Godot version, below out of the running Unity game. It led to four corrections:

| Seen | Reason | Now |
|---|---|---|
| ground and grass soft | the shapes did not say how large their picture lies on them, so streaming loaded too small a one | repaired, and a test looks after it |
| far trees soft | their picture was cut from 4096 to 1024 pixels on import | full size |
| no electric wires | their list of triangles was empty | they are back |
| colours pale, the white shirt flat | contrast was applied in the wrong place; shade was lit by the ground only | colours fitted to the Godot picture, shade lit by the sky |

What still differs: shadows on the ground are a little darker than in Godot, and far trees stand a little less close together.

### Faces

The close pictures of Sheru showed a mistake that Sapuwa had, too: "sad", "scared" and "laugh" moved the jaw, but not the eyes and brows. Every movement in the character files also held a zero for every face shape, and Unity wrote these zeros over the look in every frame. The zeros are now taken out on import, so both faces show their looks in full, also in the older talks.

### Android build

`Builds/Sapuwa.apk`, 170 MB (155 before Sheru), built without errors: 64-bit ARM, Android 8 to 16, fit for phones with 16 KB memory pages, asks for no internet and no other permission of the phone, signed with a debug key. **It has not been installed on a phone yet.**

## Not tested

- **A real phone.** No phone was connected. Frame rate, heat, battery and memory on Android are unknown until then.
- **Fingers on glass.** The robot sends real touch events, but how the controls feel can only be judged by hand.
- **Phones with OpenGL ES** instead of Vulkan, and very small or very wide screens.
- **How hard the race, the pots, the ride and the market are for a person.** The robot plays without a mistake; whether it is fun or too hard has to be played.
- **The temporary voices by ear**, above all the 107 of missions 5 to 8. Loudness and length are measured (they differ by about 2 dB); whether every word sounds right has to be heard.
- **Sound by ear on a phone speaker.**
