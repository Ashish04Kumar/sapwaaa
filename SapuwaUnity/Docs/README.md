# Sapuwa in Unity

Unity 6000.7.1f1, URP, Android first. Converted from the Godot 4.8 project; that project was only read, never changed.

## Play it

1. Unity Hub > Add > project from disk > this folder (`SapuwaUnity`).
2. Open `Assets/_Game/Scenes/Village.unity` and press Play.

| | Touch | Keyboard | Gamepad |
|---|---|---|---|
| Walk, run, drive | joystick, bottom left | WASD | left stick |
| Sprint | a light pull walks, past the ring he runs, a long pull up to the lock sprints; let go there and he keeps sprinting | Shift | press the left stick |
| Look round | drag on the free part of the screen | mouse drag | right stick |
| Talk, pump, sit, drive, buy ... | button, bottom right | E | A |
| Horn | HORN | H | X |
| Journal: story, missions again, collection, achievements | book, top right | | |
| Move the controls, size of writing | gear, top right | Esc | |

## Where things are (`Assets/_Game`)

| Folder | What |
|---|---|
| `Data/` | words, missions, prices, mouth timing: plain JSON, made to be edited |
| `Audio/voice/` | `generated/` = temporary voices, `custom/` = your own recordings (all 216 lines of Sapuwa and all 94 of Sheru are here; all of Chunni Dada and Sarpanch Amma still have temporary voices; `DataBuilder.KeepFitted` saved their mouth timing in `Data/performance`) |
| `Scripts/` | the game, one folder for each part (Player, Dialogue, Missions, Vehicles, Ludo, Shop, UI ...) |
| `Editor/` | the menu "Sapuwa", which builds the village, the cast, the light and the phone build |
| `Tests/` | `Edit/` = rules and content, `Play/` = a robot that plays the game by touch |

## After a change

Everything in the scene is made by the menu **Sapuwa**, so nothing has to be placed by hand again.

| You changed | Run |
|---|---|
| a word, a price, a mission, a voice | Sapuwa > 7 Words, voices, missions |
| a character, a prop you can use, the screen | Sapuwa > 8 Cast and screen |
| a texture or `materials.json` | Sapuwa > 2 Materials |
| houses, ground, trees | Sapuwa > 3 to 6, in that order (the light takes some minutes), then 8 |

## Your own voice

1. Look up the id of the line in `Data/dialogue/*.json`, for example `SAP_BULL_001`.
2. Save the recording as `Audio/voice/custom/<id>.wav` (`.ogg` and `.mp3` work too).
3. Run Sapuwa > 7. The recording replaces the temporary voice. Mouth, words, looks and gestures are fitted to its speed and pauses. No script has to be touched.

Delete the file and run it again to get the temporary voice back.

## New lines

1. Write the line into `Data/dialogue/*.json`: `text` is the subtitle, `say` the same words in Hindi letters, both with the same number of words.
2. `~/.local/opt/gamedev/voice/venv/bin/python Tools/voice/make_lines.py SAP_M08_001 SHR_M08_001` makes a temporary voice and the mouth timing. Always name the new lines: without names it goes through all lines and can replace mouth timing that was fitted to your own recordings.
3. Run Sapuwa > 7.

The file can also say how a talk behaves:

| Key | What |
|---|---|
| `rank` | for all talks of the file: `ambient` (small talk), `interaction`, `mission` or `story`. A higher rank ends a lower one that is only said on the way |
| `rules` | for one talk: `rank`, `cooldown` (seconds before it may be said again on the way), `patience` (seconds it waits for its turn, then it is left out) |
| `choices` | answers to choose from: two or three, each with a `label` and the talk that follows (`then`). A version of a talk ends with `"?name"` to ask it |

Versions of a talk come in the written order first, then shuffled, never the same twice running.

**Correcting a performance:** Sapuwa > 9 Performance preview. Choose a line, press space, and the character says it. Drag a word to its sound, change looks and gesture, move the mouth against the voice or let "Align" do it, then Save. Picture: [performance_preview.png](performance_preview.png).

**All lines in one table:** [voice_manifest.csv](voice_manifest.csv) shows for every line whether its voice is final, temporary or missing. It is written by Sapuwa > 7.

**Faces beside the words** come from the characters themselves: Sapuwa > 10 Faces for the subtitles, after a new model, then 8.

Who speaks: Sapuwa, Bholu (sounds only), Chunni Dada the shopkeeper, Sheru, and Sarpanch Amma, who is only heard: from the loudspeaker on the pole.

**Chunni Dada** is Chunnilal, over seventy, warm and teasing, has seen everything. In a paan there is "chuna" (lime), and "chuna lagana" also means to cheat somebody, hence the name. He gives no credit, as the board on his shop says, and calls Sapuwa "beta". When a mission has something to say, he stops talking.

