using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// SISTEMA DE GESTIÓN DE PREFABS HUMANOID, ANIMACIONES Y ENTORNOS ESTILIZADOS ANDINOS.
/// Administra los personajes oficiales de Pucarani mediante Prefabs configurados con Rigging Humanoid,
/// materiales PBR diferenciados por parte del cuerpo, accesorios culturales y animaciones cíclicas:
///   1. Heleuterio (J1 · Ch31 + Jersey Azul & Oro + Chullo)
///   2. Silverio (J2 · Ch41 + Chaqueta Carmesí & Turquesa + Chullo)
///   3. Don Braulio (Maestro Mecánico · Ch41 + Sombrero Andino)
///   4. Doña Tomasa (Artesana y Comerciante · Peasant Girl + Bombín Paceño)
///   5. Tato Huanca (Juez de Carrera y Aprendiz · Ch31 Oficial)
///   6. Padre Justino, Músicos de Comparsa, Cholitas y Pobladores.
/// </summary>
public static class AndeanCharacterSystem
{
    public enum CharacterRole
    {
        Heleuterio,
        Silverio,
        DonBraulio,
        DonaTomasa,
        TatoHuanca,
        Villager
    }

    public enum CharacterAnimState
    {
        Idle = 0,
        Walk = 1,
        Cycle = 2,
        Cheer = 3
    }

    const string TexturesRelPath = "Assets/Personajes/Textures/";
    const string PrefabCharBase = "Prefabs/Personajes/";
    static readonly Dictionary<string, Texture2D> CachedTextures = new Dictionary<string, Texture2D>();
    static readonly Dictionary<string, Material> CachedMaterials = new Dictionary<string, Material>();
    static readonly int AnimStateHash = Animator.StringToHash("AnimState");
    static readonly int AnimSpeedHash = Animator.StringToHash("AnimSpeed");

    static int crowdRoundRobin = 0;

    static string ResolvePrefabName(string characterId)
    {
        string lower = (characterId ?? "").ToLowerInvariant();
        if (lower.Contains("heleuterio") || lower.Contains("jugador 1") || lower.Contains("j1")) return "Prefab_Heleuterio";
        if (lower.Contains("silverio") || lower.Contains("jugador 2") || lower.Contains("j2"))   return "Prefab_Silverio";
        if (lower.Contains("braulio") || lower.Contains("ch41"))                                  return "Prefab_DonBraulio";
        if (lower.Contains("tomasa") || lower.Contains("juanita") || lower.Contains("peasant"))   return "Prefab_DonaTomasa";
        if (lower.Contains("tato") || lower.Contains("ch31") || lower.Contains("juez"))           return "Prefab_TatoHuanca";
        if (lower.Contains("justino") || lower.Contains("padre"))                                 return "Prefab_PadreJustino";
        if (lower.Contains("zampo"))                                                              return "Prefab_Musico_1";
        if (lower.Contains("quen") || lower.Contains("músico 2"))                                 return "Prefab_Musico_2";
        if (lower.Contains("charang"))                                                            return "Prefab_Musico_3";
        if (lower.Contains("bombo"))                                                              return "Prefab_Musico_4";
        if (lower.Contains("kantuta"))                                                            return "Prefab_Cholita_Magenta";
        if (lower.Contains("pascuala") || lower.Contains("abuela"))                               return "Prefab_Cholita_Azul";
        if (lower.Contains("calixto") || lower.Contains("despiece"))                              return "Prefab_Aldeano_1";
        if (lower.Contains("ferm") || lower.Contains("bancada"))                                  return "Prefab_Aldeano_2";
        if (lower.Contains("ekeko") || lower.Contains("coordinador"))                             return "Prefab_Aldeano_3";

        string[] pool =
        {
            "Prefab_Cholita_Magenta", "Prefab_Aldeano_1",
            "Prefab_Cholita_Azul",    "Prefab_Aldeano_2",
            "Prefab_Cholita_Esmeralda","Prefab_Aldeano_3"
        };
        return pool[(crowdRoundRobin++) % pool.Length];
    }

    public static GameObject LoadCharacterPrefab(string characterIdOrPrefabName)
    {
        string pName = characterIdOrPrefabName != null && characterIdOrPrefabName.StartsWith("Prefab_")
            ? characterIdOrPrefabName
            : ResolvePrefabName(characterIdOrPrefabName);
        var res = Resources.Load<GameObject>(PrefabCharBase + pName);
        if (res != null) return res;
#if UNITY_EDITOR
        return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Resources/{PrefabCharBase}{pName}.prefab");
#else
        return null;
#endif
    }

