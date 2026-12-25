using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // The last look round Toybox Town, once every part of it is up. The town, the roads and the
    // country are laid by different builders, so now and then something small ends up where a road
    // went down later, or a tree's branches reach through a roof. Nothing is built here, only
    // taken away or moved over a little, so it can't upset where anything else was put.
    public static partial class Level1Builder
    {
        class LaidRoad { public Vector2[] Path; public float Half; }
        // Every road and lane, as it's laid (see Ribbon).
        static readonly List<LaidRoad> laidRoads = new List<LaidRoad>();

        // On a road (or within `more` of its edge)?
        static bool OnRoad(Vector3 p, float more = 0f)
        {
            float t;
            foreach (var r in laidRoads)
                if (PathDistance(new Vector2(p.x, p.z), r.Path, out t) < r.Half + more) return true;
            return false;
        }

        static void FinalTidy(LevelKit kit)
        {
            int roads = 0, inside = 0, trees = 0;
            var buildings = new List<Bounds>();
            var roofs = new List<Bounds>();
            foreach (var r in kit.Root.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r.enabled) continue;
                if (r.name == "House" || r.name == "HelterSkelter" || r.name == "Guardhouse") buildings.Add(r.bounds);
                if (r.name == "House" || r.name == "RoofTiles" || r.transform.parent != null && r.transform.parent.name == "WallTower" && r.bounds.size.y > 5f) roofs.Add(r.bounds);
            }
            var solids = new List<Transform>();
            for (int i = 0; i < kit.Root.childCount; i++)
            {
                var t = kit.Root.GetChild(i);
                if (t.name == "Solid" && t.GetComponent<Collider>() != null) solids.Add(t);
            }
            for (int i = 0; i < kit.Root.childCount; i++)
            {
                var t = kit.Root.GetChild(i);
                if (!t.gameObject.activeSelf) continue;
                Vector3 p = t.position;
                if (t.name == "Flower" || t.name == "Mushroom" || t.name == "Fern" || IsStone(t))
                {
                    if (Mathf.Abs(p.y) > 0.3f) continue;
                    bool on = OnRoad(p, IsStone(t) ? 0.4f : 0.1f), under = false;
                    foreach (var b in buildings) if (p.x > b.min.x && p.x < b.max.x && p.z > b.min.z && p.z < b.max.z) { under = true; break; }
                    if (!on && !under) continue;
                    t.gameObject.SetActive(false);
                    if (on) roads++; else inside++;
                }
                else if (Declutter.IsTree(t.name) && t.GetComponentInChildren<MonoBehaviour>() == null)
                {
                    if (ClearOfRoofs(t, roofs, solids)) trees++;
                }
            }
            // Turf flung out of the Pod's crater, off the road.
            var crater = kit.Root.Find("Crater");
            if (crater != null)
                foreach (Transform c in crater)
                    if (c.localScale.x < 0.8f && c.position.y < 0.3f && OnRoad(c.position, 0.2f)) { c.gameObject.SetActive(false); roads++; }
            Debug.Log("[Level1] Last look round: " + roads + " things off the roads, " + inside + " out of the houses, " + trees + " trees back from roofs, towers and the box's walls.");
        }

        // A stepping stone from one of the footpaths (see Trails).
        static bool IsStone(Transform t)
        {
            Vector3 s = t.localScale;
            return t.name == "Cylinder" && Mathf.Abs(s.x - 1.2f) < 0.01f && Mathf.Abs(s.y - 0.02f) < 0.002f && Mathf.Abs(s.z - 0.95f) < 0.01f;
        }

        // Moves a tree back until its branches don't reach into a roof or a tower, and takes it out
        // if it would have to go further than 3 m. Its trunk's invisible box goes with it.
        static bool ClearOfRoofs(Transform tree, List<Bounds> roofs, List<Transform> solids)
        {
            var b = new Bounds();
            bool any = false;
            foreach (var r in tree.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.bounds.size.x < 1f) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (!any) return false;
            // (The leaves thin out at the edges and corners of the box round them.)
            Vector3 e = b.extents;
            b.extents = new Vector3(e.x * 0.78f, e.y, e.z * 0.78f);
            Vector3 from = tree.position, push = Vector3.zero;
            for (int pass = 0; pass < 3; pass++)
            {
                bool hit = false;
                foreach (var r in roofs)
                {
                    if (b.min.x >= r.max.x || b.max.x <= r.min.x || b.min.z >= r.max.z || b.max.z <= r.min.z || b.max.y <= r.min.y || b.min.y >= r.max.y) continue;
                    float left = b.max.x - r.min.x, right = r.max.x - b.min.x, near = b.max.z - r.min.z, far = r.max.z - b.min.z;
                    float m = Mathf.Min(Mathf.Min(left, right), Mathf.Min(near, far)) + 0.1f;
                    Vector3 d = m == left + 0.1f ? Vector3.left * m : m == right + 0.1f ? Vector3.right * m : m == near + 0.1f ? Vector3.back * m : Vector3.forward * m;
                    b.center += d;
                    push += d;
                    hit = true;
                }
                if (!hit) break;
            }
            // Nor into the painted hills along the box's walls.
            const float edge = BoxHalf - 1.4f;
            Vector3 wall = new Vector3(Mathf.Clamp(b.center.x, -edge + b.extents.x, edge - b.extents.x) - b.center.x, 0f, Mathf.Clamp(b.center.z, -edge + b.extents.z, edge - b.extents.z) - b.center.z);
            if (wall.magnitude > 0.3f) push += wall;
            if (push.sqrMagnitude < 0.0001f) return false;
            // (No room to step back beside the Pod's crater: that one goes.)
            bool gone = push.magnitude > 3f || OnRoad(from + push, 0.3f) || Flat(from + push - PodLanding) < 11f;
            foreach (var box in solids)
            {
                Vector3 d = box.position - from;
                if (d.x * d.x + d.z * d.z > 0.36f) continue;
                if (gone) box.gameObject.SetActive(false); else box.position += push;
            }
            if (gone) tree.gameObject.SetActive(false); else tree.position += push;
            return true;
        }
    }
}
