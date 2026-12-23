using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // Finding room for something new, by what's actually there to see. ClearArea only feels for
    // colliders, and a lot of the level's dressing has none (tents, stalls, toys, flower beds,
    // the tops of trees), so things put down late could land half inside them. RoomFor also
    // looks at every visible thing standing up off the ground (a grid of their bounds, made once
    // by RoomBegin), and keeps a gap round what it finds.
    public static partial class Level1Builder
    {
        const float RoomCell = 8f;
        static Dictionary<long, List<Bounds>> roomGrid;

        // Make the grid of everything standing in the level so far.
        static void RoomBegin(LevelKit kit)
        {
            Physics.SyncTransforms();
            roomGrid = new Dictionary<long, List<Bounds>>();
            foreach (var r in kit.Root.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                var b = r.bounds;
                // Not the ground, paths, fields, rugs or the grass and flowers: only things that
                // stand up, and not the sky or the box's own walls.
                if (b.max.y < 0.7f || b.size.y < 0.45f) continue;
                if (b.min.y > 14f) continue;
                // (Nor the painted hills and their props, right at the edge: nobody can get past the
                // front hills, and RoomFor keeps inside them anyway.)
                float edge = BoxHalf - 5f;
                if (b.min.x > edge || b.max.x < -edge || b.min.z > edge || b.max.z < -edge) continue;
                if (Mathf.Max(b.size.x, b.size.z) > 40f) continue;
                RoomAdd(b);
            }
        }

        static void RoomAdd(Bounds b)
        {
            int x0 = Mathf.FloorToInt(b.min.x / RoomCell), x1 = Mathf.FloorToInt(b.max.x / RoomCell);
            int z0 = Mathf.FloorToInt(b.min.z / RoomCell), z1 = Mathf.FloorToInt(b.max.z / RoomCell);
            for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                {
                    long key = ((long)x << 32) ^ (uint)z;
                    List<Bounds> list;
                    if (!roomGrid.TryGetValue(key, out list)) roomGrid[key] = list = new List<Bounds>();
                    list.Add(b);
                }
        }

        // Is anything visible standing within r of p (on the ground plan)?
        static bool RoomBusy(Vector3 p, float r)
        {
            if (roomGrid == null) return false;
            int x0 = Mathf.FloorToInt((p.x - r) / RoomCell), x1 = Mathf.FloorToInt((p.x + r) / RoomCell);
            int z0 = Mathf.FloorToInt((p.z - r) / RoomCell), z1 = Mathf.FloorToInt((p.z + r) / RoomCell);
            for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                {
                    List<Bounds> list;
                    if (!roomGrid.TryGetValue(((long)x << 32) ^ (uint)z, out list)) continue;
                    foreach (var b in list)
                    {
                        float dx = Mathf.Max(b.min.x - p.x, 0f, p.x - b.max.x);
                        float dz = Mathf.Max(b.min.z - p.z, 0f, p.z - b.max.z);
                        if (dx * dx + dz * dz < r * r) return true;
                    }
                }
            return false;
        }

        // Somewhere near 'near' with r of room all round (and a gap of 'gap' more to anything
        // visible), on the ground, clear of the ways, the river and the town wall. Searches out
        // in rings 'step' apart. Takes the spot (its parts then find their own room inside it
        // with PartFor, which looks only at what's visible).
        static bool RoomFor(Vector3 near, float r, out Vector3 at, float gap = 1.5f, float step = 3f, int rings = 6)
        {
            int mask = ~(1 << 2);
            for (int ring = 0; ring <= rings; ring++)
            {
                int steps = ring == 0 ? 1 : 8 + ring * 2;
                for (int k = 0; k < steps; k++)
                {
                    float a = k * Mathf.PI * 2f / steps + ring * 0.37f;
                    Vector3 p = near + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * ring * step;
                    if (Mathf.Abs(p.x) > BoxHalf - r - 1.5f || Mathf.Abs(p.z) > BoxHalf - r - 1.5f) continue;
                    if (InTown(p) || OuterWallDistance(p) < r + 4f || RiverEdgeDistance(p) < r + 2f) continue;
                    if (Taken(p, r) || NearLane(p, r * 0.8f)) continue;
                    if (RoomBusy(p, r + gap)) continue;
                    if (Physics.CheckBox(new Vector3(p.x, 1.6f, p.z), new Vector3(r, 1.3f, r), Quaternion.identity, mask, QueryTriggerInteraction.Ignore)) continue;
                    if (!Physics.Raycast(p + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 8f, mask, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y) > 0.1f) continue;
                    at = new Vector3(p.x, 0f, p.z);
                    Take(at, r);
                    return true;
                }
            }
            at = near;
            return false;
        }
    }
}
