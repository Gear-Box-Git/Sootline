# Rules audit

Every rule in the owner's brief, where it lives, what proves it, and the verdict.
Tests are in `tests/Sootline.Core.Tests`. "Fixed" means a test failed first and passes now.
The fuzz run is `sootsim fuzz`. The campaign is in [reports/campaign.md](reports/campaign.md).

Verdicts: **holds**, **fixed** (was broken, now holds), **read** (checked by reading the code only), **gap** (does not hold yet).

## The race

| Rule | Where | Proof | Verdict |
|---|---|---|---|
| 8 craft, 3 laps, about 3 minutes | `RaceSim`, `Tuning`, `Modes.Quick` | `EveryoneFinishesInAboutThreeMinutes`, `EveryoneFinishesEveryCourse`, `ModesBuildLegalRaces` | holds. Three minutes is the Rated class. Faster classes are shorter, see the campaign |
| Turbo: 3 s tank, +22% | `Tuning`, `RaceSim` | `TurboLastsThreeSecondsAndAddsTwentyTwoPercent` | holds |
| Turbo refills each lap | `RaceSim` | `TurboRefillsAtEachNewLapAndOnlyOnce` (backing over the line pays nothing) | holds |
| Slugs fly straight, Hounds home, stack to 3 | `RaceSim.Combat` | `SlugsFlyStraightHoundsTurnAndThreeIsTheMost`, `PadsLoadTheRack` | holds |
| A Hound follows its target | `RaceSim.Combat` | `ARocketFollowsItsTargetDownASideRoad` | fixed: it lost anyone who took a side road |
| Hold the shield to absorb, raise within 0.2 s to return | `RaceSim.Combat` | `AShieldHeldAbsorbsAndARaiseInTheLastFifthReturnsTheRocket` | holds |
| An empty shield is down | `RaceSim.Combat` | `AnEmptyShieldStaysDownUntilTheButtonIsReleased` | fixed: it flickered back while the button was held |
| Slam shoves, 4 s cooldown | `RaceSim.Combat` | `SlamShovesOnceEveryFourSeconds` | holds |
| Slam has an extra use in each place | `RaceSim.Combat`, `WaterField` | `AShoveIntoAWallHurtsMoreAndSaysSo`, `SlamOrAWreckGroundsTheChargeAndTheLineDoublesIt`, `AWallStopsOneRivalThenBecomesARamp` | holds |
| Hits slow 1.2 s, then 1.5 s protection and some turbo | `RaceSim.Combat` | `AHitSlowsThenProtectsAndGivesSomeTurbo` | holds for rockets, bursts and water walls. A slam is a shove: it gives 0.6 s of protection and no spin |
| 100 hull, 25 a hit, wrecks cost 3 s | `RaceSim` | `FourHitsWreckAndAWreckCostsThreeSeconds` | holds. Parts can move hull, so a heavy build takes a fifth hit |
| A wreck costs 3 s wherever it falls | `RaceSim` | `AWreckThatFallsIntoAGapStillWaitsItsThreeSeconds` | fixed: a wreck in a gap was back after 1.3 s |
| Four classes; shortcuts only for faster ones | `Course`, `Route`, `RaceSim` | `FasterRoadsStayShutToSlowerClasses`, `ACraftOffItsClassCannotUseAFasterRoute`, `BranchIsWorthItButNotEverything` | holds |

## The Works

| Rule | Where | Proof | Verdict |
|---|---|---|---|
| A strike: +12% speed, 9 s countdown | `RaceSim.Combat` | `ALiveChargeIsTwelvePercentFasterAndBurstsAfterNineSeconds` | holds |
| Masts aligned within 25 m and fire passes it; receiver has 2 s or more | `RaceSim.Combat` | `AChargePassesToAnAlignedMastWithinTwentyFiveMetres` | holds |
| Slam grounds it, zero spins you | `RaceSim.Combat` | `SlamOrAWreckGroundsTheChargeAndTheLineDoublesIt`, `ALiveCharge...` | holds. The spin takes 3 s |
| Finishing with it doubles place points | `RaceSim.Results` | `SlamOrAWreck...`, `ChargedFinishDoublesPlacePointsOnly` | holds |
| 1, 2, 3 charges in laps 1, 2, 3 | `RaceSim.Combat` | `OneChargeInLapOneTwoInLapTwoThreeInLapThree` | fixed: lap 3 never reached three |

## The Sump

| Rule | Where | Proof | Verdict |
|---|---|---|---|
| Wakes persist and build each lap | `WaterField` | `WakesPersistAndBuildEachLap` | holds |
| Airborne is faster | `RaceSim` | `AirIsFasterThanWaterAndAMissedBuoySlowsYou` | holds |
| The leader gets flatter water | `WaterField` | `FreshWakeSettlesSoTheLeaderMeetsCalmerWater` | holds |
| Slam throws a wall | `WaterField` | `AWallStopsOneRivalThenBecomesARamp`, `AWallNeverStopsItsMakerAndAlwaysFades` | holds |
| Waves capped and fair | `WaterField` | `WakeStaysWithinItsCaps`, `ARaceOnWaterStaysControlled` | holds |
| Identical in all views | one `WaterField`; `water_field.gdshaderinc` repeats it | `SameInputsGiveTheSameWater`; caps and formula compared by eye | read for the shader |

