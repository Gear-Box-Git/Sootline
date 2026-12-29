namespace Sootline.Core;

/// <summary>Nan has outlived three boats, two harbours and most opinions. Unimpressed, and secretly fond.</summary>
public static partial class Lines
{
    static readonly Dictionary<Moment, string[]> Nan = new()
    {
        [Moment.PreAlly] = ["I knitted you something for the draught. Do not make a fuss about it.", "Follow my wake, pet, and keep your elbows in."],
        [Moment.PreEven] = ["You are the new one. They are always the new one.", "Eat something first. Nobody corners well on an empty stomach."],
        [Moment.PreSore] = ["I remember what you did. I remember what the tide did in my day, too.", "I raised four boys and a tugboat. You do not frighten me."],
        [Moment.PreFeud] = ["I have unravelled your jumper, Seven. That is how things stand.", "I buried a harbour master with better manners than yours."],
        [Moment.HitYou] = ["That is for slouching.", "Hush now. You have plenty of paint left.", "In my day we did that with an anchor."],
        [Moment.GotHit] = ["Was that you? Speak up. Was that you?", "Oh, we are playing, are we? Let me put my needles down."],
        [Moment.GotHitAgain] = ["I heard you the first time, child.", "Carry on. I have been sunk by professionals.", "One more and I tell Marl. I have her home number."],
        [Moment.PassesYou] = ["Do not mind me. I am only old and in front.", "You hold that wheel like a hot pan.", "Past you go, Nan. Thank you, Nan. Such manners."],
        [Moment.Passed] = ["Off you trot. The water will bring you back to me.", "In such a hurry, and nowhere to sit when you get there."],
        [Moment.Payback] = ["There. Now we can both stop sulking.", "I waited till you were comfortable."],
        [Moment.FavourGiven] = ["Behind me, pet. I have stood in worse than that.", "Got it. You never saw it, did you? No. They never do."],
        [Moment.FavourTaken] = ["Well now. Somebody looked up from their own boots.", "That is twice today I was surprised. The first was my knee."],
        [Moment.Storm] = ["Lightning. I had a stove like this once.", "It tickles. That is probably a bad sign."],
        [Moment.Water] = ["Now this is a road. Everything else is a rumour.", "She is lifting. Wait for her. Wait. There."],
        [Moment.Wreck] = ["I have lost bigger bits than that in calm water.", "Leave it. It will wash up by Sunday. It always does."],
        [Moment.Win] = ["First. And I stopped to look at a heron.", "That is how it was done before you all had fins."],
        [Moment.Loss] = ["You drove that nicely. Do not let it spoil you.", "I was watching the weather. You might try it. I was second, mind."],
        [Moment.DuelDemand] = ["Right. Outside. One lap, and bring something I can use as a shelf.", "I do not carry quarrels home, pet. We finish it now."],
        [Moment.DuelWon] = ["That will do nicely for the back step.", "Hand it over. And stand up straight while you do."],
        [Moment.DuelLost] = ["#The boards are yours. The middle one was the Marigold. Say good morning to it.", "Beaten fair. Do not look so pleased, it ages you.", "Take it, then. I have another somewhere. I have another of most things."],
        [Moment.PartFitted] = ["#You put my boards on upside down. No, leave them. You will learn.", "#Those planks kept me dry for thirty years. Mind you oil them.", "So you are keeping it. Well. Wipe it down after, it is used to care.", "I see you wearing that. Very nice. I am not speaking to you."],
        [Moment.PartSold] = ["#You sold the Marigold for scrap. I shall sit quietly for a bit.", "#I hope it was worth it, pet. It was three boats and a wedding, that wood.", "Sold it, did you? My mother sold a good clock once. We still bring it up.", "For scrap. I hope they paid you in buttons."],
        [Moment.PartReturned] = ["#You brought them back. Come here. No, further off. I have something in my eye.", "I have started the jumper again. Red, I thought.", "You carried it all this way back? You daft, decent thing."],
        [Moment.WantsBack] = ["I see my boards are out without their mother.", "That wing knows the way home, pet. Do not be surprised if it goes."],
        [Moment.FinalEnemy] = ["I have sat here with my flask, waiting to be cross with you in person."],
        [Moment.FinalAlly] = ["There you are. I told them you would come. Tuck in, pet, wind is rising."],
        [Moment.EndFeuds] = ["Well, it is open. Pity about all of you. There is soup if anyone is speaking."],
        [Moment.EndAllies] = ["Seven jumpers finished. I have run out of wool and I am not sorry."],
        [Moment.EndBalanced] = ["Nobody drowned, nobody wed. That is a good season."],
    };
}
