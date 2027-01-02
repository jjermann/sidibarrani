# Glossary

One word for one thing, in the code as in the documents. The left column is what people read in the app.

| In the app | In the code | What it is |
| --- | --- | --- |
| Startseite | start page | The two ways into a game, alone and with friends, and the tables that are shown there. Each half has one |
| | half | The app has two at one address: the *offline half*, stored on the device, which needs no server and is for one person, and the *online half*, always fresh from the server, for playing with friends. Called so as in other games: what separates them is where the tables run. One tap leads from each to the other |
| Tisch | `Room` | Four seats with their settings and the running game; it has a code and a link. Others can come if it *is shared*; a game alone has a table that is not |
| (the table itself) | `Table` | What one sees of a running game; "to clear the table" is to put a full trick away |
| Platz | `Seat` | One of the four places, 0 to 3 in playing order; `Place` is the same seen from the own one: Me, Right, Partner, Left |
| | `Holder` | The person a seat belongs to; without one it is free ("frei") |
| KI | `Ai` | Plays on a free seat, and *stands in* ("einspringen") for a person who is away |
| weg, nicht da | not `IsPresent` | Not connected, or silent for so long that the table no longer waits |
| Auf der Startseite zeigen | `IsListed` | Whoever opens the app finds the table; otherwise only its link and its code lead there |
| Stärke der KI | `AiLevel`, `AiSettings` | How much it thinks before it answers, and how careless it is; for all AIs of a table or for each seat |
| | first sight | What an AI makes of a round without thinking: what every answer promises, and who holds the hidden cards |
| | guess | One way the hidden cards could lie; an AI that thinks lets many of them go on to the end of the round |
| | stranger | Somebody one has no agreements with: a bid means to them what it says, and no more. For the AIs, who have practised together, every person is one; in the training also an AI that has learned apart |
| Spiel | game, `GameState` | Rounds until a team reaches the target |
| Spiel läuft | `IsPlaying` | From the first deal until a team has won, or nobody has a seat any more. Meanwhile nobody sits down, and the rules stay |
| Runde | `Round` | One deal, from the first bid to the last trick |
| Gebot | `Bid` | A number of points and a game type |
| Herz, Schaufel, Ecke, Kreuz, Obenabe, Undenufe | `GameType` | A suit as trump, or no trump with the high or the low cards winning |
| Rosen, Schilten, Schellen, Eicheln; Under, Ober, Banner | `Hearts`, `Spades`, `Diamonds`, `Clubs`; `jack`, `queen`, `10` | What suits and cards are called with Swiss cards. The code has one name for both |
| (above, in the middle) | `Contract` | The highest bid so far, later what is played: by whom, and whether it is doubled |
| Passen | `Pass` | Not bidding |
| Mit 2 KI starten, Bereit, Weiter, Nochmals spielen | `Ready` | Wanting to go on |
| Nichts sagen | `Nothing` | Not calling a Sidi or Barrani when asked; the others do not learn of it |
| Sidi, Barrani | `Sidi`, `Barrani`; both: `Doubling` | Doubling by the opponents, redoubling by the bidding team |
| | call | What everybody hears in the bidding: a bid, a pass, a Sidi, a Barrani |
| | `Answer` | Anything a seat can say or play, as a number: a call, "nothing" or a card |
| | command, `RoomCommand` | Anything a person can do at a table: sit down, answer, change a setting, leave |
| Stich | `Trick` | Four cards; it is *full* until somebody puts it away ("wegräumen") |
| ausspielen | to lead, `PlaysFirst` | Playing the first card of a trick, or of the round |
| Match, General | `Match`, `General` | All nine tricks by one team (257), by one player alone (500) |
| Puur, Näll | jack and nine of trump | The two highest trumps |
| Kartenpunkte | card points | What the cards of the tricks count |
| Zählhilfe | counting aid; `CountAlong`, `CountScreen` | The table counts card points and trumps for everybody who sits there |
| Trümpfe übrig | `TrumpsLeft` | How many trumps nobody has played yet, those in the own hand too |
| geschafft, nicht mehr zu schaffen | `IsMade` | Whether the bidding team has the points of its bid, or can no longer get them. Where the table counts along, the bid above has a *mark* from then on: a check, or its number is crossed out |
| Geschrieben | written, `Score` | What a round adds for each team, after bid and doubling |
| Stand | `Score` of the game | The sum of all rounds |
| Regeln: Hausregeln, Offiziell, Eigene | `RuleSet`; its name: `RulePreset` | The settings of the game, defined in `rules.md` |
| Tempo | `Pace` | Speed of the table and how a trick goes, and in the code also the counting aid; no rule of the game |
| Kartenbild | deck | The pictures of the cards; each person picks their own, and the names and symbols of the suits follow |
| Einstellungen | own settings | What concerns only one person: name, sound, deck, and what their new games begin with: rules and strength of the AIs. It stays in this browser |
| Für alle am Tisch, Nur für dich | | The two parts of the menu in a game |
| Über | about | Where the pictures of the cards come from, and under which licence |
