namespace Sootline.Core;

/// <summary>Vex keeps accounts. Precise, proud, never raises her voice.</summary>
public static partial class Lines
{
    static readonly Dictionary<Moment, string[]> Vex = new()
    {
        [Moment.PreAlly] = ["I have checked my records. You are, regrettably, in credit.", "Stay on my left today. I will allow it."],
        [Moment.PreEven] = ["Seven. We have no business outstanding. Keep it tidy.", "I hear Yard 9 found you under a tarpaulin. Try to keep up."],
        [Moment.PreSore] = ["I wrote your number down. I do not write many numbers down.", "That mark on my flank is your red. I left it there on purpose."],
        [Moment.PreFeud] = ["I had a dream about you. There was a barrier in it.", "Everyone else out there is scenery, Seven. Remember that."],
        [Moment.HitYou] = ["Stand still next time. It goes in straighter.", "Compliments of forty-four.", "I aimed that before breakfast."],
        [Moment.GotHit] = ["Noted. With the time and the place.", "You chose me? Out of seven perfectly good targets?"],
        [Moment.GotHitAgain] = ["Twice. You are not careless, then. Good. I hate careless.", "I am running out of page, Seven.", "Keep going. The bill has a second side."],
        [Moment.PassesYou] = ["Do look at the paintwork on your way backwards.", "That was the line. You were standing beside it.", "Mind the gap. It is going to grow."],
        [Moment.Passed] = ["Enjoy it. I lend places, I do not give them.", "So that is what the back of your craft looks like. Untidy."],
        [Moment.Payback] = ["Paid. With interest.", "Cross that one off. There are others."],
        [Moment.FavourGiven] = ["Say nothing. I was testing my shield.", "That rocket was beneath you. Now we are both embarrassed."],
        [Moment.FavourTaken] = ["Why would you do that? No, really. Why?", "I had it handled. I am also, briefly, obliged."],
        [Moment.Storm] = ["Lightning. How vulgar. Who wants it?", "I am charged and I have a list."],
        [Moment.Water] = ["This is a harbour, not a road. I shall complain to someone.", "Salt. On my chrome."],
        [Moment.Wreck] = ["Do not slow down. Do not dare slow down for me.", "That panel was older than you are."],
        [Moment.Win] = ["First. You may all stop pretending it was close.", "Forty-four, in front. Read it on the way past. Oh, you cannot."],
        [Moment.Loss] = ["You won. I have written it in pencil.", "I will be polite about this exactly once. Well driven."],
        [Moment.DuelDemand] = ["One lap. You, me, and something you would hate to lose.", "I have cleared my evening. Bring a part worth taking."],
        [Moment.DuelWon] = ["I will label it properly. You had it filed under junk.", "Unbolt it gently. It has suffered enough with you."],
        [Moment.DuelLost] = ["Take it. Take it before I think about it.", "#The engine is yours. The number on it is still mine.", "One part. I shall describe the loss as a donation."],
        [Moment.PartFitted] = ["#You bolted it on crooked. I can hear it from here.", "#So I must race against my own engine. Charming.", "Wear it, then. It will not make you me.", "I see you kept it. I see everything, Seven."],
        [Moment.PartSold] = ["For scrap? You sold it for scrap? By weight?", "I passed it on Marl's shelf today. Between two buckets."],
        [Moment.PartReturned] = ["You gave it back. I have no column for that.", "It is cleaner than when you took it. I noticed. Do not make me say more."],
        [Moment.WantsBack] = ["That is your paint down my side. You still owe me an engine.", "I can hear my engine under your bonnet. It misses me."],
        [Moment.FinalEnemy] = ["I let six of them go by, Seven. I only came for the one."],
        [Moment.FinalAlly] = ["You are late. I kept the road warm. Come along."],
        [Moment.EndFeuds] = ["The Line is open. So is my ledger. See you Monday."],
        [Moment.EndAllies] = ["I closed your account. The book looked odd without you, so I kept the page."],
        [Moment.EndBalanced] = ["Paid, owed, paid. It comes to nought. I checked three times."],
    };
}
