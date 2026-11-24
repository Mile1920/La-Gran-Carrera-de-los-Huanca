using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

/// <summary>
/// NIVEL 3: EL DESAFÍO DEL CALVARIO — LA BICICLETA DE LOS HUANCA: LA GRAN CARRERA.
/// Nivel final de ascenso de montaña con pendientes pronunciadas, gestión de resistencia/energía (Stamina),
/// puntos de descanso (Apachetas), zonas rocosas, los 5 Minijuegos Exclusivos de Montaña,
/// el desafío de Cooperación Temporal "El Camino Compartido", Minimapa Circular + Brújula,
/// y la Gran Ceremonia Final de Premiación ("CAMPEÓN DE LA GRAN CARRERA DE PUCARANI").
/// </summary>
public sealed class ThirdCalvarioLevel : MonoBehaviour
{
    const string FlyingCharacterFbxPath = "Assets/Personajes/Flying Bicycle Kick.fbx";
    const string SilverioFbxPath = "Assets/Personajes/Catwalk Walk Forward 03.fbx";
    const float MountainRoadWidth = 11.5f;
    const float SummitDistance = 780f;

    /// <summary>
    /// Nodos 3D de la Expedición sobre el Mapa de Blender (Mapa_Pucarani completo.fbx) y el ascenso en zig-zag al Cerro El Calvario.
    /// Los primeros tramos recorren las calles reales del mapa de Blender de Pucarani (Y=0) y luego suben por las curvas de montaña hasta el Santuario (Y=35m).
    /// </summary>
    static readonly Vector3[] ExpeditionWaypoints =
    {
        new Vector3(0f, 0f, -115f),     // 0: Punto de Partida en la Entrada Sur del Mapa de Blender de Pucarani
        new Vector3(-62f, 0f, -55f),    // 1: Estación 1 (Barrio Oeste del Mapa de Blender)
        new Vector3(58f, 0f, -15f),     // 2: Estación 2 (Avenida Este del Mapa de Blender)
        new Vector3(-48f, 0f, 45f),     // 3: Estación 3 (Plaza Norte del Mapa de Blender · El Camino Compartido)
        new Vector3(64f, 6.5f, 92f),    // 4: Estación 4 (Pie de Monte del Cerro Calvario · Inicio de Subida)
        new Vector3(-18f, 15.5f, 142f), // 5: Estación 5 (Curva en Herradura Media Montaña · Filo del Cóndor)
        new Vector3(68f, 25.0f, 188f),  // 6: Estación 6 (Balcón Superior de los Miradores Andinos)
        new Vector3(15f, 35.0f, 238f)   // 7: META FINAL: Santuario de la Cumbre del Cerro El Calvario
    };

    struct OrientationSignChallenge
    {
        public string signTitle;
        public string clue;
        public string[] pathOptions;
        public int correctPathIndex;
    }

    static readonly OrientationSignChallenge[] OrientationSigns =
    {
        new OrientationSignChallenge
        {
            signTitle = "SEÑAL 1 · APACHETA DEL VIENTO BLANCO",
            clue = "Las piedras blancas de la apacheta apuntan hacia donde nace el sol sobre el Huayna Potosí, evitando el barranco nublado del oeste.",
            pathOptions = new[]
            {
                "1) Tomar el Sendero Este iluminado por el amanecer andino",
                "2) Bajar hacia el pantano cerrado del oeste",
                "3) Entrar en la cueva sin salida del sur"
            },
            correctPathIndex = 0
        },
        new OrientationSignChallenge
        {
            signTitle = "SEÑAL 2 · VUELO DEL CÓNDOR REAL",
            clue = "El cóndor planea en corrientes térmicas ascendentes sobre la cresta firme de roca granítica, lejos del talud de grava suelta.",
            pathOptions = new[]
            {
                "1) Cruzar por el talud de arena movediza",
                "2) Seguir la Cresta Firme de Granito bajo el vuelo del cóndor",
                "3) Retroceder hacia la quebrada inundada"
            },
            correctPathIndex = 1
        },
        new OrientationSignChallenge
        {
            signTitle = "SEÑAL 3 · CAMPANARIO DE LA CUMBRE DEL CALVARIO",
            clue = "El eco de las campanas de la capilla del Calvario desciende por la calzada empedrada de las estaciones coloniales.",
            pathOptions = new[]
            {
                "1) Desviarse al desfiladero cortado",
                "2) Rodar por el cauce seco de piedras filosas",
                "3) Ascender por la Calzada Empedrada de las Estaciones hacia la Cumbre"
            },
            correctPathIndex = 2
        }
    };

    sealed class MountainCyclist
    {
        public int playerIndex;
        public string label;
        public string competitorName;
        public Transform bike;
        public Transform rearWheel, frontWheel;
        public Transform characterRoot, characterHips;
        public Transform compassArrow;
        public ParticleSystem dustParticles;
        public PlayableGraph graph;
        public AnimationClipPlayable clipPlayable;
        public Camera cam;

        public Vector3 worldPos;
        public float headingYaw;
        public int nextWaypointIdx = 1;
        public float distance;
        public float elevationY;
        public float speed;
        public float stamina = 100f; // 0..100% Resistencia en montaña
        public bool exhausted;
        public float exhaustedTimer;
        public float boostTimer;
        public float restBonusTimer;
        public int miradoresDiscovered;
        public int restStopsUsed;
        public int score;
        public bool finished;
        public float finishTimeSeconds;

        // Estado independiente de pregunta / estación por cámara (NO bloquea la cámara del otro jugador)
        public MountainStation activeStation;
        public float stationTimer;
        public int orientationStep;
        public float stationProgress;
        public int stationHits;
        public int stationErrors;
    }

    sealed class MiradorPoint
    {
        public string uniqueId;
        public string name;
        public string panoramaDescription;
        public Vector3 worldPos;
        public Transform root;
        public bool discoveredByP1;
        public bool discoveredByP2;
    }

    sealed class RestApachetaPoint
    {
        public string name;
        public Vector3 worldPos;
        public Transform root;
    }

    sealed class MountainCollectible
    {
        public string uniqueId;
        public PointRewardType rewardType;
        public string label;
        public int points;
        public Transform transform;
        public Vector3 basePos;
        public float phase;
    }

    /// <summary>
    /// 6 Estaciones del Nivel 3 distribuidas en el Mapa de Blender y el ascenso al Cerro El Calvario:
    /// 0 = Minijuego 1: Orientación en Montaña
    /// 1 = Minijuego 2: Resistencia en Pendiente Pronunciada
    /// 2 = Cooperación Temporal: El Camino Compartido
    /// 3 = Minijuego 3: Decisiones de Ruta en la Cumbre
    /// 4 = Minijuego 4: Equilibrio en Montaña (Filo Rocoso)
    /// 5 = Minijuego 5: Descubrimiento de Miradores del Calvario
    /// </summary>
    sealed class MountainStation
    {
        public int stationType;
        public string title;
        public string description;
        public Vector3 worldPos;
        public bool triggeredP1;
        public bool triggeredP2;
        public Transform root;
    }

    sealed class WindGustZone
    {
        public string name;
        public Vector3 center;
        public float radius;
        public Vector3 pushDirection;
        public float strength;
        public Transform root;
    }

    readonly List<MountainCyclist> cyclists = new List<MountainCyclist>();
    readonly List<MiradorPoint> miradores = new List<MiradorPoint>();
    readonly List<RestApachetaPoint> apachetas = new List<RestApachetaPoint>();
    readonly List<MountainCollectible> collectibles = new List<MountainCollectible>();
    readonly List<MountainStation> stations = new List<MountainStation>();
    readonly List<Transform> rockHazards = new List<Transform>();
    readonly List<WindGustZone> windZones = new List<WindGustZone>();
    readonly List<MinimapBlip> radarBlipsBuffer = new List<MinimapBlip>();

    static bool requestedTwoPlayerMode = true;
    public static void SetRequestedPlayerMode(bool twoPlayers)
    {
        requestedTwoPlayerMode = twoPlayers;
    }

    AnimationClip sharedFlyingClip;
    Transform worldRoot;
    Transform summitArch;
    bool isTwoPlayerMode = true;
    bool paused = false;
    bool raceFinished = false;
    int firstSummitWinnerId = -1;
    float elapsedLevelTime = 0f;
    string statusMessage = "NIVEL 3: LA GRAN CARRERA DE LOS HUANCAS · Circuito Real de Montaña de Blender, curvas, pendientes y velocidad.";
    float statusTimer = 5f;

    // Estado auxiliar compartido (cada jugador tiene su estación independiente en MountainCyclist)
    float balanceCursor = 0.5f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void RegisterCalvarioSceneHook()
    {
        SceneManager.sceneLoaded -= OnCalvarioSceneLoaded;
        SceneManager.sceneLoaded += OnCalvarioSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBootstrapCalvario()
    {
        EnsureCalvarioControllerForScene(SceneManager.GetActiveScene());
    }

    static void OnCalvarioSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureCalvarioControllerForScene(scene);
    }

    static void EnsureCalvarioControllerForScene(Scene scene)
    {
        string sceneName = scene.name ?? "";
        string lower = sceneName.ToLowerInvariant();
        if (lower.Contains("nivel 3") || lower.Contains("nivel3") || lower.Contains("nivel2") || lower.Contains("menu") || lower.Contains("opciones"))
            return;

        if ((lower == "mapa_jugable" || lower.Contains("nivel1") || lower.Contains("calvario"))
            && FindAnyObjectByType<ThirdCalvarioLevel>() == null)
        {
            new GameObject("Control_Nivel1_El_Desafio_Del_Calvario").AddComponent<ThirdCalvarioLevel>();
        }
    }

    void Awake()
    {
        string lower = (SceneManager.GetActiveScene().name ?? "").ToLowerInvariant();
        if (lower.Contains("nivel 3") || lower.Contains("nivel3") || lower.Contains("nivel2"))
        {
            enabled = false;
            DestroyImmediate(gameObject);
            return;
        }
    }

    void Start()
    {
        string lower = (SceneManager.GetActiveScene().name ?? "").ToLowerInvariant();
        if (lower.Contains("nivel 3") || lower.Contains("nivel3") || lower.Contains("nivel2"))
        {
            enabled = false;
            Destroy(gameObject);
            return;
        }

        Time.timeScale = 1f;
        AudioListener.volume = PlayerPrefs.GetFloat("volumen_juego", 0.8f);
        AndeanAudioSystem.EnsureInstance();
        isTwoPlayerMode = requestedTwoPlayerMode;
        PersistentGameManager.Instance.SyncCurrentLevelFromScene("Mapa_Jugable");

        HideLegacySceneObjectsInMapaJugable();
        RealisticEnvironmentGenerator.ApplyRealisticSkyAndPostProcessing(new Color(1f, 0.86f, 0.68f), 26f, -28f, 1.35f);
        BuildCalvarioMountainWorld();
        SetupMountainCyclists();
    }

    void HideLegacySceneObjectsInMapaJugable()
    {
        var activeScene = SceneManager.GetActiveScene();
        foreach (var rootGo in activeScene.GetRootGameObjects())
        {
            if (rootGo == null || rootGo == gameObject) continue;
            string n = rootGo.name;
            if (n == "Main Camera" || n == "Directional Light" || n == "Global Volume" || n.Contains("Mapa_Pucarani"))
                continue;
            if (rootGo.GetComponent<Camera>() != null || rootGo.GetComponent<Light>() != null)
                continue;
            rootGo.SetActive(false);
        }
    }

    void OnDestroy()
    {
        foreach (var c in cyclists)
        {
            if (c.graph.IsValid()) c.graph.Destroy();
        }
    }

    /// <summary>
    /// Altura 3D del mundo de Nivel 3:
    /// En la zona urbana del Mapa de Blender de Pucarani (Z <= 60m) el terreno es plano (Y = 0m) para rodar sobre las calles reales del FBX.
    /// Al cruzar hacia el norte (Z > 60m), comienza la ladera del Cerro El Calvario que asciende hasta 35m en el Santuario de la Cumbre (Z = 238m).
    /// </summary>
    float GetWorldElevationAt(float x, float z)
    {
        if (z <= 60f) return 0f;
        float t = Mathf.Clamp01((z - 60f) / (238f - 60f));
        return Mathf.SmoothStep(0f, 35.0f, t);
    }

    /// <summary>
    /// Inclinación local de la pendiente para calcular consumo de energía/resistencia (Stamina).
    /// </summary>
    float GetSlopeFactorAt(Vector3 pos, float headingYaw)
    {
        Vector3 fwd = Quaternion.Euler(0f, headingYaw, 0f) * Vector3.forward;
        float h1 = GetWorldElevationAt(pos.x, pos.z);
        float h2 = GetWorldElevationAt(pos.x + fwd.x * 2.5f, pos.z + fwd.z * 2.5f);
        return Mathf.Clamp((h2 - h1) / 2.5f, 0.01f, 0.26f);
    }

    Vector3 GetTargetWaypointPos(MountainCyclist c)
    {
        int idx = Mathf.Clamp(c.nextWaypointIdx, 1, ExpeditionWaypoints.Length - 1);
        return ExpeditionWaypoints[idx];
    }

