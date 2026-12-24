using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

namespace Patchwork
{
    // A landmark on a level's map.
    public class MapPin
    {
        public enum Kind { Place, Band, Shop, Area }   // Area: a whole region, named in big letters with no pin
        public string Name;
        public Vector3 Position;
        public Kind Type;
        public string Id;        // for Band pins: the collected id
        public Color Tint = new Color(0.9f, 0.25f, 0.25f);

        public MapPin(string name, Vector3 pos, Kind type = Kind.Place, string id = null)
        {
            Name = name;
            Position = pos;
            Type = type;
            Id = id;
        }
    }

    // The pull-up map (Map button: R3 / M). A big illustrated map of the level on the left, and
    // a stitched sidebar on the right with where you are, what to do next, what's left to find,
    // and the key. MapPlaces says which places are worth a marker.
    //  - The picture is painted once from a camera high overhead (a felt look for outdoor
    //    levels; a brighter "lamplit plan" for dark indoor ones).
    //  - Places you haven't been yet stay under a soft cloud of parchment until you walk there,
    //    and the map remembers where you've explored between visits.
    //  - Move the cursor with the stick / WASD / the mouse, zoom with L1 / R1 (Z / X, or the
    //    mouse wheel), and Triangle / F puts you back on Patch.
    //  - Point at the Pod or a checkpoint flag you've reached and press Confirm to travel there.
    public class MapScreen
    {
        readonly PatchworkGame game;
        Texture2D painting, tipTex, starTex, flagTex, fogTex, podTex, noteTex, pinTex;
        Texture2D[] iconTex;
        float openTime;
        Bounds area;
        float half;

        // The view: zoom (1 = the whole map) and the middle of the view, in map space (0..1).
        float zoom = 1.5f, zoomWant = 1.5f;
        Vector2 view = new Vector2(0.5f, 0.5f), cursor = new Vector2(0.5f, 0.5f);
        Vector2 lastMouse;
        bool mouseMode;
        const float MinZoom = 1f, MaxZoom = 4.5f;

        public MapScreen(PatchworkGame game)
        {
            this.game = game;
        }

        public static bool Available(LevelInfo level) { return level != null && level.MapPins.Count > 0; }

        void SetArea()
        {
            var level = game.Level;
            area = level.MapArea.size.sqrMagnitude > 1f ? level.MapArea : level.Area;
            half = Mathf.Max(area.extents.x, area.extents.z) + 2f;
        }

        public void Open()
        {
            openTime = 0f;
            SetArea();
            if (painting == null) Prepare();
            LoadFog();
            RevealAround(game.Player != null ? game.Player.transform.position : game.Level.Spawn);
            SaveFog();
            // Open on Patch, a little zoomed in.
            Vector2 me = game.Player != null ? ToUV(game.Player.transform.position) : new Vector2(0.5f, 0.5f);
            cursor = me;
            zoom = zoomWant = 1.6f;
            view = me;
            ClampView();
            mouseMode = false;
            if (Mouse.current != null) lastMouse = Mouse.current.position.ReadValue();
        }

        // ------------------------------------------------------------------ Controls

        public void Update(float udt)
        {
            openTime += udt;
            var input = game.Input;
            if (openTime < 0.15f) return;
            if (input.Map.WasPressedThisFrame() || input.Cancel.WasPressedThisFrame() || input.Pause.WasPressedThisFrame())
            {
                SaveFog();
                game.CloseMap();
                return;
            }

            // Zoom, towards the cursor.
            float scroll = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0f;
            if (input.RotateRight.WasPressedThisFrame() || scroll > 0.1f) ZoomBy(1.5f);
            if (input.RotateLeft.WasPressedThisFrame() || scroll < -0.1f) ZoomBy(1f / 1.5f);
            float before = zoom;
            zoom = Mathf.Lerp(zoom, zoomWant, 1f - Mathf.Exp(-12f * udt));
            if (Mathf.Abs(zoom - before) > 0.0001f)
            {
                // Keep the point under the cursor where it is on screen.
                Vector2 off = (cursor - view) * before;
                view = cursor - off / zoom;
            }

            // The cursor: stick and keys move it; the mouse takes over when it moves.
            Vector2 move = input.Move.ReadValue<Vector2>();
            if (move.sqrMagnitude > 0.02f)
            {
                mouseMode = false;
                cursor += move * (0.42f / zoom) * udt;
            }
            if (Mouse.current != null)
            {
                Vector2 m = Mouse.current.position.ReadValue();
                if ((m - lastMouse).sqrMagnitude > 4f) mouseMode = true;
                lastMouse = m;
                if (mouseMode)
                {
                    Vector2 g = new Vector2(m.x / UIKit.Scale, (Screen.height - m.y) / UIKit.Scale);
                    Rect mr = MapRect();
                    if (mr.Contains(g)) cursor = FromScreen(mr, g);
                }
            }
            cursor.x = Mathf.Clamp01(cursor.x);
            cursor.y = Mathf.Clamp01(cursor.y);
            if (input.Sticker.WasPressedThisFrame() && game.Player != null)
            {
                cursor = ToUV(game.Player.transform.position);
                view = cursor;
                Sfx.Play(SfxId.MenuMove, 0.4f);
            }
            // The view follows the cursor once it gets near the edge.
            float span = 0.5f / zoom, edge = span * 0.7f;
            Vector2 d = cursor - view;
            if (d.x > edge) view.x += d.x - edge;
            if (d.x < -edge) view.x += d.x + edge;
            if (d.y > edge) view.y += d.y - edge;
            if (d.y < -edge) view.y += d.y + edge;
            ClampView();

            bool click = Mouse.current != null && mouseMode && Mouse.current.leftButton.wasPressedThisFrame;
            if (input.Confirm.WasPressedThisFrame() || click)
            {
                var t = Hovered();
                if (t != null && t.Travel) TravelTo(t);
            }
        }

        void ZoomBy(float f)
        {
            zoomWant = Mathf.Clamp(zoomWant * f, MinZoom, MaxZoom);
            Sfx.Play(SfxId.MenuMove, 0.3f);
        }

        void ClampView()
        {
            float span = 0.5f / Mathf.Max(MinZoom, zoom);
            view.x = Mathf.Clamp(view.x, span, 1f - span);
            view.y = Mathf.Clamp(view.y, span, 1f - span);
        }

        bool CanTravel()
        {
            var level = game.Level;
            return level != null && !level.IsHub && level.Spawn != Vector3.zero && game.Player != null && !game.Player.Motor.ExternalControl;
        }

        void TravelTo(Target t)
        {
            var player = game.Player;
            if (YarnHorse.Ridden != null) YarnHorse.Ridden.Dismount(false);
            SaveFog();
            game.CloseMap();
            FxBurst.Spawn(FxBurst.Kind.Poof, player.Motor.Center, Color.white);
            if (t.Checkpoint != null)
            {
                player.Motor.Teleport(t.Checkpoint.SpawnPoint, t.Checkpoint.SpawnYaw);
                game.SetCheckpoint(t.Checkpoint);
                game.ShowToast("Off to " + t.Name + "!");
            }
            else
            {
                player.Motor.Teleport(game.Level.Spawn, game.Level.SpawnYaw);
                game.ShowToast("Back at the Pod!");
            }
            FxBurst.Spawn(FxBurst.Kind.Sparkle, player.transform.position + Vector3.up, new Color(1f, 0.85f, 0.5f));
            Sfx.Play(SfxId.PodRocket, 0.45f);
        }

        // ------------------------------------------------------------------ Exploring
        // A grid over the map: a cell is uncovered once Patch has been near it. Remembered
        // between visits (per level).

        const int FogN = 96;
        bool[] seen;
        bool fogDirty;
        string fogLevel;
        float revealTimer;

        string FogKey { get { return "pw_map_" + game.Level.Id; } }

        void LoadFog()
        {
            if (game.Level == null) return;
            if (seen != null && fogLevel == game.Level.Id) return;
            fogLevel = game.Level.Id;
            seen = new bool[FogN * FogN];
            fogDirty = true;
            string s = PlayerPrefs.GetString(FogKey, "");
            if (string.IsNullOrEmpty(s)) return;
            try
            {
                var bytes = System.Convert.FromBase64String(s);
                for (int i = 0; i < seen.Length && i / 8 < bytes.Length; i++) seen[i] = (bytes[i / 8] & (1 << (i % 8))) != 0;
            }
            catch (System.Exception) { }
        }

        void SaveFog()
        {
            if (seen == null || game.Level == null || fogLevel != game.Level.Id) return;
            var bytes = new byte[(seen.Length + 7) / 8];
            for (int i = 0; i < seen.Length; i++) if (seen[i]) bytes[i / 8] |= (byte)(1 << (i % 8));
            PlayerPrefs.SetString(FogKey, System.Convert.ToBase64String(bytes));
        }

