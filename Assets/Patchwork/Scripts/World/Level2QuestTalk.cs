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
                    "The king! He wasn't taken at all, he was HIDING!",
                    "In the biscuits. That's where I'd go too."
                } : CrabGossip(1));
            Says("Dr. Trowel", null,
                () => Tell("crab", "trowel") ? new[]
                {
                    "One go? Before the Ruins? Oh. Well. Good.",
                    "Only I'd set up a chair. And a notebook."
                } : CrabGossip(2));
            Says("Thimble", null,
                () => CrabGossip(0));
            Says("Ticket-master Tock", null,
                PassportLines,
                Mood(() => Seen("seam0"),
                    "Museum's closed. There's a hole in the floor. Three good thumps shuts it. I don't thump. I'm tickets.",
                    "You stitched it! I'd give you a free ticket, but you're already in."));
            // The Curator's Audit: Professor Plume sets it, keeps count, and marks it at the end.
            Says("Professor Plume", null,
                () => Tell("larder") ? new[]
                {
                    "Jars? Labelled? Then he isn't destroying the colour. He's COLLECTING it.",
                    "What for? I have a theory. I don't like my theory."
                } : null,
                () =>
                {
                    var audit = ExhibitAudit.Instance;
                    if (audit == null) return null;
                    if (Tell("connoisseur")) return new[]
                    {
                        "Five fakes, and not one real exhibit bothered!",
                        "I have a doctorate and I hit the nautilus. Twice. It was looking at me."
                    };
                    if (Tell("audit")) return new[]
                    {
                        "All five! Frauds, every one, with cards they wrote themselves.",
                        audit.Mistakes == 0 ? "And never a wrong guess." : "And only " + audit.Mistakes + (audit.Mistakes == 1 ? " real exhibit" : " real exhibits") + " walloped by mistake, which I shall overlook. They're sturdier than they look."
                    };
                    if (HasSecret("audit")) return null;
                    int found = audit.Found;
                    if (found == 0 && audit.Mistakes == 0) return new[]
                    {
                        "Five little exhibits on plinths are fakes, with cards they wrote themselves.",
                        "Card talks nonsense? Hit it twice. Card's true? Hands off!"
                    };
                    return new[]
                    {
                        found + " of the five fakes found" + (audit.Mistakes > 0 ? ", and " + audit.Mistakes + " real " + (audit.Mistakes == 1 ? "exhibit" : "exhibits") + " hit by mistake. Read the cards twice." : ". No mistakes yet. Keep reading.")
                    };
                },
                Mood(() => false,
                    "The Great Whale sings when she's seen. My theory? Simply manners.", null));
            Says("Mrs. Sudsbury", null,
                () =>
                {
                    if (Tell("dusties")) return new[]
                    {
                        "My dust bunnies! All five! I never thought of being the wind."
                    };
                    if (HasSecret("dusties")) return null;
                    return new[]
                    {
                        "Something's giggling under the History hall's dust sheets. Give them a puff of wind."
                    };
                },
                Mood(() => LensCount >= 2,
                    "This grey comes back worse every scrub. It isn't dirt. Dirt I understand.",
                    "Look, blue! I'd forgotten that skirting board was blue."));
            Says("Sergeant Stanchion", null,
                () => Tell("skittles") ? new[]
                {
                    "Three with one blow! That was not in the drill.",
                    "We shall call it the Patch Manoeuvre. Dismissed!"
                } : null,
                Mood(() => Seen("seam1"),
                    "The fossils are ROLLING! Stand aside when they rock, hit them when they fall over.",
                    "The fossils are fossils again. Carry on."));
            Says("Old Barnacle", null,
                () =>
                {
                    if (Tell("jar")) return new[]
                    {
                        "A jam jar? ...That's MY red! He bottled it like plums.",
                        "Unscrew it, lad. ...There she is."
                    };
                    if (HasSecret("jar") || GameState.IsLevelComplete(Level2Builder.SceneName)) return null;
                    return new[] { "Snip, snip, up in the rigging, and me ensign's red was gone! It'll be somewhere cold. Colour keeps better cold." };
                });
            Says("Squire Pim", null,
                Mood(() => ArmsWon,
                    "I'm not hiding. I'm guarding. From behind this plinth.",
                    "I saw the whole battle. With my eyes shut."));
            Says("Keeper June", null,
                () => Tell("torch") ? new[]
                {
                    "My torch! It's still ON!",
                    "Thank you. I'll write my name on it bigger."
                } : null,
                Mood(() => HasLens(1),
                    "Three ropes to a knot. Cut those first, or you'll never dent it.", null));
            Says("Keeper Oskar", null,
                Mood(() => HasLens(1),
                    "Something in the Lantern Deep has a light on. When it flares, swim sideways.", null));
            Says("Keeper Pippa", null,
                Mood(() => HasLens(1),
                    "There's one in the Frozen Sea too. It has TEETH.", null));
            // The two Easter eggs: a hint from whoever's nearest, and what they say afterwards.
            Says("Professor Hoot", null,
                Mood(() => SeamsShut >= Seams,
                    "The Fray live underneath, where all the knots are. Stitch a seam and they must find another way up.",
                    "Five seams shut. I can hear the building settle."),
                () => Tell("tidy", "hoot") ? new[]
                {
                    "All five seams, before a single lens? You mended the bag before you picked up the marbles.",
                    "I shall put that in a lecture. First I shall need a lecture."
                } : null,
                () =>
                {
                    if (Tell("hall", "hoot")) return new[]
                    {
                        "Hoo! You hit that wall nine times. I counted. ...Is that cake for anyone?"
                    };
                    if (HasSecret("hall")) return null;
                    return new[]
                    {
                        "The Founder's portrait hangs crooked. I've straightened it twice. It goes back."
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
                "Halt! ...That's one of the LENSES! I'm Wick, night watchman.",
                "All three go to Stella in the Observatory. Three Heartstrings wake the lift."
            };
            if (!Met) return new[]
            {
                "Halt! ...Oh, you're not grey. I'm Wick. The Fray pinched our telescope's three lenses!",
                "One's in the Hall of Arms, one's in the keepers' tanks, one ran off in a diving helmet.",
                "Take them up to Stella. Three Heartstrings wake the lift."
            };
            int n = LensCount;
            if (Tell("thimble", "wick")) return new[]
            {
                "You HIT him? The tall one? Can I have the thimble for lost property?"
            };
            if (Defended) return new[] { "It's ready! Why are you talking to ME? Go and look!" };
            if (n >= 3) return new[] { "All three! Quick, up to Stella! The lift's at the far end of the Sunken Ruins." };
            var lines = new List<string>();
            // Things he's heard about that he wasn't expecting to.
            if (Tell("rounds")) return new[]
            {
                "Every lamp lit! That's my job you've done. Look on the shelf behind me."
            };
            // Where things stand first (he only gets a few lines in), then whatever he's heard.
            int pages = PagesFound;
            if (pages >= Pages && !Seen("pages_told"))
            {
                Mark("pages_told");
                return new[]
                {
                    "My night book! The Unravelled King keeps the colour in jars, it says.",
                    "He bowed to me, the thief. Get those lenses back!"
                };
            }
            lines.Add(n == 0 ? "No lenses yet? They've a head start, that's all." : n == 1 ? "One lens! Two to go. You're doing better than I did." : "Two! One more and she can see again.");
            if (!HasLens(0)) lines.Add(ArmsWon ? "The Captain dropped something in the Hall of Arms. Go and look." : "Try the Hall of Arms, south side of the Sunken Ruins. Mind the portcullis.");
            else if (!HasLens(1)) lines.Add("Try the tanks, behind KEEPERS ONLY. Go in as Water. Marlow's count is " + ClotsCleared + " of 4 clear.");
            else if (!HasLens(2)) lines.Add("That helmet with legs was last seen in " + CrabPlaces[CrabStage] + ". The third hit of three flips it over.");
            if (Lamps != null && LampsLit > 0 && LampsLit < LampsTotal && !Seen("lamps_said")) { Mark("lamps_said"); lines.Add("Somebody's lighting my lamps! There's eight. Every one keeps the grey back."); }
            if (Tell("flawless", "wick")) lines.Add("The Castellan says they never laid a gauntlet on you. He's told me four times.");
            if (Tell("crab")) lines.Add("You flattened the helmet first go? I chased it for an hour. I'm a little jealous.");
            if (Tell("tidy", "wick")) lines.Add("Seams before lenses! Shut the doors, then chase the burglars. Tidy.");
            int shut = SeamsShut;
            if (shut < Seams) lines.Add(shut == 0 ? "And stitch those rips in the floor. Three hits shuts one. There's five." : shut + " of the five seams stitched. Keep at it.");
            if (pages > 0 && pages < Pages) lines.Add("You've found " + pages + " of my six torn-out pages. I can't remember how it ends!");
            return lines.ToArray();
        }

        // Tock and the Museum Passport: five hands-on machines, a stamp for each.
        string[] PassportLines()
        {
            var passport = MuseumPassport.Instance;
            if (passport == null) return null;
            if (Tell("passport")) return new[]
            {
                "Five stamps! The first full passport ever."
            };
            if (HasSecret("passport")) return null;
            int n = passport.Count;
            if (n == 0) return new[]
            {
                "No tickets, but here's a Museum Passport. Try the five hands-on machines.",
                "Turn things. Ring things. Post things."
            };
            return new[] { n + " of five stamps. " + (n >= 4 ? "Just the one to go!" : "Turn things. Ring things. Post things.") };
        }

        string[] MarlowLines()
        {
            if (Tell("whistle")) return new[]
            {
                "My whistle! Lost nineteen years! ...Still works."
            };
            if (HasLens(1)) return null;
            int n = ClotsCleared;
            if (n >= 4) return new[] { "All four clear! And something's shining where the last knot was." };
            if (n == 0) return new[]
            {
                "There's a grey knot in each of my four tanks, drinking the colour.",
                "Go in as Water. Hit it, back off when it swells, hit it again."
            };
            return new[] { n + " of four tanks clear! The glint's in one that's still knotted." };
        }

        string[] CastellanLines()
        {
            if (Tell("flawless", "castellan")) return new[]
            {
                "Not a scratch! In thirty years I've never seen it done."
            };
            if (HasLens(0)) return new[] { "Back on their plinths, a little dented. I shall polish all night. Bliss." };
            if (ArmsWon) return new[] { "It's over? The Captain dropped something round and blue. I didn't dare touch it." };
            return new[]
            {
                "Stay back! The armour's come alive, and the Knight has a blue glass lens!",
                "Go in and the portcullis drops. Three quick hits: the third moves a shield."
            };
        }

        bool riddleTurn;

        string[] StellaLines()
        {
            if (Defended && Tell("nomoth")) return new[]
            {
                "Not one moth got out!",
                "I had a broom ready. I feel a bit silly now. Go on, look!"
            };
            if (Tell("thimble", "stella")) return new[]
            {
                "Is that HIS thimble? You knocked it off his head?",
                "I have wanted a footstool up here for years."
            };
            if (Defended && !DialsSet)
            {
                // The rhyme for the star dials (two ways of telling it, so she'll always say it again).
                Mark("riddle");
                riddleTurn = !riddleTurn;
                if (riddleTurn) return new[]
                {
                    "She's not in the glass yet! The Fray spun the three star dials. Set them by the old rhyme:",
                    "\"Moons of the giant, as Galileo saw them. The year the comet kept its promise. The stars of the first catalogue, in hundreds.\"",
                    "Three cards hold the answers: the telescope's, the Comet Gallery's and the Night Sky's. Look for my gold stars."
                };
                return new[]
                {
                    "\"Moons of the giant, as Galileo saw them. The year the comet kept its promise. The stars of the first catalogue, in hundreds.\"",
                    "The answers are on three cards with gold stars: the telescope, the Comet Gallery, the Night Sky."
                };
            }
            if (Defended) return new[] { "She's in the glass! Up the steps. You earned the first look." };
            if (Fitted) return new[] { "The floor! Stitch it shut, or the moths will have the lenses again!" };
            int n = LensCount;
            if (n >= 3) return new[]
            {
                "You have them? All three? Hold them up to the light!",
                "Top. Middle. And the Eye Lens where your eye goes. There.",
                "Listen. That's a telescope that can see."
            };
            if (n == 0) return new[]
            {
                "Don't bother looking. They took the lenses, all three.",
                "It's a very expensive tube now. And it's nearly midnight!",
                "Ask Wick, downstairs in the Atrium. He saw where they went."
            };
            return new[] { n == 1 ? "One lens! That's one more than I had. Two to go." : "Two! Hurry: the whole dome hums when she's close." };
        }

        string[] CrabGossip(int place)
        {
            if (HasLens(2) || CrabBeaten) return null;
            int stage = CrabStage;
            if (place == 0)
            {
                if (stage == 0) return new[] { "A helmet! With LEGS! In the Atrium! It runs if you get close." };
                return new[] { "It went that way. Through the floor. I'm not making it up." };
            }
            if (place == 1)
            {
                if (stage == 1) return new[] { "There's a brass helmet in the Kelp Galleries. It hops. I don't like the hopping." };
                if (stage == 2) return new[] { "It went down a seam, toward the Sunken Ruins." };
                return null;
            }
            if (stage == 2) return new[]
            {
                "A diving helmet, about 1900. Six legs, which is not standard.",
                "When it rears up it'll charge. Step aside, let it tire, then hit it."
            };
            return null;
        }
    }
}