    float ComputeProgressMeters(MountainCyclist c)
    {
        Vector3 summitPos = ExpeditionWaypoints[ExpeditionWaypoints.Length - 1];
        float totalDirect = Vector3.Distance(ExpeditionWaypoints[0], summitPos);
        float rem = Vector3.Distance(c.worldPos, summitPos);
        float raw = Mathf.Clamp01(1f - (rem / Mathf.Max(1f, totalDirect))) * SummitDistance;
        return Mathf.Max(c.distance, raw);
    }

    void BuildCalvarioMountainWorld()
    {
        if (worldRoot != null) Destroy(worldRoot.gameObject);
        worldRoot = new GameObject("Mundo_Nivel3_El_Calvario").transform;

        // 1. Suelo base de la Pampa de Pucarani (Y = -0.04) para sostener el Mapa de Blender completo
        var groundBase = GameObject.CreatePrimitive(PrimitiveType.Cube);
        groundBase.name = "Pampa_Base_Mapa_Blender";
        groundBase.transform.SetParent(worldRoot, false);
        groundBase.transform.position = new Vector3(0f, -0.18f, 40f);
        groundBase.transform.localScale = new Vector3(680f, 0.28f, 680f);
        groundBase.GetComponent<Renderer>().sharedMaterial = RealisticEnvironmentGenerator.GetAndeanTerrainMaterial(new Vector2(65f, 65f));

        // Cordillera perimetral lejana rodeando todo el valle de Pucarani
        RealisticEnvironmentGenerator.CreateValleyTerrainMesh(
            worldRoot, "Cordillera Real de Pucarani",
            new Vector3(0f, -2.5f, 60f),
            640f, 680f, 90, 90, 22f, 260f);

        // Picos nevados 3D de la Cordillera Real (Illimani y Huayna Potosí) visibles en 360 grados
        RealisticEnvironmentGenerator.BuildAndeanMountainBackdrop(worldRoot, 340f, 110f, 24);

        // 2. Configurar y estilizar el Mapa de Blender "Mapa_Pucarani completo.fbx" como el escenario principal jugable
        GameObject sceneFbx = GameObject.Find("Mapa_Pucarani completo");
        if (sceneFbx != null)
        {
            PucaraniFbxLoader.SanitizeAndStyleFbxInstance(sceneFbx, new Vector3(0f, 0.02f, -25f), 440f);
        }
        else
        {
            PucaraniFbxLoader.InstantiatePucaraniCompleteMap(worldRoot, new Vector3(0f, 0.02f, -25f), Vector3.one, 0f, 440f);
        }

        // 3. Esculpir el Macizo Rocoso del Cerro El Calvario en el sector Norte (Z = 60..275) y su sendero en zig-zag (switchbacks)
        var mountainRockMat = RealisticEnvironmentGenerator.GetRockMaterial(new Color(0.52f, 0.44f, 0.35f), new Vector2(8f, 8f));
        var trailCobbleMat = RealisticEnvironmentGenerator.GetCobblestoneMaterial(new Vector2(3f, 8f));
        var edgeStoneMat = RealisticEnvironmentGenerator.GetRockMaterial(new Color(0.64f, 0.56f, 0.46f), new Vector2(2f, 4f));
        var markerGoldMat = new Material(RealisticEnvironmentGenerator.LitShader) { color = new Color(1.0f, 0.82f, 0.16f) };

        // Terrazas del Cerro El Calvario bajo los tramos de montaña (Z = 62..255)
        for (float z = 62f; z <= 255f; z += 10f)
        {
            float elev = GetWorldElevationAt(0f, z);
            if (elev > 0.2f)
            {
                var terrace = GameObject.CreatePrimitive(PrimitiveType.Cube);
                terrace.name = "Ladera_Cerro_Calvario";
                terrace.transform.SetParent(worldRoot, false);
                terrace.transform.position = new Vector3(18f, elev * 0.5f - 0.15f, z);
                terrace.transform.localScale = new Vector3(210f, elev + 0.3f, 12.5f);
                terrace.GetComponent<Renderer>().sharedMaterial = mountainRockMat;
            }
        }

        // Conectar los 8 Waypoints de la Expedición con sendero empedrado en zig-zag y balizas luminosas en las calles del Mapa de Blender
        for (int w = 0; w < ExpeditionWaypoints.Length - 1; w++)
        {
            Vector3 pA = ExpeditionWaypoints[w];
            Vector3 pB = ExpeditionWaypoints[w + 1];
            float dist = Vector3.Distance(new Vector3(pA.x, 0f, pA.z), new Vector3(pB.x, 0f, pB.z));
            int steps = Mathf.Max(6, Mathf.CeilToInt(dist / 9f));

            for (int s = 0; s < steps; s++)
            {
                float t0 = (float)s / steps;
                float t1 = (float)(s + 1) / steps;
                Vector3 v0 = Vector3.Lerp(pA, pB, t0);
                Vector3 v1 = Vector3.Lerp(pA, pB, t1);
                v0.y = GetWorldElevationAt(v0.x, v0.z);
                v1.y = GetWorldElevationAt(v1.x, v1.z);

                Vector3 mid = (v0 + v1) * 0.5f;
                Vector3 dir = v1 - v0;
                float segLen = dir.magnitude + 0.9f;
                Quaternion rot = dir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dir.normalized, Vector3.up) : Quaternion.identity;

                var seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
                seg.name = "Sendero_Expedicion_Calvario";
                seg.transform.SetParent(worldRoot, false);
                seg.transform.position = mid + new Vector3(0f, -0.06f, 0f);
                seg.transform.rotation = rot;
                seg.transform.localScale = new Vector3(MountainRoadWidth, 0.22f, segLen);
                seg.GetComponent<Renderer>().sharedMaterial = trailCobbleMat;
                Destroy(seg.GetComponent<Collider>());

                // En los tramos de montaña (w >= 3), añadir muros bajos de piedra de contención
                if (w >= 3)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        wall.transform.SetParent(seg.transform, false);
                        wall.transform.localPosition = new Vector3(side * 0.50f, 1.35f, 0f);
                        wall.transform.localScale = new Vector3(0.05f, 2.4f, 1.0f);
                        wall.GetComponent<Renderer>().sharedMaterial = edgeStoneMat;
                        Destroy(wall.GetComponent<Collider>());
                    }
                }
                else if (s % 2 == 0)
                {
                    // En las calles del Mapa de Blender, colocar mojones dorados laterales que guían por las manzanas del pueblo
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        post.name = "Mojon_Ruta_Blender";
                        post.transform.SetParent(worldRoot, false);
                        post.transform.position = mid + rot * new Vector3(side * (MountainRoadWidth * 0.5f + 0.8f), 0.55f, 0f);
                        post.transform.localScale = new Vector3(0.28f, 0.55f, 0.28f);
                        post.GetComponent<Renderer>().sharedMaterial = markerGoldMat;
                        Destroy(post.GetComponent<Collider>());
                    }
                }
            }
        }

        // 4. Puntos de Descanso (4 Apachetas Sagradas distribuidas en el Mapa de Blender y las curvas del Calvario)
        Vector3[] restCoords =
        {
            new Vector3(-32f, 0f, -78f),
            new Vector3(18f, 0f, -28f),
            new Vector3(14f, 3.2f, 76f),
            new Vector3(26f, 20.2f, 165f)
        };
        for (int i = 0; i < restCoords.Length; i++)
        {
            Vector3 rp = restCoords[i];
            rp.y = GetWorldElevationAt(rp.x, rp.z);

            var apRoot = new GameObject("Punto_Descanso_Apacheta_" + (i + 1)).transform;
            apRoot.SetParent(worldRoot, false);
            apRoot.position = rp;

            Part(apRoot, PrimitiveType.Cylinder, "Aro Recuperación", new Vector3(0f, 0.08f, 0f), new Vector3(4.5f, 0.06f, 4.5f), new Color(0.22f, 0.96f, 0.54f));
            Part(apRoot, PrimitiveType.Cylinder, "Haz Luz Apacheta", new Vector3(0f, 8.5f, 0f), new Vector3(0.45f, 8.5f, 0.45f), new Color(0.25f, 1.0f, 0.58f));
            RealisticEnvironmentGenerator.CreateRealisticBoulder(apRoot, "Base Apacheta", new Vector3(0f, 0.45f, 0f), new Vector3(1.6f, 0.95f, 1.6f), new Color(0.62f, 0.58f, 0.52f), false);
            RealisticEnvironmentGenerator.CreateRealisticBoulder(apRoot, "Cima Apacheta", new Vector3(0f, 1.20f, 0f), new Vector3(1.0f, 0.75f, 1.0f), new Color(0.76f, 0.72f, 0.66f), false);

            apachetas.Add(new RestApachetaPoint
            {
                name = $"Apacheta de Descanso #{i + 1}",
                worldPos = rp,
                root = apRoot
            });
        }

        // 5. Miradores Panorámicos Ocultos en las esquinas del Mapa de Blender y balcones del Calvario (Minijuego 5)
        string[] miradorNames =
        {
            "Mirador del Nevado Illimani",
            "Mirador del Huayna Potosí",
            "Mirador Sagrado del Lago Titicaca",
            "Mirador Real del Valle de Pucarani"
        };
        string[] miradorDescs =
        {
            "Vista de los tres picos eternos al oriente de la cordillera.",
            "Panorámica de los glaciares eternos de la Cordillera Real.",
            "Reflejo azul profundo del lago sagrado en el horizonte.",
            "Vista completa de la plaza, calles y campos de Pucarani."
        };
        Vector3[] miradorCoords =
        {
            new Vector3(-86f, 0f, -42f),
            new Vector3(84f, 0f, 12f),
            new Vector3(-72f, 0f, 52f),
            new Vector3(-38f, 16.5f, 148f)
        };
        for (int i = 0; i < 4; i++)
        {
            Vector3 mp = miradorCoords[i];
            mp.y = GetWorldElevationAt(mp.x, mp.z);

            var mRoot = new GameObject("Mirador_" + (i + 1)).transform;
            mRoot.SetParent(worldRoot, false);
            mRoot.position = mp;

            Part(mRoot, PrimitiveType.Cylinder, "Plataforma Mirador", new Vector3(0f, 0.12f, 0f), new Vector3(4.8f, 0.14f, 4.8f), new Color(0.96f, 0.78f, 0.22f));
            Part(mRoot, PrimitiveType.Cylinder, "Columna Mirador", new Vector3(0f, 10.0f, 0f), new Vector3(0.42f, 10.0f, 0.42f), new Color(0.95f, 0.35f, 1f));

            miradores.Add(new MiradorPoint
            {
                uniqueId = $"L3_Mirador_{i + 1}",
                name = miradorNames[i],
                panoramaDescription = miradorDescs[i],
                worldPos = mp,
                root = mRoot,
                discoveredByP1 = false,
                discoveredByP2 = false
            });
        }

        // 6. Zonas de Viento Andino (Ráfagas laterales ambientales en laderas y pasos expuestos)
        CreateWindGustZones();

        // 7. Las 6 Estaciones de Desafío de Montaña (en los Waypoints 1..6 del recorrido por el Mapa de Blender y el Calvario)
        CreateMountainStations();

        // 8. Coleccionables de Montaña y Rocas a lo largo de las calles del Mapa de Blender y la subida al Calvario
        CreateMountainCollectiblesAndRocks();

        // 9. Ceremonia y Gran Arco de Salida de Campeones
        BuildStartingLineCeremony();

        // 10. Puente de Troncos de Montaña (Paso del Barranco Andino)
        BuildWoodenMountainBridge();

        // 11. Santuario, Arco Triunfal y Podio de Premiación en la Cumbre (Waypoint 7 · Meta Final)
        BuildSummitSanctuary();
    }

    void CreateWindGustZones()
    {
        windZones.Clear();
        Vector3[] wzCenters =
        {
            new Vector3(-12f, 0f, -28f),
            new Vector3(16f, 11.5f, 118f),
            new Vector3(28f, 29.0f, 210f)
        };
        Vector3[] wzDirs =
        {
            new Vector3(1f, 0f, 0f),
            new Vector3(-1f, 0f, 0.25f).normalized,
            new Vector3(1f, 0f, -0.2f).normalized
        };
        string[] wzNames =
        {
            "Ráfaga del Valle de Pucarani",
            "Viento Blanco del Paso Medio",
            "Vendaval de la Cresta del Calvario"
        };

        for (int i = 0; i < wzCenters.Length; i++)
        {
            Vector3 c = wzCenters[i];
            c.y = GetWorldElevationAt(c.x, c.z);
            var wzRoot = new GameObject("Zona_Viento_" + (i + 1)).transform;
            wzRoot.SetParent(worldRoot, false);
            wzRoot.position = c;

            // Banderolas de viento celestes y blancas
            for (int p = -1; p <= 1; p += 2)
            {
                Part(wzRoot, PrimitiveType.Cylinder, "Poste Viento", new Vector3(p * 6.5f, 2.6f, 0f), new Vector3(0.22f, 2.6f, 0.22f), new Color(0.85f, 0.88f, 0.92f));
                Part(wzRoot, PrimitiveType.Cube, "Manga Viento", new Vector3(p * 6.5f + wzDirs[i].x * 1.4f, 4.6f, 0f), new Vector3(2.4f, 0.45f, 0.35f), new Color(0.38f, 0.88f, 1f));
            }

            windZones.Add(new WindGustZone
            {
                name = wzNames[i],
                center = c,
                radius = 22f,
                pushDirection = wzDirs[i],
                strength = 4.2f + i * 1.4f,
                root = wzRoot
            });
        }
    }

    void CreateMountainStations()
    {
        string[] titles =
        {
            "MINIJUEGO 1: EL CAMINO DE LAS SEÑALES (ORIENTACIÓN)",
            "MINIJUEGO 2: EL EQUILIBRIO DEL CICLISTA (ESTABILIDAD)",
            "COOPERACIÓN TEMPORAL: EL PASO DE LOS DOS RIVALES",
            "MINIJUEGO 3: RESISTENCIA EN LA SUBIDA (ADMINISTRACIÓN DE ENERGÍA)",
            "MINIJUEGO 4: LA RUTA DEL VIENTO (CONDICIONES AMBIENTALES)",
            "MINIJUEGO 5: EL DESAFÍO DE LAS ALTURAS (ESTRATEGIA Y RESISTENCIA)"
        };
        string[] descs =
        {
            "Interpreta las señales andinas y apachetas para elegir el sendero correcto hacia el Calvario sin perder el rumbo.",
            "Mantén la estabilidad y el centro de gravedad de tu bicicleta al cruzar el estrecho filo rocoso de montaña.",
            "¡Paso bloqueado en la quebrada! Los dos rivales deben coordinar los contrapesos para abrir el paso y recibir su recompensa individual.",
            "Administra tu energía y mantén el ritmo de pedaleo en la rampa de mayor pendiente sin agotar tu resistencia.",
            "Conduce bajo fuertes ráfagas de viento cruzado de la cordillera compensando la dirección para no salirte del sendero.",
            "Elige estratégicamente tu variante final de gran altitud y gestiona tu resistencia hasta la cumbre del Calvario."
        };
        Color[] cols =
        {
            new Color(0.96f, 0.68f, 0.16f),
            new Color(0.22f, 0.82f, 0.96f),
            new Color(0.24f, 0.92f, 0.48f),
            new Color(0.82f, 0.34f, 0.96f),
            new Color(0.96f, 0.36f, 0.28f),
            new Color(1f, 0.86f, 0.22f)
        };

        for (int i = 0; i < 6; i++)
        {
            Vector3 wp = ExpeditionWaypoints[i + 1];
            wp.y = GetWorldElevationAt(wp.x, wp.z);
            Vector3 nextWp = ExpeditionWaypoints[Mathf.Min(i + 2, ExpeditionWaypoints.Length - 1)];
            Vector3 dir = nextWp - wp;
            dir.y = 0f;
            Quaternion rot = dir.sqrMagnitude > 0.01f ? Quaternion.LookRotation(dir.normalized, Vector3.up) : Quaternion.identity;

            var stRoot = new GameObject("Estacion_Calvario_" + (i + 1)).transform;
            stRoot.SetParent(worldRoot, false);
            stRoot.position = wp;
            stRoot.rotation = rot;

            Part(stRoot, PrimitiveType.Cylinder, "Pilar Izq", new Vector3(-MountainRoadWidth * 0.46f, 3.4f, 0f), new Vector3(0.55f, 3.4f, 0.55f), cols[i]);
            Part(stRoot, PrimitiveType.Cylinder, "Pilar Der", new Vector3(MountainRoadWidth * 0.46f, 3.4f, 0f), new Vector3(0.55f, 3.4f, 0.55f), cols[i]);
            Part(stRoot, PrimitiveType.Cube, "Dintel Cumbre", new Vector3(0f, 6.4f, 0f), new Vector3(MountainRoadWidth + 1.4f, 0.85f, 0.7f), cols[i]);
            Part(stRoot, PrimitiveType.Cylinder, "Faro Guia Estacion", new Vector3(0f, 16.0f, 0f), new Vector3(0.45f, 16.0f, 0.45f), cols[i]);

            stations.Add(new MountainStation
            {
                stationType = i,
                title = titles[i],
                description = descs[i],
                worldPos = wp,
                triggeredP1 = false,
                triggeredP2 = false,
                root = stRoot
            });
        }
    }

    void CreateMountainCollectiblesAndRocks()
    {
        int idx = 0;
        for (int w = 0; w < ExpeditionWaypoints.Length - 1; w++)
        {
            Vector3 pA = ExpeditionWaypoints[w];
            Vector3 pB = ExpeditionWaypoints[w + 1];

            for (int step = 1; step <= 4; step++)
            {
                float t = step / 5f;
                Vector3 center = Vector3.Lerp(pA, pB, t);
                center.y = GetWorldElevationAt(center.x, center.z);

                for (int c = 0; c < 3; c++)
                {
                    Vector3 pos = Vector3.Lerp(pA, pB, t + c * 0.03f);
                    pos.y = GetWorldElevationAt(pos.x, pos.z) + 0.95f;
                    bool isSpecial = (idx % 3 == 0 && c == 2);
                    PointRewardType rt = isSpecial ? PointRewardType.MonedaEspecial : PointRewardType.Moneda;
                    int pts = isSpecial ? 15 : 5;
                    string lbl = isSpecial ? "Moneda Especial del Calvario" : "Moneda de Montaña";
                    SpawnMountainCollectible($"L3_Coin_{idx}_{c}", rt, lbl, pts, pos);
                }

                if (idx % 2 == 1)
                {
                    Vector3 starPos = center + new Vector3((idx % 4 == 1 ? -4.2f : 4.2f), 1.15f, 0f);
                    starPos.y = GetWorldElevationAt(starPos.x, starPos.z) + 1.15f;
                    SpawnMountainCollectible($"L3_Star_{idx}", PointRewardType.Estrella, "Estrella de la Cumbre", 40, starPos);
                }

                // Rocas en el sendero de ascenso
                Vector3 rockPos = center + new Vector3(((idx % 2 == 0) ? 2.4f : -2.4f), 0f, 2.5f);
                rockPos.y = GetWorldElevationAt(rockPos.x, rockPos.z) + 0.45f;
                var rock = RealisticEnvironmentGenerator.CreateRealisticBoulder(
                    worldRoot, "Peñasco del Calvario",
                    rockPos,
                    new Vector3(1.55f, 1.15f, 1.45f),
                    new Color(0.48f, 0.44f, 0.40f), false);
                rockHazards.Add(rock.transform);

                idx++;
            }
        }
    }

    void SpawnMountainCollectible(string id, PointRewardType type, string label, int pts, Vector3 pos)
    {
        var go = GameObject.CreatePrimitive(type == PointRewardType.Estrella ? PrimitiveType.Sphere : PrimitiveType.Cylinder);
        go.name = label;
        go.transform.SetParent(worldRoot, false);
        go.transform.position = pos;

        Color col = type == PointRewardType.Estrella
            ? new Color(0.28f, 0.95f, 1f)
            : (type == PointRewardType.MonedaEspecial ? new Color(1f, 0.52f, 0.14f) : new Color(1f, 0.86f, 0.14f));

        go.transform.localScale = type == PointRewardType.Estrella ? Vector3.one * 0.82f : new Vector3(0.74f, 0.09f, 0.74f);
        if (type != PointRewardType.Estrella) go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Destroy(go.GetComponent<Collider>());

        go.GetComponent<Renderer>().sharedMaterial = new Material(RealisticEnvironmentGenerator.LitShader) { color = col };

        collectibles.Add(new MountainCollectible
        {
            uniqueId = id,
            rewardType = type,
            label = label,
            points = pts,
            transform = go.transform,
            basePos = pos,
            phase = pos.z * 0.2f
        });
    }

    void BuildStartingLineCeremony()
    {
        Vector3 startPos = ExpeditionWaypoints[0];
        startPos.y = GetWorldElevationAt(startPos.x, startPos.z);

        var archRoot = new GameObject("Arco_Salida_Gran_Carrera").transform;
        archRoot.SetParent(worldRoot, false);
        archRoot.position = startPos;

        var rockMat = RealisticEnvironmentGenerator.GetRockMaterial(new Color(0.48f, 0.44f, 0.38f), new Vector2(2f, 4f));
        var woodMat = RealisticEnvironmentGenerator.GetWoodMaterial(new Vector2(2f, 2f));
        var aguayoMat = RealisticEnvironmentGenerator.GetAguayoMaterial(new Color(0.85f, 0.22f, 0.18f), new Vector2(4f, 1f));

        float halfW = MountainRoadWidth * 0.52f;
        Part(archRoot, PrimitiveType.Cube, "Pilar Salida Izq", new Vector3(-halfW, 3.6f, 0f), new Vector3(1.1f, 7.2f, 1.1f), rockMat);
        Part(archRoot, PrimitiveType.Cube, "Pilar Salida Der", new Vector3(halfW, 3.6f, 0f), new Vector3(1.1f, 7.2f, 1.1f), rockMat);
        Part(archRoot, PrimitiveType.Cube, "Viga Dintel Salida", new Vector3(0f, 7.0f, 0f), new Vector3(MountainRoadWidth + 2.2f, 0.65f, 0.65f), woodMat);

        Part(archRoot, PrimitiveType.Cube, "Cenefa Aguayo Salida", new Vector3(0f, 6.35f, 0f), new Vector3(MountainRoadWidth + 1.8f, 0.85f, 0.12f), aguayoMat);
        var sign = Part(archRoot, PrimitiveType.Cube, "Cartel Salida", new Vector3(0f, 7.65f, 0f), new Vector3(10.5f, 1.1f, 0.18f), woodMat);
        AddWorldLabel(sign, "★ GRAN CARRERA DE LOS HUANCAS · SALIDA DE CAMPEONES ★\nHELEUTERIO (J1) vs SILVERIO (J2)", 1.8f, new Color(1f, 0.92f, 0.55f));

        Part(archRoot, PrimitiveType.Cube, "Cajon Salida J1", new Vector3(-2.8f, 0.05f, 2.5f), new Vector3(2.6f, 0.02f, 4.2f), new Color(0.18f, 0.55f, 0.95f, 0.75f));
        Part(archRoot, PrimitiveType.Cube, "Cajon Salida J2", new Vector3(2.8f, 0.05f, 2.5f), new Vector3(2.6f, 0.02f, 4.2f), new Color(0.95f, 0.28f, 0.22f, 0.75f));

        Color[] flagColors = { new Color(0.95f, 0.2f, 0.2f), new Color(0.98f, 0.75f, 0.1f), new Color(0.18f, 0.72f, 0.35f), new Color(0.2f, 0.5f, 0.95f) };
        for (int i = 0; i < 6; i++)
        {
            float zOffset = -12f + i * 5.0f;
            for (int side = -1; side <= 1; side += 2)
            {
                Part(archRoot, PrimitiveType.Cylinder, "Poste Banderin", new Vector3(side * (halfW + 1.2f), 2.2f, zOffset), new Vector3(0.12f, 2.2f, 0.12f), woodMat);
                Part(archRoot, PrimitiveType.Cube, "Banderin", new Vector3(side * (halfW + 1.2f), 4.1f, zOffset), new Vector3(0.04f, 0.45f, 0.95f), flagColors[i % flagColors.Length]);
            }
        }

        // Tato Huanca (Juez Oficial de Carrera y Asistente Técnico) en el arco de largada
        var tatoRoot = new GameObject("Juez_Tato_Huanca").transform;
        tatoRoot.SetParent(archRoot, false);
        tatoRoot.localPosition = new Vector3(-halfW - 2.2f, 0f, 1.8f);
        tatoRoot.localRotation = Quaternion.Euler(0f, 40f, 0f);
        AndeanCharacterSystem.SpawnAndeanNpc(tatoRoot, AndeanCharacterSystem.CharacterRole.TatoHuanca, 3.5f);
        AddWorldLabel(tatoRoot, "TATO HUANCA\n★ JUEZ OFICIAL DE LARGADA ★", 3.8f, new Color(0.4f, 0.95f, 1f));
    }

    void BuildWoodenMountainBridge()
    {
        Vector3 pA = ExpeditionWaypoints[3];
        Vector3 pB = ExpeditionWaypoints[4];
        Vector3 bridgeCenter = Vector3.Lerp(pA, pB, 0.45f);
        bridgeCenter.y = GetWorldElevationAt(bridgeCenter.x, bridgeCenter.z) + 1.2f;

        var bridgeRoot = new GameObject("Puente_Madera_Calvario").transform;
        bridgeRoot.SetParent(worldRoot, false);
        bridgeRoot.position = bridgeCenter;

        Vector3 dir = (pB - pA).normalized;
        if (dir.sqrMagnitude > 0.001f) bridgeRoot.rotation = Quaternion.LookRotation(dir, Vector3.up);

        var woodMat = RealisticEnvironmentGenerator.GetWoodMaterial(new Vector2(2f, 4f));
        var rockMat = RealisticEnvironmentGenerator.GetRockMaterial(new Color(0.46f, 0.40f, 0.35f), new Vector2(3f, 3f));

        float bridgeLength = 26f;
        float bridgeWidth = MountainRoadWidth * 0.92f;

        Part(bridgeRoot, PrimitiveType.Cube, "Estribo Roca Sur", new Vector3(0f, -1.8f, -bridgeLength * 0.52f), new Vector3(bridgeWidth + 3.0f, 4.0f, 3.5f), rockMat);
        Part(bridgeRoot, PrimitiveType.Cube, "Estribo Roca Norte", new Vector3(0f, -1.8f, bridgeLength * 0.52f), new Vector3(bridgeWidth + 3.0f, 4.0f, 3.5f), rockMat);

        float[] beamX = { -bridgeWidth * 0.42f, -bridgeWidth * 0.14f, bridgeWidth * 0.14f, bridgeWidth * 0.42f };
        for (int i = 0; i < beamX.Length; i++)
        {
            Part(bridgeRoot, PrimitiveType.Cylinder, "Viga Tronco " + i, new Vector3(beamX[i], -0.45f, 0f), new Vector3(0.55f, bridgeLength * 0.5f, 0.55f), woodMat, new Vector3(90f, 0f, 0f));
        }

        int plankCount = Mathf.CeilToInt(bridgeLength / 0.85f);
        for (int p = 0; p < plankCount; p++)
        {
            float pz = -bridgeLength * 0.5f + p * 0.85f;
            Part(bridgeRoot, PrimitiveType.Cube, "Tablon " + p, new Vector3(0f, 0f, pz), new Vector3(bridgeWidth, 0.18f, 0.75f), woodMat);
        }

        for (int side = -1; side <= 1; side += 2)
        {
            float bx = side * (bridgeWidth * 0.5f - 0.25f);
            Part(bridgeRoot, PrimitiveType.Cube, "Pasamanos Superior", new Vector3(bx, 1.25f, 0f), new Vector3(0.18f, 0.18f, bridgeLength), woodMat);
            Part(bridgeRoot, PrimitiveType.Cube, "Pasamanos Medio", new Vector3(bx, 0.65f, 0f), new Vector3(0.15f, 0.15f, bridgeLength), woodMat);

            for (float pz = -bridgeLength * 0.48f; pz <= bridgeLength * 0.48f; pz += 3.2f)
            {
                Part(bridgeRoot, PrimitiveType.Cylinder, "Poste Baranda", new Vector3(bx, 0.65f, pz), new Vector3(0.16f, 0.65f, 0.16f), woodMat);
            }
        }

        var sign = Part(bridgeRoot, PrimitiveType.Cube, "Cartel Puente", new Vector3(-bridgeWidth * 0.5f - 1.2f, 2.1f, -bridgeLength * 0.5f), new Vector3(1.8f, 0.95f, 0.15f), woodMat);
        AddWorldLabel(sign, "PUENTE DE LOS ANDES\n★ PASO DE MONTAÑA ★", 1.4f, new Color(1f, 0.88f, 0.45f));
    }

    void BuildSummitSanctuary()
    {
        Vector3 summitPos = ExpeditionWaypoints[ExpeditionWaypoints.Length - 1];
        summitPos.y = GetWorldElevationAt(summitPos.x, summitPos.z);

        summitArch = new GameObject("Cumbre_Santuario_El_Calvario").transform;
        summitArch.SetParent(worldRoot, false);
        summitArch.position = summitPos;

        var rockMat = RealisticEnvironmentGenerator.GetRockMaterial(new Color(0.50f, 0.45f, 0.38f), new Vector2(2f, 3f));
        var woodMat = RealisticEnvironmentGenerator.GetWoodMaterial(new Vector2(2f, 2f));
        var roofMat = RealisticEnvironmentGenerator.GetTerracottaRoofMaterial(new Vector2(4f, 3f));
        var adobeMat = RealisticEnvironmentGenerator.GetAdobeWallMaterial(new Color(0.92f, 0.85f, 0.72f), new Vector2(3f, 2f));
        var aguayoMat = RealisticEnvironmentGenerator.GetAguayoMaterial(new Color(0.88f, 0.25f, 0.18f), new Vector2(4f, 1f));

        // 1. CAPILLA COLONIAL DEL CALVARIO (Fondo de la cumbre)
        Part(summitArch, PrimitiveType.Cube, "Capilla del Calvario", new Vector3(0f, 3.8f, 14f), new Vector3(14.5f, 7.6f, 10.5f), adobeMat);
        Part(summitArch, PrimitiveType.Cube, "Techo Capilla", new Vector3(0f, 8.2f, 14f), new Vector3(15.8f, 1.4f, 11.6f), roofMat);
        Part(summitArch, PrimitiveType.Cube, "Campanario Capilla", new Vector3(0f, 10.8f, 10.5f), new Vector3(3.8f, 4.2f, 3.2f), adobeMat);
        Part(summitArch, PrimitiveType.Cylinder, "Campana Bronce 1", new Vector3(-0.85f, 10.2f, 10.5f), new Vector3(0.55f, 0.55f, 0.55f), new Color(0.85f, 0.68f, 0.22f));
        Part(summitArch, PrimitiveType.Cylinder, "Campana Bronce 2", new Vector3(0.85f, 10.2f, 10.5f), new Vector3(0.55f, 0.55f, 0.55f), new Color(0.85f, 0.68f, 0.22f));

        Part(summitArch, PrimitiveType.Cube, "Cruz Base", new Vector3(0f, 0.75f, 6.5f), new Vector3(1.8f, 1.5f, 1.8f), rockMat);
        Part(summitArch, PrimitiveType.Cube, "Cruz Mastil", new Vector3(0f, 3.2f, 6.5f), new Vector3(0.45f, 3.6f, 0.45f), rockMat);
        Part(summitArch, PrimitiveType.Cube, "Cruz Travesaño", new Vector3(0f, 3.8f, 6.5f), new Vector3(2.2f, 0.45f, 0.45f), rockMat);

        // 2. ARCO TRIUNFAL DE LLEGADA / META FINAL
        float halfW = MountainRoadWidth * 0.52f;
        Part(summitArch, PrimitiveType.Cube, "Pilar Meta Izq", new Vector3(-halfW, 4.2f, 0f), new Vector3(1.2f, 8.4f, 1.2f), rockMat);
        Part(summitArch, PrimitiveType.Cube, "Pilar Meta Der", new Vector3(halfW, 4.2f, 0f), new Vector3(1.2f, 8.4f, 1.2f), rockMat);
        Part(summitArch, PrimitiveType.Cube, "Viga Meta Dintel", new Vector3(0f, 8.2f, 0f), new Vector3(MountainRoadWidth + 2.4f, 0.85f, 0.75f), woodMat);
        Part(summitArch, PrimitiveType.Cube, "Cenefa Aguayo Meta", new Vector3(0f, 7.35f, 0f), new Vector3(MountainRoadWidth + 1.8f, 0.95f, 0.14f), aguayoMat);

        var finishSign = Part(summitArch, PrimitiveType.Cube, "Cartel Meta Final", new Vector3(0f, 9.1f, 0f), new Vector3(11.5f, 1.35f, 0.2f), woodMat);
        AddWorldLabel(finishSign, "★ META FINAL · SANTUARIO DEL CALVARIO ★\n¡CAMPEÓN DE LA GRAN CARRERA DE PUCARANI!", 2.2f, new Color(1f, 0.94f, 0.45f));

        Part(summitArch, PrimitiveType.Cylinder, "Haz Dorado Cumbre", new Vector3(0f, 24f, 0f), new Vector3(0.95f, 24f, 0.95f), new Color(1f, 0.88f, 0.22f));

        // 3. PODIO DE PREMIACIÓN DE 3 NIVELES
        var podiumRoot = new GameObject("Podio_Premiacion_Andino").transform;
        podiumRoot.SetParent(summitArch, false);
        podiumRoot.localPosition = new Vector3(0f, 0f, 8.5f);

        var p1 = Part(podiumRoot, PrimitiveType.Cube, "Podio Nivel 1 (Oro)", new Vector3(0f, 0.7f, 0f), new Vector3(2.4f, 1.4f, 2.2f), new Color(0.95f, 0.78f, 0.15f));
        Part(podiumRoot, PrimitiveType.Cube, "Aguayo Podio 1", new Vector3(0f, 1.42f, 0f), new Vector3(2.5f, 0.05f, 2.3f), aguayoMat);
        AddWorldLabel(p1, "1º LUGAR\nORO", 1.4f, Color.white);

        var p2 = Part(podiumRoot, PrimitiveType.Cube, "Podio Nivel 2 (Plata)", new Vector3(-2.6f, 0.48f, 0f), new Vector3(2.2f, 0.96f, 2.2f), new Color(0.78f, 0.82f, 0.86f));
        Part(podiumRoot, PrimitiveType.Cube, "Aguayo Podio 2", new Vector3(-2.6f, 0.98f, 0f), new Vector3(2.3f, 0.05f, 2.3f), aguayoMat);
        AddWorldLabel(p2, "2º LUGAR\nPLATA", 1.4f, Color.white);

        var p3 = Part(podiumRoot, PrimitiveType.Cube, "Podio Nivel 3 (Bronce)", new Vector3(2.6f, 0.33f, 0f), new Vector3(2.2f, 0.66f, 2.2f), new Color(0.76f, 0.52f, 0.28f));
        Part(podiumRoot, PrimitiveType.Cube, "Aguayo Podio 3", new Vector3(2.6f, 0.68f, 0f), new Vector3(2.3f, 0.05f, 2.3f), aguayoMat);
        AddWorldLabel(p3, "3º LUGAR\nBRONCE", 1.4f, Color.white);

        // Don Braulio y Doña Tomasa aguardando en la cumbre para la ceremonia de premiación
        var braulioRoot = new GameObject("Don_Braulio_Cumbre").transform;
        braulioRoot.SetParent(summitArch, false);
        braulioRoot.localPosition = new Vector3(-halfW - 2.5f, 0f, 2.0f);
        braulioRoot.localRotation = Quaternion.Euler(0f, 45f, 0f);
        AndeanCharacterSystem.SpawnAndeanNpc(braulioRoot, AndeanCharacterSystem.CharacterRole.DonBraulio, 3.6f);
        AddWorldLabel(braulioRoot, "DON BRAULIO\n★ MAESTRO PREMIADOR DEL CALVARIO ★", 3.8f, new Color(1f, 0.94f, 0.55f));

        var tomasaRoot = new GameObject("Dona_Tomasa_Cumbre").transform;
        tomasaRoot.SetParent(summitArch, false);
        tomasaRoot.localPosition = new Vector3(halfW + 2.5f, 0f, 2.0f);
        tomasaRoot.localRotation = Quaternion.Euler(0f, -45f, 0f);
        AndeanCharacterSystem.SpawnAndeanNpc(tomasaRoot, AndeanCharacterSystem.CharacterRole.DonaTomasa, 3.55f);
        AddWorldLabel(tomasaRoot, "DOÑA TOMASA\n★ MADRINA DE LA GRAN CARRERA ★", 3.8f, new Color(1f, 0.85f, 0.65f));
    }

    void SetupMountainCyclists()
    {
        GameObject flyingPrefab = null;
#if UNITY_EDITOR
        flyingPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(FlyingCharacterFbxPath);
        foreach (var asset in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(FlyingCharacterFbxPath))
        {
            if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
            {
                sharedFlyingClip = clip;
                break;
            }
        }
#endif
        cyclists.Clear();

        var b1 = BuildBikeTransform("Bicicleta_Heleuterio_Nivel3", new Color(0.12f, 0.52f, 0.96f), new Color(1.0f, 0.72f, 0.12f));
        var c1 = CreateMountainCyclist(0, "HELEUTERIO (J1 · WASD)", "Heleuterio", b1, flyingPrefab, new Color(0.12f, 0.52f, 0.96f));
        cyclists.Add(c1);

        var b2 = BuildBikeTransform("Bicicleta_Silverio_Nivel3", new Color(0.95f, 0.26f, 0.22f), new Color(0.12f, 0.88f, 0.76f));
        var c2 = CreateMountainCyclist(1, "SILVERIO (J2 · FLECHAS)", "Silverio", b2, flyingPrefab, new Color(0.95f, 0.26f, 0.22f));
        cyclists.Add(c2);

        ConfigureSplitScreenCameras();
    }

    Transform BuildBikeTransform(string name, Color shirt, Color frameColor)
    {
        var bikeGo = MountainBikeBuilder.BuildDetailedMtb(worldRoot, name, frameColor, 1.52f);
        return bikeGo.transform;
    }

    MountainCyclist CreateMountainCyclist(int idx, string label, string compName, Transform bikeT, GameObject flyingPrefab, Color accent)
    {
        Vector3 startPos = ExpeditionWaypoints[0] + new Vector3(idx == 0 ? -3.0f : 3.0f, 0f, 0f);
        startPos.y = GetWorldElevationAt(startPos.x, startPos.z);
        Vector3 toFirst = ExpeditionWaypoints[1] - startPos;
        float startYaw = Mathf.Atan2(toFirst.x, toFirst.z) * Mathf.Rad2Deg;

        // Flecha guía 3D sobre la bicicleta que apunta al siguiente punto de control / Cumbre del Calvario
        var arrowRoot = new GameObject("Flecha_Guia_3D").transform;
        arrowRoot.SetParent(bikeT, false);
        arrowRoot.localPosition = new Vector3(0f, 2.25f, 0f);
        Part(arrowRoot, PrimitiveType.Cube, "Astil Flecha", new Vector3(0f, 0f, 0f), new Vector3(0.16f, 0.10f, 0.70f), new Color(1f, 0.88f, 0.16f));
        Part(arrowRoot, PrimitiveType.Cube, "Punta Flecha Izq", new Vector3(-0.16f, 0f, 0.28f), new Vector3(0.35f, 0.10f, 0.14f), new Color(0.20f, 0.98f, 0.55f), new Vector3(0f, 38f, 0f));
        Part(arrowRoot, PrimitiveType.Cube, "Punta Flecha Der", new Vector3(0.16f, 0f, 0.28f), new Vector3(0.35f, 0.10f, 0.14f), new Color(0.20f, 0.98f, 0.55f), new Vector3(0f, -38f, 0f));

        var mc = new MountainCyclist
        {
            playerIndex = idx,
            label = label,
            competitorName = compName,
            bike = bikeT,
            rearWheel = bikeT.Find("Rueda trasera"),
            frontWheel = bikeT.Find("Rueda delantera"),
            compassArrow = arrowRoot,
            worldPos = startPos,
            headingYaw = startYaw,
            nextWaypointIdx = 1,
            distance = 0f,
            elevationY = startPos.y,
            speed = 24f,
            stamina = 100f,
            score = PersistentGameManager.Instance.GetPlayer(idx).levelScores[0]
        };

        // Sistema de partículas de polvo de tierra en la rueda trasera
        var dustGo = new GameObject("Polvo_Rueda_Trasera_" + compName);
        dustGo.transform.SetParent(bikeT, false);
        dustGo.transform.localPosition = new Vector3(0f, 0.12f, -0.92f);
        var ps = dustGo.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 0.5f;
        main.startSpeed = 1.2f;
        main.startSize = 0.35f;
        main.startColor = new Color(0.72f, 0.62f, 0.48f, 0.45f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 50;
        var em = ps.emission;
        em.rateOverTime = 0f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.16f;
        mc.dustParticles = ps;

        if (flyingPrefab != null)
        {
            var p = bikeT.Find("Ciclista provisional");
            if (p != null) p.gameObject.SetActive(false);

            var inst = Instantiate(flyingPrefab, bikeT);
            inst.name = "Personaje Flying";
            mc.characterRoot = inst.transform;
            mc.characterRoot.localPosition = new Vector3(0f, 0.48f, -0.08f);
            mc.characterRoot.localRotation = Quaternion.identity;

            foreach (var col in mc.characterRoot.GetComponentsInChildren<Collider>()) Destroy(col);

            Bounds bounds = default;
            bool hasBounds = false;
            foreach (var r in mc.characterRoot.GetComponentsInChildren<Renderer>())
            {
                if (!hasBounds) { bounds = r.bounds; hasBounds = true; }
                else bounds.Encapsulate(r.bounds);
            }
            if (hasBounds && bounds.size.y > 0.05f)
            {
                mc.characterRoot.localScale = Vector3.one * Mathf.Clamp(2.25f / bounds.size.y, 0.2f, 6f);
            }

            AndeanCharacterSystem.ApplyStylizedMaterials(mc.characterRoot, idx == 0 ? AndeanCharacterSystem.CharacterRole.Heleuterio : AndeanCharacterSystem.CharacterRole.Silverio, accent);

            foreach (var t in mc.characterRoot.GetComponentsInChildren<Transform>())
            {
                if (mc.characterHips == null && t.name.ToLowerInvariant().Contains("hips"))
                {
                    mc.characterHips = t;
                    break;
                }
            }

            if (sharedFlyingClip != null)
            {
                var animator = mc.characterRoot.GetComponent<Animator>();
                if (animator == null) animator = mc.characterRoot.gameObject.AddComponent<Animator>();
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                mc.graph = PlayableGraph.Create("Calvario_Player_" + (idx + 1));
                mc.graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                var output = AnimationPlayableOutput.Create(mc.graph, "Animation", animator);
                mc.clipPlayable = AnimationClipPlayable.Create(mc.graph, sharedFlyingClip);
                output.SetSourcePlayable(mc.clipPlayable);
                mc.graph.Play();
            }
        }

        mc.bike.position = new Vector3(mc.worldPos.x, mc.elevationY + 0.48f, mc.worldPos.z);
        mc.bike.rotation = Quaternion.Euler(0f, mc.headingYaw, 0f);
        return mc;
    }

    void ConfigureSplitScreenCameras()
    {
        if (cyclists.Count < 2) return;

        var cam1 = Camera.main;
        if (cam1 == null)
        {
            cam1 = new GameObject("Main Camera").AddComponent<Camera>();
            cam1.tag = "MainCamera";
            cam1.gameObject.AddComponent<AudioListener>();
        }
        cyclists[0].cam = cam1;

        var cam2Obj = GameObject.Find("Camara_Jugador2_Calvario");
        Camera cam2 = cam2Obj != null ? cam2Obj.GetComponent<Camera>() : null;
        if (cam2 == null)
        {
            cam2Obj = new GameObject("Camara_Jugador2_Calvario");
            cam2 = cam2Obj.AddComponent<Camera>();
        }
        cyclists[1].cam = cam2;

        if (isTwoPlayerMode)
        {
            cam1.rect = new Rect(0f, 0f, 0.5f, 1f);
            cam1.fieldOfView = 62f;

            cam2.gameObject.SetActive(true);
            cam2.rect = new Rect(0.5f, 0f, 0.5f, 1f);
            cam2.fieldOfView = 62f;
            cam2.clearFlags = cam1.clearFlags;
            cam2.backgroundColor = cam1.backgroundColor;
        }
        else
        {
            cam1.rect = new Rect(0f, 0f, 1f, 1f);
            cam1.fieldOfView = 62f;
            cam2.gameObject.SetActive(false);
        }
    }

    Transform Part(Transform parent, PrimitiveType type, string name, Vector3 position, Vector3 scale, Color color, Vector3 rotation = default)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.transform.localEulerAngles = rotation;
        part.GetComponent<Renderer>().sharedMaterial = new Material(RealisticEnvironmentGenerator.LitShader) { color = color };
        Destroy(part.GetComponent<Collider>());
        return part.transform;
    }

    Transform Part(Transform parent, PrimitiveType type, string name, Vector3 position, Vector3 scale, Material mat, Vector3 rotation = default)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.transform.localEulerAngles = rotation;
        if (mat != null) part.GetComponent<Renderer>().sharedMaterial = mat;
        Destroy(part.GetComponent<Collider>());
        return part.transform;
    }

    static Transform AddWorldLabel(Transform parent, string label, float y, Color color)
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

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (PersistentGameManager.Instance.showActivityResultModal ||
            PersistentGameManager.Instance.showLevelPodiumModal ||
            PersistentGameManager.Instance.showGrandFinaleCeremony)
        {
            return;
        }

        if (keyboard.escapeKey.wasPressedThisFrame && !raceFinished)
        {
            paused = !paused;
            Time.timeScale = paused ? 0f : 1f;
        }
        if (paused) return;

        float dt = Time.deltaTime;
        elapsedLevelTime += dt;
        statusTimer = Mathf.Max(0f, statusTimer - dt);
        balanceCursor = 0.5f + Mathf.Sin(Time.time * 3.6f) * 0.45f;

        for (int i = 0; i < 2; i++)
        {
            var c = cyclists[i];
            if (c.finished) continue;

            // Si este jugador tiene una pregunta/estación activa en SU propia cámara, solo se actualiza su estación sin congelar al rival
            if (c.activeStation != null)
            {
                UpdatePlayerStationModal(c, keyboard, dt);
                continue;
            }

            if (i == 1 && !isTwoPlayerMode)
                UpdateAIMountainCyclist(c, dt);
            else
                UpdatePlayerMountainCyclist(c, keyboard, dt);
        }

        UpdateRestApachetasAndMiradores();
        UpdateMountainCollectiblesAndRocks(dt);
        UpdateMountainStations();
        CheckSummitCompletion();
    }

    void UpdatePlayerMountainCyclist(MountainCyclist c, Keyboard keyboard, float dt)
    {
        c.boostTimer = Mathf.Max(0f, c.boostTimer - dt);
        c.restBonusTimer = Mathf.Max(0f, c.restBonusTimer - dt);

        float steer = 0f;
        bool pedalHard = false;
        bool brakeOrRest = false;

        if (!isTwoPlayerMode)
        {
            steer = (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? -1f : 0f) +
                    (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f);
            pedalHard = keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed || keyboard.spaceKey.isPressed;
            brakeOrRest = keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed;
        }
        else if (c.playerIndex == 0)
        {
            steer = (keyboard.aKey.isPressed ? -1f : 0f) + (keyboard.dKey.isPressed ? 1f : 0f);
            pedalHard = keyboard.wKey.isPressed || keyboard.spaceKey.isPressed;
            brakeOrRest = keyboard.sKey.isPressed;
        }
        else
        {
            steer = (keyboard.leftArrowKey.isPressed ? -1f : 0f) + (keyboard.rightArrowKey.isPressed ? 1f : 0f);
            pedalHard = keyboard.upArrowKey.isPressed || keyboard.enterKey.isPressed;
            brakeOrRest = keyboard.downArrowKey.isPressed;
        }

        // Gestión de Resistencia / Energía (Stamina) en subida de montaña
        float slope = GetSlopeFactorAt(c.worldPos, c.headingYaw);
        if (c.exhausted)
        {
            c.exhaustedTimer -= dt;
            c.stamina = Mathf.Min(100f, c.stamina + 24f * dt);
            if (c.exhaustedTimer <= 0f && c.stamina >= 35f) c.exhausted = false;
        }
        else if (pedalHard && c.restBonusTimer <= 0f)
        {
            float drain = (6.8f + slope * 45f) * dt;
            c.stamina = Mathf.Max(0f, c.stamina - drain);
            if (c.stamina <= 1f)
            {
                c.exhausted = true;
                c.exhaustedTimer = 2.2f;
                statusMessage = $"¡{c.competitorName} agotó su resistencia en la subida! Regula el ritmo o usa las Apachetas de Descanso.";
                statusTimer = 3.0f;
            }
        }
        else
        {
            float recov = (brakeOrRest ? 24f : 13.5f) * dt;
            c.stamina = Mathf.Min(100f, c.stamina + recov);
        }

        var psData = PersistentGameManager.Instance.GetPlayer(c.playerIndex);
        float accelMult = psData != null ? psData.BikeAccelerationMultiplier : 1.0f;
        float topSpdMult = psData != null ? psData.BikeTopSpeedMultiplier : 1.0f;
        float handlingMult = psData != null ? psData.BikeHandlingMultiplier : 1.0f;
        float stabilityMult = psData != null ? psData.BikeStabilityMultiplier : 1.0f;

        float staminaFactor = c.exhausted ? 0.45f : Mathf.Lerp(0.65f, 1.0f, c.stamina / 100f);
        float maxSpd = ((56f * topSpdMult) + (c.boostTimer > 0f ? 18f : 0f)) * staminaFactor;

        // Influencia física de pendientes: bajadas aumentan velocidad, subidas exigen más fuerza
        if (slope < -0.05f)
        {
            c.speed += Mathf.Abs(slope) * 22f * dt; // Aceleración por gravedad en bajadas
        }
        else if (slope > 0.05f)
        {
            c.speed -= (slope * (16f / accelMult)) * dt; // Resistencia de pendiente mitigada por piñón
        }

        if (pedalHard && !c.exhausted)
            c.speed = Mathf.Min(maxSpd, c.speed + (24f * accelMult) * dt);
        else if (brakeOrRest)
            c.speed = Mathf.Max(0f, c.speed - (34f * handlingMult) * dt);
        else
            c.speed = Mathf.MoveTowards(c.speed, Mathf.Min(maxSpd, 22f), 14f * dt);

        // Dirección 3D libre de 360 grados por las calles del Mapa de Blender y las curvas del Cerro El Calvario
        Vector3 targetWp = GetTargetWaypointPos(c);
        Vector3 toWp = targetWp - c.worldPos;
        toWp.y = 0f;
        float desiredYaw = toWp.sqrMagnitude > 0.25f ? Mathf.Atan2(toWp.x, toWp.z) * Mathf.Rad2Deg : c.headingYaw;

        if (Mathf.Abs(steer) > 0.01f)
        {
            c.headingYaw += steer * (92f * handlingMult) * dt;
        }
        else if (c.speed > 4f)
        {
            // Suave asistencia de guía hacia el siguiente punto de control cuando no se gira manualmente
            c.headingYaw = Mathf.MoveTowardsAngle(c.headingYaw, desiredYaw, 34f * dt);
        }

        Vector3 moveDir = Quaternion.Euler(0f, c.headingYaw, 0f) * Vector3.forward;
        c.worldPos += moveDir * ((c.speed / 3.6f) * dt);

        // Zonas de viento: empuje lateral ambiental cuando el ciclista atraviesa sectores expuestos (mitigado por estabilidad del cuadro)
        for (int w = 0; w < windZones.Count; w++)
        {
            var wz = windZones[w];
            float distWz = Vector2.Distance(new Vector2(c.worldPos.x, c.worldPos.z), new Vector2(wz.center.x, wz.center.z));
            if (distWz < wz.radius)
            {
                c.worldPos += wz.pushDirection * ((wz.strength / stabilityMult) * dt);
                if (statusTimer <= 0.1f)
                {
                    statusMessage = $"🌬 ¡{wz.name}! Compensa el viento lateral con la dirección (A/D o Flechas).";
                    statusTimer = 2.0f;
                }
            }
        }

        c.worldPos.x = Mathf.Clamp(c.worldPos.x, -210f, 210f);
        c.worldPos.z = Mathf.Clamp(c.worldPos.z, -195f, 255f);
        EnforceRoadCorridorAndCollisions(c);
        c.elevationY = GetWorldElevationAt(c.worldPos.x, c.worldPos.z);
        c.worldPos.y = c.elevationY;

        if (Vector2.Distance(new Vector2(c.worldPos.x, c.worldPos.z), new Vector2(targetWp.x, targetWp.z)) < 13f &&
            c.nextWaypointIdx < ExpeditionWaypoints.Length - 1)
        {
            c.nextWaypointIdx++;
        }

        c.distance = ComputeProgressMeters(c);

        float aheadY = GetWorldElevationAt(c.worldPos.x + moveDir.x * 2.2f, c.worldPos.z + moveDir.z * 2.2f);
        float pitchDeg = -Mathf.Atan2(aheadY - c.elevationY, 2.2f) * Mathf.Rad2Deg;

        c.bike.position = new Vector3(c.worldPos.x, c.elevationY + 0.48f, c.worldPos.z);
        c.bike.rotation = Quaternion.Euler(pitchDeg, c.headingYaw, -steer * (14.5f * handlingMult) * Mathf.Clamp01(c.speed / 18f));

        if (c.compassArrow != null)
        {
            c.compassArrow.rotation = Quaternion.Euler(0f, desiredYaw, 0f);
        }

        float spin = c.speed * 26f * dt;
        if (c.rearWheel != null) c.rearWheel.Rotate(Vector3.up, spin, Space.Self);
        if (c.frontWheel != null) c.frontWheel.Rotate(Vector3.up, spin, Space.Self);

        if (c.dustParticles != null)
        {
            var em = c.dustParticles.emission;
            em.rateOverTime = Mathf.Clamp(c.speed * 1.5f, 0f, 30f);
        }

        if (c.clipPlayable.IsValid() && sharedFlyingClip != null && sharedFlyingClip.length > 0.05f)
        {
            double t = c.clipPlayable.GetTime();
            if (t >= sharedFlyingClip.length) c.clipPlayable.SetTime(t % sharedFlyingClip.length);
            c.clipPlayable.SetSpeed(Mathf.Lerp(0.55f, 1.45f, c.speed / 65f));
        }

        if (c.cam != null && c.cam.gameObject.activeInHierarchy)
        {
            Vector3 camOffset = Quaternion.Euler(0f, c.headingYaw, 0f) * new Vector3(0f, 5.6f, -10.2f);
            Vector3 targetCam = c.bike.position + camOffset;
            float groundUnderCam = GetWorldElevationAt(targetCam.x, targetCam.z);
            targetCam.y = Mathf.Max(targetCam.y, groundUnderCam + 2.5f);
            c.cam.transform.position = Vector3.Lerp(c.cam.transform.position, targetCam, 6.8f * dt);
            c.cam.transform.LookAt(c.bike.position + moveDir * 7.5f + new Vector3(0f, 1.4f, 0f));
        }
    }

    /// <summary>
    /// Mantiene a los ciclistas dentro del corredor vial del camino de montaña y las calles de Pucarani,
    /// impidiendo que atraviesen casas, muros laterales o se salgan al vacío fuera de la ruta,
    /// además de evitar que las dos bicicletas se atraviesen entre sí como fantasmas.
    /// </summary>
    void EnforceRoadCorridorAndCollisions(MountainCyclist c)
    {
        Vector2 p = new Vector2(c.worldPos.x, c.worldPos.z);
        float minSq = float.MaxValue;
        Vector2 bestClosest = p;

        for (int i = 0; i < ExpeditionWaypoints.Length - 1; i++)
        {
            Vector2 a = new Vector2(ExpeditionWaypoints[i].x, ExpeditionWaypoints[i].z);
            Vector2 b = new Vector2(ExpeditionWaypoints[i + 1].x, ExpeditionWaypoints[i + 1].z);
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            float t = lenSq > 0.001f ? Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq) : 0f;
            Vector2 closest = a + ab * t;
            float dSq = (p - closest).sqrMagnitude;
            if (dSq < minSq)
            {
                minSq = dSq;
                bestClosest = closest;
            }
        }

        // Ancho máximo permitido desde el eje de la calzada (incluyendo arcén y miradores laterales)
        const float maxCorridorHalfWidth = 7.8f;
        if (minSq > maxCorridorHalfWidth * maxCorridorHalfWidth)
        {
            Vector2 dir = (p - bestClosest).normalized;
            p = bestClosest + dir * maxCorridorHalfWidth;
            c.speed = Mathf.Max(10f, c.speed * 0.90f);
        }

        // Separación física entre los 2 ciclistas para que no se atraviesen
        if (cyclists.Count >= 2)
        {
            var other = cyclists[1 - c.playerIndex];
            if (other != null)
            {
                Vector2 otherP = new Vector2(other.worldPos.x, other.worldPos.z);
                Vector2 diff = p - otherP;
                float minDist = 1.45f;
                float d = diff.magnitude;
                if (d > 0.001f && d < minDist)
                {
                    p += diff.normalized * ((minDist - d) * 0.5f);
                }
            }
        }

        c.worldPos.x = p.x;
        c.worldPos.z = p.y;
    }

    void UpdateAIMountainCyclist(MountainCyclist ai, float dt)
    {
        Vector3 targetWp = GetTargetWaypointPos(ai);
        Vector3 toWp = targetWp - ai.worldPos;
        toWp.y = 0f;
        float desiredYaw = toWp.sqrMagnitude > 0.25f ? Mathf.Atan2(toWp.x, toWp.z) * Mathf.Rad2Deg : ai.headingYaw;
        ai.headingYaw = Mathf.MoveTowardsAngle(ai.headingYaw, desiredYaw, 85f * dt);

        ai.stamina = Mathf.Clamp(ai.stamina + Mathf.Sin(Time.time * 1.2f) * 8f * dt, 40f, 100f);
        ai.speed = Mathf.MoveTowards(ai.speed, 34f + Mathf.Sin(Time.time * 0.8f) * 5f, 15f * dt);

        Vector3 moveDir = Quaternion.Euler(0f, ai.headingYaw, 0f) * Vector3.forward;
        ai.worldPos += moveDir * ((ai.speed / 3.6f) * dt);
        ai.elevationY = GetWorldElevationAt(ai.worldPos.x, ai.worldPos.z);
        ai.worldPos.y = ai.elevationY;

        if (Vector2.Distance(new Vector2(ai.worldPos.x, ai.worldPos.z), new Vector2(targetWp.x, targetWp.z)) < 11f &&
            ai.nextWaypointIdx < ExpeditionWaypoints.Length - 1)
        {
            ai.nextWaypointIdx++;
        }

        ai.distance = ComputeProgressMeters(ai);

        if (ai.bike != null)
        {
            ai.bike.position = new Vector3(ai.worldPos.x, ai.elevationY + 0.48f, ai.worldPos.z);
            ai.bike.rotation = Quaternion.Euler(-4f, ai.headingYaw, 0f);
        }

        if (ai.dustParticles != null)
        {
            var em = ai.dustParticles.emission;
            em.rateOverTime = Mathf.Clamp(ai.speed * 1.5f, 0f, 30f);
        }
    }

    void UpdateRestApachetasAndMiradores()
    {
        // Puntos de descanso (Apachetas)
        for (int i = 0; i < apachetas.Count; i++)
        {
            var ap = apachetas[i];
            for (int pIdx = 0; pIdx < 2; pIdx++)
            {
                var c = cyclists[pIdx];
                float d2D = Vector2.Distance(new Vector2(c.worldPos.x, c.worldPos.z), new Vector2(ap.worldPos.x, ap.worldPos.z));
                if (d2D < 5.2f && c.restBonusTimer <= 0.1f)
                {
                    c.stamina = 100f;
                    c.exhausted = false;
                    c.restBonusTimer = 4.5f;
                    c.boostTimer = 2.5f;
                    c.restStopsUsed++;
                    PersistentGameManager.Instance.AwardPoints(pIdx, PointRewardType.BonificacionHabilidad, 0, ap.name + " (Energía 100%)", c.bike.position, true, 15);
                    c.score = PersistentGameManager.Instance.GetPlayer(pIdx).levelScores[0];
                    statusMessage = $"¡{c.competitorName} descansó en {ap.name}! Resistencia al 100% y +15 PTS";
                    statusTimer = 2.8f;
                }
            }
        }

        // Descubrimiento de Miradores en campo
        for (int i = 0; i < miradores.Count; i++)
        {
            var m = miradores[i];
            for (int pIdx = 0; pIdx < 2; pIdx++)
            {
                var c = cyclists[pIdx];
                bool already = (pIdx == 0) ? m.discoveredByP1 : m.discoveredByP2;
                float d2D = Vector2.Distance(new Vector2(c.worldPos.x, c.worldPos.z), new Vector2(m.worldPos.x, m.worldPos.z));
                if (!already && d2D < 6.5f)
                {
                    if (pIdx == 0) m.discoveredByP1 = true;
                    else m.discoveredByP2 = true;

                    c.miradoresDiscovered++;
                    PersistentGameManager.Instance.AwardPoints(pIdx, PointRewardType.ObjetoSecreto, 0, "Mirador Descubierto: " + m.name, c.bike.position, true, 30);
                    c.score = PersistentGameManager.Instance.GetPlayer(pIdx).levelScores[0];
                    statusMessage = $"★ ¡{c.competitorName} descubrió {m.name}! (+30 PTS) ★";
                    statusTimer = 3.2f;
                }
            }
        }
    }

    void UpdateMountainCollectiblesAndRocks(float dt)
    {
        for (int i = collectibles.Count - 1; i >= 0; i--)
        {
            var col = collectibles[i];
            if (col.transform == null) { collectibles.RemoveAt(i); continue; }
            col.transform.Rotate(0f, 160f * dt, 0f, Space.World);

            int winnerIdx = -1;
            float bestDist = float.MaxValue;
            for (int pIdx = 0; pIdx < 2; pIdx++)
            {
                var c = cyclists[pIdx];
                float d = Vector2.Distance(new Vector2(c.worldPos.x, c.worldPos.z), new Vector2(col.basePos.x, col.basePos.z));
                if (d < 2.8f && d < bestDist)
                {
                    bestDist = d;
                    winnerIdx = pIdx;
                }
            }

            if (winnerIdx >= 0)
            {
                PersistentGameManager.Instance.TryClaimUniqueCollectible(
                    col.uniqueId, winnerIdx, col.rewardType, col.label, col.transform.position, col.points);
                cyclists[winnerIdx].score = PersistentGameManager.Instance.GetPlayer(winnerIdx).levelScores[0];
                Destroy(col.transform.gameObject);
                collectibles.RemoveAt(i);
            }
        }

        for (int r = rockHazards.Count - 1; r >= 0; r--)
        {
            var rk = rockHazards[r];
            if (rk == null) { rockHazards.RemoveAt(r); continue; }

            for (int pIdx = 0; pIdx < 2; pIdx++)
            {
                var c = cyclists[pIdx];
                float d = Vector2.Distance(new Vector2(c.worldPos.x, c.worldPos.z), new Vector2(rk.position.x, rk.position.z));
                if (d < 1.85f)
                {
                    c.speed = Mathf.Max(14f, c.speed - 14f);
                    c.stamina = Mathf.Max(10f, c.stamina - 15f);
                    PersistentGameManager.Instance.AwardPoints(pIdx, PointRewardType.Penalizacion, 0, "Tropiezo en Zona Rocosa", c.bike.position, false, -5);
                    c.score = PersistentGameManager.Instance.GetPlayer(pIdx).levelScores[0];
                    AndeanAudioSystem.Instance?.PlayHitSound();
                    Destroy(rk.gameObject);
                    rockHazards.RemoveAt(r);
                    break;
                }
            }
        }
    }

    void UpdateMountainStations()
    {
        for (int i = 0; i < stations.Count; i++)
        {
            var st = stations[i];
            for (int pIdx = 0; pIdx < 2; pIdx++)
            {
                if (pIdx == 1 && !isTwoPlayerMode) continue;
                var c = cyclists[pIdx];
                if (c.activeStation != null) continue;

                bool already = pIdx == 0 ? st.triggeredP1 : st.triggeredP2;
                if (already) continue;

                float d = Vector2.Distance(new Vector2(c.worldPos.x, c.worldPos.z), new Vector2(st.worldPos.x, st.worldPos.z));
                if (d < 8.5f)
                {
                    if (pIdx == 0) st.triggeredP1 = true;
                    else st.triggeredP2 = true;

                    if (c.nextWaypointIdx <= i + 1)
                        c.nextWaypointIdx = Mathf.Min(ExpeditionWaypoints.Length - 1, i + 2);

                    OpenPlayerMountainStation(c, st);
                }
            }
        }
    }

    public void TriggerManualMountainStation(int stIdx)
    {
        stIdx = Mathf.Clamp(stIdx, 0, stations.Count - 1);
        OpenPlayerMountainStation(cyclists[0], stations[stIdx]);
    }

    void OpenPlayerMountainStation(MountainCyclist c, MountainStation st)
    {
        if (c == null || st == null) return;
        AndeanAudioSystem.Instance?.PlayBikeBell();
        c.activeStation = st;
        c.stationTimer = 10.0f;
        c.orientationStep = 0;
        c.stationProgress = 0f;
        c.stationHits = 0;
        c.stationErrors = 0;
        c.speed = 0f;
    }

    void UpdatePlayerStationModal(MountainCyclist c, Keyboard keyboard, float dt)
    {
        if (c.activeStation == null) return;
        c.stationTimer -= dt;
        int stType = c.activeStation.stationType;

        // Atajos de teclado exclusivos de la cámara de este jugador (sin afectar la cámara del otro jugador)
        if (stType == 0)
        {
            var sign = OrientationSigns[c.orientationStep % OrientationSigns.Length];
            int chosen = -1;
            if (c.playerIndex == 0)
            {
                if (keyboard.digit1Key.wasPressedThisFrame || keyboard.qKey.wasPressedThisFrame) chosen = 0;
                else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame) chosen = 1;
                else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.rKey.wasPressedThisFrame) chosen = 2;
            }
            else
            {
                if (keyboard.numpad1Key.wasPressedThisFrame || keyboard.jKey.wasPressedThisFrame) chosen = 0;
                else if (keyboard.numpad2Key.wasPressedThisFrame || keyboard.kKey.wasPressedThisFrame) chosen = 1;
                else if (keyboard.numpad3Key.wasPressedThisFrame || keyboard.lKey.wasPressedThisFrame) chosen = 2;
            }

            if (chosen >= 0)
            {
                if (chosen == sign.correctPathIndex)
                {
                    c.stationHits += 2;
                    AndeanAudioSystem.Instance?.PlaySuccessSound();
                }
                else
                {
                    c.stationErrors++;
                    AndeanAudioSystem.Instance?.PlayHitSound();
                }
                c.orientationStep++;
                if (c.orientationStep >= OrientationSigns.Length)
                {
                    CompletePlayerMountainStation(c);
                    return;
                }
            }
        }
        else if (stType == 5)
        {
            int[] routeBonus = { 5, 7, 10 };
            int chosen = -1;
            if (c.playerIndex == 0)
            {
                if (keyboard.digit1Key.wasPressedThisFrame || keyboard.qKey.wasPressedThisFrame) chosen = 0;
                else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame) chosen = 1;
                else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.rKey.wasPressedThisFrame) chosen = 2;
            }
            else
            {
                if (keyboard.numpad1Key.wasPressedThisFrame || keyboard.jKey.wasPressedThisFrame) chosen = 0;
                else if (keyboard.numpad2Key.wasPressedThisFrame || keyboard.kKey.wasPressedThisFrame) chosen = 1;
                else if (keyboard.numpad3Key.wasPressedThisFrame || keyboard.lKey.wasPressedThisFrame) chosen = 2;
            }
            if (chosen >= 0)
            {
                c.stationHits = routeBonus[chosen];
                CompletePlayerMountainStation(c);
                return;
            }
        }
        else
        {
            bool hitKey = false;
            if (c.playerIndex == 0)
            {
                hitKey = keyboard.wKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame ||
                         keyboard.aKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame;
            }
            else
            {
                hitKey = keyboard.upArrowKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
                         keyboard.numpadEnterKey.wasPressedThisFrame ||
                         keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame;
            }

            if (hitKey)
            {
                c.stationHits++;
                c.stationProgress = Mathf.Clamp01(c.stationProgress + 0.18f);
                AndeanAudioSystem.Instance?.PlayCoinSound();
            }
        }

        if (c.stationTimer <= 0f || c.stationProgress >= 1f)
        {
            CompletePlayerMountainStation(c);
        }
    }

    void CompletePlayerMountainStation(MountainCyclist c)
    {
        if (c == null || c.activeStation == null) return;

        string stTitle = c.activeStation.title;
        int ptsEarned = Mathf.Max(20, 25 + c.stationHits * 6 + c.miradoresDiscovered * 8 - c.stationErrors * 5);

        c.stamina = 100f;
        c.exhausted = false;
        c.boostTimer = 4.0f;
        c.activeStation = null;

        // Otorgar puntos directamente al jugador que completó el desafío en su cámara (sin bloquear la pantalla del otro jugador)
        PersistentGameManager.Instance.AwardPoints(
            c.playerIndex, PointRewardType.DesafioCompletado, 0,
            $"{stTitle} Superado", c.bike != null ? c.bike.position : c.worldPos, true, ptsEarned);
        c.score = PersistentGameManager.Instance.GetPlayer(c.playerIndex).levelScores[0];
        AndeanAudioSystem.Instance?.PlaySuccessSound();
        statusMessage = $"★ ¡{c.competitorName} completó {stTitle} en su cámara y ganó +{ptsEarned} PTS! ★";
        statusTimer = 3.5f;
    }

    void CheckSummitCompletion()
    {
        if (raceFinished) return;

        Vector3 summitPos = ExpeditionWaypoints[ExpeditionWaypoints.Length - 1];
        for (int i = 0; i < 2; i++)
        {
            var c = cyclists[i];
            float distToSummit = Vector2.Distance(new Vector2(c.worldPos.x, c.worldPos.z), new Vector2(summitPos.x, summitPos.z));
            if (!c.finished && distToSummit <= 11f)
            {
                c.finished = true;
                c.finishTimeSeconds = elapsedLevelTime;

                if (firstSummitWinnerId == -1)
                {
                    firstSummitWinnerId = i;
                    PersistentGameManager.Instance.AwardPoints(i, PointRewardType.TerminarPrimero, 2, "1º en la Cumbre de la Carrera", c.bike.position);
                    PersistentGameManager.Instance.AwardPoints(i, PointRewardType.MedallaOro, 2, "Ganador de la Gran Carrera de los Huancas", null, false);
                    PersistentGameManager.Instance.AwardPoints(1 - i, PointRewardType.MedallaPlata, 2, "Subcampeón de la Gran Carrera", null, false);
                }

                raceFinished = true;
                // Abrir Podio del Nivel 3 y Ceremonia de Gran Final con Padre Justino
                PersistentGameManager.Instance.OpenGrandFinaleCeremony();
                PersistentGameManager.Instance.OpenLevelPodium(2, i, "NIVEL 3: LA GRAN CARRERA DE LOS HUANCAS", "Menu");
                break;
            }
        }
    }

    void LateUpdate()
    {
        for (int i = 0; i < cyclists.Count; i++)
        {
            var c = cyclists[i];
            if (c.characterRoot != null && c.characterHips != null && c.bike != null)
            {
                Vector3 seatPos = c.bike.TransformPoint(new Vector3(0f, 1.05f, -0.08f));
                c.characterRoot.position += seatPos - c.characterHips.position;
            }
        }
    }

    void PopulateRadarBlips()
    {
        radarBlipsBuffer.Clear();

        for (int i = 0; i < miradores.Count; i++)
        {
            var m = miradores[i];
            if (m.root != null)
                radarBlipsBuffer.Add(new MinimapBlip(m.root.position, new Color(0.95f, 0.35f, 1f), "★", 1.35f));
        }

        for (int i = 0; i < apachetas.Count; i++)
        {
            var ap = apachetas[i];
            if (ap.root != null)
                radarBlipsBuffer.Add(new MinimapBlip(ap.root.position, new Color(0.25f, 0.98f, 0.55f), "P", 1.25f));
        }

        for (int i = 0; i < windZones.Count; i++)
        {
            var wz = windZones[i];
            if (wz.root != null)
                radarBlipsBuffer.Add(new MinimapBlip(wz.root.position, new Color(0.45f, 0.92f, 1f), "V", 1.2f));
        }

        for (int i = 0; i < stations.Count; i++)
        {
            var st = stations[i];
            if (st.root != null)
                radarBlipsBuffer.Add(new MinimapBlip(st.root.position, new Color(0.25f, 0.90f, 1f), "M", 1.3f));
        }

        for (int i = 0; i < collectibles.Count; i += 2)
        {
            var col = collectibles[i];
            if (col.transform != null)
                radarBlipsBuffer.Add(new MinimapBlip(col.transform.position, new Color(1f, 0.86f, 0.20f), "$", 0.9f));
        }
    }

    void OnGUI()
    {
        const float VirtualW = 1280f;
        const float VirtualH = 720f;
        Matrix4x4 prevMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / VirtualW, Screen.height / VirtualH, 1f));

        Color goldBorder = new Color(0.95f, 0.75f, 0.22f, 1f);
        Color darkPanel = new Color(0.09f, 0.06f, 0.04f, 0.92f);

        var p1Score = PersistentGameManager.Instance.GetPlayer(0);
        var p2Score = PersistentGameManager.Instance.GetPlayer(1);

        if (cyclists.Count >= 2)
        {
            var c1 = cyclists[0];
            var c2 = cyclists[1];

            if (isTwoPlayerMode)
            {
                RealisticEnvironmentGenerator.DrawSolidRect(new Rect(VirtualW * 0.5f - 3f, 0f, 6f, VirtualH), new Color(0.08f, 0.05f, 0.03f, 0.95f));
                RealisticEnvironmentGenerator.DrawSolidRect(new Rect(VirtualW * 0.5f - 1f, 0f, 2f, VirtualH), goldBorder);
            }

            // Panel J1 Heleuterio con Barra de Resistencia (Stamina)
            DrawCyclistMountainHUD(new Rect(12f, 10f, 355f, 130f), c1, p1Score, new Color(0.28f, 0.68f, 1f));

            // Panel J2 Silverio con Barra de Resistencia (Stamina)
            float rightX = isTwoPlayerMode ? (VirtualW * 0.5f + 12f) : 378f;
            DrawCyclistMountainHUD(new Rect(rightX, 10f, 355f, 130f), c2, p2Score, new Color(1f, 0.42f, 0.36f));
        }

        // Panel superior derecho de acceso a Minijuegos de Montaña y Avance a Nivel 2
        Rect optBox = new Rect(VirtualW - 245f, 10f, 233f, 180f);
        RealisticEnvironmentGenerator.DrawStyledPanel(optBox, "NIVEL 3: LA GRAN CARRERA", goldBorder, darkPanel, 12);

        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(optBox.x + 8f, optBox.y + 30f, 217f, 24f), "🏆 CEREMONIA CON PADRE JUSTINO", new Color(0.88f, 0.62f, 0.14f, 0.98f), 11))
        {
            PersistentGameManager.Instance.OpenGrandFinaleCeremony();
        }
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(optBox.x + 8f, optBox.y + 58f, 105f, 24f), "1. SEÑALES", new Color(0.18f, 0.48f, 0.76f, 0.96f), 11))
            TriggerManualMountainStation(0);
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(optBox.x + 118f, optBox.y + 58f, 107f, 24f), "2. EQUILIBRIO", new Color(0.20f, 0.58f, 0.34f, 0.96f), 11))
            TriggerManualMountainStation(1);
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(optBox.x + 8f, optBox.y + 86f, 105f, 24f), "PASO COOP", new Color(0.16f, 0.66f, 0.54f, 0.96f), 11))
            TriggerManualMountainStation(2);
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(optBox.x + 118f, optBox.y + 86f, 107f, 24f), "3. SUBIDA", new Color(0.58f, 0.26f, 0.78f, 0.96f), 11))
            TriggerManualMountainStation(3);
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(optBox.x + 8f, optBox.y + 114f, 105f, 24f), "4. VIENTO", new Color(0.78f, 0.30f, 0.24f, 0.96f), 11))
            TriggerManualMountainStation(4);
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(optBox.x + 118f, optBox.y + 114f, 107f, 24f), "5. ALTURAS", new Color(0.76f, 0.52f, 0.14f, 0.96f), 11))
            TriggerManualMountainStation(5);
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(optBox.x + 8f, optBox.y + 144f, 217f, 24f), "TABLA CLASIFICACIÓN [TAB]", new Color(0.24f, 0.42f, 0.64f, 0.96f), 11))
        {
            PersistentGameManager.Instance.showLeaderboardOverlay = !PersistentGameManager.Instance.showLeaderboardOverlay;
        }

        bool anyModalOpen = (cyclists.Count > 0 && cyclists[0].activeStation != null) ||
                            (cyclists.Count > 1 && cyclists[1].activeStation != null);
        if (statusTimer > 0f && !anyModalOpen)
        {
            Rect msgBox = new Rect(VirtualW * 0.5f - 420f, VirtualH - 82f, 840f, 34f);
            RealisticEnvironmentGenerator.DrawStyledPanel(msgBox, "", goldBorder, new Color(0.12f, 0.08f, 0.04f, 0.94f));
            RealisticEnvironmentGenerator.DrawStyledLabel(msgBox, statusMessage, 13, TextAnchor.MiddleCenter, new Color(1f, 0.94f, 0.62f));
        }

        Rect helpBox = new Rect(VirtualW * 0.5f - 470f, VirtualH - 42f, 940f, 32f);
        RealisticEnvironmentGenerator.DrawStyledPanel(helpBox, "", new Color(0.72f, 0.56f, 0.22f, 0.9f), new Color(0.08f, 0.06f, 0.04f, 0.90f));
        RealisticEnvironmentGenerator.DrawStyledLabel(helpBox,
            "NIVEL 3: LA GRAN CARRERA DE LOS HUANCAS (MAPA BLENDER) · J1 (WASD) vs J2 (Flechas) · Curvas, Pendientes y Meta en la Cumbre",
            12, TextAnchor.MiddleCenter, Color.white);

        // Dibujar modal de pregunta/estación EXCLUSIVAMENTE en la cámara del jugador que la activó (sin tapar la otra cámara)
        for (int i = 0; i < cyclists.Count; i++)
        {
            if (cyclists[i].activeStation != null)
            {
                DrawPerCameraMountainStationModal(cyclists[i], VirtualW, VirtualH);
            }
        }

        if (paused)
        {
            DrawCalvarioPauseMenu(VirtualW, VirtualH);
        }

        GUI.matrix = prevMatrix;

        // Minimapa Circular y Brújula en tiempo real para J1 y J2
        if (!paused && cyclists.Count >= 2)
        {
            PopulateRadarBlips();
            Vector3 goalPos = summitArch != null ? summitArch.position : ExpeditionWaypoints[ExpeditionWaypoints.Length - 1];

            if (!isTwoPlayerMode)
            {
                Rect fullVp = new Rect(0f, 0f, Screen.width, Screen.height);
                MinimapRadarHUD.DrawCircularMinimap(fullVp, "J1 Heleuterio", cyclists[0].bike, cyclists[1].bike, goalPos, radarBlipsBuffer, 115f, true);
            }
            else
            {
                Rect leftVp = new Rect(0f, 0f, Screen.width * 0.5f, Screen.height);
                Rect rightVp = new Rect(Screen.width * 0.5f, 0f, Screen.width * 0.5f, Screen.height);
                MinimapRadarHUD.DrawCircularMinimap(leftVp, "J1 Heleuterio", cyclists[0].bike, cyclists[1].bike, goalPos, radarBlipsBuffer, 115f, true);
                MinimapRadarHUD.DrawCircularMinimap(rightVp, "J2 Silverio", cyclists[1].bike, cyclists[0].bike, goalPos, radarBlipsBuffer, 115f, true);
            }
        }
    }

    void DrawCyclistMountainHUD(Rect box, MountainCyclist c, PlayerScore ps, Color borderCol)
    {
        RealisticEnvironmentGenerator.DrawStyledCard(box, $"{c.competitorName.ToUpperInvariant()} ({ps.currentRank}° LUGAR GENERAL)", borderCol, new Color(0.08f, 0.10f, 0.15f, 0.88f), 12);
        int wpNum = Mathf.Clamp(c.nextWaypointIdx + 1, 1, ExpeditionWaypoints.Length);
        RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 10f, box.y + 32f, box.width - 20f, 18f),
            $"VEL: {c.speed:0} km/h | HITO: {wpNum}/{ExpeditionWaypoints.Length} | MIRADORES: {c.miradoresDiscovered}/4", 11, TextAnchor.MiddleLeft, Color.white);
        RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 10f, box.y + 52f, box.width - 20f, 18f),
            $"NIVEL 3: {ps.levelScores[2]} PTS  |  TOTAL: {ps.totalScore} PTS", 12, TextAnchor.MiddleLeft, new Color(1f, 0.88f, 0.35f));

        // Barra de Resistencia / Energía (Stamina)
        Rect stamBg = new Rect(box.x + 10f, box.y + 78f, box.width - 20f, 22f);
        RealisticEnvironmentGenerator.DrawStyledPanel(stamBg, "", new Color(0.65f, 0.55f, 0.25f, 0.85f), new Color(0.04f, 0.04f, 0.04f, 0.90f));
        Color stamCol = c.exhausted ? new Color(0.95f, 0.22f, 0.20f) : (c.stamina > 40f ? new Color(0.22f, 0.88f, 0.42f) : new Color(0.98f, 0.68f, 0.16f));
        RealisticEnvironmentGenerator.DrawSolidRect(new Rect(stamBg.x + 2f, stamBg.y + 2f, (stamBg.width - 4f) * Mathf.Clamp01(c.stamina / 100f), stamBg.height - 4f), stamCol);
        RealisticEnvironmentGenerator.DrawStyledLabel(stamBg, $"RESISTENCIA MONTAÑA: {c.stamina:0}%" + (c.exhausted ? " (¡AGOTADO!)" : ""), 11, TextAnchor.MiddleCenter, Color.white);
    }

    /// <summary>
    /// Dibuja la ventana de pregunta/desafío de estación EXCLUSIVAMENTE dentro de la cámara del jugador
    /// que activó la estación (Izquierda para J1 Heleuterio, Derecha para J2 Silverio), dejando libre la otra cámara.
    /// </summary>
    void DrawPerCameraMountainStationModal(MountainCyclist c, float vw, float vh)
    {
        if (c == null || c.activeStation == null) return;
        int stType = c.activeStation.stationType;

        float camBaseX = (c.playerIndex == 0 || !isTwoPlayerMode) ? 18f : (vw * 0.5f + 18f);
        float camWidth = isTwoPlayerMode ? (vw * 0.5f - 36f) : 620f;
        if (!isTwoPlayerMode) camBaseX = vw * 0.5f - 310f;

        Rect box = new Rect(camBaseX, 152f, camWidth, 350f);
        Color borderCol = c.playerIndex == 0 ? new Color(0.28f, 0.76f, 1f) : new Color(1f, 0.45f, 0.36f);

        RealisticEnvironmentGenerator.DrawStyledPanel(box,
            $"★ {c.competitorName.ToUpperInvariant()}: {c.activeStation.title} ({c.stationTimer:0.0}s) ★",
            borderCol, new Color(0.08f, 0.06f, 0.04f, 0.96f), 12);

        RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 14f, box.y + 30f, box.width - 28f, 38f),
            c.activeStation.description, 11, TextAnchor.MiddleCenter, Color.white);

        string[] keyHints = c.playerIndex == 0
            ? new[] { "[1 / Q]", "[2 / E]", "[3 / R]" }
            : new[] { "[NUM 1 / J]", "[NUM 2 / K]", "[NUM 3 / L]" };

        if (stType == 0)
        {
            var sign = OrientationSigns[c.orientationStep % OrientationSigns.Length];
            RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 16f, box.y + 72f, box.width - 32f, 48f),
                $"{sign.signTitle}\n«{sign.clue}»", 11, TextAnchor.MiddleCenter, new Color(1f, 0.90f, 0.45f));

            for (int i = 0; i < sign.pathOptions.Length; i++)
            {
                Rect btnR = new Rect(box.x + 18f, box.y + 128f + i * 48f, box.width - 36f, 40f);
                if (RealisticEnvironmentGenerator.DrawStyledButton(btnR,
                    $"{keyHints[i]} {sign.pathOptions[i]}", new Color(0.22f, 0.48f, 0.74f, 0.96f), 11))
                {
                    if (i == sign.correctPathIndex)
                    {
                        c.stationHits += 2;
                        AndeanAudioSystem.Instance?.PlaySuccessSound();
                    }
                    else
                    {
                        c.stationErrors++;
                        AndeanAudioSystem.Instance?.PlayHitSound();
                    }
                    c.orientationStep++;
                    if (c.orientationStep >= OrientationSigns.Length) CompletePlayerMountainStation(c);
                    return;
                }
            }
            return;
        }

        if (stType == 5)
        {
            string[] mRoutes =
            {
                "ESTRATEGIA DE TERRAZAS (100% energía + 30 PTS)",
                "ATAJO DE QUEÑUAS Y ROCA (45 PTS + Turbo)",
                "CUMBRE DIRECTA DEL CÓNDOR (60 PTS + Medalla)"
            };
            int[] routeBonus = { 5, 7, 10 };
            for (int r = 0; r < 3; r++)
            {
                Rect btnR = new Rect(box.x + 18f, box.y + 100f + r * 54f, box.width - 36f, 44f);
                if (RealisticEnvironmentGenerator.DrawStyledButton(btnR,
                    $"{keyHints[r]} {mRoutes[r]}", new Color(0.56f, 0.28f, 0.74f, 0.96f), 11))
                {
                    c.stationHits = routeBonus[r];
                    CompletePlayerMountainStation(c);
                    return;
                }
            }
            return;
        }

        string envBanner = stType == 4
            ? (Mathf.Sin(Time.time * 2.5f) >= 0f ? "🌬 VIENTO AL ESTE: Compensa con dirección" : "🌬 VIENTO AL OESTE: Compensa con dirección")
            : (stType == 1 ? $"⚖ ESTABILIDAD EN FILO ROCOSO: {(balanceCursor * 100f):0}%" : "⛰ CADENCIA DE MONTAÑA EN TU CÁMARA");
        RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 14f, box.y + 76f, box.width - 28f, 24f),
            envBanner, 11, TextAnchor.MiddleCenter, new Color(0.45f, 0.95f, 1f));

        Rect bar = new Rect(box.x + 22f, box.y + 112f, box.width - 44f, 34f);
        RealisticEnvironmentGenerator.DrawStyledPanel(bar, "", borderCol, new Color(0.05f, 0.08f, 0.12f, 0.95f));
        RealisticEnvironmentGenerator.DrawSolidRect(new Rect(bar.x + 4f, bar.y + 4f, Mathf.Clamp01(c.stationProgress) * (bar.width - 8f), 26f), borderCol);
        RealisticEnvironmentGenerator.DrawStyledLabel(bar,
            $"{c.competitorName.ToUpperInvariant()}: {Mathf.RoundToInt(c.stationProgress * 100f)}% (Aciertos: {c.stationHits})",
            12, TextAnchor.MiddleCenter, Color.white);

        string actionHint = c.playerIndex == 0 ? "MANIOBRAR [WASD / ESPACIO]" : "MANIOBRAR [FLECHAS / ENTER]";
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 40f, box.y + 168f, box.width - 80f, 48f),
            actionHint, borderCol, 12))
        {
            c.stationHits++;
            c.stationProgress = Mathf.Clamp01(c.stationProgress + 0.18f);
            AndeanAudioSystem.Instance?.PlayCoinSound();
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + box.width * 0.5f - 110f, box.yMax - 48f, 220f, 36f),
            "COMPLETAR Y SEGUIR RUTA", new Color(0.20f, 0.58f, 0.30f, 0.96f), 11))
        {
            CompletePlayerMountainStation(c);
        }
    }

    void DrawCalvarioPauseMenu(float vw, float vh)
    {
        RealisticEnvironmentGenerator.DrawSolidRect(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.58f));
        Rect box = new Rect(vw * 0.5f - 250f, vh * 0.5f - 175f, 500f, 350f);
        RealisticEnvironmentGenerator.DrawStyledPanel(box, "★ PAUSA — NIVEL 3: LA GRAN CARRERA DE LOS HUANCAS ★",
            new Color(0.96f, 0.76f, 0.22f, 1f), new Color(0.10f, 0.07f, 0.05f, 0.97f), 16);

        RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 30f, box.y + 46f, 440f, 44f),
            "Los puntos acumulados por Heleuterio y Silverio en los 3 niveles se guardan automáticamente en JSON.",
            13, TextAnchor.MiddleCenter, Color.white);

        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 40f, box.y + 106f, 420f, 42f),
            "CONTINUAR EN LA GRAN CARRERA", new Color(0.20f, 0.58f, 0.30f, 0.96f), 14))
        {
            paused = false;
            Time.timeScale = 1f;
        }
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 40f, box.y + 158f, 202f, 42f),
            "IR A NIVEL 1 (LA FIESTA)", new Color(0.56f, 0.24f, 0.68f, 0.96f), 12))
        {
            paused = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene("Nivel 3");
        }
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 258f, box.y + 158f, 202f, 42f),
            "IR A NIVEL 2 (DESAFÍO)", new Color(0.68f, 0.38f, 0.14f, 0.96f), 12))
        {
            paused = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene("Nivel2_Recoleccion");
        }
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 40f, box.y + 210f, 420f, 42f),
            "🏆 VER CLASIFICACIÓN GENERAL", new Color(0.82f, 0.56f, 0.12f, 0.96f), 13))
        {
            paused = false;
            Time.timeScale = 1f;
            PersistentGameManager.Instance.showLeaderboardOverlay = true;
        }
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 40f, box.y + 262f, 420f, 42f),
            "VOLVER AL MENÚ PRINCIPAL", new Color(0.48f, 0.20f, 0.18f, 0.96f), 13))
        {
            paused = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene("Menu");
        }
    }
}