    public static GameObject SpawnPlayerPrefab(
        Transform parent, int playerIndex, float targetHeight = 2.15f,
        CharacterAnimState initialAnim = CharacterAnimState.Idle)
    {
        string prefabName = playerIndex == 0 ? "Prefab_Heleuterio" : "Prefab_Silverio";
        string label = playerIndex == 0 ? "Heleuterio_J1" : "Silverio_J2";
        return SpawnCharacterPrefab(prefabName, parent, label, Vector3.zero, Quaternion.identity, targetHeight, initialAnim);
    }

    public static GameObject SpawnCharacterPrefab(
        string characterIdOrPrefabName, Transform parent, string displayName,
        Vector3 localPos, Quaternion localRot, float targetHeight = 2.4f,
        CharacterAnimState initialAnim = CharacterAnimState.Idle)
    {
        var prefab = LoadCharacterPrefab(characterIdOrPrefabName);
        if (prefab == null)
        {
            Debug.LogWarning("[AndeanCharacterSystem] No se encontró Prefab de personaje para: " + characterIdOrPrefabName);
            return null;
        }

        var instance = Object.Instantiate(prefab, parent, false);
        instance.name = string.IsNullOrEmpty(displayName) ? prefab.name : displayName;
        instance.transform.localPosition = localPos;
        instance.transform.localRotation = localRot;

        foreach (var col in instance.GetComponentsInChildren<Collider>(true))
            SafeDestroy(col);

        RealisticEnvironmentGenerator.NormalizeCharacterHeight(instance.transform, targetHeight);

        var anim = instance.GetComponent<Animator>();
        if (anim != null)
        {
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            SetAnimationState(instance.transform, initialAnim, 1f);
        }

        return instance;
    }

    public static void SetAnimationState(Transform characterRoot, CharacterAnimState state, float animSpeed = 1f)
    {
        if (characterRoot == null) return;
        var anim = characterRoot.GetComponentInChildren<Animator>(true);
        if (anim == null || !anim.isActiveAndEnabled) return;
        if (anim.runtimeAnimatorController == null) return;

        anim.SetInteger(AnimStateHash, (int)state);
        anim.SetFloat(AnimSpeedHash, animSpeed);
    }

    public static GameObject SpawnStylizedPrefab(
        string resourcesPath, Transform parent, string name,
        Vector3 localPos, Quaternion localRot, Vector3 localScale)
    {
        var prefab = Resources.Load<GameObject>(resourcesPath);
#if UNITY_EDITOR
        if (prefab == null)
            prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Resources/{resourcesPath}.prefab");
#endif
        if (prefab == null)
        {
            Debug.LogWarning("[AndeanCharacterSystem] Missing stylized prefab: " + resourcesPath);
            return null;
        }
        var inst = Object.Instantiate(prefab, parent, false);
        inst.name = string.IsNullOrEmpty(name) ? prefab.name : name;
        inst.transform.localPosition = localPos;
        inst.transform.localRotation = localRot;
        inst.transform.localScale = localScale;
        return inst;
    }

    // =========================================================================
    // Compatibilidad con API anterior (ahora respaldada por los Prefabs reales)
    // =========================================================================
    public static GameObject LoadCharacterFbx(string characterId) => LoadCharacterPrefab(characterId);

    public static GameObject SpawnAndeanNpc(
        Transform parent, string characterId, string displayName,
        Vector3 worldPosition, Quaternion worldRotation, float targetHeight = 2.45f)
    {
        var go = SpawnCharacterPrefab(characterId, parent, displayName, Vector3.zero, Quaternion.identity, targetHeight, CharacterAnimState.Idle);
        if (go != null)
        {
            go.transform.position = worldPosition;
            go.transform.rotation = worldRotation;
        }
        return go;
    }

    public static GameObject SpawnAndeanNpc(Transform parent, CharacterRole role, float targetHeight = 3.4f)
    {
        return SpawnCharacterPrefab(role.ToString(), parent, role.ToString(), Vector3.zero, Quaternion.identity, targetHeight, CharacterAnimState.Idle);
    }

    public static void ApplyStylizedMaterials(Transform characterRoot, CharacterRole role, Color? accent = null)
    {
        ApplyStylizedMaterials(characterRoot, role.ToString(), accent);
    }

