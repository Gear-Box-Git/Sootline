# Decisions

| Date | Decision | Why |
|---|---|---|
| 2026-12-29 | Godot 4.7.2 (.NET) with C# on .NET 10 | Free licence, Forward+ renderer, Windows export from Linux, real frames in CI-like containers. C# lets the rules live in a fast, engine-free library. 4.8 had only just appeared, so we use the patched 4.7 line. .NET 8 is out of support. |
| 2026-12-29 | Rules in an engine-free, deterministic core | 1,000-race campaigns take minutes, tests need no GPU, and every split-screen view shares one truth. |
| 2026-12-29 | Course = arc-length ribbons with branches | Progress, walls, rescue, rivals and alternate routes all come from one structure. |
| 2026-12-29 | Speedometer shows m/s x 9.2 | Real top speed is 80 to 114 m/s. Laps stay near a minute on 5 km courses and the dial still reads near 900. |
| 2026-12-29 | Shots are a queue of up to three, fired oldest first | "Stack to 3" with two rocket types, without a selection button. |
| 2026-12-29 | "2 s minimum left" on a passed charge means the receiver gets at least 2 s | It stops an unanswerable last-moment pass. |
| 2026-12-29 | Fresh wake settles in about 9 s to a lasting residue | The leader meets calm water by physics alone, with no hidden catch-up. |
| 2026-12-29 | A reflected rocket adds no grudge mark | The shooter was hit by their own shot. |
| 2026-12-29 | Any raised shield within 13 m covers a neighbour | Makes "shield someone" a deliberate, reachable act. |
| 2026-12-29 | Roller crests sit at fixed distances along the course, in sets | Wakes from many craft and laps then add up into ramps a driver can learn. Free-form wakes added up into noise. |
| 2026-12-29 | Craft ride the surface averaged over their skids, with capped landing force and launch speed | Leaps stay between 0.4 and 1.2 s and no landing exceeds about 11 g. |
| 2026-12-29 | Meta numbers live in `Meta/MetaRules.cs` | `Tuning` stays about the race. Scores, scrap and season rules change for other reasons. |
| 2026-12-29 | A race moves a rival at most 2 points either way from their score on the grid | One messy race cannot go from calm to feud. Further hits still scar and are still counted. |
| 2026-12-29 | Vex starts at +1 and Hob at -1 | The first grid already has a rival and a friend in it. |
| 2026-12-29 | Marks are written only when a race is run to its end | Restart is instant and free. Finishing has consequences, even after a missed target. |
| 2026-12-29 | A duel settles the score to 0. The choice is then the new score: fit +3, sell +2, return -2 | "+3" added to an old +4 would always hit the ceiling. This way one more hit after fitting brings the +4 the concept shows. |
| 2026-12-29 | After a duel that rival waits 2 races, and no race straight after a duel ends in another | Without the second rule a rough driver fought a duel after nearly every race. |
| 2026-12-29 | A tied duel leaves the rival at +3 and swaps nothing | One more hit asks for the rematch. |
| 2026-12-29 | Losing a duel settles it at 0. The stake is the rival's own part if Seven has it, else the dearest fitted part, never a starter | Every slot always has a starter, so nobody can be stripped. Walking away counts as a loss. |
| 2026-12-29 | Hits in a duel leave scars but no score | The duel is the settling. |
| 2026-12-29 | Team mates never mark each other, by any means | Shots already pass through them. It also stops partners trading charges for points. |
| 2026-12-29 | Being hit or covered by a rival changes no solo score, but is shown and remembered | The score is their feeling about Seven, not the other way round. |
| 2026-12-29 | A party pair owes in one direction only | Payback clears before it can mark, so tags stay simple. |
| 2026-12-29 | A reflected rocket that hits a debtor counts as payback; otherwise it gives 1 point and no mark | It is a skilful hit, but the shooter started it. |
| 2026-12-29 | Party duels go to the largest debt with a player in it; ties prefer two players, then the latest hit | Two computer rivals must not hold up the evening. |
| 2026-12-29 | A party duel ends at 60 s and whoever is ahead wins. The class goes up if a lap would not fit | The promise of a duel under a minute holds on every course. |
| 2026-12-29 | A tied party duel leaves one mark | It does not repeat at once, and is not forgotten. |
| 2026-12-29 | From the second miss the target eases one place per miss. After 3 misses Marl signs you through. The finale only eases | Nothing blocks the season, and the ending is still crossed on the road. |
| 2026-12-29 | Season ending: 4 or more rivals at +2 and up is feuds, 4 or more at -1 and below is allies, else balanced | Four of seven is most of them. Returning parts is the main road to allies. |
| 2026-12-29 | The next season is one class and one place harder. Parts, scrap and scars carry over; scores halve toward 0 | Old scores matter without deciding the new season. |
| 2026-12-29 | Quick races and practice never touch the season. Party opens every course | Nobody sits out, and nobody loses a friend in a warm-up. |
| 2026-12-29 | Every build is held within 12% of standard. Bars start at 2, 3, 3, 2, 3 | Matches the part card in the concept, and leaves room to grow. |
| 2026-12-29 | Time trials use a standard craft | A time means the same thing in every save. |
| 2026-12-29 | Tables: points, then wins, seconds and so on, then the latest race, then a shared place. Party bonus points are never doubled | Doubling is the reward for carrying a charge home, nothing else. |
| 2026-12-29 | A save from a newer version is never opened or overwritten | An old build must not eat a new save. |
| 2026-12-29 | Less yaw, and walls that cost speed | With the old numbers holding full throttle along the wall was the fastest way round at every class, so no skill was worth learning. |
| 2026-12-29 | A quarter of the Speed stat reaches top speed | One for one, a 6% engine cut 5% off a race and 6% of anything else cut under 0.3%, so engines decided every season race. |
| 2026-12-29 | Grudges move after the race too: a hit not returned -1, being hit more than you hit -1, small grudges left alone -1 | Scores only ever rose, and 65 to 100% of test seasons ended in feuds whatever the style. From +3 up they do not cool on their own. |
| 2026-12-29 | Two races, not one, between duels | Rough seasons had 8 to 12 duels. Now they have 4 to 8. |
| 2026-12-29 | The Long Haul asks for a place in the first two | Even good hands never won it at the first try, and it is six minutes long. The second season still asks for the win. |
| 2026-12-29 | The Long Haul must be won, easing one place per retry from the second miss | The story says win it. The easing keeps the ending reachable. |
| 2026-12-29 | WorldEnv owns sky, sun and haze everywhere. The water shaders read the same functions | Two skies could not agree at the horizon. The last race drives from one place into the next. |
| 2026-12-29 | The low sun stands where most of the course drives toward it | Glitter and wet highlights only show against the light. |
| 2026-12-29 | Engine light and hull shadows are painted by the road and sea shaders from eight craft positions | Every view gets coloured reflections with no extra lights or draws. |
| 2026-12-29 | Crest mist belongs to WallSpray. Effects only throw drops | Two mists hid the crest. WallSpray follows the wall's age, so every view agrees. |
| 2026-12-29 | Far craft wear a red ring round their own flame colour | A rival must read as a rival before the driver can tell which one. |
| 2026-12-29 | A restart resets the same race objects and keeps the world | It takes a few hundredths of a second, and cameras, water and pads keep valid references. |
| 2026-12-29 | The Long Haul's rival waits off the road until Seven has done `AppearAt`, then drives by normal rules | An entrance the player can see, without a rival who cheats to be there. |
| 2026-12-29 | One radio line on air, one waiting, and lines older than five seconds are dropped. Only the finale's entrance cuts in | A late joke about something forgotten is worse than silence. |
| 2026-12-29 | At most three mood tags, and only at +3 and up or -2 and below | Eight tags would hide the road. |
| 2026-12-29 | After a pause the race counts back in for 1.2 s | Hands get back to the controls first. |
| 2026-12-29 | At 60 s a party duel freezes where it stands | The order cannot change while the flag is out. |
| 2026-12-29 | The menus have their own focus and widgets, not the engine's | One look, one set of sounds, and four people can steer one page. |
| 2026-12-29 | The yard is lit once in Blender and stored as light maps | It looks lit by real lamps and costs almost nothing to draw. |
| 2026-12-29 | Headings take 40% of the text size setting. At the two largest sizes pages drop what is shown elsewhere | At full scaling, titles pushed the buttons off the page. |
| 2026-12-29 | Earned paints can be worn in party play, with any pilot | Paint is the only colour choice there, so it rewards the season. |
| 2026-12-29 | Practice opens every course and class, with rockets and optional rivals | You cannot learn the shield without someone shooting. |
| 2026-12-29 | Party pages count down: vote 10 s, backing 10 s, choosing a part 20 s | Nobody waits for one person. |
| 2026-12-29 | Walking away from a season duel counts as losing it | It is a choice with a price, not a way out. |
| 2026-12-29 | Turbo on the keyboard is Ctrl, with Shift second | Windows asks about Sticky Keys after five taps of Shift. Ctrl also has its own wire on most keyboards, so two people do not block each other. |
| 2026-12-29 | Driving help is chosen per player on the join page | One child or beginner should not change how everyone else drives. |
| 2026-12-29 | A device that changes hands does not count as pressed until it is let go | One press went through two pages. |
| 2026-12-29 | Two pads of one model go back by their old number | They share an id, so the players would have swapped craft. |
| 2026-12-29 | Crews may play with someone away. Their debts stay | Otherwise one missing friend ends the evening. |
| 2026-12-29 | After a knockout the others get 55 s, not 30 | The race ended before the next knockout. It is still under a minute. |
| 2026-12-29 | With three players the fourth quarter shows map, order and biggest debt | An empty quarter looked broken, and the map helps everybody. |
| 2026-12-29 | The stakes of a party duel stand in the bottom strip, not over the road | The banner hid one player's place and the other's clock. |
| 2026-12-29 | Big flashes near a camera are at least 1 s apart. Between them bolts, fire, sparks and scorch marks dim too. Blasts beyond 90 m do not count | Three large flashes a second is the limit in web and broadcast rules. The staged worst case had five, now two. |
| 2026-12-29 | A click on a party page chooses for whoever has not chosen | A mouse has no owner, and nobody should be stuck. |
| 2026-12-29 | Later laps shorten the wait between strikes | With a fixed wait the third lap never held three charges at once. |
| 2026-12-29 | The last craft left in an elimination wins at once | It has outlasted everyone. Driving the other laps alone proves nothing. |
| 2026-12-29 | A wreck or a burst keeps its full 3 s, also after a fall | A rescue used to end the penalty early, so falling was the better way to be wrecked. |
| 2026-12-29 | 8 m past the edge of a sea course counts as lost, unless the craft is coming back | The sea has no walls, so nothing brought a stray craft home within 2 s. |
| 2026-12-29 | After a rescue there is at least 120 m of run-up before a jump | Less could not reach jump speed, and the craft fell again. |
| 2026-12-29 | An emptied shield stays down until the button is released | It flickered back every few frames and blocked almost for free. |
| 2026-12-29 | Covering someone who cannot be hit earns no favour | Two friends could clear debts behind a craft that was already safe. |
| 2026-12-29 | Hounds follow their target down a side road | Taking a branch was a perfect escape from every Hound. |
| 2026-12-29 | A charge lost in a wreck or an elimination does not count toward the grounding bonus | The bonus asks for a slam. |
| 2026-12-29 | Craft that fall short between decks at sea land on the water | They sank through it and waited for a rescue. |
| 2026-12-29 | The Long Haul asks for a win, then 3rd, then 5th, then only to reach the sea. This replaces one place per miss | One run takes six minutes. An average driver needed seven of them, and a weak one more than eight. |
| 2026-12-29 | Goals read "5th or better", not "First 5" | "First 5" can be read as a count. |
| 2026-12-29 | The yard shows how many enemies and friends you have out of the four that decide the ending | The rule was only in the code, so an ending felt random. |
| 2026-12-29 | One way out of the game, `Leaving.Go`, for Quit, the window button and tests | Everything is saved and let go before the engine stops, so a leak report means a real leak. |
| 2026-12-29 | Rockets leave slowly and burn up to speed | Most rockets arrived within half a second, less time than a person needs to see one and press the shield. |
| 2026-12-29 | Rivals fire from farther back, and closer only when they like to fight dirty | A shot from two lengths behind cannot be answered. |
| 2026-12-29 | The camera follows the road more than the nose, and the craft moves on screen | With the craft pinned to the middle, steering turned the world instead of the craft. It felt light and made water tiring. |
| 2026-12-29 | Hits move the camera and never slow the clock | Time tricks would change the race, and cannot be shared by four panes. |
| 2026-12-29 | A row of wreck hulls collides as one straight-sided wreck | The drawn hull was up to 3 m wider than its row of drums. |
| 2026-12-29 | Over a jump the craft is held in line without a hit | The barrier stops at the lip. Striking it in mid-air threw craft into the sea. |
| 2026-12-29 | Red boards mean a bend and yellow means a turn-off, in every zone. On water a lit gantry marks the mouth | In the Works both were yellow, and on water a turn-off was one small mark. |
| 2026-12-29 | The player's own charge is drawn smaller than a rival's | At full size the ball sat on the road ahead for nine seconds. |
| 2026-12-29 | Craft and buoys within a few metres of the eye dissolve | A rival close behind filled the bottom of the view. |
| 2026-12-29 | After a party duel one race passes without one. Then the largest debt of two or more duels, as before | A duel after nearly every race wore thin. Letting debts of three skip the rest gave 69 to 98%, because most debts reach three. |
| 2026-12-29 | On the grid and beside the goal card the radio card keeps left. The finish card stands at the top right, or at the top of a split pane without the best lap | Both hid what the player should look at. |
| 2026-12-29 | With subtitles off the radio card shrinks to face and name | It was a large empty box. |
| 2026-12-29 | Rockets drop 9 m/s behind the shooter and burn slower. Rivals judge the seconds a shot leaves, not the metres | Four in ten still arrived in under .8 s, because a shooter on turbo closes fast. Now about one in eight does. |
| 2026-12-29 | One or two bends per road course are tight enough to need a lift at Unsafe and Unlicensed | Never lifting was faster nearly everywhere, so half of the handling had no use. Rated stays friendly. |
| 2026-12-29 | Pilots go round a wreck on the side they are on when there is no room to cross | They pressed into it until the rescue. |
| 2026-12-29 | Vex holds her rockets for a feud or the leader and shoots from far off. Silas swings his tail after a pass. Nan throws up more than twice the water she did | In a blind test Vex and Silas were the hardest to tell from the others. |
| 2026-12-29 | Rivals slam a little over half as often | An average player took nearly four hits a race. Three is lively, four is a pile-on. |
| 2026-12-29 | Good parts of acts 2 to 4 cost more, and the Collier twin-ring waits until act 4 | A clean driver had bought everything useful by event 12 and ended with 1,752 scrap. Purses did not change, so nobody has to grind. |
| 2026-12-29 | A rival's skill in a duel is set by act and falls, `MetaRules.DuelSkill` | Their craft gains a part each act and the classes get faster. With the race skill an average player won 83% of early duels and 42% of late ones. |
| 2026-12-29 | Rival skill from event 8 on is .03 to .16 lower | Rivals drive better lines now, so the same number had become harder. |
| 2026-12-29 | A part's model is a numbered node in `seven.glb`, and `Outfit.Variants` holds the numbers | One place to look, and a test can check both ends |
| 2026-12-29 | Whip, rod and ballast always show. The plain mast shows only where there are storms | A part you paid for must be seen |
| 2026-12-29 | Borrowed engines burn our flame colour | You know a craft by its flame at a distance |
| 2026-12-29 | Earned paints carry a pattern in the shader | Black, white and yellow pairs looked the same on the road |
| 2026-12-29 | In the air over the Sump the music, engines and hits all drop out and the whole mix falls by about 17 dB. Only a thread of wind, one high tone and the warnings stay | The brief says everything drops out. The old mix fell by 5 dB and nobody would have noticed. |
| 2026-12-29 | A warning makes the rest of the mix step back while it sounds, a little less with three or four players | With four players the hits hid most warnings. |
| 2026-12-29 | "Rocket about to hit you" and "your lock has a new target" are two sounds | They shared one, and they ask for opposite things. |
| 2026-12-29 | Every last lap carries Seven's theme from the Yard, slow and in the minor, over the place's own riff | Each place had its own tune and nothing tied the game together. |
| 2026-12-29 | Race stems are stored at Vorbis quality 2.5 | They never play alone. It saves 15% and adds about 2 dB of noise that lies some 14 dB under the music. |
| 2026-12-29 | No screen-space reflections | They took 29% of the picture in software rendering, and side by side nobody could tell. |
| 2026-12-29 | World textures stay uncompressed | It saves about 8 MB and made every software picture four times slower. |
| 2026-12-29 | Each course has a fixed hour and weather of its own | Three courses in one place looked like one course. |
| 2026-12-29 | Resolution drops in one step and comes back slowly | Many small changes can be seen. One cannot swing back and forth. |
| 2026-12-29 | The Last Light moved behind the finish of The Long Haul | It stood beside the spiral and was out of view at the end. |
| 2026-12-29 | After the finish the camera goes round on the open side of the road | On the other side the barrier passed right in front of the lens. |
| 2026-12-30 | Season goals are up to one place wider, the first nights have much gentler rivals, and difficulty moves rivals less | An average player missed 10.8 goals a season on Normal and 21.8 on Hard. That is discouraging from age 12. No catch-up and no hidden help. |
| 2026-12-30 | A rocket warns every craft in its path, worked out along each craft's own road | One slug in five hit someone who had no warning. |
| 2026-12-30 | For .35 s after launch a rocket passes whoever is beside the rail | They cannot be warned in time. |
| 2026-12-30 | Quill saves the whole tank for one long burn a lap | He could only be recognised in the Works. One long flame can be seen anywhere. |
| 2026-12-30 | What a rival carries is one list of parts. Speed and looks both come from it | A part won in a duel has to be missing from their craft. |
| 2026-12-30 | Grudges cool on their own only from +1, a sold part leaves +3, one race of rest after a duel, Vex opens at +2 and Doc at +1. This replaces the +3 rule above | Average play saw two duels a season. The aim is three to six. |
| 2026-12-30 | The version lives in `Directory.Build.props` and is repeated in two engine files, held together by a test | Godot cannot read it from there, and a generated file would be missing in the editor. |
| 2026-12-30 | The game writes the `licences` folder itself, from the engine's own lists | The page in the game and the folder in the zip cannot differ, and a new Godot brings its own texts. |
| 2026-12-30 | The shipped game ignores developer switches without `SOOTLINE_DEV=1` | One of them could replace real saves. Our own tests still have to run the very build that ships. |
| 2026-12-30 | Quality decides how many lines the 3D picture may have: 2160, 1440, 1080 | A 4K screen deserves a sharp picture, but a weak card must not start with four times the work. |
| 2026-12-30 | A save that is locked counts as busy, not damaged, and is left alone | Falling back to a backup would have made an older save the newest one. |
| 2026-12-30 | No company is named. The exe says "Sootline project" | There is no company. |
| 2026-12-30 | A player knocked out among friends drives on as salvage: no win, no rockets, no damage, but slam, shield and debts | Nobody sits out. Watching is not playing, and dropping pads would need new controls. |
| 2026-12-30 | Among friends one goes out after lap 1 and then three times a lap | With one a lap a knockout took five minutes. With one every half lap it still took over four. |
| 2026-12-30 | A knockout among friends ends when one craft is left, when no player is left, or when one player is left among four or fewer | Ending as soon as one player is left would stop a race of two after one lap. |
| 2026-12-30 | Letting a rival off stops at 0. Below that takes a deed. Three friends are enough for that ending, four enemies for the other | Doing nothing led to the friendly ending. |
| 2026-12-30 | A party duel between two players comes before any debt with a computer driver | The rest of the room wants to watch people. |
| 2026-12-30 | A lesson about rockets waits for a real one, and a training Hound comes if none has by lap 2 | Prompts without a rocket taught nothing, and empty raises passed them. |
| 2026-12-30 | The Long Haul stays "win it" and says from the start that later tries ask for less | The brief asks for a win. Nobody should think they are stuck. |
| 2026-12-30 | Every pass pulls the water a share of the way toward full-grown hills, up to 30 m to each side. The height it works toward rises with the leader's lap | Adding metres per pass made narrow humps that stopped at 2.4 m. This way hills are wide, never steeper than planned, and a lone driver gets them too. |
| 2026-12-30 | Hills stand 132 m apart, was 108 | Five metres of height must still be smooth at 80 m/s. |
| 2026-12-30 | Hills are lower in bends and before long wrecks, and there are none at ramps and the slipway | A craft in the air cannot turn. Without this rivals hit the bows in Dead Fleet ten times a race. |
| 2026-12-30 | The jets work on the water during a leap too | Otherwise crests stop growing as soon as they throw craft. |
| 2026-12-30 | The Long Haul starts with the hills of earlier races, growing toward the finish | It has no laps to build them in, and the last sea should be the tallest. |
| 2026-12-30 | At sea the camera sits .75 m lower, leans with half of the slope and lets the craft rise out of the picture's middle | From above, five metres look flat. "Reduced shake" keeps a fifth of the slope. |
| 2026-12-30 | Water is shaded by height: dark feet, green light through thin tops, foam by height alone | Height has to be seen before it is felt. |
| 2026-12-30 | A stray slug counts as a hunt, and a hunter with nothing in the air lets go for it | At most two rivals may gang up on one craft, also when a shot finds someone else than was meant. |
| 2026-12-30 | Pictures of a place show the sea without its hills | The hills hid the craft in two endings. |
| 2026-12-30 | A second copy of the game says so and closes | Two would write over each other's saves without a word. |
| 2026-12-30 | A file another program holds is left alone for the whole run, settings and controls too | A locked file is not a damaged one. |
| 2026-12-30 | Network play: the host is right, guests run ahead and are corrected. No lockstep | Lockstep would make everyone wait for the slowest line. A race tick costs microseconds, so running it again is free. |
| 2026-12-30 | No server of our own. A code holds the host's address, and routers are asked to open | A server costs money and needs care for years. The price: some routers cannot be passed. The game says so and names ways round it. |
| 2026-12-30 | A public STUN server is asked only after the host opens the game to the internet, or when someone joins by an internet code. The host is told first | The game collects no data, and nobody should find out later that something left the house. |
| 2026-12-30 | Our own small transport over UDP, not Godot's | The rules and the network can be tested together without the engine, with made-up delay and routers. |
| 2026-12-30 | One driver for each machine in a network game, up to eight | Everybody has a whole screen. Split screen over the network would double the cases to test. |
| 2026-12-30 | A race with others does not stop for a menu, a lost pad or another window. The computer drives meanwhile | One person must not be able to hold seven others up. |
| 2026-12-30 | Whoever comes late watches and drives in the next race. Whoever drops out gets their craft, points and debts back under the same name | Lines break. An evening should not. |
| 2026-12-30 | No chat. Names are at most twelve letters | The game is for ages 12 and up, and nobody would watch over a chat. |
