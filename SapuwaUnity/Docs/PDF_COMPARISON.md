# The PDF against the game

State on 1 January 2027, after milestone 5. "Godot" = your old project, "Unity" = this one. Test results are in `TESTING.md`.

| Sign | Meaning |
|---|---|
| ✔ | in the game and tested |
| ◐ | partly there |
| ✘ | not there yet |

## Milestones of the PDF

| # | Milestone | Godot | Unity | What is missing |
|---|---|---|---|---|
| 0 | References and models inspected | ✔ | ✔ | |
| 1 | Prototype: touch walking, camera, one scene | ✔ | ✔ | |
| 2 | Sapuwa with skeleton, face, animations | ✔ | ✔ | |
| 3 | Dialogue slice: voice, subtitles, looks, mouth, voice replacement, preview window | ✔ | ✔ | the preview window is only in Unity |
| 4 | Village slice: 3 missions (Unity: 12), rewards, saving | ✔ | ✔ | |
| 5 | Supporting characters and story chapters | ✘ | ✔ | twelve missions in four chapters, Chunni Dada, Sheru, Sarpanch Amma; some voices are still temporary |
| 6 | Vehicles and side activities | ◐ | ◐ | rickshaw, Ludo, shop and a foot race against Sheru (only in Unity) are done; vehicle races, competitions and collecting are not |
| 7 | Phone optimisation, tests, Android build | ◐ | ◐ | measuring on a real phone, release signing |

So milestones 0 to 4 are complete, and 5 to 7 are begun.

## Feature by feature

| PDF asks for | Godot | Unity | Note |
|---|---|---|---|
| Walk, run, sprint, turn | ✔ | ✔ | sprint lock on the joystick |
| Jump, climb, crawl | ✘ | ✘ | "if suitable" in the PDF; steps up to 39 cm are climbed |
| Joystick, action button, camera drag | ✔ | ✔ | also keyboard and gamepad |
| Moving and scaling the controls, size of writing | ✔ | ✔ | also serves left-handed players |
| Sensitivity, left-handed preset | ✘ | ✘ | |
| Camera that avoids walls | ✔ | ✔ | |
| Interaction: prompt, reach, walking round things | ✔ | ✔ | |
| Subtitles with name, tap to skip | ✔ | ✔ | |
| Several versions of a talk, used in turn | ✔ | ✔ | Unity: after the first round shuffled, never the same twice running, remembered after a restart |
| Portraits, choices, cooldowns, priority classes | ✘ | ✔ | four ranks (small talk, talk, mission, story), a queue, five questions with two or three answers, Dada's riddles |
| Performance preview and correction | ✘ | ✔ | Sapuwa > 9 Performance preview: hear and see a line, move words, looks, gesture and mouth, save |
| Voice manifest | ✘ | ✔ | `Docs/voice_manifest.csv`, written anew with every data build |
| Large dialogue bank (fear, roasts, idle chatter ...) | ◐ | ◐ | 259 lines: 142 Sapuwa, 75 Sheru, 33 Chunni Dada, 9 Bholu |
| Voice by permanent id, own recordings | ✔ | ✔ | Unity fits mouth and looks to the new recording by itself |
| Separate volumes for voice, effects, music | ◐ | ◐ | volumes are set per kind of sound, no sliders |
| Music | ✘ | ✘ | |
| Missions: objective, arrow, distance, failure and retry, reward | ✔ | ✔ | Bholu Ki Pyaas, Matka Express, Ludo Ka Raja; only in Unity: Sher Ki Race, Chashma Gayab, VIP Savaari, Matka Phod, Bazaar Mein Bholu, Udhaar Ki Diary, Laddoo Express, Chanda Chor Kaun?, Gaon Ka Mela |
| Mission journal, chapters, achievements, collectibles | ✘ | ✔ | four chapters, 16 achievements, 30 marbles, every finished mission again |
| Money and a shop | ✔ | ✔ | tea, sweet paan, clay pot |
| Outfits, unlocking | ✘ | ✔ | six things to wear in a tin trunk, three bought, three earned |
| Vehicle: get in, steer, brake, reverse, crash, get out | ✔ | ✔ | auto rickshaw |
| Traffic, other vehicles | ✘ | ✘ | |
| Ludo | ✔ | ✔ | full rules, three-dimensional table |
| NPCs: idle, talk, react | ◐ | ◐ | Bholu, Chunni Dada, who calls, answers and says goodbye, and Sheru, who looks after Sapuwa, does his hair and races; nobody wanders yet |
| Saving, broken file handled, settings kept | ✔ | ✔ | a copy of the last good file is kept |
| Main menu, pause, settings page | ✘ | ✘ | the controls page pauses the game, that is all |
| Graphics low, medium, high | ✘ | ◐ | **new:** three levels and an automatic governor; no page to choose by hand |
| Real-looking materials, light and effects | ◐ | ✔ | glow, light in the skin, ground relief, soft leaf edges, puddles, dust and mud on vehicles, walls and wires, steam, falling leaves. Only the sky is mirrored in water, and there is no fog worked out in the air: both would cost too much on old phones |
| Less work when the phone gets hot | ✘ | ◐ | **new:** written, not tried on a phone |
| Village | ✔ | ✔ | |
| Market | ✘ | ◐ | a small one in the village: six stalls, a gate and the mission "Bazaar Mein Bholu"; no sellers yet, nothing can be bought there, not a place of its own |
| Town, city, jungle, Yamraj | ✘ | ✘ | |
| Sheru | ◐ | ✔ | model, face, voice, talks and the missions 4 to 7; in the old folder only his model |
| Tests that run by themselves | ✔ | ✔ | |
| Icon, splash, final name, signing | ✘ | ✘ | your decision |
| Credits page | ✘ | ✘ | needed before a release |
| Documents | ◐ | ◐ | here: README, ARCHITECTURE, GAME_DESIGN, this file, TESTING, ATTRIBUTION_AND_LICENSES |

## What is better in Unity than it was in Godot

| | Godot | Unity |
|---|---|---|
| Light | all worked out while playing | sun shadows near, everything else baked |
| Drawing | every object by itself | static batching and the SRP batcher |
| Hidden things | 5 boxes placed by hand | baked for the whole village |
| Far away | few levels of detail | levels for characters, houses, trees; far trees are flat pictures |
| Physics | runs all the time | only answers questions, costs nothing while standing |
| Textures | all kept in memory at full size | the same pictures and the same fine packing, loaded as large as the view needs |
| Frame rate | fixed quality | a governor lowers the resolution a little before a frame is lost |
| New voice | a separate Python tool | one menu entry |
| Shopkeeper | not in the game | Chunni Dada behind the counter: calls Sapuwa over, has an answer to everything, hands over, laughs when the money is short |

Look and sharpness side by side: `godot_vs_unity.png`. On this laptop the game holds 60 pictures a second at full resolution, with room to spare (see `TESTING.md`).

## A sensible order from here

1. Try it on a real phone and look at the frame rate.
2. Main menu, pause and settings with volumes, sensitivity and graphics.
3. Clear the licence of the shopkeeper's model (see `ATTRIBUTION_AND_LICENSES.md`); real voices for him and Sapuwa.
4. The first story chapter; Sheru is there for it.
5. The market: sellers and things to buy in the small one, or a bigger one as the second place.