## The Long Haul

| Rule | Where | Proof | Verdict |
|---|---|---|---|
| About 6 minutes, no laps, all three places | `Haul` | `TheHaulTakesSixMinutesAtUnsafe`, `TheLongHaulRunsThroughAllThreePlacesWithoutLaps` | holds in Unsafe, the class the season uses |
| Worst enemy or best ally waits near the end | `Encounter`, `HoldBack` | `EncounterIsWorstEnemyOrBestAlly`, `TheOneWhoWaitsJoinsAheadAndThenRacesByTheRules` | holds |

## Grudges

| Rule | Where | Proof | Verdict |
|---|---|---|---|
| Rockets, slams, water walls and passed charges mark; bumps do not | `HitReader`, `GrudgeTracker` | `OnlyRealHitsLeaveMarks`, `LightningNobodyPassedAndReflectedRocketsAreNobodysFault` | holds |
| Who and why is shown | `GrudgeState`, `Lines` | `ReasonNamesTheRocketThatWasFired`, `ListReadsLikeTheYardBoard` | holds |
| Solo -3 to +5; hits +1, favours -1 | `Grudges`, `MetaRules` | `ScoresStayBetweenMinusThreeAndFive`, `FavourMakesRoomForAnotherHit` | holds. One race moves a rival 2 at most, a recorded decision |
| A favour needs a real danger | `RaceSim.Combat` | `CoveringSomeoneWhoCannotBeHitEarnsNothing` | fixed: covering a protected craft paid out |
| At +4 a one-lap duel | `Campaign` | `FeudAtFourInterruptsTheSeason`, `ThereIsAlwaysARaceBetweenDuels` | holds. Two quiet races follow each duel, a recorded decision |
| Fit +3, sell +2, return -2 | `Campaign.Decide` | `WinAndChoose` | holds. These are the new score, not a change to the old one |
| Lose: a non-essential part, never progress | `Campaign`, `Garage` | `LosingCostsOnePartNeverProgressOrStarters` | holds |

## Party grudges

| Rule | Where | Proof | Verdict |
|---|---|---|---|
| A hits B, A owes B 1, at most 3 | `PartyGrudges` | `AHitIsOwedAndBothSidesAreTold`, `ThreeIsTheMostAnyoneOwes`, `RandomNightsKeepTheRules` | holds |
| Tag and warning | `PartyGrudges.Tags`, `Warnings` | `AHitIsOwedAndBothSidesAreTold` | holds |
| Payback clears 1, gives 2 points and turbo, no new mark | `PartyGrudges` | `PaybackClearsOneAndPaysWithoutANewMark`, `PaybackTurboReachesTheCraftAndDuelsFitInAMinute` | holds |
| Other hits 1 point, 0 at the cap | `PartyGrudges` | `ThreeIsTheMostAnyoneOwes`, `ReflectedRocketsPayButNeverMark` | holds |
| Shielding clears 1 | `PartyGrudges` | `ShieldingClearsAMarkEitherWay` | holds |
| Largest debt of 2+ becomes a duel under 60 s, two players first | `PartyGrudges`, `Modes.DuelClass` | `DuelsAreBetweenPlayersWheneverTwoOfThemOweEnough`, `PaybackTurbo...`, walk | holds |
| Backers of the winner start on full turbo; winner borrows a part | `PartySession` | `RightGuessStartsFullOnceAndWinnerBorrowsAPart`, `LosingTheBorrowedPartGivesItBack` | holds |
| Crews keep grudges, solo saves are untouched | `Crew`, `SaveStore` | `CrewsKeepDebtsBetweenNightsUntilWiped`, `CrewsLiveApartFromSoloSaves` | holds |

## Rivals

| Rule | Where | Proof | Verdict |
|---|---|---|---|
| They obey player rules | pilots only return `CraftInput` | `TheOneWhoWaitsJoinsAheadAndThenRacesByTheRules`; the type allows nothing else | holds |
| Never more than two on one craft | `HuntBoard` | `NoMoreThanTwoRivalsEverHuntOneCraft`, `AVictimGetsABreather`, campaign | holds |
| Believable mistakes; Easy, Normal, Hard | `RivalProfile` | `PersonalitiesShowInWhatTheyDo`, `DifficultyDecidesWhereAnAverageSevenFinishes` | holds |
| No cheating catch-up | `RivalPilot` | `NobodySpeedsUpForBeingBehind` | holds |

## Season, modes, parts

