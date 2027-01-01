# Game design

What the game is, and the numbers to turn when it should be easier or harder. How things are built: [README.md](README.md).

## The idea

Sapuwa, a snake with a white shirt and a big mouth, wants to be the hero of the village. Everybody needs help, nobody asks for it nicely. Small jobs, funny mishaps, and friends made on the way. Nobody is ever really bad, and nobody dies: who fails hears a joke and tries again.

## The story

| Chapter | Missions | What happens |
|---|---|---|
| 1 Gaon Ka Hero | 1 to 3 | Water, pots, Ludo. Sapuwa meets Bholu and learns to walk, drive and play |
| 2 Sheru Bhai Aaye | 4 to 7 | A lion in a white suit arrives. First a rival, then a passenger, then a friend |
| 3 Bazaar Mein Bawaal | 8 to 11 | Bholu in the market, Dada's lost diary, fifty laddoos, and who took the money for the fair? |
| 4 Gaon Ka Mela | 12 | The whole village on one stage. Bholu becomes the hero of the village, Sapuwa gets the garland |

After the last mission the village stays open: everything can be done again.

## What keeps somebody playing

| | |
|---|---|
| Missions again | the journal starts any finished mission once more, for half the money |
| Bonus | missions 2, 5, 6, 8 and 9 to 12 pay more to those who play them well |
| 30 marbles | all over the village, all within reach on foot; the journal says how far the nearest one is |
| 6 things to wear | in the tin trunk beside the string bed; three are bought, three earned |
| 16 achievements | money for each, once |
| Shop, Ludo, riddles | any time |

## Missions 9 to 12 in numbers

| Mission | What to do | Numbers, at the top of the script |
|---|---|---|
| 9 Udhaar Ki Diary | catch eight pages that fly off when he comes near, then decide: give Sheru's pages to Dada, or sell them to Sheru for ₹50 | `MissionDiary.cs`: a page flees at 4.3 m/s for 1.5 s and rests 1.3 s |
| 10 Laddoo Express | drive through eight rings with fifty laddoos, Bholu behind | `MissionLaddoo.cs`: he bites two every 1.1 s within 3.2 m; the horn stops him for 1.3 s, every 7 s; 35 left = bonus |
| 11 Chanda Chor Kaun? | three clues in any order, then name the thief | `MissionChanda.cs`: a wrong name costs ₹10; none wrong = bonus |
| 12 Gaon Ka Mela | fetch Sheru from the water tank in time, then the stage | `MissionMela.cs`: 30 s; 40 % left = bonus |

The choice in mission 9 is remembered. It changes what is said, never whether the story goes on.

## Things to wear

Sapuwa begins as he is: shirt, trousers, gold chain. Nothing is ever put on him without the player, with one exception: the garland at the end of mission 12 is handed over on the stage. Everything can be taken off at the trunk. One thing for each place.

| Thing | Place | How |
|---|---|---|
| Laal Topi | head | ₹60 |
| Kesariya Pagdi | head | ₹150 |
| Kaala Chashma | eyes | ₹120 |
| Dada Ka Gamchha | neck | for the honest one in mission 9 |
| Gende Ki Maala | neck | mission 12 |
| Kancha Haar | neck | all 30 marbles |

## Rules for new missions

1. Something new to do in every mission, not only a new place to walk to.
2. Failing costs half a minute at most, and is funny.
3. The goal is one short line in English; everything spoken is Hinglish in Latin letters.
4. A mission needs nothing that has to be bought.
5. What is only talk on the way may always be interrupted by what matters.

## Milestone 6: the plan (1 January 2027, nothing of it is built yet)

Twelve new missions, so **24 in all**, and things to do again and again. Each stage is playable, tested and measured before the next begins. Limits for every stage: no level slower than now, and every new place is loaded only while one is there, so the village stays as light as it is.

| Stage | Place | Missions | To do again and again |
|---|---|---|---|
| 6a | Village | 13 Village Grand Prix: three laps in the rickshaw against Sheru on the thela. 14 Murgi Pakdo: Dada's hens are loose | Race cup: three ways, bronze, silver, gold, best times kept. Hen catching against the clock |
| 6b | Market with sellers | 15 Ek Din Ka Seth: run a stall for one day. 16 Nakli Maal: who sells false gold chains? | Bargaining at every stall; selling shift with a best day; weekly wrestling of words with the sellers |
| 6c | Small town | 17 Pehli Savaari: taxi work begins. 18 Picture Abhi Baaki Hai: the film reel must reach the cinema. 19 Band Baaja Bholu: a wedding procession | Taxi rides with tips, other vehicles on the road, parcel rounds |
| 6d | City | 20 Shehar Mein Sheru: he is lost and will not admit it. 21 Lift Band Hai: a delivery up the building. 22 Bada Muqabla: the talent show | Rush-hour delivery, rooftop run against the clock |
| 6e | Jungle | 23 Jungle Ka Raaz: riddle stones and an old map. 24 Asli Sher Kaun?: Sheru has to be brave, the finale | Treasure of the day, animals to find for the journal |

Yamraj is **not** in this list. The PDF wants him approved by the user first.

People who walk about: simple villagers made by ourselves, few at a time (six on old phones), one script for all of them. The user sees a picture of them before they go into the game.