    public static void ApplyStylizedMaterials(Transform characterRoot, string roleOrModelName, Color? accent = null)
    {
        if (characterRoot == null) return;
        // Nuestros Prefabs oficiales ya tienen materiales PBR individuales por submalla
        if (characterRoot.name.StartsWith("Prefab_") || characterRoot.GetComponent<Animator>()?.runtimeAnimatorController != null)
            return;

        string lower = (roleOrModelName ?? characterRoot.name).ToLowerInvariant();
        if (lower.Contains("braulio") || lower.Contains("ch41"))
        {
            var bodyMat = GetCharacterPbrMaterial("Mat_DonBraulio_Body", "Ch41_Diffuse.png", "Ch41_Normal.png", "Ch41_Specular.png");
            var hairMat = GetCharacterPbrMaterial("Mat_DonBraulio_Hair", "Ch41_Hair.png", baseTint: new Color(0.56f, 0.54f, 0.52f));
            ApplyNamedSubmeshMaterials(characterRoot, bodyMat, hairMat);
            return;
        }
        if (lower.Contains("tato") || lower.Contains("ch31") || lower.Contains("heleuterio"))
        {
            var bodyMat = GetCharacterPbrMaterial("Mat_TatoHuanca_Body", "Ch31_Diffuse.png", "Ch31_Normal.png", "Ch31_Specular.png");
            var hairMat = GetCharacterPbrMaterial("Mat_TatoHuanca_Hair", "Ch31_Hair.png", baseTint: new Color(0.12f, 0.10f, 0.08f));
            ApplyNamedSubmeshMaterials(characterRoot, bodyMat, hairMat);
            return;
        }
        if (lower.Contains("tomasa") || lower.Contains("peasant"))
        {
            var girlMat = GetCharacterPbrMaterial("Mat_DonaTomasa_PeasantGirl", "PeasantGirl_Diffuse.png", "PeasantGirl_Normal.png", "PeasantGirl_Specular.png");
            foreach (var r in characterRoot.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = girlMat;
            return;
        }
        RealisticEnvironmentGenerator.UpgradeCharacterMaterialsRealistic(characterRoot, accent ?? Color.white);
    }

    static void ApplyNamedSubmeshMaterials(Transform root, Material bodyMat, Material hairMat)
    {
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            string rName = r.gameObject.name.ToLowerInvariant();
            r.sharedMaterial = (rName.Contains("hair") || rName.Contains("eyelash")) ? hairMat : bodyMat;
        }
    }

    public static Texture2D GetTexture(string filename)
    {
        if (CachedTextures.TryGetValue(filename, out var cached) && cached != null)
            return cached;
        string relPath = TexturesRelPath + filename;
#if UNITY_EDITOR
        var tex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(relPath);
        if (tex != null) { CachedTextures[filename] = tex; return tex; }
#endif
        string fullPath = Path.Combine(Application.dataPath, "Personajes/Textures", filename);
        if (File.Exists(fullPath))
        {
            byte[] bytes = File.ReadAllBytes(fullPath);
            Texture2D loaded = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            if (loaded.LoadImage(bytes))
            {
                loaded.name = filename;
                CachedTextures[filename] = loaded;
                return loaded;
            }
        }
        return null;
    }

    public static Material GetCharacterPbrMaterial(string matId, string diffuseTex, string normalTex = null, string specTex = null, Color? baseTint = null)
    {
        if (CachedMaterials.TryGetValue(matId, out var cached) && cached != null)
            return cached;
        var mat = new Material(RealisticEnvironmentGenerator.LitShader) { name = matId };
        var diff = GetTexture(diffuseTex);
        if (diff != null)
        {
            mat.mainTexture = diff;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", diff);
            mat.color = baseTint ?? Color.white;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseTint ?? Color.white);
        }
        if (!string.IsNullOrEmpty(normalTex))
        {
            var norm = GetTexture(normalTex);
            if (norm != null && mat.HasProperty("_BumpMap"))
            {
                mat.EnableKeyword("_NORMALMAP");
                mat.SetTexture("_BumpMap", norm);
            }
        }
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.34f);
        CachedMaterials[matId] = mat;
        return mat;
    }

    static void SafeDestroy(Object obj)
    {
        if (obj == null) return;
        if (Application.isPlaying) Object.Destroy(obj);
        else Object.DestroyImmediate(obj);
    }

    public static Transform AddWorldLabel(Transform parent, string label, float y, Color color)
    {
        var go = new GameObject("Rotulo_" + label, typeof(TextMesh));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, y, 0f);
        var text = go.GetComponent<TextMesh>();
        text.text = label;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 44;
        text.characterSize = 0.046f;
        text.fontStyle = FontStyle.Bold;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = color;
        return go.transform;
    }
}