| Rule | Where | Proof | Verdict |
|---|---|---|---|
| 16 events, 4 acts, four kinds of event | `SeasonPlan` | `WinningEveryEventEndsTheSeason`, `SeasonTeachesEverythingOnce` | holds |
| 3 endings shaped by grudges | `Endings` | `EndingsFollowTheGrudges`, `HowYouRaceDecidesHowItEnds` | holds |
| Harder replay | `SeasonPlan.ForSeason` | `SeasonTwoIsHarderAndKeepsTheParts` | holds |
| Elimination ends with a winner | `RaceSim` | `TheLastOneLeftInAnEliminationWinsIt`, `AnEliminatedHolderGroundsTheChargeAndGoesQuiet` | fixed: the last craft was marked unfinished, and a charge left with its holder |
| A player knocked out among friends drives on as salvage | `RaceSim.StepElimination` | `ANightOfKnockoutsKeepsEveryoneDrivingAndHasAWinner`, `SalvageShovesButNeitherHurtsNorBlocksAndRocketsPassIt`, `SalvageEarnsPointsForSettlingOnly`, walk | fixed: they sat out, and the race stopped without a winner |
| Team mates cannot hurt each other | `RaceSim.Combat` | `TeamMatesPassThroughEachOthersAttacks` | fixed: a partner's wall of water still hit |
| Six modes | `Modes` | `ModesBuildLegalRaces`, `GhostsAreSmallAndFollowTheRun`, fuzz, campaign | holds. Practice had rockets off in Core and on in the menu; now on in both |
| Trade-offs in every part, few numbers | `PartList` | `PartsAreTradeOffs`, `StatsNeverLeaveTheBand` | holds |
| 30+ **visible** parts | `PartList.Look`, `Outfit.Variants` | `EveryPartLookIsMappedOrListedAsMissing` | **gap**: 13 of the 30 parts you can buy or win change nothing on the craft. Several others share one shape. The test lists them |
| Race scrap, earned paint, no real money | `Garage`, `Paints` | `ScrapFollowsPlaceAndRepeatsPayLess`, `PaintsAreEarnedOnce`, `ScrapLasts` | holds |
| 15, 12, 10, 8, 6, 4, 2, 1 | `RaceSim.PlacePoints` | `TiesShareThePlaceAndThePoints`, fuzz | holds |
| Party 2-4, everything open, rivals fill the grid | `PartySession` | `GridIsFullAndNobodyDrivesTwice` | holds |

## Edge cases

| Rule | Where | Proof | Verdict |
|---|---|---|---|
| Ties share points | `RaceSim.Results` | `TiesShareThePlaceAndThePoints`, `TwoOnOneTickAreSplitByTheInstantTheyCross` | holds |
| Estimated times follow the places | `RaceSim.Results` | `EstimatedTimesFollowThePlaces` | fixed |
| A wreck can slide over the line | `RaceSim` | `AWreckCanSlideOverTheLineAndABurstCannotUndoAFinish` | fixed: a spinning finisher kept its odd angle |
| A holder's wreck grounds the charge | `RaceSim.Combat` | `SlamOrAWreckGroundsTheChargeAndTheLineDoublesIt` | holds |
| Stuck or lost craft are back within 2 s | `RaceSim` | `StuckAndLostCraftAreBackWithinTwoSeconds`, `EightCraftFinishWithoutARescue` | fixed: nothing caught a craft far out at sea, or one driving the wrong way at speed |
| A rescue does not trap you | `RaceSim.SetDown` | `ACraftPutBackBeforeAJumpCanClearIt` | fixed: too short a run-up before some jumps |
| Falling short between decks at sea | `RaceSim` | `AShortJumpOffADeckEndsOnTheSeaNotUnderIt` | fixed: craft sank through the water. Found by the campaign |
| Missed buoys slow you | `RaceSim` | `AirIsFasterThanWaterAndAMissedBuoySlowsYou` | holds |
| Events retry instantly | `RaceSim.Restart`, `RaceHost` | `RestartLeavesNothingBehind`, `RestartForgetsMarksInSeasonAndParty`; 11 to 22 ms in STATUS | holds |
| Tied duels swap nothing | `Campaign`, `PartySession` | `ATieSwapsNothing`, `TiedPartyDuelMovesNothingAndLeavesOneMark` | holds |
| Lost controllers pause | `InputHub`, `RaceStage` | code read; no real pad was pulled out | read |
| Damaged saves restore a backup | `SaveStore` | `DamagedSaveFallsBackToTheNewestGoodBackup`, `EveryFlippedByteIsNoticed`, `PowerCutsAtAnyMomentKeepTheOldOrTheNewSave` | holds |
| Nonsense in a readable save is repaired | `SaveRepair` | `NonsenseIsBroughtBackInsideTheRules`, `ABrokenDuelOrTableInASaveCannotStopTheSeason`, `ABrokenCrewCanStillPlay` | fixed: a bad duel, table row or crew member threw |
| Broken input values | `RaceSim.Clean` | `BrokenAndOutsizeInputsAreMadeSafe` | fixed: NaN stopped the race with an exception |
| Names resolve: lines, courses, looks, sounds, paints, portraits | data in Core, files in `game` | `ReferenceTests` | holds, apart from the invisible parts above |