**Sheru** calls himself Sheru Bhai: a lion in a white suit who thinks the village has been waiting for him. Vain about his hair, says "beta" to everybody, has an excuse for everything and is a friend in the end. He looks over his sunglasses when he does not believe something: that is the look `peer`, which only he has. Without a mission he stands with folded arms by the first house and can be talked to from the start.

## Missions

| | Title | From | Opens after | Reward |
|---|---|---|---|---|
| 1 | Bholu Ki Pyaas | Bholu | | ₹50 |
| 2 | Matka Express | the letterbox | 1 | ₹90, and ₹20 more if a pot is left over |
| 3 | Ludo Ka Raja | the Ludo table | 2 | ₹60 |
| 4 | Sher Ki Race | Sheru | 3 | ₹80 |
| 5 | Chashma Gayab | Sheru | 4 | ₹60, and ₹20 more for who finds Bholu without Dada's hint |
| 6 | VIP Savaari | Sheru | 5 | ₹90, and ₹30 more if his hair is still good |
| 7 | Matka Phod | Sheru | 6 | ₹100 |
| 8 | Bazaar Mein Bholu | Chunni Dada | 7 | ₹120, and ₹30 more if half of the vegetables are left |
| 9 | Udhaar Ki Diary | Chunni Dada | 8 | ₹100, and ₹30 more for the honest one (₹50 from Sheru for the other) |
| 10 | Laddoo Express | the loudspeaker | 9 | ₹110, and ₹30 more if 35 laddoos are left |
| 11 | Chanda Chor Kaun? | the loudspeaker | 10 | ₹130, and ₹20 more without a wrong guess |
| 12 | Gaon Ka Mela | the loudspeaker | 11 | ₹200, and ₹50 more if there is time left |

What happens in them, the chapters and the numbers to turn: [GAME_DESIGN.md](GAME_DESIGN.md). A finished mission can be started again in the journal (`Missions.Repeat`) for half the money.

**Sher Ki Race:** from the chalk line to the red flag and back. Sheru starts at "two", stops on the way because of his hair, and dances before the line if nobody is near. Who sprints on the way out wins, who only runs loses by about three metres. After every lost race his hair takes 0.3 seconds longer, three times at most. The numbers are at the top of `Scripts/Missions/MissionRace.cs` (`Fast`, `HairAt`, `HairFor`), his way is `MakeRace` in `Editor/CastBuilder.cs`.

**Chashma Gayab:** Sheru's sunglasses are gone. The string bed, the pump and Dada are clues; Bholu wears them and wants hay for them. Who looks around finds him at once. `MissionGlasses.cs`.

**VIP Savaari:** Sheru in the back of the rickshaw, three stops in chalk rings, HORN at the last one. Knocks and more than 9 m/s cost hair (the bar); when none is left he walks home. `MissionRide.cs` (`Windy`, `Good`).

**Matka Phod:** five stones each at the pots on the wall. The ring swings by itself, one tap throws. If both hit equally often, each throws once more. `MissionPots.cs` (`Wide` = how near is a hit).

**Bazaar Mein Bholu:** the sellers of the small market are at lunch and Bholu eats. SHOO him from stall to stall; the fourth one sells chillies, then he needs water from the pump. Sheru gives orders from the top of a cart. If everything is eaten, Dada sends us again. `MissionBazaar.cs` (`Hunger`, `Good`, `Trot`).

**The market** stands in the east of the village (`Layout.Market`). Its models come out of `Tools/blender/bazaar.py`, its Hindi signs out of `bazaar_text.sh`; `Editor/CastBazaar.cs` puts everything in place. The gate has posts, so the rickshaw stays outside.

**The fair** (loudspeaker, stage, pages, laddoos, money box, marbles) comes out of `Tools/blender/mela.py` and `mela_text.sh`; `Editor/CastMela.cs` puts it in place. The stage stands from the end of mission 11.

**The clothes** come out of `Tools/blender/wear.py`, which lays them on Sapuwa's standing body (`CastBuilder.WriteDummy` writes that body). `Editor/CastWear.cs` ties them to his bones, `Scripts/Props/Wardrobe.cs` is the trunk. Names and prices are in `Data/story.json`. After a new model of Sapuwa all three steps have to be done again.

**Chapters and achievements** are in `Data/story.json`. An achievement counts something that `Save.Count` counts anyway (`Scripts/Story/Deeds.cs`).

## Papers

`PDF_COMPARISON.md` = what the PDF asks for and what is there. `TESTING.md` = what was tested and what was not. `ATTRIBUTION_AND_LICENSES.md` = where everything comes from.

## Phone build

Sapuwa > Build > Android APK writes `Builds/Sapuwa.apk` (64-bit ARM, Android 8 or newer). It is signed with a debug key and is called "Sapuwa (internal)": the public name and the release key are still to be decided.
