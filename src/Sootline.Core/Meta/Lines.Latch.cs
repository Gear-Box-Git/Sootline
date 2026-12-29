namespace Sootline.Core;

/// <summary>Latch uses few words and most of the road. Cheerful about damage, hers included.</summary>
public static partial class Lines
{
    static readonly Dictionary<Moment, string[]> Latch = new()
    {
        [Moment.PreAlly] = ["You. You're all right. I'll hit the others.", "Saved you a gap. Made it myself."],
        [Moment.PreEven] = ["New dents or old dents? Doesn't matter. More soon.", "What's the red one for? Hitting? Good."],
        [Moment.PreSore] = ["Took my door off to go faster. Also so I can point at you.", "Bring the good side round. I did the other one."],
        [Moment.PreFeud] = ["No brakes tonight. Pulled them out. For you.", "I'm not racing. I'm just coming over there. Quickly."],
        [Moment.HitYou] = ["Bonk.", "You were in the space I was going to be in.", "That's how I say hello. Also how I say everything."],
        [Moment.GotHit] = ["Ha! Someone woke up!", "Ooh. That's the stuff. My turn."],
        [Moment.GotHitAgain] = ["Twice! I'm nearly insulted! I'm mostly impressed!", "You hit like a parked tram. Again! Again!", "Something fell off. Wasn't using it. Still counts."],
        [Moment.PassesYou] = ["Shift.", "Inside, outside, through. I picked through.", "Didn't see you. Did feel you."],
        [Moment.Passed] = ["Good. Now I can reach you.", "Go on, get ahead. I like a run-up."],
        [Moment.Payback] = ["That's yours back. Kept it warm.", "Even! Wait. Can't count that high. Not even!"],
        [Moment.FavourGiven] = ["Rocket hit my shield. Best bit of my day. You owe me nothing.", "Nobody blows you up but me. Rules."],
        [Moment.FavourTaken] = ["You blocked that? For me? That's disgusting. Thanks.", "Huh. Usually things just hit me. This is nice."],
        [Moment.Storm] = ["Ha ha ha! Do it again!", "Teeth are buzzing! Who wants a hug?"],
        [Moment.Water] = ["Can't slam water. Tried. It slams back.", "Who left the road out in the rain?"],
        [Moment.Wreck] = ["Worth it!", "Which bit's on fire? All right, which bit isn't?"],
        [Moment.Win] = ["First! Didn't even aim for it!", "Won. Forgot there was a race. Won it, though."],
        [Moment.Loss] = ["You win. I did more damage. Call it a draw. No? Fine.", "Good race. Think I left my nose in it."],
        [Moment.DuelDemand] = ["You. Me. Lap. Now. Then one of us gets a present.", "I'm done waiting for you to be in the way. One lap."],
        [Moment.DuelWon] = ["Mine! I'm going to hit someone with it!", "Come on, unbolt it. Or I pull. I'd like to pull."],
        [Moment.DuelLost] = ["#Take the engine. Third dent from the top was my favourite.", "Fair. You drove proper mean. I liked it.", "Have it. It was coming loose anyway. Everything is."],
        [Moment.PartFitted] = ["#My engine on your craft. Now I get to hit both.", "#It pulls right. You'll find out. There'll be a wall.", "You kept it! Good. Now I know where to aim.", "Looks better on you. I'll fix that."],
        [Moment.PartSold] = ["You sold it? You didn't even break it first?", "#That engine had my tooth in it. Keep an eye out.", "Swapped it for coins? Coins don't even go bang."],
        [Moment.PartReturned] = ["You gave it back. Nobody gives stuff back. What do I do with my face?", "All right. You're off the list. It's a short list. It was just you."],
        [Moment.WantsBack] = ["I'll have that engine back. In bits is fine.", "Hear it knock? That's my engine asking for me."],
        [Moment.FinalEnemy] = ["Been parked here an hour. Never been so bored. Come HERE."],
        [Moment.FinalAlly] = ["There you are! I'll go first and open things. Mostly walls."],
        [Moment.EndFeuds] = ["Line's open. Everybody hates us. Same time next week?"],
        [Moment.EndAllies] = ["Did a whole lap today. Hit nobody. Felt weird. Felt good."],
        [Moment.EndBalanced] = ["So we stop? We just stop? What's Tuesday for, then?"],
    };
}
