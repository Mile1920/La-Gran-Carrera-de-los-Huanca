using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Generates realistic procedural PBR textures, normal maps, smooth 3D terrain/boulder meshes,
/// procedural skyboxes, and URP post-processing so scenes look realistic instead of blocky.
/// </summary>
public static class RealisticEnvironmentGenerator
{
    static readonly Dictionary<string, Material> materialCache = new Dictionary<string, Material>();
    static Mesh cachedBoulderMesh;

    public static Shader LitShader =>
        Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

    public static void SafeDestroy(Object obj)
    {
        if (obj == null) return;
        if (Application.isPlaying) Object.Destroy(obj);
        else Object.DestroyImmediate(obj);
    }

    public static void ApplyRealisticSkyAndPostProcessing(Color sunColor, float sunAngleX = 26f, float sunAngleY = -34f, float atmosphereThickness = 1.28f)
    {
        var skyShader = Shader.Find("Skybox/Procedural");
        if (skyShader != null)
        {
            var skyMat = new Material(skyShader);
            if (skyMat.HasProperty("_SunDisk")) skyMat.SetInt("_SunDisk", 2);
            if (skyMat.HasProperty("_SunSize")) skyMat.SetFloat("_SunSize", 0.042f);
            if (skyMat.HasProperty("_SunSizeConvergence")) skyMat.SetFloat("_SunSizeConvergence", 8f);
            if (skyMat.HasProperty("_AtmosphereThickness")) skyMat.SetFloat("_AtmosphereThickness", 0.62f);
            if (skyMat.HasProperty("_SkyTint")) skyMat.SetColor("_SkyTint", new Color(0.30f, 0.56f, 0.96f));
            if (skyMat.HasProperty("_GroundColor")) skyMat.SetColor("_GroundColor", new Color(0.56f, 0.49f, 0.40f));
            if (skyMat.HasProperty("_Exposure")) skyMat.SetFloat("_Exposure", 1.15f);
            RenderSettings.skybox = skyMat;
        }

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.66f, 0.78f, 0.95f);
        RenderSettings.ambientEquatorColor = new Color(0.86f, 0.70f, 0.52f);
        RenderSettings.ambientGroundColor = new Color(0.42f, 0.35f, 0.25f);

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.00090f;
        RenderSettings.fogColor = new Color(0.76f, 0.82f, 0.90f);

