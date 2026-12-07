#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Pipeline maestro de importación, rigging Humanoid, materiales URP PBR diferenciados,
/// ensamblado de Prefabs reales y limpieza de escenas para "La Bicicleta de los Huancas".
/// </summary>
public static class AndeanAssetPipelineEditor
{
    const string PrefabCharDir = "Assets/Resources/Prefabs/Personajes";
    const string PrefabBikeDir = "Assets/Resources/Prefabs/Bikes";
    const string PrefabEnvDir  = "Assets/Resources/Prefabs/Entorno";
    const string PrefabMiniDir = "Assets/Resources/Prefabs/Minijuegos";
    const string PrefabItemDir = "Assets/Resources/Prefabs/Items";
    const string MatCharDir    = "Assets/Materials/Personajes";
    const string MatStyDir     = "Assets/Materials/Stylized";

    [MenuItem("Juego/Ejecutar Pipeline Completo de Prefabs y Escenas")]
    public static void BuildAllPrefabsAndScenes()
    {
        EnsureDirectories();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        ConfigureTextures();
        Avatar ch31Avatar = ConfigureCharactersAndAnimations();
        AnimatorController ctrl = BuildAnimatorController();
        var envMats = BuildStylizedEnvironmentMaterials();
        BuildCharacterPrefabs(ctrl, envMats);
        BuildBikePrefabs(envMats);
        BuildWorldAndItemPrefabs(envMats);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        // Reconstruir escenas con los nuevos Prefabs
        Nivel2SceneBuilder.CreateFromBatch();
        CleanLegacyMapaJugableScene();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Debug.Log("[AndeanAssetPipelineEditor] Pipeline completo finalizado con éxito.");
    }

    static void EnsureDirectories()
    {
        string[] dirs =
        {
            PrefabCharDir, PrefabBikeDir, PrefabEnvDir, PrefabMiniDir, PrefabItemDir,
            MatCharDir, MatStyDir, "Assets/Resources/Materials"
        };
        foreach (var d in dirs)
        {
            if (!Directory.Exists(d)) Directory.CreateDirectory(d);
        }
    }

    static void ConfigureTextures()
    {
        string[] texDirs =
        {
            "Assets/Personajes/Textures",
            "Assets/Materials/Stylized/Textures",
            "Assets/Resources/Textures/Terrain"
        };
        foreach (var dir in texDirs)
        {
            if (!Directory.Exists(dir)) continue;
            foreach (var file in Directory.GetFiles(dir, "*.png"))
            {
                string assetPath = file.Replace("\\", "/");
                var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (imp == null) continue;

                bool changed = false;
                string lower = assetPath.ToLowerInvariant();
                if (lower.EndsWith("_normal.png") || lower.EndsWith("_n.png"))
                {
                    if (imp.textureType != TextureImporterType.NormalMap)
                    {
                        imp.textureType = TextureImporterType.NormalMap;
                        changed = true;
                    }
                }
                else
                {
                    if (imp.textureType != TextureImporterType.Default)
                    {
                        imp.textureType = TextureImporterType.Default;
                        changed = true;
                    }
                    if (lower.EndsWith("_specular.png") && imp.sRGBTexture)
                    {
                        imp.sRGBTexture = false;
                        changed = true;
                    }
                    if (lower.Contains("hair") && !imp.alphaIsTransparency)
                    {
                        imp.alphaIsTransparency = true;
                        changed = true;
                    }
                }
                if (assetPath.Contains("Cordillera_"))
                {
                    if (imp.wrapModeU != TextureWrapMode.Repeat || imp.wrapModeV != TextureWrapMode.Clamp)
                    {
                        imp.wrapModeU = TextureWrapMode.Repeat;
                        imp.wrapModeV = TextureWrapMode.Clamp;
                        changed = true;
                    }
                }
                else if (assetPath.Contains("Terrain_"))
                {
                    if (imp.wrapMode != TextureWrapMode.Repeat)
                    {
                        imp.wrapMode = TextureWrapMode.Repeat;
                        changed = true;
                    }
                    if (imp.anisoLevel < 4)
                    {
                        imp.anisoLevel = 4;
                        changed = true;
                    }
                }
                if (imp.maxTextureSize > 2048)
                {
                    imp.maxTextureSize = 2048;
                    changed = true;
                }
                if (changed) imp.SaveAndReimport();
            }
        }
    }

