#if UNITY_EDITOR
using System.IO;
using UnityEngine;

namespace Patchwork
{
    // Editor only: a moment after a level loads in Play mode, takes a few photos of it and saves
    // them to Logs/ (patchwork_photo_<level>_<name>.jpg): a straight-down map of the whole level,
    // and some views from high up at its corners and along the way in. They make it easy to check
    // the layout (what's crowded, what's empty, what's run into what) without flying round it.
    // Nothing here runs in a built game.
    public static class LevelPhotos
    {
        public static void Take(PatchworkGame game)
        {
            if (game == null || game.Level == null) return;
            Bounds area = game.Level.Area;
            if (area.size.x <= 0f) return;
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            try
            {
                Vector3 c = area.center;
                float half = Mathf.Max(area.extents.x, area.extents.z) + 2f;
                // Straight down, from very high with a narrow lens (a true orthographic camera
                // confuses the outline effect), the whole level and then each quarter of it.
                Down(game, "top", c, half, 2400);
                for (int qx = 0; qx < 2; qx++)
                    for (int qz = 0; qz < 2; qz++)
                        Down(game, "top_" + (qz == 1 ? "n" : "s") + (qx == 1 ? "e" : "w"), c + new Vector3((qx - 0.5f) * half, 0f, (qz - 0.5f) * half), half * 0.5f + 2f, 1800);
                if (game.Level.Id.ToString() == "Level1")
                {
                    Look(game, "southeast", new Vector3(150f, 70f, -160f), new Vector3(40f, 0f, -60f));
                    Look(game, "southwest", new Vector3(-150f, 70f, -160f), new Vector3(-60f, 0f, -60f));
                    Look(game, "northwest", new Vector3(-155f, 70f, 155f), new Vector3(-70f, 0f, 70f));
                    Look(game, "northeast", new Vector3(155f, 70f, 155f), new Vector3(70f, 0f, 70f));
                    Look(game, "pod", game.Level.Spawn + new Vector3(-22f, 24f, 6f), game.Level.Spawn + new Vector3(0f, 0f, -2f));
                    Look(game, "road", game.Level.Spawn + new Vector3(0f, 3f, 0f), Level1Builder.MainGate + Vector3.up * 4f);
                    Look(game, "gate", Level1Builder.MainGate + new Vector3(14f, 9f, -34f), Level1Builder.MainGate + Vector3.up * 3f);
                    Look(game, "westwall", new Vector3(-75f, 30f, -5f), new Vector3(-38f, 0f, 0f));
                    Look(game, "eastgate", new Vector3(125f, 18f, 0f), new Vector3(95f, 3f, 8f));
                    Look(game, "northgate", new Vector3(10f, 20f, 150f), new Vector3(8f, 3f, 120f));
                    Look(game, "abbey", new Vector3(-88f, 22f, 96f), new Vector3(-112f, 3f, 114f));
                    Look(game, "mayfair", new Vector3(108f, 18f, 48f), new Vector3(128f, 2f, 66f));
                    Look(game, "hamlet", new Vector3(100f, 26f, -110f), new Vector3(70f, 0f, -88f));
                    Look(game, "bridge", new Vector3(100f, 14f, -150f), new Vector3(76f, 0f, -127f));
                }
            }
            catch (System.Exception e) { Debug.LogWarning("Patchwork: couldn't take the level photos (" + e.Message + ")"); }
            finally { RenderSettings.fog = fog; }
        }

        static void Down(PatchworkGame game, string name, Vector3 centre, float half, int px)
        {
            const float height = 1500f;
            float fov = 2f * Mathf.Atan(half / height) * Mathf.Rad2Deg;
            Shot(game, name, new Vector3(centre.x, height, centre.z), Quaternion.Euler(90f, 0f, 0f), false, fov, px, px);
        }

        static void Look(PatchworkGame game, string name, Vector3 from, Vector3 at)
        {
            Shot(game, name, from, Quaternion.LookRotation(at - from, Vector3.up), false, 55f, 1920, 1080);
        }

        static void Shot(PatchworkGame game, string name, Vector3 pos, Quaternion rot, bool ortho, float size, int w, int h)
        {
            var go = new GameObject("LevelPhotoCamera");
            var cam = go.AddComponent<Camera>();
            cam.enabled = false;
            go.transform.SetPositionAndRotation(pos, rot);
            cam.orthographic = ortho;
            if (ortho) cam.orthographicSize = size;
            else cam.fieldOfView = size;
            cam.nearClipPlane = pos.y > 1000f ? pos.y - 60f : 0.5f;   // (from overhead, only what's below 60 m: not the nursery ceiling, its lamp or the mobile)
            cam.farClipPlane = pos.y > 1000f ? 1800f : 1200f;
            cam.clearFlags = CameraClearFlags.Skybox;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            cam.targetTexture = null;
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs"));
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, "patchwork_photo_" + game.Level.Id + "_" + name + ".jpg"), tex.EncodeToJPG(88));
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(go);
        }
    }
}
#endif
