using System.Collections.Generic;
using UnityEngine;

namespace Patchwork
{
    // A toy who lives in Toybox Town: tin soldiers, rag dolls, a teddy-bear mayor, a nutcracker,
    // a jack-in-the-box... Each one is built from felt, yarn, tin and wood, sways and watches Patch
    // go by, can carry an instrument, and talks in its own little voice.
    public class ToyNpc : Npc
    {
        public enum Kind { Teddy, RagDoll, TinSoldier, Nutcracker, JackInBox, Bunny, Bird, Pirate }
        public enum Instrument { None, Lute, Trumpet, Pipe, Drum }
        // Medieval dress for Toybox Town, put on over the toy (see Dress).
        public enum Costume { None, Burgher, Lady, Maiden, Commoner, Knight, Herald, Minstrel, Monk }

        public string Name = "Toy";
        public Color Tag = new Color(0.45f, 0.35f, 0.6f);
        public float VoicePitch = 1f;
        public System.Func<string[]> Lines;
        public System.Action TalkEnded;
        public bool Playing;            // performing (bobs to the beat, plays the instrument)
        public bool LookAtPatch = true;
        // While something's happening (a wedding, say), everyone not busy playing turns to
        // watch it instead of staring at Patch.
        public static Vector3? Focus;
        // Something new to say about the story: a gold "!" bobs over their head till they've said it.
        public System.Func<bool> HasNews;
        // A remark when Patch comes by (shown in a little speech bubble; see PatchworkHUD).
        public System.Func<string> Bark;
        public string BarkText { get; private set; }
        public float BarkTime { get; private set; }
        public static readonly List<ToyNpc> Barking = new List<ToyNpc>();
        Transform news;
        float newsCheck, fidget = -1f, lookAway, lookAwayTime;

        float height = 1.6f;
        Transform body, head, instrumentRoot, arm;
        readonly List<Renderer> fixedParts = new List<Renderer>();   // only shown once the instrument is mended
        readonly List<Renderer> tarnishParts = new List<Renderer>();
        Material shiny, tarnished;
        AudioSource voice;
        float t;
        float baseYaw, yaw;
        float talkPulse;
        float greetCooldown;
        Instrument instrument;
        // Noticing Patch: a hop and a little emote when he comes near, and copying his jumps.
        float hopY, hopVel, noticeCooldown, copyDelay;
        bool wasNear;

        // Everybody out and about just now (Knocks looks for who's been bopped).
        public static readonly List<ToyNpc> All = new List<ToyNpc>();
        void OnEnable() { All.Add(this); }
        // Being bopped: the wobble left in them, a spin for a gust, and how long till the next.
        float reel, twirl, knockCooldown;

        // Patch has just walloped them. They're toys, so it doesn't hurt: they leap, reel about,
        // and have something to say. False if they're busy (talking, or still reeling).
        public bool Knocked(Vector3 from, FormType form)
        {
            if (Talking || knockCooldown > 0f) return false;
            knockCooldown = 1.1f;
            reel = 1f;
            hopVel = 5f;
            hopY = Mathf.Max(hopY, 0.01f);
            Vector3 at = transform.position + Vector3.up * height * 0.6f;
            string[] says;
            if (form == FormType.Water)
            {
                says = Soaked;
                FxBurst.Spawn(FxBurst.Kind.Drips, transform.position + Vector3.up * height * 0.4f, new Color(0.75f, 0.9f, 1f));
            }
            else if (form == FormType.Wind)
            {
                says = Blown;
                twirl = 1f;
                FxBurst.Spawn(FxBurst.Kind.Puff, at, Color.white, transform.position - from);
            }
            else
            {
                says = Bopped;
                FxBurst.Spawn(FxBurst.Kind.Pompoms, at, new Color(1f, 0.85f, 0.5f));
            }
            Sfx.PlayNear(SfxId.Boing, at, 0.3f, 14f);
            Blip();
            if (BarkTime > 0f || Random.value < 0.35f) Emote.Show(HeadPosition + Vector3.up * 0.4f, Emote.Kind.Surprise);
            else
            {
                BarkText = says[Random.Range(0, says.Length)];
                BarkTime = 1.8f;
                if (!Barking.Contains(this)) Barking.Add(this);
            }
            return true;
        }

        static readonly string[] Bopped = { "Oof!", "Oi!", "Mind my stuffing!", "That tickles!", "Steady on!" };
        static readonly string[] Soaked = { "I'm soaked!", "Brrr!", "It's bath day already?", "Splish yourself!" };
        static readonly string[] Blown = { "Wheee!", "My hat!", "Ooh, breezy!", "Hold on to something!" };

        public override string DisplayNameText { get { return Name; } }
        public override Color NameColor { get { return Tag; } }
        public override Vector3 HeadPosition { get { return transform.position + Vector3.up * (height + 0.2f); } }

        public static ToyNpc Create(LevelKit kit, Vector3 feet, float faceYaw, Kind kind, string name, Color main, Color accent, Instrument inst = Instrument.None)
        {
            var go = new GameObject("Toy_" + name);
            go.transform.SetParent(kit.Root, false);
            go.transform.position = feet;
            go.transform.rotation = Quaternion.Euler(0f, faceYaw, 0f);
            var npc = go.AddComponent<ToyNpc>();
            npc.Name = name;
            npc.baseYaw = faceYaw;
            npc.yaw = faceYaw;
            npc.instrument = inst;
            npc.t = Random.value * 10f;
            npc.Build(kind, main, accent);
            npc.BuildInstrument(inst);
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, npc.height * 0.5f, 0f);
            col.radius = 0.45f;
            col.height = npc.height;
            npc.voice = go.AddComponent<AudioSource>();
            npc.voice.playOnAwake = false;
            npc.voice.spatialBlend = 0.8f;
            npc.voice.rolloffMode = AudioRolloffMode.Linear;
            npc.voice.minDistance = 3f;
            npc.voice.maxDistance = 22f;
            npc.voice.dopplerLevel = 0f;
            return npc;
        }

        static Transform Part(PrimitiveType type, Transform parent, Vector3 p, Vector3 s, Material m, Vector3 e = default(Vector3))
        {
            var go = GameObject.CreatePrimitive(type);
            Object.Destroy(go.GetComponent<Collider>());
            go.layer = 2;
            var tr = go.transform;
            tr.SetParent(parent, false);
            tr.localPosition = p;
            tr.localRotation = Quaternion.Euler(e);
            tr.localScale = s;
            go.GetComponent<Renderer>().sharedMaterial = m;
            return tr;
        }

        void Eyes(Transform h, float r, float y, float z, bool buttons)
        {
            var dark = PatchworkAssets.Plain(new Color(0.1f, 0.08f, 0.1f), 0.8f);
            if (buttons)
            {
                var b = PatchworkAssets.Felt(new Color(0.15f, 0.12f, 0.15f));
                Part(PrimitiveType.Cylinder, h, new Vector3(-r, y, z), new Vector3(0.12f, 0.02f, 0.12f), b, new Vector3(80f, 0f, 0f));
                Part(PrimitiveType.Cylinder, h, new Vector3(r, y, z), new Vector3(0.12f, 0.02f, 0.12f), b, new Vector3(80f, 0f, 0f));
            }
            else
            {
                Part(PrimitiveType.Sphere, h, new Vector3(-r, y, z), Vector3.one * 0.09f, dark);
                Part(PrimitiveType.Sphere, h, new Vector3(r, y, z), Vector3.one * 0.09f, dark);
            }
        }

        // The bits of each toy's own hat, so a costume can swap it for another.
        readonly List<Transform> hat = new List<Transform>();
        Kind builtKind;
        Transform Hat(Transform t) { hat.Add(t); return t; }

