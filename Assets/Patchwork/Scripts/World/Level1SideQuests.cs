using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // Toybox Town's side quests, all in one place: who asks, what for, how far along it is, and
    // where the marker points. A quest shows up in the quest menu once Patch has heard of it
    // (from whoever asks, or from Crier Hollerby, who tells of every errand round the town),
    // or once it's done. Anyone with a quest Patch hasn't asked them about yet wears a gold "!".
    public partial class Level1Guide
    {
        class Errand
        {
            public string Id, Title, Giver, Summary, TargetLabel;
            public bool Rumour;                      // Crier Hollerby tells of it too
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
            new[] { "L1_hs_bubbles", "The Cauldron's Lookout", "(up the bubbles in Picnic Park)" },
        };

        List<Errand> errands;

        static bool Got(string id) { return GameState.IsCollected(id); }
        static string Jewel(int i) { return Level1Builder.MarbleIds[i]; }
        static bool Met(string id) { return Seen("met_" + id); }
        static bool Heard(string id) { return Met(id) || Seen("heard_" + id); }

        List<Errand> Errands()
        {
            if (errands != null) return errands;
            errands = new List<Errand>
            {
                // ----- In town -----
                new Errand
                {
                    Id = "knots", Title = "Knot a Problem", Giver = "Little Ted",
                    Summary = "Six grey knots of Fray are tied round town: on the bridge, up on the pigeon loft, on the Tea House roof and more. Jump on top of each one to pop it.",
                    Done = () => Got("L1_hs_knots"),
                    Steps = e => e.Step("Pop the grey knots  (" + KnotsPopped() + "/6)", KnotsPopped() >= 6 || Got("L1_hs_knots"))
                                  .Step("Take the Heartstring that appears by the square", Got("L1_hs_knots")),
                    Target = NextKnot, TargetLabel = "A grey knot",
                },
                new Errand
                {
                    Id = "race", Title = "Race the Canal", Giver = "Bun",
                    Summary = "Bun's stopwatch is at the south end of the promenade. Touch it, then grab every ring along the canal before the time runs out. Bun's record is twelve seconds.",
                    Done = () => Got("L1_hs_race"),
                    Steps = e => e.Step("Win the race and take the Heartstring", Got("L1_hs_race")),
                    Target = () => QuestGuide.NpcAt("Bun"), TargetLabel = "Bun",
                },
                new Errand
                {
                    Id = "tangle", Title = "Tin Tangle", Giver = "Sergeant Tock",
                    Summary = "Snarlings, little grey tangles of Fray, have taken the barracks through the clock tower's arch. Jump on their heads to unravel them, and mind their nips.",
                    Done = () => Got("L1_hs_tangle"),
                    Steps = e => e.Step("Unravel every Snarling in the barracks", Got("L1_hs_tangle"))
                                  .Step("Take the Heartstring", Got("L1_hs_tangle")),
                    Target = () => new Vector3(0f, 0f, 46f), TargetLabel = "The barracks",
                },
                new Errand
                {
                    Id = "bigtop", Title = "The Big Top", Giver = "Ringmaster Rufus",
                    Summary = "The circus is in town, in the striped tent by the square. Inside: the Grumblewool, a game of Whack-a-Snarl, and a trapeze with something shiny at the far end.",
                    Done = () => Got(Level1Builder.BossBeatenId) && Got(Jewel(12)) && Got(Jewel(13)),
                    Steps = e => e.Step("Beat the Grumblewool in the ring", Got(Level1Builder.BossBeatenId))
                                  .Step("Win at Whack-a-Snarl: fifteen Snarls in thirty seconds", Got(Jewel(12)))
                                  .Step("Swing across the trapeze to the far platform", Got(Jewel(13))),
                    Target = () => Spot("bigtop"), TargetLabel = "The Big Top",
                },

                // ----- Round the town and the country (Crier Hollerby's news) -----
                JewelErrand("scaffold", 16, "The Apprentice's Jewel", "Mason Mortarby",
                    "Mason Mortarby's apprentice left something shiny on the top deck of the scaffold round the keep, and won't go back up for it. Heights, he says.",
                    null, "Climb the scaffold's ramps to the top deck"),
                JewelErrand("cellar", 17, "Under the Quay", "Captain Treacle",
                    "Humming's been heard under the quay at night. A grate half under the water in the canal's west wall leads down to old cellars, and only something runny could squeeze through it.",
                    "Find the way in at the canal's waterline, as Water", "Climb Captain Treacle's crates to the top shelf"),
                JewelErrand("burrow", 18, "The Round Door", "Old Hob",
                    "There's a little round door in the wall of Thread Ravine. Nobody's knocked on it in years.",
                    "Knock at the round door in Thread Ravine", "Hop up the toadstools to Old Hob's root shelf"),
                JewelErrand("maze", 19, "The Bramble Maze", "Mistress Clipwell",
                    "There's a crown jewel at the heart of the Bramble Maze, on the green inside the old town's west wall. The trick, says Mistress Clipwell, is to keep one hand on the hedge.",
                    null, "Find your way to the heart of the maze"),
                JewelErrand("squire", 20, "The Squire's Trial", "Squire Bodkin",
                    "At the Lists, south of the orchard, the squires run a trial: step on the stopwatch, run up the lane, round the quintain and back down over the hay bales, catching every purple bubble before the time's up.",
                    null, "Beat the clock"),
                JewelErrand("sails", 21, "Up the Windmill", "Miller Grist",
                    "The Fray spun Miller Grist's sails so fast they shook a crown jewel off the windmill's gallery. It's still up there, round the back.",
                    null, "Climb the steps round the back of the windmill, clear of the sails"),
                JewelErrand("woodcutter", 22, "Burl's Lucky Jewel", "Woodcutter Burl",
                    "Burl the woodcutter buried his lucky jewel by the stump with the red ribbon, at his camp in Westwood, so the Fray wouldn't find it.",
                    null, "Dig where the ground glints, by the stump with the red ribbon"),
                JewelErrand("lookout", 23, "The Lookout Oak", "Lookout Lark",
                    "Out by the Pod's meadow, Lookout Lark keeps watch from an old oak, and there's a chest at the top for anyone who climbs that far.",
                    null, "Climb to the lookout deck and open the chest"),
                JewelErrand("well", 24, "The Wishing Well", "Wellbert",
                    "They say Gate Hamlet's well grants wishes, to the right sort of visitor. Something runny, perhaps.",
                    "Go down the hamlet's well, as Water", "Reach the top ledge"),
                JewelErrand("lilypad", 25, "Tilda's Lucky Float", "Tilda Tench",
                    "Tilda Tench, fishing at the Weft Ford north of town, lost her lucky float on the willow island upstream. Something shinier washed up there too.",
                    null, "Hop the lily pads from the ford out to the willow island"),
                JewelErrand("harvest", 26, "The Cabbage Harvest", "Farmer Furrow",
                    "Bubbles have got all down the rows of Farmer Furrow's cabbage field, off the King's Road. Step on the stopwatch and catch every one before the time's up.",
                    null, "Beat the clock"),
            };
            return errands;
        }

        // An errand whose prize is a crown jewel. meet (if any) is the step of finding whoever
        // asked, for errands where finding them is half the job.
        Errand JewelErrand(string id, int jewel, string title, string giver, string summary, string meet, string task)
        {
            string jewelId = Jewel(jewel);
            return new Errand
            {
                Id = id, Title = title, Giver = giver, Summary = summary, Rumour = true,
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
                bool done = q.Done();
                if (!done && !Heard(q.Id)) continue;
                var e = new QuestEntry { Id = q.Id, Type = QuestEntry.Kind.Side, Title = q.Title, Giver = q.Giver, Summary = q.Summary, Done = done };
                q.Steps(e);
                var target = q.Target;
                e.Target = () => q.Done() ? (Vector3?)null : target();
                e.TargetLabel = q.TargetLabel;
                log.Add(e);
            }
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
                    if (n != null && n.Name == q.Giver)
                        News(n, () => !Met(errand.Id) && !errand.Done(), () => { Mark("met_" + errand.Id); Mark("heard_" + errand.Id); });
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
