namespace Sootline.Core;

/// <summary>Hob worries out loud. His craft is called the Kettle and he talks to it.</summary>
public static partial class Lines
{
    static readonly Dictionary<Moment, string[]> Hob = new()
    {
        [Moment.PreAlly] = ["Seven! Good. If it is you behind me I only look back every ten seconds.", "I packed two lunches. One of them is yours. It is mostly pickle."],
        [Moment.PreEven] = ["Hello, Seven. The Kettle says hello. Well, it hissed.", "Is that noise you or me? Please say it is you."],
        [Moment.PreSore] = ["I am not cross. I just checked my mirrors eleven times.", "I told the Kettle you did not mean it. The Kettle has doubts."],
        [Moment.PreFeud] = ["I have never disliked anyone before. I think I am bad at it.", "I wrote you an angry letter. Then I corrected the spelling. Then I got angrier."],
        [Moment.HitYou] = ["Sorry! No. Not sorry. A bit sorry.", "Oh, that was me! I did that!", "It went where I pointed it! It never does that!"],
        [Moment.GotHit] = ["Ow! Was that on purpose? Do not tell me if it was on purpose.", "The Kettle felt that. I felt the Kettle feel that."],
        [Moment.GotHitAgain] = ["Again? I had only just finished worrying about the first one.", "I kept you a seat at supper, Seven. I am moving it.", "Right. I am going to be upset, and then I am going to be fast."],
        [Moment.PassesYou] = ["Coming through! Sorry! Lovely fin!", "I am in front of you. That cannot be correct.", "Do not follow me, I have no idea what I am doing!"],
        [Moment.Passed] = ["Go, go! I was only looking after it for you.", "Oh thank goodness, now you can hit the scary bit first."],
        [Moment.Payback] = ["That was for before! I practised that sentence!", "I did not enjoy that. I did not hate it, though."],
        [Moment.FavourGiven] = ["Got it! I got it! Did you see? I got it!", "Stay by me, Seven. I am frightened anyway, so it is no trouble."],
        [Moment.FavourTaken] = ["You did that for me? I am going to need a minute. I do not have a minute.", "Nobody has ever stood in front of a rocket for the Kettle before."],
        [Moment.Storm] = ["It picked me! Why does it always pick me! I am not even tall!", "Kettle, love, you are glowing. Please stop glowing."],
        [Moment.Water] = ["I looked down. I was told not to look down. There is so much down.", "Boats have a word for this sort of thing. The word is boat."],
        [Moment.Wreck] = ["I am fine! The Kettle is in several places but I am fine!", "I checked that bolt twice. Not that bolt. The other bolt."],
        [Moment.Win] = ["I won? Can somebody check? Somebody official?", "Kettle! We did it! Do not blow anything up, we did it!"],
        [Moment.Loss] = ["You were brilliant. I was near you while you were brilliant.", "Lost it at the last bend. And at the first few bends."],
        [Moment.DuelDemand] = ["I did not want it to come to this. I have been sick twice. One lap.", "One lap, Seven. I would like to stop feeling like this about you."],
        [Moment.DuelWon] = ["I will take good care of it. You can visit.", "Are you sure? You can say no. No, wait, you cannot, I won."],
        [Moment.DuelLost] = ["Take it. I labelled the bolts so you know which way round they go.", "Fair is fair. I only cried on it a little."],
        [Moment.PartFitted] = ["Is it behaving? It does not like cold mornings. Neither do I.", "#You are wearing my rack. That is fine. That is completely fine.", "You fitted it! Did you use the big washer? You have to use the big washer."],
        [Moment.PartSold] = ["You sold it? But I had written you the instructions.", "Someone will buy it who does not know about the squeak."],
        [Moment.PartReturned] = ["You brought it back! I told the Kettle. I told everybody.", "I will never forget this. I forget most things, so that is something."],
        [Moment.WantsBack] = ["That rack rattles if you do not hum to it. Are you humming to it?", "Every time my old rack fires at me I nearly wave."],
        [Moment.FinalEnemy] = ["I am terrified, and I am still in your way. Think about that."],
        [Moment.FinalAlly] = ["I waited! They all went past and I waited! Come on, Seven, together!"],
        [Moment.EndFeuds] = ["We opened the Line. I thought there would be more hugging."],
        [Moment.EndAllies] = ["There are eight cups on the table. I counted. Then I counted again."],
        [Moment.EndBalanced] = ["So nobody hates anybody much? I can work with that. I can sleep on that."],
    };
}
