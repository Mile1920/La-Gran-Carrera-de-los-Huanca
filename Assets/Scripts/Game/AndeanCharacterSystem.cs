using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// SISTEMA DE GESTIÓN Y ASIGNACIÓN DE MATERIALES, TEXTURAS Y PERSONAJES ANDINOS.
/// Administra los 5 personajes oficiales de Pucarani:
///   1. Heleuterio (J1 · Ciclista Principal · Azul Huanca & Oro)
///   2. Silverio (J2 · Ciclista Rival · Rojo Carmesí & Turquesa)
///   3. Don Braulio (Maestro Mecánico · Ch41_nonPBR con texturas 4K PBR)
///   4. Doña Tomasa / Juanita (Artesana y Comerciante · Peasant Girl con texturas tradicionales)
///   5. Tato Huanca (Juez de Carrera y Asistente · Ch31_nonPBR con texturas 4K PBR)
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

    const string TexturesRelPath = "Assets/Personajes/Textures/";
    static readonly Dictionary<string, Texture2D> CachedTextures = new Dictionary<string, Texture2D>();
    static readonly Dictionary<string, Material> CachedMaterials = new Dictionary<string, Material>();

    public static Texture2D GetTexture(string filename)
    {
        if (CachedTextures.TryGetValue(filename, out var cached) && cached != null)
            return cached;

        string relPath = TexturesRelPath + filename;
#if UNITY_EDITOR
        var tex = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(relPath);
        if (tex != null)
        {
            CachedTextures[filename] = tex;
            return tex;
        }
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

        var shader = RealisticEnvironmentGenerator.LitShader;
        var mat = new Material(shader) { name = matId };

        var diff = GetTexture(diffuseTex);
        if (diff != null)
        {
            mat.mainTexture = diff;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", diff);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseTint ?? Color.white);
            mat.color = baseTint ?? Color.white;
        }
        else if (baseTint.HasValue)
        {
            mat.color = baseTint.Value;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseTint.Value);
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

        if (!string.IsNullOrEmpty(specTex))
        {
            var spec = GetTexture(specTex);
            if (spec != null)
            {
                if (mat.HasProperty("_MetallicGlossMap")) mat.SetTexture("_MetallicGlossMap", spec);
                if (mat.HasProperty("_SpecGlossMap")) mat.SetTexture("_SpecGlossMap", spec);
            }
        }

        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.35f);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.05f);

        CachedMaterials[matId] = mat;
        return mat;
    }

    /// <summary>
    /// Aplica automáticamente a un modelo de personaje sus materiales PBR y texturas diferenciadas.
    /// Resuelve el problema de personajes blancos, planos o con un solo color genérico.
    /// </summary>
    public static void ApplyStylizedMaterials(Transform characterRoot, string roleOrModelName, Color? accent = null)
    {
        if (characterRoot == null) return;
        string lower = (roleOrModelName ?? characterRoot.name).ToLowerInvariant();

        // 1. DON BRAULIO (Ch41_nonPBR)
        if (lower.Contains("braulio") || lower.Contains("ch41") || lower.Contains("maestro") || lower.Contains("taller"))
        {
            var bodyMat = GetCharacterPbrMaterial("Mat_DonBraulio_Body", "Ch41_Diffuse.png", "Ch41_Normal.png", "Ch41_Specular.png");
            var hairMat = GetCharacterPbrMaterial("Mat_DonBraulio_Hair", "Ch41_Hair.png", baseTint: new Color(0.18f, 0.16f, 0.14f));
            ApplyNamedSubmeshMaterials(characterRoot, bodyMat, hairMat);
            return;
        }

        // 2. TATO HUANCA (Ch31_nonPBR)
        if (lower.Contains("tato") || lower.Contains("ch31") || lower.Contains("juez") || lower.Contains("comisario"))
        {
            var bodyMat = GetCharacterPbrMaterial("Mat_TatoHuanca_Body", "Ch31_Diffuse.png", "Ch31_Normal.png", "Ch31_Specular.png");
            var hairMat = GetCharacterPbrMaterial("Mat_TatoHuanca_Hair", "Ch31_Hair.png", baseTint: new Color(0.12f, 0.10f, 0.08f));
            ApplyNamedSubmeshMaterials(characterRoot, bodyMat, hairMat);
            return;
        }

        // 3. DOÑA TOMASA / ARTESANA ANDINA (Peasant Girl)
        if (lower.Contains("tomasa") || lower.Contains("peasant") || lower.Contains("artesana") || lower.Contains("juanita"))
        {
            var girlMat = GetCharacterPbrMaterial("Mat_DonaTomasa_PeasantGirl", "PeasantGirl_Diffuse.png", "PeasantGirl_Normal.png", "PeasantGirl_Specular.png");
            foreach (var r in characterRoot.GetComponentsInChildren<Renderer>(true))
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int m = 0; m < mats.Length; m++) mats[m] = girlMat;
                r.sharedMaterials = mats;
            }
            return;
        }

        // 4. HELEUTERIO (J1 - Flying Bicycle Kick / Ciclista Azul)
        if (lower.Contains("heleuterio") || lower.Contains("flying") || lower.Contains("j1") || lower.Contains("player1") || lower.Contains("jugador 1"))
        {
            var helMat = GetCharacterPbrMaterial("Mat_Heleuterio_Diffuse", "Heleuterio_Diffuse.png");
            foreach (var r in characterRoot.GetComponentsInChildren<Renderer>(true))
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int m = 0; m < mats.Length; m++) mats[m] = helMat;
                r.sharedMaterials = mats;
            }
            return;
        }

        // 5. SILVERIO (J2 - Catwalk / Ciclista Rojo)
        if (lower.Contains("silverio") || lower.Contains("catwalk") || lower.Contains("j2") || lower.Contains("player2") || lower.Contains("jugador 2") || lower.Contains("rival"))
        {
            var silMat = GetCharacterPbrMaterial("Mat_Silverio_Diffuse", "Silverio_Diffuse.png");
            foreach (var r in characterRoot.GetComponentsInChildren<Renderer>(true))
            {
                var mats = new Material[r.sharedMaterials.Length];
                for (int m = 0; m < mats.Length; m++) mats[m] = silMat;
                r.sharedMaterials = mats;
            }
            return;
        }

        // Fallback genérico para otros NPCs
        RealisticEnvironmentGenerator.UpgradeCharacterMaterialsRealistic(characterRoot, accent ?? Color.white);
    }

    static void ApplyNamedSubmeshMaterials(Transform root, Material bodyMat, Material hairMat)
    {
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            string rName = r.gameObject.name.ToLowerInvariant();
            if (rName.Contains("hair") || rName.Contains("eyelash"))
            {
                r.sharedMaterial = hairMat;
            }
            else
            {
                r.sharedMaterial = bodyMat;
            }
        }
    }

    /// <summary>
    /// Carga el prefab FBX correspondiente a uno de los 5 personajes oficiales.
    /// </summary>
    public static GameObject LoadCharacterFbx(string characterId)
    {
        string path = "";
        string lower = characterId.ToLowerInvariant();
        if (lower.Contains("braulio") || lower.Contains("ch41")) path = "Assets/Personajes/Ch41_nonPBR.fbx";
        else if (lower.Contains("tato") || lower.Contains("ch31")) path = "Assets/Personajes/Ch31_nonPBR.fbx";
        else if (lower.Contains("tomasa") || lower.Contains("peasant")) path = "Assets/Personajes/Peasant Girl.fbx";
        else if (lower.Contains("heleuterio") || lower.Contains("flying")) path = "Assets/Personajes/Flying Bicycle Kick.fbx";
        else if (lower.Contains("silverio") || lower.Contains("catwalk")) path = "Assets/Personajes/Catwalk Walk Forward 03.fbx";
        else path = "Assets/Personajes/Peasant Girl.fbx";

#if UNITY_EDITOR
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab != null) return prefab;
#endif
        return null;
    }

    /// <summary>
    /// Instancia e incorpora a un personaje en una escena con altura normalizada, rotación,
    /// materiales PBR aplicados y animación Idle/Walk configurada.
    /// </summary>
    public static GameObject SpawnAndeanNpc(Transform parent, string characterId, string displayName, Vector3 worldPosition, Quaternion worldRotation, float targetHeight = 3.4f)
    {
        var prefab = LoadCharacterFbx(characterId);
        GameObject instance = null;

        if (prefab != null)
        {
            instance = Object.Instantiate(prefab);
            instance.name = displayName;
            instance.transform.position = worldPosition;
            instance.transform.rotation = worldRotation;
            if (parent != null) instance.transform.SetParent(parent, true);

            RealisticEnvironmentGenerator.NormalizeCharacterHeight(instance.transform, targetHeight);
            ApplyStylizedMaterials(instance.transform, characterId);

            // Asegurar Animator activo
            var anim = instance.GetComponent<Animator>();
            if (anim != null)
            {
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
        }
        return instance;
    }

    public static void ApplyStylizedMaterials(Transform characterRoot, CharacterRole role, Color? accent = null)
    {
        ApplyStylizedMaterials(characterRoot, role.ToString(), accent);
    }

    public static GameObject SpawnAndeanNpc(Transform parent, CharacterRole role, float targetHeight = 3.4f)
    {
        string roleStr = role.ToString();
        var prefab = LoadCharacterFbx(roleStr);
        if (prefab == null && role == CharacterRole.Villager)
            prefab = LoadCharacterFbx("catwalk");

        if (prefab != null)
        {
            var instance = Object.Instantiate(prefab, parent != null ? parent : null);
            instance.name = roleStr;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            foreach (var col in instance.GetComponentsInChildren<Collider>()) Object.Destroy(col);
            RealisticEnvironmentGenerator.NormalizeCharacterHeight(instance.transform, targetHeight);
            ApplyStylizedMaterials(instance.transform, role);

            var anim = instance.GetComponent<Animator>();
            if (anim != null)
            {
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            return instance;
        }
        return null;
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
