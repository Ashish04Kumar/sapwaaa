# Sapuwa (Unity): handover, 1 January 2027

For the next Claude who continues this game. Read this first, then `SapuwaUnity/Docs/README.md`.

The base folder (called BASE below) is the one this file is in. On 1 January 2027 the user had it put into
`/home/bs/Documents/Sapuwa/`

Before that, everything was in
`/home/bs/.config/Claude/scratch-workspaces/e61e1a7d-31d3-4026-846c-6428460f70b8/971a2c58-1f68-8170-8000-0a20d5a30f57/scratch-2026-12-30-f6e593/`

Work only in the new folder. The old one stays as a second copy, with one thing to watch: the session that makes the voices still works there, so the 8 missing lines of Sheru will probably appear in the old `VoiceLab/takes/sheru_missions/`.

| Path in BASE | What it is |
|---|---|
| `SapuwaUnity/` | The Unity project. Unity 6000.7.1f1, URP, Android |
| `SapuwaUnity/Builds/Sapuwa.apk` | Last good APK, 1 January 01:48, 187 MB. Missions 1 to 8 and milestone 3. Nothing of milestone 5 |
| `SapuwaUnity/Docs/` | README, TESTING, PDF_COMPARISON, ATTRIBUTION_AND_LICENSES, voice_manifest.csv, pictures |
| `Sapuwa_Android_Game_Claude_Master_Prompt_v2.pdf` | The plan (text: `handover/pdf_v2_text.txt`; story lines 112-232, milestones lines 316-346) |
| `VoiceLab/` | Where the final voices are made. Belongs to another session. The secret keys (`keys.env`) were not copied here; they are only in the old folder. Never open or copy them |
| `handover/` | Helper scripts, word generators, and `before_m5/`, the source before milestone 5 was begun |

**Git:** the base folder is a repository, remote `git@github-personal:Ashish04Kumar/sapwaaa.git`, branch `main`, and it is public. `github-personal` is the user's personal key in `~/.ssh/config`; plain `github.com` is their office account and must not be used. Name and a no-reply address are set for this repository only. Commit or push only when the user asks.

Not on GitHub, only on this computer (see `.gitignore`): the secret keys, `Library/`, `Builds/` with the APK (files over 100 MB are refused), trial takes of the voices, and the shopkeeper's model. His creator and licence are unknown, so he was kept off a public page. A fresh clone therefore has no shopkeeper until `Art/Characters/dadaji/` and `Art/Generated/dadaji*` are copied in.

The old Godot game is the original and is strictly read-only:
`/home/bs/.config/Claude/scratch-workspaces/390fde78-b023-400c-85f7-601fc2a5bc04/30075e06-6ad5-4701-adad-4fede26c5e2b/scratch-2026-12-28-343173/`

## Done, stuck, open

**Done (in the APK)**
- The whole Godot game in Unity: village, Sapuwa, Bholu, Chunni Dada, auto rickshaw, Ludo, shop, controls
- Missions 1 to 8, with Sheru and the bazaar
- Milestone 3: ranks and queue of talks, answers to choose, Dada's riddles, faces beside the words, preview window for performances
- Final voices: 66 lines of Sapuwa, 17 of Sheru

**Stuck or cut off**

| What | Why | Who or what moves it on |
|---|---|---|
| Temporary voices of the 143 new lines | The app closed during the run; 0 were made | Run the command under Voices again |
| 8 lines of Sheru (mission 7) | Not made yet; Gemini gives only a few free requests a day | The VoiceLab session, or `sheru_missions.py`, group 4 |
| A new APK | Milestone 5 is half built; an APK now would have missions that cannot be played | Finish milestone 5 first |
| Editor tests: 1 of 39 fails | Only because those 143 voices are missing | The first row |

**Ready, but not put in:** 91 final voices for missions 5 to 8 (49 Sapuwa, 42 Sheru).

**Open:** the rest of milestone 5, all of milestones 6 and 7, final voices for Chunni Dada and Sarpanch Amma, and a test on a real phone.

## What the user wants

Their own words:

- "you do not have to modify anything apart from the folder, apart from the file which I will give."
- "Do not overwrite existing files or restructure my Unity project without explaining the proposed changes first."
- "you have to keep the same vibes of games dialouges and all."
- "compleet kro isse"
- The shopkeeper's licence: "licencne choro vo jane do age baato". Left alone until they want to release.
- They worry that the game ends too soon ("बहुत जल्दी खत्म हो जाएगा गेम"). They were promised that milestones 5 and 6 put length first: more missions, and things that can be played again and again.

Passed on by the other session as the user's words, not typed here: build everything in the PDF in its own order, without asking what comes first.

They write Hinglish and are answered in Hinglish. They asked that existing lines stay as they are; new lines are original, in the same comic village tone.

## Milestones of the PDF

| No. | Content | State |
|---|---|---|
| 1, 2, 4 | Base, characters, village with missions | Done |
| 3 | Talks with ranks and queue, answers to choose, faces beside the words, preview window | Done, in the APK |
| 5 | Chapters, journal, unlocks, collectibles, achievements, outfits, story to the finale | Begun, see below |
| 6 | Races and competitions, market with sellers, people who wander, then town, city, jungle with real activities | Not begun |
| 7 | Main menu, pause, settings (volumes, sensitivity, left-handed, graphics, language, subtitles, vibration, text size), music, credits, missing documents, full tests, APK | Not begun |