    static Avatar ConfigureCharactersAndAnimations()
    {
        string[] charModels =
        {
            "Assets/Personajes/Ch31_nonPBR.fbx",
            "Assets/Personajes/Ch41_nonPBR.fbx",
            "Assets/Personajes/Peasant Girl.fbx"
        };

        Avatar ch31Avatar = null;
        foreach (var path in charModels)
        {
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) continue;
            bool need = imp.animationType != ModelImporterAnimationType.Human ||
                        imp.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel;
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.materialImportMode = ModelImporterMaterialImportMode.None;
            if (need) imp.SaveAndReimport();
            else imp.SaveAndReimport();

            if (path.Contains("Ch31"))
            {
                foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (obj is Avatar av && av.isHuman && av.isValid)
                    {
                        ch31Avatar = av;
                        break;
                    }
                }
            }
        }

        string[] animPaths =
        {
            "Assets/Personajes/Animations/Anim_Idle_Breathing.fbx",
            "Assets/Personajes/Animations/Anim_Walk_Andean.fbx",
            "Assets/Personajes/Animations/Anim_Cycling_Pedal.fbx",
            "Assets/Personajes/Animations/Anim_Festival_Cheer.fbx"
        };

        foreach (var path in animPaths)
        {
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) continue;
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            imp.sourceAvatar = ch31Avatar;
            imp.importAnimation = true;
            imp.SaveAndReimport();

            var clips = imp.defaultClipAnimations;
            if (clips != null && clips.Length > 0)
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    clips[i].loopTime = true;
                    clips[i].lockRootRotation = true;
                    clips[i].lockRootHeightY = true;
                    clips[i].lockRootPositionXZ = true;
                    clips[i].keepOriginalOrientation = true;
                    clips[i].keepOriginalPositionY = true;
                    clips[i].keepOriginalPositionXZ = true;
                }
                imp.clipAnimations = clips;
                imp.SaveAndReimport();
            }
        }
        return ch31Avatar;
    }

    static AnimationClip LoadClipFromFbx(string path)
    {
        foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                return clip;
        }
        return null;
    }

    static AnimatorController BuildAnimatorController()
    {
        string ctrlPath = PrefabCharDir + "/Ctrl_AndeanCharacter.controller";
        if (File.Exists(ctrlPath)) AssetDatabase.DeleteAsset(ctrlPath);

        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        ctrl.AddParameter("AnimState", AnimatorControllerParameterType.Int);
        var speedParam = new AnimatorControllerParameter
        {
            name = "AnimSpeed",
            type = AnimatorControllerParameterType.Float,
            defaultFloat = 1f
        };
        ctrl.AddParameter(speedParam);

        var rootSm = ctrl.layers[0].stateMachine;
        var idleClip  = LoadClipFromFbx("Assets/Personajes/Animations/Anim_Idle_Breathing.fbx");
        var walkClip  = LoadClipFromFbx("Assets/Personajes/Animations/Anim_Walk_Andean.fbx");
        var cycleClip = LoadClipFromFbx("Assets/Personajes/Animations/Anim_Cycling_Pedal.fbx");
        var cheerClip = LoadClipFromFbx("Assets/Personajes/Animations/Anim_Festival_Cheer.fbx");

        var stIdle  = rootSm.AddState("Idle");  stIdle.motion  = idleClip;
        var stWalk  = rootSm.AddState("Walk");  stWalk.motion  = walkClip;  stWalk.speedParameterActive = true; stWalk.speedParameter = "AnimSpeed";
        var stCycle = rootSm.AddState("Cycle"); stCycle.motion = cycleClip; stCycle.speedParameterActive = true; stCycle.speedParameter = "AnimSpeed";
        var stCheer = rootSm.AddState("Cheer"); stCheer.motion = cheerClip;
        rootSm.defaultState = stIdle;

        void AddStateTrans(AnimatorState dst, int stateVal)
        {
            var t = rootSm.AddAnyStateTransition(dst);
            t.canTransitionToSelf = false;
            t.hasExitTime = false;
            t.duration = 0.14f;
            t.AddCondition(AnimatorConditionMode.Equals, stateVal, "AnimState");
        }
        AddStateTrans(stIdle, 0);
        AddStateTrans(stWalk, 1);
        AddStateTrans(stCycle, 2);
        AddStateTrans(stCheer, 3);

        EditorUtility.SetDirty(ctrl);
        return ctrl;
    }

    static Shader LitShader => Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

    static Material CreateOrUpdateMatAsset(
        string assetPath, Color baseColor,
        string albedoPath = null, string normalPath = null, string specPath = null,
        float metallic = 0.05f, float smoothness = 0.35f,
        Vector2? tiling = null, bool alphaClipHair = false, Color? emission = null,
        bool doubleSided = false)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
        if (mat == null)
        {
            mat = new Material(LitShader);
            AssetDatabase.CreateAsset(mat, assetPath);
        }
        else
        {
            mat.shader = LitShader;
        }

        mat.color = baseColor;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);

        if (!string.IsNullOrEmpty(albedoPath))
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            if (tex != null)
            {
                mat.mainTexture = tex;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            }
        }
        if (tiling.HasValue)
        {
            mat.mainTextureScale = tiling.Value;
            if (mat.HasProperty("_BaseMap")) mat.SetTextureScale("_BaseMap", tiling.Value);
        }
        if (!string.IsNullOrEmpty(normalPath))
        {
            var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            if (nrm != null && mat.HasProperty("_BumpMap"))
            {
                mat.EnableKeyword("_NORMALMAP");
                mat.SetTexture("_BumpMap", nrm);
                if (tiling.HasValue) mat.SetTextureScale("_BumpMap", tiling.Value);
            }
        }
        if (!string.IsNullOrEmpty(specPath))
        {
            var spc = AssetDatabase.LoadAssetAtPath<Texture2D>(specPath);
            if (spc != null && mat.HasProperty("_MetallicGlossMap"))
                mat.SetTexture("_MetallicGlossMap", spc);
        }

        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);

        if (alphaClipHair)
        {
            mat.EnableKeyword("_ALPHATEST_ON");
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 1f);
            if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", 0.35f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f); // Double sided!
            mat.renderQueue = 2450;
        }
        else
        {
            mat.DisableKeyword("_ALPHATEST_ON");
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", doubleSided ? 0f : 2f);
            mat.renderQueue = -1;
        }

        if (emission.HasValue && mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emission.Value);
        }

        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Dictionary<string, Material> BuildStylizedEnvironmentMaterials()
    {
        var d = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase);
        const string T = "Assets/Materials/Stylized/Textures/";

        Material Env(string key, Color col, string texPrefix = null, float metal = 0.04f, float smooth = 0.32f, Vector2? tile = null, Color? emit = null, bool doubleSided = false)
        {
            string alb = texPrefix != null ? $"{T}{texPrefix}_D.png" : null;
            string nrm = texPrefix != null && File.Exists($"{T}{texPrefix}_N.png") ? $"{T}{texPrefix}_N.png" : null;
            var m = CreateOrUpdateMatAsset($"{MatStyDir}/{key}.mat", col, alb, nrm, null, metal, smooth, tile, false, emit, doubleSided);
            d[key] = m;
            return m;
        }

        // MTB Materials
        Env("Mat_MTB_Frame",         new Color(0.14f, 0.48f, 0.94f), null, 0.72f, 0.80f);
        Env("Mat_MTB_Frame_Red",     new Color(0.90f, 0.20f, 0.16f), null, 0.72f, 0.80f);
        Env("Mat_MTB_Frame_Copper",  new Color(0.84f, 0.52f, 0.16f), null, 0.74f, 0.78f);
        Env("Mat_MTB_Accent",        new Color(0.98f, 0.78f, 0.16f), null, 0.65f, 0.74f);
        Env("Mat_MTB_Accent_Cyan",   new Color(0.14f, 0.86f, 0.80f), null, 0.65f, 0.74f);
        Env("Mat_MTB_TireRubber",    new Color(0.11f, 0.11f, 0.12f), null, 0.04f, 0.18f);
        Env("Mat_MTB_RimAlloy",      new Color(0.18f, 0.20f, 0.23f), null, 0.85f, 0.72f);
        Env("Mat_MTB_Chrome",        new Color(0.90f, 0.92f, 0.95f), null, 0.94f, 0.88f);
        Env("Mat_MTB_DarkMetal",     new Color(0.22f, 0.23f, 0.26f), null, 0.82f, 0.58f);
        Env("Mat_MTB_DiscSteel",     new Color(0.78f, 0.80f, 0.84f), null, 0.92f, 0.76f);
        Env("Mat_MTB_SaddleLeather", new Color(0.18f, 0.15f, 0.14f), null, 0.04f, 0.40f);
        Env("Mat_MTB_Grips",         new Color(0.14f, 0.14f, 0.16f), null, 0.02f, 0.14f);
        Env("Mat_MTB_Headlight",     new Color(1.00f, 0.92f, 0.65f), null, 0.10f, 0.88f, null, new Color(1.0f, 0.92f, 0.60f) * 2.5f);

        // Architecture, Terrain, Nature & Fiesta Materials
        Env("Mat_Env_Adobe",         new Color(0.94f, 0.84f, 0.70f), "Tex_AdobeWall",      0.00f, 0.16f);
        Env("Mat_Env_AdobeCream",    new Color(0.98f, 0.94f, 0.86f), "Tex_AdobeWall",      0.00f, 0.16f);
        Env("Mat_Env_Terracotta",    new Color(0.94f, 0.90f, 0.86f), "Tex_TerracottaRoof", 0.02f, 0.28f);
        Env("Mat_Env_Stone",         new Color(0.94f, 0.92f, 0.88f), "Tex_AndeanStone",    0.04f, 0.22f);
        Env("Mat_Env_Wood",          new Color(0.94f, 0.90f, 0.86f), "Tex_AgedWood",       0.02f, 0.30f);
        Env("Mat_Env_Aguayo",        Color.white,                    "Tex_AguayoStripes",  0.02f, 0.20f, new Vector2(1.5f, 1.5f), doubleSided: true);
        Env("Mat_Env_Bronze",        new Color(0.96f, 0.76f, 0.20f), null,                 0.86f, 0.74f);
        Env("Mat_Env_Iron",          new Color(0.20f, 0.21f, 0.24f), null,                 0.85f, 0.56f);
        Env("Mat_Env_Silver",        new Color(0.84f, 0.86f, 0.90f), null,                 0.90f, 0.78f);
        Env("Mat_Env_GlassWarm",     new Color(1.00f, 0.86f, 0.44f), null,                 0.05f, 0.85f, null, new Color(1.0f, 0.82f, 0.38f) * 2.2f);
        Env("Mat_Env_Water",         new Color(0.18f, 0.62f, 0.88f), null,                 0.10f, 0.92f);
        Env("Mat_Env_Rubber",        new Color(0.12f, 0.12f, 0.13f), null,                 0.04f, 0.20f);
        Env("Mat_Env_Snow",          new Color(0.95f, 0.97f, 1.00f), null,                 0.02f, 0.52f);
        Env("Mat_Env_Mountain",      new Color(0.86f, 0.74f, 0.60f), "Tex_AndeanStone",    0.02f, 0.18f);
        Env("Mat_Env_Foliage",       new Color(0.76f, 0.84f, 0.66f), "Tex_GrassFoliage",   0.00f, 0.22f);
        Env("Mat_Env_IchuGrass",     new Color(0.82f, 0.68f, 0.24f), "Tex_GrassFoliage",   0.00f, 0.20f);
        Env("Mat_Env_Cactus",        new Color(0.28f, 0.44f, 0.24f), null,                 0.00f, 0.14f);

        // Festive & Cultural Colors
        Env("Mat_Fest_Purple",       new Color(0.36f, 0.14f, 0.58f), "Tex_AguayoStripes",  0.02f, 0.24f, doubleSided: true);
        Env("Mat_Fest_Turquoise",    new Color(0.14f, 0.78f, 0.88f), null,                 0.15f, 0.58f, doubleSided: true);
        Env("Mat_Fest_Crimson",      new Color(0.88f, 0.18f, 0.26f), null,                 0.10f, 0.45f, doubleSided: true);
        Env("Mat_Fest_Emerald",      new Color(0.18f, 0.72f, 0.36f), null,                 0.10f, 0.45f, doubleSided: true);
        Env("Mat_Zampona_Cana",      new Color(0.88f, 0.74f, 0.40f), "Tex_AgedWood",       0.02f, 0.45f);
        Env("Mat_Zampona_Hilo",      new Color(0.88f, 0.18f, 0.24f), null,                 0.00f, 0.25f);

        // Accessories Materials
        Env("Mat_Chullo_Base",       new Color(0.14f, 0.46f, 0.92f), "Tex_AguayoStripes",  0.00f, 0.18f);
        Env("Mat_Chullo_Aguayo",     Color.white,                    "Tex_AguayoStripes",  0.00f, 0.20f);
        Env("Mat_Chullo_Pompon",     new Color(0.98f, 0.80f, 0.16f), null,                 0.00f, 0.18f);
        Env("Mat_Bombin_Fieltro",    new Color(0.38f, 0.25f, 0.18f), null,                 0.00f, 0.20f);
        Env("Mat_Bombin_Cinta",      new Color(0.88f, 0.20f, 0.46f), null,                 0.15f, 0.55f);
        Env("Mat_Sombrero_Fieltro",  new Color(0.58f, 0.46f, 0.35f), null,                 0.00f, 0.20f);
        Env("Mat_Sombrero_Cinta",    Color.white,                    "Tex_AguayoStripes",  0.00f, 0.24f);
        Env("Mat_Charango_Madera",   new Color(0.58f, 0.30f, 0.14f), "Tex_AgedWood",       0.05f, 0.55f);
        Env("Mat_Charango_Tapa",     new Color(0.86f, 0.68f, 0.42f), null,                 0.02f, 0.48f);
        Env("Mat_Charango_Diapason", new Color(0.14f, 0.10f, 0.08f), null,                 0.05f, 0.40f);
        Env("Mat_Estola_Morada",     new Color(0.52f, 0.12f, 0.68f), null,                 0.05f, 0.38f);
        Env("Mat_Cruz_Dorada",       new Color(0.98f, 0.80f, 0.18f), null,                 0.90f, 0.82f);

        // Items Materials
        Env("Mat_Item_PanLaja",      new Color(0.84f, 0.62f, 0.32f), null,                 0.00f, 0.22f);
        Env("Mat_Item_Choclo",       new Color(0.98f, 0.80f, 0.16f), null,                 0.02f, 0.45f);

        // Cordillera 3-Layer Panoramic Horizon Materials
        const string T_Terrain = "Assets/Resources/Textures/Terrain/";
        d["Mat_Cordillera_Near"] = CreateOrUpdateMatAsset($"{MatStyDir}/Mat_Cordillera_Near.mat", Color.white, T_Terrain + "Cordillera_NearFoothills_D.png", null, null, 0f, 0.06f);
        d["Mat_Cordillera_Mid"]  = CreateOrUpdateMatAsset($"{MatStyDir}/Mat_Cordillera_Mid.mat",  Color.white, T_Terrain + "Cordillera_MidRidges_D.png",     null, null, 0f, 0.05f);
        d["Mat_Cordillera_Real"] = CreateOrUpdateMatAsset($"{MatStyDir}/Mat_Cordillera_Real.mat", Color.white, T_Terrain + "Cordillera_RealSnow_D.png",      null, null, 0f, 0.05f);
        return d;
    }

    static Material FindBestStylizedMaterial(string rawName, Dictionary<string, Material> mats)
    {
        if (string.IsNullOrEmpty(rawName)) return mats["Mat_Env_Stone"];
        string clean = rawName;
        int dot = clean.IndexOf('.');
        if (dot > 0) clean = clean.Substring(0, dot);
        if (clean.EndsWith(" (Instance)")) clean = clean.Replace(" (Instance)", "");
        if (mats.TryGetValue(clean, out var exact)) return exact;

        foreach (var kv in mats)
        {
            if (clean.IndexOf(kv.Key, StringComparison.OrdinalIgnoreCase) >= 0 ||
                kv.Key.IndexOf(clean, StringComparison.OrdinalIgnoreCase) >= 0)
                return kv.Value;
        }
        return mats["Mat_Env_Stone"];
    }

    static void BindStylizedMaterials(GameObject root, Dictionary<string, Material> envMats, Dictionary<string, Material> overrides = null)
    {
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            var origs = r.sharedMaterials;
            var rep = new Material[Mathf.Max(1, origs.Length)];
            for (int i = 0; i < rep.Length; i++)
            {
                string mName = (i < origs.Length && origs[i] != null) ? origs[i].name : r.gameObject.name;
                string cleanName = mName.Replace(" (Instance)", "");
                int dot = cleanName.IndexOf('.');
                if (dot > 0) cleanName = cleanName.Substring(0, dot);
                if (overrides != null && (overrides.TryGetValue(cleanName, out var ov) || overrides.TryGetValue(mName, out ov)))
                    rep[i] = ov;
                else
                    rep[i] = FindBestStylizedMaterial(mName, envMats);
            }
            r.sharedMaterials = rep;
        }
    }

    static void AttachAccessoryToBone(
        GameObject charRoot, HumanBodyBones boneId, string accFbxPath,
        Vector3 worldOffsetFromBoneTop, Vector3 extraEuler, Vector3 scaleMul,
        Dictionary<string, Material> envMats, Dictionary<string, Material> matOverrides = null)
    {
        var accAsset = AssetDatabase.LoadAssetAtPath<GameObject>(accFbxPath);
        if (accAsset == null) return;
        var anim = charRoot.GetComponent<Animator>();
        Transform targetBone = anim != null ? anim.GetBoneTransform(boneId) : null;
        if (targetBone == null)
        {
            string hint = boneId == HumanBodyBones.Head ? "head" : (boneId == HumanBodyBones.UpperChest ? "spine2" : "spine");
            foreach (var t in charRoot.GetComponentsInChildren<Transform>(true))
            {
                string tn = t.name.ToLowerInvariant();
                if (tn.EndsWith(hint) || tn.Contains(hint))
                {
                    targetBone = t;
                    if (tn.EndsWith(hint)) break;
                }
            }
        }
        if (targetBone == null)
        {
            Debug.LogWarning($"[AndeanAssetPipelineEditor] Bone {boneId} not found on {charRoot.name} for {accFbxPath}");
            return;
        }

        // Compute top of character mesh in root space BEFORE instantiating accessory so accessory bounds never affect maxY
        float preAttachMaxY = targetBone.position.y + 0.14f;
        if (boneId == HumanBodyBones.Head)
        {
            foreach (var r in charRoot.GetComponentsInChildren<Renderer>(true))
            {
                string rn = r.gameObject.name.ToLowerInvariant();
                if (rn.Contains("hair") || rn.Contains("eyelash")) continue;
                if (r.bounds.max.y > preAttachMaxY) preAttachMaxY = r.bounds.max.y;
            }
        }

        var inst = (GameObject)UnityEngine.Object.Instantiate(accAsset, charRoot.transform, false);
        foreach (var col in inst.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(col);
        BindStylizedMaterials(inst, envMats, matOverrides);

        // Anchor headgear precisely on forehead/crown line
        if (boneId == HumanBodyBones.Head)
        {
            inst.transform.position = new Vector3(targetBone.position.x, preAttachMaxY - 0.085f, targetBone.position.z) + worldOffsetFromBoneTop;
            inst.transform.rotation = Quaternion.Euler(extraEuler);
        }
        else
        {
            inst.transform.position = targetBone.position + worldOffsetFromBoneTop;
            inst.transform.rotation = Quaternion.Euler(extraEuler);
        }

        inst.transform.SetParent(targetBone, true);
        inst.transform.localScale = Vector3.Scale(inst.transform.localScale, scaleMul);
    }

    static void BuildCharacterPrefabs(AnimatorController ctrl, Dictionary<string, Material> envMats)
    {
        const string T = "Assets/Personajes/Textures/";

        // Prebuild shared face/hair/cloth materials per character identity
        var ch31Body   = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch31_Body.mat",   Color.white, T + "Ch31_Diffuse.png", T + "Ch31_Normal.png", T + "Ch31_Specular.png", 0.04f, 0.34f);
        var ch31Hair   = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch31_Hair.mat",   new Color(0.14f, 0.12f, 0.10f), T + "Ch31_Hair.png", null, null, 0.02f, 0.25f, null, true);
        var ch31SweatH = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch31_Sweater_Heleuterio.mat", Color.white, T + "Ch31_Sweater_Heleuterio.png", T + "Ch31_Normal.png", null, 0.04f, 0.30f);
        var ch31SweatT = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch31_Sweater_Tato.mat",       Color.white, T + "Ch31_Sweater_Tato.png",       T + "Ch31_Normal.png", null, 0.04f, 0.30f);
        var ch31SweatR = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch31_Sweater_FestivoRojo.mat",Color.white, T + "Ch31_Sweater_FestivoRojo.png",T + "Ch31_Normal.png", null, 0.04f, 0.30f);
        var ch31SweatO = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch31_Sweater_FestivoOro.mat", Color.white, T + "Ch31_Sweater_FestivoOro.png", T + "Ch31_Normal.png", null, 0.04f, 0.30f);

        var ch31PantsChar  = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch31_Pants_Charcoal.mat", new Color(0.34f, 0.36f, 0.42f), T + "Ch31_Cloth_Base.png", T + "Ch31_Normal.png", null, 0.02f, 0.22f);
        var ch31PantsBrown = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch31_Pants_Brown.mat",    new Color(0.54f, 0.40f, 0.28f), T + "Ch31_Cloth_Base.png", T + "Ch31_Normal.png", null, 0.02f, 0.22f);
        var ch31PantsIndig = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch31_Pants_Indigo.mat",   new Color(0.32f, 0.44f, 0.66f), T + "Ch31_Cloth_Base.png", T + "Ch31_Normal.png", null, 0.02f, 0.22f);

        var ch31CollarGold = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch31_Collar_Gold.mat",   new Color(0.98f, 0.80f, 0.20f), T + "Ch31_Cloth_Base.png", null, null, 0.05f, 0.35f);
        var ch31CollarCrm  = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch31_Collar_Cream.mat",  new Color(0.95f, 0.90f, 0.78f), T + "Ch31_Cloth_Base.png", null, null, 0.04f, 0.32f);
        var ch31ShoeSport  = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch31_Shoes_Sport.mat",   new Color(0.88f, 0.68f, 0.24f), T + "Ch31_Cloth_Base.png", T + "Ch31_Normal.png", null, 0.12f, 0.45f);
        var ch31ShoeDark   = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch31_Shoes_Dark.mat",    new Color(0.24f, 0.22f, 0.22f), T + "Ch31_Cloth_Base.png", T + "Ch31_Normal.png", null, 0.10f, 0.40f);

        var ch41Body   = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch41_Body.mat",       Color.white, T + "Ch41_Diffuse.png", T + "Ch41_Normal.png", T + "Ch41_Specular.png", 0.04f, 0.34f);
        var ch41HairD  = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch41_Hair_Dark.mat",  new Color(0.14f, 0.12f, 0.10f), T + "Ch41_Hair.png", null, null, 0.02f, 0.25f, null, true);
        var ch41HairG  = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch41_Hair_Gray.mat",  new Color(0.56f, 0.54f, 0.52f), T + "Ch41_Hair.png", null, null, 0.02f, 0.25f, null, true);
        var ch41CoatR  = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch41_Coat_Silverio.mat", new Color(0.86f, 0.16f, 0.16f), T + "Ch41_Diffuse.png", T + "Ch41_Normal.png", null, 0.05f, 0.35f);
        var ch41CoatB  = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch41_Coat_Braulio.mat",  new Color(0.80f, 0.54f, 0.30f), T + "Ch41_Diffuse.png", T + "Ch41_Normal.png", null, 0.06f, 0.38f);
        var ch41CoatP  = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch41_Coat_Justino.mat",  new Color(0.28f, 0.28f, 0.34f), T + "Ch41_Diffuse.png", T + "Ch41_Normal.png", null, 0.04f, 0.26f);
        var ch41CoatT  = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch41_Coat_Turq.mat",     new Color(0.14f, 0.68f, 0.72f), T + "Ch41_Diffuse.png", T + "Ch41_Normal.png", null, 0.04f, 0.32f);
        var ch41ShirtT = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch41_Shirt_Turq.mat",    new Color(0.14f, 0.78f, 0.80f), T + "Ch41_Diffuse.png", T + "Ch41_Normal.png", null, 0.02f, 0.28f);
        var ch41ShirtO = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch41_Shirt_Terra.mat",   new Color(0.84f, 0.42f, 0.22f), T + "Ch41_Diffuse.png", T + "Ch41_Normal.png", null, 0.02f, 0.28f);
        var ch41ShirtW = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch41_Shirt_White.mat",   new Color(0.96f, 0.96f, 0.96f), T + "Ch41_Diffuse.png", T + "Ch41_Normal.png", null, 0.02f, 0.30f);
        var ch41PantsI = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch41_Pants_Indigo.mat",  new Color(0.56f, 0.66f, 0.88f), T + "Ch41_Diffuse.png", T + "Ch41_Normal.png", null, 0.03f, 0.24f);
        var ch41PantsO = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch41_Pants_Olive.mat",   new Color(0.62f, 0.58f, 0.44f), T + "Ch41_Diffuse.png", T + "Ch41_Normal.png", null, 0.03f, 0.24f);
        var ch41ShoeB  = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_Ch41_Shoe_Brown.mat",    new Color(0.68f, 0.48f, 0.30f), T + "Ch41_Diffuse.png", T + "Ch41_Normal.png", null, 0.08f, 0.38f);

        var pgTomasa   = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_PG_DonaTomasa.mat",  Color.white, T + "PeasantGirl_Diffuse.png",   T + "PeasantGirl_Normal.png", T + "PeasantGirl_Specular.png", 0.03f, 0.30f);
        var pgMagenta  = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_PG_Magenta.mat",     Color.white, T + "PeasantGirl_Magenta.png",   T + "PeasantGirl_Normal.png", T + "PeasantGirl_Specular.png", 0.03f, 0.30f);
        var pgAzul     = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_PG_Azul.mat",        Color.white, T + "PeasantGirl_Azul.png",      T + "PeasantGirl_Normal.png", T + "PeasantGirl_Specular.png", 0.03f, 0.30f);
        var pgEsmer    = CreateOrUpdateMatAsset($"{MatCharDir}/Mat_PG_Esmeralda.mat",   Color.white, T + "PeasantGirl_Esmeralda.png", T + "PeasantGirl_Normal.png", T + "PeasantGirl_Specular.png", 0.03f, 0.30f);

        var ch31PrefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Personajes/Ch31_nonPBR.fbx");
        var ch41PrefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Personajes/Ch41_nonPBR.fbx");
        var pgPrefabAsset   = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Personajes/Peasant Girl.fbx");

        void SaveCharPrefab(string prefabName, GameObject srcAsset, Dictionary<string, Material> submeshMap, Action<GameObject> attachExtras = null)
        {
            if (srcAsset == null) return;
            var root = (GameObject)UnityEngine.Object.Instantiate(srcAsset);
            root.name = prefabName;
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            foreach (var col in root.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(col);

            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                string rn = r.gameObject.name;
                Material chosen = null;
                foreach (var kv in submeshMap)
                {
                    if (rn.IndexOf(kv.Key, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        chosen = kv.Value;
                        break;
                    }
                }
                if (chosen == null && submeshMap.Count == 1)
                    foreach (var kv in submeshMap) { chosen = kv.Value; break; }
                if (chosen != null)
                {
                    var mats = new Material[Mathf.Max(1, r.sharedMaterials.Length)];
                    for (int i = 0; i < mats.Length; i++) mats[i] = chosen;
                    r.sharedMaterials = mats;
                }
            }

            var anim = root.GetComponent<Animator>();
            if (anim == null) anim = root.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            attachExtras?.Invoke(root);

            PrefabUtility.SaveAsPrefabAsset(root, $"{PrefabCharDir}/{prefabName}.prefab");
            UnityEngine.Object.DestroyImmediate(root);
        }

        // 1. HELEUTERIO (J1 - Ch31 + Azul/Oro + Chullo Azul)
        SaveCharPrefab("Prefab_Heleuterio", ch31PrefabAsset, new Dictionary<string, Material>
        {
            ["Body"] = ch31Body, ["Hair"] = ch31Hair, ["Eyelashes"] = ch31Hair,
            ["Sweater"] = ch31SweatH, ["Collar"] = ch31CollarGold, ["Pants"] = ch31PantsChar, ["Shoes"] = ch31ShoeSport
        }, r => AttachAccessoryToBone(r, HumanBodyBones.Head, "Assets/Models/Stylized/Accessories/Acc_Chullo_Andino.fbx",
            new Vector3(0f, -0.02f, 0f), Vector3.zero, Vector3.one * 1.04f, envMats));

        // 2. SILVERIO (J2 - Ch41 + Carmesí/Turquesa + Chullo Rojo/Turquesa)
        var chulloRedMat = CreateOrUpdateMatAsset($"{MatStyDir}/Mat_Chullo_Silverio.mat", new Color(0.88f, 0.16f, 0.16f), "Assets/Materials/Stylized/Textures/Tex_AguayoStripes_D.png", null, null, 0f, 0.2f);
        SaveCharPrefab("Prefab_Silverio", ch41PrefabAsset, new Dictionary<string, Material>
        {
            ["Body"] = ch41Body, ["Hair"] = ch41HairD, ["Eyelashes"] = ch41HairD,
            ["Coat"] = ch41CoatR, ["Shirt"] = ch41ShirtT, ["Pants"] = ch41PantsI, ["Shoe"] = ch41ShoeB
        }, r => AttachAccessoryToBone(r, HumanBodyBones.Head, "Assets/Models/Stylized/Accessories/Acc_Chullo_Andino.fbx",
            new Vector3(0f, -0.02f, 0f), Vector3.zero, Vector3.one * 1.06f, envMats,
            new Dictionary<string, Material> { ["Mat_Chullo_Base"] = chulloRedMat }));

        // 3. DON BRAULIO (Ch41 - Maestro Mecánico + Sombrero Andino)
        SaveCharPrefab("Prefab_DonBraulio", ch41PrefabAsset, new Dictionary<string, Material>
        {
            ["Body"] = ch41Body, ["Hair"] = ch41HairG, ["Eyelashes"] = ch41HairG,
            ["Coat"] = ch41CoatB, ["Shirt"] = ch41ShirtO, ["Pants"] = ch41PantsO, ["Shoe"] = ch41ShoeB
        }, r => AttachAccessoryToBone(r, HumanBodyBones.Head, "Assets/Models/Stylized/Accessories/Acc_Sombrero_Andino.fbx",
            new Vector3(0f, -0.01f, 0f), Vector3.zero, Vector3.one * 1.08f, envMats));

        // 4. DOÑA TOMASA (Peasant Girl + Bombín Paceño)
        SaveCharPrefab("Prefab_DonaTomasa", pgPrefabAsset, new Dictionary<string, Material>
        {
            ["Peasant"] = pgTomasa
        }, r => AttachAccessoryToBone(r, HumanBodyBones.Head, "Assets/Models/Stylized/Accessories/Acc_Sombrero_Bombin.fbx",
            new Vector3(0f, 0.0f, 0f), new Vector3(-6f, 0f, 0f), Vector3.one * 1.12f, envMats));

        // 5. TATO HUANCA (Ch31 - Juez de Carrera / Aprendiz Mecánico)
        SaveCharPrefab("Prefab_TatoHuanca", ch31PrefabAsset, new Dictionary<string, Material>
        {
            ["Body"] = ch31Body, ["Hair"] = ch31Hair, ["Eyelashes"] = ch31Hair,
            ["Sweater"] = ch31SweatT, ["Collar"] = ch31CollarCrm, ["Pants"] = ch31PantsBrown, ["Shoes"] = ch31ShoeDark
        });

        // 6. PADRE JUSTINO (Ch41 - Sotana Negra + Estola Morada & Cruz Pectoral)
        SaveCharPrefab("Prefab_PadreJustino", ch41PrefabAsset, new Dictionary<string, Material>
        {
            ["Body"] = ch41Body, ["Hair"] = ch41HairG, ["Eyelashes"] = ch41HairG,
            ["Coat"] = ch41CoatP, ["Shirt"] = ch41ShirtW, ["Pants"] = ch41CoatP, ["Shoe"] = ch41ShoeB
        }, r => AttachAccessoryToBone(r, HumanBodyBones.Chest, "Assets/Models/Stylized/Accessories/Acc_Estola_Cruz.fbx",
            new Vector3(0f, 0.06f, 0.05f), Vector3.zero, Vector3.one * 1.15f, envMats));

        // 7. CHOLITAS Y MUJERES DEL PUEBLO
        SaveCharPrefab("Prefab_Cholita_Magenta", pgPrefabAsset, new Dictionary<string, Material> { ["Peasant"] = pgMagenta },
            r => AttachAccessoryToBone(r, HumanBodyBones.Head, "Assets/Models/Stylized/Accessories/Acc_Sombrero_Bombin.fbx", new Vector3(0f, 0f, 0f), new Vector3(-6f, 0f, 0f), Vector3.one * 1.12f, envMats));
        SaveCharPrefab("Prefab_Cholita_Azul", pgPrefabAsset, new Dictionary<string, Material> { ["Peasant"] = pgAzul },
            r => AttachAccessoryToBone(r, HumanBodyBones.Head, "Assets/Models/Stylized/Accessories/Acc_Sombrero_Bombin.fbx", new Vector3(0f, 0f, 0f), new Vector3(-6f, 0f, 0f), Vector3.one * 1.12f, envMats));
        SaveCharPrefab("Prefab_Cholita_Esmeralda", pgPrefabAsset, new Dictionary<string, Material> { ["Peasant"] = pgEsmer },
            r => AttachAccessoryToBone(r, HumanBodyBones.Head, "Assets/Models/Stylized/Accessories/Acc_Sombrero_Bombin.fbx", new Vector3(0f, 0f, 0f), new Vector3(-6f, 0f, 0f), Vector3.one * 1.12f, envMats));

        // 8. MÚSICOS DE LA COMPARSA (4)
        SaveCharPrefab("Prefab_Musico_1", ch31PrefabAsset, new Dictionary<string, Material>
        {
            ["Body"] = ch31Body, ["Hair"] = ch31Hair, ["Eyelashes"] = ch31Hair,
            ["Sweater"] = ch31SweatR, ["Collar"] = ch31CollarGold, ["Pants"] = ch31PantsChar, ["Shoes"] = ch31ShoeDark
        }, r => {
            AttachAccessoryToBone(r, HumanBodyBones.Head, "Assets/Models/Stylized/Accessories/Acc_Sombrero_Andino.fbx", Vector3.zero, Vector3.zero, Vector3.one * 1.05f, envMats);
            AttachAccessoryToBone(r, HumanBodyBones.UpperChest, "Assets/Models/Stylized/Accessories/Acc_Zampona.fbx", new Vector3(0.08f, -0.02f, 0.24f), new Vector3(12f, 0f, 0f), Vector3.one, envMats);
        });

        SaveCharPrefab("Prefab_Musico_2", ch41PrefabAsset, new Dictionary<string, Material>
        {
            ["Body"] = ch41Body, ["Hair"] = ch41HairD, ["Eyelashes"] = ch41HairD,
            ["Coat"] = ch41CoatT, ["Shirt"] = ch41ShirtO, ["Pants"] = ch41PantsI, ["Shoe"] = ch41ShoeB
        }, r => {
            AttachAccessoryToBone(r, HumanBodyBones.Head, "Assets/Models/Stylized/Accessories/Acc_Sombrero_Andino.fbx", Vector3.zero, Vector3.zero, Vector3.one * 1.06f, envMats);
            AttachAccessoryToBone(r, HumanBodyBones.UpperChest, "Assets/Models/Stylized/Accessories/Acc_Charango.fbx", new Vector3(0.05f, -0.10f, 0.22f), new Vector3(0f, 0f, 38f), Vector3.one, envMats);
        });

        SaveCharPrefab("Prefab_Musico_3", ch31PrefabAsset, new Dictionary<string, Material>
        {
            ["Body"] = ch31Body, ["Hair"] = ch31Hair, ["Eyelashes"] = ch31Hair,
            ["Sweater"] = ch31SweatO, ["Collar"] = ch31CollarCrm, ["Pants"] = ch31PantsIndig, ["Shoes"] = ch31ShoeDark
        }, r => {
            AttachAccessoryToBone(r, HumanBodyBones.Head, "Assets/Models/Stylized/Accessories/Acc_Sombrero_Andino.fbx", Vector3.zero, Vector3.zero, Vector3.one * 1.05f, envMats);
            AttachAccessoryToBone(r, HumanBodyBones.UpperChest, "Assets/Models/Stylized/Accessories/Acc_Zampona.fbx", new Vector3(-0.08f, -0.02f, 0.24f), new Vector3(12f, 0f, 0f), Vector3.one, envMats);
        });

        SaveCharPrefab("Prefab_Musico_4", ch41PrefabAsset, new Dictionary<string, Material>
        {
            ["Body"] = ch41Body, ["Hair"] = ch41HairD, ["Eyelashes"] = ch41HairD,
            ["Coat"] = ch41CoatR, ["Shirt"] = ch41ShirtW, ["Pants"] = ch41PantsO, ["Shoe"] = ch41ShoeB
        }, r => AttachAccessoryToBone(r, HumanBodyBones.Head, "Assets/Models/Stylized/Accessories/Acc_Chullo_Andino.fbx", new Vector3(0f, -0.02f, 0f), Vector3.zero, Vector3.one * 1.05f, envMats));

        // 9. ALDEANOS Y ANFITRIONES DEL PUEBLO (3)
        SaveCharPrefab("Prefab_Aldeano_1", ch41PrefabAsset, new Dictionary<string, Material>
        {
            ["Body"] = ch41Body, ["Hair"] = ch41HairG, ["Eyelashes"] = ch41HairG,
            ["Coat"] = ch41CoatT, ["Shirt"] = ch41ShirtW, ["Pants"] = ch41PantsO, ["Shoe"] = ch41ShoeB
        }, r => AttachAccessoryToBone(r, HumanBodyBones.Head, "Assets/Models/Stylized/Accessories/Acc_Sombrero_Andino.fbx", Vector3.zero, Vector3.zero, Vector3.one * 1.06f, envMats));

        SaveCharPrefab("Prefab_Aldeano_2", ch31PrefabAsset, new Dictionary<string, Material>
        {
            ["Body"] = ch31Body, ["Hair"] = ch31Hair, ["Eyelashes"] = ch31Hair,
            ["Sweater"] = ch31SweatO, ["Collar"] = ch31CollarCrm, ["Pants"] = ch31PantsBrown, ["Shoes"] = ch31ShoeDark
        }, r => AttachAccessoryToBone(r, HumanBodyBones.Head, "Assets/Models/Stylized/Accessories/Acc_Chullo_Andino.fbx", new Vector3(0f, -0.02f, 0f), Vector3.zero, Vector3.one * 1.04f, envMats));

        SaveCharPrefab("Prefab_Aldeano_3", ch41PrefabAsset, new Dictionary<string, Material>
        {
            ["Body"] = ch41Body, ["Hair"] = ch41HairG, ["Eyelashes"] = ch41HairG,
            ["Coat"] = ch41CoatB, ["Shirt"] = ch41ShirtT, ["Pants"] = ch41PantsI, ["Shoe"] = ch41ShoeB
        }, r => AttachAccessoryToBone(r, HumanBodyBones.Head, "Assets/Models/Stylized/Accessories/Acc_Sombrero_Andino.fbx", Vector3.zero, Vector3.zero, Vector3.one * 1.06f, envMats));
    }

    static void BuildBikePrefabs(Dictionary<string, Material> envMats)
    {
        var mtbSrc = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Stylized/Bikes/MTB_Andina.fbx");
        if (mtbSrc == null)
        {
            Debug.LogError("[AndeanAssetPipelineEditor] Missing MTB_Andina.fbx!");
            return;
        }

        void SaveBikeVariant(string prefabName, Material frameMat, Material accentMat)
        {
            var inst = (GameObject)UnityEngine.Object.Instantiate(mtbSrc);
            inst.name = prefabName;
            inst.transform.position = Vector3.zero;
            inst.transform.rotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            foreach (var col in inst.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(col);

            var overrides = new Dictionary<string, Material>(StringComparer.OrdinalIgnoreCase)
            {
                ["Mat_MTB_Frame"]  = frameMat,
                ["Mat_MTB_Accent"] = accentMat
            };
            BindStylizedMaterials(inst, envMats, overrides);

            // Guarantee exact identity-rotation pivots on articulated nodes so scripts rotating local X/Y/Z work cleanly
            string[] animNodes = { "Rueda trasera", "Rueda delantera", "Manubrio", "Pedales animados" };
            foreach (var n in animNodes)
            {
                var child = inst.transform.Find(n);
                if (child != null && Quaternion.Angle(child.localRotation, Quaternion.identity) > 0.5f)
                {
                    var pivot = new GameObject(n).transform;
                    pivot.SetParent(inst.transform, false);
                    pivot.localPosition = child.localPosition;
                    pivot.localRotation = Quaternion.identity;
                    child.name = n + "_Mesh";
                    child.SetParent(pivot, true);
                    Debug.Log($"[MTB Pivot] Wrapped {n} with identity-rotation pivot wrapper in {prefabName}");
                }
                else if (child != null)
                {
                    Debug.Log($"[MTB Pivot] {n} localPos={child.localPosition} localRot={child.localRotation.eulerAngles}");
                }
            }

            PrefabUtility.SaveAsPrefabAsset(inst, $"{PrefabBikeDir}/{prefabName}.prefab");
            UnityEngine.Object.DestroyImmediate(inst);
        }

        SaveBikeVariant("Prefab_MTB_Heleuterio", envMats["Mat_MTB_Frame"],        envMats["Mat_MTB_Accent"]);
        SaveBikeVariant("Prefab_MTB_Silverio",   envMats["Mat_MTB_Frame_Red"],    envMats["Mat_MTB_Accent_Cyan"]);
        SaveBikeVariant("Prefab_MTB_Taller",     envMats["Mat_MTB_Frame_Copper"], envMats["Mat_MTB_Accent"]);
    }

    static void BuildWorldAndItemPrefabs(Dictionary<string, Material> envMats)
    {
        var mappings = new (string fbxPath, string outDir, string prefabName)[]
        {
            // Arquitectura
            ("Assets/Models/Stylized/Architecture/Iglesia_Colonial_Pucarani.fbx", PrefabEnvDir, "Prefab_Iglesia_Colonial_Pucarani"),
            ("Assets/Models/Stylized/Architecture/Casa_Adobe_A.fbx",              PrefabEnvDir, "Prefab_Casa_Adobe_A"),
            ("Assets/Models/Stylized/Architecture/Casa_Adobe_B.fbx",              PrefabEnvDir, "Prefab_Casa_Adobe_B"),
            ("Assets/Models/Stylized/Architecture/Posada_Andina.fbx",             PrefabEnvDir, "Prefab_Posada_Andina"),
            ("Assets/Models/Stylized/Architecture/Taller_Don_Braulio.fbx",        PrefabEnvDir, "Prefab_Taller_Don_Braulio"),
            ("Assets/Models/Stylized/Architecture/Silo_Andino.fbx",               PrefabEnvDir, "Prefab_Silo_Andino"),
            ("Assets/Models/Stylized/Architecture/Corral_Pirca.fbx",              PrefabEnvDir, "Prefab_Corral_Pirca"),
            ("Assets/Models/Stylized/Architecture/Cerca_Madera.fbx",              PrefabEnvDir, "Prefab_Cerca_Madera"),
            ("Assets/Models/Stylized/Architecture/Fuente_Colonial.fbx",           PrefabEnvDir, "Prefab_Fuente_Colonial"),
            ("Assets/Models/Stylized/Architecture/Puesto_Mercado_Andino.fbx",     PrefabEnvDir, "Prefab_Puesto_Mercado_Andino"),
            ("Assets/Models/Stylized/Architecture/Capilla_Calvario.fbx",          PrefabEnvDir, "Prefab_Capilla_Calvario"),
            // Fiesta & Minijuegos
            ("Assets/Models/Stylized/Fiesta/Escenario_Fiesta_Andina.fbx",         PrefabMiniDir, "Prefab_Escenario_Fiesta_Andina"),
            ("Assets/Models/Stylized/Fiesta/Puesto_Punteria.fbx",                 PrefabMiniDir, "Prefab_Puesto_Punteria"),
            ("Assets/Models/Stylized/Fiesta/Puesto_Ritmo.fbx",                    PrefabMiniDir, "Prefab_Puesto_Ritmo"),
            ("Assets/Models/Stylized/Fiesta/Puesto_Aros.fbx",                     PrefabMiniDir, "Prefab_Puesto_Aros"),
            ("Assets/Models/Stylized/Fiesta/Puesto_Memoria.fbx",                  PrefabMiniDir, "Prefab_Puesto_Memoria"),
            ("Assets/Models/Stylized/Fiesta/Puesto_Preparacion.fbx",              PrefabMiniDir, "Prefab_Puesto_Preparacion"),
            ("Assets/Models/Stylized/Fiesta/Puesto_Ofrenda.fbx",                  PrefabMiniDir, "Prefab_Puesto_Ofrenda"),
            ("Assets/Models/Stylized/Fiesta/Noria_Andina.fbx",                    PrefabMiniDir, "Prefab_Noria_Andina"),
            ("Assets/Models/Stylized/Fiesta/Carrusel_Andino.fbx",                 PrefabMiniDir, "Prefab_Carrusel_Andino"),
            ("Assets/Models/Stylized/Fiesta/Farol_Colonial.fbx",                  PrefabEnvDir,  "Prefab_Farol_Colonial"),
            ("Assets/Models/Stylized/Fiesta/Guirnalda_Banderines.fbx",            PrefabMiniDir, "Prefab_Guirnalda_Banderines"),
            ("Assets/Models/Stylized/Fiesta/Bicicletero_Andino.fbx",              PrefabEnvDir,  "Prefab_Bicicletero_Andino"),
            ("Assets/Models/Stylized/Fiesta/Glorieta_Piedra_Plaza.fbx",           PrefabMiniDir, "Prefab_Glorieta_Piedra_Plaza"),
            // Pueblo & Taller
            ("Assets/Models/Stylized/Pueblo/Chacra_Andina.fbx",                   PrefabEnvDir, "Prefab_Chacra_Andina"),
            ("Assets/Models/Stylized/Pueblo/Umbral_Taller_Andino.fbx",            PrefabEnvDir, "Prefab_Umbral_Taller_Andino"),
            // Calvario
            ("Assets/Models/Stylized/Calvario/Arco_Salida_Carrera.fbx",           PrefabEnvDir, "Prefab_Arco_Salida_Carrera"),
            ("Assets/Models/Stylized/Calvario/Arco_Meta_Calvario.fbx",            PrefabEnvDir, "Prefab_Arco_Meta_Calvario"),
            ("Assets/Models/Stylized/Calvario/Puente_Andino_Troncos.fbx",         PrefabEnvDir, "Prefab_Puente_Andino_Troncos"),
            ("Assets/Models/Stylized/Calvario/Estacion_Montana_Arco.fbx",         PrefabEnvDir, "Prefab_Estacion_Montana_Arco"),
            ("Assets/Models/Stylized/Calvario/Apacheta_Sagrada.fbx",              PrefabEnvDir, "Prefab_Apacheta_Sagrada"),
            ("Assets/Models/Stylized/Calvario/Mirador_Andino.fbx",                PrefabEnvDir, "Prefab_Mirador_Andino"),
            ("Assets/Models/Stylized/Calvario/Manga_Viento.fbx",                  PrefabEnvDir, "Prefab_Manga_Viento"),
            ("Assets/Models/Stylized/Calvario/Podio_Campeones.fbx",               PrefabEnvDir, "Prefab_Podio_Campeones"),
            ("Assets/Models/Stylized/Calvario/Senal_Ruta_Andina.fbx",             PrefabEnvDir, "Prefab_Senal_Ruta_Andina"),
            ("Assets/Models/Stylized/Calvario/Baranda_Curva_Andina.fbx",          PrefabEnvDir, "Prefab_Baranda_Curva_Andina"),
            // Cordillera Real 3 Capas
            ("Assets/Models/Stylized/Terrain/Cordillera_Lomas_Cercanas.fbx",      PrefabEnvDir, "Prefab_Cordillera_Lomas_Cercanas"),
            ("Assets/Models/Stylized/Terrain/Cordillera_Serrania_Media.fbx",      PrefabEnvDir, "Prefab_Cordillera_Serrania_Media"),
            ("Assets/Models/Stylized/Terrain/Cordillera_Real_Nevados.fbx",        PrefabEnvDir, "Prefab_Cordillera_Real_Nevados"),
            // Naturaleza
            ("Assets/Models/Stylized/Pueblo/Cerro_Andino_A.fbx",                  PrefabEnvDir, "Prefab_Cerro_Andino_A"),
            ("Assets/Models/Stylized/Pueblo/Cerro_Andino_B.fbx",                  PrefabEnvDir, "Prefab_Cerro_Andino_B"),
            ("Assets/Models/Stylized/Pueblo/Roca_Andina_A.fbx",                   PrefabEnvDir, "Prefab_Roca_Andina_A"),
            ("Assets/Models/Stylized/Pueblo/Roca_Andina_B.fbx",                   PrefabEnvDir, "Prefab_Roca_Andina_B"),
            ("Assets/Models/Stylized/Pueblo/Arbol_Quenua.fbx",                    PrefabEnvDir, "Prefab_Arbol_Quenua"),
            ("Assets/Models/Stylized/Pueblo/Ichu_Paja.fbx",                       PrefabEnvDir, "Prefab_Ichu_Paja"),
            ("Assets/Models/Stylized/Pueblo/Cactus_Cardon.fbx",                   PrefabEnvDir, "Prefab_Cactus_Cardon"),
            ("Assets/Models/Stylized/Pueblo/Mata_Cultivo_Andino.fbx",             PrefabEnvDir, "Prefab_Mata_Cultivo_Andino"),
            // Items
            ("Assets/Models/Stylized/Pueblo/Item_PanDeLaja.fbx",                  PrefabItemDir, "Prefab_Item_PanDeLaja"),
            ("Assets/Models/Stylized/Pueblo/Item_Chuno.fbx",                      PrefabItemDir, "Prefab_Item_Chuno"),
            ("Assets/Models/Stylized/Pueblo/Item_LlaveInglesa.fbx",               PrefabItemDir, "Prefab_Item_LlaveInglesa"),
            ("Assets/Models/Stylized/Pueblo/Item_Choclo.fbx",                     PrefabItemDir, "Prefab_Item_Choclo"),
            ("Assets/Models/Stylized/Pueblo/Item_RefrescoHervido.fbx",            PrefabItemDir, "Prefab_Item_RefrescoHervido"),
            ("Assets/Models/Stylized/Pueblo/Item_Tuercas.fbx",                    PrefabItemDir, "Prefab_Item_Tuercas"),
            ("Assets/Models/Stylized/Pueblo/Item_CofreOro.fbx",                   PrefabItemDir, "Prefab_Item_CofreOro"),
            ("Assets/Models/Stylized/Pueblo/Item_MonedaAndina.fbx",               PrefabItemDir, "Prefab_Item_MonedaAndina"),
            ("Assets/Models/Stylized/Pueblo/Item_EstrellaAndina.fbx",             PrefabItemDir, "Prefab_Item_EstrellaAndina"),
        };

        foreach (var (fbxPath, outDir, prefabName) in mappings)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (src == null)
            {
                Debug.LogWarning("[AndeanAssetPipelineEditor] Missing FBX: " + fbxPath);
                continue;
            }
            var inst = (GameObject)UnityEngine.Object.Instantiate(src);
            inst.name = prefabName;
            inst.transform.position = Vector3.zero;
            inst.transform.rotation = Quaternion.identity;
            foreach (var col in inst.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(col);
            BindStylizedMaterials(inst, envMats);

            // Preserve Rotor_Noria / Rotor_Carrusel identity rotation wrapper if needed
            foreach (var rotName in new[] { "Rotor_Noria", "Rotor_Carrusel" })
            {
                var rotT = inst.transform.Find(rotName);
                if (rotT != null && Quaternion.Angle(rotT.localRotation, Quaternion.identity) > 0.5f)
                {
                    var p = new GameObject(rotName).transform;
                    p.SetParent(inst.transform, false);
                    p.localPosition = rotT.localPosition;
                    p.localRotation = Quaternion.identity;
                    rotT.name = rotName + "_Mesh";
                    rotT.SetParent(p, true);
                }
            }

            PrefabUtility.SaveAsPrefabAsset(inst, $"{outDir}/{prefabName}.prefab");
            UnityEngine.Object.DestroyImmediate(inst);
        }

        // Asegurar copia en Resources de Mapa_Pucarani completo.fbx para compilaciones Standalone (.exe)
        var mapFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Mapa_blender/Mapa_Pucarani completo.fbx")
            ?? AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Mapa_blender/Mapa_Jugable.fbx");
        if (mapFbx != null)
        {
            var mapInst = (GameObject)UnityEngine.Object.Instantiate(mapFbx);
            mapInst.name = "Mapa_Pucarani completo";
            foreach (var cam in mapInst.GetComponentsInChildren<Camera>(true))
            {
                if (cam == null) continue;
                if (cam.gameObject != mapInst) UnityEngine.Object.DestroyImmediate(cam.gameObject);
                else UnityEngine.Object.DestroyImmediate(cam);
            }
            foreach (var al in mapInst.GetComponentsInChildren<AudioListener>(true))
            {
                if (al != null) UnityEngine.Object.DestroyImmediate(al);
            }
            foreach (var lt in mapInst.GetComponentsInChildren<Light>(true))
            {
                if (lt == null) continue;
                if (lt.gameObject != mapInst) UnityEngine.Object.DestroyImmediate(lt.gameObject);
                else UnityEngine.Object.DestroyImmediate(lt);
            }
            PrefabUtility.SaveAsPrefabAsset(mapInst, "Assets/Resources/Mapa_Pucarani completo.prefab");
            UnityEngine.Object.DestroyImmediate(mapInst);
        }

        // Materiales de referencia en Resources para evitar stripping de shaders en builds Standalone (.exe)
        SaveShaderRetentionMaterial("Assets/Resources/Materials/Mat_AndeanSkybox_Ref.mat", "Skybox/Procedural", null);
        SaveShaderRetentionMaterial("Assets/Resources/Materials/Mat_Calvario_Dust_Ref.mat", "Universal Render Pipeline/Particles/Unlit", "Universal Render Pipeline/Lit");
    }

    static void SaveShaderRetentionMaterial(string matPath, string primaryShader, string fallbackShader)
    {
        Shader sh = Shader.Find(primaryShader);
        if (sh == null && !string.IsNullOrEmpty(fallbackShader))
            sh = Shader.Find(fallbackShader);
        if (sh == null) return;

        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            mat = new Material(sh);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        else if (mat.shader != sh)
        {
            mat.shader = sh;
            EditorUtility.SetDirty(mat);
        }
    }

    static void CleanLegacyMapaJugableScene()
    {
        const string MapScenePath = "Assets/Scenes/Mapa_Jugable.unity";
        if (!File.Exists(MapScenePath)) return;
        var prev = SceneManager.GetActiveScene();
        bool alreadyOpen = prev.path == MapScenePath;
        Scene s = alreadyOpen ? prev : EditorSceneManager.OpenScene(MapScenePath, OpenSceneMode.Single);
        bool dirty = false;
        foreach (var go in s.GetRootGameObjects())
        {
            if (go == null) continue;
            string n = go.name;
            if (n == "Main Camera" || n == "Directional Light" || n == "Global Volume" || n.Contains("Mapa_Pucarani")
                || n == "Control_Nivel3_La_Gran_Carrera" || go.GetComponent<ThirdCalvarioLevel>() != null)
                continue;
            if (go.GetComponent<Camera>() != null || go.GetComponent<Light>() != null)
                continue;
            UnityEngine.Object.DestroyImmediate(go);
            dirty = true;
        }
        if (UnityEngine.Object.FindAnyObjectByType<ThirdCalvarioLevel>() == null)
        {
            new GameObject("Control_Nivel3_La_Gran_Carrera").AddComponent<ThirdCalvarioLevel>();
            dirty = true;
        }
        if (dirty)
        {
            EditorSceneManager.MarkSceneDirty(s);
            EditorSceneManager.SaveScene(s, MapScenePath);
            Debug.Log("[AndeanAssetPipelineEditor] Cleaned legacy primitive roots from Mapa_Jugable.unity and ensured ThirdCalvarioLevel controller.");
        }
    }
}
#endif