        public static void ForgetAll(IEnumerable<string> levelIds)
        {
            foreach (var id in levelIds) PlayerPrefs.DeleteKey("pw_map_" + id);
        }

        void RevealAround(Vector3 p)
        {
            if (seen == null) return;
            float cell = half * 2f / FogN;
            float r = Mathf.Max(16f, cell * 4f);
            Vector2 uv = ToUV(p);
            int cx = Mathf.FloorToInt(uv.x * FogN), cy = Mathf.FloorToInt(uv.y * FogN);
            int rc = Mathf.CeilToInt(r / cell);
            for (int y = cy - rc; y <= cy + rc; y++)
                for (int x = cx - rc; x <= cx + rc; x++)
                {
                    if (x < 0 || y < 0 || x >= FogN || y >= FogN) continue;
                    float dx = (x + 0.5f) / FogN - uv.x, dy = (y + 0.5f) / FogN - uv.y;
                    if ((dx * dx + dy * dy) * (half * 2f) * (half * 2f) > r * r) continue;
                    int i = y * FogN + x;
                    if (!seen[i]) { seen[i] = true; fogDirty = true; }
                }
        }

        bool Explored(Vector2 uv)
        {
            if (seen == null) return true;
            int x = Mathf.Clamp(Mathf.FloorToInt(uv.x * FogN), 0, FogN - 1), y = Mathf.Clamp(Mathf.FloorToInt(uv.y * FogN), 0, FogN - 1);
            // Count a spot as found if it or a neighbour has been seen (pins sit on edges).
            for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    int xx = x + ox, yy = y + oy;
                    if (xx >= 0 && yy >= 0 && xx < FogN && yy < FogN && seen[yy * FogN + xx]) return true;
                }
            return false;
        }

        float ExploredShare()
        {
            if (seen == null) return 0f;
            int n = 0;
            foreach (bool b in seen) if (b) n++;
            return n / (float)seen.Length;
        }

