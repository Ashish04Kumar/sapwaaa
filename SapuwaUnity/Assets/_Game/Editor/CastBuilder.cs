using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Sapuwa.EditorTools
{
    /// <summary>
    /// Puts everybody and everything that lives into the village: Sapuwa, Bholu, Sheru, the shopkeeper, the rickshaw, pump,
    /// bed, Ludo table, shop, missions, camera, screen and sounds. Root "Cast" of the scene; build it again after the village.
    /// </summary>
    public static partial class CastBuilder
    {
        const string Art = "Assets/_Game/Art/", Gen = "Assets/_Game/Art/Generated/", Sfx = "Assets/_Game/Audio/sfx/", Pre = "Assets/_Game/Prefabs/";
        static readonly string[] Fingers = { "thumb", "index", "middle", "ring", "pinky" };
        static Transform _cast;
        static Layout _layout;

        [MenuItem("Sapuwa/8 Cast and screen")]
        public static void Run()
        {
            DataBuilder.Run();
            Directory.CreateDirectory(Gen); Directory.CreateDirectory(Pre);
            var scene = EditorSceneManager.OpenScene(WorldBuilder.Scene);
            foreach (var old in scene.GetRootGameObjects().Where(o => o.name == "Cast")) Object.DestroyImmediate(old);
            _cast = new GameObject("Cast").transform;
            _layout = new Layout();
            var world = scene.GetRootGameObjects().First(o => o.name == "World").transform;

            var gameObject = Child("Game", _cast);
            gameObject.gameObject.SetActive(false);
            var game = gameObject.gameObject.AddComponent<Game>();
            gameObject.gameObject.AddComponent<Quality>();
            game.data = AssetDatabase.LoadAssetAtPath<GameData>(DataBuilder.Out);
            game.dialogue = gameObject.gameObject.AddComponent<Dialogue>();
            game.dialogue.voice = Flat(gameObject, null);
            var birds = Child("Birds", _cast);
            Flat(birds, AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/ambience/birds.ogg"));
            birds.gameObject.AddComponent<Ambience>();

            var player = MakePlayer();
            var view = MakeCamera(player);
            player.view = view;
            var bull = MakeBull();
            Physics.SyncTransforms();
            var sheru = MakeSheru();
            Borrow(player.hero.body, sheru.body, "dance");
            var pot = MakePot();
            var auto = MakeAuto();
            var pump = MakePump(world);
            MakeBed();
            var ludo = MakeLudo(bull);
            var keeper = MakeShop(pot, world);
            MakeMissions(player, bull, pump, auto, ludo, pot);
            MakeRace(player, sheru, auto, keeper);
            MakeGlasses(player, sheru, bull, keeper);
            MakeRide(player, sheru, auto, keeper, bull);
            MakePots(player, sheru, keeper, pot);
            MakeBazaar(player, sheru, bull, keeper, pump);
            MakeWear(player);
            MakeMela(player, sheru, bull, keeper, auto);
            MakeGrandPrix(player, sheru, bull, auto);
            MakeMurgi(player, keeper);
            MakeChatter(player, auto);
            MakeLooks(world, pump);
            game.player = player; game.view = view; game.bull = bull;
            game.hud = MakeHud(player);
            gameObject.gameObject.SetActive(true);
            EditorSceneManager.SaveScene(scene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(WorldBuilder.Scene, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("CAST done");
        }

        // --- small helpers --------------------------------------------------------------------------

        static Transform Child(string n, Transform p, Vector3 at = default, float yaw = 0f)
        {
            var t = new GameObject(n).transform;
            t.SetParent(p, false);
            t.SetLocalPositionAndRotation(at, M.Yaw(yaw));
            return t;
        }

        static GameObject Model(string file, Transform p, bool turned)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Art + file);
            if (!asset) { Debug.LogError("CAST no model " + file); return null; }
            var o = (GameObject)PrefabUtility.InstantiatePrefab(asset, p);
            o.transform.SetLocalPositionAndRotation(Vector3.zero, turned ? M.Yaw(180f) : Quaternion.identity);
            foreach (var r in o.GetComponentsInChildren<Renderer>()) Light(r);
            return o;
        }

        static void Light(Renderer r)
        {
            r.lightProbeUsage = LightProbeUsage.BlendProbes;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
            if (r is SkinnedMeshRenderer s) { s.updateWhenOffscreen = false; s.skinnedMotionVectors = false; }
        }

        static Transform Find(GameObject o, string name)
        {
            var t = o.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
            if (!t) Debug.LogError($"CAST {o.name} has no part {name}");
            return t;
        }

        static void At(Transform t, string instance)
        {
            var j = _layout.Json["instances"].First(x => (string)x["name"] == instance);
            Layout.Place(t, Layout.F(j["xf"]), false);
        }

        static AudioClip Clip(string n) { var c = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + n); if (!c) Debug.LogError("CAST no sound " + n); return c; }

        static AudioSource Flat(Transform on, AudioClip c)
        {
            var a = on.gameObject.AddComponent<AudioSource>();
            a.playOnAwake = false; a.clip = c; a.spatialBlend = 0f; a.priority = 0;
            return a;
        }

        /// loudness falls with the distance and is gone at "far", as in the first version of the game
        static AudioSource Sound(string n, Transform p, Vector3 at, string clip, float far = 60f, float near = 10f, bool loop = false)
        {
            var a = Child(n, p, at).gameObject.AddComponent<AudioSource>();
            a.playOnAwake = false; a.loop = loop; a.spatialBlend = 1f; a.dopplerLevel = 0f; a.spread = 40f;
            if (clip != null) a.clip = Clip(clip);
            a.minDistance = Mathf.Min(near, far * 0.5f); a.maxDistance = far;
            a.rolloffMode = AudioRolloffMode.Custom;
            var k = new Keyframe[17];
            for (int i = 0; i < k.Length; i++) { float x = i / 16f; k[i] = new Keyframe(x, Mathf.Min(1f, near / Mathf.Max(x * far, 0.01f)) * (1f - x)); }
            var curve = new AnimationCurve(k);
            for (int i = 0; i < k.Length; i++) { AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.Linear); AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.Linear); }
            a.SetCustomCurve(AudioSourceCurveType.CustomRolloff, curve);
            return a;
        }

        static Interactable Spot(string n, Transform p, Vector3 at, float yaw, string verb, float reach, Vector3 look)
        {
            var i = Child(n, p, at, yaw).gameObject.AddComponent<Interactable>();
            i.verb = verb; i.reach = reach; i.lookAt = look;
            return i;
        }

        static void Mark(Component c, string id, float height) { var g = c.gameObject.AddComponent<Goal>(); g.id = id; g.height = height; }

        static T Save<T>(T asset, string path) where T : Object
        {
            var old = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!old) { AssetDatabase.CreateAsset(asset, path); return asset; }
            EditorUtility.CopySerialized(asset, old);
            Object.DestroyImmediate(asset);
            EditorUtility.SetDirty(old);
            return old;
        }

        // --- bodies ---------------------------------------------------------------------------------

        /// animator, bones with the turn they rest at, and the levels of detail (metres at which the next one starts)
        static Body MakeBody(GameObject root, GameObject model, string file, params float[] levels)
        {
            var body = root.AddComponent<Body>();
            string name = Path.GetFileNameWithoutExtension(file);
            // <name>_more.fbx: motions that were added later, without touching the model
            string more = Art + file.Replace(".fbx", "_more.fbx");
            var clips = AssetDatabase.LoadAllAssetsAtPath(Art + file).Concat(File.Exists(more) ? AssetDatabase.LoadAllAssetsAtPath(more) : new Object[0]).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__")).ToArray();
            string path = Gen + name + ".controller";
            var control = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (!control) control = AnimatorController.CreateAnimatorControllerAtPath(path);
            var machine = control.layers[0].stateMachine;
            foreach (var s in machine.states) machine.RemoveState(s.state);
            foreach (var c in clips)
            {
                var s = machine.AddState(c.name);
                s.motion = c;
                s.writeDefaultValues = false;
                if (c.name == "idle") machine.defaultState = s;
            }
            EditorUtility.SetDirty(control);
            body.animator = model.GetComponent<Animator>();
            if (!body.animator) body.animator = model.AddComponent<Animator>();
            body.animator.runtimeAnimatorController = control;
            body.animator.applyRootMotion = false;
            body.skins = model.GetComponentsInChildren<Renderer>();

            // where each bone rests, seen from the character
            var rest = new Dictionary<Transform, Matrix4x4>();
            Matrix4x4 inv = root.transform.worldToLocalMatrix;
            foreach (var s in body.skins.OfType<SkinnedMeshRenderer>())
            {
                var bind = s.sharedMesh.bindposes;
                for (int i = 0; i < bind.Length; i++) if (s.bones[i]) rest[s.bones[i]] = inv * s.transform.localToWorldMatrix * bind[i].inverse;
            }
            Quaternion Turn(Transform t) => rest.TryGetValue(t, out var m) ? m.rotation : Quaternion.Inverse(root.transform.rotation) * t.rotation;
            var all = new List<Body.Rest>();
            foreach (var t in model.GetComponentsInChildren<Transform>())
            {
                if (t == model.transform || t.GetComponent<Renderer>()) continue;
                Quaternion p = Turn(t.parent);
                all.Add(new Body.Rest { name = t.name, bone = t, parent = p, local = Quaternion.Inverse(p) * Turn(t) });
            }
            body.bones = all.ToArray();
            if (levels.Length > 0) { Levels(model, body.skins, levels); Shade(body.skins); }
            Debug.Log($"CAST {name}: {string.Join(", ", clips.Select(c => c.name))}; {all.Count} bones; " + string.Join(", ", body.skins.Select(r => $"{r.name} {Triangles(r)}")));
            return body;
        }

        static long Triangles(Renderer r)
        {
            var m = r is SkinnedMeshRenderer s ? s.sharedMesh : r.GetComponent<MeshFilter>().sharedMesh;
            long n = 0;
            for (int i = 0; i < m.subMeshCount; i++) n += m.GetIndexCount(i) / 3;
            return n;
        }

        /// The lightest version throws the shadow, whichever one is seen. A shadow is soft; nobody can tell, and the phone
        /// draws the hero once in full instead of three times.
        static void Shade(Renderer[] all)
        {
            foreach (var r in all) r.shadowCastingMode = ShadowCastingMode.Off;
            var light = (SkinnedMeshRenderer)all.Where(r => r.name.Contains("LOD")).OrderBy(Triangles).First(r => !r.name.StartsWith("Eyes"));
            var s = Object.Instantiate(light.gameObject, light.transform.parent).GetComponent<SkinnedMeshRenderer>();
            s.name = "Shadow";
            s.bones = light.bones; s.rootBone = light.rootBone;
            s.sharedMaterials = light.sharedMaterials;
            s.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            s.receiveShadows = false;
        }

        static void Levels(GameObject o, Renderer[] all, float[] metres)
        {
            var g = o.GetComponent<LODGroup>();
            if (!g) g = o.AddComponent<LODGroup>();
            int n = metres.Length;
            g.SetLODs(new[] { new LOD(0.01f, all) });
            g.RecalculateBounds();
            var l = new LOD[n];
            for (int i = 0; i < n; i++)
            {
                // parts without a number, such as eyes, belong to the first two levels
                var mine = all.Where(r => r.name.Contains("LOD" + i) || !r.name.Contains("LOD") && i < Mathf.Max(n - 1, 1)).ToArray();
                l[i] = new LOD(WorldBuilder.HeightAt(g, metres[i]), mine);
            }
            g.SetLODs(l);
        }

        static Player MakePlayer()
        {
            var root = Child("Player", _cast, new Vector3(0.2f, 0.15f, -4f));
            root.gameObject.layer = Layers.People;
            var c = root.gameObject.AddComponent<CharacterController>();
            c.height = 1.7f; c.radius = 0.28f; c.center = new Vector3(0, 0.85f, 0);
            c.slopeLimit = 46f; c.stepOffset = Player.Step; c.skinWidth = 0.03f; c.minMoveDistance = 0f;
            var p = root.gameObject.AddComponent<Player>();
            p.interactor = root.gameObject.AddComponent<Interactor>();
            p.interactor.player = p;
            p.steps = Sound("Steps", root, Vector3.up * 0.1f, null, 20f);
            p.stepSounds = Enumerable.Range(0, 6).Select(i => Clip($"step_dirt_{i}.wav")).ToArray();
            var h = Child("Sapuwa", root);
            const string file = "Characters/sapuwa/sapuwa.fbx";
            var model = Model(file, h, false);
            var body = MakeBody(h.gameObject, model, file, 5f, 11f, 300f);      // the camera follows 3.7 m behind him
            body.animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var hero = h.gameObject.AddComponent<Hero>();
            hero.body = body;
            p.hero = hero;
            // the closed hand, learnt from the standing clip
            var bones = body.bones.Where(b => Fingers.Any(f => b.name.StartsWith(f))).ToArray();
            var idle = AssetDatabase.LoadAllAssetsAtPath(Art + file).OfType<AnimationClip>().First(x => x.name == "idle");
            var was = model.GetComponentsInChildren<Transform>().Select(t => (t, t.localPosition, t.localRotation, t.localScale)).ToArray();
            idle.SampleAnimation(model, 0f);
            hero.fingers = bones.Select(b => b.name).ToArray();
            hero.fist = bones.Select(b => b.bone.localRotation).ToArray();
            foreach (var (t, lp, lr, ls) in was) { t.SetLocalPositionAndRotation(lp, lr); t.localScale = ls; }
            return p;
        }

        static FollowCamera MakeCamera(Player p)
        {
            var arm = Child("Camera arm", _cast).gameObject.AddComponent<FollowCamera>();
            var cam = Child("Main Camera", _cast, new Vector3(0.6f, 1.6f, -7.5f)).gameObject.AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.fieldOfView = 56f; cam.nearClipPlane = 0.1f; cam.farClipPlane = 260f;
            cam.useOcclusionCulling = true; cam.allowMSAA = true; cam.allowHDR = true;
            var d = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            d.renderPostProcessing = true;
            d.dithering = false;
            cam.gameObject.AddComponent<AudioListener>();
            arm.target = p; arm.lens = cam;
            return arm;
        }

        static Bull MakeBull()
        {
            var root = Child("Bholu", _cast);
            At(root, "Bull");
            const string file = "Characters/bull/bull.fbx";
            var model = Model(file, root, false);
            var body = MakeBody(root.gameObject, model, file, 12f, 25f, 90f);
            body.animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var b = root.gameObject.AddComponent<Bull>();
            b.body = body;
            b.voice = Sound("Voice", root, new Vector3(0, 1.2f, 1.2f), null, 30f, 6f);
            b.gulp = Sound("Gulp", root, new Vector3(0, 0.3f, 1.1f), "water_loop.ogg", loop: true);
            b.shortSnort = Clip("bull_short.wav");
            b.spot = Spot("Spot", root, new Vector3(0.5f, 0, 2.15f), 0f, "TALK", 1.8f, new Vector3(0, 1.2f, 1.16f));
            Turned(b.spot.transform, -0.903f, 0.43f);
            Mark(b, "bull", 2f);
            foreach (var j in _layout.Json["solids"].Where(x => ((string)x["path"]).StartsWith("Bull/")))
            {
                var s = Child("Solid", root);
                s.gameObject.layer = Layers.Solid;
                Layout.Place(Layout.F(j["xf"]), out var pos, out var rot, out _);
                s.SetPositionAndRotation(pos, rot);
                if (j["box"] != null) { float[] x = Layout.F(j["box"]); s.gameObject.AddComponent<BoxCollider>().size = new Vector3(x[0], x[1], x[2]); }
                else { float[] x = Layout.F(j["cylinder"]); var k = s.gameObject.AddComponent<CapsuleCollider>(); k.radius = x[0]; k.height = x[1] + 2 * x[0]; }
            }
            return b;
        }

        /// the ground of the village at this place
        static Vector3 Ground(float x, float z)
        {
            if (Physics.Raycast(new Vector3(x, 1.5f, z), Vector3.down, out var hit, 4f, Layers.VehicleMask, QueryTriggerInteraction.Ignore)) return hit.point;
            Debug.LogError($"CAST no ground at {x} {z}");
            return new Vector3(x, 0, z);
        }

        static Sheru MakeSheru()
        {
            var root = Child("Sheru", _cast, Ground(-1.9f, -0.6f), 148f);          // beside the lane, he looks at whoever comes
            const string file = "Characters/sheru/sheru.fbx";
            var model = Model(file, root, false);
            var body = MakeBody(root.gameObject, model, file, 3.6f, 9f, 70f);
            body.animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            var s = root.gameObject.AddComponent<Sheru>();
            s.body = body;
            s.steps = Sound("Steps", root, Vector3.up * 0.1f, null, 25f);
            s.stepSounds = Enumerable.Range(0, 6).Select(i => Clip($"step_dirt_{i}.wav")).ToArray();
            s.spot = Spot("Spot", root, new Vector3(0, 0, 1.2f), 180f, "TALK", 1.8f, new Vector3(0, 1.5f, 1.2f));
            var solid = Child("Solid", root, new Vector3(0, 0.92f, 0));
            solid.gameObject.layer = Layers.Solid;
            var k = solid.gameObject.AddComponent<CapsuleCollider>(); k.radius = 0.3f; k.height = 1.84f;
            s.solid = k;
            Mark(s, "sheru", 2.25f);
            return s;
        }

        /// the turn of a scene file: its x axis (first number of the first row) and z axis (third number of the first row)
        static void Turned(Transform t, float xx, float zx) => t.localRotation = M.Yaw(-Mathf.Atan2(zx, xx) * Mathf.Rad2Deg);

        // --- props ----------------------------------------------------------------------------------

        static Material Glow(string name, Color c, bool clear, Texture2D tex = null)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = name };
            m.SetColor("_BaseColor", c);
            m.SetTexture("_BaseMap", tex);
            if (clear)
            {
                m.SetFloat("_Surface", 1); m.SetFloat("_ZWrite", 0);
                m.SetFloat("_SrcBlend", 5); m.SetFloat("_DstBlend", 10); m.SetFloat("_SrcBlendAlpha", 1); m.SetFloat("_DstBlendAlpha", 10);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = 3000;
            }
            return Save(m, $"Assets/_Game/Materials/{name}.mat");
        }

        /// a soft round spot, for dust and drops
        static Texture2D Puff()
        {
            const string path = Gen + "puff.png";
            if (!File.Exists(path))
            {
                var t = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(1f - new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f)));
                File.WriteAllBytes(path, t.EncodeToPNG());
                AssetDatabase.ImportAsset(path);
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static ParticleSystem Particles(string n, Transform p, Vector3 at, Material m, int most, float life, float size0, float size1, float speed0, float speed1, float gravity)
        {
            var s = Child(n, p, at).gameObject.AddComponent<ParticleSystem>();
            s.Stop();
            var a = s.main;
            a.playOnAwake = false; a.maxParticles = most; a.startLifetime = life; a.simulationSpace = ParticleSystemSimulationSpace.World;
            a.startSize = new ParticleSystem.MinMaxCurve(size0, size1); a.startSpeed = new ParticleSystem.MinMaxCurve(speed0, speed1); a.gravityModifier = gravity;
            var r = s.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m; r.shadowCastingMode = ShadowCastingMode.Off;
            Light(r);
            return s;
        }

        static ClayPot MakePot()
        {
            var o = new GameObject("ClayPot");
            var pot = o.AddComponent<ClayPot>();
            pot.model = Model("Props/Matka/Matka.fbx", o.transform, true);
            pot.model.transform.localScale = Vector3.one * 0.88f;
            pot.sound = Sound("Break", o.transform, Vector3.up * 0.18f, "matka_break.wav", 80f, 16f);
            var shard = new Mesh { name = "shard" };
            Vector3 a = new(-0.0425f, -0.035f, 0.006f), b = new(0.0425f, -0.035f, 0.006f), c = new(0, 0.035f, 0.006f), back = new(0, 0, -0.012f);
            shard.vertices = new[] { a, b, c, a + back, b + back, c + back };
            shard.triangles = new[] { 0, 1, 2, 3, 5, 4 };
            shard.normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.back, Vector3.back, Vector3.back };
            var s = Particles("Shards", o.transform, Vector3.up * 0.18f, MaterialBuilder.Get("clay_shard"), 26, 1.1f, 0.5f, 1.3f, 1f, 2.8f, 1f);
            var main = s.main;
            main.loop = false; main.duration = 1.1f; main.startRotation3D = true;
            main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(-Mathf.PI, Mathf.PI);
            var e = s.emission; e.rateOverTime = 0; e.SetBursts(new[] { new ParticleSystem.Burst(0f, 26) });
            var sh = s.shape; sh.shapeType = ParticleSystemShapeType.Hemisphere; sh.radius = 0.14f; sh.rotation = new Vector3(-90, 0, 0);
            var rot = s.rotationOverLifetime; rot.enabled = true; rot.separateAxes = true;
            rot.x = rot.y = rot.z = new ParticleSystem.MinMaxCurve(-8.7f, 8.7f);
            var size = s.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 1), new Keyframe(0.8f, 1), new Keyframe(1, 0)));
            var r = s.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Mesh; r.mesh = WorldBuilder.Keep(shard, "shard"); r.alignment = ParticleSystemRenderSpace.World; r.shadowCastingMode = ShadowCastingMode.On;
            pot.shards = s;
            var saved = PrefabUtility.SaveAsPrefabAsset(o, Pre + "ClayPot.prefab");
            Object.DestroyImmediate(o);
            return saved.GetComponent<ClayPot>();
        }

        static WaterBucket MakeBucket(Transform p, Vector3 at)
        {
            var root = Child("Bucket", p, at);
            var b = root.gameObject.AddComponent<WaterBucket>();
            Model("Props/Hand_Pump/Pump_Bucket.fbx", root, true);
            const int N = 24;
            var m = new Mesh { name = "water disc" };
            var v = new Vector3[N + 1]; var uv = new Vector2[N + 1]; var ix = new int[N * 3];
            v[N] = Vector3.zero; uv[N] = Vector2.one * 0.5f;
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2f / N;
                v[i] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 0.122f; uv[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 0.5f + Vector2.one * 0.5f;
                ix[i * 3] = N; ix[i * 3 + 1] = (i + 1) % N; ix[i * 3 + 2] = i;
            }
            m.vertices = v; m.uv = uv; m.triangles = ix; m.normals = Enumerable.Repeat(Vector3.up, N + 1).ToArray();
            b.level = Draw("Level", root, WorldBuilder.Keep(m, "water_disc"), MaterialBuilder.Get("water_still"));
            b.level.gameObject.SetActive(false);               // empty until somebody pumps
            var s = Particles("Drops", root, Vector3.up * 0.25f, Glow("water_drop", new Color(0.62f, 0.74f, 0.80f, 0.6f), true, Puff()), 48, 0.5f, 0.012f, 0.034f, 0.6f, 1.5f, 1f);
            var e = s.emission; e.enabled = false; e.rateOverTime = 96;
            var main = s.main; main.loop = true; main.playOnAwake = true;
            var sh = s.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 50; sh.radius = 0.12f; sh.rotation = new Vector3(-90, 0, 0);
            b.drops = s;
            return b;
        }

        static Transform Draw(string n, Transform p, Mesh m, Material mat)
        {
            var t = Child(n, p);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = m;
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            Light(r);
            return t;
        }

        static HandPump MakePump(Transform world)
        {
            var root = Child("Hand pump", _cast);
            At(root, "hand_pump");
            var p = root.gameObject.AddComponent<HandPump>();
            var model = world.Find("Things/hand_pump");
            p.model = model;
            p.lever = Find(model.gameObject, "Pump_Lever");
            p.rod = Find(model.gameObject, "Pump_Rod");
            p.bucket = MakeBucket(root, new Vector3(0, 0, -0.53f));
            p.stream = Draw("Stream", root, null, MaterialBuilder.Get("water_stream")).GetComponent<MeshRenderer>();
            p.stream.transform.localPosition = new Vector3(0, 0.785f, -0.425f);
            p.squeak = Sound("Squeak", root, new Vector3(0, 1.2f, 0), null, 25f);
            p.water = Sound("Water", root, new Vector3(0, 0.3f, -0.5f), "water_loop.ogg", 20f, loop: true);
            p.up = Clip("pump_up.wav"); p.down = Clip("pump_down.wav");
            p.spot = Spot("Spot", root, new Vector3(0.2f, 0, 0.84f), 180f, "PUMP", 1.7f, new Vector3(0.2f, 1f, 0.84f));
            p.bucketSpot = Spot("Bucket spot", root, new Vector3(-0.24f, 0, -0.88f), 0f, "TAKE", 2.3f, new Vector3(0.24f, 0.3f, 0.35f));
            p.bucketSpot.usable = false;
            Mark(p, "pump", 2f);
            Mark(p.bucketSpot, "bucket", 1.2f);
            return p;
        }

        static void MakeBed()
        {
            var root = Child("Charpai", _cast);
            At(root, "charpai");
            root.gameObject.AddComponent<Charpai>().spot = Spot("Spot", root, new Vector3(0.1f, 0, -0.79f), 180f, "SIT", 1.5f, new Vector3(0, 0.6f, -0.79f));
        }

        static AutoRickshaw MakeAuto()
        {
            var root = Child("Auto rickshaw", _cast);
            At(root, "auto_rickshaw");
            root.gameObject.layer = Layers.Vehicle;
            var a = root.gameObject.AddComponent<AutoRickshaw>();
            a.body = root.gameObject.AddComponent<BoxCollider>();
            a.body.size = new Vector3(1.3f, 1.35f, 2.72f); a.body.center = new Vector3(0, 0.985f, 0);
            a.shell = Child("Shell", root);
            var model = Model("Props/Autorickshaw/Auto_Drive.fbx", a.shell, false);
            a.model = model.transform;
            WorldBuilder.CullAt(model, 110f);
            a.place = Child("Place", a.shell, new Vector3(0, 0.29f, 0.475f));
            a.wheels = new[] { "Wheel_F", "Wheel_L", "Wheel_R" }.Select(n => Find(model, n)).ToArray();
            a.handle = Find(model, "Handle");
            a.spots = new[] { -1f, 1f }.Select(s => Spot(s < 0 ? "Spot left" : "Spot right", root, new Vector3(s * 1.12f, 0, 0.56f), 0f, "DRIVE", 1.5f, new Vector3(-s * 0.8f, 0.9f, -0.2f))).ToArray();
            a.engine = Sound("Engine", root, Vector3.up * 0.4f, "auto_engine.ogg", 40f, loop: true);
            a.knock = Sound("Knock", root, Vector3.up * 0.6f, "auto_crash.wav", 80f);
            a.peep = Sound("Horn", root, new Vector3(0, 0.8f, 0.8f), "auto_horn.wav", 60f);
            var s2 = Particles("Dust", root, new Vector3(0, 0.12f, -1f), Glow("dust", new Color(0.50f, 0.33f, 0.20f, 0.30f), true, Puff()), 30, 1f, 0.36f, 1.0f, 0.3f, 0.9f, -0.025f);
            var e = s2.emission; e.enabled = false; e.rateOverTime = 26;
            var main = s2.main; main.loop = true; main.playOnAwake = true;
            var sh = s2.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(1.2f, 0.2f, 0.06f); sh.rotation = new Vector3(-150, 0, 0);
            var col = s2.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.15f), new GradientAlphaKey(0, 1) });
            col.color = g;
            a.dust = s2;
            Mark(a, "auto", 2.2f);
            return a;
        }

        static LudoTable MakeLudo(Bull bull)
        {
            var root = Child("Ludo table", _cast, new Vector3(7.062f, 0, 17.066f));
            Turned(root, 0.173648f, -0.984808f);
            var t = root.gameObject.AddComponent<LudoTable>();
            var set = Model("Props/Ludo/Ludo_Set.fbx", root, true);
            var board = Find(set, "Board");
            board.position += Vector3.up * 0.46f;
            Transform Loose(string part, string name, float scale)
            {
                var like = Find(set, part);
                var holder = Child(name, root);
                holder.localScale = Vector3.one * scale;
                var c = Object.Instantiate(like.gameObject, holder).transform;
                c.name = part;
                c.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Inverse(set.transform.rotation) * like.rotation);     // without the half turn: the numbers are counted in the model's own space
                c.localScale = like.lossyScale;
                like.gameObject.SetActive(false);
                return holder;
            }
            t.dice = Loose("Dice", "Dice", 1f);
            t.greenPieces = new[] { Loose("Pawn_Green", "Green 1", 1.2f), null };
            t.bluePieces = new[] { Loose("Pawn_Blue", "Blue 1", 1.2f), null };
            foreach (var l in new[] { t.greenPieces, t.bluePieces }) { l[1] = Object.Instantiate(l[0], root); l[1].name = l[0].name.Replace("1", "2"); }
            t.gold = Glow("gold_ring", new Color(1f, 0.80f, 0.32f), false);
            t.bull = bull;
            t.spot = Spot("Spot", root, new Vector3(1.02f, 0, -0.1f), 0f, "PLAY", 2f, new Vector3(0, 0.6f, 0.95f));
            Turned(t.spot.transform, 0f, 1f);
            t.shakeSound = Sound("Shake", root, new Vector3(0.2f, 0.7f, -0.4f), "dice_shake.wav", 20f);
            t.hitSound = Sound("Hit", root, new Vector3(0.4f, 0.5f, 0), null, 20f);
            t.tickSound = Sound("Tick", root, new Vector3(0, 0.5f, 0), "goti.wav", 20f);
            t.hits = Enumerable.Range(0, 3).Select(i => Clip($"dice_hit_{i}.wav")).ToArray();
            var solid = Child("Solid", root, new Vector3(0, 0.24f, 0));
            solid.gameObject.layer = Layers.Solid;
            solid.gameObject.AddComponent<BoxCollider>().size = new Vector3(1.16f, 0.48f, 0.76f);
            WorldBuilder.CullAt(set, 45f);
            Mark(t, "ludo", 1.2f);
            return t;
        }

        // --- the shop and its keeper ----------------------------------------------------------------

        static Keeper MakeShop(ClayPot pot, Transform world)
        {
            var root = Child("Paan shop", _cast, new Vector3(-3.75f, 0, 11.9f), -40f);
            var s = root.gameObject.AddComponent<VillageShop>();
            s.spot = Spot("Spot", root, new Vector3(0, 0, -1.54f), 0f, "SHOP", 1.8f, new Vector3(0, 1.1f, 0.5f));
            s.coins = Sound("Coins", root, new Vector3(0, 1.05f, -1.1f), "coins.wav", 20f);
            s.potPrefab = pot;
            s.world = _cast;
            var bulb = Child("Bulb", root, new Vector3(0.22f, 1.72f, -0.6f)).gameObject.AddComponent<Light>();
            bulb.type = LightType.Point; bulb.color = new Color(1f, 0.8f, 0.52f); bulb.intensity = 0.55f; bulb.range = 1.7f;
            bulb.shadows = LightShadows.None; bulb.lightmapBakeType = LightmapBakeType.Realtime;
            var items = AssetDatabase.LoadAssetAtPath<GameObject>(Art + "Props/Shop_Goods/Shop_Items.fbx");
            Transform Item(string n)
            {
                var like = Find(items, n);
                var holder = Child(n, root);
                var c = Object.Instantiate(like.gameObject, holder).transform;
                c.name = "Model";
                c.SetLocalPositionAndRotation(Vector3.zero, M.Yaw(180f) * like.rotation);
                c.localScale = like.lossyScale;
                foreach (var r in holder.GetComponentsInChildren<Renderer>()) Light(r);
                holder.gameObject.SetActive(false);
                return holder;
            }
            s.chaiGlass = Item("Chai_Glass"); s.paan = Item("Paan");
            s.keeper = MakeKeeper(root);
            return s.keeper;
        }

        // Behind the counter he stands on the ground: so his face is in the middle of the opening. Everything below the floor
        // of the shop is never seen and is left out of the model.
        static readonly Vector3 KeeperAt = new(0.05f, 0.03f, -0.28f);
        const float KeeperCut = 0.66f;

        static Keeper MakeKeeper(Transform shop)
        {
            var root = Child("Dadaji", shop, KeeperAt, 180f);
            const string file = "Characters/dadaji/dadaji.fbx";
            var model = Model(file, root, false);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var s in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var full = s.sharedMesh;
                var cut = Lighter.Cut(full, s.transform.localToWorldMatrix, root.position.y + KeeperCut);
                var levels = Lighter.Levels(cut, full.name == "Eyes" ? new[] { 1f, 0.35f } : new[] { 0.55f, 0.22f, 0.07f });
                string name = s.name;
                for (int i = 0; i < levels.Length; i++)
                {
                    var r = s;
                    if (i > 0)
                    {
                        r = Object.Instantiate(s.gameObject, s.transform.parent).GetComponent<SkinnedMeshRenderer>();
                        r.bones = s.bones; r.rootBone = s.rootBone;
                    }
                    r.name = $"{name}_LOD{i}";
                    r.sharedMesh = WorldBuilder.Keep(levels[i], $"dadaji_{name.ToLowerInvariant()}_lod{i}");
                }
                Object.DestroyImmediate(cut);
            }
            var body = MakeBody(root.gameObject, model, file, 3.2f, 8f, 28f);
            body.animator.cullingMode = AnimatorCullingMode.CullCompletely;
            var k = root.gameObject.AddComponent<Keeper>();
            k.body = body;
            return k;
        }

        // --- missions and screen --------------------------------------------------------------------

        static void MakeMissions(Player player, Bull bull, HandPump pump, AutoRickshaw auto, LudoTable ludo, ClayPot pot)
        {
            var root = Child("Missions", _cast);
            var one = root.gameObject.AddComponent<MissionBholu>();
            one.player = player; one.pump = pump; one.bull = bull;
            var two = root.gameObject.AddComponent<MissionMatka>();
            two.player = player; two.auto = auto; two.potPrefab = pot;
            two.letter = Spot("Letter", root, new Vector3(3.56f, 0, 8.88f), 0f, "READ", 1.6f, new Vector3(0, 0.8f, 0.6f));
            two.letter.usable = false;
            Mark(two.letter, "letter", 1.9f);
            var doors = new[] { ("House_TwoStorey", new Vector3(0.75f, 0, -3.2f)), ("House_Tiled", new Vector3(0.5f, 0, -3.7f)), ("House_Thatched", new Vector3(1f, 0, -3.6f)) };
            two.drops = doors.Select((d, i) =>
            {
                var s = Spot("Drop " + (i + 1), root, default, 0f, "PUT", 1.7f, new Vector3(0, 0.8f, 0.6f));
                At(s.transform, d.Item1);
                s.transform.localScale = Vector3.one;
                s.transform.position = s.transform.TransformPoint(d.Item2 + new Vector3(0, 0, -MissionMatka.Ahead));
                s.usable = false;
                Mark(s, "drop_" + (i + 1), 1.9f);
                return s;
            }).ToArray();
            root.gameObject.AddComponent<MissionLudo>().table = ludo;
        }

        /// Sheru's way: north between shop and rickshaw, round the flag in front of the big house, and back over the line
        static readonly Vector2[] RaceWay = { new(-0.5f, 0.2f), new(-0.25f, 7.5f), new(-0.35f, 13.5f), new(-1f, 20.5f), new(-0.75f, 26.6f), new(0.2f, 28.9f), new(1.1f, 26.8f), new(-0.1f, 21.5f), new(-0.1f, 13.5f), new(0.1f, 7.5f), new(-0.3f, 1f), new(-0.7f, -1f) };

        static void MakeRace(Player player, Sheru sheru, AutoRickshaw auto, Keeper keeper)
        {
            var root = Child("Race", _cast);
            var r = root.gameObject.AddComponent<MissionRace>();
            r.player = player; r.sheru = sheru; r.auto = auto; r.keeper = keeper;
            r.way = RaceWay.Select(v => new Vector3(v.x, 0, v.y)).ToArray();
            r.start = Child("Start", root, Ground(0.95f, 0.2f));

            // a line of chalk, strewn by hand, lying on the ground
            r.line = Child("Line", root, Ground(0.3f, 0.75f));
            const int N = 20;
            var random = new System.Random(4);
            float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
            var v = new Vector3[2 * N + 2]; var ix = new List<int>();
            for (int i = 0; i <= N; i++)
                for (int k = 0; k < 2; k++)
                {
                    float x = r.line.position.x + (i / (float)N - 0.5f) * 3.3f, z = r.line.position.z + (k == 0 ? -1 : 1) * (i is 0 or N ? 0.012f : R(0.035f, 0.07f));
                    v[2 * i + k] = Ground(x, z) + Vector3.up * 0.012f - r.line.position;
                    if (i < N && k == 0) ix.AddRange(new[] { 2 * i, 2 * i + 1, 2 * i + 2, 2 * i + 1, 2 * i + 3, 2 * i + 2 });
                }
            var chalk = new Mesh { vertices = v, triangles = ix.ToArray(), normals = Enumerable.Repeat(Vector3.up, v.Length).ToArray(), uv = new Vector2[v.Length] };
            Draw("Chalk", r.line, WorldBuilder.Keep(chalk, "race_line"), MaterialBuilder.Get("chalk"));
            Mark(r.line, "race_line", 1.3f);

            // a red pennant on a bamboo stick
            r.flag = Child("Flag", root, Ground(0.2f, 27.6f));
            const float High = 2.75f;
            const int Sides = 7;
            v = new Vector3[2 * Sides + 2]; var n = new Vector3[v.Length]; ix.Clear();
            for (int i = 0; i <= Sides; i++)
            {
                float a = i * Mathf.PI * 2f / Sides;
                n[2 * i] = n[2 * i + 1] = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                v[2 * i] = n[2 * i] * 0.026f + Vector3.down * 0.05f; v[2 * i + 1] = n[2 * i] * 0.019f + Vector3.up * High;
                if (i < Sides) ix.AddRange(new[] { 2 * i, 2 * i + 1, 2 * i + 2, 2 * i + 1, 2 * i + 3, 2 * i + 2 });
            }
            var stick = Draw("Stick", r.flag, WorldBuilder.Keep(new Mesh { vertices = v, triangles = ix.ToArray(), normals = n, uv = new Vector2[v.Length] }, "race_stick"), MaterialBuilder.Get("flag_stick"));
            stick.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;
            const int Long = 9;
            v = new Vector3[2 * Long + 2]; ix.Clear();
            for (int i = 0; i <= Long; i++)
            {
                float t = i / (float)Long, half = 0.30f * (1f - 0.94f * t), wave = 0.055f * Mathf.Sin(t * 7f) * t;
                v[2 * i] = new Vector3(t * 1.05f, -half - 0.10f * t, wave); v[2 * i + 1] = new Vector3(t * 1.05f, half - 0.10f * t, wave);
                if (i < Long) ix.AddRange(new[] { 2 * i, 2 * i + 1, 2 * i + 2, 2 * i + 1, 2 * i + 3, 2 * i + 2 });
            }
            var cloth = new Mesh { vertices = v, triangles = ix.ToArray(), uv = new Vector2[v.Length] };
            cloth.RecalculateNormals();
            r.cloth = Draw("Cloth", r.flag, WorldBuilder.Keep(cloth, "race_cloth"), MaterialBuilder.Get("flag_cloth"));
            r.cloth.localPosition = new Vector3(0, High - 0.36f, 0);
            r.cloth.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.TwoSided;
            Mark(r.flag, "race_flag", 3f);
        }

        /// what he says to himself, and the places he has something to say about
        static void MakeChatter(Player player, AutoRickshaw auto)
        {
            var root = Child("Chatter", _cast);
            var c = root.gameObject.AddComponent<Chatter>();
            c.player = player; c.auto = auto;
            c.places = new[] { ("found_tank", new Vector2(Stops[1].x, Stops[1].y)), ("found_haat", new Vector2(Layout.Market.x, Layout.Market.z)) }
                .Select(x => { var t = Child(x.Item1, root); t.position = Ground(x.Item2.x, x.Item2.y); return t; }).ToArray();
        }

        static Hud MakeHud(Player p)
        {
            const string dir = "Assets/_Game/UI/";
            var file = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Game/Fonts/Rajdhani-SemiBold.ttf");
            var font = AssetDatabase.LoadAssetAtPath<FontAsset>(dir + "Rajdhani.asset");
            if (!font)
            {
                font = FontAsset.CreateFontAsset(file, 64, 7, GlyphRenderMode.SDFAA, 1024, 512, AtlasPopulationMode.Dynamic, true);
                font.name = "Rajdhani";
                AssetDatabase.CreateAsset(font, dir + "Rajdhani.asset");
                font.atlasTexture.name = "Rajdhani atlas"; font.material.name = "Rajdhani";
                AssetDatabase.AddObjectToAsset(font.atlasTexture, font);
                AssetDatabase.AddObjectToAsset(font.material, font);
                font.TryAddCharacters(string.Concat(Enumerable.Range(32, 95).Select(i => (char)i)) + "₹", out string missing);
                if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("CAST the font has no " + missing);
                EditorUtility.SetDirty(font);
            }
            const int big = 200;
            string letters = string.Concat(Enumerable.Range(32, 95).Select(i => (char)i)) + "₹";
            file.RequestCharactersInTexture(letters, big);
            var wide = letters.Select(c => file.GetCharacterInfo(c, out var i, big) ? i.advance / (float)big : 0.55f).ToArray();

            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(dir + "Screen.asset");
            if (!panel) { panel = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(panel, dir + "Screen.asset"); }
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(dir + "Sapuwa.tss");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 1f;                                         // the canvas is always 1080 high
            EditorUtility.SetDirty(panel);
            var o = Child("Screen", _cast).gameObject;
            o.AddComponent<UIDocument>().panelSettings = panel;
            var h = o.AddComponent<Hud>();
            h.player = p; h.font = font; h.advances = wide;
            h.portraits = Portraits.All();
            return h;
        }
    }

    /// <summary>Makes lighter versions of a mesh with bones and face shapes. Every point that stays keeps all it had.</summary>
    public static class Lighter
    {
        /// without the triangles that lie wholly below this height
        public static Mesh Cut(Mesh m, Matrix4x4 toWorld, float y)
        {
            var c = Object.Instantiate(m);
            var v = m.vertices.Select(p => toWorld.MultiplyPoint3x4(p).y).ToArray();
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var t = m.GetTriangles(s);
                var keep = new List<int>(t.Length);
                for (int k = 0; k < t.Length; k += 3)
                    if (v[t[k]] >= y || v[t[k + 1]] >= y || v[t[k + 2]] >= y) { keep.Add(t[k]); keep.Add(t[k + 1]); keep.Add(t[k + 2]); }
                c.SetTriangles(keep, s);
            }
            return Pack(c, Enumerable.Range(0, c.subMeshCount).Select(s => c.GetTriangles(s)).ToArray());
        }

        /// one mesh for each share of the triangles
        public static Mesh[] Levels(Mesh m, float[] shares)
        {
            var w = Object.Instantiate(m);
            MeshLodUtility.GenerateMeshLods(w, -1);
            long all = Enumerable.Range(0, m.subMeshCount).Sum(s => (long)m.GetIndexCount(s));
            var made = new List<(int[][] ix, long n)>();
            for (int l = 0; l < Mathf.Max(w.lodCount, 1); l++)
            {
                var ix = Enumerable.Range(0, w.subMeshCount).Select(s => w.lodCount > 1 ? w.GetTriangles(s, l, true) : w.GetTriangles(s)).ToArray();
                made.Add((ix, ix.Sum(i => (long)i.Length)));
            }
            Debug.Log($"CAST levels of {m.name}: " + string.Join(", ", made.Select(x => x.n / 3)));
            var r = shares.Select(k => Pack(m, made.OrderBy(x => Mathf.Abs(Mathf.Log(x.n / (all * k)))).First().ix)).ToArray();
            Object.DestroyImmediate(w);
            return r;
        }

        /// only the points these triangles use
        static Mesh Pack(Mesh m, int[][] ix)
        {
            var map = new int[m.vertexCount];
            System.Array.Fill(map, -1);
            var use = new List<int>();
            foreach (var t in ix) foreach (int i in t) if (map[i] < 0) { map[i] = use.Count; use.Add(i); }
            T[] Of<T>(T[] a) => a.Length == 0 ? a : use.Select(i => a[i]).ToArray();
            var o = new Mesh { name = m.name };
            o.vertices = Of(m.vertices); o.normals = Of(m.normals); o.tangents = Of(m.tangents); o.uv = Of(m.uv);
            o.boneWeights = Of(m.boneWeights); o.bindposes = m.bindposes;
            o.subMeshCount = ix.Length;
            for (int s = 0; s < ix.Length; s++) o.SetTriangles(ix[s].Select(i => map[i]).ToArray(), s);
            Vector3[] dv = new Vector3[m.vertexCount], dn = new Vector3[m.vertexCount], dt = new Vector3[m.vertexCount];
            for (int b = 0; b < m.blendShapeCount; b++)
                for (int f = 0; f < m.GetBlendShapeFrameCount(b); f++)
                {
                    m.GetBlendShapeFrameVertices(b, f, dv, dn, dt);
                    string n = m.GetBlendShapeName(b);
                    o.AddBlendShapeFrame(n[(n.LastIndexOf('.') + 1)..], m.GetBlendShapeFrameWeight(b, f), Of(dv), Of(dn), Of(dt));
                }
            o.RecalculateBounds();
            return o;
        }
    }
}
