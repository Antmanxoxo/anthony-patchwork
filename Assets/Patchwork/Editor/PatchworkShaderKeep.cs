using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Patchwork.EditorTools
{
    // Keeps every version of the URP Lit shader the game uses in the build, so a built game
    // looks the same as Play mode.
    //
    // The game makes all its materials in code while it runs. A build only keeps the shader
    // versions some material saved in the project uses; anything else is stripped, and a
    // material asking for a stripped version quietly gets a different one. That's how a build
    // ends up with shiny floors that should be matt, glass and light beams with reflections,
    // missing glow, or the wrong colours. So for each combination the game turns on (bumpy,
    // glow, see-through, no reflections, no highlights, ...) there's a small "keeper" material
    // in Resources/ShaderKeep, which makes the build keep that version.
    //
    // Where the combinations come from:
    //  - a fixed list: every material maker in PatchworkAssets, each also with reflections off
    //    and with reflections and highlights off (as Level 2's floors, glass and sunbeams, and
    //    the cutscene light beams, use them),
    //  - and every time you stop Play mode, whatever combinations were actually in use, so
    //    anything new gets a keeper without anyone having to remember.
    // Patchwork > Build for Windows runs the fixed list again before building, and every build
    // checks the keepers still have the keywords they should (URP re-checks material keywords
    // on import and can drop ones it thinks don't match the material's settings).
    [InitializeOnLoad]
    public static class PatchworkShaderKeep
    {
        const string Folder = "Assets/Patchwork/Resources/ShaderKeep";
        const string ResourcesFolder = "Assets/Patchwork/Resources";
        const string NormalPath = "Assets/Patchwork/Resources/PW_Keep_Normal.asset";
        const string LitName = "Universal Render Pipeline/Lit";

        static PatchworkShaderKeep()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (SessionState.GetBool("Patchwork.ShaderKeepDone", false)) return;
                SessionState.SetBool("Patchwork.ShaderKeepDone", true);
                EnsureAll(false);
            };
        }

        // Leaving Play mode: every Lit material still alive is one the game made (or loaded);
        // make sure each combination of shader features it uses has a keeper.
        static void OnPlayMode(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.ExitingPlayMode) return;
            var seen = new List<Material>();
            foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
                if (m != null && m.shader != null && m.shader.name == LitName) seen.Add(m);
            int made = Keep(seen, true);
            if (made > 0) Debug.Log("Patchwork: " + made + " new shader version(s) the game used this time will be kept in builds (Resources/ShaderKeep).");
        }

        [MenuItem("Patchwork/Build Checks/Keep Shader Versions", false, 61)]
        static void MenuEnsure() { EnsureAll(true); }

        // The fixed list. Returns how many keepers were made or mended.
        public static int EnsureAll(bool report)
        {
            var sources = new List<Material>();
            try
            {
                PatchworkAssets.EnsureInit();
                var c = new Color(0.8f, 0.6f, 0.5f);
                var white = Texture2D.whiteTexture;
                sources.Add(PatchworkAssets.Plain(c, 0.3f));
                sources.Add(PatchworkAssets.Plain(new Color(0.2f, 0.4f, 0.8f, 0.5f), 0.6f));
                sources.Add(PatchworkAssets.Felt(c));
                sources.Add(PatchworkAssets.Fabric(c));
                sources.Add(PatchworkAssets.Cobble(c));
                sources.Add(PatchworkAssets.Plaster(c));
                sources.Add(PatchworkAssets.Planks(c));
                sources.Add(PatchworkAssets.Cardboard(c));
                sources.Add(PatchworkAssets.Glow(c, 1.5f));
                sources.Add(PatchworkAssets.Water(new Color(0.3f, 0.5f, 0.8f)));
                sources.Add(PatchworkAssets.Bubble(new Color(0.7f, 0.85f, 1f, 0.5f)));
                sources.Add(PatchworkAssets.CraftWater(0.6f, Vector2.one));
                sources.Add(PatchworkAssets.Sticker(white));
                sources.Add(PatchworkAssets.SoftShadow(white));
                sources.Add(PatchworkAssets.Print(PatchworkAssets.PrintKind.Stripes, c, Color.white));
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Patchwork: couldn't make some of the game's materials to check their shader versions (" + e.Message + "). Pressing Play once covers them instead.");
            }
            sources.RemoveAll(m => m == null || m.shader == null || m.shader.name != LitName);

            // Each one as it is, with reflections off, and with reflections and highlights off.
            var all = new List<Material>();
            foreach (var s in sources)
            {
                all.Add(s);
                var r = new Material(s);
                Turn(r, "_ENVIRONMENTREFLECTIONS_OFF", "_EnvironmentReflections", true);
                all.Add(r);
                var rs = new Material(r);
                Turn(rs, "_SPECULARHIGHLIGHTS_OFF", "_SpecularHighlights", true);
                all.Add(rs);
            }
            int made = Keep(all, false);
            int mended = Verify(false);
            if (report || made + mended > 0)
                Debug.Log("Patchwork: shader versions checked: " + made + " keeper(s) added, " + mended + " mended, " + KeeperCount() + " in all.");
            return made + mended;
        }

        // Called by every build: puts back any keyword URP took off a keeper. Returns how many.
        public static int Verify(bool log)
        {
            int mended = 0;
            foreach (var path in KeeperPaths())
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) continue;
                string want = m.name.StartsWith("PW_Keep_") ? WantedFrom(path) : null;
                if (want == null) continue;
                if (Key(m) == want) continue;
                Apply(m, want.Length == 0 ? new string[0] : want.Split(' '));
                EditorUtility.SetDirty(m);
                mended++;
            }
            if (mended > 0) AssetDatabase.SaveAssets();
            if (log) Debug.Log("Patchwork: " + KeeperCount() + " shader keepers in the build" + (mended > 0 ? " (" + mended + " mended)." : "."));
            return mended;
        }

        // ------------------------------------------------------------------ The keepers

        static int Keep(List<Material> mats, bool quiet)
        {
            var have = new HashSet<string>();
            foreach (var path in AssetDatabase.FindAssets("t:Material", new[] { ResourcesFolder }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m != null && m.shader != null && m.shader.name == LitName) have.Add(Key(m));
            }
            int made = 0;
            foreach (var src in mats)
            {
                string key = Key(src);
                if (have.Contains(key)) continue;
                have.Add(key);
                if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(ResourcesFolder, "ShaderKeep");
                var keep = new Material(src);
                // (Textures made while the game runs can't be saved into a material asset.)
                var sh = keep.shader;
                for (int i = 0; i < sh.GetPropertyCount(); i++)
                {
                    if (sh.GetPropertyType(i) != UnityEngine.Rendering.ShaderPropertyType.Texture) continue;
                    string prop = sh.GetPropertyName(i);
                    var t = keep.GetTexture(prop);
                    if (t != null && !AssetDatabase.Contains(t)) keep.SetTexture(prop, null);
                }
                Apply(keep, src.shaderKeywords);
                keep.name = "PW_Keep_" + FileKey(key);
                string path = Folder + "/" + keep.name + ".mat";
                if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) continue;
                AssetDatabase.CreateAsset(keep, path);
                made++;
            }
            if (made > 0)
            {
                AssetDatabase.SaveAssets();
                Verify(false);
            }
            return made;
        }

        // Sets a keeper's settings so URP agrees with its keywords, then the keywords themselves.
        static void Apply(Material m, IEnumerable<string> keywords)
        {
            var want = new HashSet<string>(keywords.Where(k => !string.IsNullOrEmpty(k)));
            bool normal = want.Contains("_NORMALMAP"), glow = want.Contains("_EMISSION");
            bool seeThrough = want.Contains("_SURFACE_TYPE_TRANSPARENT"), premultiply = want.Contains("_ALPHAPREMULTIPLY_ON");
            if (normal) m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(NormalPath));
            if (glow)
            {
                if (m.GetColor("_EmissionColor").maxColorComponent <= 0.001f) m.SetColor("_EmissionColor", Color.white);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            if (seeThrough)
            {
                m.SetFloat("_Surface", 1f);
                if (m.HasProperty("_BlendModePreserveSpecular")) m.SetFloat("_BlendModePreserveSpecular", premultiply ? 1f : 0f);
                m.SetOverrideTag("RenderType", "Transparent");
                if (m.renderQueue < 2501) m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            else if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 0f);
            if (m.HasProperty("_EnvironmentReflections")) m.SetFloat("_EnvironmentReflections", want.Contains("_ENVIRONMENTREFLECTIONS_OFF") ? 0f : 1f);
            if (m.HasProperty("_SpecularHighlights")) m.SetFloat("_SpecularHighlights", want.Contains("_SPECULARHIGHLIGHTS_OFF") ? 0f : 1f);
            if (m.HasProperty("_AlphaClip")) m.SetFloat("_AlphaClip", want.Contains("_ALPHATEST_ON") ? 1f : 0f);
            if (m.HasProperty("_ReceiveShadows")) m.SetFloat("_ReceiveShadows", want.Contains("_RECEIVE_SHADOWS_OFF") ? 0f : 1f);
            m.shaderKeywords = want.OrderBy(k => k).ToArray();
        }

        static void Turn(Material m, string keyword, string prop, bool on)
        {
            if (m.HasProperty(prop)) m.SetFloat(prop, on ? 0f : 1f);
            if (on) m.EnableKeyword(keyword); else m.DisableKeyword(keyword);
        }

        static string Key(Material m)
        {
            return string.Join(" ", (m.shaderKeywords ?? new string[0]).Where(k => !string.IsNullOrEmpty(k)).OrderBy(k => k));
        }

        static string FileKey(string key)
        {
            if (key.Length == 0) return "Plain";
            return string.Join("-", key.Split(' ').Select(k => k.Trim('_')
                .Replace("SURFACE_TYPE_TRANSPARENT", "SeeThrough").Replace("ENVIRONMENTREFLECTIONS_OFF", "NoReflect")
                .Replace("SPECULARHIGHLIGHTS_OFF", "NoShine").Replace("ALPHAPREMULTIPLY_ON", "Premul").Replace("NORMALMAP", "Bumpy")
                .Replace("EMISSION", "Glow").Replace("ALPHATEST_ON", "Cutout")));
        }

        // The keywords a keeper should have, read back from its file name.
        static string WantedFrom(string path)
        {
            string name = System.IO.Path.GetFileNameWithoutExtension(path);
            if (!path.StartsWith(Folder + "/")) return null;   // (the older hand-made keepers look after themselves)
            string body = name.Substring("PW_Keep_".Length);
            if (body == "Plain") return "";
            var map = new Dictionary<string, string>
            {
                { "SeeThrough", "_SURFACE_TYPE_TRANSPARENT" }, { "NoReflect", "_ENVIRONMENTREFLECTIONS_OFF" },
                { "NoShine", "_SPECULARHIGHLIGHTS_OFF" }, { "Premul", "_ALPHAPREMULTIPLY_ON" }, { "Bumpy", "_NORMALMAP" },
                { "Glow", "_EMISSION" }, { "Cutout", "_ALPHATEST_ON" },
            };
            var keys = body.Split('-').Select(p => map.ContainsKey(p) ? map[p] : "_" + p).OrderBy(k => k);
            return string.Join(" ", keys);
        }

        static IEnumerable<string> KeeperPaths()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) return new string[0];
            return AssetDatabase.FindAssets("t:Material", new[] { Folder }).Select(AssetDatabase.GUIDToAssetPath);
        }

        static int KeeperCount() { return KeeperPaths().Count(); }
    }
}
