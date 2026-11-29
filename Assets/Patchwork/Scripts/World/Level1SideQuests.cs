using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // Toybox Town's side quests, all in one place: who asks, what for, how far along it is, and
    // where the marker points. A quest shows up in the quest menu once Patch has heard of it
    // (from whoever asks, or from Crier Hollerby, who tells of every errand round the town),
    // or once it's done. Anyone with a quest Patch hasn't asked them about yet wears a gold "!".
    //
    // Every quest ends back with whoever asked. They thank Patch, give him a bonus, pin his
    // pennant on the Roll of Good Turns in Wedding Square (Level1Favours), and pass him on to
    // somebody else who needs a hand, so one good turn leads to the next. All fifteen done earns
    // the Friend of the Town merit and a gold crown on the board.
    public partial class Level1Guide
    {
        class Errand
        {
            public string Id, Title, Giver, Summary, TargetLabel;
            public bool Rumour;                      // Crier Hollerby tells of it too
            public bool InRoom;                      // the giver lives through a door, off the map
            public string Next;                      // the quest their thanks pass Patch on to
            public string[] Thanks;                  // what they say when Patch comes back
            public System.Func<bool> Done;
            public System.Action<QuestEntry> Steps;
            public System.Func<Vector3?> Target;
        }

        // The Heartstrings, with where to look for the ones not found yet.
        static readonly string[][] HeartstringNames =
        {
            new[] { "L1_hs_knots", "Knot a Problem", "(Little Ted's six grey knots)" },
            new[] { "L1_hs_race", "Race the Canal", "(Bun's race along the promenade)" },
            new[] { "L1_hs_tangle", "Tin Tangle", "(the Snarlings in the barracks)" },
            new[] { "L1_hs_belfry", "Belfry Thread", "(high on the clock tower's balcony)" },
            new[] { "L1_hs_cloud", "Cloud Patch", "(ride the steam off Chimney Lane's spire)" },
            new[] { "L1_hs_bubbles", "The Cauldron's Lookout", "(up the bubbles in the Pleasance)" },
        };

        List<Errand> errands;

        static bool Got(string id) { return GameState.IsCollected(id); }
        static string Jewel(int i) { return Level1Builder.MarbleIds[i]; }
        static bool Met(string id) { return Seen("met_" + id); }
        static bool Heard(string id) { return Met(id) || Seen("heard_" + id); }
        static bool Thanked(string id) { return Seen("thanked_" + id); }
        const int GoodTurnBonus = 300;

        static int GoodTurns()
        {
            int n = 0;
            foreach (var id in Level1Builder.FavourIds) if (Thanked(id)) n++;
            return n;
        }

        List<Errand> Errands()
        {
            if (errands != null) return errands;
            errands = new List<Errand>
            {
                // ----- In town -----
                new Errand
                {
                    Id = "knots", Title = "Knot a Problem", Giver = "Little Ted",
                    Summary = "Six grey knots of Fray are tied round town: on the bridge, up on the pigeon loft, on the Teapot Inn's roof and more. Jump on top of each one to pop it.",
                    Done = () => Got("L1_hs_knots"),
                    Steps = e => e.Step("Pop the grey knots  (" + KnotsPopped() + "/6)", KnotsPopped() >= 6 || Got("L1_hs_knots"))
                                  .Step("Take the Heartstring that appears by the square", Got("L1_hs_knots")),
                    Target = NextKnot, TargetLabel = "A grey knot",
                    Next = "race",
                    Thanks = new[] { "You popped them ALL? You're the best stomper in the whole town!",
                                     "Your pennant's going up on the Roll of Good Turns. And Bun says nobody can beat her race on the promenade. I bet you can." },
                },
                new Errand
                {
                    Id = "race", Title = "Race the Canal", Giver = "Bun",
                    Summary = "Bun's stopwatch is at the south end of the promenade. Touch it, then grab every ring along the canal before the time runs out. Bun's record is twelve seconds.",
                    Done = () => Got("L1_hs_race"),
                    Steps = e => e.Step("Win the race and take the Heartstring", Got("L1_hs_race")),
                    Target = () => QuestGuide.NpcAt("Bun"), TargetLabel = "Bun",
                    Next = "tangle",
                    Thanks = new[] { "You beat the clock! I wasn't trying very hard, mind. I was. Well done.",
                                     "Sergeant Tock's been grumbling about Snarlings in the barracks for a week. Go and stomp some for him!" },
                },
                new Errand
                {
                    Id = "tangle", Title = "Tin Tangle", Giver = "Sergeant Tock",
                    Summary = "Snarlings, little grey tangles of Fray, have taken the barracks through the clock tower's arch. Jump on their heads to unravel them, and mind their nips.",
                    Done = () => Got("L1_hs_tangle"),
                    Steps = e => e.Step("Unravel every Snarling in the barracks", Got("L1_hs_tangle"))
                                  .Step("Take the Heartstring", Got("L1_hs_tangle")),
                    Target = () => new Vector3(0f, 0f, 46f), TargetLabel = "The barracks",
                    Next = "bigtop",
                    Thanks = new[] { "Barracks clear! Snarlings unravelled! Ten-HUT, soldier!",
                                     "Your pennant goes on the Roll of Good Turns, by order. And those mummers by the square have a grumpy beast that wants a lesson." },
                },
                new Errand
                {
                    Id = "bigtop", Title = "The Mummers' Tent", Giver = "Ringmaster Rufus",
                    Summary = "The travelling mummers have pitched their striped tent by the square. Inside: the Grumblewool, a game of Whack-a-Snarl, and a trapeze with something shiny at the far end.",
                    Done = () => Got(Level1Builder.BossBeatenId) && Got(Jewel(12)) && Got(Jewel(13)),
                    Steps = e => e.Step("Beat the Grumblewool in the ring", Got(Level1Builder.BossBeatenId))
                                  .Step("Win at Whack-a-Snarl: fifteen Snarls in thirty seconds", Got(Jewel(12)))
                                  .Step("Swing across the trapeze to the far platform", Got(Jewel(13))),
                    Target = () => Spot("bigtop"), TargetLabel = "The Mummers' Tent",
                    InRoom = true, Next = "squire",
                    Thanks = new[] { "Bravo! Bravissimo! The beast beaten, the Snarls whacked and the trapeze flown!",
                                     "You've the makings of a mummer, little one. Or a knight. Squire Bodkin at the Lists could do with seeing how it's done." },
                },

                // ----- Round the town and the country (Crier Hollerby's news) -----
                JewelErrand("scaffold", 16, "The Apprentice's Jewel", "Mason Mortarby",
                    "Mason Mortarby's apprentice left something shiny on the top deck of the scaffold round the keep, and won't go back up for it. Heights, he says.",
                    null, "Climb the scaffold's ramps to the top deck",
                    false, "maze", "My apprentice's jewel, fetched down off the top deck! He'll be ever so embarrassed. Good.",
                    "Mistress Clipwell swears there's another in the heart of her maze. Keep one hand on the hedge, she says. I never could."),
                JewelErrand("cellar", 17, "Under the Quay", "Captain Treacle",
                    "Humming's been heard under the quay at night. A grate half under the water in the canal's west wall leads down to old cellars, and only something runny could squeeze through it.",
                    "Find the way in at the canal's waterline, as Water", "Climb Captain Treacle's crates to the top shelf",
                    true, "well", "You climbed my crates! Most folk just pinch them.",
                    "If you see Captain Buttonbeard up on the hill, tell him Treacle says ahoy. We sailed together once, before he ran aground. Arr."),
                JewelErrand("burrow", 18, "The Round Door", "Old Hob",
                    "There's a little round door in the wall of Thread Ravine. Nobody's knocked on it in years.",
                    "Knock at the round door in Thread Ravine", "Hop up the toadstools to Old Hob's root shelf",
                    true, "woodcutter", "You found it, and you came back to tell an old toy about it. Nobody does that.",
                    "Burl the woodcutter buried something in Westwood once. He told me, then forgot he had. Go and see him."),
                JewelErrand("maze", 19, "The Bramble Maze", "Mistress Clipwell",
                    "There's a crown jewel at the heart of the Bramble Maze, on the green inside the old town's west wall. The trick, says Mistress Clipwell, is to keep one hand on the hedge.",
                    null, "Find your way to the heart of the maze",
                    false, "burrow", "Out already? Forty years I've clipped that maze, and I still take a ball of string in.",
                    "Old Hob planted the first bramble with me, down in Thread Ravine. Knock on his round door. He'd love the company."),
                JewelErrand("squire", 20, "The Squire's Trial", "Squire Bodkin",
                    "At the Lists, south of the orchard, the squires run a trial: step on the stopwatch, run up the lane, round the quintain and back down over the hay bales, catching every purple bubble before the time's up.",
                    null, "Beat the clock",
                    false, "harvest", "You beat the clock! Sir Thimble will be livid. I mean, delighted.",
                    "Farmer Furrow wants quick feet for the harvest, out off the King's Road. Tell him the Blue sent you."),
                JewelErrand("sails", 21, "Up the Windmill", "Miller Grist",
                    "The Fray spun Miller Grist's sails so fast they shook a crown jewel off the windmill's gallery. It's still up there, round the back.",
                    null, "Climb the steps round the back of the windmill, clear of the sails",
                    false, "lookout", "My jewel, back from the gallery, and you've still got both ears! Splendid.",
                    "Lookout Lark in the old oak by the Pod's meadow saw the whole thing through her telescope. She keeps a chest up there for climbers."),
                JewelErrand("woodcutter", 22, "Burl's Lucky Jewel", "Woodcutter Burl",
                    "Burl the woodcutter buried his lucky jewel by the stump with the red ribbon, at his camp in Westwood, so the Fray wouldn't find it.",
                    null, "Dig where the ground glints, by the stump with the red ribbon",
                    false, "sails", "My lucky jewel! Mind, it was luckier buried. Well, it's yours now.",
                    "I cut the timbers for Miller Grist's windmill, you know. Says she's lost something up on the gallery."),
                JewelErrand("lookout", 23, "The Lookout Oak", "Lookout Lark",
                    "Out by the Pod's meadow, Lookout Lark keeps watch from an old oak, and there's a chest at the top for anyone who climbs that far.",
                    null, "Climb to the lookout deck and open the chest",
                    false, "lilypad", "You climbed it! Ahoy, ahoy! I'll shout it from the top of the tree.",
                    "Through the telescope I saw Tilda Tench's float wash up on the willow island, up at the Weft Ford. Something shiny with it, too."),
                JewelErrand("well", 24, "The Wishing Well", "Wellbert",
                    "They say Gate Hamlet's well grants wishes, to the right sort of visitor. Something runny, perhaps.",
                    "Go down the hamlet's well, as Water", "Reach the top ledge",
                    true, "cellar", "Down the well and up again! That's my kind of visitor.",
                    "Here's a secret: the well water runs all the way to the cellars under the quay. There's a smuggler down there. A nice one. Mostly."),
                JewelErrand("lilypad", 25, "Tilda's Lucky Float", "Tilda Tench",
                    "Tilda Tench, fishing at the Weft Ford north of town, lost her lucky float on the willow island upstream. Something shinier washed up there too.",
                    null, "Hop the lily pads from the ford out to the willow island",
                    false, "well", "My float! And you didn't fall in once. Well. Not twice.",
                    "This water comes all the way from Gate Hamlet's well, they say. Wellbert lives at the bottom of it. Odd fellow. Lovely hat."),
                JewelErrand("harvest", 26, "The Cabbage Harvest", "Farmer Furrow",
                    "Bubbles have got all down the rows of Farmer Furrow's cabbage field, off the King's Road. Step on the stopwatch and catch every one before the time's up.",
                    null, "Beat the clock",
                    false, null, "Every furrow cleared! Have a cabbage. Have two. Have... no, that's enough cabbages.",
                    "There's a board in Wedding Square with a pennant for every good turn done in town. Yours is going up. Tell the Mayor I said so."),
            };
            return errands;
        }

        // An errand whose prize is a crown jewel. meet (if any) is the step of finding whoever
        // asked, for errands where finding them is half the job.
        Errand JewelErrand(string id, int jewel, string title, string giver, string summary, string meet, string task,
            bool inRoom, string next, params string[] thanks)
        {
            string jewelId = Jewel(jewel);
            return new Errand
            {
                Id = id, Title = title, Giver = giver, Summary = summary, Rumour = true, InRoom = inRoom, Next = next, Thanks = thanks,
                Done = () => Got(jewelId),
                Steps = e =>
                {
                    if (meet != null) e.Step(meet, Met(id) || Got(jewelId));
                    e.Step(task + ", and take the crown jewel", Got(jewelId));
                },
                Target = () => Spot(id) ?? JewelPos(jewelId),
                TargetLabel = title,
            };
        }

        void SideQuests(List<QuestEntry> log)
        {
            foreach (var q in Errands())
            {
                bool done = q.Done(), thanked = Thanked(q.Id);
                if (!done && !thanked && !Heard(q.Id)) continue;
                var e = new QuestEntry { Id = q.Id, Type = QuestEntry.Kind.Side, Title = q.Title, Giver = q.Giver, Summary = q.Summary, Done = thanked };
                q.Steps(e);
                e.Step("Go back and tell " + q.Giver, thanked);
                var errand = q;
                e.Target = () =>
                {
                    if (Thanked(errand.Id)) return null;
                    if (!errand.Done()) return errand.Target();
                    return errand.InRoom ? Spot(errand.Id) : QuestGuide.NpcAt(errand.Giver);
                };
                e.TargetLabel = done ? q.Giver : q.TargetLabel;
                log.Add(e);
            }
            int turns = GoodTurns();
            if (turns > 0)
                log.Add(new QuestEntry
                {
                    Id = "goodturns", Type = QuestEntry.Kind.Collection, Title = "The Roll of Good Turns", Giver = "Wedding Square",
                    Summary = "A pennant on the board in Wedding Square for every good turn done in Toybox Town. Fill it, and the whole town will call you friend.",
                    Done = turns >= Level1Builder.FavourIds.Length,
                }.Step(turns + " of " + Level1Builder.FavourIds.Length + " pennants pinned up", turns >= Level1Builder.FavourIds.Length));
        }

        // A gold "!" over everyone with a quest Patch hasn't asked them about, and over the crier
        // while he has news Patch hasn't heard. Talking to them puts it in the quest menu.
        void SideQuestNews()
        {
            var npcs = FindObjectsByType<ToyNpc>(FindObjectsInactive.Include);
            foreach (var q in Errands())
            {
                var errand = q;
                foreach (var n in npcs)
                {
                    if (n == null || n.Name != q.Giver) continue;
                    var npc = n;
                    // Back with the prize: they thank him instead of their usual lines.
                    var usual = npc.Lines;
                    npc.Lines = () => errand.Done() && !Thanked(errand.Id) && errand.Thanks != null ? errand.Thanks : usual != null ? usual() : new string[0];
                    bool thanking = false;
                    var before = npc.TalkEnded;
                    npc.TalkEnded = () => { thanking = errand.Done() && !Thanked(errand.Id); if (before != null) before(); };
                    News(npc, () => !Met(errand.Id) && !errand.Done() || errand.Done() && !Thanked(errand.Id), () =>
                    {
                        Mark("met_" + errand.Id);
                        Mark("heard_" + errand.Id);
                        if (thanking) GoodTurnDone(errand, npc);
                    });
                }
            }
            ShowGoodTurns();
            // The Mayor has heard, once the whole town's been helped.
            if (Director != null && Director.Mayor != null)
            {
                var mayorLines = Director.Mayor.Lines;
                Director.Mayor.Lines = () =>
                {
                    var lines = mayorLines != null ? mayorLines() : new string[0];
                    if (GoodTurns() < Level1Builder.FavourIds.Length) return lines;
                    var all = new List<string>(lines);
                    all.Add("And they tell me you've done a good turn for every soul in town who asked. Toybox Town has never had a better friend, Patch.");
                    return all.ToArray();
                };
            }
            foreach (var n in npcs)
            {
                if (n == null || n.Name != "Crier Hollerby") continue;
                News(n, () =>
                {
                    foreach (var q in Errands()) if (q.Rumour && !q.Done() && !Heard(q.Id)) return true;
                    return false;
                }, () =>
                {
                    foreach (var q in Errands()) if (q.Rumour) Mark("heard_" + q.Id);
                });
            }
        }

        // Back with whoever asked: the bonus, the pennant, and on to the next good turn.
        void GoodTurnDone(Errand q, ToyNpc npc)
        {
            Mark("thanked_" + q.Id);
            ScoreKeeper.Bonus(GoodTurnBonus, npc.transform.position + Vector3.up * 2.2f);
            int n = GoodTurns(), all = Level1Builder.FavourIds.Length;
            ShowGoodTurns();
            string msg = "A good turn done for " + q.Giver + "! Pennant " + n + " of " + all + " on the Roll of Good Turns.";
            if (q.Next != null && !Heard(q.Next) && !Thanked(q.Next))
            {
                Mark("heard_" + q.Next);
                foreach (var e in Errands()) if (e.Id == q.Next) msg += "  New quest: " + e.Title + ".";
            }
            if (n >= all)
            {
                Merits.Earn(Merits.Id.FriendOfTheTown);
                msg = "Every good turn in Toybox Town done! The whole town calls you friend.";
            }
            var game = PatchworkGame.Instance;
            if (game != null) game.ShowToast(msg);
            GameState.Save();
        }

        // The pennants already earned on the board (and the crown, if they all are).
        static void ShowGoodTurns()
        {
            foreach (var kv in Level1Builder.FavourPennants)
                if (kv.Value != null) kv.Value.SetActive(Thanked(kv.Key));
            if (Level1Builder.FavourCrown != null) Level1Builder.FavourCrown.SetActive(GoodTurns() >= Level1Builder.FavourIds.Length);
        }

        static Vector3? Spot(string id)
        {
            Vector3 p;
            return Level1Builder.QuestSpots.TryGetValue(id, out p) ? p : (Vector3?)null;
        }

        static Vector3? JewelPos(string id)
        {
            foreach (var m in FindObjectsByType<SecretMarble>(FindObjectsInactive.Include))
                if (m != null && m.Id == id) return m.transform.position;
            return null;
        }

        static int KnotsPopped()
        {
            if (Got("L1_hs_knots")) return 6;
            int n = 0;
            foreach (var k in FindObjectsByType<SnarlKnot>(FindObjectsInactive.Include)) if (k != null && k.IsPopped) n++;
            return Mathf.Min(n, 6);
        }

        // The nearest knot still tied, or (once they're all popped) the Heartstring.
        static Vector3? NextKnot()
        {
            var game = PatchworkGame.Instance;
            Vector3 from = game != null && game.Player != null ? game.Player.transform.position : Vector3.zero;
            Vector3? best = null;
            float bestD = float.MaxValue;
            foreach (var k in FindObjectsByType<SnarlKnot>(FindObjectsInactive.Exclude))
            {
                if (k == null || k.IsPopped) continue;
                float d = (k.transform.position - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = k.transform.position; }
            }
            if (best.HasValue) return best;
            foreach (var h in FindObjectsByType<Heartstring>(FindObjectsInactive.Include))
                if (h != null && h.Id == "L1_hs_knots") return h.transform.position;
            return null;
        }
    }
}