Missing documents: GAME_DESIGN, CHARACTER_BIBLE, DIALOGUE_BIBLE, AUDIO_PIPELINE, ASSET_IMPORT_GUIDE, ARCHITECTURE.

Checked with the final code of milestone 3: 39 of 39 editor tests and all play tests passed. Not checked: a real phone, how hard the missions are for a person, and the speed after milestone 3 (before it: 60 FPS on this computer).

## Milestone 5: exact state

**Written**
- `Data/dialogue/`: m09, m10, m11, m12, `amma.json` (Sarpanch Amma, only heard from a loudspeaker), `things.json` (marbles, clothes)
- `Data/missions/`: M09 Udhaar Ki Diary, M10 Laddoo Express, M11 Chanda Chor Kaun?, M12 Gaon Ka Mela; every mission has a `tale` for the journal
- `Data/story.json`: 4 chapters, 16 achievements, 6 things to wear
- `Scripts/Save/Save.cs`: counts with an event, marbles, clothes. Old save games should still load (only new fields); not tested yet
- `Scripts/Missions/Missions.cs`: `Started`, and `Repeat(id)` to play a finished mission again for half the money
- `Scripts/Story/Feats.cs` (achievements) and `Deeds.cs` (counts horns, knocks, metres, purchases)
- `GameData.cs` and `DataBuilder.cs` read the new data
- All words come from `handover/words_m5.py`. Running it again overwrites these JSON files

**Checked:** it compiles. Editor tests 38 of 39; the one failure is "AMA_VIL_001: no voice".

**In between right now:** that test run also rebuilt `GameData.asset`, so it lists 12 missions while the new ones have no voice and no scene. Do not build an APK before this is finished. To go back to milestone 3, restore the source from `handover/before_m5/` (Data, Scripts, Editor, Tests, Docs).

**Still to do, in this order**
1. Put in the 91 final voices (see Voices).
2. Make temporary voices for the 143 new lines in `handover/ids_m5.txt`. The run was cut off when the app closed: 0 were made.
3. Connect what is written:
   - `Game.Awake`: call `Feats.Begin(data.feats)` after `Missions.Begin`. In `Feats.Begin`, remove the handler from `Save.Counted` before adding it, or it counts twice when the scene is loaded again.
   - Put `Deeds` into the scene in `CastBuilder`.
   - Count `paheli` (right answer in `VillageShop.Riddle`), `poor` (not enough money in the shop) and `talk_sheru` (`Sheru.Chat`).
   - MissionRide, MissionPots, MissionBazaar: set `_tried = false` after completing, and MissionRace `_lost = 0`, or a replay starts with the "again" talk.
4. Models: loudspeaker on a pole, box of laddoos, money box, paper pages, stage of the fair, tin trunk, clothes. Pattern: `Tools/blender/bazaar.py`.
5. Scenes of M09 to M12. Goals the data already names and the scene does not have: `dada_diary`, `page`, `bhompu`, `laddoo_load`, `laddoo_ring`, `laddoo_end`, `clue`, `m12_sheru`. Give the new mission classes an execution order after 150, because whoever sets `sheru.spot.instead` or `bull.spot.instead` last wins.
6. Journal (button beside the gear; chapters and replay, collection, achievements), toast for an achievement, 30 marbles, trunk with clothes beside the string bed, chapter title cards.
7. Tests: mission count 8 becomes 12 (`ContentTests.cs:47`), Sarpanch Amma as a speaker with a face, play tests for M09 to M12, journal, replay and old save games. Then speed test, documents with GAME_DESIGN, APK.
8. Small: `Editor/Performance/Portraits.cs`, rename the menu "Sapuwa/6 Faces for the subtitles" to "Sapuwa/10 ..." (6 is used twice; the documents already say 10).

## Voices

`Docs/voice_manifest.csv` lists every line with its state: final, temporary, missing or sound. In the game the files are in `Assets/_Game/Audio/voice/custom/` (final) and `.../generated/` (temporary). Mouth timing is in `Data/performance/<id>.json`.

| Who | Final voice | Lines |
|---|---|---|
| Sapuwa | Made | 66 in the game, 49 more ready |
| Sheru | Made | 17 in the game, 42 more ready, 8 not made yet |
| Chunni Dada | Not made, only temporary | all |
| Sarpanch Amma | Not made, temporary one not yet run | all |
| Bholu | No voice: recorded cow sounds (Freesound, CC0, see the licence list) | 9 sounds |