        foreach (var cam in Object.FindObjectsByType<Camera>())
        {
            cam.clearFlags = RenderSettings.skybox != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.32f, 0.62f, 0.92f);
            cam.farClipPlane = Mathf.Max(cam.farClipPlane, 1400f);
            var urpCam = cam.GetComponent<UniversalAdditionalCameraData>();
            if (urpCam == null) urpCam = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderPostProcessing = true;
            urpCam.renderShadows = true;
        }

        var mainLight = Object.FindAnyObjectByType<Light>();
        if (mainLight != null && mainLight.type == LightType.Directional)
        {
            mainLight.color = sunColor;
            mainLight.intensity = 1.75f;
            mainLight.shadows = LightShadows.Soft;
            mainLight.shadowStrength = 0.76f;
            mainLight.transform.rotation = Quaternion.Euler(sunAngleX, sunAngleY, 0f);
            RenderSettings.sun = mainLight;
        }

        EnsureGlobalPostProcessingVolume();
        DynamicGI.UpdateEnvironment();
    }

    static void EnsureGlobalPostProcessingVolume()
    {
        var existingVolume = Object.FindAnyObjectByType<Volume>();
        if (existingVolume != null)
        {
            if (existingVolume.profile != null && existingVolume.profile.TryGet<ColorAdjustments>(out var existingColor))
            {
                existingColor.postExposure.value = 0.24f;
                existingColor.contrast.value = 16f;
                existingColor.saturation.value = 28f;
            }
            return;
        }
        var volumeGo = new GameObject("Global Post-Processing Volume");
        var volume = volumeGo.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 1f;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();

        var tonemapping = profile.Add<Tonemapping>(true);
        tonemapping.mode.value = TonemappingMode.ACES;

        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.value = 0.90f;
        bloom.intensity.value = 0.36f;
        bloom.scatter.value = 0.68f;

        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.value = 0.14f;
        vignette.smoothness.value = 0.35f;

        var colorAdj = profile.Add<ColorAdjustments>(true);
        colorAdj.postExposure.value = 0.24f;
        colorAdj.contrast.value = 16f;
        colorAdj.saturation.value = 28f;

        volume.profile = profile;
    }

    public static Material GetAsphaltMaterial(Vector2 tiling)
    {
        return CreateTexturedMaterial("AsfaltoRealistaVivo_" + tiling, new Color(0.20f, 0.22f, 0.26f), new Color(0.32f, 0.34f, 0.38f),
            128, 18f, 0.22f, 0.05f, tiling, 1.35f);
    }

    public static Material GetAndeanTerrainMaterial(Vector2 tiling)
    {
        string key = "TierraAndinaViva_" + tiling;
        if (materialCache.TryGetValue(key, out var cached) && cached != null) return cached;
        var texD = AndeanTerrainSystem.LoadTerrainTexture("Textures/Terrain/Terrain_AndeanEarth_D");
        var texN = AndeanTerrainSystem.LoadTerrainTexture("Textures/Terrain/Terrain_AndeanEarth_N");
        if (texD != null)
        {
            var mat = BuildPbrMaterial(texD, texN, Color.white, 0.10f, 0f, tiling);
            materialCache[key] = mat;
            return mat;
        }
        return CreateTexturedMaterial(key, new Color(0.58f, 0.43f, 0.24f), new Color(0.32f, 0.56f, 0.22f),
            128, 7.5f, 0.16f, 0.02f, tiling, 1.8f);
    }

    public static Material GetAltiplanoGrassMaterial(Vector2 tiling)
    {
        string key = "PastoAltiplano_" + tiling;
        if (materialCache.TryGetValue(key, out var cached) && cached != null) return cached;
        var texD = AndeanTerrainSystem.LoadTerrainTexture("Textures/Terrain/Terrain_AltiplanoGrass_D");
        var texN = AndeanTerrainSystem.LoadTerrainTexture("Textures/Terrain/Terrain_AltiplanoGrass_N");
        if (texD != null)
        {
            var mat = BuildPbrMaterial(texD, texN, Color.white, 0.08f, 0f, tiling);
            materialCache[key] = mat;
            return mat;
        }
        return CreateTexturedMaterial(key, new Color(0.36f, 0.44f, 0.22f), new Color(0.62f, 0.54f, 0.28f),
            128, 10f, 0.10f, 0f, tiling, 1.4f);
    }

    public static Material GetCobblestoneMaterial(Vector2 tiling)
    {
        string key = "EmpedradoRealista_" + tiling;
        if (materialCache.TryGetValue(key, out var cached) && cached != null) return cached;

        var texD = AndeanTerrainSystem.LoadTerrainTexture("Textures/Terrain/Terrain_Cobblestone_D");
        var texN = AndeanTerrainSystem.LoadTerrainTexture("Textures/Terrain/Terrain_Cobblestone_N");
        if (texD != null)
        {
            var pbrMat = BuildPbrMaterial(texD, texN, Color.white, 0.18f, 0f, tiling);
            materialCache[key] = pbrMat;
            return pbrMat;
        }

        int size = 128;
        var albedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
        var heights = new float[size, size];

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float gx = (x / 16f);
                float gy = (y / 16f) + ((int)gx % 2) * 0.5f;
                float fx = Mathf.Abs(gx - Mathf.Floor(gx) - 0.5f) * 2f;
                float fy = Mathf.Abs(gy - Mathf.Floor(gy) - 0.5f) * 2f;
                float edge = Mathf.Max(fx, fy);
                float stoneMask = Mathf.SmoothStep(0.92f, 0.68f, edge);
                float noise = Mathf.PerlinNoise(x * 0.12f, y * 0.12f);
                heights[x, y] = stoneMask * 0.8f + noise * 0.2f;

                Color mortar = new Color(0.30f, 0.25f, 0.20f);
                Color stoneCol = Color.Lerp(new Color(0.46f, 0.42f, 0.37f), new Color(0.60f, 0.53f, 0.45f), noise);
                albedo.SetPixel(x, y, Color.Lerp(mortar, stoneCol, stoneMask));
            }
        }
        albedo.Apply(true);
        albedo.wrapMode = TextureWrapMode.Repeat;
        var normal = BuildNormalMap(heights, size, 2.4f);

        var mat = BuildPbrMaterial(albedo, normal, Color.white, 0.22f, 0.05f, tiling);
        materialCache[key] = mat;
        return mat;
    }

    public static Material GetAdobeWallMaterial(Color baseTint, Vector2 tiling)
    {
        return CreateTexturedMaterial("AdobeRealista_" + baseTint + tiling,
            baseTint * 0.88f, baseTint * 1.06f, 128, 9f, 0.12f, 0.0f, tiling, 1.4f);
    }

    public static Material GetTerracottaRoofMaterial(Vector2 tiling)
    {
        string key = "TejaRealista_" + tiling;
        if (materialCache.TryGetValue(key, out var cached) && cached != null) return cached;

        int size = 128;
        var albedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
        var heights = new float[size, size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float wave = Mathf.Abs(Mathf.Sin(x * Mathf.PI / 12f));
                float row = (y % 24 < 3) ? 0.25f : 1f;
                float n = Mathf.PerlinNoise(x * 0.1f, y * 0.1f);
                float h = wave * row * 0.85f + n * 0.15f;
                heights[x, y] = h;
                Color c = Color.Lerp(new Color(0.45f, 0.18f, 0.10f), new Color(0.68f, 0.29f, 0.16f), h);
                albedo.SetPixel(x, y, c);
            }
        }
        albedo.Apply(true);
        albedo.wrapMode = TextureWrapMode.Repeat;
        var normal = BuildNormalMap(heights, size, 2.5f);
        var mat = BuildPbrMaterial(albedo, normal, Color.white, 0.26f, 0.04f, tiling);
        materialCache[key] = mat;
        return mat;
    }

    public static Material GetAguayoMaterial(Color primaryColor, Vector2 tiling)
    {
        string key = "AguayoRealista_" + primaryColor + tiling;
        if (materialCache.TryGetValue(key, out var cached) && cached != null) return cached;

        int size = 128;
        var albedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
        var heights = new float[size, size];

        Color[] patternStripes =
        {
            primaryColor,
            new Color(0.96f, 0.78f, 0.14f), // Dorado
            primaryColor * 0.75f,
            new Color(0.16f, 0.72f, 0.88f), // Turquesa
            new Color(0.92f, 0.22f, 0.38f), // Magenta
            new Color(0.18f, 0.82f, 0.45f)  // Verde coca
        };

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int stripeIdx = (x / 14) % patternStripes.Length;
                Color baseCol = patternStripes[stripeIdx];

                // Textura tejida andina (trama y urdimbre)
                float weaveX = Mathf.Abs(Mathf.Sin(x * Mathf.PI / 2f));
                float weaveY = Mathf.Abs(Mathf.Sin(y * Mathf.PI / 2f));
                float weave = (weaveX * 0.5f + weaveY * 0.5f);
                float noise = Mathf.PerlinNoise(x * 0.25f, y * 0.25f) * 0.15f;

                float h = Mathf.Clamp01(weave * 0.75f + noise);
                heights[x, y] = h;

                Color c = Color.Lerp(baseCol * 0.78f, baseCol * 1.12f, h);
                albedo.SetPixel(x, y, c);
            }
        }
        albedo.Apply(true);
        albedo.wrapMode = TextureWrapMode.Repeat;
        var normal = BuildNormalMap(heights, size, 1.8f);
        var mat = BuildPbrMaterial(albedo, normal, Color.white, 0.18f, 0.02f, tiling);
        materialCache[key] = mat;
        return mat;
    }

    /// <summary>
    /// Genera un horizonte panorámico de la Cordillera Real en 3 planos continuos (lomas, serranía y nevados)
    /// mediante mallas esculpidas y texturizadas, sin utilizar cilindros ni cubos provisionales.
    /// </summary>
    public static void BuildAndeanMountainBackdrop(Transform parent, float radius = 220f, float mountainHeight = 75f, int peakCount = 18)
    {
        float scaleMul = Mathf.Clamp(radius / 225f, 0.9f, 1.7f);
        AndeanTerrainSystem.BuildCordilleraHorizon(parent, Vector3.zero, scaleMul);
    }

    public static Material GetRockMaterial(Color tint, Vector2 tiling)
    {
        string key = "RocaRealista_" + tint + tiling;
        if (materialCache.TryGetValue(key, out var cached) && cached != null) return cached;
        var texD = AndeanTerrainSystem.LoadTerrainTexture("Textures/Terrain/Terrain_AndeanRock_D");
        var texN = AndeanTerrainSystem.LoadTerrainTexture("Textures/Terrain/Terrain_AndeanRock_N");
        if (texD != null)
        {
            Color rockTint = Color.Lerp(Color.white, tint, 0.35f);
            var mat = BuildPbrMaterial(texD, texN, rockTint, 0.16f, 0f, tiling);
            materialCache[key] = mat;
            return mat;
        }
        return CreateTexturedMaterial(key, tint * 0.78f, tint * 1.15f, 128, 6.5f, 0.18f, 0.08f, tiling, 2.4f);
    }

    public static Material GetWoodMaterial(Vector2 tiling)
    {
        return CreateTexturedMaterial("MaderaRealista_" + tiling,
            new Color(0.28f, 0.17f, 0.09f), new Color(0.44f, 0.28f, 0.15f), 128, 14f, 0.24f, 0.02f, tiling, 1.4f);
    }

    static Material CreateTexturedMaterial(string key, Color colorA, Color colorB, int size, float scale, float smoothness, float metallic, Vector2 tiling, float bumpStrength)
    {
        if (materialCache.TryGetValue(key, out var cached) && cached != null) return cached;

        var albedo = new Texture2D(size, size, TextureFormat.RGBA32, true);
        var heights = new float[size, size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;
                float n1 = Mathf.PerlinNoise(u * scale, v * scale);
                float n2 = Mathf.PerlinNoise(u * scale * 2.7f + 13.1f, v * scale * 2.7f + 7.3f) * 0.5f;
                float n3 = Mathf.PerlinNoise(u * scale * 6.4f + 31.7f, v * scale * 6.4f + 19.9f) * 0.25f;
                float h = Mathf.Clamp01((n1 + n2 + n3) / 1.75f);
                heights[x, y] = h;
                albedo.SetPixel(x, y, Color.Lerp(colorA, colorB, h));
            }
        }
        albedo.Apply(true);
        albedo.wrapMode = TextureWrapMode.Repeat;
        albedo.filterMode = FilterMode.Trilinear;

        var normal = BuildNormalMap(heights, size, bumpStrength);
        var mat = BuildPbrMaterial(albedo, normal, Color.white, smoothness, metallic, tiling);
        materialCache[key] = mat;
        return mat;
    }

    static Texture2D BuildNormalMap(float[,] heights, int size, float strength)
    {
        var normalTex = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
        for (int y = 0; y < size; y++)
        {
            int yUp = (y + 1) % size;
            int yDown = (y - 1 + size) % size;
            for (int x = 0; x < size; x++)
            {
                int xRight = (x + 1) % size;
                int xLeft = (x - 1 + size) % size;
                float dx = (heights[xRight, y] - heights[xLeft, y]) * strength;
                float dy = (heights[x, yUp] - heights[x, yDown]) * strength;
                Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                normalTex.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
            }
        }
        normalTex.Apply(true);
        normalTex.wrapMode = TextureWrapMode.Repeat;
        normalTex.filterMode = FilterMode.Trilinear;
        return normalTex;
    }

    static Material BuildPbrMaterial(Texture2D albedo, Texture2D normal, Color tint, float smoothness, float metallic, Vector2 tiling)
    {
        var mat = new Material(LitShader);
        mat.color = tint;
        mat.mainTexture = albedo;
        mat.mainTextureScale = tiling;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
        if (mat.HasProperty("_BaseMap"))
        {
            mat.SetTexture("_BaseMap", albedo);
            mat.SetTextureScale("_BaseMap", tiling);
        }
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
        if (normal != null && mat.HasProperty("_BumpMap"))
        {
            mat.EnableKeyword("_NORMALMAP");
            mat.SetTexture("_BumpMap", normal);
            mat.SetTextureScale("_BumpMap", tiling);
            if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", 1.15f);
        }
        return mat;
    }

    /// <summary>
    /// Creates a smooth, continuous 3D valley & mountain terrain mesh so the landscape has real slopes
    /// and mountains instead of cubes or spheres.
    /// </summary>
    public static GameObject CreateValleyTerrainMesh(Transform parent, string name, Vector3 center, float width, float length, int resX, int resZ, float flatCorridorHalfWidth, float maxMountainHeight)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = center;

        var mesh = new Mesh { name = name + "_Mesh" };
        if ((resX + 1) * (resZ + 1) > 65000) mesh.indexFormat = IndexFormat.UInt32;

        var vertices = new Vector3[(resX + 1) * (resZ + 1)];
        var uvs = new Vector2[vertices.Length];
        var colors = new Color[vertices.Length];
        var triangles = new int[resX * resZ * 6];

        for (int z = 0; z <= resZ; z++)
        {
            float tz = z / (float)resZ;
            float worldZ = (tz - 0.5f) * length;
            for (int x = 0; x <= resX; x++)
            {
                float tx = x / (float)resX;
                float worldX = (tx - 0.5f) * width;
                float distFromCenter = Mathf.Abs(worldX);

                // Smoothly keep the road/village corridor flat, then rise organically into Andean foothills & mountains
                float valleyFactor = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((distFromCenter - flatCorridorHalfWidth) / (width * 0.42f - flatCorridorHalfWidth)));
                float n1 = Mathf.PerlinNoise(worldX * 0.025f + 100f, worldZ * 0.025f + 100f);
                float n2 = Mathf.PerlinNoise(worldX * 0.065f + 210f, worldZ * 0.065f + 210f) * 0.45f;
                float ridge = 1f - Mathf.Abs(Mathf.PerlinNoise(worldX * 0.018f + 50f, worldZ * 0.018f + 50f) * 2f - 1f);
                float h = valleyFactor * maxMountainHeight * (n1 * 0.65f + n2 * 0.35f + ridge * valleyFactor * 0.65f);

                int idx = z * (resX + 1) + x;
                vertices[idx] = new Vector3(worldX, h - 0.15f, worldZ);
                uvs[idx] = new Vector2(tx * (width / 8f), tz * (length / 8f));
                colors[idx] = h > maxMountainHeight * 0.62f ? Color.white : new Color(0.55f, 0.42f, 0.28f);
            }
        }

        int t = 0;
        for (int z = 0; z < resZ; z++)
        {
            for (int x = 0; x < resX; x++)
            {
                int i = z * (resX + 1) + x;
                triangles[t++] = i;
                triangles[t++] = i + resX + 1;
                triangles[t++] = i + 1;
                triangles[t++] = i + 1;
                triangles[t++] = i + resX + 1;
                triangles[t++] = i + resX + 2;
            }
        }

        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.colors = colors;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = GetAndeanTerrainMaterial(new Vector2(28f, 36f));
        return go;
    }

    /// <summary>
    /// Instancia una roca esculpida en Blender (Prefab_Roca_Andina_A o B) con colisión opcional.
    /// </summary>
    public static GameObject CreateRealisticBoulder(Transform parent, string name, Vector3 position, Vector3 scale, Color rockTint, bool withCollider = true)
    {
        bool useA = Mathf.Abs(Mathf.RoundToInt(position.x + position.z)) % 2 == 0;
        string path = useA ? "Prefabs/Entorno/Prefab_Roca_Andina_A" : "Prefabs/Entorno/Prefab_Roca_Andina_B";
        float yaw = Mathf.Abs((position.x * 37f + position.z * 53f)) % 360f;
        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);

        var go = AndeanCharacterSystem.SpawnStylizedPrefab(path, parent, name, Vector3.zero, rot, scale * 0.78f);
        if (go != null)
        {
            go.transform.position = position;
            if (withCollider)
            {
                var col = go.AddComponent<SphereCollider>();
                col.center = new Vector3(0f, 0.35f, 0f);
                col.radius = 0.72f;
            }
            return go;
        }

        if (cachedBoulderMesh == null)
            cachedBoulderMesh = BuildSculptedBoulderMesh();

        go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = position;
        go.transform.localScale = scale;
        go.transform.rotation = rot;

        go.GetComponent<MeshFilter>().sharedMesh = cachedBoulderMesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = GetRockMaterial(rockTint, new Vector2(2f, 2f));
        if (withCollider)
        {
            var col = go.AddComponent<SphereCollider>();
            col.radius = 0.46f;
        }
        return go;
    }

    static Mesh BuildSculptedBoulderMesh()
    {
        var temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        var baseMesh = Object.Instantiate(temp.GetComponent<MeshFilter>().sharedMesh);
        SafeDestroy(temp);

        var verts = baseMesh.vertices;
        for (int i = 0; i < verts.Length; i++)
        {
            Vector3 v = verts[i];
            float n1 = Mathf.PerlinNoise(v.x * 2.4f + 5.1f, v.y * 2.4f + 8.3f);
            float n2 = Mathf.PerlinNoise(v.z * 3.1f + 12.7f, v.x * 3.1f + 3.9f);
            float disp = 0.72f + (n1 * 0.35f + n2 * 0.25f);
            verts[i] = new Vector3(v.x * disp, v.y * disp * 0.85f, v.z * disp);
        }
        baseMesh.vertices = verts;
        baseMesh.RecalculateNormals();
        baseMesh.RecalculateBounds();
        baseMesh.name = "SculptedAndeanBoulder";
        return baseMesh;
    }

    /// <summary>
    /// Instancia un árbol Queñua Andino (Polylepis) estilizado modelado en Blender.
    /// </summary>
    public static GameObject CreateAndeanTree(Transform parent, Vector3 position, float scale = 1f)
    {
        float yaw = Mathf.Abs(position.x * 29f + position.z * 41f) % 360f;
        var tree = AndeanCharacterSystem.SpawnStylizedPrefab(
            "Prefabs/Entorno/Prefab_Arbol_Quenua",
            parent,
            "Árbol Queñua Andino",
            Vector3.zero,
            Quaternion.Euler(0f, yaw, 0f),
            Vector3.one * scale);

        if (tree != null)
        {
            tree.transform.position = position;
            return tree;
        }

        var root = new GameObject("Árbol Queñua Andino").transform;
        if (parent != null) root.SetParent(parent, false);
        root.position = position;
        root.localScale = Vector3.one * scale;
        return root.gameObject;
    }

    /// <summary>
    /// Genera una ladera montañosa 3D continua y esculpida para el ascenso al Cerro El Calvario (Z = 56..268),
    /// ajustándose suavemente a la elevación exacta de los tramos viales sin formar escalones cúbicos.
    /// </summary>
    public static GameObject CreateSculptedCalvarioTerrainMesh(Transform parent, System.Func<float, float, float> elevationFunc, Vector3[] waypoints)
    {
        const int resX = 72;
        const int resZ = 72;
        const float minX = -115f, maxX = 145f;
        const float minZ = 56f, maxZ = 268f;

        var go = new GameObject("Macizo_Esculpido_Cerro_Calvario", typeof(MeshFilter), typeof(MeshRenderer));
        if (parent != null) go.transform.SetParent(parent, false);

        var mesh = new Mesh { name = "CalvarioSculptedSlopeMesh" };
        var verts = new Vector3[(resX + 1) * (resZ + 1)];
        var uvs = new Vector2[verts.Length];
        var tris = new int[resX * resZ * 6];

        int wpStart = Mathf.Clamp(3, 0, Mathf.Max(0, waypoints.Length - 2));
        for (int z = 0; z <= resZ; z++)
        {
            float tz = z / (float)resZ;
            float wz = Mathf.Lerp(minZ, maxZ, tz);
            float southTaper = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((wz - minZ) / 8f));

            for (int x = 0; x <= resX; x++)
            {
                float tx = x / (float)resX;
                float wx = Mathf.Lerp(minX, maxX, tx);

                // Distancia 2D mínima respecto al corredor del camino en zig-zag
                float minDist = float.MaxValue;
                Vector2 wp = new Vector2(wx, wz);
                for (int w = wpStart; w < waypoints.Length - 1; w++)
                {
                    Vector2 a = new Vector2(waypoints[w].x, waypoints[w].z);
                    Vector2 b = new Vector2(waypoints[w + 1].x, waypoints[w + 1].z);
                    Vector2 ab = b - a;
                    float lenSq = ab.sqrMagnitude;
                    float t = lenSq > 0.001f ? Mathf.Clamp01(Vector2.Dot(wp - a, ab) / lenSq) : 0f;
                    float d = Vector2.Distance(wp, a + ab * t);
                    if (d < minDist) minDist = d;
                }

                float roadElev = elevationFunc != null ? elevationFunc(wx, wz) : 0f;
                float flankFactor = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((minDist - 9f) / 28f));
                float n = Mathf.PerlinNoise(wx * 0.035f + 42f, wz * 0.035f + 19f);
                float ridge = 1f - Mathf.Abs(Mathf.PerlinNoise(wx * 0.018f + 11f, wz * 0.018f + 77f) * 2f - 1f);
                float rawY = roadElev - 0.14f + flankFactor * (n * 11f + ridge * 24f - 2.5f);
                float finalY = Mathf.Lerp(-0.25f, rawY, southTaper);

                int idx = z * (resX + 1) + x;
                verts[idx] = new Vector3(wx, finalY, wz);
                uvs[idx] = new Vector2(tx * 14f, tz * 14f);
            }
        }

        int ti = 0;
        for (int z = 0; z < resZ; z++)
        {
            for (int x = 0; x < resX; x++)
            {
                int i = z * (resX + 1) + x;
                tris[ti++] = i;
                tris[ti++] = i + resX + 1;
                tris[ti++] = i + 1;
                tris[ti++] = i + 1;
                tris[ti++] = i + resX + 1;
                tris[ti++] = i + resX + 2;
            }
        }

        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = GetRockMaterial(new Color(0.54f, 0.45f, 0.35f), new Vector2(14f, 14f));
        return go;
    }

    /// <summary>
    /// Upgrades materials on an imported FBX character while preserving all original textures and natural skin/cloth colors.
    /// </summary>
    public static void UpgradeCharacterMaterialsRealistic(Transform characterRoot, Color subtleAccentTint)
    {
        var shader = LitShader;
        foreach (var r in characterRoot.GetComponentsInChildren<Renderer>(true))
        {
            var shared = r.sharedMaterials;
            var updated = new Material[shared.Length];
            for (int i = 0; i < shared.Length; i++)
            {
                var orig = shared[i];
                var mat = new Material(shader);
                Texture mainTex = null;
                Texture normalTex = null;
                Color origColor = Color.white;

                if (orig != null)
                {
                    if (orig.HasProperty("_BaseMap") && orig.GetTexture("_BaseMap") != null)
                        mainTex = orig.GetTexture("_BaseMap");
                    else if (orig.HasProperty("_MainTex") && orig.mainTexture != null)
                        mainTex = orig.mainTexture;

                    if (orig.HasProperty("_BumpMap"))
                        normalTex = orig.GetTexture("_BumpMap");

                    if (orig.HasProperty("_BaseColor"))
                        origColor = orig.GetColor("_BaseColor");
                    else if (orig.HasProperty("_Color"))
                        origColor = orig.color;
                }

                Color finalColor = mainTex != null
                    ? Color.Lerp(Color.white, subtleAccentTint, 0.14f)
                    : Color.Lerp(origColor, subtleAccentTint, 0.35f);

                mat.color = finalColor;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", finalColor);
                if (mainTex != null)
                {
                    mat.mainTexture = mainTex;
                    if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
                }
                if (normalTex != null && mat.HasProperty("_BumpMap"))
                {
                    mat.EnableKeyword("_NORMALMAP");
                    mat.SetTexture("_BumpMap", normalTex);
                }
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.32f);
                updated[i] = mat;
            }
            r.sharedMaterials = updated;
        }
    }

    /// <summary>
    /// Escala un modelo de personaje FBX (o jerarquía de primitivas) para que tenga exactamente la altura deseada en metros del mundo.
    /// </summary>
    public static void NormalizeCharacterHeight(Transform characterRoot, float targetWorldHeight)
    {
        if (characterRoot == null) return;
        Bounds bounds = default;
        bool hasBounds = false;
        foreach (var r in characterRoot.GetComponentsInChildren<Renderer>(true))
        {
            if (!r.gameObject.activeInHierarchy) continue;
            if (!hasBounds) { bounds = r.bounds; hasBounds = true; }
            else bounds.Encapsulate(r.bounds);
        }
        if (hasBounds && bounds.size.y > 0.02f)
        {
            float factor = Mathf.Clamp(targetWorldHeight / bounds.size.y, 0.2f, 12f);
            characterRoot.localScale *= factor;
        }
    }

    // =========================================================================================
    // ESTILOS DE INTERFAZ GRÁFICA (HUD Y MENÚS ANDINOS CON BORDES DORADOS Y ALTO CONTRASTE)
    // =========================================================================================
    static Texture2D solidWhiteTex;

    static Texture2D WhiteTex
    {
        get
        {
            if (solidWhiteTex == null)
            {
                solidWhiteTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                for (int i = 0; i < 4; i++) solidWhiteTex.SetPixel(i % 2, i / 2, Color.white);
                solidWhiteTex.Apply();
            }
            return solidWhiteTex;
        }
    }

    public static void DrawSolidRect(Rect rect, Color color)
    {
        Color prev = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, WhiteTex);
        GUI.color = prev;
    }

    public static void DrawStyledPanel(Rect rect, string title, Color borderColor, Color bgColor, int titleFontSize = 15)
    {
        // Sombra exterior suave moderna
        DrawSolidRect(new Rect(rect.x + 2f, rect.y + 3f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.45f));
        // Fondo interior de alto contraste
        DrawSolidRect(rect, bgColor);

        // Borde fino y estilizado (1.2px) en lugar de recuadro grueso
        float b = 1.2f;
        Color subtleBorder = new Color(borderColor.r, borderColor.g, borderColor.b, 0.65f);
        DrawSolidRect(new Rect(rect.x, rect.y, rect.width, b), subtleBorder);
        DrawSolidRect(new Rect(rect.x, rect.yMax - b, rect.width, b), subtleBorder);
        DrawSolidRect(new Rect(rect.x, rect.y, b, rect.height), subtleBorder);
        DrawSolidRect(new Rect(rect.xMax - b, rect.y, b, rect.height), subtleBorder);

        // Listón de aguayo decorativo multicolor en el borde superior
        float stripeW = rect.width / 5f;
        Color[] ribbonCols = { new Color(0.92f, 0.22f, 0.35f), new Color(0.96f, 0.78f, 0.16f), new Color(0.18f, 0.82f, 0.48f), new Color(0.16f, 0.68f, 0.95f), new Color(0.72f, 0.25f, 0.88f) };
        for (int i = 0; i < 5; i++)
        {
            DrawSolidRect(new Rect(rect.x + i * stripeW, rect.y, stripeW, 2.5f), ribbonCols[i]);
        }

        if (!string.IsNullOrEmpty(title))
        {
            Rect headerRect = new Rect(rect.x + 4f, rect.y + 4f, rect.width - 8f, 24f);
            DrawSolidRect(headerRect, new Color(borderColor.r * 0.22f, borderColor.g * 0.18f, borderColor.b * 0.10f, 0.92f));
            DrawSolidRect(new Rect(rect.x + 4f, rect.y + 27.5f, rect.width - 8f, 1f), subtleBorder);
            DrawStyledLabel(headerRect, title, titleFontSize, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.55f));
        }
    }

    public static void DrawStyledCard(Rect rect, string headerTitle, Color accentColor, Color bgColor, int titleFontSize = 11)
    {
        // Sombra suave translúcida
        DrawSolidRect(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.38f));
        // Fondo translúcido tipo cristal esmerilado
        DrawSolidRect(rect, bgColor);

        // Borde fino 1px sutil
        Color subtleBorder = new Color(accentColor.r, accentColor.g, accentColor.b, 0.42f);
        float b = 1f;
        DrawSolidRect(new Rect(rect.x, rect.y, rect.width, b), subtleBorder);
        DrawSolidRect(new Rect(rect.x, rect.yMax - b, rect.width, b), subtleBorder);
        DrawSolidRect(new Rect(rect.x, rect.y, b, rect.height), subtleBorder);
        DrawSolidRect(new Rect(rect.xMax - b, rect.y, b, rect.height), subtleBorder);

        // Franja de acento superior con el color del jugador o tema
        DrawSolidRect(new Rect(rect.x, rect.y, rect.width, 3f), accentColor);

        if (!string.IsNullOrEmpty(headerTitle))
        {
            Rect hRect = new Rect(rect.x + 8f, rect.y + 4f, rect.width - 16f, 20f);
            DrawStyledLabel(hRect, headerTitle, titleFontSize, TextAnchor.MiddleLeft, new Color(1f, 0.92f, 0.65f));
        }
    }

    public static void DrawStyledLabel(Rect rect, string text, int fontSize, TextAnchor align, Color textColor)
    {
        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = fontSize,
            fontStyle = FontStyle.Bold,
            alignment = align,
            wordWrap = true,
            clipping = TextClipping.Clip
        };
        style.normal.textColor = new Color(0f, 0f, 0f, 0.92f);
        GUI.Label(new Rect(rect.x + 1.5f, rect.y + 1.5f, rect.width, rect.height), text, style);
        style.normal.textColor = textColor;
        GUI.Label(rect, text, style);
    }

    public static bool DrawStyledButton(Rect rect, string label, Color baseColor, int fontSize = 14)
    {
        Vector2 mousePos = Event.current != null ? Event.current.mousePosition : Vector2.zero;
        bool hovered = rect.Contains(mousePos);

        Color borderCol = hovered ? new Color(1f, 0.95f, 0.55f, 1f) : new Color(0.95f, 0.76f, 0.28f, 0.92f);
        Color fillCol = hovered ? Color.Lerp(baseColor, Color.white, 0.20f) : baseColor;

        DrawSolidRect(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.55f));
        DrawSolidRect(rect, borderCol);
        DrawSolidRect(new Rect(rect.x + 2f, rect.y + 2f, rect.width - 4f, rect.height - 4f), fillCol);

        DrawStyledLabel(rect, label, fontSize, TextAnchor.MiddleCenter, Color.white);

        Color prev = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, 0.01f);
        bool clicked = GUI.Button(rect, "");
        GUI.color = prev;
        return clicked;
    }
}
