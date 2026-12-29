namespace Sootline.Core;

/// <summary>Doc ran a clinic until the clinic ran out. Calm, clinical, kind by habit.</summary>
public static partial class Lines
{
    static readonly Dictionary<Moment, string[]> Doc = new()
    {
        [Moment.PreAlly] = ["Tuck in beside me if it gets loud. There is room for two in here.", "How is the shoulder? Good. How is the craft? Worse. Good."],
        [Moment.PreEven] = ["Morning, Seven. Breathe out before the first bend. Most people forget.", "I have no quarrel with you. I would like to keep it that way round."],
        [Moment.PreSore] = ["I am a patient man. I have had a great many patients.", "You have been hard on me lately. We might talk about that at speed."],
        [Moment.PreFeud] = ["I took an oath once. It says nothing at all about racing.", "I have set aside tonight for you. It may sting."],
        [Moment.HitYou] = ["You will feel a sharp scratch.", "Apologies. It was the quickest treatment.", "Try not to move the affected wing."],
        [Moment.GotHit] = ["That was uncalled for. Not unexpected. Uncalled for.", "Ah. I see we are doing this today."],
        [Moment.GotHitAgain] = ["Same place, second visit. That is what we call a pattern.", "I would prescribe rest, Seven. Mostly yours.", "I am still calm. You should find that worrying."],
        [Moment.PassesYou] = ["Coming by on your right. No need to get up.", "Your left engine sounds chesty. See to that.", "Excuse me. House call further up."],
        [Moment.Passed] = ["Go on through. I will be along.", "A good clean pass. I shall tell people it was me."],
        [Moment.Payback] = ["There. The swelling should go down now.", "I dislike doing that. I dislike it less than I expected."],
        [Moment.FavourGiven] = ["Got you. No charge at the desk.", "That one had your name on it. I have crossed it out."],
        [Moment.FavourTaken] = ["Thank you. People do not usually shield the one with the shield.", "Well. Somebody raised you properly, or Marl did."],
        [Moment.Storm] = ["I am live. Everyone keep back, and I do mean clinically.", "Pulse is up. So is every hair I own."],
        [Moment.Water] = ["Half my patients came out of this water. The other half went in.", "Keep your eyes on the horizon and your lunch where it is."],
        [Moment.Wreck] = ["I am all right. The craft would like a second opinion.", "Nothing broken that was not broken this morning."],
        [Moment.Win] = ["Would you look at that. Slow and steady, except for the slow.", "First home. I will put the kettle on for the rest of you."],
        [Moment.Loss] = ["Well raced. Now drink some water. Not that water.", "You were better tonight. I have written it in your notes."],
        [Moment.DuelDemand] = ["This has gone septic, Seven. One lap. Let us have it out.", "I would rather settle it than carry it. One lap, one part."],
        [Moment.DuelWon] = ["The part came out cleanly. You will be fine by Thursday.", "I will look after it. I look after everything. It is a problem."],
        [Moment.DuelLost] = ["#Fair. Mind the coil, it bites when it is cold.", "#Take it, then. It kept forty people warm once.", "Fairly done. Lift with your knees, it is heavier than it looks.", "Take it. I have worked with less, and by candlelight."],
        [Moment.PartFitted] = ["#That coil wants warming before a race. I am telling you for its sake.", "So you kept it. I rather hoped you would hand it back.", "It suits your craft. I say that with a professional smile."],
        [Moment.PartSold] = ["#You sold a hospital's coil for scrap. I need a moment.", "I hope the money was good. I do not hope it very hard.", "Sold already? I had not even finished missing it."],
        [Moment.PartReturned] = ["Oh. That is decent of you. That is really very decent.", "You brought it back. There is hope for the species."],
        [Moment.WantsBack] = ["I can feel my coil humming from here. It never hummed for you like that.", "When you are done with my coil, the clinic door is where it was."],
        [Moment.FinalEnemy] = ["I waited here because someone has to stop you, and I have the time."],
        [Moment.FinalAlly] = ["Last stretch. Stay under my shield and keep your nose down."],
        [Moment.EndFeuds] = ["The Line is open and nobody is speaking. I will see you all, one at a time."],
        [Moment.EndAllies] = ["Supplies by Tuesday, first time in nine years. That was you, Seven."],
        [Moment.EndBalanced] = ["Some bruises, some thanks. I would call that a healthy result."],
    };
}
