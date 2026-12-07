using System;
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Sistema unificado de generación de terrenos reales de Unity (`Terrain` + `TerrainData` + 5 capas PBR
/// con mapas de normales y splatmaps orgánicos) y horizonte panorámico en 3 planos de la Cordillera Real
/// para los 3 niveles de "La Bicicleta de los Huancas: La Gran Carrera".
/// </summary>
public static class AndeanTerrainSystem
{
    public const int HeightRes = 257;
    public const int AlphaRes  = 256;

    struct LayerSpec
    {
        public string name;
        public string resBase;
        public Vector2 tileSize;
        public float smoothness;
        public float normalScale;
    }

    static readonly LayerSpec[] DefaultLayers =
    {
        new LayerSpec { name = "Layer_AndeanEarth",      resBase = "Textures/Terrain/Terrain_AndeanEarth",      tileSize = new Vector2(17f, 17f), smoothness = 0.08f, normalScale = 1.05f },
        new LayerSpec { name = "Layer_AltiplanoGrass",   resBase = "Textures/Terrain/Terrain_AltiplanoGrass",   tileSize = new Vector2(23f, 23f), smoothness = 0.06f, normalScale = 1.05f },
        new LayerSpec { name = "Layer_AndeanRock",       resBase = "Textures/Terrain/Terrain_AndeanRock",       tileSize = new Vector2(19f, 19f), smoothness = 0.14f, normalScale = 1.20f },
        new LayerSpec { name = "Layer_Cobblestone",      resBase = "Textures/Terrain/Terrain_Cobblestone",      tileSize = new Vector2(9f, 9f),   smoothness = 0.16f, normalScale = 1.15f },
        new LayerSpec { name = "Layer_DirtGravelTrail",  resBase = "Textures/Terrain/Terrain_DirtGravelTrail",  tileSize = new Vector2(11f, 11f), smoothness = 0.10f, normalScale = 1.10f },
    };

    static readonly TerrainLayer[] CachedLayers = new TerrainLayer[DefaultLayers.Length];

    public static Texture2D LoadTerrainTexture(string resourcesPath)
    {
        var tex = Resources.Load<Texture2D>(resourcesPath);
        if (tex != null) return tex;
#if UNITY_EDITOR
        string assetPath = "Assets/Resources/" + resourcesPath + ".png";
        tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        if (tex != null) return tex;
#endif
        return null;
    }

    public static TerrainLayer[] GetTerrainLayers(string persistDir = null)
    {
        var layers = new TerrainLayer[DefaultLayers.Length];
        for (int i = 0; i < DefaultLayers.Length; i++)
        {
            var spec = DefaultLayers[i];
#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(persistDir) && !Application.isPlaying)
            {
                if (!System.IO.Directory.Exists(persistDir))
                    System.IO.Directory.CreateDirectory(persistDir);
                string layerPath = $"{persistDir}/{spec.name}.terrainlayer";
                var asset = AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath);
                if (asset == null)
                {
                    asset = new TerrainLayer();
                    AssetDatabase.CreateAsset(asset, layerPath);
                }
                ConfigureTerrainLayer(asset, spec);
                EditorUtility.SetDirty(asset);
                layers[i] = asset;
                continue;
            }
#endif
            if (CachedLayers[i] == null)
                CachedLayers[i] = new TerrainLayer { name = spec.name };
            ConfigureTerrainLayer(CachedLayers[i], spec);
            layers[i] = CachedLayers[i];
        }
        return layers;
    }

    static void ConfigureTerrainLayer(TerrainLayer layer, LayerSpec spec)
    {
        layer.diffuseTexture = LoadTerrainTexture(spec.resBase + "_D");
        layer.normalMapTexture = LoadTerrainTexture(spec.resBase + "_N");
        layer.tileSize = spec.tileSize;
        layer.tileOffset = Vector2.zero;
        layer.metallic = 0f;
        layer.smoothness = spec.smoothness;
        layer.specular = Color.black;
        layer.normalScale = spec.normalScale;
    }

    static Material GetTerrainMaterial()
    {
        Shader terrainShader = Shader.Find("Universal Render Pipeline/Terrain/Lit")
                            ?? Shader.Find("Nature/Terrain/Standard")
                            ?? RealisticEnvironmentGenerator.LitShader;
        return terrainShader != null ? new Material(terrainShader) : null;
    }

    static GameObject FinalizeTerrain(
        string objectName, Transform parent, Vector3 origin, Vector3 size,
        float[,] heights, float[,,] splats, bool addCollider, string persistDataAssetPath = null)
    {
        TerrainData data = null;
        string persistDir = null;
#if UNITY_EDITOR
        if (!string.IsNullOrEmpty(persistDataAssetPath) && !Application.isPlaying)
        {
            persistDir = System.IO.Path.GetDirectoryName(persistDataAssetPath)?.Replace("\\", "/");
            if (!string.IsNullOrEmpty(persistDir) && !System.IO.Directory.Exists(persistDir))
                System.IO.Directory.CreateDirectory(persistDir);
            data = AssetDatabase.LoadAssetAtPath<TerrainData>(persistDataAssetPath);
            if (data == null)
            {
                data = new TerrainData();
                AssetDatabase.CreateAsset(data, persistDataAssetPath);
            }
        }
#endif
        if (data == null) data = new TerrainData();

        data.heightmapResolution = HeightRes;
        data.alphamapResolution  = AlphaRes;
        data.baseMapResolution   = 256;
        data.size                = size;
        data.terrainLayers       = GetTerrainLayers(persistDir);
        data.SetHeights(0, 0, heights);
        data.SetAlphamaps(0, 0, splats);
#if UNITY_EDITOR
        if (!string.IsNullOrEmpty(persistDataAssetPath) && !Application.isPlaying)
            EditorUtility.SetDirty(data);
#endif

        GameObject terrainGo = Terrain.CreateTerrainGameObject(data);
        terrainGo.name = objectName;
        if (parent != null) terrainGo.transform.SetParent(parent, false);
        terrainGo.transform.position = origin;

        var terrain = terrainGo.GetComponent<Terrain>();
        if (terrain != null)
        {
            terrain.materialTemplate = GetTerrainMaterial();
            terrain.heightmapPixelError = 4f;
            terrain.basemapDistance = 500f;
            terrain.drawInstanced = false;
            terrain.shadowCastingMode = ShadowCastingMode.On;
        }

        var collider = terrainGo.GetComponent<TerrainCollider>();
        if (collider != null)
        {
            if (addCollider) collider.terrainData = data;
            else RealisticEnvironmentGenerator.SafeDestroy(collider);
        }

        return terrainGo;
    }

    static float Fbm(float x, float z, float freq, int octaves = 4)
    {
        float sum = 0f, amp = 0.5f, norm = 0f, f = freq;
        for (int i = 0; i < octaves; i++)
        {
            sum += Mathf.PerlinNoise(x * f + 71.3f * (i + 1), z * f + 39.7f * (i + 1)) * amp;
            norm += amp;
            f *= 2.03f;
            amp *= 0.5f;
        }
        return sum / Mathf.Max(0.0001f, norm);
    }

    static float DistanceToSegment2D(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lenSq = ab.sqrMagnitude;
        if (lenSq < 0.0001f) return Vector2.Distance(p, a);
        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
        return Vector2.Distance(p, a + ab * t);
    }

    static void WriteNormalizedSplat(float[,,] splats, int iz, int ix, float wEarth, float wGrass, float wRock, float wCobble, float wTrail)
    {
        wEarth  = Mathf.Max(0f, wEarth);
        wGrass  = Mathf.Max(0f, wGrass);
        wRock   = Mathf.Max(0f, wRock);
        wCobble = Mathf.Max(0f, wCobble);
        wTrail  = Mathf.Max(0f, wTrail);
        float sum = wEarth + wGrass + wRock + wCobble + wTrail;
        if (sum < 0.0001f) { wEarth = 1f; sum = 1f; }
        splats[iz, ix, 0] = wEarth  / sum;
        splats[iz, ix, 1] = wGrass  / sum;
        splats[iz, ix, 2] = wRock   / sum;
        splats[iz, ix, 3] = wCobble / sum;
        splats[iz, ix, 4] = wTrail  / sum;
    }

    // =========================================================================
    // NIVEL 1: TERRAIN + PLAZA EMPRERADA + COLINAS DE PUCARANI
    // =========================================================================
    public static GameObject BuildFiestaTerrain(Transform parent, string persistAssetPath = null)
    {
        const float Span = 520f;
        const float MinY = -6f;
        const float MaxH = 72f;
        Vector3 origin = new Vector3(-Span * 0.5f, MinY, -Span * 0.5f);

        var heights = new float[HeightRes, HeightRes];
        for (int iz = 0; iz < HeightRes; iz++)
        {
            float wz = origin.z + (iz / (float)(HeightRes - 1)) * Span;
            for (int ix = 0; ix < HeightRes; ix++)
            {
                float wx = origin.x + (ix / (float)(HeightRes - 1)) * Span;
                float ex = Mathf.Max(0f, Mathf.Abs(wx) - 66f);
                float ez = Mathf.Max(0f, Mathf.Abs(wz) - 68f);
                float edgeDist = Mathf.Sqrt(ex * ex + ez * ez);
                float hillMask = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(edgeDist / 52f));

                float rolling = Fbm(wx, wz, 0.011f, 4);
                float ridge = 1f - Mathf.Abs(Mathf.PerlinNoise(wx * 0.007f + 19f, wz * 0.007f + 53f) * 2f - 1f);
                float hWorld = hillMask * (rolling * 14f + ridge * 13f);
                heights[iz, ix] = Mathf.Clamp01((hWorld - MinY) / MaxH);
            }
        }

        // Radial fairground walkways connecting Plaza center to Church, Stage, Rides & 6 Booths
        Vector2[] radialTargets =
        {
            new Vector2(0f, -52f),   // Iglesia Colonial
            new Vector2(0f,  46f),   // Escenario Principal
            new Vector2(-46f, 16f),  // Noria Andina
            new Vector2(46f,  16f),  // Carrusel Andino
            new Vector2(-34f, -18f), // Puntería
            new Vector2(-34f,  18f), // Ritmo
            new Vector2(34f,  -18f), // Aros
            new Vector2(34f,   18f), // Memoria
            new Vector2(0f,    32f), // Ofrenda
        };

        var splats = new float[AlphaRes, AlphaRes, 5];
        for (int iz = 0; iz < AlphaRes; iz++)
        {
            float wz = origin.z + (iz / (float)(AlphaRes - 1)) * Span;
            for (int ix = 0; ix < AlphaRes; ix++)
            {
                float wx = origin.x + (ix / (float)(AlphaRes - 1)) * Span;
                float noise = Fbm(wx, wz, 0.055f, 3);
                float macro = Fbm(wx + 200f, wz + 200f, 0.018f, 3);

                // Central colonial plaza (X [-54..54], Z [-50..58]) with organic feathered perimeter
                float px = Mathf.Abs(wx) - 50f;
                float pz = Mathf.Abs(wz - 4f) - 48f;
                float plazaSigned = Mathf.Max(px, pz) + (noise - 0.5f) * 8.5f;
                float cobblePlaza = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((plazaSigned + 1.5f) / 6.5f));

                // Radial fairground dirt/stone walkways
                float minPathDist = 999f;
                Vector2 wp = new Vector2(wx, wz);
                for (int r = 0; r < radialTargets.Length; r++)
                    minPathDist = Mathf.Min(minPathDist, DistanceToSegment2D(wp, new Vector2(0f, -4f), radialTargets[r]));
                float pathW = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((minPathDist + (noise - 0.5f) * 1.6f - 2.6f) / 2.8f));

                float distOutside = Mathf.Max(0f, Mathf.Sqrt(Mathf.Max(0f, Mathf.Abs(wx) - 66f) * Mathf.Max(0f, Mathf.Abs(wx) - 66f)
                                                            + Mathf.Max(0f, Mathf.Abs(wz) - 68f) * Mathf.Max(0f, Mathf.Abs(wz) - 68f)));
                float rockW  = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((distOutside - 35f) / 70f)) * Mathf.SmoothStep(0.35f, 0.78f, macro);
                float grassW = (1f - cobblePlaza) * (1f - rockW * 0.7f) * Mathf.SmoothStep(0.25f, 0.75f, macro * 0.7f + noise * 0.3f);
                float earthW = (1f - cobblePlaza) * Mathf.Clamp01(0.45f + (1f - macro) * 0.55f);

                WriteNormalizedSplat(splats, iz, ix, earthW, grassW, rockW, cobblePlaza, pathW * 0.65f);
            }
        }

        var tGo = FinalizeTerrain("Terreno_Pucarani_Nivel1", parent, origin, new Vector3(Span, MaxH, Span), heights, splats, true, persistAssetPath);
        BuildCordilleraHorizon(parent, Vector3.zero, 1.0f);
        return tGo;
    }

    // =========================================================================
    // NIVEL 2: TERRAIN URBANO Y RURAL DE PUCARANI (CERO CUBOS DE CALLES)
    // =========================================================================
    public static GameObject BuildVillageTerrain(Transform parent, string persistAssetPath = null)
    {
        const float Span = 520f;
        const float MinY = -6f;
        const float MaxH = 80f;
        Vector3 origin = new Vector3(-Span * 0.5f, MinY, -Span * 0.5f);

        var heights = new float[HeightRes, HeightRes];
        for (int iz = 0; iz < HeightRes; iz++)
        {
            float wz = origin.z + (iz / (float)(HeightRes - 1)) * Span;
            for (int ix = 0; ix < HeightRes; ix++)
            {
                float wx = origin.x + (ix / (float)(HeightRes - 1)) * Span;
                float ex = Mathf.Max(0f, Mathf.Abs(wx) - 104f);
                float ez = Mathf.Max(0f, Mathf.Abs(wz) - 104f);
                float edgeDist = Mathf.Sqrt(ex * ex + ez * ez);
                float hillMask = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(edgeDist / 55f));

                float rolling = Fbm(wx, wz, 0.010f, 4);
                float ridge = 1f - Mathf.Abs(Mathf.PerlinNoise(wx * 0.008f + 41f, wz * 0.008f + 17f) * 2f - 1f);
                float hWorld = hillMask * (rolling * 16f + ridge * 17f);
                heights[iz, ix] = Mathf.Clamp01((hWorld - MinY) / MaxH);
            }
        }

        // All main avenues, perimeter rural lanes and side spurs integrated naturally into splatmap
        Vector2[][] roadSegs =
        {
            new[] { new Vector2(0f, -104f),   new Vector2(0f, 84f) },    // Avenida Central N-S -> Taller
            new[] { new Vector2(-104f, 0f),   new Vector2(104f, 0f) },   // Avenida Transversal E-O
            new[] { new Vector2(-58f, -72f),  new Vector2(-58f, 72f) },  // Calle Oeste
            new[] { new Vector2(58f, -72f),   new Vector2(58f, 72f) },   // Calle Este
            new[] { new Vector2(-72f, -58f),  new Vector2(72f, -58f) },  // Calle Sur
            new[] { new Vector2(-72f, 58f),   new Vector2(72f, 58f) },   // Calle Norte
            new[] { new Vector2(-58f, 24f),   new Vector2(-78f, 24f) },  // Acceso Gran Feria Comercial
            new[] { new Vector2(58f, -28f),   new Vector2(76f, -28f) },  // Acceso Corral y Silos
        };

        var splats = new float[AlphaRes, AlphaRes, 5];
        for (int iz = 0; iz < AlphaRes; iz++)
        {
            float wz = origin.z + (iz / (float)(AlphaRes - 1)) * Span;
            for (int ix = 0; ix < AlphaRes; ix++)
            {
                float wx = origin.x + (ix / (float)(AlphaRes - 1)) * Span;
                float noise = Fbm(wx, wz, 0.055f, 3);
                float macro = Fbm(wx + 120f, wz + 310f, 0.017f, 3);
                Vector2 wp = new Vector2(wx, wz);

                // Central colonial stone plaza (~25m radius)
                float plazaD = wp.magnitude + (noise - 0.5f) * 4.5f;
                float cobblePlaza = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((plazaD - 22f) / 6.5f));

                // Compacted dirt/gravel roads & rural trails (slightly wider on main avenues)
                float trailWeight = 0f;
                for (int r = 0; r < roadSegs.Length; r++)
                {
                    float halfW = r < 2 ? 5.2f : 3.8f;
                    float d = DistanceToSegment2D(wp, roadSegs[r][0], roadSegs[r][1]) + (noise - 0.5f) * 1.4f;
                    float w = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((d - halfW) / 2.8f));
                    trailWeight = Mathf.Max(trailWeight, w);
                }

                float edgeOut = Mathf.Max(0f, Mathf.Max(Mathf.Abs(wx), Mathf.Abs(wz)) - 104f);
                float rockW  = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((edgeOut - 30f) / 65f)) * Mathf.SmoothStep(0.32f, 0.78f, macro);
                float grassW = (1f - cobblePlaza) * (1f - trailWeight * 0.85f) * (1f - rockW * 0.6f) * Mathf.SmoothStep(0.22f, 0.76f, macro * 0.72f + noise * 0.28f);
                float earthW = (1f - cobblePlaza) * (1f - trailWeight * 0.75f) * Mathf.Clamp01(0.42f + (1f - macro) * 0.58f);

                WriteNormalizedSplat(splats, iz, ix, earthW, grassW, rockW, cobblePlaza, trailWeight * 1.35f);
            }
        }

        var tGo = FinalizeTerrain("Terreno_Pucarani_Nivel2", parent, origin, new Vector3(Span, MaxH, Span), heights, splats, true, persistAssetPath);
        BuildCordilleraHorizon(parent, Vector3.zero, 1.05f);
        return tGo;
    }

    // =========================================================================
    // NIVEL 3: TERRAIN CONTINUO DEL VALLE Y CERRO EL CALVARIO + CIRCUITO MTB
    // =========================================================================
    public static GameObject BuildCalvarioTerrain(Transform parent, Func<float, float, float> elevFunc, Vector3[] waypoints, string persistAssetPath = null)
    {
        const float Span = 760f;
        const float MinY = -10f;
        const float MaxH = 135f;
        Vector3 origin = new Vector3(-Span * 0.5f, MinY, 60f - Span * 0.5f);

        Vector3 bridgeCenter = (waypoints != null && waypoints.Length > 4)
            ? Vector3.Lerp(waypoints[3], waypoints[4], 0.45f)
            : new Vector3(8f, 2f, 68f);

        Vector2 summitPos2D = (waypoints != null && waypoints.Length > 0)
            ? new Vector2(waypoints[waypoints.Length - 1].x, waypoints[waypoints.Length - 1].z)
            : new Vector2(15f, 238f);
        Vector2 summitPlateauCenter = new Vector2(summitPos2D.x, summitPos2D.y + 8f);

        int wpStart = waypoints != null ? Mathf.Clamp(3, 0, Mathf.Max(0, waypoints.Length - 2)) : 0;

        var heights = new float[HeightRes, HeightRes];
        var worldYGrid = new float[HeightRes, HeightRes];

        for (int iz = 0; iz < HeightRes; iz++)
        {
            float wz = origin.z + (iz / (float)(HeightRes - 1)) * Span;
            float calvarioStartBlend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((wz - 52f) / 14f));

            for (int ix = 0; ix < HeightRes; ix++)
            {
                float wx = origin.x + (ix / (float)(HeightRes - 1)) * Span;
                Vector2 wp = new Vector2(wx, wz);

                // Keep city sector Z <= 52 cleanly below Blender-OSM town streets (y = -0.04m)
                float townMarginX = Mathf.Max(0f, Mathf.Abs(wx) - 215f);
                float townMarginZ = wz < -185f ? (-185f - wz) : (wz > 265f ? (wz - 265f) : 0f);
                float outerValleyDist = Mathf.Sqrt(townMarginX * townMarginX + townMarginZ * townMarginZ);
                float outerFoothill = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(outerValleyDist / 65f))
                                    * (Fbm(wx, wz, 0.008f, 4) * 26f + 6f);

                float mountainH = 0f;
                if (calvarioStartBlend > 0.001f && waypoints != null && waypoints.Length > 1)
                {
                    float minMtnDist = float.MaxValue;
                    for (int w = wpStart; w < waypoints.Length - 1; w++)
                    {
                        float d = DistanceToSegment2D(wp, new Vector2(waypoints[w].x, waypoints[w].z), new Vector2(waypoints[w + 1].x, waypoints[w + 1].z));
                        if (d < minMtnDist) minMtnDist = d;
                    }

                    float roadElev = elevFunc != null ? elevFunc(wx, wz) : 0f;
                    float benchY = roadElev - 0.04f;
                    float summitPlateauDist = Vector2.Distance(wp, summitPlateauCenter);
                    float summitFlatMask = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((summitPlateauDist - 24f) / 22f));
                    benchY = Mathf.Lerp(benchY, 34.96f, summitFlatMask);

                    float flankMask = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((minMtnDist - 8.2f) / 26f)) * (1f - summitFlatMask);
                    float ridgeN = Fbm(wx, wz, 0.018f, 4);
                    float crag = 1f - Mathf.Abs(Mathf.PerlinNoise(wx * 0.015f + 11f, wz * 0.015f + 77f) * 2f - 1f);
                    float flankOffset = flankMask * (ridgeN * 14f + crag * 22f - 2.2f);
                    if (wz > 266f)
                        flankOffset = Mathf.Min(flankOffset, 12f) - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((wz - 270f) / 55f)) * 18f;

                    // Real carved creek ravine beneath the wooden log bridge
                    float bridgeDist = Vector2.Distance(wp, new Vector2(bridgeCenter.x, bridgeCenter.z));
                    float ravineCut = Mathf.Exp(-(bridgeDist * bridgeDist) / (9.5f * 9.5f)) * 3.1f;

                    mountainH = calvarioStartBlend * (benchY + flankOffset - ravineCut);
                }

                float hWorld = Mathf.Max(-0.04f + outerFoothill + mountainH, -3.5f);
                if (calvarioStartBlend <= 0.001f && outerValleyDist <= 0.001f)
                    hWorld = -0.04f;

                worldYGrid[iz, ix] = hWorld;
                heights[iz, ix] = Mathf.Clamp01((hWorld - MinY) / MaxH);
            }
        }

        var splats = new float[AlphaRes, AlphaRes, 5];
        for (int iz = 0; iz < AlphaRes; iz++)
        {
            float wz = origin.z + (iz / (float)(AlphaRes - 1)) * Span;
            int hz = Mathf.Clamp(Mathf.RoundToInt((iz / (float)(AlphaRes - 1)) * (HeightRes - 1)), 1, HeightRes - 2);
            for (int ix = 0; ix < AlphaRes; ix++)
            {
                float wx = origin.x + (ix / (float)(AlphaRes - 1)) * Span;
                int hx = Mathf.Clamp(Mathf.RoundToInt((ix / (float)(AlphaRes - 1)) * (HeightRes - 1)), 1, HeightRes - 2);
                Vector2 wp = new Vector2(wx, wz);

                float noise = Fbm(wx, wz, 0.048f, 3);
                float macro = Fbm(wx + 90f, wz + 230f, 0.014f, 3);

                // Trail corridor across all 7 waypoint segments
                float minTrailDist = 999f;
                if (waypoints != null)
                {
                    for (int w = 0; w < waypoints.Length - 1; w++)
                        minTrailDist = Mathf.Min(minTrailDist, DistanceToSegment2D(wp, new Vector2(waypoints[w].x, waypoints[w].z), new Vector2(waypoints[w + 1].x, waypoints[w + 1].z)));
                }
                float trailMask = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((minTrailDist + (noise - 0.5f) * 1.6f - 5.2f) / 3.4f));

                // Local terrain slope for exposed rocky mountain cliffs
                float dxH = worldYGrid[hz, hx + 1] - worldYGrid[hz, hx - 1];
                float dzH = worldYGrid[hz + 1, hx] - worldYGrid[hz - 1, hx];
                float cellMeters = (Span / (HeightRes - 1)) * 2f;
                float slope = Mathf.Sqrt(dxH * dxH + dzH * dzH) / cellMeters;

                // Summit sanctuary colonial stone courtyard strictly on flat summit plateau
                float sumD = Vector2.Distance(wp, summitPlateauCenter) + (noise - 0.5f) * 3.5f;
                float flatCheck = 1f - Mathf.SmoothStep(0.10f, 0.16f, slope);
                float cobbleSummit = (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((sumD - 17f) / 5f))) * flatCheck;

                float rockW = Mathf.SmoothStep(0.18f, 0.48f, slope) + Mathf.SmoothStep(10f, 28f, worldYGrid[hz, hx]) * 0.45f;
                rockW *= (1f - trailMask * 0.8f) * (1f - cobbleSummit * 0.9f);
                float grassW = (1f - trailMask * 0.85f) * (1f - cobbleSummit) * (1f - Mathf.Clamp01(rockW)) * Mathf.SmoothStep(0.24f, 0.78f, macro * 0.7f + noise * 0.3f);
                float earthW = (1f - trailMask * 0.75f) * (1f - cobbleSummit) * Mathf.Clamp01(0.45f + (1f - macro) * 0.55f);

                WriteNormalizedSplat(splats, iz, ix, earthW, grassW, rockW, cobbleSummit * 1.4f, trailMask * 1.45f);
            }
        }

        var tGo = FinalizeTerrain("Terreno_El_Calvario_Nivel3", parent, origin, new Vector3(Span, MaxH, Span), heights, splats, false, persistAssetPath);
        BuildCordilleraHorizon(parent, new Vector3(0f, 0f, 60f), 1.48f);
        return tGo;
    }

    // =========================================================================
    // HORIZONTE 3D CONTINUO EN 3 CAPAS DE LA CORDILLERA REAL (ZERO CILINDROS)
    // =========================================================================
    public static GameObject BuildCordilleraHorizon(Transform parent, Vector3 center, float scaleMul = 1f)
    {
        if (parent != null)
        {
            var existing = parent.Find("Horizonte_Cordillera_Real_Pucarani");
            if (existing != null) return existing.gameObject;
        }
        var existingGlobal = GameObject.Find("Horizonte_Cordillera_Real_Pucarani");
        if (existingGlobal != null) return existingGlobal;

        var root = new GameObject("Horizonte_Cordillera_Real_Pucarani").transform;
        if (parent != null) root.SetParent(parent, false);
        root.position = center;
        root.localScale = Vector3.one * scaleMul;

        string[] prefabPaths =
        {
            "Prefabs/Entorno/Prefab_Cordillera_Lomas_Cercanas",
            "Prefabs/Entorno/Prefab_Cordillera_Serrania_Media",
            "Prefabs/Entorno/Prefab_Cordillera_Real_Nevados"
        };
        string[] texNames =
        {
            "Textures/Terrain/Cordillera_NearFoothills_D",
            "Textures/Terrain/Cordillera_MidRidges_D",
            "Textures/Terrain/Cordillera_RealSnow_D"
        };

        bool anyFromPrefab = false;
        for (int i = 0; i < 3; i++)
        {
            var spawned = AndeanCharacterSystem.SpawnStylizedPrefab(prefabPaths[i], root, "Capa_Cordillera_" + (i + 1), Vector3.zero, Quaternion.identity, Vector3.one);
            if (spawned != null)
            {
                anyFromPrefab = true;
                var tex = LoadTerrainTexture(texNames[i]);
                if (tex != null)
                {
                    tex.wrapModeU = TextureWrapMode.Repeat;
                    tex.wrapModeV = TextureWrapMode.Clamp;
                }
                foreach (var r in spawned.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.sharedMaterial != null && tex != null && r.sharedMaterial.mainTexture == null)
                        r.sharedMaterial = CreateCordilleraMaterial(tex, i == 2 ? Color.white : new Color(0.95f, 0.93f, 0.90f));
                }
            }
        }

        if (!anyFromPrefab)
        {
            BuildCordilleraMeshRing(root, "Capa_Cordillera_1_Lomas",    texNames[0], 265f, 310f, 355f, -14f,  8f,  24f, 128, 6, 1.2f, false);
            BuildCordilleraMeshRing(root, "Capa_Cordillera_2_Serrania", texNames[1], 360f, 425f, 490f, -20f, 24f,  58f, 144, 7, 4.7f, false);
            BuildCordilleraMeshRing(root, "Capa_Cordillera_3_Nevados",  texNames[2], 495f, 575f, 655f, -28f, 62f, 158f, 168, 8, 8.3f, true);
        }

        return root.gameObject;
    }

    static Material CreateCordilleraMaterial(Texture2D tex, Color tint)
    {
        var mat = new Material(RealisticEnvironmentGenerator.LitShader) { color = tint };
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
        if (tex != null)
        {
            tex.wrapModeU = TextureWrapMode.Repeat;
            tex.wrapModeV = TextureWrapMode.Clamp;
            mat.mainTexture = tex;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        }
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.05f);
        return mat;
    }

    static float RidgeWave(float theta, float freq, float seed)
    {
        return 0.55f * Mathf.Sin(theta * freq + seed)
             + 0.30f * Mathf.Cos(theta * (freq * 2f + 1f) - seed * 1.7f)
             + 0.15f * Mathf.Sin(theta * (freq * 4f + 3f) + seed * 2.9f);
    }

    static void BuildCordilleraMeshRing(
        Transform parent, string name, string texPath,
        float rIn, float rCrest, float rOut, float baseY, float minH, float maxH,
        int azSegs, int radSteps, float seed, bool isRealPeaks)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent, false);

        int totalRings = radSteps * 2 + 1;
        int azCols = azSegs + 1; // duplicate seam column so U wraps cleanly from 0 to 2
        var verts = new Vector3[totalRings * azCols];
        var uvs   = new Vector2[verts.Length];
        var tris  = new int[(totalRings - 1) * azSegs * 6];

        for (int ir = 0; ir < totalRings; ir++)
        {
            float tTotal = ir / (float)(totalRings - 1);
            float rBase, elevProfile;
            if (ir <= radSteps)
            {
                float tClimb = ir / (float)radSteps;
                rBase = Mathf.Lerp(rIn, rCrest, tClimb);
                elevProfile = Mathf.Pow(Mathf.Sin(tClimb * Mathf.PI * 0.5f), 1.15f);
            }
            else
            {
                float tDesc = (ir - radSteps) / (float)radSteps;
                rBase = Mathf.Lerp(rCrest, rOut, tDesc);
                elevProfile = Mathf.Pow(Mathf.Cos(tDesc * Mathf.PI * 0.5f), 1.15f);
            }

            for (int ia = 0; ia < azCols; ia++)
            {
                float u = ia / (float)azSegs;
                float theta = u * Mathf.PI * 2f;

                float macro  = 0.5f + 0.5f * RidgeWave(theta, 4f, seed);
                float detail = 0.5f + 0.5f * RidgeWave(theta + 0.35f * tTotal, 11f, seed + 5.1f);
                float jagged = 1f - Mathf.Abs(RidgeWave(theta, 17f, seed + 13.7f));

                float crestH = Mathf.Lerp(minH, maxH, 0.58f * macro + 0.24f * detail + 0.18f * jagged);
                if (isRealPeaks)
                {
                    float illimaniN = Mathf.Exp(-Mathf.Pow((theta - 1.25f) / 0.28f, 2f)) * (0.92f + 0.08f * Mathf.Cos((theta - 1.25f) * 28f));
                    float huaynaN   = Mathf.Exp(-Mathf.Pow((theta - 1.95f) / 0.25f, 2f)) * 0.90f;
                    float illimaniS = Mathf.Exp(-Mathf.Pow((theta - 4.71f) / 0.26f, 2f)) * 0.84f;
                    crestH = Mathf.Max(crestH, maxH * Mathf.Max(illimaniN, Mathf.Max(huaynaN, illimaniS)));
                }

                float gully = Mathf.Sin(theta * 24f + elevProfile * 2.5f + seed) * (1f - Mathf.Abs(elevProfile * 2f - 1f)) * 0.06f;
                float vy = baseY + (crestH - baseY) * Mathf.Max(0f, elevProfile + gully);
                float rr = rBase + 12f * Mathf.Sin(theta * 6f + seed) * (1f - Mathf.Abs(tTotal - 0.5f) * 1.4f);

                int idx = ir * azCols + ia;
                verts[idx] = new Vector3(Mathf.Cos(theta) * rr, vy, Mathf.Sin(theta) * rr);
                float normH = Mathf.Clamp01((vy - baseY) / Mathf.Max(1f, maxH - baseY));
                uvs[idx] = new Vector2(u * 2f, normH);
            }
        }

        int ti = 0;
        for (int ir = 0; ir < totalRings - 1; ir++)
        {
            for (int ia = 0; ia < azSegs; ia++)
            {
                int i00 = ir * azCols + ia;
                int i01 = i00 + 1;
                int i10 = (ir + 1) * azCols + ia;
                int i11 = i10 + 1;

                // Winding oriented so front normals face upward (+Y) and inward toward valley
                tris[ti++] = i00; tris[ti++] = i01; tris[ti++] = i10;
                tris[ti++] = i01; tris[ti++] = i11; tris[ti++] = i10;
            }
        }

        var mesh = new Mesh { name = name + "_Mesh" };
        if (verts.Length > 65000) mesh.indexFormat = IndexFormat.UInt32;
        mesh.vertices = verts;
        mesh.uv = uvs;
        mesh.triangles = tris;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        go.GetComponent<MeshRenderer>().sharedMaterial = CreateCordilleraMaterial(LoadTerrainTexture(texPath), Color.white);
    }
}
