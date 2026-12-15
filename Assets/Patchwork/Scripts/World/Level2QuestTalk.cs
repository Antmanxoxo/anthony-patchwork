using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // What everybody in the Oceanic Museum says about the Night Glass: who is given new lines
    // (WireTalk), how those lines take turns with their ordinary chatter (Says), and the lines
    // themselves. The story's rules and state are in Level2Quest.cs.
    public partial class Level2Quest
    {
        // Called once, from Start. For each person, the sources are listed most important first.
        void WireTalk()
        {
            Says("Keeper Marlow", null,
                MarlowLines);
            Says("The Castellan", null,
                CastellanLines);
            Says("Stella", StellaTalked,
                StellaLines);
            Says("Button", null,
                () => Tell("king") ? new[]
                {
                    "The king! You found the king! He wasn't taken at all, he was HIDING!",
                    "In the biscuits. Of course in the biscuits. That's where I'd go.",
                    "He says thank you. Well, he doesn't say anything, he's a chess piece. But he's stopped shutting his eyes."
                } : CrabGossip(1));
            Says("Dr. Trowel", null,
                () => Tell("crab", "trowel") ? new[]
                {
                    "You caught it in one go? Before it reached the Ruins? Oh. Well. Good. Very good.",
                    "It's only that I had a chair set up. And a notebook. I was rather looking forward to observing it."
                } : CrabGossip(2));
            Says("Thimble", null,
                () => CrabGossip(0));
            Says("Ticket-master Tock", null,
                PassportLines,
                Mood(() => Seen("seam0"),
                    "No tickets tonight. Museum's closed, on account of the floor has a hole in it and things keep coming out. Three good thumps closes it, Wick says. I am a ticket-master. I do not thump.",
                    "You stitched it! Lovely needlework. I'd give you a free ticket, but you're already in."));
            // The Curator's Audit: Professor Plume sets it, keeps count, and marks it at the end.
            Says("Professor Plume", null,
                () => Tell("larder") ? new[]
                {
                    "Jars? Labelled? With the tanks' own colours in them? Oh, that is very interesting. That is very interesting indeed.",
                    "He isn't destroying it, you see. He's COLLECTING it. One doesn't label what one means to throw away.",
                    "Which raises the question of what he wants it all for. I have a theory. I don't like my theory."
                } : null,
                () =>
                {
                    var audit = ExhibitAudit.Instance;
                    if (audit == null) return null;
                    if (Tell("connoisseur")) return new[]
                    {
                        "Five fakes found, and not one real exhibit so much as dusted in error. Do you know how rare that is?",
                        "I have a doctorate, and I hit the nautilus. Twice. In my defence it was looking at me.",
                        "A perfect eye. I shall say so in the annual report, and the annual report is read by as many as four people."
                    };
                    if (Tell("audit")) return new[]
                    {
                        "All five! The compass, the Moon, the shark, the starfish and the seahorse. Every one of them a fraud with a card it wrote itself.",
                        audit.Mistakes == 0 ? "And never a wrong guess." : "And only " + audit.Mistakes + (audit.Mistakes == 1 ? " real exhibit" : " real exhibits") + " walloped by mistake, which I shall overlook. They're sturdier than they look.",
                        "That's the trouble with the Fray, you see. They can copy the look of a thing. They cannot be bothered to find out what's true about it."
                    };
                    if (HasSecret("audit")) return null;
                    int found = audit.Found;
                    if (found == 0 && audit.Mistakes == 0) return new[]
                    {
                        "Five of the little exhibits on plinths are fakes: the Fray, sitting very still, with cards they wrote themselves.",
                        "If a card is nonsense, hit the thing twice. If it's true, leave it be. A fake blinks when you're not close."
                    };
                    return new[]
                    {
                        found + " of the five fakes found" + (audit.Mistakes > 0 ? ", and " + audit.Mistakes + " real " + (audit.Mistakes == 1 ? "exhibit" : "exhibits") + " hit by mistake. Read the cards twice." : ". No mistakes yet. Keep reading."),
                        "Remember: once to rattle it, twice to accuse it. And a fake blinks, when it thinks you're not close."
                    };
                },
                Mood(() => false,
                    "The Great Whale? She has gone over this spot every midnight since before there was a roof on it. The museum was built round the telescope, you know, not the other way about. She sings when she's seen. Nobody knows why. I have a theory that it's simply manners.", null));
            Says("Mrs. Sudsbury", null,
                () =>
                {
                    if (Tell("dusties")) return new[]
                    {
                        "My dust bunnies! All five! Blown out with the wind, were they? I never thought of being the wind."
                    };
                    if (HasSecret("dusties")) return null;
                    return new[]
                    {
                        "Something's giggling under the dust sheets in the History hall. Give them a good puff of wind."
                    };
                },
                Mood(() => LensCount >= 2,
                    "I've been scrubbing grey off the skirting boards since six o'clock and it comes back worse. It isn't dirt. Dirt I understand.",
                    "It's lifting! Look, that's blue under there. I'd forgotten that skirting board was blue."));
            Says("Sergeant Stanchion", null,
                () => Tell("skittles") ? new[]
                {
                    "Three with one blow! I saw that. That was not in the drill. I am putting it in the drill.",
                    "Henceforth it shall be known as the Patch Manoeuvre. Dismissed. Well done. Dismissed."
                } : null,
                Mood(() => Seen("seam1"),
                    "The big spiral fossils are out of their case and they are ROLLING. Stand aside when they rock. Hit them when they fall over. That is the whole of the drill.",
                    "Deep Time is secure. The fossils are fossils again. Carry on."));
            Says("Old Barnacle", null,
                () =>
                {
                    if (Tell("jar")) return new[]
                    {
                        "A jam jar? ...That's MY red. Off the ensign! He bottled it like plums.",
                        "Unscrew it, lad. ...There she is. Keep the jar."
                    };
                    if (HasSecret("jar") || GameState.IsLevelComplete(Level2Builder.SceneName)) return null;
                    return new[] { "Scissors. I heard scissors. Snip, snip, up in the rigging, and when I looked, the red had gone clean out of the ensign. If ye find it, it'll be somewhere cold. Colour keeps better in the cold. He'd know that." };
                });
            Says("Squire Pim", null,
                Mood(() => ArmsWon,
                    "I'm not hiding. I'm guarding this corner. From behind this plinth.",
                    "Did you see the Captain call the others back up? I did. I had my eyes shut, but I saw it."));
            Says("Keeper June", null,
                () => Tell("torch") ? new[]
                {
                    "My torch! It's still ON. That's a week of batteries, that is.",
                    "I put it down to tie a knot and the knot took longer than I thought. They always do. Thank you. I'll write my name on it bigger."
                } : null,
                Mood(() => HasLens(1),
                    "From up here you can see the ropes. Three to a knot, going off toward the corners. Cut those first, or you'll never so much as dent it.", null));
            Says("Keeper Oskar", null,
                Mood(() => HasLens(1),
                    "Mind the Lantern Deep. Something down there has a light on, and it isn't one of ours. When the light flares, swim sideways.", null));
            Says("Keeper Pippa", null,
                Mood(() => HasLens(1),
                    "The Frozen Sea's got one too. I saw teeth. I've never been so glad to be on this side of the glass.", null));
            // The two Easter eggs: a hint from whoever's nearest, and what they say afterwards.
            Says("Professor Hoot", null,
                Mood(() => SeamsShut >= Seams,
                    "The seams? The Fray lives on the back of everything. The Underside, where all the knots are. A seam is where it has picked its way through to the front. Stitch it and it has to find another way round.",
                    "Five seams shut. Do you know, I can hear the building settle. Like a quilt when you've finished the border."),
                () => Tell("tidy", "hoot") ? new[]
                {
                    "All five seams, before a single lens? Most people run after the shiny thing first. You mended the hole in the bag before you picked up the marbles.",
                    "I shall put that in the lecture. I don't have a lecture. I shall write a lecture and put that in it."
                } : null,
                () =>
                {
                    if (Tell("hall", "hoot")) return new[]
                    {
                        "Hoo! You walked into that wall nine times. I counted. ...Is the cake for anyone in particular?"
                    };
                    if (HasSecret("hall")) return null;
                    return new[]
                    {
                        "The Founder's portrait hangs crooked. Leave it crooked. I've straightened it twice, and I don't know why it goes back."
                    };
                });
        }

        // Gives somebody in the museum new things to say about the quest. Each source is asked in
        // turn; the first with something they haven't already said gets said (once), and when
        // none has anything new they go back to their own chatter. "talked" (if any) runs
        // whenever a conversation with them ends.
        void Says(string name, System.Action talked, params System.Func<string[]>[] sources)
        {
            ToyNpc npc = null;
            foreach (var n in FindObjectsByType<ToyNpc>(FindObjectsInactive.Exclude))
                if (n != null && n.Name == name) { npc = n; break; }
            if (npc == null) return;
            var old = npc.Lines;
            var heard = new string[sources.Length];
            npc.Lines = () =>
            {
                for (int i = 0; i < sources.Length; i++)
                {
                    var q = sources[i]();
                    if (q == null || q.Length == 0 || heard[i] == q[0]) continue;
                    heard[i] = q[0];
                    return q;
                }
                return old != null ? old() : new[] { "..." };
            };
            if (talked == null) return;
            var was = npc.TalkEnded;
            npc.TalkEnded = () => { if (was != null) was(); talked(); };
        }

        // A source for somebody who isn't part of the quest but can see it going on: one thing
        // to say while the trouble lasts, another (if any) once it's over.
        static System.Func<string[]> Mood(System.Func<bool> over, string during, string after)
        {
            return () =>
            {
                if (GameState.IsLevelComplete(Level2Builder.SceneName)) return null;
                string line = over() ? after : during;
                return line == null ? null : new[] { line };
            };
        }

        public void WickTalked()
        {
            if (Met) return;
            Mark("met");
            Narrator.Card("Chapter Two", "The Night Glass");
            Sfx.Play(SfxId.Checkpoint, 0.4f);
        }

        public string[] WickLines()
        {
            if (!Met && LensCount > 0) return new[]
            {
                "Halt! ...That's one of the LENSES. Wick, night watchman. You're putting my museum right, I see.",
                "Three lenses go in the telescope up in the Observatory. The lift there needs three Heartstrings, the golden threads in the big halls."
            };
            if (!Met) return new[]
            {
                "Halt! ...Oh, you're not grey. Wick, night watchman. The Fray took the three lenses from the Night Glass, our great telescope.",
                "Without them nobody sees the Great Whale go over at midnight, and the colour goes. One's in the Hall of Arms, one's in the keepers' tanks, one walked off in a diving helmet.",
                "Take them up to Stella in the Observatory. The lift needs three Heartstrings. Hit things three times: the third hit counts."
            };
            int n = LensCount;
            if (Tell("thimble", "wick")) return new[]
            {
                "You HIT him? The tall one? With the thimble? I want it for the lost property cupboard."
            };
            if (Defended) return new[] { "It's ready? Then what are you doing down here talking to me? Go and look, before she's gone over!" };
            if (n >= 3) return new[] { "All three! Up to Stella with them, quick as you can. The lift's at the far end of the Sunken Ruins." };
            var lines = new List<string>();
            // Things he's heard about that he wasn't expecting to.
            if (Tell("rounds")) return new[]
            {
                "Every lamp on my round, lit! That's my job you've done. Have a look at the lost property shelf behind me."
            };
            // Where things stand first (he only gets a few lines in), then whatever he's heard.
            int pages = PagesFound;
            if (pages >= Pages && !Seen("pages_told"))
            {
                Mark("pages_told");
                return new[]
                {
                    "My night book, every page! The toys in Toybox Town call him the Unravelled King. The colour he takes ends up in his jars.",
                    "He bowed to me, the thief. Get those lenses back, and let him watch you do it."
                };
            }
            lines.Add(n == 0 ? "No lenses yet? No shame in it. It's a big museum and they've a head start." : n == 1 ? "One lens back. Two to find. You're doing better than I did." : "Two! One more and she can see again.");
            if (!HasLens(0)) lines.Add(ArmsWon ? "The Hall of Arms has gone quiet. Whatever the Captain dropped is still lying in there." : "The Hall of Arms is through the Sunken Ruins, south side. Mind the door. I don't like the look of that portcullis.");
            else if (!HasLens(1)) lines.Add("The tanks are behind the big aquarium: the door marked KEEPERS ONLY. You'll want to be Water to go in. Marlow's count is " + ClotsCleared + " of 4 clear.");
            else if (!HasLens(2)) lines.Add("That helmet with legs was last seen in " + CrabPlaces[CrabStage] + ". Nothing dents it but a really good wallop, the third of three. Then it's on its back, and it's yours.");
            if (Lamps != null && LampsLit > 0 && LampsLit < LampsTotal && !Seen("lamps_said")) { Mark("lamps_said"); lines.Add("Somebody's been lighting my lamps. There's eight on the round, and they all went out at dusk. Every one you turn up, the grey backs off a bit. I'd do it myself, but I'm holding this door."); }
            if (Tell("flawless", "wick")) lines.Add("The Castellan says you went through the whole Hollow Guard and they never laid a gauntlet on you. He's told me four times. He's started acting it out.");
            if (Tell("crab")) lines.Add("You caught the helmet before it could run? Flat on its back, first go? I chased that thing round the Atrium for an hour. I'm not jealous. I'm a little jealous.");
            if (Tell("tidy", "wick")) lines.Add("All five seams stitched, and not a lens in your pocket yet. You're a tidy sort. Shut the doors before you chase the burglars. My mother was the same.");
            int shut = SeamsShut;
            if (shut < Seams) lines.Add(shut == 0 ? "And mind the seams. Rips in the floor, five of them: that's how they came up. Things keep climbing out till somebody stitches them shut. Three hits does it." : shut + " of the five seams stitched. Every one you shut is one less way in for them, and it'll tell at the end, mark my words.");
            if (pages > 0 && pages < Pages) lines.Add("You've found " + pages + " of the six pages out of my night book. Keep an eye out for the rest; I wrote down everything I saw, and I can't for the life of me remember the end of it.");
            return lines.ToArray();
        }

        // Tock and the Museum Passport: five hands-on machines, a stamp for each.
        string[] PassportLines()
        {
            var passport = MuseumPassport.Instance;
            if (passport == null) return null;
            if (Tell("passport")) return new[]
            {
                "Five stamps! A full passport, the first ever. You're an honorary member now."
            };
            if (HasSecret("passport")) return null;
            int n = passport.Count;
            if (n == 0) return new[]
            {
                "No tickets, but here: a Museum Passport. Try the five hands-on machines for a stamp each.",
                "Turn things. Ring things. Post things. That's what they're for."
            };
            return new[] { n + " of five stamps. " + (n >= 4 ? "Just the one to go!" : "Have you tried them all? Turn things. Ring things. Post things.") };
        }

        string[] MarlowLines()
        {
            if (Tell("whistle")) return new[]
            {
                "My whistle! Lost nineteen years in the Coral Nursery cave. ...Still works. Thank you."
            };
            if (HasLens(1)) return null;
            int n = ClotsCleared;
            if (n >= 4) return new[] { "Clear! All four! And there's something shining in the water where the last knot was. Go on, it's yours." };
            if (n == 0) return new[]
            {
                "The Fray tied a grey knot in each of my four tanks. It's drinking the colour out.",
                "Go in as Water from the catwalk. Hit the knot, back off when it swells, then hit it again. One of them has something glinting in it."
            };
            return new[] { n + " of four tanks clear. I can see the colour coming back from here. Keep going: the one with the glint in it is still knotted up." };
        }

        string[] CastellanLines()
        {
            if (Tell("flawless", "castellan")) return new[]
            {
                "Not a scratch! Thirty years Castellan and I've never seen it done. I shall have a brass plate made."
            };
            if (HasLens(0)) return new[] { "They're back on their plinths. A little dented. I shall be up all night with the polish, and I shan't mind one bit. Thank you." };
            if (ArmsWon) return new[] { "It's over? It's over. He dropped something, the Captain. Round and blue. It's lying in the aisle; I didn't dare touch it." };
            return new[]
            {
                "Stay back from the aisle! The armour's come alive, and the Knight has a blue glass lens on his chest.",
                "Go down there and the portcullis drops. Three quick hits: the third moves a shield."
            };
        }

        bool riddleTurn;

        string[] StellaLines()
        {
            if (Defended && Tell("nomoth")) return new[]
            {
                "Not one. Not one moth got out. You had that seam shut before it could so much as cough.",
                "I had a broom ready and everything. I feel a bit silly holding it now. Go on. Go and look."
            };
            if (Tell("thimble", "stella")) return new[]
            {
                "Is that HIS? The thimble? You knocked it off his head?",
                "Put it under the telescope. No, really. It's exactly the right height for a footstool, and I have wanted a footstool up here for years."
            };
            if (Defended && !DialsSet)
            {
                // The rhyme for the star dials (two ways of telling it, so she'll always say it again).
                Mark("riddle");
                riddleTurn = !riddleTurn;
                if (riddleTurn) return new[]
                {
                    "Every lens where it belongs. But she's not in the glass yet: it's pointing at empty sea. The Fray spun the star dials.",
                    "There are three dials on the console behind the telescope, and every keeper sets them by the old rhyme:",
                    "\"Moons of the giant, as Galileo saw them. The year the comet kept its promise. And the stars of the first catalogue, in hundreds.\"",
                    "My memory is all stars and no numbers, I'm afraid. But the answers are written on the museum's own cards: the telescope's, one in the Comet Gallery, and one in the Night Sky Gallery. I've put a gold star over each."
                };
                return new[]
                {
                    "The rhyme again? \"Moons of the giant, as Galileo saw them. The year the comet kept its promise. The stars of the first catalogue, in hundreds.\"",
                    "The telescope's own card, the Comet Gallery, the Night Sky Gallery. Read them, then turn the dials. Gold stars over all three."
                };
            }
            if (Defended) return new[] { "She's in the glass. Every lens where it belongs, every dial right. Go on, up the steps. You earned the first look." };
            if (Fitted) return new[] { "The floor! It's come open! Stitch it, stitch it shut, or the moths will have the lenses out again!" };
            int n = LensCount;
            if (n >= 3) return new[]
            {
                "You have them? All three? Oh, hold them up. Hold them up to the light.",
                "The Object Glass at the top. The Field Lens in the middle. The Eye Lens where your eye goes. There. There. And... there.",
                "Listen. Do you hear that? That's a telescope that can see."
            };
            if (n == 0) return new[]
            {
                "Don't look through it. There's nothing to see. They took the lenses, all three, while I was winding the dome.",
                "It's a tube without them. A very expensive tube, pointing at a whale it can't see. And it's nearly midnight.",
                "The watchman's downstairs in the Atrium, if you want to help. Wick. He saw where they went."
            };
            return new[] { n == 1 ? "One lens! One's not enough to see by, but it's one more than I had. Two to go." : "Two! Just one more. Hurry: I can feel her getting close. The whole dome hums when she's close." };
        }

        string[] CrabGossip(int place)
        {
            if (HasLens(2) || CrabBeaten) return null;
            int stage = CrabStage;
            if (place == 0)
            {
                if (stage == 0) return new[] { "Did you see it? A helmet! With legs! It's been sitting in the middle of the Atrium all evening, looking at people. It runs if you get close." };
                return new[] { "The helmet thing went that way. Through the floor. I'm not making it up." };
            }
            if (place == 1)
            {
                if (stage == 1) return new[] { "There's a brass helmet in the Kelp Galleries and it's got the chess pieces with it. They hop. I don't like the hopping." };
                if (stage == 2) return new[] { "It went through a seam in the carpet. Toward the Sunken Ruins, I think. It can't have many places left." };
                return null;
            }
            if (stage == 2) return new[]
            {
                "Fascinating specimen. A standard diving helmet, brass, about 1900, and six legs, which is not standard.",
                "It's stopped running. I think it's run out of museum. When it rears up, it means to charge. Step aside, let it tire itself, then hit it properly."
            };
            return null;
        }
    }
}
