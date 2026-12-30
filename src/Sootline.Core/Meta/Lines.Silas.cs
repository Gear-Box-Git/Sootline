namespace Sootline.Core;

/// <summary>Silas is performing, always, to a crowd that may or may not be there.</summary>
public static partial class Lines
{
    static readonly Dictionary<Moment, string[]> Silas = new()
    {
        [Moment.PreAlly] = ["Tonight, a double act! Try to look delighted, darling.", "I had them move your name up the poster. Second from the top."],
        [Moment.PreEven] = ["Seven! The one with no face. Terrible for posters. Marvellous for mystery.", "Wave to the rooftops. Someone up there paid to be cold."],
        [Moment.PreSore] = ["The crowd adores a villain, Seven. I have told them it is you.", "You scratched my good side. They are all my good side."],
        [Moment.PreFeud] = ["I have had posters printed. You are on them. Upside down.", "Tonight's performance is a tragedy, and you have the lead."],
        [Moment.HitYou] = ["And the house goes wild!", "Hold that pose! They want to remember it!", "Lights, please, on the smoking red one!"],
        [Moment.GotHit] = ["You dare? In front of people?", "My sequins, Seven. Those were hand sewn."],
        [Moment.GotHitAgain] = ["An encore? Nobody asked for an encore!", "Once is a surprise. Twice is a very tired routine.", "I shall need a bigger costume to cover all this."],
        [Moment.PassesYou] = ["Do not applaud. Well, a little.", "Stand back, your part in this scene is over.", "Eyes front, everyone! The front is me again!"],
        [Moment.Passed] = ["Let them miss me for a moment. It builds the finish.", "A bold entrance. We shall see about the exit."],
        [Moment.Payback] = ["Remember act one? This is act two.", "Every story needs a comeuppance, and yours was overdue."],
        [Moment.FavourGiven] = ["A gallant rescue! Did they see? Tell me they saw.", "I could not lose my co-star before the interval."],
        [Moment.FavourTaken] = ["You upstaged me beautifully. I may even thank you in public.", "Saved! By you! I am writing that down before I improve it."],
        [Moment.Storm] = ["At last, proper lighting!", "The sky has asked for me by name."],
        [Moment.Water] = ["The plume! Look at the plume! I meant every drop!", "I was told there would be a crowd. There is a seagull. Hello, sir."],
        [Moment.Wreck] = ["That was a stunt! I meant that! Fetch a broom!", "Always leave them wanting more of you. There is more of me over there, too."],
        [Moment.Win] = ["Thank you, thank you, you have been adequate!", "First place, by popular demand. Mine."],
        [Moment.Loss] = ["You won? How will I put that on a poster?", "I let the new act have the ending. Generous of me. Write that down."],
        [Moment.DuelDemand] = ["One night only! One lap! One of us goes home missing a piece!", "I have promised the rooftops a duel, Seven, and I never refund."],
        [Moment.DuelWon] = ["I shall have it gilded. It deserved better company.", "A souvenir! Do sign it before you go."],
        [Moment.DuelLost] = ["#Take the lamp. The dark suits me. Nothing suits me better, anyway.", "Careful with that. It has met three mayors.", "Take it! Take it slowly. They can hardly see from the back."],
        [Moment.PartFitted] = ["#My spotlight, on your craft. It must feel so underused.", "#You are lit by me now, Seven. You will never look this good again.", "You are wearing my costume, darling, and the audience can tell.", "My part, in your show. I expect a mention."],
        [Moment.PartSold] = ["#You sold the spotlight. You sold the moon out of the sky.", "Scrap? They will make it into spoons, Seven. Spoons!", "Pawned! Like a trumpet! In the middle of a tour!"],
        [Moment.PartReturned] = ["You returned it! Not a dry eye on the gantry!", "A gesture like that needs music. I shall hum."],
        [Moment.WantsBack] = ["That lamp only shines for an audience. Give me back my lamp.", "Every time you brake, my spotlight weeps. I can tell."],
        [Moment.FinalEnemy] = ["I skipped the whole third act to be here for your ending."],
        [Moment.FinalAlly] = ["No crowd out here, Seven. Let us be magnificent anyway."],
        [Moment.EndFeuds] = ["They booed us both at the end. It was the loudest thing I ever heard."],
        [Moment.EndAllies] = ["Eight names on one poster, all the same size. I must be ill."],
        [Moment.EndBalanced] = ["A quiet ending. Unfashionable. I found I liked it."],
    };
}