**How Sapuwa's final voice was made** (`VoiceLab/maya/`, `VoiceLab/maya_missions/`)
1. The voice was designed from a written description with Google Gemini TTS (voice design): `voice_656q85xc25gu`, spoken by `gemini-3.8-flash-lite-tts`, style "cheeky, playful, light relaxed voice, slow pace".
2. Then treated: tape speed 1.24, pitch swings 20 % smaller, equaliser. All values are in `VoiceLab/voice_final.json`. The user approved this on 30 December 2026.
3. A sample of 5.2 seconds of the approved voice is `VoiceLab/maya/reference.wav`.
4. The lines themselves are spoken by Maya 2 (`maya-research/maya2-native`), which copies that sample, in a private Kaggle notebook with a free T4 card: 6 takes of every line (`speak.py`, `run_on_kaggle.sh`; missions: `maya_missions/run.sh`).
5. `pick.py` keeps the take with the right words, the nearest voice and a pitch near 218 Hz, and sets the loudness to -17 LUFS.
6. The 66 files in the game are byte for byte those in `VoiceLab/maya/chosen/`.

**How Sheru's final voice was made** (`VoiceLab/sheru_lines.py`, `sheru_missions.py`, `sheru_final.json`)
1. Gemini voice design, voice 3 of round 1: `voice_ynlqefrqpqxa`, spoken by `gemini-3.8-flash-tts`.
2. Style: "hardcore macho tough guy, blunt and firm, short clipped words, normal brisk talking speed, never stretching or drawling a word, deadpan swagger".
3. No change of pitch or sound, by the user's decision of 31 December. Lines of one mood are spoken together, then cut apart, and long silences are shortened.
4. The 17 files in the game are byte for byte those in `VoiceLab/takes/sheru/`.

Gemini allows only a few free requests a day. According to the notes in `voice_final.json`, Sapuwa's designed voice only works with a key of the first Google project.

**How the temporary voices are made** (on this computer, no internet): Kokoro-82M v1.0, Apache 2.0, `SapuwaUnity/Tools/voice/make_lines.py`, which also writes the mouth timing.

| Who | Kokoro voice | Speed | Effect |
|---|---|---|---|
| Sapuwa | `hm_omega` | 1.04 | none |
| Chunni Dada | `hm_psi` | 0.92 | deeper, trembling: older |
| Sheru | `hm_psi` | 0.98 | deeper, more bass |
| Sarpanch Amma | `hf_beta` | 0.97 | loudspeaker: no bass or height, rough, echo. Written, never run or heard |

From `SapuwaUnity/`, always with the new ids only, or timing fitted to final voices can be lost:

```bash
~/.local/opt/gamedev/voice/venv/bin/python Tools/voice/make_lines.py $(cat ../handover/ids_m5.txt)
```

**Putting in the 91 final voices that are ready**
1. Sources: `VoiceLab/maya_missions/chosen/SAP_*.wav` (49) and `VoiceLab/takes/sheru_missions/SHR_*.wav` (42). Files that begin with `_` are not lines.
2. Copy them into `Assets/_Game/Audio/voice/custom/`. Leave the temporary ones where they are; the fitting needs both.
3. Run `DataBuilder.Run`, then `DataBuilder.KeepFitted`. All 91 files in `Data/performance` must then say `"voice":"custom"`.
4. Only then move the temporary files of these 91 ids to the trash (`gio trash`) and run `DataBuilder.Run` again. The game data must stay the same.
5. Run all tests: the lengths differ, so look at everything timed to a line.
6. Never copy again over a line whose timing is already kept; it would only be stretched.

Not made yet: SHR_M07_040, 041, 042, 050, 060, 061, 070, 071 (promised for the afternoon of 1 January). They keep the temporary voice until then. Also without a final voice: the 42 lines of milestone 3 (`handover/ids_m3.txt`) and the 143 of milestone 5.

**Open:** the licence list `Docs/ATTRIBUTION_AND_LICENSES.md` does not mention Gemini TTS or Maya 2. Their terms for a published game were not checked here.

## Tools

In `handover/`. Output goes to `handover/work/`. `edit.sh` was run from its new place; the other copies were only checked for syntax.

| Command | What it does |
|---|---|
| `./u.sh <log> <Class.Method> [-buildTarget Linux64 or Android]` | One editor job, for example `CastBuilder.Run`, `Build.TestPlayer`, `Build.Android` (about 7 minutes) |
| `./edit.sh` | Editor tests, about 1 minute |
| `./play.sh 170 walk shop:3 talk:3:s` | Play tests side by side with the built test player; `:s` also takes pictures |
| `./sheet.sh <out> <width> <columns> <pictures without .png>` | Many pictures in one |
| `words_m3.py`, `words_m5.py` | Write dialogue, missions and story data |

- Only one Unity editor may open this project at a time. The user has another Unity project in Documents; leave it alone.
- The scene is made by code: Root "Cast" by `CastBuilder.Run`, root "World" by `WorldBuilder`. Do not change it by hand, and do not bake the light again without need.
- Do not change scripts while a build is running.
- Every public object field of a Sapuwa component in the scene must be filled (test TheSceneIsWhole).

## Left to the user

- Final name of the game, release signing, a test on a real phone
- New character models, also Yamraj, which the PDF wants approved first
- Whether Sapuwa may get clothes (cap, pagdi, sunglasses, gamchha, garland, necklace). The PDF wants the user's approval; they have not been asked yet. The plan keeps his normal look as the default
- The shopkeeper's licence, only if they want to release
