namespace Sootline.Core;

/// <summary>Marl owns Yard 9 and the debts that come with it. Gruff, practical, tea.</summary>
public static partial class Lines
{
    static readonly Dictionary<Moment, string[]> Marl = new()
    {
        [Moment.Missed] = ["Not enough. The road is still there. So are you. Again.", "I have seen worse. I have also seen better, an hour later. Go again.", "You learned where the wall is. That is worth something. Not money."],
        [Moment.Vouched] = ["I had a word with the marshal. You are through. Do not ask what the word was.", "Enough. I signed you in for the next one. My name still opens some gates."],
        [Moment.Shop] = ["Look with your eyes. Then with your scrap.", "Everything here worked once. Most of it more than once.", "That one? It gives with one hand. Read the tag for the other hand."],
        [Moment.LowScrap] = ["That is not enough. That is not even nearly enough for the bolts.", "I do not do credit, Seven. Look who I would be lending to."],
        [Moment.DuelAdvice] = ["Never stake a thing you love. Starter parts stay here, whatever happens.", "Win, and you choose: fit it, sell it, give it back. They remember which.", "Send the part home and they may stand beside you. Bolt it on and they will not."],
        [Moment.PartFitted] = ["Fits. Cheers up the whole rear end. They will want it back, mind."],
        [Moment.PartSold] = ["Weighed and paid. I will put it on the shelf, in case you grow a conscience."],
        [Moment.PartReturned] = ["You gave it back? Hm. I will make a second cup."],
        [Moment.EndFeuds] = ["You opened the Line. You also cost me three windows. Freight at six, Seven."],
        [Moment.EndAllies] = ["They are all in my yard, eating my biscuits. I blame you. Sit down."],
        [Moment.EndBalanced] = ["Road is open and the sums come out. I never ask more of anyone."],
        [Moment.SeasonTwo] = ["They want it run again, faster, with witnesses. I said you were busy. You are not."],
        [Moment.Idle] = ["Mind the welder. And the puddle. Mostly the puddle near the welder.", "Nine crews had this yard before me. I kept the kettle and the draught.", "That craft was a coal barge's bad idea. Then it was mine. Now it is yours.", "People ask what you look like under there. I say, punctual."],
    };
    static readonly (Skill, string)[] MarlLessons =
    [
        (Skill.Throttle, "Right. Foot down, hands loose. Nobody is chasing you yet."),
        (Skill.Steer, "Small hands on the wheel. She turns before you think she will."),
        (Skill.AirBrake, "Tight bend? Lean on one air brake. Let it bite, then let it go."),
        (Skill.Turbo, "Turbo is for straights. Spend it all, the tank fills each lap."),
        (Skill.Rockets, "Slug flies straight. Hound follows. You can carry three. Do not juggle them."),
        (Skill.Shield, "White ring means a rocket. Hold your shield and it is somebody else's problem."),
        (Skill.Reflect, "Raise it late, as the ring shuts, and you send the thing home."),
        (Skill.Elimination, "Leader starts a lap, last one goes out. So do not be last. That is all I have."),
        (Skill.Slam, "Slam shoves whoever is beside you. Near a wall, it shoves harder."),
        (Skill.Strike, "Lightning makes you quick, then makes you sorry. Watch the count."),
        (Skill.PassCharge, "Line up nose to tail and hand the charge on. They will thank you. They will not."),
        (Skill.Teams, "Two of you, one score. Yes, you have to be nice to them."),
        (Skill.Cover, "Shield up beside somebody and it covers them too. People remember that."),
        (Skill.DoubleCharge, "Carry a charge over the line and the points double. Or you do, in pain."),
        (Skill.GroundCharge, "Nobody near? Slam the road and the charge goes to ground."),
        (Skill.Swell, "Do not fight a crest. Hit it square and fly. Air is quicker than water."),
        (Skill.Gates, "Red buoys mark deep water. Go between. The weed takes anyone who does not."),
        (Skill.WaterWall, "Slam out here and you leave a wall behind you. Rude. Effective."),
        (Skill.Wake, "Every wake stays a while. Behind is rough, in front is flat. So be in front."),
        (Skill.Everything, "Unsafe class now. The plate that said maximum? I use it as a tea tray."),
        (Skill.LongHaul, "One run. No laps, no second look. Tank fills at every quarter."),
        (Skill.Duel, "One lap, two of you. The loser hands over a part. Never anything you need."),
    ];
    static readonly (string before, string after)[] MarlStory =
    [
        ("The Soot Line fed this city till the Reach shut it. Win The Long Haul, it opens.", "Craft came back. Driver came back. That is a good first night in my book."),
        ("No rivals tonight. Just you and that bell. The bell has never lost its temper.", "Marshals saw that. They wrote seven down and underlined it."),
        ("Rockets are legal tonight. They fell off a freight list. So did you, near enough.", "You hit people. They have names, and long memories. Learn both."),
        ("They know your number now. Expect post. Send some of it back.", "See the scrapes? That is their paint. I could buff it out. I will not."),
        ("Last one round pays for the lamps. We cannot pay for the lamps.", "That is The Stacks done. Next is The Works. Wear something that is not metal."),
        ("The Works never switched off. Nobody left knows how. Mind the sky.", "You smell of pennies. That is normal out there."),
        ("Pairs tonight. I put you with whoever minds you least.", "Two crews in one yard and no shouting. I did not know what to do with myself."),
        ("Three freight firms are watching. They pay for nerve. They do not pay for funerals.", "One of the firms asked your name. I told them it was a number."),
        ("Lights go out one lap at a time. Stay where the light is.", "That buys our ticket to The Sump. I am sorry. You will need boots."),
        ("They sank the last mile of the Line and called it a harbour. That is The Sump.", "First night on bad water and you only drank a little of it."),
        ("The pilots marked a channel by hand before they left. Fly their gates.", "Nan says you read water well. She has not said that since the flood."),
        ("Somebody wants the Line kept shut. There is money in slow. Go and be quick.", "They offered me cash to keep you home. I spent the evening laughing."),
        ("Pairs again, in a swell. Hold on to each other. Not literally.", "One more act, Seven. The permit board sits on Friday. They hate Fridays."),
        ("Back to The Stacks, and everyone you ever hit has come to watch.", "You used to be cargo. Now they clear the road when they hear you."),
        ("Permit night. Finish well and Yard 9 has a place on The Long Haul.", "It is signed. Stacks to sea, one run. I have not slept. I made sandwiches."),
        ("City, storm and water, end to end. I ran it once. Bring me the other half.", "Listen. That is a freight horn. Nine years, Seven. Nine years."),
    ];
}
