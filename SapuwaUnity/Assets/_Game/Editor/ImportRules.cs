using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Sapuwa.EditorTools
{
    /// <summary>
    /// Every file under Assets/_Game is imported by these rules, so nobody has to set compression, mipmaps or
    /// loops by hand. Replace a model, a picture or a voice and it arrives with phone settings.
    /// </summary>
    public class ImportRules : AssetPostprocessor
    {
        /// sounds are imported so that the editor can read them; only VoiceFitter wants that, for a moment
        public static bool Readable;

        const string Root = "Assets/_Game/";
        static readonly string[] PlayOnce = { "sit_down", "stand_up", "use", "greet", "give", "laugh", "throw" };

        public override uint GetVersion() => 10;
        bool Ours => assetPath.StartsWith(Root);
        string FileName => Path.GetFileNameWithoutExtension(assetPath);

        void OnPreprocessTexture()
        {
            if (!Ours) return;
            var t = (TextureImporter)assetImporter;
            if (assetPath.Contains("/Scenes/")) { Baked(t); return; }
            string n = FileName;
            bool normal = n.EndsWith("_Normal") || n.EndsWith("_nor");
            bool mask = n.EndsWith("_Mask");
            bool sky = assetPath.EndsWith(".hdr");
            bool character = assetPath.Contains("/Characters/");
            bool ui = assetPath.Contains("/UI/");

            t.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            t.sRGBTexture = !normal && !mask && !sky;
            t.mipmapEnabled = !ui;
            t.streamingMipmaps = !ui && !sky;
            t.anisoLevel = assetPath.Contains("/Ground/") || n.StartsWith("roof_") ? 4 : 1;
            t.npotScale = TextureImporterNPOTScale.ToNearest;
            t.isReadable = false;
            if (sky)
            {
                t.textureShape = TextureImporterShape.TextureCube;
                t.generateCubemap = TextureImporterGenerateCubemap.Cylindrical;
            }
            bool photos = n == "far_trees_BaseColor";              // 32 pictures of trees in one: 512 pixels for each
            bool cutout = photos || IsFoliage(n);
            if (cutout)
            {
                // without this, leaves get thinner and flicker the further away they are
                t.alphaIsTransparency = true;
                t.mipMapsPreserveCoverage = true;
                t.alphaTestReferenceValue = photos ? 0.45f : 0.4f;
            }
            if (photos) { t.streamingMipmaps = false; t.wrapMode = TextureWrapMode.Clamp; }
            int size = character ? n.StartsWith("Dadaji") ? 1024 : 2048 : sky ? 1024 : mask ? 512 : 1024;
            if (n.Contains("Eyes")) size = 512;
            if (assetPath.Contains("/UI/Faces/")) { size = 256; t.wrapMode = TextureWrapMode.Clamp; }
            if (n is "ludo_board_BaseColor" or "bazaar_BaseColor") size = 2048;
            if (photos) size = 4096;
            t.maxTextureSize = size;
            // the finest packing for all that the eye sees; only how rough something is may be coarser
            t.textureCompression = mask && !character ? TextureImporterCompression.Compressed : TextureImporterCompression.CompressedHQ;
            var a = t.GetPlatformTextureSettings("Android");
            a.overridden = true;
            a.maxTextureSize = size;
            a.compressionQuality = mask ? 50 : 100;
            a.format = sky ? TextureImporterFormat.ASTC_HDR_6x6
                : photos || mask && !character ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_4x4;
            t.SetPlatformTextureSettings(a);
        }

        /// The baked light belongs to Unity: it is brighter than white. Packed like an ordinary picture everything above white was
        /// cut off on the phone, and houses and ground came out pale and without shade.
        void Baked(TextureImporter t)
        {
            bool light = assetPath.EndsWith("_light.exr");
            if (light) t.textureType = TextureImporterType.Lightmap;
            else if (assetPath.EndsWith("_shadowmask.png")) t.textureType = TextureImporterType.Shadowmask;
            t.maxTextureSize = 2048;
            t.textureCompression = TextureImporterCompression.CompressedHQ;
            var a = t.GetPlatformTextureSettings("Android");
            a.overridden = false;                                  // Unity takes the format that fits the light: ProjectSetup asks for the full range
            t.SetPlatformTextureSettings(a);
        }

        /// after a change of the rule above: only the three baked files, not every picture
        public static void BakedAgain()
        {
            foreach (string f in Directory.GetFiles(Root + "Scenes", "*.*", SearchOption.AllDirectories))
                if (f.EndsWith(".exr") || f.EndsWith(".png")) AssetDatabase.ImportAsset(f, ImportAssetOptions.ForceUpdate);
        }

        public static bool IsFoliage(string n) =>
            n is "bamboo_leaves_BaseColor" or "banana_leaf_BaseColor" or "bicycle_spokes_BaseColor" or "grass_short_BaseColor"
                or "grass_tall_BaseColor" or "hay_BaseColor" or "palm_BaseColor" or "tree_leaves_BaseColor" or "babul_leaves_BaseColor";

        void OnPreprocessModel()
        {
            if (!Ours) return;
            var m = (ModelImporter)assetImporter;
            bool character = assetPath.Contains("/Characters/");
            m.useFileScale = true;
            m.globalScale = 1f;
            m.importCameras = m.importLights = m.importVisibility = false;
            m.preserveHierarchy = true;
            m.sortHierarchyByName = false;
            bool goods = assetPath.Contains("Bazaar_Goods") || assetPath.Contains("Laddoo_Box");      // Bholu eats them one by one: the last triangles go first
            m.isReadable = assetPath.Contains("dadaji") || goods;  // CastBuilder cuts lighter versions out of Dadaji
            m.weldVertices = true;
            m.optimizeMeshPolygons = m.optimizeMeshVertices = !goods;
            m.importNormals = ModelImporterNormals.Import;
            m.importTangents = ModelImporterTangents.CalculateMikk;
            m.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            m.materialLocation = ModelImporterMaterialLocation.InPrefab;
            if (character)
            {
                m.animationType = ModelImporterAnimationType.Generic;
                m.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                m.optimizeGameObjects = false;                    // hands, feet and face are moved by code
                m.importBlendShapes = assetPath.Contains("sapuwa") || assetPath.Contains("sheru") || assetPath.Contains("dadaji");
                m.importBlendShapeNormals = ModelImporterNormals.Import;
                m.importAnimation = true;
                m.resampleCurves = true;
                m.animationCompression = ModelImporterAnimationCompression.Optimal;
                m.animationRotationError = 0.2f;
                m.animationPositionError = 0.2f;
                m.animationScaleError = 0.5f;
                m.meshCompression = ModelImporterMeshCompression.Off;
                m.skinWeights = ModelImporterSkinWeights.Standard; // four bones
                return;
            }
            m.animationType = ModelImporterAnimationType.None;
            m.importAnimation = false;
            m.importBlendShapes = false;
            m.meshCompression = ModelImporterMeshCompression.Low;
            string n = FileName;
            bool lightmapped = assetPath.Contains("/Houses/") || n is "Paan_Shop_Open" or "Water_Tank";
            m.generateSecondaryUV = lightmapped;
            m.secondaryUVMarginMethod = ModelImporterSecondaryUVMarginMethod.Calculate;
            m.secondaryUVMinLightmapResolution = 12;
            m.secondaryUVMinObjectScale = 1;
            // simpler versions for the distance, made by Unity itself
            m.generateMeshLods = n is "Thela" or "Tree_Babul" or "Autorickshaw" or "Auto_Drive" or "Hay_Stack" or "Bicycle"
                or "Hand_Pump" or "Tea_Boiler" or "House_Thatched" or "Matka" or "Jute_Sack" or "Letter_Box" or "Shop_Goods";
        }

        /// "BullRig|Bull_Walk" becomes "walk"; all loop except the three that are played once
        void OnPreprocessAnimation()
        {
            if (!Ours) return;
            var m = (ModelImporter)assetImporter;
            var clips = m.defaultClipAnimations;
            foreach (var c in clips)
            {
                c.name = c.name.Split('|').Last().Replace("Bull_", "").ToLowerInvariant();
                c.loopTime = !PlayOnce.Contains(c.name);
                c.keepOriginalOrientation = c.keepOriginalPositionXZ = c.keepOriginalPositionY = true;
            }
            m.clipAnimations = clips;
        }

        /// The files also hold a curve for every face shape, always zero. The Animator would wipe the face with them in every
        /// frame, so a look would vanish as soon as it stands still. The face belongs to the code.
        void OnPostprocessAnimation(GameObject root, AnimationClip clip)
        {
            if (!Ours) return;
            foreach (var b in AnimationUtility.GetCurveBindings(clip))
                if (b.propertyName.StartsWith("blendShape")) AnimationUtility.SetEditorCurve(clip, b, null);
        }

        /// after a change of these rules that concerns only the characters: imports them again, and not every picture
        public static void Characters()
        {
            foreach (string f in Directory.GetFiles(Root + "Art/Characters", "*.fbx", SearchOption.AllDirectories)) AssetDatabase.ImportAsset(f, ImportAssetOptions.ForceUpdate);
        }

        void OnPreprocessAudio()
        {
            if (!Ours) return;
            var a = (AudioImporter)assetImporter;
            var s = a.defaultSampleSettings;
            bool voice = assetPath.Contains("/voice/");
            bool loop = FileName is "birds" or "auto_engine" or "water_loop";
            a.forceToMono = true;
            a.loadInBackground = voice || FileName == "birds";
            s.compressionFormat = voice || loop ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            s.loadType = FileName == "birds" ? AudioClipLoadType.Streaming
                : voice || loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.quality = voice ? 0.6f : 0.5f;
            s.preloadAudioData = !voice && FileName != "birds";
            if (Readable) { a.loadInBackground = false; s.loadType = AudioClipLoadType.DecompressOnLoad; s.preloadAudioData = true; }
            a.defaultSampleSettings = s;
        }
    }
}
