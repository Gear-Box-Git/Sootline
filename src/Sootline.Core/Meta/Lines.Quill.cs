namespace Sootline.Core;

/// <summary>Brother Quill keeps services for the storm. The congregation is mostly pylons. Drier than he sounds.</summary>
public static partial class Lines
{
    static readonly Dictionary<Moment, string[]> Quill = new()
    {
        [Moment.PreAlly] = ["I mentioned you to the storm. It has agreed to consider someone else.", "Walk beside me, Seven. The wires are in a gentle mood."],
        [Moment.PreEven] = ["The storm asked who you were. I said I would find out.", "Peace upon your bearings, Seven. They sound as if they need it."],
        [Moment.PreSore] = ["I forgave you at dawn. By noon it had worn off.", "The wires hum your number. It is not a happy hum."],
        [Moment.PreFeud] = ["I have asked for a sign. I have asked for it to land on you.", "Tonight's reading is short. It is your name, and then a loud noise."],
        [Moment.HitYou] = ["Receive this in the spirit in which it was thrown.", "So it was foretold. By me, just now.", "Go in peace. Go sideways, by the look of it."],
        [Moment.GotHit] = ["I turn the other fin. I have only the two.", "A test. I do hope it is a test."],
        [Moment.GotHitAgain] = ["The first I forgave. The second I shall have to look up.", "Seven, the patience of the wires is long. Mine is a rental.", "I am composing a sermon. You are in all of it."],
        [Moment.PassesYou] = ["The way was opened. Also you braked.", "I pass, as all weather passes.", "Do not chase me. Chase the quiet. It is up here with me."],
        [Moment.Passed] = ["Go before me, then. Someone must be struck first.", "The hasty shall lead, and find the corner."],
        [Moment.Payback] = ["What was sent has been returned. Balance hums again.", "That was not anger. That was maintenance."],
        [Moment.FavourGiven] = ["The bolt was meant for another day. I have postponed it.", "Shelter is the oldest rule we have. Get under."],
        [Moment.FavourTaken] = ["You stood in the way for me. The brass will be told.", "Unearned kindness. The hardest sort to answer."],
        [Moment.Storm] = ["There you are, old friend. Nine seconds. Let us talk.", "It speaks! It says ow. No, that was me."],
        [Moment.Water] = ["The sea keeps no wires and answers no questions. I mislike it.", "Baptised again. That is four times since the start."],
        [Moment.Wreck] = ["I am brought low. Roughly eleven feet.", "Gather my rings, would you? There should be seven."],
        [Moment.Win] = ["First. The storm rode with me, and it weighs nothing.", "I give thanks. I also give second place, to you."],
        [Moment.Loss] = ["You were carried by something. I should like its name.", "Defeat is quiet. I have always rather liked quiet."],
        [Moment.DuelDemand] = ["The wires will not rest until this is settled. Nor will my left eye. One lap.", "Come under the pylons, Seven. One lap, one offering."],
        [Moment.DuelWon] = ["Your part shall hang in the substation, with the others.", "An offering. The storm accepts. I accept on its behalf."],
        [Moment.DuelLost] = ["#The rod is yours. Seven rings. Ask before you polish them.", "It chose you. Do try to deserve it on wet days.", "Let it be taken. I was told to own less. I had hoped to choose which less."],
        [Moment.PartFitted] = ["#You carry my rod now. The sky will mistake you for me. I am sorry.", "#It has taken seven bolts for me. I wonder what it will do for you.", "You have grafted my branch to your tree. We shall see what falls off.", "Wear it humbly. It was blessed, and also glued."],
        [Moment.PartSold] = ["You sold a holy thing for scrap. The storm keeps receipts.", "I buried two aerials with more care than that."],
        [Moment.PartReturned] = ["It is returned. The hum is whole. Listen. No? Well, I can hear it.", "I had prepared a curse. I shall use it on the damp instead."],
        [Moment.WantsBack] = ["My rod sings on your roof. It is singing the wrong hymn.", "Seven rings of mine ride with you. They are counting."],
        [Moment.FinalEnemy] = ["The storm brought me ahead of you. It wished to watch."],
        [Moment.FinalAlly] = ["I asked the weather to wait for you. It is standing over there. Quickly."],
        [Moment.EndFeuds] = ["The road is open and every heart is shut. I shall ring the bell regardless."],
        [Moment.EndAllies] = ["The congregation has grown to eight. I shall need a second bench."],
        [Moment.EndBalanced] = ["Neither blessed nor cursed. The wires call that fair weather."],
    };
}