        void Build(Kind kind, Color main, Color accent)
        {
            builtKind = kind;
            body = new GameObject("Body").transform;
            body.SetParent(transform, false);
            head = new GameObject("Head").transform;
            var felt = PatchworkAssets.Felt(main);
            var acc = PatchworkAssets.Felt(accent);
            var cream = PatchworkAssets.Felt(new Color(0.97f, 0.93f, 0.85f));
            var gold = PatchworkAssets.Plain(LevelKit.Palette.Gold, 0.75f);
            var black = PatchworkAssets.Felt(new Color(0.15f, 0.12f, 0.16f));
            var cheek = PatchworkAssets.Felt(new Color(1f, 0.6f, 0.62f));

            switch (kind)
            {
                case Kind.Teddy:
                {
                    // A round teddy bear in a frock coat and top hat (the Mayor).
                    var fur = PatchworkAssets.Knit(main);
                    height = 1.9f;
                    Part(PrimitiveType.Capsule, body, new Vector3(-0.22f, 0.3f, 0f), new Vector3(0.32f, 0.3f, 0.32f), fur);
                    Part(PrimitiveType.Capsule, body, new Vector3(0.22f, 0.3f, 0f), new Vector3(0.32f, 0.3f, 0.32f), fur);
                    Part(PrimitiveType.Sphere, body, new Vector3(0f, 0.85f, 0f), new Vector3(0.95f, 0.9f, 0.85f), fur);
                    Part(PrimitiveType.Cylinder, body, new Vector3(0f, 0.85f, -0.04f), new Vector3(1f, 0.38f, 0.86f), acc);       // coat
                    Part(PrimitiveType.Cube, body, new Vector3(0f, 0.95f, 0.4f), new Vector3(0.3f, 0.5f, 0.06f), cream);          // shirt front
                    Part(PrimitiveType.Cube, body, new Vector3(0f, 1.18f, 0.43f), new Vector3(0.28f, 0.1f, 0.04f), PatchworkAssets.Felt(new Color(0.8f, 0.2f, 0.25f)), new Vector3(0f, 0f, 0f)); // bow tie
                    for (int i = 0; i < 3; i++) Part(PrimitiveType.Sphere, body, new Vector3(0.12f, 0.95f - i * 0.15f, 0.44f), Vector3.one * 0.06f, gold);
                    Part(PrimitiveType.Cylinder, body, new Vector3(0.25f, 0.8f, 0.42f), new Vector3(0.02f, 0.18f, 0.02f), gold, new Vector3(0f, 0f, 50f));   // watch chain
                    head.SetParent(body, false);
                    head.localPosition = new Vector3(0f, 1.5f, 0f);
                    Part(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.75f, 0.68f, 0.68f), fur);
                    Part(PrimitiveType.Sphere, head, new Vector3(-0.3f, 0.3f, 0f), new Vector3(0.26f, 0.26f, 0.12f), fur);
                    Part(PrimitiveType.Sphere, head, new Vector3(0.3f, 0.3f, 0f), new Vector3(0.26f, 0.26f, 0.12f), fur);
                    Part(PrimitiveType.Sphere, head, new Vector3(0f, -0.1f, 0.3f), new Vector3(0.32f, 0.24f, 0.2f), cream);
                    Part(PrimitiveType.Sphere, head, new Vector3(0f, -0.04f, 0.4f), new Vector3(0.12f, 0.08f, 0.08f), black);
                    Eyes(head, 0.14f, 0.08f, 0.3f, true);
                    // Monocle.
                    Part(PrimitiveType.Cylinder, head, new Vector3(0.14f, 0.08f, 0.34f), new Vector3(0.17f, 0.01f, 0.17f), gold, new Vector3(80f, 0f, 0f));
                    // Top hat.
                    Hat(Part(PrimitiveType.Cylinder, head, new Vector3(0f, 0.36f, 0f), new Vector3(0.7f, 0.025f, 0.7f), black));
                    Hat(Part(PrimitiveType.Cylinder, head, new Vector3(0f, 0.6f, 0f), new Vector3(0.44f, 0.24f, 0.44f), black));
                    Hat(Part(PrimitiveType.Cylinder, head, new Vector3(0f, 0.43f, 0f), new Vector3(0.45f, 0.05f, 0.45f), PatchworkAssets.Felt(new Color(0.7f, 0.2f, 0.3f))));
                    arm = Part(PrimitiveType.Capsule, body, new Vector3(0.52f, 0.95f, 0.05f), new Vector3(0.24f, 0.3f, 0.24f), acc, new Vector3(0f, 0f, 25f));
                    Part(PrimitiveType.Capsule, body, new Vector3(-0.52f, 0.95f, 0.05f), new Vector3(0.24f, 0.3f, 0.24f), acc, new Vector3(0f, 0f, -25f));
                    break;
                }
                case Kind.RagDoll:
                {
                    // A rag doll with yarn hair, button eyes and a long dress.
                    height = 1.7f;
                    Part(PrimitiveType.Cylinder, body, new Vector3(0f, 0.45f, 0f), new Vector3(0.9f, 0.45f, 0.9f), PatchworkAssets.Damask(main));       // skirt
                    Part(PrimitiveType.Sphere, body, new Vector3(0f, 0.92f, 0f), new Vector3(0.55f, 0.55f, 0.45f), felt);
                    Part(PrimitiveType.Cylinder, body, new Vector3(0f, 0.12f, 0f), new Vector3(0.95f, 0.06f, 0.95f), acc);
                    head.SetParent(body, false);
                    head.localPosition = new Vector3(0f, 1.38f, 0f);
                    Part(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.6f, 0.62f, 0.56f), cream);
                    Eyes(head, 0.12f, 0.05f, 0.27f, true);
                    Part(PrimitiveType.Sphere, head, new Vector3(-0.2f, -0.08f, 0.22f), Vector3.one * 0.1f, cheek);
                    Part(PrimitiveType.Sphere, head, new Vector3(0.2f, -0.08f, 0.22f), Vector3.one * 0.1f, cheek);
                    Part(PrimitiveType.Cube, head, new Vector3(0f, -0.14f, 0.28f), new Vector3(0.14f, 0.025f, 0.02f), PatchworkAssets.Felt(new Color(0.8f, 0.25f, 0.3f)));
                    var hair = PatchworkAssets.Yarn(accent);
                    for (int i = 0; i < 9; i++)
                    {
                        float a = Mathf.Lerp(-150f, 150f, i / 8f);
                        var strand = Part(PrimitiveType.Capsule, head, Quaternion.Euler(0f, a, 0f) * new Vector3(0f, -0.05f, -0.28f), new Vector3(0.1f, 0.3f, 0.1f), hair);
                        strand.localRotation = Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(-12f, 0f, 0f);
                    }
                    Part(PrimitiveType.Sphere, head, new Vector3(0f, 0.2f, -0.02f), new Vector3(0.62f, 0.32f, 0.58f), hair);
                    arm = Part(PrimitiveType.Capsule, body, new Vector3(0.36f, 0.9f, 0.05f), new Vector3(0.14f, 0.26f, 0.14f), felt, new Vector3(0f, 0f, 20f));
                    Part(PrimitiveType.Capsule, body, new Vector3(-0.36f, 0.9f, 0.05f), new Vector3(0.14f, 0.26f, 0.14f), felt, new Vector3(0f, 0f, -20f));
                    break;
                }
                case Kind.TinSoldier:
                case Kind.Nutcracker:
                {
                    // Tall and upright: red coat, gold buttons, white cross belts, black boots and
                    // a tall busby (a tin soldier) or a crowned helmet and a big jaw (a nutcracker).
                    bool nut = kind == Kind.Nutcracker;
                    height = nut ? 2f : 1.9f;
                    var tin = PatchworkAssets.Plain(main, 0.6f);
                    Part(PrimitiveType.Cylinder, body, new Vector3(-0.15f, 0.32f, 0f), new Vector3(0.24f, 0.32f, 0.24f), PatchworkAssets.Plain(new Color(0.2f, 0.25f, 0.45f), 0.5f));
                    Part(PrimitiveType.Cylinder, body, new Vector3(0.15f, 0.32f, 0f), new Vector3(0.24f, 0.32f, 0.24f), PatchworkAssets.Plain(new Color(0.2f, 0.25f, 0.45f), 0.5f));
                    Part(PrimitiveType.Cylinder, body, new Vector3(-0.15f, 0.08f, 0.04f), new Vector3(0.27f, 0.08f, 0.32f), PatchworkAssets.Plain(new Color(0.1f, 0.08f, 0.1f), 0.8f));
                    Part(PrimitiveType.Cylinder, body, new Vector3(0.15f, 0.08f, 0.04f), new Vector3(0.27f, 0.08f, 0.32f), PatchworkAssets.Plain(new Color(0.1f, 0.08f, 0.1f), 0.8f));
                    Part(PrimitiveType.Cylinder, body, new Vector3(0f, 0.95f, 0f), new Vector3(0.6f, 0.32f, 0.5f), tin);
                    var belt = PatchworkAssets.Plain(new Color(0.96f, 0.95f, 0.92f), 0.4f);
                    Part(PrimitiveType.Cube, body, new Vector3(0f, 0.95f, 0.25f), new Vector3(0.08f, 0.62f, 0.03f), belt, new Vector3(0f, 0f, 32f));
                    Part(PrimitiveType.Cube, body, new Vector3(0f, 0.95f, 0.25f), new Vector3(0.08f, 0.62f, 0.03f), belt, new Vector3(0f, 0f, -32f));
                    for (int i = 0; i < 3; i++) Part(PrimitiveType.Sphere, body, new Vector3(0f, 1.15f - i * 0.17f, 0.26f), Vector3.one * 0.05f, gold);
                    Part(PrimitiveType.Cylinder, body, new Vector3(0f, 0.65f, 0f), new Vector3(0.62f, 0.05f, 0.52f), PatchworkAssets.Plain(new Color(0.1f, 0.08f, 0.1f), 0.8f));
                    head.SetParent(body, false);
                    head.localPosition = new Vector3(0f, 1.42f, 0f);
                    var face = PatchworkAssets.Plain(new Color(0.98f, 0.85f, 0.75f), 0.55f);
                    Part(PrimitiveType.Cylinder, head, Vector3.zero, new Vector3(0.42f, 0.2f, 0.42f), face);
                    Eyes(head, 0.09f, 0.06f, 0.2f, false);
                    Part(PrimitiveType.Sphere, head, new Vector3(-0.14f, -0.06f, 0.18f), Vector3.one * 0.08f, cheek);
                    Part(PrimitiveType.Sphere, head, new Vector3(0.14f, -0.06f, 0.18f), Vector3.one * 0.08f, cheek);
                    if (nut)
                    {
                        Part(PrimitiveType.Cube, head, new Vector3(0f, -0.2f, 0.12f), new Vector3(0.36f, 0.12f, 0.24f), PatchworkAssets.Wood(new Color(0.95f, 0.9f, 0.85f)));   // jaw / beard
                        Hat(Part(PrimitiveType.Cylinder, head, new Vector3(0f, 0.3f, 0f), new Vector3(0.46f, 0.16f, 0.46f), tin));
                        for (int i = 0; i < 5; i++)
                        {
                            float a = i / 5f * Mathf.PI * 2f;
                            Hat(Part(PrimitiveType.Cube, head, new Vector3(Mathf.Sin(a) * 0.2f, 0.5f, Mathf.Cos(a) * 0.2f), new Vector3(0.08f, 0.14f, 0.08f), gold));
                        }
                    }
                    else
                    {
                        Hat(Part(PrimitiveType.Cylinder, head, new Vector3(0f, 0.42f, 0f), new Vector3(0.44f, 0.3f, 0.44f), PatchworkAssets.Knit(new Color(0.12f, 0.1f, 0.12f))));
                        Hat(Part(PrimitiveType.Cube, head, new Vector3(0f, 0.36f, 0.2f), new Vector3(0.06f, 0.4f, 0.04f), gold));
                        Hat(Part(PrimitiveType.Sphere, head, new Vector3(0.18f, 0.6f, 0.06f), new Vector3(0.1f, 0.18f, 0.1f), PatchworkAssets.Felt(new Color(0.95f, 0.95f, 0.95f))));
                    }
                    arm = Part(PrimitiveType.Capsule, body, new Vector3(0.36f, 0.95f, 0.06f), new Vector3(0.16f, 0.28f, 0.16f), tin, new Vector3(0f, 0f, 12f));
                    Part(PrimitiveType.Capsule, body, new Vector3(-0.36f, 0.95f, 0.06f), new Vector3(0.16f, 0.28f, 0.16f), tin, new Vector3(0f, 0f, -12f));
                    break;
                }
                case Kind.Pirate:
                {
                    // A stout rag-doll pirate: striped jersey under a long coat, one boot and one
                    // peg leg, a hook, an eyepatch, a beard with buttons sewn into it and a big
                    // black hat.
                    height = 1.95f;
                    var wood = PatchworkAssets.Wood(new Color(0.6f, 0.42f, 0.28f));
                    var skin = PatchworkAssets.Felt(new Color(0.96f, 0.8f, 0.68f));
                    Part(PrimitiveType.Cylinder, body, new Vector3(-0.17f, 0.3f, 0f), new Vector3(0.11f, 0.3f, 0.11f), wood);
                    Part(PrimitiveType.Cylinder, body, new Vector3(0.17f, 0.34f, 0f), new Vector3(0.25f, 0.3f, 0.25f), black);
                    Part(PrimitiveType.Cylinder, body, new Vector3(0.17f, 0.08f, 0.05f), new Vector3(0.29f, 0.08f, 0.36f), black);
                    Part(PrimitiveType.Sphere, body, new Vector3(0f, 0.92f, 0f), new Vector3(0.95f, 0.86f, 0.8f), cream);
                    for (int i = -1; i <= 1; i++)
                    {
                        float girth = Mathf.Sqrt(1f - (i * 0.18f / 0.43f) * (i * 0.18f / 0.43f));
                        Part(PrimitiveType.Cylinder, body, new Vector3(0f, 0.92f + i * 0.18f, 0f), new Vector3(0.965f * girth, 0.035f, 0.815f * girth), acc);
                    }
                    Part(PrimitiveType.Cylinder, body, new Vector3(0f, 0.92f, -0.09f), new Vector3(1.02f, 0.36f, 0.82f), felt);       // coat
                    Part(PrimitiveType.Cylinder, body, new Vector3(0f, 0.62f, -0.02f), new Vector3(1.0f, 0.04f, 0.86f), black);        // belt
                    Part(PrimitiveType.Cube, body, new Vector3(0f, 0.62f, 0.41f), new Vector3(0.18f, 0.13f, 0.04f), gold);
                    head.SetParent(body, false);
                    head.localPosition = new Vector3(0f, 1.52f, 0f);
                    Part(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.7f, 0.64f, 0.64f), skin);
                    Part(PrimitiveType.Sphere, head, new Vector3(0f, -0.2f, 0.12f), new Vector3(0.64f, 0.44f, 0.48f), black);          // beard
                    for (int i = -1; i <= 1; i++)
                        Part(PrimitiveType.Cylinder, head, new Vector3(i * 0.17f, -0.27f + Mathf.Abs(i) * 0.05f, 0.34f - Mathf.Abs(i) * 0.03f), new Vector3(0.12f, 0.014f, 0.12f), i == 0 ? gold : acc, new Vector3(80f, i * 20f, 0f));
                    Part(PrimitiveType.Sphere, head, new Vector3(0f, -0.02f, 0.33f), new Vector3(0.15f, 0.11f, 0.11f), cheek);         // nose
                    Part(PrimitiveType.Sphere, head, new Vector3(-0.13f, 0.08f, 0.29f), Vector3.one * 0.09f, black);
                    Part(PrimitiveType.Cylinder, head, new Vector3(0.13f, 0.08f, 0.3f), new Vector3(0.17f, 0.012f, 0.17f), black, new Vector3(80f, 0f, 0f));   // eyepatch
                    Part(PrimitiveType.Cube, head, new Vector3(0f, 0.15f, 0.27f), new Vector3(0.6f, 0.03f, 0.02f), black, new Vector3(0f, 0f, -12f));
                    Part(PrimitiveType.Sphere, head, new Vector3(0f, 0.34f, 0f), new Vector3(1.02f, 0.3f, 0.44f), black);              // hat
                    Part(PrimitiveType.Sphere, head, new Vector3(0f, 0.45f, 0f), new Vector3(0.6f, 0.38f, 0.38f), black);
                    Part(PrimitiveType.Cylinder, head, new Vector3(0f, 0.43f, 0.19f), new Vector3(0.16f, 0.012f, 0.16f), cream, new Vector3(80f, 0f, 0f));
                    arm = Part(PrimitiveType.Capsule, body, new Vector3(0.52f, 0.95f, 0.05f), new Vector3(0.2f, 0.28f, 0.2f), felt, new Vector3(0f, 0f, 25f));
                    Part(PrimitiveType.Capsule, body, new Vector3(-0.52f, 0.95f, 0.05f), new Vector3(0.2f, 0.28f, 0.2f), felt, new Vector3(0f, 0f, -25f));
                    Part(PrimitiveType.Sphere, body, new Vector3(-0.64f, 0.7f, 0.08f), new Vector3(0.12f, 0.16f, 0.12f), gold);       // hook
                    break;
                }
                case Kind.JackInBox:
                {
                    // A painted box with a jester on a spring popping out of it.
                    height = 1.8f;
                    var box = PatchworkAssets.Planks(main);
                    Part(PrimitiveType.Cube, body, new Vector3(0f, 0.4f, 0f), new Vector3(0.8f, 0.8f, 0.8f), box);
                    for (int i = 0; i < 4; i++)
                        Part(PrimitiveType.Cube, body, Quaternion.Euler(0f, i * 90f, 0f) * new Vector3(0f, 0.4f, 0.41f), new Vector3(0.4f, 0.4f, 0.02f), acc, new Vector3(0f, i * 90f, 45f));
                    var spring = PatchworkAssets.Plain(new Color(0.75f, 0.76f, 0.8f), 0.85f);
                    for (int i = 0; i < 5; i++) Part(PrimitiveType.Cylinder, body, new Vector3(0f, 0.85f + i * 0.08f, 0f), new Vector3(0.3f, 0.015f, 0.3f), spring);
                    head.SetParent(body, false);
                    head.localPosition = new Vector3(0f, 1.42f, 0f);
                    Part(PrimitiveType.Sphere, head, new Vector3(0f, -0.25f, 0f), new Vector3(0.5f, 0.3f, 0.4f), acc);   // collar
                    Part(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.48f, 0.5f, 0.46f), cream);
                    Eyes(head, 0.1f, 0.06f, 0.21f, false);
                    Part(PrimitiveType.Sphere, head, new Vector3(0f, -0.04f, 0.24f), Vector3.one * 0.12f, PatchworkAssets.Felt(new Color(0.9f, 0.2f, 0.25f)));
                    Part(PrimitiveType.Capsule, head, new Vector3(-0.15f, 0.32f, 0f), new Vector3(0.14f, 0.24f, 0.14f), felt, new Vector3(0f, 0f, 35f));
                    Part(PrimitiveType.Capsule, head, new Vector3(0.15f, 0.32f, 0f), new Vector3(0.14f, 0.24f, 0.14f), acc, new Vector3(0f, 0f, -35f));
                    Part(PrimitiveType.Sphere, head, new Vector3(-0.32f, 0.48f, 0f), Vector3.one * 0.1f, gold);
                    Part(PrimitiveType.Sphere, head, new Vector3(0.32f, 0.48f, 0f), Vector3.one * 0.1f, gold);
                    break;
                }
                case Kind.Bunny:
                {
                    height = 1.5f;
                    var plush = PatchworkAssets.Knit(main);
                    Part(PrimitiveType.Sphere, body, new Vector3(0f, 0.5f, 0f), new Vector3(0.75f, 0.8f, 0.7f), plush);
                    Part(PrimitiveType.Sphere, body, new Vector3(0f, 0.45f, 0.3f), new Vector3(0.45f, 0.5f, 0.2f), cream);
                    Part(PrimitiveType.Sphere, body, new Vector3(0f, 0.3f, -0.35f), Vector3.one * 0.22f, cream);
                    head.SetParent(body, false);
                    head.localPosition = new Vector3(0f, 1.05f, 0f);
                    Part(PrimitiveType.Sphere, head, Vector3.zero, new Vector3(0.6f, 0.55f, 0.55f), plush);
                    Part(PrimitiveType.Capsule, head, new Vector3(-0.14f, 0.45f, -0.05f), new Vector3(0.16f, 0.35f, 0.08f), plush, new Vector3(0f, 0f, 10f));
                    Part(PrimitiveType.Capsule, head, new Vector3(0.14f, 0.45f, -0.05f), new Vector3(0.16f, 0.35f, 0.08f), plush, new Vector3(0f, 0f, -14f));
                    Part(PrimitiveType.Capsule, head, new Vector3(-0.14f, 0.45f, -0.01f), new Vector3(0.08f, 0.28f, 0.04f), cheek, new Vector3(0f, 0f, 10f));
                    Part(PrimitiveType.Capsule, head, new Vector3(0.14f, 0.45f, -0.01f), new Vector3(0.08f, 0.28f, 0.04f), cheek, new Vector3(0f, 0f, -14f));
                    Eyes(head, 0.12f, 0.04f, 0.25f, true);
                    Part(PrimitiveType.Sphere, head, new Vector3(0f, -0.06f, 0.27f), Vector3.one * 0.07f, cheek);
                    arm = Part(PrimitiveType.Capsule, body, new Vector3(0.36f, 0.62f, 0.12f), new Vector3(0.16f, 0.2f, 0.16f), plush, new Vector3(0f, 0f, 30f));
                    Part(PrimitiveType.Capsule, body, new Vector3(-0.36f, 0.62f, 0.12f), new Vector3(0.16f, 0.2f, 0.16f), plush, new Vector3(0f, 0f, -30f));
                    break;
                }
                default:
                {
                    // A plump felt songbird with a little beret (the town's best piper).
                    height = 1.4f;
                    Part(PrimitiveType.Sphere, body, new Vector3(0f, 0.6f, 0f), new Vector3(0.85f, 0.95f, 0.8f), PatchworkAssets.Yarn(main));
                    Part(PrimitiveType.Sphere, body, new Vector3(0f, 0.55f, 0.25f), new Vector3(0.5f, 0.6f, 0.3f), cream);
                    Part(PrimitiveType.Capsule, body, new Vector3(-0.42f, 0.65f, -0.05f), new Vector3(0.12f, 0.35f, 0.3f), acc, new Vector3(0f, 0f, 15f));
                    Part(PrimitiveType.Capsule, body, new Vector3(0.42f, 0.65f, -0.05f), new Vector3(0.12f, 0.35f, 0.3f), acc, new Vector3(0f, 0f, -15f));
                    Part(PrimitiveType.Cube, body, new Vector3(0f, 0.45f, -0.42f), new Vector3(0.35f, 0.08f, 0.3f), acc, new Vector3(-30f, 0f, 0f));
                    Part(PrimitiveType.Capsule, body, new Vector3(-0.15f, 0.08f, 0.05f), new Vector3(0.07f, 0.1f, 0.07f), PatchworkAssets.Felt(new Color(1f, 0.7f, 0.25f)));
                    Part(PrimitiveType.Capsule, body, new Vector3(0.15f, 0.08f, 0.05f), new Vector3(0.07f, 0.1f, 0.07f), PatchworkAssets.Felt(new Color(1f, 0.7f, 0.25f)));
                    head.SetParent(body, false);
                    head.localPosition = new Vector3(0f, 1.12f, 0.05f);
                    Part(PrimitiveType.Sphere, head, Vector3.zero, Vector3.one * 0.5f, PatchworkAssets.Yarn(main));
                    Part(PrimitiveType.Cube, head, new Vector3(0f, -0.04f, 0.27f), new Vector3(0.1f, 0.1f, 0.16f), PatchworkAssets.Felt(new Color(1f, 0.7f, 0.25f)), new Vector3(0f, 0f, 45f));
                    Eyes(head, 0.11f, 0.06f, 0.2f, false);
                    Hat(Part(PrimitiveType.Cylinder, head, new Vector3(0.03f, 0.24f, -0.02f), new Vector3(0.5f, 0.06f, 0.5f), PatchworkAssets.Felt(accent), new Vector3(-8f, 0f, 10f)));
                    Hat(Part(PrimitiveType.Sphere, head, new Vector3(0.05f, 0.3f, -0.02f), Vector3.one * 0.08f, PatchworkAssets.Felt(accent)));
                    break;
                }
            }
        }

        // ------------------------------------------------------------------ Costumes

        // Dress the toy for a medieval town, in `tint` (and gold, cream and brown). Takes off its
        // own hat where the costume brings another. Does nothing for a costume that doesn't fit
        // its shape (a bunny's ears won't go under a hat).
        public void Dress(Costume c, Color tint)
        {
            if (c == Costume.None || body == null || head == null) return;
            // Where its head and chest are, for this kind of toy: hat base height and radius,
            // chest height, how far forward the chest is, chest half-width and shoulder height.
            float hy, hr, cy, cz, cw, sy;
            switch (builtKind)
            {
                case Kind.Teddy: hy = 0.3f; hr = 0.32f; cy = 0.9f; cz = 0.42f; cw = 0.46f; sy = 1.22f; break;
                case Kind.RagDoll: hy = 0.28f; hr = 0.3f; cy = 0.9f; cz = 0.24f; cw = 0.3f; sy = 1.1f; break;
                case Kind.TinSoldier: case Kind.Nutcracker: hy = 0.19f; hr = 0.22f; cy = 0.92f; cz = 0.27f; cw = 0.32f; sy = 1.24f; break;
                case Kind.Bird: hy = 0.2f; hr = 0.25f; cy = 0.55f; cz = 0.37f; cw = 0.3f; sy = 0.95f; break;
                case Kind.Bunny: hy = -1f; hr = 0f; cy = 0.52f; cz = 0.34f; cw = 0.28f; sy = 0.86f; break;
                default: return;
            }
            bool hats = hy > 0f;
            var cloth = PatchworkAssets.Felt(tint);
            var dark = PatchworkAssets.Felt(Color.Lerp(tint, Color.black, 0.35f));
            var gold = PatchworkAssets.Plain(LevelKit.Palette.Gold, 0.75f);
            var cream = PatchworkAssets.Felt(new Color(0.97f, 0.93f, 0.85f));
            var brown = PatchworkAssets.Felt(new Color(0.48f, 0.36f, 0.28f));
            System.Action dropHat = () => { foreach (var t in hat) if (t != null) t.gameObject.SetActive(false); };
            switch (c)
            {
                case Costume.Burgher:
                {
                    // A velvet chaperon with a hanging tail, a fur-trimmed robe and a gold chain of office.
                    if (hats)
                    {
                        dropHat();
                        Part(PrimitiveType.Sphere, head, new Vector3(0f, hy + 0.04f, -0.02f), new Vector3(hr * 2.15f, hr * 0.7f, hr * 2.1f), dark);
                        Part(PrimitiveType.Sphere, head, new Vector3(0.04f, hy + hr * 0.5f, -0.04f), new Vector3(hr * 1.7f, hr * 1f, hr * 1.7f), cloth, new Vector3(0f, 0f, -12f));
                        Part(PrimitiveType.Capsule, head, new Vector3(-hr * 1.05f, hy - 0.12f, -0.06f), new Vector3(0.13f, 0.28f, 0.1f), cloth, new Vector3(0f, 0f, -12f));
                    }
                    Part(PrimitiveType.Cylinder, body, new Vector3(0f, cy - 0.1f, -0.1f), new Vector3(cw * 2.3f, 0.52f, cw * 1.9f), cloth);
                    var ermine = Part(PrimitiveType.Sphere, body, new Vector3(0f, sy, -0.02f), new Vector3(cw * 2.2f, 0.2f, cw * 1.7f), cream);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i / 6f * Mathf.PI * 2f;
                        Part(PrimitiveType.Sphere, ermine, new Vector3(Mathf.Sin(a) * 0.42f, 0.2f, Mathf.Cos(a) * 0.42f), new Vector3(0.05f, 0.25f, 0.06f), PatchworkAssets.Felt(new Color(0.12f, 0.1f, 0.12f)));
                    }
                    for (int i = 0; i < 9; i++)
                    {
                        float a = Mathf.Lerp(-1.1f, 1.1f, i / 8f);
                        Part(PrimitiveType.Sphere, body, new Vector3(Mathf.Sin(a) * cw * 0.8f, sy - 0.08f - (1f - Mathf.Cos(a)) * 0.55f, cz + 0.04f - (1f - Mathf.Cos(a)) * 0.12f), Vector3.one * 0.07f, gold);
                    }
                    Part(PrimitiveType.Cylinder, body, new Vector3(0f, sy - 0.32f, cz + 0.06f), new Vector3(0.16f, 0.02f, 0.16f), gold, new Vector3(90f, 0f, 0f));
                    break;
                }
                case Costume.Lady:
                {
                    // A tall pointed hennin with a floating veil, and a gold girdle.
                    if (hats)
                    {
                        dropHat();
                        var hen = new GameObject("Hennin").transform;
                        hen.SetParent(head, false);
                        hen.localPosition = new Vector3(0f, hy - 0.04f, -0.04f);
                        hen.localRotation = Quaternion.Euler(-24f, 0f, 0f);
                        for (int i = 0; i < 6; i++)
                        {
                            float k = i / 6f;
                            Part(PrimitiveType.Cylinder, hen, new Vector3(0f, 0.06f + i * 0.13f, 0f), new Vector3(Mathf.Lerp(0.32f, 0.05f, k), 0.07f, Mathf.Lerp(0.32f, 0.05f, k)), cloth);
                        }
                        Part(PrimitiveType.Cylinder, hen, new Vector3(0f, 0.03f, 0f), new Vector3(0.36f, 0.04f, 0.36f), gold);
                        var veil = Part(PrimitiveType.Cube, hen, new Vector3(0f, 0.1f, -0.2f), new Vector3(0.34f, 1.25f, 0.02f), PatchworkAssets.Bubble(new Color(1f, 0.96f, 0.98f, 0.55f)), new Vector3(28f, 0f, 0f));
                        var drift = veil.gameObject.AddComponent<Rocker>();
                        drift.Axis = Vector3.right;
                        drift.Amount = 5f;
                        drift.Speed = 0.8f;
                    }
                    Part(PrimitiveType.Cylinder, body, new Vector3(0f, cy - 0.2f, 0f), new Vector3(cw * 2.1f, 0.03f, cw * 1.85f), gold);
                    Part(PrimitiveType.Cube, body, new Vector3(0f, cy - 0.45f, cz + 0.22f), new Vector3(0.05f, 0.5f, 0.02f), gold);
                    break;
                }
                case Costume.Maiden:
                {
                    // A kerchief tied over the hair, and an apron.
                    if (hats)
                    {
                        dropHat();
                        Part(PrimitiveType.Sphere, head, new Vector3(0f, hy - 0.04f, -0.03f), new Vector3(hr * 2.15f, hr * 0.85f, hr * 2.1f), cloth);
                        Part(PrimitiveType.Sphere, head, new Vector3(0f, hy - 0.16f, -hr * 1.02f), new Vector3(0.12f, 0.1f, 0.1f), dark);
                    }
                    Part(PrimitiveType.Cube, body, new Vector3(0f, 0.52f, cz + 0.21f), new Vector3(0.42f, 0.55f, 0.02f), cream, new Vector3(-6f, 0f, 0f));
                    Part(PrimitiveType.Cylinder, body, new Vector3(0f, cy - 0.17f, 0f), new Vector3(cw * 2.1f, 0.025f, cw * 1.85f), cream);
                    break;
                }
                case Costume.Commoner:
                {
                    // A soft felt cap pulled on at an angle, and a rope belt.
                    if (hats)
                    {
                        dropHat();
                        Part(PrimitiveType.Sphere, head, new Vector3(0.03f, hy + 0.02f, -0.02f), new Vector3(hr * 1.9f, hr * 0.75f, hr * 1.9f), cloth, new Vector3(-8f, 0f, -14f));
                        Part(PrimitiveType.Capsule, head, new Vector3(0.1f, hy + hr * 0.42f, -0.06f), new Vector3(0.06f, 0.08f, 0.06f), dark, new Vector3(0f, 0f, -40f));
                    }
                    Part(PrimitiveType.Cylinder, body, new Vector3(0f, cy - 0.22f, 0f), new Vector3(cw * 2.15f, 0.025f, cw * 1.9f), brown);
                    break;
                }
                case Costume.Knight:
                case Costume.Herald:
                {
                    bool herald = c == Costume.Herald;
                    // A tabard over the coat, front and back: a knight's with a cross on it, a
                    // herald's quartered.
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float z = side > 0 ? cz + 0.01f : -cz - 0.01f;
                        if (herald)
                        {
                            for (int q = 0; q < 4; q++)
                                Part(PrimitiveType.Cube, body, new Vector3((q % 2 == 0 ? -1f : 1f) * cw * 0.35f, cy + (q < 2 ? 0.16f : -0.16f), z), new Vector3(cw * 0.7f, 0.32f, 0.02f), (q == 0 || q == 3) ? cloth : PatchworkAssets.Felt(LevelKit.Palette.Gold));
                        }
                        else
                        {
                            Part(PrimitiveType.Cube, body, new Vector3(0f, cy - 0.02f, z), new Vector3(cw * 1.4f, 0.68f, 0.02f), cloth);
                            Part(PrimitiveType.Cube, body, new Vector3(0f, cy, z + side * 0.008f), new Vector3(0.07f, 0.5f, 0.02f), cream);
                            Part(PrimitiveType.Cube, body, new Vector3(0f, cy + 0.08f, z + side * 0.008f), new Vector3(cw * 1.1f, 0.07f, 0.02f), cream);
                        }
                    }
                    Part(PrimitiveType.Cylinder, body, new Vector3(0f, cy - 0.3f, 0f), new Vector3(cw * 2.2f, 0.03f, cw * 1.95f), brown);
                    if (!hats) break;
                    dropHat();
                    if (herald) MinstrelCap(hy, hr, cloth, dark, gold);
                    else
                    {
                        // A kettle helm with a brim and a plume.
                        var steel = PatchworkAssets.Plain(new Color(0.78f, 0.8f, 0.86f), 0.85f);
                        Part(PrimitiveType.Sphere, head, new Vector3(0f, hy + 0.04f, 0f), new Vector3(hr * 2.3f, hr * 1.7f, hr * 2.3f), steel);
                        Part(PrimitiveType.Cylinder, head, new Vector3(0f, hy - 0.01f, 0f), new Vector3(hr * 3.3f, 0.02f, hr * 3.3f), steel);
                        Part(PrimitiveType.Cube, head, new Vector3(0f, hy - 0.06f, hr * 1.02f), new Vector3(0.04f, 0.16f, 0.03f), steel);
                        for (int i = 0; i < 3; i++)
                            Part(PrimitiveType.Sphere, head, new Vector3(0f, hy + hr * 0.95f + i * 0.07f, -0.04f - i * 0.08f), new Vector3(0.1f, 0.14f, 0.16f), cloth);
                    }
                    break;
                }
                case Costume.Minstrel:
                {
                    if (hats) { dropHat(); MinstrelCap(hy, hr, cloth, dark, gold); }
                    // A short cape over the shoulders.
                    Part(PrimitiveType.Sphere, body, new Vector3(0f, sy - 0.04f, -0.08f), new Vector3(cw * 2.3f, 0.26f, cw * 1.9f), dark);
                    break;
                }
                case Costume.Monk:
                {
                    // A brown habit with its hood up and a rope belt.
                    if (hats)
                    {
                        dropHat();
                        Part(PrimitiveType.Sphere, head, new Vector3(0f, 0.02f, -0.08f), new Vector3(hr * 2.6f, hr * 2.6f, hr * 2.3f), brown);
                        Part(PrimitiveType.Sphere, head, new Vector3(0f, -0.2f, -0.12f), new Vector3(hr * 2.8f, hr * 1f, hr * 2.4f), brown);
                    }
                    Part(PrimitiveType.Cylinder, body, new Vector3(0f, cy - 0.25f, 0f), new Vector3(cw * 2.5f, 0.6f, cw * 2.25f), brown);
                    Part(PrimitiveType.Cylinder, body, new Vector3(0f, cy - 0.15f, 0f), new Vector3(cw * 2.6f, 0.03f, cw * 2.35f), cream);
                    Part(PrimitiveType.Capsule, body, new Vector3(cw * 0.5f, cy - 0.45f, cz + 0.12f), new Vector3(0.04f, 0.2f, 0.04f), cream);
                    break;
                }
            }
        }

        // A floppy brimless cap worn at a tilt, with a long feather.
        void MinstrelCap(float hy, float hr, Material cloth, Material dark, Material gold)
        {
            Part(PrimitiveType.Sphere, head, new Vector3(0.04f, hy + 0.03f, -0.02f), new Vector3(hr * 2.3f, hr * 0.55f, hr * 2.2f), cloth, new Vector3(-6f, 0f, -16f));
            Part(PrimitiveType.Cylinder, head, new Vector3(0.02f, hy - 0.01f, 0f), new Vector3(hr * 2.05f, 0.03f, hr * 2.05f), dark, new Vector3(-6f, 0f, -16f));
            var feather = Part(PrimitiveType.Capsule, head, new Vector3(-hr * 0.6f, hy + 0.2f, -hr * 0.5f), new Vector3(0.06f, 0.26f, 0.02f), PatchworkAssets.Felt(new Color(0.98f, 0.92f, 0.6f)), new Vector3(-35f, 0f, 30f));
            Part(PrimitiveType.Sphere, head, new Vector3(-hr * 0.35f, hy + 0.05f, -hr * 0.2f), Vector3.one * 0.06f, gold);
            var sway = feather.gameObject.AddComponent<Rocker>();
            sway.Axis = Vector3.right;
            sway.Amount = 8f;
            sway.Speed = 1.3f;
        }

        void BuildInstrument(Instrument inst)
        {
            if (inst == Instrument.None) return;
            instrumentRoot = new GameObject("Instrument").transform;
            instrumentRoot.SetParent(body, false);
            var wood = PatchworkAssets.Wood(new Color(0.75f, 0.5f, 0.3f));
            shiny = PatchworkAssets.Plain(new Color(1f, 0.78f, 0.3f), 0.85f);
            tarnished = PatchworkAssets.Plain(new Color(0.42f, 0.4f, 0.38f), 0.2f);
            switch (inst)
            {
                case Instrument.Lute:
                {
                    instrumentRoot.localPosition = new Vector3(0.05f, height * 0.5f, 0.42f);
                    instrumentRoot.localRotation = Quaternion.Euler(0f, 0f, -35f);
                    Part(PrimitiveType.Sphere, instrumentRoot, Vector3.zero, new Vector3(0.5f, 0.6f, 0.22f), wood);
                    Part(PrimitiveType.Cylinder, instrumentRoot, new Vector3(0f, 0f, 0.1f), new Vector3(0.14f, 0.005f, 0.14f), PatchworkAssets.Plain(new Color(0.2f, 0.12f, 0.08f), 0.3f), new Vector3(90f, 0f, 0f));
                    Part(PrimitiveType.Cube, instrumentRoot, new Vector3(0f, 0.55f, 0.02f), new Vector3(0.1f, 0.6f, 0.06f), wood);
                    Part(PrimitiveType.Cube, instrumentRoot, new Vector3(0f, 0.9f, -0.04f), new Vector3(0.14f, 0.16f, 0.06f), wood, new Vector3(-30f, 0f, 0f));
                    // The strings (golden thread) only appear once the lute string is found.
                    for (int i = -1; i <= 1; i++)
                    {
                        var s = Part(PrimitiveType.Cylinder, instrumentRoot, new Vector3(i * 0.025f, 0.35f, 0.12f), new Vector3(0.008f, 0.5f, 0.008f), PatchworkAssets.Glow(LevelKit.Palette.Gold, 0.6f));
                        fixedParts.Add(s.GetComponent<Renderer>());
                    }
                    break;
                }
                case Instrument.Trumpet:
                {
                    instrumentRoot.localPosition = new Vector3(0.25f, height * 0.62f, 0.38f);
                    var tube = Part(PrimitiveType.Cylinder, instrumentRoot, Vector3.zero, new Vector3(0.06f, 0.3f, 0.06f), tarnished, new Vector3(80f, 0f, 0f));
                    var bell = Part(PrimitiveType.Cylinder, instrumentRoot, new Vector3(0f, -0.05f, 0.32f), new Vector3(0.24f, 0.05f, 0.24f), tarnished, new Vector3(80f, 0f, 0f));
                    var valves = Part(PrimitiveType.Cube, instrumentRoot, new Vector3(0f, 0.06f, -0.05f), new Vector3(0.08f, 0.12f, 0.16f), tarnished);
                    tarnishParts.Add(tube.GetComponent<Renderer>());
                    tarnishParts.Add(bell.GetComponent<Renderer>());
                    tarnishParts.Add(valves.GetComponent<Renderer>());
                    break;
                }
                case Instrument.Pipe:
                {
                    instrumentRoot.localPosition = new Vector3(0f, height * 0.7f, 0.42f);
                    instrumentRoot.localRotation = Quaternion.Euler(60f, 0f, 0f);
                    Part(PrimitiveType.Cylinder, instrumentRoot, Vector3.zero, new Vector3(0.07f, 0.28f, 0.07f), wood);
                    for (int i = 0; i < 4; i++) Part(PrimitiveType.Sphere, instrumentRoot, new Vector3(0f, -0.18f + i * 0.09f, 0.035f), Vector3.one * 0.025f, PatchworkAssets.Plain(new Color(0.15f, 0.1f, 0.08f), 0.3f));
                    break;
                }
                case Instrument.Drum:
                {
                    instrumentRoot.localPosition = new Vector3(0f, height * 0.38f, 0.5f);
                    Part(PrimitiveType.Cylinder, instrumentRoot, Vector3.zero, new Vector3(0.6f, 0.2f, 0.6f), PatchworkAssets.Felt(new Color(0.8f, 0.2f, 0.25f)));
                    Part(PrimitiveType.Cylinder, instrumentRoot, new Vector3(0f, 0.2f, 0f), new Vector3(0.62f, 0.01f, 0.62f), PatchworkAssets.Felt(new Color(0.97f, 0.95f, 0.88f)));
                    Part(PrimitiveType.Cylinder, instrumentRoot, new Vector3(0f, 0.12f, 0f), new Vector3(0.63f, 0.02f, 0.63f), shiny);
                    Part(PrimitiveType.Cylinder, instrumentRoot, new Vector3(0f, -0.12f, 0f), new Vector3(0.63f, 0.02f, 0.63f), shiny);
                    break;
                }
            }
            SetInstrumentFixed(inst == Instrument.Drum || inst == Instrument.Pipe);
        }

        // Mended instruments: the lute gets its strings, the trumpet shines.
        public void SetInstrumentFixed(bool ok)
        {
            foreach (var r in fixedParts) if (r != null) r.enabled = ok;
            foreach (var r in tarnishParts) if (r != null) r.sharedMaterial = ok ? shiny : tarnished;
            if (ok && instrumentRoot != null) FxBurst.Spawn(FxBurst.Kind.Sparkle, instrumentRoot.position, new Color(1f, 0.85f, 0.5f));
        }

        // A little jump (a cutscene's reaction).
        public void Hop(float speed)
        {
            if (hopY <= 0f) hopVel = speed;
        }

        // Jump out of their skin, with a "!" over their head.
        public void Startle()
        {
            Hop(5f);
            Emote.Show(HeadPosition + Vector3.up * 0.4f, Emote.Kind.Surprise);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            greetCooldown -= dt;
            talkPulse = Mathf.MoveTowards(talkPulse, 0f, dt * 6f);
            knockCooldown -= dt;
            reel = Mathf.MoveTowards(reel, 0f, dt * 1.1f);
            twirl = Mathf.MoveTowards(twirl, 0f, dt * 1.6f);

            float want = baseYaw;
            var game = PatchworkGame.Instance;
            if (Focus.HasValue && !Playing)
            {
                Vector3 to = Focus.Value - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude < 40f * 40f && to.sqrMagnitude > 0.01f) want = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            }
            else if (LookAtPatch && !Playing && game != null && game.Player != null && game.Mode == UIMode.Gameplay)
            {
                Vector3 to = game.Player.transform.position - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude < 64f && to.sqrMagnitude > 0.01f) want = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            }
            yaw = Mathf.MoveTowardsAngle(yaw, want, dt * 140f);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            hopVel -= 24f * dt;
            hopY += hopVel * dt;
            if (hopY < 0f) { hopY = 0f; hopVel = 0f; }
            noticeCooldown -= dt;
            if (game != null && game.Player != null && game.Mode == UIMode.Gameplay)
            {
                Vector3 d = game.Player.transform.position - transform.position;
                float flat = d.x * d.x + d.z * d.z;
                bool near = flat < 5.5f * 5.5f && Mathf.Abs(d.y) < 3f;
                if (near && !wasNear && noticeCooldown <= 0f)
                {
                    noticeCooldown = 14f;
                    hopVel = 4.4f;
                    string said = Bark != null && !Talking ? Bark() : null;
                    if (!string.IsNullOrEmpty(said))
                    {
                        BarkText = said;
                        BarkTime = 3.2f + said.Length * 0.03f;
                        if (!Barking.Contains(this)) Barking.Add(this);
                        Blip(said[0], false);
                    }
                    else
                    {
                        Emote.Kind e = instrument != Instrument.None ? Emote.Kind.Note
                            : (Emote.Kind)(new[] { 0, 2, 3, 0 }[Random.Range(0, 4)]);
                        Emote.Show(HeadPosition + Vector3.up * 0.4f, e);
                    }
                }
                if (near) wasNear = true;
                else if (flat > 8f * 8f) wasNear = false;
                // Monkey see, monkey do: when Patch jumps close by, most of them have a go too.
                if (flat < 7f * 7f && game.Player.Motor.JustJumped && hopY <= 0f && copyDelay <= 0f && Random.value < 0.7f)
                    copyDelay = 0.1f + Random.value * 0.2f;
            }
            if (copyDelay > 0f)
            {
                copyDelay -= dt;
                if (copyDelay <= 0f && hopY <= 0f) hopVel = 3.8f;
            }

            if (BarkTime > 0f)
            {
                BarkTime -= dt;
                if (BarkTime <= 0f || Talking) { BarkTime = 0f; Barking.Remove(this); }
            }
            Fidget(dt);
            UpdateNews(dt);

            float beat = t * MusicPlayer.ToyBpm / 60f;
            float bob, sway;
            if (Playing)
            {
                bob = Mathf.Abs(Mathf.Sin(beat * Mathf.PI)) * 0.08f;
                sway = Mathf.Sin(beat * Mathf.PI / 3f) * 6f;
            }
            else
            {
                bob = Mathf.Abs(Mathf.Sin(t * 1.3f)) * 0.025f + talkPulse * 0.05f;
                sway = Mathf.Sin(t * 0.9f) * 2.5f;
            }
            body.localPosition = new Vector3(0f, bob + hopY, 0f);
            // (Bopped: rocking on their heels, round and round if it was a gust.)
            if (reel > 0f) sway += Mathf.Sin(reel * 26f) * reel * 16f;
            body.localRotation = Quaternion.Euler(-talkPulse * 4f + reel * reel * -14f, twirl * twirl * 720f, sway);
            if (head != null) head.localRotation = Quaternion.Euler(Playing ? Mathf.Sin(beat * Mathf.PI) * 6f : 0f, Mathf.Sin(t * 0.7f) * 10f + lookAway, 0f);
            if (arm != null && Playing) arm.localRotation = Quaternion.Euler(Mathf.Sin(beat * Mathf.PI * 2f) * 25f, 0f, 20f);
            if (instrumentRoot != null && Playing && instrument == Instrument.Trumpet)
                instrumentRoot.localRotation = Quaternion.Euler(-10f - Mathf.Abs(Mathf.Sin(beat * Mathf.PI)) * 10f, 0f, 0f);
        }

        // Now and then, when nobody's talking to them, they do something: glance over their
        // shoulder, give a little hop, or have a think (a star) or a hum (a note).
        void Fidget(float dt)
        {
            if (fidget < 0f) fidget = Random.Range(6f, 14f);
            lookAwayTime -= dt;
            lookAway = Mathf.MoveTowards(lookAway, lookAwayTime > 0f ? lookAwayWant : 0f, dt * 120f);
            if (Talking || Playing) return;
            fidget -= dt;
            if (fidget > 0f) return;
            fidget = Random.Range(7f, 16f);
            switch (Random.Range(0, 4))
            {
                case 0: lookAwayWant = Random.value < 0.5f ? -55f : 55f; lookAwayTime = 1.6f; break;
                case 1: if (hopY <= 0f) hopVel = 3.2f; break;
                case 2: Emote.Show(HeadPosition + Vector3.up * 0.4f, instrument != Instrument.None ? Emote.Kind.Note : Emote.Kind.Star); break;
                default: lookAwayWant = Random.value < 0.5f ? -25f : 25f; lookAwayTime = 0.9f; break;
            }
        }
        float lookAwayWant;

        // The gold "!" over somebody with news.
        void UpdateNews(float dt)
        {
            newsCheck -= dt;
            if (newsCheck <= 0f)
            {
                newsCheck = 0.3f;
                bool want = HasNews != null && !Talking && HasNews();
                if (want && news == null) news = BuildNews();
                if (news != null && news.gameObject.activeSelf != want) news.gameObject.SetActive(want);
            }
            if (news != null && news.gameObject.activeSelf)
            {
                news.position = HeadPosition + Vector3.up * (0.75f + Mathf.Sin(t * 3f) * 0.08f);
                news.rotation = Quaternion.Euler(0f, t * 90f, 0f);
            }
        }

        Transform BuildNews()
        {
            var root = new GameObject("News").transform;
            root.SetParent(transform, false);
            var gold = PatchworkAssets.Glow(new Color(1f, 0.82f, 0.3f), 1.8f);
            foreach (var part in new[] { PrimitiveType.Cube, PrimitiveType.Sphere })
            {
                var go = GameObject.CreatePrimitive(part);
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(root, false);
                go.transform.localPosition = part == PrimitiveType.Cube ? new Vector3(0f, 0.32f, 0f) : Vector3.zero;
                go.transform.localScale = part == PrimitiveType.Cube ? new Vector3(0.14f, 0.42f, 0.14f) : Vector3.one * 0.17f;
                var r = go.GetComponent<Renderer>();
                r.sharedMaterial = gold;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return root;
        }

        void OnDisable()
        {
            BarkTime = 0f;
            Barking.Remove(this);
            All.Remove(this);
        }

        public override string[] NextLines()
        {
            if (Lines != null) return Lines();
            return new[] { "Hello there!" };
        }

        public override void Blip()
        {
            if (voice == null) return;
            talkPulse = 1f;
            voice.pitch = VoicePitch * Random.Range(0.92f, 1.08f);
            var clip = Sfx.Clip(Random.value < 0.75f ? SfxId.VoiceHup : SfxId.VoiceYay);
            if (clip != null) voice.PlayOneShot(clip, 0.3f * Sfx.Volume / 10f);
        }

        // Babble: the letter picks the syllable, so the same line always "sounds" the same.
        public override void Blip(char letter, bool questionEnd)
        {
            if (voice == null) return;
            talkPulse = 1f;
            int syllable = char.ToLowerInvariant(letter) % 6;
            float lift = questionEnd ? 1.18f : 1f;
            voice.pitch = VoicePitch * lift * (0.94f + (letter % 5) * 0.03f);
            var clip = Sfx.Clip(SfxId.Babble0 + syllable);
            if (clip != null) voice.PlayOneShot(clip, 0.32f * Sfx.Volume / 10f);
        }

        public override void Greet()
        {
            if (greetCooldown > 0f || voice == null) return;
            greetCooldown = 15f;
            talkPulse = 1f;
            voice.pitch = VoicePitch;
            var clip = Sfx.Clip(SfxId.VoiceYay);
            if (clip != null) voice.PlayOneShot(clip, 0.3f * Sfx.Volume / 10f);
        }

        public override void OnTalkEnd()
        {
            if (TalkEnded != null) TalkEnded();
        }
    }
}