        void BuildFog()
        {
            if (!fogDirty || seen == null) return;
            fogDirty = false;
            if (fogTex == null)
            {
                fogTex = new Texture2D(FogN, FogN, TextureFormat.RGBA32, false);
                fogTex.wrapMode = TextureWrapMode.Clamp;
                fogTex.filterMode = FilterMode.Bilinear;
            }
            var px = new Color[FogN * FogN];
            for (int y = 0; y < FogN; y++)
                for (int x = 0; x < FogN; x++)
                {
                    // Softened: a cell's cloud thins where its neighbours are uncovered.
                    float s = 0f, w = 0f;
                    for (int oy = -1; oy <= 1; oy++)
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int xx = Mathf.Clamp(x + ox, 0, FogN - 1), yy = Mathf.Clamp(y + oy, 0, FogN - 1);
                            float k = ox == 0 && oy == 0 ? 2f : 1f;
                            s += seen[yy * FogN + xx] ? 0f : k;
                            w += k;
                        }
                    float a = s / w;
                    float grain = Hash(x, y) * 0.06f;
                    px[y * FogN + x] = new Color(0.9f - grain, 0.84f - grain, 0.72f - grain, Mathf.SmoothStep(0f, 1f, a) * 0.93f);
                }
            fogTex.SetPixels(px);
            fogTex.Apply(false);
        }

        // Checkpoints you've actually stood at (they become places you can travel to).
        string CheckpointKey(Checkpoint cp)
        {
            return "map_cp_" + game.Level.Id + "_" + Mathf.RoundToInt(cp.SpawnPoint.x) + "_" + Mathf.RoundToInt(cp.SpawnPoint.z);
        }

        static readonly List<Checkpoint> checkpoints = new List<Checkpoint>();

        List<Checkpoint> Checkpoints()
        {
            checkpoints.Clear();
            foreach (var v in PlayerVolume.All)
            {
                var cp = v as Checkpoint;
                if (cp != null && cp.isActiveAndEnabled) checkpoints.Add(cp);
            }
            return checkpoints;
        }

        // ------------------------------------------------------------------ Painting the map
        // A camera high overhead renders the level into a texture for a few frames (started when
        // the level loads), then the picture is read back and painted over.

        Camera capCam;
        RenderTexture capRT;
        int capFrames;
        Task<Color32[]> job;     // the picture being painted, on another thread so the game doesn't stall

        public void Prepare()
        {
            if (painting != null || capCam != null || job != null) return;
            var level = game.Level;
            SetArea();
            const int size = 1536;
            capRT = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32);
            capRT.Create();
            var camGo = new GameObject("MapCamera");
            capCam = camGo.AddComponent<Camera>();
            capCam.orthographic = true;
            capCam.orthographicSize = half;
            capCam.transform.position = new Vector3(area.center.x, level.MapCameraHeight, area.center.z);
            capCam.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            capCam.nearClipPlane = 0.3f;
            capCam.farClipPlane = level.MapCameraHeight + 30f;
            capCam.clearFlags = CameraClearFlags.SolidColor;
            capCam.backgroundColor = new Color(0.93f, 0.88f, 0.76f);
            // Leave out the grass and tiny bits so the picture is clean shapes: roads, roofs, water, trees.
            capCam.cullingMask = ~((1 << 2) | (1 << RenderOptimizer.GrassLayer) | (1 << RenderOptimizer.SmallLayer) | (1 << RenderOptimizer.MediumLayer));
            capCam.depth = -10f;
            capCam.targetTexture = capRT;
            var data = capCam.GetUniversalAdditionalCameraData();
            if (data != null) data.renderPostProcessing = false;
            capFrames = 0;
        }

        // Called every frame by the game: finishes the painting once the camera has drawn, and
        // uncovers the map around Patch as he goes.
        public void Tick()
        {
            if (game.Level != null && game.Player != null && game.Mode == UIMode.Gameplay && Available(game.Level))
            {
                revealTimer -= Time.unscaledDeltaTime;
                if (revealTimer <= 0f)
                {
                    revealTimer = 0.3f;
                    if (seen == null || fogLevel != game.Level.Id) { SetArea(); LoadFog(); }
                    Vector3 p = game.Player.transform.position;
                    RevealAround(p);
                    foreach (var cp in Checkpoints())
                        if ((cp.SpawnPoint - p).sqrMagnitude < 36f) GameState.SetHintSeen(CheckpointKey(cp));
                    saveTimer -= 0.3f;
                    if (saveTimer <= 0f) { saveTimer = 20f; SaveFog(); }
                }
            }
            if (job != null && job.IsCompleted)
            {
                if (job.IsFaulted) Debug.LogWarning("Map painting failed: " + job.Exception.GetBaseException().Message);
                else painting = Finish(job.Result);
                job = null;
            }
            if (capCam == null) return;
            capFrames++;
            if (capFrames < 4) return;
            try
            {
                int size = capRT.width;
                var raw = new Texture2D(size, size, TextureFormat.RGBA32, false);
                var prev = RenderTexture.active;
                RenderTexture.active = capRT;
                raw.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                raw.Apply(false);
                RenderTexture.active = prev;
                bool indoor = game.Level.MapCameraHeight < 20f;
                var px = raw.GetPixels();
                Object.Destroy(raw);
                job = Task.Run(() => indoor ? Lamplit(px, size, size) : Stylize(px, size, size));
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Map painting failed: " + e.Message);
            }
            capCam.targetTexture = null;
            Object.Destroy(capCam.gameObject);
            capCam = null;
            capRT.Release();
            Object.Destroy(capRT);
            capRT = null;
        }

        float saveTimer = 20f;

        // Outdoor levels: a clean illustrated map, like one cut from coloured felt. The picture
        // is smoothed, every pixel is matched to one of a few flat map colours (meadow, wood,
        // water, path, stone, and soft pastels for roofs and toys), and a thin darker line is
        // drawn wherever two colours meet.
        static Color32[] Stylize(Color[] px, int w, int h)
        {
            Blur(px, w, h, 3);
            Blur(px, w, h, 3);
            var kind = new int[w * h];
            for (int i = 0; i < px.Length; i++) MapColour(px[i], out kind[i]);
            // Tidy stray specks: a pixel takes the commonest kind around it.
            var tidy = new int[w * h];
            var counts = new int[64];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    System.Array.Clear(counts, 0, counts.Length);
                    int best = kind[y * w + x], bestN = 0;
                    for (int oy = -1; oy <= 1; oy++)
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int k = kind[Mathf.Clamp(y + oy, 0, h - 1) * w + Mathf.Clamp(x + ox, 0, w - 1)];
                            if (++counts[k] > bestN) { bestN = counts[k]; best = k; }
                        }
                    tidy[y * w + x] = best;
                }
            var outPx = new Color32[w * h];
            var line = new Color(0.3f, 0.24f, 0.26f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, k = tidy[i];
                    Color c = KindColour(k);
                    // The outline: darkest on the join and softer either side, so it reads as a smooth line.
                    int r = tidy[y * w + Mathf.Min(x + 1, w - 1)], d = tidy[Mathf.Max(y - 1, 0) * w + x];
                    int l = tidy[y * w + Mathf.Max(x - 1, 0)], u = tidy[Mathf.Min(y + 1, h - 1) * w + x];
                    int r2 = tidy[y * w + Mathf.Min(x + 2, w - 1)], d2 = tidy[Mathf.Max(y - 2, 0) * w + x];
                    if (r != k || d != k) c = Color.Lerp(c, line, 0.42f);
                    else if (l != k || u != k) c = Color.Lerp(c, line, 0.26f);
                    else if (r2 != k || d2 != k) c = Color.Lerp(c, line, 0.14f);
                    // A soft drop shadow down-right of every edge, so things sit up off the cloth.
                    int ul = tidy[Mathf.Min(y + 5, h - 1) * w + Mathf.Max(x - 5, 0)];
                    if (ul != k && k <= 1) c *= 0.9f;
                    float grain = (Hash(x, y) - 0.5f) * 0.02f;                         // a breath of felt
                    c.r += grain; c.g += grain; c.b += grain;
                    c.a = 1f;
                    outPx[i] = c;
                }
            return outPx;
        }

        // Indoor levels (dark, lamplit halls): the real colours kept, but brightened and
        // levelled so the floor plan reads, flattened into a few soft bands like a hand-tinted
        // plan, with an ink line round every wall and a little paper grain.
        static Color32[] Lamplit(Color[] raw, int w, int h)
        {
            var bg = new Color(0.93f, 0.88f, 0.76f);
            var px = (Color[])raw.Clone();
            Blur(px, w, h, 1);
            // Find the dark and bright ends of the picture (leaving out the paper behind it).
            var hist = new int[256];
            int count = 0;
            var lum = new float[px.Length];
            var empty = new bool[px.Length];
            for (int i = 0; i < px.Length; i++)
            {
                Color c = raw[i];
                empty[i] = Mathf.Abs(c.r - bg.r) < 0.02f && Mathf.Abs(c.g - bg.g) < 0.02f && Mathf.Abs(c.b - bg.b) < 0.02f;
                lum[i] = px[i].r * 0.3f + px[i].g * 0.55f + px[i].b * 0.15f;
                if (empty[i]) continue;
                hist[Mathf.Clamp(Mathf.RoundToInt(lum[i] * 255f), 0, 255)]++;
                count++;
            }
            float lo = 0f, hi = 1f;
            int acc = 0;
            for (int b = 0; b < 256; b++) { acc += hist[b]; if (acc > count * 0.02f) { lo = b / 255f; break; } }
            acc = 0;
            for (int b = 255; b >= 0; b--) { acc += hist[b]; if (acc > count * 0.02f) { hi = b / 255f; break; } }
            float range = Mathf.Max(0.05f, hi - lo);
            var outPx = new Color32[px.Length];
            var band = new float[px.Length];
            for (int i = 0; i < px.Length; i++)
            {
                if (empty[i]) { band[i] = -1f; continue; }
                Color c = px[i];
                float hh, s, v;
                Color.RGBToHSV(c, out hh, out s, out v);
                float vl = Mathf.Clamp01((v - lo) / range);
                vl = Mathf.Pow(vl, 0.7f);
                // Flatten into five soft bands of light, so it looks painted rather than photographed.
                float q = Mathf.Round(vl * 4f) / 4f;
                vl = Mathf.Lerp(vl, q, 0.65f);
                vl = Mathf.Lerp(0.34f, 0.97f, vl);
                s = Mathf.Min(0.55f, s * 0.7f + 0.05f);      // gentle: the sea and carpets came out neon
                band[i] = q;
                outPx[i] = Color.HSVToRGB(hh, s, vl);
            }
            var ink = new Color(0.22f, 0.17f, 0.22f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    Color c;
                    if (empty[i])
                    {
                        // The paper outside the building, with a soft shadow round the walls.
                        c = bg;
                        bool near = false;
                        for (int o = 2; o <= 8 && !near; o += 3)
                        {
                            int xx = Mathf.Max(0, x - o), yy = Mathf.Min(h - 1, y + o);
                            if (!empty[yy * w + xx]) near = true;
                        }
                        if (near) c *= 0.88f;
                    }
                    else
                    {
                        c = outPx[i];
                        // Ink where the bands change, and a heavy line round the outside.
                        int r = Mathf.Min(x + 1, w - 1), d = Mathf.Max(y - 1, 0);
                        bool edgeOut = empty[y * w + r] || empty[d * w + x] || empty[y * w + Mathf.Max(x - 1, 0)] || empty[Mathf.Min(y + 1, h - 1) * w + x];
                        float dl = Mathf.Abs(lum[i] - lum[y * w + r]) + Mathf.Abs(lum[i] - lum[d * w + x]);
                        if (edgeOut) c = Color.Lerp(c, ink, 0.85f);
                        else if (band[i] != band[y * w + r] || band[i] != band[d * w + x] || dl > 0.09f) c = Color.Lerp(c, ink, 0.32f);
                    }
                    float grain = (Hash(x, y) - 0.5f) * 0.035f;
                    c.r += grain; c.g += grain; c.b += grain * 0.8f;
                    c.a = 1f;
                    outPx[i] = c;
                }
            return outPx;
        }

        static Texture2D Finish(Color32[] px)
        {
            int size = Mathf.RoundToInt(Mathf.Sqrt(px.Length));
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 4;
            t.SetPixels32(px);
            t.Apply(true);
            return t;
        }

        // A soft blur, in place (one row or column of scratch, not another whole picture).
        static void Blur(Color[] px, int w, int h, int radius)
        {
            var line = new Color[Mathf.Max(w, h)];
            float n = radius * 2 + 1;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++) line[x] = px[y * w + x];
                for (int x = 0; x < w; x++)
                {
                    Color sum = Color.clear;
                    for (int o = -radius; o <= radius; o++) sum += line[Mathf.Clamp(x + o, 0, w - 1)];
                    px[y * w + x] = sum / n;
                }
            }
            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++) line[y] = px[y * w + x];
                for (int y = 0; y < h; y++)
                {
                    Color sum = Color.clear;
                    for (int o = -radius; o <= radius; o++) sum += line[Mathf.Clamp(y + o, 0, h - 1)];
                    px[y * w + x] = sum / n;
                }
            }
        }

        // Map colours: 0-5 are the land, 6+ are twelve pastel hues (roofs, toys, tents) in a light
        // and a deeper shade each.
        static readonly Color[] Land =
        {
            new Color(0.74f, 0.87f, 0.6f),    // 0 meadow
            new Color(0.62f, 0.8f, 0.54f),    // 1 shady grass
            new Color(0.44f, 0.66f, 0.47f),   // 2 wood
            new Color(0.6f, 0.8f, 0.94f),     // 3 water
            new Color(0.96f, 0.91f, 0.78f),   // 4 paths and paving
            new Color(0.76f, 0.73f, 0.72f),   // 5 stone and shadow
        };

        static Color KindColour(int k)
        {
            if (k < Land.Length) return Land[k];
            int hue = (k - Land.Length) / 2;
            bool deep = (k - Land.Length) % 2 == 1;
            return Color.HSVToRGB(hue / 12f, deep ? 0.5f : 0.36f, deep ? 0.8f : 0.96f);
        }

        static Color MapColour(Color c, out int kind)
        {
            float hh, s, v;
            Color.RGBToHSV(c, out hh, out s, out v);
            float deg = hh * 360f;
            if (s < 0.16f) kind = v > 0.7f ? 4 : 5;
            else if (deg >= 62f && deg < 170f) kind = v > 0.6f ? 0 : v > 0.42f ? 1 : 2;
            else if (deg >= 170f && deg < 255f && s > 0.22f) kind = 3;
            else if (deg >= 20f && deg < 62f && s < 0.42f) kind = v > 0.55f ? 4 : 5;     // sandy paths, wood, cobbles
            else kind = Land.Length + (Mathf.RoundToInt(hh * 12f) % 12) * 2 + (v < 0.62f ? 1 : 0);
            return KindColour(kind);
        }

        static float Hash(int x, int y)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        // The little pictures on the markers, drawn from simple shapes. Each is worked out at four
        // times the detail and averaged down, so the edges are smooth at any size.
        static Texture2D Glyph(System.Func<float, float, bool> inside)
        {
            const int n = 96, ss = 4;
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int hit = 0;
                    for (int sy = 0; sy < ss; sy++)
                        for (int sx = 0; sx < ss; sx++)
                            if (inside((x + (sx + 0.5f) / ss) / n * 2f - 1f, (y + (sy + 0.5f) / ss) / n * 2f - 1f)) hit++;
                    px[y * n + x] = new Color(1f, 1f, 1f, hit / (float)(ss * ss));
                }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Trilinear;
            t.SetPixels(px);
            t.Apply(true);
            return t;
        }

        static bool Box(float u, float v, float x0, float x1, float y0, float y1) { return u > x0 && u < x1 && v > y0 && v < y1; }
        static bool Disc(float u, float v, float x, float y, float r) { return (u - x) * (u - x) + (v - y) * (v - y) < r * r; }

        // (u runs left to right and v bottom to top, both -1 to 1.)
        void MakeIcons()
        {
            if (tipTex != null) return;
            // An arrowhead with a notch in its tail, so it's plain which way it points.
            tipTex = Glyph((u, v) => v > -0.85f && v < 0.95f && Mathf.Abs(u) < (0.95f - v) * 0.42f && v > -0.85f + (0.76f - Mathf.Abs(u)) * 0.55f);
            starTex = Glyph((u, v) =>
            {
                // A five-pointed star: inside at least four of its five lines.
                int n = 0;
                for (int i = 0; i < 5; i++)
                {
                    float a = (90f + 36f + i * 72f) * Mathf.Deg2Rad;
                    if (u * Mathf.Cos(a) + (v + 0.06f) * Mathf.Sin(a) < 0.36f) n++;
                }
                return n >= 4 && u * u + v * v < 1f;
            });
            // An embroidery hoop with a heart stitched in it (the checkpoints).
            flagTex = Glyph((u, v) =>
            {
                float r = Mathf.Sqrt(u * u + (v + 0.08f) * (v + 0.08f));
                if (r > 0.7f && r < 0.88f || Box(u, v, -0.13f, 0.13f, 0.76f, 1f)) return true;
                float hx = Mathf.Abs(u) / 0.44f, hy = (v + 0.1f) / 0.44f;
                float t = hy - Mathf.Sqrt(hx) * 0.8f;
                return hx * hx + t * t < 1f;
            });
            // The Pod: a round capsule with a porthole and two little fins.
            podTex = Glyph((u, v) =>
            {
                bool fin = v < -0.3f && v > -0.9f && Mathf.Abs(u) > 0.3f && Mathf.Abs(u) - 0.3f < (v + 0.95f) * 0.7f;
                return (u * u / 0.3f + v * v / 0.85f < 1f && !Disc(u, v, 0f, 0.2f, 0.24f)) || fin;
            });
            // A music note (the Town Band).
            noteTex = Glyph((u, v) => Disc(u, v * 1.15f, -0.42f, -0.72f, 0.3f) || Disc(u, v * 1.15f, 0.44f, -0.56f, 0.3f)
                || Box(u, v, -0.3f, -0.12f, -0.62f, 0.62f) || Box(u, v, 0.56f, 0.74f, -0.48f, 0.8f)
                || (u > -0.3f && u < 0.74f && v < 0.68f + u * 0.18f + 0.02f && v > 0.36f + u * 0.18f));
            // A map pin: a round head running down to a point.
            pinTex = Glyph((u, v) => Disc(u, v, 0f, 0.14f, 0.69f) || (v < 0f && v > -0.98f && Mathf.Abs(u) < (v + 0.98f) * 0.66f));
            iconTex = new Texture2D[5];
            // A castle tower.
            iconTex[(int)MapIcon.Sight] = Glyph((u, v) => (Box(u, v, -0.52f, 0.52f, -0.85f, 0.3f) && !(Mathf.Abs(u) < 0.2f && v < -0.35f) && !Disc(u, v, 0f, -0.35f, 0.2f))
                || Box(u, v, -0.72f, 0.72f, 0.2f, 0.5f) || (v >= 0.45f && v < 0.85f && (Mathf.Abs(u) < 0.2f || (Mathf.Abs(u) > 0.42f && Mathf.Abs(u) < 0.72f))));
            // A tree.
            iconTex[(int)MapIcon.Nature] = Glyph((u, v) => Box(u, v, -0.13f, 0.13f, -0.9f, 0f) || Disc(u, v, 0f, 0.42f, 0.44f) || Disc(u, v, -0.36f, 0.02f, 0.38f) || Disc(u, v, 0.36f, 0.02f, 0.38f));
            // A tent with a flag.
            iconTex[(int)MapIcon.Fun] = Glyph((u, v) => (v > -0.78f && v < 0.42f && Mathf.Abs(u) < 0.12f + (0.42f - v) * 0.66f && !(v < -0.1f && Mathf.Abs(u) < (-0.1f - v) * 0.42f))
                || Box(u, v, -0.05f, 0.05f, 0.3f, 0.95f) || (u >= 0f && u < 0.5f && Mathf.Abs(v - 0.76f) < (0.5f - u) * 0.4f));
            // A shopping bag.
            iconTex[(int)MapIcon.Shop] = Glyph((u, v) =>
            {
                float r = Mathf.Sqrt(u * u + (v - 0.28f) * (v - 0.28f));
                return (v > -0.82f && v < 0.3f && Mathf.Abs(u) < 0.62f - v * 0.1f) || (v >= 0.25f && r > 0.26f && r < 0.42f);
            });
            // X marks the spot.
            iconTex[(int)MapIcon.Treasure] = Glyph((u, v) => Mathf.Abs(u) < 0.75f && Mathf.Abs(v) < 0.75f && (Mathf.Abs(u - v) < 0.3f || Mathf.Abs(u + v) < 0.3f));
        }

        public void Release()
        {
            SaveFog();
            foreach (var t in new[] { painting, tipTex, starTex, flagTex, fogTex, podTex, noteTex, pinTex })
                if (t != null) Object.Destroy(t);
            if (iconTex != null) foreach (var t in iconTex) if (t != null) Object.Destroy(t);
            painting = tipTex = starTex = flagTex = fogTex = podTex = noteTex = pinTex = null;
            iconTex = null;
            job = null;
            seen = null;
        }

        // ------------------------------------------------------------------ Space

        Vector2 ToUV(Vector3 world)
        {
            return new Vector2((world.x - (area.center.x - half)) / (half * 2f), (world.z - (area.center.z - half)) / (half * 2f));
        }

        // The map (square) and the sidebar beside it, centred together on the screen.
        const float Frame = 22f, Gap = 30f;
        static float SideWidth { get { return Mathf.Clamp(UIKit.Width * 0.25f, 380f, 480f); } }

        Rect MapRect()
        {
            float W = UIKit.Width, side = SideWidth;
            float s = Mathf.Min(1080f - 130f, W - side - Gap - Frame * 2f - 80f);
            float all = s + Frame * 2f + Gap + side;
            return new Rect((W - all) * 0.5f + Frame, (1080f - s) * 0.5f, s, s);
        }

        Vector2 ToScreen(Rect m, Vector2 uv)
        {
            float span = 0.5f / zoom;
            float u = (uv.x - (view.x - span)) / (span * 2f), v = (uv.y - (view.y - span)) / (span * 2f);
            return new Vector2(m.x + u * m.width, m.yMax - v * m.height);
        }

        Vector2 FromScreen(Rect m, Vector2 g)
        {
            float span = 0.5f / zoom;
            float u = (g.x - m.x) / m.width, v = (m.yMax - g.y) / m.height;
            return new Vector2(view.x - span + u * span * 2f, view.y - span + v * span * 2f);
        }

        // ------------------------------------------------------------------ Things on the map
        // What's drawn is kept short on purpose: Patch, where to go next, the Pod, the checkpoints
        // you've reached, the Town Band, and the places MapPlaces says are worth a spot. Smaller
        // places fade in as you zoom, and nothing shows until you've been near it.

        enum Look { Pod, Checkpoint, Place, Band, Goal }

        class Target
        {
            public Vector2 UV;
            public Look Look;
            public MapIcon Icon;
            public string Name, Note;
            public bool Travel, Got, Minor;
            public bool Covered;             // another marker is right on top: only its name is shown
            public float Show = 1f;          // 0..1: how far it has faded in
            public Checkpoint Checkpoint;
        }

        readonly List<Target> targets = new List<Target>();

        // How far the smaller places have faded in at this zoom.
        float MinorShow { get { return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.75f, 2.15f, zoom)); } }

        float ShowOf(MapPin pin)
        {
            var rank = MapPlaces.Rank(pin);
            return rank == MapRank.Major ? 1f : rank == MapRank.Minor ? MinorShow : 0f;
        }

        // The name of the region nearest a spot (the Area pins).
        string RegionNear(Vector3 p, out float dist)
        {
            string best = null;
            dist = float.MaxValue;
            foreach (var pin in game.Level.MapPins)
            {
                if (pin.Type != MapPin.Kind.Area) continue;
                float d = new Vector2(pin.Position.x - p.x, pin.Position.z - p.z).magnitude;
                if (d < dist) { dist = d; best = pin.Name; }
            }
            return best;
        }

        string PlaceNear(Vector3 p)
        {
            string best = null;
            float bd = float.MaxValue;
            foreach (var pin in game.Level.MapPins)
            {
                float d = new Vector2(pin.Position.x - p.x, pin.Position.z - p.z).sqrMagnitude;
                if (d < bd) { bd = d; best = pin.Name; }
            }
            return best;
        }

        void GatherTargets(LevelInfo level)
        {
            targets.Clear();
            bool travel = CanTravel();
            foreach (var pin in level.MapPins)
            {
                if (pin.Type != MapPin.Kind.Place && pin.Type != MapPin.Kind.Shop) continue;
                float show = ShowOf(pin);
                if (show <= 0.01f) continue;
                Vector2 uv = ToUV(pin.Position);
                var icon = MapPlaces.Icon(pin);
                if (icon != MapIcon.Treasure && !Explored(uv)) continue;
                targets.Add(new Target { UV = uv, Look = Look.Place, Icon = icon, Name = pin.Name, Show = show, Minor = MapPlaces.Rank(pin) == MapRank.Minor });
            }
            foreach (var pin in level.MapPins)
            {
                if (pin.Type != MapPin.Kind.Band) continue;
                bool got = !string.IsNullOrEmpty(pin.Id) && GameState.IsCollected(pin.Id);
                targets.Add(new Target { UV = ToUV(pin.Position), Look = Look.Band, Got = got, Name = got ? pin.Name : "The Town Band", Note = got ? "Found!" : "Something the band needs is here" });
            }
            foreach (var cp in Checkpoints())
            {
                if (!GameState.IsHintSeen(CheckpointKey(cp))) continue;
                string near = PlaceNear(cp.SpawnPoint);
                targets.Add(new Target
                {
                    UV = ToUV(cp.SpawnPoint),
                    Look = Look.Checkpoint,
                    Name = near != null ? near : "Checkpoint",
                    Note = travel ? "Travel to this checkpoint" : "Checkpoint",
                    Travel = travel,
                    Checkpoint = cp
                });
            }
            if (!level.IsHub && level.Spawn != Vector3.zero)
                targets.Add(new Target { UV = ToUV(level.Spawn), Look = Look.Pod, Name = "The Pod", Note = travel ? "Travel back to the Pod" : null, Travel = travel });
            Vector3 at;
            string goal;
            if (QuestGuide.Target(out at, out goal))
                targets.Add(new Target { UV = ToUV(at), Look = Look.Goal, Name = string.IsNullOrEmpty(goal) ? "Next stop" : goal, Note = "Go here next" });

            // Two markers on one spot are one too many: the later kind in the list stays.
            float px = MapRect().width * zoom;
            for (int i = 0; i < targets.Count; i++)
                for (int j = i + 1; j < targets.Count && !targets[i].Covered; j++)
                {
                    var o = targets[j];
                    if (targets[i].Travel || (o.Look == targets[i].Look && o.Show < targets[i].Show)) continue;
                    float reach = o.Look == Look.Goal ? 14f : (IconSize(targets[i]) + IconSize(o)) * 0.42f;
                    if ((o.UV - targets[i].UV).magnitude * px < reach) targets[i].Covered = true;
                }
        }

        // Where a thing's picture sits on screen (the goal's pin stands up from its spot).
        Vector2 IconAt(Rect mr, Target t)
        {
            Vector2 p = ToScreen(mr, t.UV);
            return t.Look == Look.Goal ? p + new Vector2(0f, -30f) : p;
        }

        float IconSize(Target t)
        {
            float near = Mathf.InverseLerp(1f, 3f, zoom);
            switch (t.Look)
            {
                case Look.Pod: return 40f;
                case Look.Goal: return 46f;
                case Look.Band: return Mathf.Lerp(28f, 34f, near);
                case Look.Checkpoint: return Mathf.Lerp(18f, 30f, near);
                default: return t.Minor ? 24f : Mathf.Lerp(28f, 34f, near);
            }
        }

        Target Hovered()
        {
            if (game.Level == null) return null;
            GatherTargets(game.Level);
            Rect m = MapRect();
            Vector2 c = ToScreen(m, cursor);
            Target best = null;
            float bd = 30f * 30f;
            foreach (var t in targets)
            {
                if (t.Show < 0.5f || t.Covered) continue;
                float d = (IconAt(m, t) - c).sqrMagnitude;
                // Travel spots win ties (they're the ones you can do something with).
                if (t.Travel) d *= 0.6f;
                if (d < bd) { bd = d; best = t; }
            }
            return best;
        }

        // ------------------------------------------------------------------ Drawing helpers

        static readonly Color Cream = new Color(0.99f, 0.96f, 0.88f), Ink = new Color(0.3f, 0.18f, 0.12f);
        static readonly Color Rose = new Color(0.85f, 0.35f, 0.4f), Gold = new Color(0.98f, 0.72f, 0.2f);
        static readonly Color PatchPink = new Color(1f, 0.5f, 0.65f), PodBlue = new Color(0.36f, 0.54f, 0.84f);

        static Color IconColour(MapIcon icon)
        {
            switch (icon)
            {
                case MapIcon.Nature: return new Color(0.29f, 0.56f, 0.38f);
                case MapIcon.Fun: return new Color(0.88f, 0.43f, 0.32f);
                case MapIcon.Shop: return new Color(0.2f, 0.55f, 0.62f);
                case MapIcon.Treasure: return new Color(0.8f, 0.2f, 0.24f);
                default: return new Color(0.5f, 0.36f, 0.55f);
            }
        }

        static Color A(Color c, float k) { return new Color(c.r, c.g, c.b, c.a * k); }

        static void RunningStitch(Rect r, Color c, float dash = 7f, float gap = 5f, float thick = 2f)
        {
            for (float x = r.x + 2f; x < r.xMax - dash * 0.5f; x += dash + gap)
            {
                float w = Mathf.Min(dash, r.xMax - x);
                UIKit.Fill(new Rect(x, r.y, w, thick), c, 1f);
                UIKit.Fill(new Rect(x, r.yMax - thick, w, thick), c, 1f);
            }
            for (float y = r.y + 2f; y < r.yMax - dash * 0.5f; y += dash + gap)
            {
                float hh = Mathf.Min(dash, r.yMax - y);
                UIKit.Fill(new Rect(r.x, y, thick, hh), c, 1f);
                UIKit.Fill(new Rect(r.xMax - thick, y, thick, hh), c, 1f);
            }
        }

        // A turn about a point, in the menu's own coordinates.
        static Matrix4x4 Turn(float degrees, Vector2 pivot)
        {
            var p3 = new Vector3(pivot.x, pivot.y, 0f);
            return Matrix4x4.Translate(p3) * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, degrees)) * Matrix4x4.Translate(-p3);
        }

        // A felt tag with a stitched edge.
        static void Tag(Rect r, Color stitch, float k)
        {
            UIKit.Fill(new Rect(r.x + 2f, r.y + 4f, r.width, r.height), new Color(0f, 0f, 0f, 0.25f * k), 9f);
            UIKit.Fill(r, new Color(Cream.r, Cream.g, Cream.b, 0.98f * k), 9f);
            RunningStitch(new Rect(r.x + 4f, r.y + 4f, r.width - 8f, r.height - 8f), new Color(stitch.r, stitch.g, stitch.b, 0.6f * k), 5f, 3f, 1.4f);
        }

        // Writing straight on the map, with a soft edge so it reads over anything without a box
        // behind it: dark letters with a pale edge, or pale letters with a dark one.
        static void MapText(Rect r, string text, GUIStyle style, Color ink, Color edge, float k)
        {
            style.normal.textColor = A(edge, k);
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (dx != 0 || dy != 0) UIKit.Label(new Rect(r.x + dx * 1.7f, r.y + dy * 1.7f, r.width, r.height), text, style);
            style.normal.textColor = A(ink, k);
            UIKit.Label(r, text, style);
        }

        // A round marker: a white rim, a colour, and a white picture.
        static void Marker(Vector2 c, float d, Color col, Texture2D glyph, Color ink, float k)
        {
            UIKit.Circle(c + new Vector2(0f, d * 0.07f), d + 1f, new Color(0.1f, 0.05f, 0.1f, 0.3f * k));
            UIKit.Circle(c, d, new Color(1f, 1f, 1f, k));
            UIKit.Circle(c, d - Mathf.Max(3f, d * 0.13f), A(col, k));
            float g = d * 0.6f;
            UIKit.Icon(new Rect(c.x - g * 0.5f, c.y - g * 0.5f, g, g), glyph, A(ink, k));
        }

        // The goal: a gold pin with its point on the spot (c is the middle of the round part).
        void GoalPin(Vector2 c, float d, float k)
        {
            UIKit.Icon(new Rect(c.x - d * 0.72f, c.y - d * 0.62f + 3f, d * 1.44f, d * 1.44f), pinTex, new Color(0.1f, 0.05f, 0.1f, 0.3f * k));
            UIKit.Icon(new Rect(c.x - d * 0.72f, c.y - d * 0.62f, d * 1.44f, d * 1.44f), pinTex, new Color(1f, 1f, 1f, k));
            float e = d * 0.84f;
            UIKit.Icon(new Rect(c.x - e * 0.72f, c.y - e * 0.62f, e * 1.44f, e * 1.44f), pinTex, A(Gold, k));
            UIKit.Icon(new Rect(c.x - d * 0.27f, c.y - d * 0.29f, d * 0.54f, d * 0.54f), starTex, new Color(1f, 1f, 1f, k));
        }

        void DrawIcon(Vector2 c, float d, Target t, float k)
        {
            switch (t.Look)
            {
                case Look.Pod: Marker(c, d, PodBlue, podTex, Color.white, k); break;
                case Look.Checkpoint: Marker(c, d, new Color(1f, 0.95f, 0.82f), flagTex, new Color(0.88f, 0.52f, 0.12f), k); break;
                case Look.Band: Marker(c, d, t.Got ? Gold : new Color(0.52f, 0.47f, 0.62f), noteTex, Color.white, k); break;
                case Look.Goal: GoalPin(c, d, k); break;
                default: Marker(c, d, IconColour(t.Icon), iconTex[(int)t.Icon], Color.white, k); break;
            }
        }

        static bool Inside(Rect r, Vector2 p, float pad) { return p.x > r.x - pad && p.x < r.xMax + pad && p.y > r.y - pad && p.y < r.yMax + pad; }
        static bool Within(Rect r, Rect b, float pad) { return b.x > r.x + pad && b.xMax < r.xMax - pad && b.y > r.y + pad && b.yMax < r.yMax - pad; }

        // ------------------------------------------------------------------ Drawing

        public void Draw(bool kb)
        {
            MakeIcons();
            BuildFog();
            var level = game.Level;
            float W = UIKit.Width, H = UIKit.Height;
            float k = Mathf.Clamp01(openTime / 0.2f);
            float pop = UIKit.EaseOutBack(Mathf.Clamp01(openTime / 0.35f));
            float drop = (1f - pop) * 50f;
            UIKit.Fill(new Rect(0f, 0f, W, H), new Color(0.1f, 0.07f, 0.13f, 0.78f * k));
            if (UIArt.PatternKnit != null) UIKit.PatternFill(new Rect(0f, 0f, W, H), UIArt.PatternKnit, new Color(1f, 1f, 1f, 0.03f * k), 60f, Vector2.zero);

            Rect mr = MapRect();
            mr.y += drop;

            // ----- The map, in a quilted frame -----
            var frame = new Rect(mr.x - Frame, mr.y - Frame, mr.width + Frame * 2f, mr.height + Frame * 2f);
            UIKit.Fill(new Rect(frame.x + 6f, frame.y + 10f, frame.width, frame.height), new Color(0f, 0f, 0f, 0.35f * k), 22f);
            UIKit.Fill(frame, new Color(0.62f, 0.32f, 0.36f, k), 22f);
            RunningStitch(new Rect(frame.x + 8f, frame.y + 8f, frame.width - 16f, frame.height - 16f), new Color(1f, 0.93f, 0.82f, 0.7f * k), 10f, 7f, 2f);
            UIKit.Fill(mr, new Color(0.93f, 0.88f, 0.76f, k));
            float span = 0.5f / zoom;
            var tc = new Rect(view.x - span, view.y - span, span * 2f, span * 2f);
            if (painting != null) GUI.DrawTextureWithTexCoords(mr, painting, tc, true);
            else UIKit.Label(mr, "Stitching the map...", UIKit.Style(30, true, TextAnchor.MiddleCenter, new Color(0.36f, 0.22f, 0.16f, 0.6f * k)));
            if (fogTex != null) GUI.DrawTextureWithTexCoords(mr, fogTex, tc, true);

            var hover = Hovered();     // (this also gathers what's to draw)
            LayOut(mr, level);
            foreach (var w in words) DrawWords(mr, w, k);
            foreach (var t in targets)
            {
                Vector2 p = IconAt(mr, t);
                float d = IconSize(t);
                if (t.Covered || !Inside(mr, p, -d * 0.5f) || t == hover) continue;
                DrawIcon(p, d, t, k * t.Show);
            }
            DrawPatch(mr, k);
            DrawEdgeArrows(mr, k);
            DrawCursor(mr, k, kb, hover);

            // Edge of the map, the compass and the zoom.
            UIKit.Outline(mr, new Color(0.35f, 0.22f, 0.2f, 0.9f * k), 3f, 2f);
            var nc = new Vector2(mr.xMax - 38f, mr.y + 38f);
            UIKit.Circle(nc + new Vector2(0f, 3f), 50f, new Color(0f, 0f, 0f, 0.22f * k));
            UIKit.Circle(nc, 50f, new Color(Cream.r, Cream.g, Cream.b, 0.96f * k));
            UIKit.Icon(new Rect(nc.x - 7f, nc.y - 21f, 14f, 14f), tipTex, new Color(0.85f, 0.3f, 0.3f, k));
            UIKit.Label(new Rect(nc.x - 20f, nc.y - 9f, 40f, 26f), "N", UIKit.Style(19, true, TextAnchor.MiddleCenter, A(Ink, k)));
            var zr = new Rect(mr.x + 16f, mr.yMax - 44f, 168f, 28f);
            UIKit.Fill(new Rect(zr.x, zr.y + 3f, zr.width, zr.height), new Color(0f, 0f, 0f, 0.2f * k), 14f);
            UIKit.Fill(zr, new Color(Cream.r, Cream.g, Cream.b, 0.96f * k), 14f);
            UIKit.Fill(new Rect(zr.x + 11f, zr.center.y - 1.25f, 11f, 2.5f), A(Ink, k), 1f);
            UIKit.Fill(new Rect(zr.xMax - 22f, zr.center.y - 1.25f, 11f, 2.5f), A(Ink, k), 1f);
            UIKit.Fill(new Rect(zr.xMax - 17.75f, zr.center.y - 5.5f, 2.5f, 11f), A(Ink, k), 1f);
            var track = new Rect(zr.x + 32f, zr.center.y - 2f, zr.width - 64f, 4f);
            float zt = Mathf.Log(Mathf.Max(MinZoom, zoom) / MinZoom) / Mathf.Log(MaxZoom / MinZoom);
            UIKit.Fill(track, new Color(Ink.r, Ink.g, Ink.b, 0.2f * k), 2f);
            UIKit.Fill(new Rect(track.x, track.y, track.width * zt, track.height), A(Rose, k), 2f);
            UIKit.Circle(new Vector2(track.x + track.width * zt, zr.center.y), 14f, A(Rose, k));

            DrawSidebar(new Rect(frame.xMax + Gap, frame.y, SideWidth, frame.height), level, k, kb);
        }

        // ----- Names -----
        // Every name is given a spot that doesn't touch a marker or another name: regions first,
        // then places, the big ones before the small. A name with no room is left out (it still
        // shows when you point at the place).

        class Words
        {
            public string Text;
            public Rect Box;
            public int Size;
            public bool Upright, Region;
            public float Show;
        }

        readonly List<Words> words = new List<Words>();
        readonly List<Rect> taken = new List<Rect>();

        bool Free(Rect r)
        {
            foreach (var o in taken) if (r.Overlaps(o)) return false;
            return true;
        }

        static readonly Vector2[] RegionTries =
        {
            new Vector2(0f, 0f), new Vector2(0f, -1f), new Vector2(0f, 1f), new Vector2(0f, -1.8f), new Vector2(0f, 1.8f),
            new Vector2(-0.35f, -1.2f), new Vector2(0.35f, -1.2f), new Vector2(-0.35f, 1.2f), new Vector2(0.35f, 1.2f),
            new Vector2(-0.6f, 0f), new Vector2(0.6f, 0f), new Vector2(0f, -2.8f), new Vector2(0f, 2.8f),
        };

        void LayOut(Rect mr, LevelInfo level)
        {
            words.Clear();
            taken.Clear();
            foreach (var t in targets)
            {
                Vector2 p = IconAt(mr, t);
                float d = IconSize(t) + 4f;
                taken.Add(new Rect(p.x - d * 0.5f, p.y - d * 0.5f, d, d));
            }
            if (game.Player != null)
            {
                Vector2 me = ToScreen(mr, ToUV(game.Player.transform.position));
                taken.Add(new Rect(me.x - 26f, me.y - 26f, 52f, 52f));
            }
            for (int pass = 0; pass < 2; pass++)
            {
                var rank = pass == 0 ? MapRank.Major : MapRank.Minor;
                float show = pass == 0 ? 1f : MinorShow;
                if (show <= 0.01f) continue;
                foreach (var pin in level.MapPins)
                {
                    if (pin.Type != MapPin.Kind.Area || MapPlaces.Rank(pin) != rank) continue;
                    Vector2 uv = ToUV(pin.Position);
                    if (!Explored(uv)) continue;
                    Vector2 p = ToScreen(mr, uv);
                    int size = Mathf.RoundToInt(Mathf.Lerp(17f, 23f, Mathf.InverseLerp(1f, 3f, zoom)) * (pass == 0 ? 1f : 0.82f));
                    string text = pin.Name.ToUpperInvariant();
                    float w = UIKit.TextWidth(text, UIKit.Style(size, true, TextAnchor.MiddleCenter, Ink)) + 10f, h = size * 1.3f;
                    bool upright = pin.Name.Contains("Ravine") || pin.Name.Contains("Canal");
                    foreach (var off in RegionTries)
                    {
                        Rect r = upright ? new Rect(p.x - h * 0.5f, p.y - w * 0.5f + off.y * h * 2f, h, w)
                                         : new Rect(p.x - w * 0.5f + off.x * w, p.y - h * 0.5f + off.y * h, w, h);
                        // (Pushed back in from the edge when the whole map is showing.)
                        if (Inside(mr, p, 0f))
                        {
                            r.x = Mathf.Clamp(r.x, mr.x + 8f, mr.xMax - 8f - r.width);
                            r.y = Mathf.Clamp(r.y, mr.y + 8f, mr.yMax - 8f - r.height);
                        }
                        if (!Free(r)) continue;
                        taken.Add(r);
                        words.Add(new Words { Text = text, Box = r, Size = size, Upright = upright, Region = true, Show = show });
                        break;
                    }
                }
                foreach (var t in targets)
                {
                    if (t.Look != Look.Place || t.Minor != (pass == 1)) continue;
                    int size = pass == 0 ? Mathf.RoundToInt(Mathf.Lerp(14f, 17f, Mathf.InverseLerp(1f, 3f, zoom))) : 14;
                    float w = UIKit.TextWidth(t.Name, UIKit.Style(size, true, TextAnchor.MiddleCenter, Ink)) + 6f, h = size * 1.25f;
                    Vector2 p = IconAt(mr, t);
                    float d = IconSize(t) * 0.5f + 3f;
                    for (int side = 0; side < 4; side++)
                    {
                        Rect r = side == 0 ? new Rect(p.x - w * 0.5f, p.y + d, w, h)
                               : side == 1 ? new Rect(p.x + d, p.y - h * 0.5f, w, h)
                               : side == 2 ? new Rect(p.x - d - w, p.y - h * 0.5f, w, h)
                               : new Rect(p.x - w * 0.5f, p.y - d - h, w, h);
                        if (!Free(r) || (Inside(mr, p, 0f) && !Within(mr, r, 4f))) continue;
                        taken.Add(r);
                        words.Add(new Words { Text = t.Name, Box = r, Size = size, Show = t.Show });
                        break;
                    }
                }
            }
        }

        void DrawWords(Rect mr, Words w, float k)
        {
            // (Nothing half off the edge, or under the compass and the zoom.)
            if (!Within(mr, w.Box, 2f) || w.Box.Overlaps(new Rect(mr.xMax - 68f, mr.y, 68f, 68f)) || w.Box.Overlaps(new Rect(mr.x, mr.yMax - 50f, 190f, 50f))) return;
            var style = UIKit.Style(w.Size, true, TextAnchor.MiddleCenter, Ink);
            Color ink = w.Region ? new Color(1f, 0.97f, 0.9f) : new Color(0.2f, 0.12f, 0.1f);
            Color edge = w.Region ? new Color(0.3f, 0.18f, 0.2f, 0.62f) : new Color(1f, 0.98f, 0.92f, 0.75f);
            if (!w.Upright) { MapText(w.Box, w.Text, style, ink, edge, k * w.Show); return; }
            Matrix4x4 saved = GUI.matrix;
            GUI.matrix = saved * Turn(-90f, w.Box.center);
            MapText(new Rect(w.Box.center.x - w.Box.height * 0.5f, w.Box.center.y - w.Box.width * 0.5f, w.Box.height, w.Box.width), w.Text, style, ink, edge, k * w.Show);
            GUI.matrix = saved;
        }

        // Patch: a pink button with a little tip showing which way he's facing.
        void DrawPatch(Rect mr, float k)
        {
            if (game.Player == null) return;
            Vector2 p = ToScreen(mr, ToUV(game.Player.transform.position));
            if (!Inside(mr, p, -14f)) return;
            float pulse = Mathf.Repeat(Time.unscaledTime * 0.6f, 1f);
            UIKit.Circle(p, 30f + pulse * 46f, A(PatchPink, 0.35f * (1f - pulse) * k));
            Matrix4x4 saved = GUI.matrix;
            GUI.matrix = saved * Turn(game.Player.transform.eulerAngles.y, p);
            UIKit.Icon(new Rect(p.x - 13f, p.y - 34f, 26f, 26f), tipTex, new Color(1f, 1f, 1f, k));
            UIKit.Icon(new Rect(p.x - 9f, p.y - 29f, 18f, 18f), tipTex, A(PatchPink, k));
            GUI.matrix = saved;
            UIKit.Circle(p + new Vector2(0f, 2f), 33f, new Color(0.1f, 0.05f, 0.1f, 0.3f * k));
            UIKit.Circle(p, 32f, new Color(1f, 1f, 1f, k));
            UIKit.Circle(p, 26f, A(PatchPink, k));
            UIKit.Heart(p + new Vector2(0f, 1f), 14f, new Color(1f, 1f, 1f, k));
        }

        // When Patch or the goal is off the edge of the view, an arrow at the edge points the way.
        void DrawEdgeArrows(Rect mr, float k)
        {
            if (game.Player != null) EdgeArrow(mr, ToScreen(mr, ToUV(game.Player.transform.position)), PatchPink, k);
            foreach (var t in targets) if (t.Look == Look.Goal) EdgeArrow(mr, ToScreen(mr, t.UV), Gold, k);
        }

        void EdgeArrow(Rect mr, Vector2 p, Color col, float k)
        {
            if (Inside(mr, p, -14f)) return;
            Vector2 c = mr.center, dir = (p - c).normalized;
            float tx = dir.x != 0f ? (mr.width * 0.5f - 26f) / Mathf.Abs(dir.x) : float.MaxValue;
            float ty = dir.y != 0f ? (mr.height * 0.5f - 26f) / Mathf.Abs(dir.y) : float.MaxValue;
            Vector2 e = c + dir * Mathf.Min(tx, ty);
            UIKit.Circle(e + new Vector2(0f, 2f), 35f, new Color(0.1f, 0.05f, 0.1f, 0.3f * k));
            UIKit.Circle(e, 34f, new Color(1f, 1f, 1f, k));
            UIKit.Circle(e, 29f, A(col, k));
            UIKit.IconTransformed(new Rect(e.x - 9f, e.y - 9f, 18f, 18f), tipTex, new Color(1f, 1f, 1f, k), Mathf.Atan2(dir.x, -dir.y) * Mathf.Rad2Deg, 1f);
        }

        // The cursor: a ring; over something it snaps on, and a tag says what it is.
        void DrawCursor(Rect mr, float k, bool kb, Target hover)
        {
            Vector2 c = ToScreen(mr, cursor);
            if (hover == null)
            {
                UIKit.CircleOutline(c, 34f, new Color(0.2f, 0.1f, 0.15f, 0.35f * k), 5f);
                UIKit.CircleOutline(c, 32f, new Color(1f, 1f, 1f, k), 3f);
                UIKit.Circle(c, 6f, new Color(1f, 1f, 1f, k));
                return;
            }
            c = IconAt(mr, hover);
            float d = IconSize(hover) * 1.2f;
            if (hover.Look != Look.Goal) UIKit.CircleOutline(c, d + 12f, A(Rose, k), 3f);
            DrawIcon(c, d, hover, k);
            var nameStyle = UIKit.Style(21, true, TextAnchor.MiddleLeft, A(Ink, k));
            var noteStyle = UIKit.Style(16, true, TextAnchor.MiddleLeft, new Color(0.55f, 0.3f, 0.32f, k));
            float prompt = hover.Travel ? UIKit.PromptWidth(PromptAction.Confirm, 26f, kb) + 8f : 0f;
            float w = Mathf.Max(UIKit.TextWidth(hover.Name, nameStyle), hover.Note != null ? UIKit.TextWidth(hover.Note, noteStyle) + prompt : 0f) + 36f;
            float h = hover.Note != null ? 74f : 46f;
            var r = new Rect(c.x + d * 0.5f + 14f, c.y - h * 0.5f, w, h);
            if (r.xMax > mr.xMax - 8f) r.x = c.x - d * 0.5f - 14f - w;
            r.y = Mathf.Clamp(r.y, mr.y + 8f, mr.yMax - 8f - h);
            Tag(r, Rose, k);
            UIKit.Label(new Rect(r.x + 18f, r.y + 8f, w - 20f, 30f), hover.Name, nameStyle);
            if (hover.Note == null) return;
            if (hover.Travel) UIKit.Prompt(r.x + 18f, r.y + 39f, 26f, PromptAction.Confirm, kb, k);
            UIKit.Label(new Rect(r.x + 18f + prompt, r.y + 38f, w - prompt - 20f, 28f), hover.Note, noteStyle);
        }

        static GUIStyle Head(float k) { return UIKit.Style(15, true, TextAnchor.MiddleLeft, A(Rose, k)); }

        // The sidebar: the level's name, where you are, what to do next, what's left, and the key.
        void DrawSidebar(Rect sb, LevelInfo level, float k, bool kb)
        {
            UIKit.Panel(sb, new Color(0.99f, 0.95f, 0.88f, 0.98f * k), new Color(Rose.r, Rose.g, Rose.b, 0.55f * k), 22f);
            float px = sb.x + 34f, pw = sb.width - 68f, y = sb.y + 34f;
            var rule = new Color(Rose.r, Rose.g, Rose.b, 0.25f * k);

            // The title, on a ribbon.
            var titleStyle = UIKit.Style(Mathf.RoundToInt(Mathf.Clamp(pw / Mathf.Max(8, level.MapTitle.Length) * 1.55f, 24f, 38f)), true, TextAnchor.MiddleCenter, new Color(1f, 0.97f, 0.9f, k));
            var ribbon = new Rect(sb.x - 12f, y, sb.width + 24f, 64f);
            UIKit.Fill(new Rect(ribbon.x + 2f, ribbon.y + 5f, ribbon.width, ribbon.height), new Color(0f, 0f, 0f, 0.22f * k), 8f);
            UIKit.Fill(ribbon, new Color(0.82f, 0.27f, 0.32f, k), 8f);
            RunningStitch(new Rect(ribbon.x + 8f, ribbon.y + 7f, ribbon.width - 16f, ribbon.height - 14f), new Color(1f, 0.95f, 0.85f, 0.7f * k));
            UIKit.Label(ribbon, level.MapTitle, titleStyle);
            y += 90f;

            // You are here.
            if (game.Player != null)
            {
                float dist;
                string where = RegionNear(game.Player.transform.position, out dist);
                if (where != null)
                {
                    UIKit.Label(new Rect(px, y, pw, 22f), "YOU ARE IN", Head(k));
                    UIKit.Label(new Rect(px, y + 22f, pw, 38f), where, UIKit.Style(28, true, TextAnchor.MiddleLeft, A(Ink, k)));
                    y += 76f;
                }
            }

            // What to do next.
            string next = GameSettings.QuestObjective && QuestGuide.Current != null ? QuestGuide.Current.Objective() : null;
            if (!string.IsNullOrEmpty(next))
            {
                var ns = UIKit.Style(18, true, TextAnchor.UpperLeft, A(Ink, k), true);
                float nh = Mathf.Min(120f, ns.CalcHeight(new GUIContent(next), pw - 74f));
                var card = new Rect(px - 8f, y, pw + 16f, Mathf.Max(76f, nh + 46f));
                UIKit.Fill(card, new Color(1f, 0.86f, 0.5f, 0.45f * k), 12f);
                GoalPin(new Vector2(card.x + 32f, card.y + 34f), 36f, k);
                UIKit.Label(new Rect(card.x + 64f, card.y + 10f, card.width - 74f, 22f), "NEXT", UIKit.Style(15, true, TextAnchor.MiddleLeft, new Color(0.62f, 0.38f, 0.08f, k)));
                UIKit.Label(new Rect(card.x + 64f, card.y + 34f, card.width - 78f, nh), next, ns);
                y = card.yMax + 22f;
            }
            UIKit.Fill(new Rect(px, y, pw, 2f), rule, 1f);
            y += 18f;

            // What's left to find, with little progress bars.
            UIKit.Label(new Rect(px, y, pw, 22f), "FOUND SO FAR", Head(k));
            y += 32f;
            const float row = 42f;
            if (level.HeartstringIds.Count > 0)
            {
                Progress(px, y, pw, level.HeartstringCount(), level.HeartstringIds.Count, "Heartstrings", new Color(0.95f, 0.45f, 0.42f), k, 0);
                y += row;
            }
            if (level.CollectibleIds.Count > 0)
            {
                Progress(px, y, pw, level.CollectedCount(), level.CollectibleIds.Count, "Golden Buttons", Gold, k, 1);
                y += row;
            }
            if (level.SecretIds.Count > 0)
            {
                Progress(px, y, pw, level.SecretCount(), level.SecretIds.Count, CollectibleTheme.Current.SecretPlural, new Color(0.45f, 0.67f, 0.95f), k, 2);
                y += row;
            }
            int bands = 0, bandGot = 0;
            foreach (var pin in level.MapPins)
                if (pin.Type == MapPin.Kind.Band) { bands++; if (GameState.IsCollected(pin.Id)) bandGot++; }
            if (bands > 0)
            {
                Progress(px, y, pw, bandGot, bands, "Town Band", new Color(0.62f, 0.5f, 0.82f), k, 3);
                y += row;
            }
            Progress(px, y, pw, Mathf.RoundToInt(ExploredShare() * 100f), 100, "Explored", new Color(0.4f, 0.66f, 0.5f), k, 4);

            // The key and the controls, at the bottom.
            float cy = sb.yMax - 116f;
            float h = 28f, half2 = pw * 0.5f;
            UIKit.PromptLabel(px, cy, h, PromptAction.Rotate, "Zoom", kb, Ink, k);
            UIKit.PromptLabel(px + half2, cy, h, PromptAction.Sticker, "Find Patch", kb, Ink, k);
            UIKit.PromptLabel(px, cy + 40f, h, PromptAction.Confirm, "Travel", kb, Ink, k);
            UIKit.PromptLabel(px + half2, cy + 40f, h, PromptAction.Map, "Close", kb, Ink, k);
            UIKit.Fill(new Rect(px, cy - 20f, pw, 2f), rule, 1f);
            var keyStyle = UIKit.Style(16, true, TextAnchor.MiddleLeft, A(Ink, k));
            float ky = cy - 172f;
            UIKit.Fill(new Rect(px, ky - 16f, pw, 2f), rule, 1f);
            UIKit.Label(new Rect(px, ky, pw, 22f), "KEY", Head(k));
            ky += 32f;
            for (int i = 0; i < Key.Length; i++)
            {
                var c = new Vector2(px + 13f + (i % 2) * half2, ky + 13f + (i / 2) * 36f);
                DrawIcon(c, 26f, Key[i], k);
                UIKit.Label(new Rect(c.x + 22f, c.y - 13f, half2 - 38f, 26f), Key[i].Name, keyStyle);
            }
        }

        static readonly Target[] Key =
        {
            new Target { Look = Look.Pod, Name = "The Pod" },
            new Target { Look = Look.Checkpoint, Name = "Checkpoint" },
            new Target { Look = Look.Place, Icon = MapIcon.Sight, Name = "Sight" },
            new Target { Look = Look.Place, Icon = MapIcon.Nature, Name = "Nature" },
            new Target { Look = Look.Place, Icon = MapIcon.Fun, Name = "Fun and games" },
            new Target { Look = Look.Place, Icon = MapIcon.Shop, Name = "Shop or service" },
        };

        // One row of the "found so far" list: an icon, the name, the count and a bar underneath.
        void Progress(float x, float y, float w, int got, int of, string label, Color col, float k, int icon)
        {
            var c = A(col, k);
            Vector2 ic = new Vector2(x + 13f, y + 15f);
            switch (icon)
            {
                case 0: UIKit.Heart(ic, 23f, c); break;
                case 1: UIKit.Icon(new Rect(ic.x - 13f, ic.y - 13f, 26f, 26f), PatchworkAssets.IconButton, new Color(1f, 1f, 1f, k)); break;
                case 2: UIKit.Circle(ic, 21f, c); UIKit.Circle(ic + new Vector2(-4f, -4f), 6f, new Color(1f, 1f, 1f, 0.8f * k)); break;
                case 3: UIKit.Icon(new Rect(ic.x - 12f, ic.y - 12f, 24f, 24f), noteTex, c); break;
                default: UIKit.Icon(new Rect(ic.x - 12f, ic.y - 12f, 24f, 24f), starTex, c); break;
            }
            UIKit.Label(new Rect(x + 38f, y, w * 0.6f, 22f), label, UIKit.Style(17, true, TextAnchor.MiddleLeft, A(Ink, k)));
            bool all = of > 0 && got >= of;
            UIKit.Label(new Rect(x + w - 90f, y, 90f, 22f), icon == 4 ? got + "%" : got + " / " + of, UIKit.Style(17, true, TextAnchor.MiddleRight, all ? c : A(Ink, k)));
            var bar = new Rect(x + 38f, y + 25f, w - 38f, 7f);
            UIKit.Fill(bar, new Color(0.3f, 0.2f, 0.2f, 0.12f * k), 3.5f);
            float f = of > 0 ? Mathf.Clamp01(got / (float)of) : 0f;
            if (f > 0f) UIKit.Fill(new Rect(bar.x, bar.y, Mathf.Max(8f, bar.width * f), bar.height), c, 3.5f);
        }
    }
}
