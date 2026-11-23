using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

/// <summary>
/// NIVEL 1: POLVO EN LA PLAZA — LA BICICLETA DE LOS HUANCA: LA GRAN CARRERA.
/// Centrado en carreras, conducción, velocidad, habilidad, atajos y rivalidad entre Heleuterio (J1) y Silverio (J2).
/// Incluye los 5 Minijuegos Exclusivos de Conducción, el desafío de Cooperación Temporal "El Puente de los Dos Ciclistas",
/// integración con PersistentGameManager (JSON), y Minimapa Circular + Brújula independiente por jugador.
/// </summary>
public sealed class FirstBikeLevel : MonoBehaviour
{
    const string FlyingCharacterFbxPath = "Assets/Personajes/Flying Bicycle Kick.fbx";
    const string SilverioFbxPath = "Assets/Personajes/Catwalk Walk Forward 03.fbx";
    const float RoadWidth = 14.5f;
    const int StartingLives = 3, MaximumLives = 5;

    struct StageConfig
    {
        public int number;
        public string title;
        public string subtitle;
        public float finishDistance;
        public float baseSpeed;
        public float maxSpeed;
        public float throwIntervalMin;
        public float throwIntervalMax;
        public float rockSpeed;
        public bool doubleRocks;
        public float windStrength;
        public Color sunColor;
        public float sunAngleX;
    }

    static readonly StageConfig[] Stages =
    {
        new StageConfig
        {
            number = 1,
            title = "NIVEL 1 · POLVO EN LA PLAZA (CIRCUITO PUCARANI)",
            subtitle = "680 m · 5 Desafíos de Conducción + Puente Cooperativo + Atajos y Monedas",
            finishDistance = 680f,
            baseSpeed = 40f,
            maxSpeed = 80f,
            throwIntervalMin = 2.5f,
            throwIntervalMax = 3.5f,
            rockSpeed = 16f,
            doubleRocks = false,
            windStrength = 0.65f,
            sunColor = new Color(1f, 0.92f, 0.74f),
            sunAngleX = 32f
        },
        new StageConfig
        {
            number = 2,
            title = "NIVEL 1 · ETAPA 2: PASO DE LA CUMBRE",
            subtitle = "880 m · Curvas en S Cerradas, Hielo, Troncos Rodantes y Contrarreloj",
            finishDistance = 880f,
            baseSpeed = 48f,
            maxSpeed = 88f,
            throwIntervalMin = 1.80f,
            throwIntervalMax = 2.50f,
            rockSpeed = 22f,
            doubleRocks = true,
            windStrength = 1.55f,
            sunColor = new Color(1f, 0.82f, 0.60f),
            sunAngleX = 24f
        },
        new StageConfig
        {
            number = 3,
            title = "NIVEL 1 · ETAPA 3: DESCENSO DEL ILLIMANI",
            subtitle = "1200 m · Velocidad Extrema, Viento Cruzado, Atajos de Riesgo y Gran Salto",
            finishDistance = 1200f,
            baseSpeed = 56f,
            maxSpeed = 98f,
            throwIntervalMin = 1.30f,
            throwIntervalMax = 1.90f,
            rockSpeed = 26f,
            doubleRocks = true,
            windStrength = 2.35f,
            sunColor = new Color(0.98f, 0.86f, 0.95f),
            sunAngleX = 18f
        }
    };

    static int selectedStageIndex;
    static bool twoPlayerModeRequested = true;
    static bool autoStartFromMainMenu;

    public static void LaunchWithMode(bool twoPlayers, int stageIndex = 0)
    {
        twoPlayerModeRequested = twoPlayers;
        selectedStageIndex = Mathf.Clamp(stageIndex, 0, Stages.Length - 1);
        autoStartFromMainMenu = true;
        ThirdCalvarioLevel.SetRequestedPlayerMode(twoPlayers);
    }

    sealed class CyclistState
    {
        public int playerIndex;
        public string label;
        public string competitorName;
        public Transform bike;
        public Transform rearWheel, frontWheel;
        public Transform characterRoot, characterHips;
        public Transform shieldVisual;
        public PlayableGraph graph;
        public AnimationClipPlayable clipPlayable;
        public Camera cam;

        public float lane;
        public float distance;
        public float speed;
        public float jumpY;
        public float jumpVelocity;
        public float trickFlipAngle;
        public float boostTimer;
        public float shieldTimer;
        public float mudSlowTimer;
        public float iceSlideTimer;
        public float iceSlideDir;
        public float hitCooldown;
        public int lives = StartingLives;
        public int coins;
        public int score;
        public bool finished;
        public bool eliminated;
        public float finishTimeSeconds;

        // Métricas en vivo para los 5 Minijuegos de Conducción + Puente Cooperativo
        public int slalomGatesPassed;
        public int slalomErrors;
        public float slalomTime;

        public int curveNodesHeld;
        public int curveCrashes;
        public float curveTime;

        public float timeTrialSectorSeconds;
        public int timeTrialCheckpoints;

        public int chosenShortcutRoute; // 0 = Segura, 1 = Rápida, 2 = Difícil

        public float lastJumpDistance;
        public float lastJumpBalanceScore;
        public float lastLandingPrecision;

        public int bridgeContributionClicks;
    }

    sealed class RampInstance
    {
        public Transform root;
        public float z;
        public float x;
        public float width;
        public float length;
        public bool isGrandJumpMinigame;
    }

    sealed class CoinInstance
    {
        public string uniqueId;
        public PointRewardType rewardType;
        public string label;
        public Transform transform;
        public Vector3 basePos;
        public float phase;
    }

    sealed class AnimalInstance
    {
        public Transform root;
        public Transform[] legs;
        public Transform leftWing, rightWing;
        public bool isCondor;
        public bool crossesRoad;
        public Vector3 startPos;
        public float walkSpeed;
        public float phase;
    }

    /// <summary>
    /// 6 Estaciones de Desafío en el circuito de Nivel 1:
    /// 0 = Minijuego 1: Slalom Competitivo
    /// 1 = Minijuego 2: Dominio de Curvas
    /// 2 = Minijuego 3: Contrarreloj Individual
    /// 3 = Cooperación Temporal: El Puente de los Dos Ciclistas
    /// 4 = Minijuego 4: Desafío de Atajos (Ruta Segura / Rápida / Difícil)
    /// 5 = Minijuego 5: Salto y Aterrizaje
    /// </summary>
    sealed class DrivingChallengeStation
    {
        public int stationType;
        public string name;
        public string description;
        public float zPosition;
        public bool triggered;
        public Transform root;
    }

    sealed class SlalomGateInstance
    {
        public Transform root;
        public float z;
        public float centerX;
        public float halfWidth;
        public bool evaluatedP1;
        public bool evaluatedP2;
    }

    sealed class SurfaceHazardPatch
    {
        public Transform root;
        public float x;
        public float z;
        public float radiusX;
        public float radiusZ;
        public bool isIce;
        public bool isBoostPad;
    }

    sealed class MovingBarrierInstance
    {
        public Transform root;
        public float z;
        public float phase;
        public float speed;
        public float halfWidth;
    }

    readonly List<Transform> fixedObstacles = new List<Transform>();
    readonly List<Transform> thrownObstacles = new List<Transform>();
    readonly List<Transform> lifePickups = new List<Transform>();
    readonly List<RampInstance> ramps = new List<RampInstance>();
    readonly List<CoinInstance> coins = new List<CoinInstance>();
    readonly List<AnimalInstance> animals = new List<AnimalInstance>();
    readonly List<DrivingChallengeStation> stations = new List<DrivingChallengeStation>();
    readonly List<SlalomGateInstance> slalomGates = new List<SlalomGateInstance>();
    readonly List<SurfaceHazardPatch> surfacePatches = new List<SurfaceHazardPatch>();
    readonly List<MovingBarrierInstance> movingBarriers = new List<MovingBarrierInstance>();
    readonly List<MinimapBlip> radarBlipsBuffer = new List<MinimapBlip>();

    readonly List<CyclistState> players = new List<CyclistState>();
    AnimationClip sharedFlyingClip;

    Transform silverio;
    Transform finishLine;
    Transform realisticLandscapeRoot;
    Transform stageDynamicRoot;

    StageConfig currentStage;
    bool isTwoPlayerMode = true;
    float throwTimer = 2.2f;
    float windGustTimer;
    float windGustDirection;
    float messageTimer;
    string message = "DOS RIVALES, UNA COMPETENCIA Y UN SOLO GANADOR · ¡Compite en las calles de Pucarani!";
    bool waitingToStart = true;
    bool paused, gameOver, finished;
    string winnerBanner = "";
    int firstArrivalPlayerId = -1;
    float levelElapsedSeconds;

    // Estado interactivo del desafío de conducción o cooperación temporal activo
    bool minigameActive;
    DrivingChallengeStation activeStation;
    float minigameTimer;
    float minigameDuration;
    float p1MiniProgress, p2MiniProgress;
    int p1MiniHits, p2MiniHits;
    int p1MiniErrors, p2MiniErrors;
    float minigameCursor;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartLevel()
    {
        // El Nivel 1 ("Mapa_Jugable") ahora corresponde a "EL DESAFÍO DEL CALVARIO" (ThirdCalvarioLevel)
    }

    void Start()
    {
        if (SceneManager.GetActiveScene().name == "Mapa_Jugable")
        {
            enabled = false;
            return;
        }
        Time.timeScale = 1f;
        AudioListener.volume = PlayerPrefs.GetFloat("volumen_juego", 0.8f);
        AndeanAudioSystem.EnsureInstance();
        PersistentGameManager.Instance.SyncCurrentLevelFromScene("Mapa_Jugable");

        isTwoPlayerMode = twoPlayerModeRequested;

        var existingBike = GameObject.Find("Bicicleta del jugador")?.transform;
        silverio = GameObject.Find("Silverio - rival")?.transform;
        finishLine = GameObject.Find("Meta - fin del nivel")?.transform ?? GameObject.Find("Meta del nivel")?.transform;
        if (existingBike == null) BuildRuntimeLevel(out existingBike);

        UpgradeEnvironmentToRealistic3D();
        SetupPlayers(existingBike);
        SetupRealisticSilverio();

        bool showMenu = !autoStartFromMainMenu;
        autoStartFromMainMenu = false;
        ApplyStage(selectedStageIndex, showReadyScreen: showMenu);
    }

    void OnDestroy()
    {
        foreach (var p in players)
        {
            if (p.graph.IsValid())
                p.graph.Destroy();
        }
    }

    /// <summary>
    /// Curva 3D real del circuito de Pucarani:
    /// Incluye curvas abiertas (z=45..190), curvas en S consecutivas (z=190..380),
    /// sector de intersección/bifurcación de 3 rutas (z=380..540) y curvas cerradas finales (z=540+).
    /// </summary>
    float GetRoadCenterOffset(float z)
    {
        if (z <= 25f) return 0f;
        float blend = Mathf.Clamp01((z - 25f) / 35f);
        float openCurves = Mathf.Sin((z - 25f) * 0.018f) * 24f;
        float sChicanes = Mathf.Sin((z - 90f) * 0.044f) * 14f * Mathf.Clamp01((z - 110f) / 60f);
        float hairpins = Mathf.Cos((z - 260f) * 0.029f) * 11f * Mathf.Clamp01((z - 260f) / 80f);
        return blend * (openCurves + sChicanes + hairpins);
    }

    /// <summary>
    /// Pendientes, cuestas y desniveles verticales del circuito en 3D.
    /// </summary>
    float GetRoadElevationY(float z)
    {
        if (z <= 30f) return 0f;
        float blend = Mathf.Clamp01((z - 30f) / 40f);
        float hill1 = Mathf.Sin((z - 30f) * 0.015f) * 3.8f;
        float hill2 = Mathf.Sin((z - 120f) * 0.033f) * 2.2f;
        return Mathf.Max(0f, blend * (hill1 + hill2 + 3.2f));
    }

    float GetRoadYawDeg(float z)
    {
        const float dz = 1.5f;
        float dx = GetRoadCenterOffset(z + dz) - GetRoadCenterOffset(z - dz);
        return Mathf.Atan2(dx, dz * 2f) * Mathf.Rad2Deg;
    }

    float GetRoadPitchDeg(float z)
    {
        const float dz = 1.5f;
        float dy = GetRoadElevationY(z + dz) - GetRoadElevationY(z - dz);
        return -Mathf.Atan2(dy, dz * 2f) * Mathf.Rad2Deg;
    }

    float GetRoadCurvature(float z)
    {
        const float dz = 2.0f;
        float yaw1 = GetRoadYawDeg(z - dz);
        float yaw2 = GetRoadYawDeg(z + dz);
        return Mathf.DeltaAngle(yaw1, yaw2) / (dz * 2f);
    }

    Vector3 RoadWorldPoint(float z, float lateralOffset = 0f, float heightOffset = 0f)
    {
        return new Vector3(GetRoadCenterOffset(z) + lateralOffset, GetRoadElevationY(z) + heightOffset, z);
    }

    Quaternion RoadRotation(float z)
    {
        return Quaternion.Euler(GetRoadPitchDeg(z), GetRoadYawDeg(z), 0f);
    }

    void SetupPlayers(Transform player1Bike)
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
        players.Clear();

        // Jugador 1: Heleuterio (Azul / Dorado)
        var p1 = CreateCyclistState(0, "HELEUTERIO (J1 · WASD)", "Heleuterio", player1Bike, flyingPrefab,
            new Color(0.10f, 0.52f, 0.98f), new Color(1.0f, 0.72f, 0.12f));
        players.Add(p1);

        // Jugador 2: Silverio (Rojo / Turquesa)
        var bike2Obj = GameObject.Find("Bicicleta del jugador 2")?.transform;
        if (bike2Obj == null)
        {
            bike2Obj = BuildCyclist(
                player1Bike.parent,
                "Bicicleta del jugador 2",
                new Color(0.96f, 0.22f, 0.28f),
                new Color(0.12f, 0.88f, 0.76f));
        }
        var p2 = CreateCyclistState(1, "SILVERIO (J2 · FLECHAS)", "Silverio", bike2Obj, flyingPrefab,
            new Color(0.95f, 0.26f, 0.22f), new Color(0.12f, 0.88f, 0.76f));
        players.Add(p2);

        ConfigurePlayerModeCameras();
    }

    CyclistState CreateCyclistState(int index, string label, string compName, Transform bikeTransform, GameObject flyingPrefab, Color clothAccent, Color frameColor)
    {
        var state = new CyclistState
        {
            playerIndex = index,
            label = label,
            competitorName = compName,
            bike = bikeTransform,
            rearWheel = bikeTransform.Find("Rueda trasera"),
            frontWheel = bikeTransform.Find("Rueda delantera")
        };

        bikeTransform.localScale = Vector3.one * 1.52f;

        if (state.rearWheel != null)
        {
            state.rearWheel.localEulerAngles = new Vector3(0f, 0f, 90f);
            state.rearWheel.localScale = new Vector3(0.92f, 0.07f, 0.92f);
        }
        if (state.frontWheel != null)
        {
            state.frontWheel.localEulerAngles = new Vector3(0f, 0f, 90f);
            state.frontWheel.localScale = new Vector3(0.92f, 0.07f, 0.92f);
        }

        var existingShield = bikeTransform.Find("Escudo Dorado");
        if (existingShield != null)
        {
            state.shieldVisual = existingShield;
        }
        else
        {
            var shieldObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            shieldObj.name = "Escudo Dorado";
            shieldObj.transform.SetParent(bikeTransform, false);
            shieldObj.transform.localPosition = new Vector3(0f, 0.95f, 0f);
            shieldObj.transform.localScale = new Vector3(1.65f, 1.85f, 2.35f);
            Destroy(shieldObj.GetComponent<Collider>());
            var shieldMat = new Material(RealisticEnvironmentGenerator.LitShader)
            {
                color = new Color(1.0f, 0.85f, 0.18f, 0.35f)
            };
            shieldObj.GetComponent<Renderer>().sharedMaterial = shieldMat;
            state.shieldVisual = shieldObj.transform;
        }
        state.shieldVisual.gameObject.SetActive(false);

        var frame = bikeTransform.Find("Cuadro");
        if (frame != null && frame.TryGetComponent<Renderer>(out var frameRen))
            frameRen.sharedMaterial = new Material(RealisticEnvironmentGenerator.LitShader) { color = frameColor };

        var existingChar = bikeTransform.Find("Personaje Flying");
        if (existingChar != null) state.characterRoot = existingChar;
        else if (flyingPrefab != null)
        {
            var inst = Instantiate(flyingPrefab, bikeTransform);
            inst.name = "Personaje Flying";
            state.characterRoot = inst.transform;
            state.characterRoot.localPosition = new Vector3(0f, 0.48f, -0.08f);
            state.characterRoot.localRotation = Quaternion.identity;
            state.characterRoot.localScale = Vector3.one;
        }

        if (state.characterRoot != null)
        {
            foreach (Transform child in bikeTransform)
            {
                if (child.name.Contains("Ciclista") || child.name.Contains("Casco"))
                    child.gameObject.SetActive(false);
            }
            foreach (var col in state.characterRoot.GetComponentsInChildren<Collider>())
                Destroy(col);

            Bounds bounds = default;
            bool hasBounds = false;
            foreach (var r in state.characterRoot.GetComponentsInChildren<Renderer>())
            {
                if (!hasBounds) { bounds = r.bounds; hasBounds = true; }
                else bounds.Encapsulate(r.bounds);
            }
            if (hasBounds && bounds.size.y > 0.05f)
            {
                float factor = Mathf.Clamp(2.25f / bounds.size.y, 0.2f, 6f);
                state.characterRoot.localScale = Vector3.one * factor;
            }

            RealisticEnvironmentGenerator.UpgradeCharacterMaterialsRealistic(state.characterRoot, clothAccent);

            foreach (var t in state.characterRoot.GetComponentsInChildren<Transform>())
            {
                if (state.characterHips == null && t.name.ToLowerInvariant().Contains("hips"))
                {
                    state.characterHips = t;
                    break;
                }
            }

            if (sharedFlyingClip != null)
            {
                var animator = state.characterRoot.GetComponent<Animator>();
                if (animator == null) animator = state.characterRoot.gameObject.AddComponent<Animator>();
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                state.graph = PlayableGraph.Create("Level1_Player_" + (index + 1));
                state.graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                var output = AnimationPlayableOutput.Create(state.graph, "Animation", animator);
                state.clipPlayable = AnimationClipPlayable.Create(state.graph, sharedFlyingClip);
                output.SetSourcePlayable(state.clipPlayable);
                state.graph.Play();
            }
        }

        return state;
    }

    void ConfigurePlayerModeCameras()
    {
        if (players.Count < 2) return;

        var cam1 = Camera.main;
        if (cam1 == null)
        {
            cam1 = new GameObject("Main Camera").AddComponent<Camera>();
            cam1.tag = "MainCamera";
            cam1.gameObject.AddComponent<AudioListener>();
        }
        players[0].cam = cam1;

        var cam2Obj = GameObject.Find("Camara_Jugador2_Nivel1");
        Camera cam2 = cam2Obj != null ? cam2Obj.GetComponent<Camera>() : null;
        if (cam2 == null)
        {
            cam2Obj = new GameObject("Camara_Jugador2_Nivel1");
            cam2 = cam2Obj.AddComponent<Camera>();
        }
        players[1].cam = cam2;

        if (isTwoPlayerMode)
        {
            cam1.rect = new Rect(0f, 0f, 0.5f, 1f);
            cam1.fieldOfView = 62f;

            cam2.gameObject.SetActive(true);
            cam2.rect = new Rect(0.5f, 0f, 0.5f, 1f);
            cam2.fieldOfView = 62f;
            cam2.clearFlags = cam1.clearFlags;
            cam2.backgroundColor = cam1.backgroundColor;

            players[1].bike.gameObject.SetActive(true);
        }
        else
        {
            cam1.rect = new Rect(0f, 0f, 1f, 1f);
            cam1.fieldOfView = 62f;

            cam2.gameObject.SetActive(false);
            players[1].bike.gameObject.SetActive(true); // En modo 1J, Silverio corre como rival IA en su bicicleta
        }
    }

    void SetTwoPlayerMode(bool enableTwoPlayers)
    {
        isTwoPlayerMode = enableTwoPlayers;
        twoPlayerModeRequested = enableTwoPlayers;
        ConfigurePlayerModeCameras();
        ApplyStage(selectedStageIndex, showReadyScreen: waitingToStart);
    }

    void ApplyStage(int stageIdx, bool showReadyScreen)
    {
        selectedStageIndex = Mathf.Clamp(stageIdx, 0, Stages.Length - 1);
        currentStage = Stages[selectedStageIndex];

        ConfigurePlayerModeCameras();
        RealisticEnvironmentGenerator.ApplyRealisticSkyAndPostProcessing(currentStage.sunColor, currentStage.sunAngleX, -32f, 1.32f);
        ConfigurePlayerModeCameras();

        throwTimer = 1.8f;
        windGustTimer = 0f;
        windGustDirection = 0f;
        finished = false;
        gameOver = false;
        paused = false;
        minigameActive = false;
        activeStation = null;
        winnerBanner = "";
        firstArrivalPlayerId = -1;
        levelElapsedSeconds = 0f;
        waitingToStart = showReadyScreen;
        Time.timeScale = 1f;

        for (int i = 0; i < players.Count; i++)
        {
            var p = players[i];
            p.distance = 0f;
            p.lane = (i == 0 ? -2.2f : 2.2f);
            p.speed = currentStage.baseSpeed;
            p.jumpY = 0f;
            p.jumpVelocity = 0f;
            p.trickFlipAngle = 0f;
            p.boostTimer = 0f;
            p.shieldTimer = 0f;
            p.mudSlowTimer = 0f;
            p.iceSlideTimer = 0f;
            p.iceSlideDir = 0f;
            p.hitCooldown = 0f;
            p.lives = StartingLives;
            p.coins = 0;
            p.score = PersistentGameManager.Instance.GetPlayer(i).levelScores[0];
            p.finished = false;
            p.eliminated = false;
            p.finishTimeSeconds = 0f;

            p.slalomGatesPassed = 0;
            p.slalomErrors = 0;
            p.slalomTime = 0f;
            p.curveNodesHeld = 0;
            p.curveCrashes = 0;
            p.curveTime = 0f;
            p.timeTrialSectorSeconds = 0f;
            p.timeTrialCheckpoints = 0;
            p.chosenShortcutRoute = 1;
            p.lastJumpDistance = 0f;
            p.lastJumpBalanceScore = 0f;
            p.lastLandingPrecision = 0f;
            p.bridgeContributionClicks = 0;

            if (p.shieldVisual != null)
                p.shieldVisual.gameObject.SetActive(false);

            if (p.bike != null)
            {
                p.bike.position = RoadWorldPoint(0f, p.lane, 0.48f);
                p.bike.rotation = RoadRotation(0f);
            }
            if (p.cam != null && p.bike != null)
            {
                p.cam.transform.position = p.bike.position + new Vector3(0f, 5.2f, -9.2f);
                p.cam.transform.LookAt(p.bike.position + new Vector3(0f, 1.35f, 8f));
            }
        }

        if (finishLine != null)
        {
            finishLine.position = RoadWorldPoint(currentStage.finishDistance, 0f, 0.08f);
            finishLine.rotation = RoadRotation(currentStage.finishDistance);
        }

        RebuildStageFeatures();

        string modeTxt = isTwoPlayerMode ? "2 RIVALES (HELEUTERIO vs SILVERIO)" : "1 JUGADOR vs RIVAL IA SILVERIO";
        message = $"{currentStage.title} ({modeTxt}) — ¡Gana la carrera y acumula la mayor puntuación!";
        messageTimer = 4.5f;
    }

    void RebuildStageFeatures()
    {
        if (stageDynamicRoot != null) Destroy(stageDynamicRoot.gameObject);
        stageDynamicRoot = new GameObject("Elementos_Dinamicos_Etapa").transform;

        fixedObstacles.Clear();
        thrownObstacles.Clear();
        lifePickups.Clear();
        ramps.Clear();
        coins.Clear();
        animals.Clear();
        stations.Clear();
        slalomGates.Clear();
        surfacePatches.Clear();
        movingBarriers.Clear();

        foreach (Transform item in FindObjectsByType<Transform>())
        {
            if (item != null && item.name.StartsWith("Obstáculo fijo"))
                item.gameObject.SetActive(false);
        }

        // 1. Estaciones de los 5 Minijuegos Exclusivos de Conducción + "El Puente de los Dos Ciclistas"
        CreateDrivingChallengeStations();

        // 2. Puertas físicas del Slalom Competitivo (Minijuego 1)
        CreateSlalomGatesSector();

        // 3. Bifurcación física de 3 Rutas para el Desafío de Atajos (Ruta Segura, Rápida y Difícil)
        CreateShortcutBranchesSector();

        // 4. Rampas de Salto Acrobático + Gran Rampa de Salto y Aterrizaje (Minijuego 5)
        CreateRampsAndJumpCoins();

        // 5. Tramos de Tierra/Barro, Placas de Hielo, Zonas de Aceleración (Boost) y Obstáculos Móviles
        CreateSurfaceHazardsAndMovingBarriers();

        // 6. Monedas (5 pts), Monedas Especiales (15 pts), Objetos Secretos (25 pts) y Estrellas (40 pts)
        CreateRoadCoinLinesAndSpecialCollectibles();

        // 7. Fauna Andina y Espectadores
        CreateAndeanAnimals();
        SpawnRoadsideVillagers();

        // 8. Rocas de ruta y botiquines siguiendo la curva 3D y pendiente de la carretera
        float step = selectedStageIndex == 0 ? 52f : (selectedStageIndex == 1 ? 40f : 32f);
        for (float z = 54f; z < currentStage.finishDistance - 30f; z += step)
        {
            if (IsNearLandmarkOrRamp(z, 14f)) continue;
            float side = ((int)(z / step) % 2 == 0) ? -1f : 1f;
            float x = side * Random.Range(1.8f, 4.5f);
            var boulder = RealisticEnvironmentGenerator.CreateRealisticBoulder(
                stageDynamicRoot, "Roca de ruta",
                RoadWorldPoint(z, x, 0.52f),
                new Vector3(1.45f, 1.05f, 1.35f),
                new Color(0.52f, 0.44f, 0.36f), false);
            fixedObstacles.Add(boulder.transform);
        }

        int kitCount = selectedStageIndex + 3;
        for (int i = 1; i <= kitCount; i++)
        {
            float zPos = (currentStage.finishDistance / (kitCount + 1)) * i + 12f;
            float localX = (i % 2 == 0) ? -3.2f : 3.2f;
            var kit = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            kit.name = "Botiquín de ruta";
            kit.transform.SetParent(stageDynamicRoot, false);
            kit.transform.position = RoadWorldPoint(zPos, localX, 1f);
            kit.transform.localScale = Vector3.one * 0.85f;
            kit.GetComponent<Renderer>().sharedMaterial = new Material(RealisticEnvironmentGenerator.LitShader) { color = new Color(0.98f, 0.16f, 0.18f) };
            Destroy(kit.GetComponent<Collider>());
            lifePickups.Add(kit.transform);
        }
    }

    bool IsNearLandmarkOrRamp(float z, float margin)
    {
        foreach (var st in stations)
            if (Mathf.Abs(st.zPosition - z) < margin) return true;
        foreach (var r in ramps)
            if (Mathf.Abs(r.z - z) < margin) return true;
        return false;
    }

    void CreateDrivingChallengeStations()
    {
        string[] names =
        {
            "MINIJUEGO 1: SLALOM COMPETITIVO",
            "MINIJUEGO 2: DOMINIO DE CURVAS EN S",
            "MINIJUEGO 3: CONTRARRELOJ INDIVIDUAL",
            "COOPERACIÓN TEMPORAL: EL PUENTE DE LOS DOS CICLISTAS",
            "MINIJUEGO 4: DESAFÍO DE ATAJOS (3 RUTAS)",
            "MINIJUEGO 5: SALTO Y ATERRIZAJE DE PRECISIÓN"
        };
        string[] descriptions =
        {
            "Atraviesa los pórticos de slalom con precisión: J1 [A/D] vs J2 [←/→]. Se evalúa precisión, errores y tiempo.",
            "Mantén la trazada óptima en la serie de curvas consecutivas sin chocar. Bonificación por control limpio.",
            "Cronómetro independiente por competidor: acelera al máximo entre los puntos de control para marcar el récord.",
            "¡Puente colgante bloqueado! Ambos ciclistas activan los contrapesos y reciben puntos según su contribución individual.",
            "Elige tu ruta: [1] Ruta Segura (estable) · [2] Ruta Rápida (zonas turbo) · [3] Ruta Difícil (objetos especiales y secretos).",
            "Supera la Gran Rampa de Pucarani: controla distancia, equilibrio en el aire, aterrizaje y tiempo de ejecución."
        };
        Color[] archColors =
        {
            new Color(0.98f, 0.42f, 0.12f),
            new Color(0.14f, 0.72f, 0.96f),
            new Color(0.96f, 0.78f, 0.14f),
            new Color(0.22f, 0.86f, 0.42f),
            new Color(0.74f, 0.26f, 0.94f),
            new Color(0.94f, 0.22f, 0.48f)
        };
        float[] fractions = { 0.15f, 0.30f, 0.46f, 0.60f, 0.74f, 0.88f };

        for (int i = 0; i < 6; i++)
        {
            float z = Mathf.Round(currentStage.finishDistance * fractions[i]);
            var root = new GameObject("Estacion_Desafio_Nivel1_" + (i + 1)).transform;
            root.SetParent(stageDynamicRoot, false);
            root.position = RoadWorldPoint(z, 0f, 0f);
            root.rotation = RoadRotation(z);

            Part(root, PrimitiveType.Cylinder, "Pilar Izq", new Vector3(-RoadWidth * 0.48f, 3.2f, 0f), new Vector3(0.55f, 3.2f, 0.55f), archColors[i]);
            Part(root, PrimitiveType.Cylinder, "Pilar Der", new Vector3(RoadWidth * 0.48f, 3.2f, 0f), new Vector3(0.55f, 3.2f, 0.55f), archColors[i]);
            Part(root, PrimitiveType.Cube, "Travesaño Principal", new Vector3(0f, 6.2f, 0f), new Vector3(RoadWidth + 1.4f, 0.85f, 0.65f), new Color(1f, 0.82f, 0.12f));

            // Si es la estación 3 ("El Puente de los Dos Ciclistas"), construir la estructura física del puente sobre el barranco
            if (i == 3)
            {
                Part(root, PrimitiveType.Cube, "Tablero Puente Madera", new Vector3(0f, 0.14f, 4f), new Vector3(RoadWidth * 0.94f, 0.22f, 14f), new Color(0.46f, 0.28f, 0.14f));
                Part(root, PrimitiveType.Cube, "Baranda Puente Izq", new Vector3(-RoadWidth * 0.46f, 1.1f, 4f), new Vector3(0.28f, 1.4f, 14f), new Color(0.62f, 0.40f, 0.20f));
                Part(root, PrimitiveType.Cube, "Baranda Puente Der", new Vector3(RoadWidth * 0.46f, 1.1f, 4f), new Vector3(0.28f, 1.4f, 14f), new Color(0.62f, 0.40f, 0.20f));
                Part(root, PrimitiveType.Cylinder, "Placa Contrapeso J1", new Vector3(-2.6f, 0.28f, -1.5f), new Vector3(2.2f, 0.12f, 2.2f), new Color(0.20f, 0.72f, 1f));
                Part(root, PrimitiveType.Cylinder, "Placa Contrapeso J2", new Vector3(2.6f, 0.28f, -1.5f), new Vector3(2.2f, 0.12f, 2.2f), new Color(1f, 0.42f, 0.30f));
            }

            SpawnLandmarkSpectators(root, archColors[i]);
            Part(root, PrimitiveType.Cube, "Franja Desafio", new Vector3(0f, 0.05f, 0f), new Vector3(RoadWidth * 0.92f, 0.06f, 1.5f), archColors[i]);

            stations.Add(new DrivingChallengeStation
            {
                stationType = i,
                name = names[i],
                description = descriptions[i],
                zPosition = z,
                triggered = false,
                root = root
            });
        }
    }

    void CreateSlalomGatesSector()
    {
        float startZ = currentStage.finishDistance * 0.06f;
        float endZ = currentStage.finishDistance * 0.26f;
        int gateIdx = 0;
        for (float z = startZ; z <= endZ; z += 18f)
        {
            float cx = (gateIdx % 2 == 0 ? -2.4f : 2.4f);
            var gRoot = new GameObject("Puerta_Slalom_" + (gateIdx + 1)).transform;
            gRoot.SetParent(stageDynamicRoot, false);
            gRoot.position = RoadWorldPoint(z, cx, 0f);
            gRoot.rotation = RoadRotation(z);

            Color flagCol = gateIdx % 2 == 0 ? new Color(0.18f, 0.75f, 1f) : new Color(1f, 0.48f, 0.16f);
            Part(gRoot, PrimitiveType.Cylinder, "Banderín Izq", new Vector3(-1.8f, 1.3f, 0f), new Vector3(0.14f, 1.3f, 0.14f), flagCol);
            Part(gRoot, PrimitiveType.Cylinder, "Banderín Der", new Vector3(1.8f, 1.3f, 0f), new Vector3(0.14f, 1.3f, 0.14f), flagCol);

            slalomGates.Add(new SlalomGateInstance
            {
                root = gRoot,
                z = z,
                centerX = cx,
                halfWidth = 2.1f,
                evaluatedP1 = false,
                evaluatedP2 = false
            });
            gateIdx++;
        }
    }

    void CreateShortcutBranchesSector()
    {
        float startZ = currentStage.finishDistance * 0.64f;
        float endZ = currentStage.finishDistance * 0.80f;

        for (float z = startZ; z <= endZ; z += 14f)
        {
            // Islas divisorias de la intersección/bifurcación de 3 caminos
            var islandL = GameObject.CreatePrimitive(PrimitiveType.Cube);
            islandL.name = "Isla Bifurcacion Izq";
            islandL.transform.SetParent(stageDynamicRoot, false);
            islandL.transform.position = RoadWorldPoint(z, -2.1f, 0.18f);
            islandL.transform.rotation = RoadRotation(z);
            islandL.transform.localScale = new Vector3(0.38f, 0.32f, 5.5f);
            Destroy(islandL.GetComponent<Collider>());
            islandL.GetComponent<Renderer>().sharedMaterial = new Material(RealisticEnvironmentGenerator.LitShader) { color = new Color(0.88f, 0.72f, 0.18f) };

            var islandR = GameObject.CreatePrimitive(PrimitiveType.Cube);
            islandR.name = "Isla Bifurcacion Der";
            islandR.transform.SetParent(stageDynamicRoot, false);
            islandR.transform.position = RoadWorldPoint(z, 2.1f, 0.18f);
            islandR.transform.rotation = RoadRotation(z);
            islandR.transform.localScale = new Vector3(0.38f, 0.32f, 5.5f);
            Destroy(islandR.GetComponent<Collider>());
            islandR.GetComponent<Renderer>().sharedMaterial = new Material(RealisticEnvironmentGenerator.LitShader) { color = new Color(0.88f, 0.72f, 0.18f) };

            // Carril Izquierdo: Ruta Segura (Monedas normales 5 pts)
            SpawnCollectible($"L1_S{selectedStageIndex}_Safe_{Mathf.RoundToInt(z)}", PointRewardType.Moneda, "Moneda Ruta Segura", RoadWorldPoint(z, -4.4f, 0.92f));

            // Carril Central: Ruta Rápida (Bandas de Aceleración Turbo)
            var boostPad = GameObject.CreatePrimitive(PrimitiveType.Cube);
            boostPad.name = "Zona de Aceleración Ruta Rápida";
            boostPad.transform.SetParent(stageDynamicRoot, false);
            boostPad.transform.position = RoadWorldPoint(z, 0f, 0.04f);
            boostPad.transform.rotation = RoadRotation(z);
            boostPad.transform.localScale = new Vector3(2.4f, 0.04f, 3.8f);
            Destroy(boostPad.GetComponent<Collider>());
            boostPad.GetComponent<Renderer>().sharedMaterial = new Material(RealisticEnvironmentGenerator.LitShader) { color = new Color(0.18f, 0.95f, 0.88f) };
            surfacePatches.Add(new SurfaceHazardPatch
            {
                root = boostPad.transform,
                x = 0f,
                z = z,
                radiusX = 1.4f,
                radiusZ = 2.0f,
                isIce = false,
                isBoostPad = true
            });

            // Carril Derecho: Ruta Difícil (Monedas Especiales 15 pts, Objetos Secretos 25 pts y Estrellas 40 pts)
            PointRewardType rType = ((int)(z / 14f) % 3 == 0) ? PointRewardType.ObjetoSecreto : PointRewardType.MonedaEspecial;
            string rLabel = rType == PointRewardType.ObjetoSecreto ? "Reliquia Secreta del Atajo" : "Moneda Especial de Atajo";
            SpawnCollectible($"L1_S{selectedStageIndex}_Hard_{Mathf.RoundToInt(z)}", rType, rLabel, RoadWorldPoint(z, 4.4f, 1.05f));
        }
    }

    void SpawnLandmarkSpectators(Transform landmarkRoot, Color accentColor)
    {
        GameObject npcPrefab = null;
#if UNITY_EDITOR
        npcPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(SilverioFbxPath);
#endif
        float[] sides = { -RoadWidth * 0.5f - 2.3f, RoadWidth * 0.5f + 1.5f };
        for (int s = 0; s < sides.Length; s++)
        {
            var spec = new GameObject("Personaje Extra Punto Control " + s).transform;
            spec.SetParent(landmarkRoot, false);
            spec.localPosition = new Vector3(sides[s], 0f, -1.2f);
            spec.localRotation = Quaternion.Euler(0f, s == 0 ? 115f : -115f, 0f);
            spec.localScale = Vector3.one;

            if (npcPrefab != null)
            {
                var model = Instantiate(npcPrefab, spec);
                model.name = "Modelo Aldeano Extra";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                RealisticEnvironmentGenerator.NormalizeCharacterHeight(model.transform, 3.65f);
                RealisticEnvironmentGenerator.UpgradeCharacterMaterialsRealistic(model.transform, accentColor);
            }
            else
            {
                spec.localScale = Vector3.one * 2.15f;
                Part(spec, PrimitiveType.Capsule, "Poncho", new Vector3(0, 0.95f, 0), new Vector3(0.85f, 1.05f, 0.55f), accentColor);
                Part(spec, PrimitiveType.Sphere, "Rostro", new Vector3(0, 2.15f, 0), Vector3.one * 0.50f, new Color(0.76f, 0.50f, 0.30f));
            }
        }
    }

    void SpawnRoadsideVillagers()
    {
        GameObject npcPrefab = null;
#if UNITY_EDITOR
        npcPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(SilverioFbxPath);
#endif
        Color[] ponchoColors =
        {
            new Color(0.92f, 0.24f, 0.18f),
            new Color(0.18f, 0.62f, 0.88f),
            new Color(0.95f, 0.68f, 0.14f),
            new Color(0.72f, 0.22f, 0.78f),
            new Color(0.22f, 0.78f, 0.42f)
        };

        int idx = 0;
        for (float z = 55f; z < currentStage.finishDistance - 35f; z += 75f)
        {
            if (IsNearLandmarkOrRamp(z, 12f)) continue;
            float side = (idx % 2 == 0) ? -1f : 1f;
            float x = side * (RoadWidth * 0.5f + 2.1f);

            var npc = new GameObject("Aldeano Espectador Ruta " + (idx + 1)).transform;
            npc.SetParent(stageDynamicRoot, false);
            npc.position = RoadWorldPoint(z, x, 0f);
            npc.rotation = RoadRotation(z) * Quaternion.Euler(0f, side < 0f ? 105f : -105f, 0f);

            Color accent = ponchoColors[idx % ponchoColors.Length];
            if (npcPrefab != null)
            {
                var model = Instantiate(npcPrefab, npc);
                model.name = "Modelo Aldeano Ruta";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                RealisticEnvironmentGenerator.NormalizeCharacterHeight(model.transform, 3.60f);
                RealisticEnvironmentGenerator.UpgradeCharacterMaterialsRealistic(model.transform, accent);
            }
            else
            {
                npc.localScale = Vector3.one * 2.1f;
                Part(npc, PrimitiveType.Capsule, "Poncho", new Vector3(0, 0.95f, 0), new Vector3(0.85f, 1.05f, 0.55f), accent);
                Part(npc, PrimitiveType.Sphere, "Rostro", new Vector3(0, 2.15f, 0), Vector3.one * 0.50f, new Color(0.76f, 0.50f, 0.30f));
            }
            idx++;
        }
    }

    void CreateSurfaceHazardsAndMovingBarriers()
    {
        float patchStep = selectedStageIndex == 0 ? 64f : (selectedStageIndex == 1 ? 48f : 38f);
        int patchIdx = 0;
        for (float z = 42f; z < currentStage.finishDistance - 35f; z += patchStep)
        {
            if (IsNearLandmarkOrRamp(z, 11f)) continue;

            bool isIce = (selectedStageIndex >= 1) && (patchIdx % 2 == 1);
            float x = ((patchIdx % 3 == 0) ? -2.4f : ((patchIdx % 3 == 1) ? 2.4f : 0f));
            var patchObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            patchObj.name = isIce ? "Placa de Hielo Andino" : "Tramo de Tierra y Barro";
            patchObj.transform.SetParent(stageDynamicRoot, false);
            patchObj.transform.position = RoadWorldPoint(z, x, 0.03f);
            patchObj.transform.rotation = RoadRotation(z);
            patchObj.transform.localScale = new Vector3(3.2f, 0.025f, 4.4f);
            Destroy(patchObj.GetComponent<Collider>());

            var mat = new Material(RealisticEnvironmentGenerator.LitShader)
            {
                color = isIce ? new Color(0.62f, 0.92f, 1.0f) : new Color(0.28f, 0.19f, 0.11f)
            };
            patchObj.GetComponent<Renderer>().sharedMaterial = mat;

            surfacePatches.Add(new SurfaceHazardPatch
            {
                root = patchObj.transform,
                x = x,
                z = z,
                radiusX = 1.65f,
                radiusZ = 2.25f,
                isIce = isIce,
                isBoostPad = false
            });
            patchIdx++;
        }

        // Obstáculos móviles que cruzan el circuito
        float barrierStep = selectedStageIndex == 0 ? 110f : (selectedStageIndex == 1 ? 78f : 58f);
        int barIdx = 0;
        for (float z = 84f; z < currentStage.finishDistance - 40f; z += barrierStep)
        {
            if (IsNearLandmarkOrRamp(z, 14f)) continue;

            var barrierRoot = new GameObject("Obstáculo Móvil " + (barIdx + 1)).transform;
            barrierRoot.SetParent(stageDynamicRoot, false);
            barrierRoot.position = RoadWorldPoint(z, 0f, 0.56f);
            barrierRoot.rotation = RoadRotation(z);

            Part(barrierRoot, PrimitiveType.Cylinder, "Cuerpo Tronco", Vector3.zero,
                new Vector3(0.95f, 1.95f, 0.95f), new Color(0.42f, 0.25f, 0.13f), new Vector3(0f, 0f, 90f));
            Part(barrierRoot, PrimitiveType.Cylinder, "Banda Alerta Izq", new Vector3(-1.2f, 0f, 0f),
                new Vector3(0.98f, 0.22f, 0.98f), new Color(0.98f, 0.78f, 0.12f), new Vector3(0f, 0f, 90f));
            Part(barrierRoot, PrimitiveType.Cylinder, "Banda Alerta Der", new Vector3(1.2f, 0f, 0f),
                new Vector3(0.98f, 0.22f, 0.98f), new Color(0.98f, 0.78f, 0.12f), new Vector3(0f, 0f, 90f));

            movingBarriers.Add(new MovingBarrierInstance
            {
                root = barrierRoot,
                z = z,
                phase = barIdx * 1.3f,
                speed = 1.45f + selectedStageIndex * 0.55f,
                halfWidth = 2.0f
            });
            barIdx++;
        }
    }

    void CreateRampsAndJumpCoins()
    {
        float interval = selectedStageIndex == 0 ? 75f : (selectedStageIndex == 1 ? 65f : 55f);
        Color[] rampColors =
        {
            new Color(0.98f, 0.36f, 0.12f),
            new Color(0.14f, 0.78f, 0.96f),
            new Color(0.95f, 0.18f, 0.58f),
            new Color(0.24f, 0.88f, 0.34f)
        };

        int idx = 0;
        for (float z = 62f; z < currentStage.finishDistance - 45f; z += interval)
        {
            if (IsNearLandmarkOrRamp(z, 18f)) continue;

            float x = (idx % 3 == 0) ? 0f : ((idx % 2 == 0) ? -2.6f : 2.6f);
            Color rampCol = rampColors[idx % rampColors.Length];
            var rampRoot = new GameObject("Rampa Acrobática " + (idx + 1)).transform;
            rampRoot.SetParent(stageDynamicRoot, false);
            rampRoot.position = RoadWorldPoint(z, x, 0f);
            rampRoot.rotation = RoadRotation(z);

            Part(rampRoot, PrimitiveType.Cube, "Cuerpo Rampa", new Vector3(0f, 0.42f, 0f), new Vector3(3.2f, 0.25f, 5.2f), rampCol, new Vector3(-16f, 0f, 0f));
            Part(rampRoot, PrimitiveType.Cube, "Franja Rampa 1", new Vector3(0f, 0.52f, -0.6f), new Vector3(2.8f, 0.26f, 0.6f), new Color(1f, 0.92f, 0.15f), new Vector3(-16f, 0f, 0f));
            Part(rampRoot, PrimitiveType.Cube, "Soporte Trasero", new Vector3(0f, 0.55f, 2.1f), new Vector3(3.1f, 1.1f, 0.45f), new Color(0.25f, 0.25f, 0.28f));

            ramps.Add(new RampInstance
            {
                root = rampRoot,
                z = z,
                x = x,
                width = 3.3f,
                length = 5.4f,
                isGrandJumpMinigame = false
            });

            // Arco de 5 monedas + 1 estrella en la cúspide del salto
            for (int c = 0; c < 5; c++)
            {
                float t = c / 4f;
                float coinZ = z + 2.5f + c * 2.4f;
                float coinY = 1.6f + Mathf.Sin(t * Mathf.PI) * 2.3f;
                PointRewardType rt = (c == 2) ? PointRewardType.Estrella : PointRewardType.Moneda;
                string lbl = (c == 2) ? "Estrella Aérea de Rampa" : "Moneda de Rampa";
                SpawnCollectible($"L1_S{selectedStageIndex}_Ramp{idx}_C{c}", rt, lbl, RoadWorldPoint(coinZ, x, coinY));
            }

            idx++;
        }
    }

    void CreateRoadCoinLinesAndSpecialCollectibles()
    {
        int groupIdx = 0;
        for (float z = 26f; z < currentStage.finishDistance - 24f; z += 40f)
        {
            if (IsNearLandmarkOrRamp(z, 10f)) continue;
            float laneX = Mathf.Sin(z * 0.08f) * 3.4f;
            for (int i = 0; i < 4; i++)
            {
                bool isSpecial = (groupIdx % 4 == 0 && i == 3);
                PointRewardType rt = isSpecial ? PointRewardType.MonedaEspecial : PointRewardType.Moneda;
                string lbl = isSpecial ? "Moneda Especial de Pucarani" : "Moneda";
                float cz = z + i * 2.5f;
                SpawnCollectible($"L1_S{selectedStageIndex}_RoadG{groupIdx}_{i}", rt, lbl, RoadWorldPoint(cz, laneX, 0.92f));
            }

            // Objetos secretos ocultos en los bordes laterales del circuito
            if (groupIdx % 3 == 1)
            {
                float secretSide = (groupIdx % 2 == 0) ? -5.8f : 5.8f;
                SpawnCollectible($"L1_S{selectedStageIndex}_Secret_{groupIdx}", PointRewardType.ObjetoSecreto, "Objeto Secreto Lateral", RoadWorldPoint(z + 6f, secretSide, 1.05f));
            }
            groupIdx++;
        }
    }

    void SpawnCollectible(string uniqueId, PointRewardType rewardType, string label, Vector3 pos)
    {
        var coin = GameObject.CreatePrimitive(rewardType == PointRewardType.Estrella || rewardType == PointRewardType.ObjetoSecreto ? PrimitiveType.Sphere : PrimitiveType.Cylinder);
        coin.name = label;
        coin.transform.SetParent(stageDynamicRoot, false);
        coin.transform.position = pos;

        Color col = new Color(1.0f, 0.84f, 0.10f);
        if (rewardType == PointRewardType.MonedaEspecial)
        {
            col = new Color(1.0f, 0.48f, 0.12f);
            coin.transform.localScale = new Vector3(0.88f, 0.12f, 0.88f);
            coin.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
        else if (rewardType == PointRewardType.Estrella)
        {
            col = new Color(0.30f, 0.95f, 1.0f);
            coin.transform.localScale = Vector3.one * 0.78f;
        }
        else if (rewardType == PointRewardType.ObjetoSecreto)
        {
            col = new Color(0.88f, 0.30f, 1.0f);
            coin.transform.localScale = Vector3.one * 0.82f;
        }
        else
        {
            coin.transform.localScale = new Vector3(0.72f, 0.09f, 0.72f);
            coin.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        Destroy(coin.GetComponent<Collider>());

        var mat = new Material(RealisticEnvironmentGenerator.LitShader) { color = col };
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
        if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.82f);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.85f);
        coin.GetComponent<Renderer>().sharedMaterial = mat;

        coins.Add(new CoinInstance
        {
            uniqueId = uniqueId,
            rewardType = rewardType,
            label = label,
            transform = coin.transform,
            basePos = pos,
            phase = pos.z * 0.25f
        });
    }

    void CreateAndeanAnimals()
    {
        Color[] woolColors =
        {
            new Color(0.95f, 0.91f, 0.84f),
            new Color(0.76f, 0.54f, 0.34f),
            new Color(0.45f, 0.30f, 0.20f),
            new Color(0.88f, 0.74f, 0.58f)
        };
        Color[] aguayoColors =
        {
            new Color(0.96f, 0.16f, 0.48f),
            new Color(0.14f, 0.78f, 0.92f),
            new Color(0.98f, 0.62f, 0.10f),
            new Color(0.32f, 0.88f, 0.28f)
        };

        int animalIdx = 0;
        for (float z = 34f; z < currentStage.finishDistance - 20f; z += 36f)
        {
            bool crosses = (animalIdx % 3 == 1) && !IsNearLandmarkOrRamp(z, 12f);
            float side = (animalIdx % 2 == 0) ? -1f : 1f;
            float startX = crosses ? side * 5.2f : side * Random.Range(7.8f, 13.5f);

            var llama = BuildLlamaModel(
                stageDynamicRoot,
                RoadWorldPoint(z, startX, 0f),
                woolColors[animalIdx % woolColors.Length],
                aguayoColors[animalIdx % aguayoColors.Length],
                crosses);
            animals.Add(llama);
            animalIdx++;
        }

        for (float z = 90f; z < currentStage.finishDistance; z += 140f)
        {
            var condor = BuildCondorModel(stageDynamicRoot, RoadWorldPoint(z, 0f, 16f), z * 0.03f);
            animals.Add(condor);
        }
    }

    AnimalInstance BuildLlamaModel(Transform parent, Vector3 pos, Color woolColor, Color aguayoColor, bool crossesRoad)
    {
        var root = new GameObject(crossesRoad ? "Llama Cruzando" : "Alpaca Andina").transform;
        root.SetParent(parent, false);
        root.position = pos;
        root.localScale = Vector3.one * 1.88f;
        root.localRotation = Quaternion.Euler(0f, pos.x < GetRoadCenterOffset(pos.z) ? 90f : -90f, 0f);

        Part(root, PrimitiveType.Capsule, "Torso", new Vector3(0f, 1.05f, 0f), new Vector3(0.62f, 0.85f, 0.62f), woolColor, new Vector3(90f, 0f, 0f));
        Part(root, PrimitiveType.Cube, "Manta Aguayo", new Vector3(0f, 1.18f, 0f), new Vector3(0.68f, 0.35f, 0.82f), aguayoColor);
        Part(root, PrimitiveType.Capsule, "Cuello", new Vector3(0f, 1.68f, 0.56f), new Vector3(0.28f, 0.58f, 0.28f), woolColor, new Vector3(14f, 0f, 0f));
        Part(root, PrimitiveType.Sphere, "Cabeza", new Vector3(0f, 2.22f, 0.72f), new Vector3(0.34f, 0.30f, 0.48f), woolColor);

        var legs = new Transform[4];
        Vector3[] legPositions =
        {
            new Vector3(-0.20f, 0.48f, 0.46f),
            new Vector3(0.20f, 0.48f, 0.46f),
            new Vector3(-0.20f, 0.48f, -0.46f),
            new Vector3(0.20f, 0.48f, -0.46f)
        };
        for (int i = 0; i < 4; i++)
        {
            legs[i] = Part(root, PrimitiveType.Cylinder, "Pata " + i, legPositions[i], new Vector3(0.12f, 0.48f, 0.12f), woolColor * 0.9f);
        }

        return new AnimalInstance
        {
            root = root,
            legs = legs,
            isCondor = false,
            crossesRoad = crossesRoad,
            startPos = pos,
            walkSpeed = crossesRoad ? 1.65f : 0.75f,
            phase = pos.z * 0.17f
        };
    }

    AnimalInstance BuildCondorModel(Transform parent, Vector3 pos, float phase)
    {
        var root = new GameObject("Cóndor Andino").transform;
        root.SetParent(parent, false);
        root.position = pos;
        root.localScale = Vector3.one * 2.05f;

        Color darkFeather = new Color(0.14f, 0.14f, 0.17f);
        Part(root, PrimitiveType.Capsule, "Cuerpo", Vector3.zero, new Vector3(0.45f, 0.85f, 0.42f), darkFeather, new Vector3(90f, 0f, 0f));
        Part(root, PrimitiveType.Cylinder, "Collar Blanco", new Vector3(0f, 0.05f, 0.55f), new Vector3(0.36f, 0.12f, 0.36f), Color.white, new Vector3(90f, 0f, 0f));
        Part(root, PrimitiveType.Sphere, "Cabeza", new Vector3(0f, 0.08f, 0.78f), new Vector3(0.26f, 0.24f, 0.32f), new Color(0.78f, 0.28f, 0.28f));

        var leftWing = Part(root, PrimitiveType.Cube, "Ala Izquierda", new Vector3(-1.45f, 0.05f, 0f), new Vector3(2.6f, 0.08f, 0.72f), darkFeather);
        var rightWing = Part(root, PrimitiveType.Cube, "Ala Derecha", new Vector3(1.45f, 0.05f, 0f), new Vector3(2.6f, 0.08f, 0.72f), darkFeather);

        return new AnimalInstance
        {
            root = root,
            leftWing = leftWing,
            rightWing = rightWing,
            isCondor = true,
            startPos = pos,
            walkSpeed = 1.2f,
            phase = phase
        };
    }

    void UpgradeEnvironmentToRealistic3D()
    {
        if (realisticLandscapeRoot != null) return;
        realisticLandscapeRoot = new GameObject("Paisaje_Realista_Nivel1").transform;

        // Ocultar los tramos rectos antiguos de la escena base para que el circuito sea 100% curvo y con pendientes
        foreach (var r in FindObjectsByType<MeshRenderer>())
        {
            string n = r.gameObject.name;
            if (n.Contains("Cerro del Altiplano") || n.Contains("Suelo del Altiplano") || n.Contains("Terreno del Altiplano") ||
                n.Contains("Carretera") || n.Contains("Ruta") || n.Contains("Borde de carretera") ||
                n.Contains("Línea central") || n.Contains("Bordillo") || n.Contains("Tramo"))
            {
                r.gameObject.SetActive(false);
            }
        }

        RealisticEnvironmentGenerator.CreateValleyTerrainMesh(
            realisticLandscapeRoot, "Valle y Cordillera Nivel 1",
            new Vector3(0f, -0.45f, 620f),
            340f, 1450f, 96, 180, 14.5f, 88f);

        // Construir la Carretera Curva 3D con pendientes, curvas en S, peraltes, bordillos y señalética de curvas
        var asphaltMat = RealisticEnvironmentGenerator.GetAsphaltMaterial(new Vector2(2f, 4f));
        var stripeMat = new Material(RealisticEnvironmentGenerator.LitShader) { color = new Color(1.0f, 0.86f, 0.16f) };
        var curbRedMat = new Material(RealisticEnvironmentGenerator.LitShader) { color = new Color(0.88f, 0.18f, 0.15f) };
        var curbWhiteMat = new Material(RealisticEnvironmentGenerator.LitShader) { color = new Color(0.95f, 0.95f, 0.95f) };
        var signYellowMat = new Material(RealisticEnvironmentGenerator.LitShader) { color = new Color(1.0f, 0.82f, 0.08f) };
        var signBlackMat = new Material(RealisticEnvironmentGenerator.LitShader) { color = new Color(0.10f, 0.10f, 0.12f) };

        const float segStep = 10f;
        int segIdx = 0;
        for (float z = -15f; z <= 1260f; z += segStep)
        {
            Vector3 p0 = RoadWorldPoint(z, 0f, -0.10f);
            Vector3 p1 = RoadWorldPoint(z + segStep, 0f, -0.10f);
            Vector3 mid = (p0 + p1) * 0.5f;
            Vector3 dir = p1 - p0;
            float segLen = dir.magnitude + 0.85f;
            Quaternion rot = dir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dir.normalized, Vector3.up) : Quaternion.identity;

            var seg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            seg.name = "Tramo_Curvo_Pucarani_" + segIdx;
            seg.transform.SetParent(realisticLandscapeRoot, false);
            seg.transform.position = mid;
            seg.transform.rotation = rot;
            seg.transform.localScale = new Vector3(RoadWidth, 0.26f, segLen);
            seg.GetComponent<Renderer>().sharedMaterial = asphaltMat;

            // Bordillos deportivos rojo/blanco a ambos lados de la curva
            Material curbMat = (segIdx % 2 == 0) ? curbRedMat : curbWhiteMat;
            for (int side = -1; side <= 1; side += 2)
            {
                var curb = GameObject.CreatePrimitive(PrimitiveType.Cube);
                curb.name = "Bordillo_Curvo";
                curb.transform.SetParent(seg.transform, false);
                curb.transform.localPosition = new Vector3(side * 0.52f, 0.55f, 0f);
                curb.transform.localScale = new Vector3(0.055f, 0.95f, 1.0f);
                Destroy(curb.GetComponent<Collider>());
                curb.GetComponent<Renderer>().sharedMaterial = curbMat;
            }

            if (segIdx % 2 == 0)
            {
                var stripe = GameObject.CreatePrimitive(PrimitiveType.Cube);
                stripe.name = "Linea_Central_Curva";
                stripe.transform.SetParent(seg.transform, false);
                stripe.transform.localPosition = new Vector3(0f, 0.58f, 0f);
                stripe.transform.localScale = new Vector3(0.016f, 0.2f, 0.55f);
                Destroy(stripe.GetComponent<Collider>());
                stripe.GetComponent<Renderer>().sharedMaterial = stripeMat;
            }

            // Carteles Chevron amarillos/negros en las curvas pronunciadas
            float curv = GetRoadCurvature(z);
            if (Mathf.Abs(curv) > 0.32f && segIdx % 3 == 0)
            {
                float outsideSide = curv > 0f ? -1f : 1f;
                var chevron = new GameObject("Cartel_Curva_Pucarani").transform;
                chevron.SetParent(realisticLandscapeRoot, false);
                chevron.position = RoadWorldPoint(z, outsideSide * (RoadWidth * 0.5f + 1.8f), 0f);
                chevron.rotation = rot * Quaternion.Euler(0f, outsideSide * -22f, 0f);

                var post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                post.transform.SetParent(chevron, false);
                post.transform.localPosition = new Vector3(0f, 1.2f, 0f);
                post.transform.localScale = new Vector3(0.14f, 1.2f, 0.14f);
                Destroy(post.GetComponent<Collider>());
                post.GetComponent<Renderer>().sharedMaterial = signBlackMat;

                var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
                board.transform.SetParent(chevron, false);
                board.transform.localPosition = new Vector3(0f, 2.25f, 0f);
                board.transform.localScale = new Vector3(1.6f, 0.95f, 0.12f);
                Destroy(board.GetComponent<Collider>());
                board.GetComponent<Renderer>().sharedMaterial = signYellowMat;
            }

            segIdx++;
        }

        // Casas coloniales de Pucarani bordeando las curvas del pueblo
        Color[] wallColors =
        {
            new Color(0.92f, 0.76f, 0.54f),
            new Color(0.88f, 0.64f, 0.44f),
            new Color(0.94f, 0.84f, 0.68f),
            new Color(0.84f, 0.52f, 0.38f)
        };
        Color roofTerracotta = new Color(0.76f, 0.24f, 0.14f);
        int houseIdx = 0;
        for (float z = 30f; z < 1220f; z += 68f)
        {
            float side = (houseIdx % 2 == 0) ? -1f : 1f;
            var house = new GameObject("Casa_Pucarani_Curva_" + (houseIdx + 1)).transform;
            house.SetParent(realisticLandscapeRoot, false);
            house.position = RoadWorldPoint(z, side * (RoadWidth * 0.5f + 8.5f), 0f);
            house.rotation = RoadRotation(z) * Quaternion.Euler(0f, side < 0f ? 90f : -90f, 0f);

            Part(house, PrimitiveType.Cube, "Muro Adobe", new Vector3(0f, 2.3f, 0f), new Vector3(8.4f, 4.6f, 6.8f), wallColors[houseIdx % wallColors.Length]);
            Part(house, PrimitiveType.Cube, "Techo Teja", new Vector3(0f, 4.9f, 0f), new Vector3(9.2f, 0.8f, 7.6f), roofTerracotta);
            houseIdx++;
        }

        Color[] flowerColors =
        {
            new Color(0.98f, 0.22f, 0.45f),
            new Color(1.0f, 0.82f, 0.12f),
            new Color(0.68f, 0.28f, 0.96f)
        };

        for (float z = 25f; z < 1240f; z += 38f)
        {
            float side = ((int)(z / 38f) % 2 == 0) ? -1f : 1f;
            RealisticEnvironmentGenerator.CreateAndeanTree(
                realisticLandscapeRoot,
                RoadWorldPoint(z, side * Random.Range(10.5f, 16.5f), 0f),
                Random.Range(0.95f, 1.35f));
            RealisticEnvironmentGenerator.CreateRealisticBoulder(
                realisticLandscapeRoot, "Peñasco lateral",
                RoadWorldPoint(z + 16f, -side * Random.Range(9.8f, 15.2f), 0.35f),
                new Vector3(2.6f, 1.6f, 2.2f), new Color(0.56f, 0.46f, 0.36f), false);

            Color fCol = flowerColors[(int)(z / 38f) % flowerColors.Length];
            Part(realisticLandscapeRoot, PrimitiveType.Sphere, "Kantutas Andinas",
                RoadWorldPoint(z + 9f, side * 8.6f, 0.42f), new Vector3(1.3f, 0.75f, 1.3f), fCol);
        }
    }

    void SetupRealisticSilverio()
    {
        if (silverio == null) return;
        silverio.localScale = Vector3.one;
        GameObject silverioPrefab = null;
#if UNITY_EDITOR
        silverioPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(SilverioFbxPath);
#endif
        if (silverioPrefab != null)
        {
            var existingModel = silverio.Find("Modelo Silverio");
            if (existingModel == null)
            {
                foreach (Transform child in silverio)
                    child.gameObject.SetActive(false);

                var model = Instantiate(silverioPrefab, silverio);
                model.name = "Modelo Silverio";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                existingModel = model.transform;
            }
            RealisticEnvironmentGenerator.NormalizeCharacterHeight(existingModel, 3.85f);
            RealisticEnvironmentGenerator.UpgradeCharacterMaterialsRealistic(existingModel, new Color(0.88f, 0.22f, 0.16f));
        }
        else
        {
            silverio.localScale = Vector3.one * 2.25f;
        }
    }

    void BuildRuntimeLevel(out Transform mainBike)
    {
        var root = new GameObject("NIVEL 1 - POLVO EN LA PLAZA").transform;
        mainBike = BuildCyclist(root, "Bicicleta del jugador", new Color(0.12f, 0.52f, 0.96f), new Color(1.0f, 0.72f, 0.12f));
        silverio = BuildSilverio(root);
        BuildFinish(root);
    }

    Transform BuildCyclist(Transform parent, string objectName, Color shirt, Color frameColor)
    {
        var root = new GameObject(objectName).transform;
        root.SetParent(parent, false);
        root.position = new Vector3(0, 0.48f, 0);
        Part(root, PrimitiveType.Cylinder, "Rueda trasera", new Vector3(0, 0, -0.95f), new Vector3(0.92f, 0.07f, 0.92f), new Color(0.12f, 0.12f, 0.12f), new Vector3(0, 0, 90));
        Part(root, PrimitiveType.Cylinder, "Rueda delantera", new Vector3(0, 0, 0.95f), new Vector3(0.92f, 0.07f, 0.92f), new Color(0.12f, 0.12f, 0.12f), new Vector3(0, 0, 90));
        Part(root, PrimitiveType.Cube, "Cuadro", new Vector3(0, 0.48f, 0), new Vector3(0.1f, 0.1f, 1.6f), frameColor);
        Part(root, PrimitiveType.Cube, "Manubrio", new Vector3(0, 0.92f, 0.78f), new Vector3(0.72f, 0.07f, 0.08f), new Color(0.85f, 0.85f, 0.85f));
        Part(root, PrimitiveType.Capsule, "Ciclista - personaje provisional", new Vector3(0, 1.18f, 0), new Vector3(0.45f, 0.64f, 0.42f), shirt, new Vector3(15, 0, 0));
        return root;
    }

    Transform BuildSilverio(Transform parent)
    {
        var root = new GameObject("Silverio - rival").transform;
        root.SetParent(parent, false);
        root.position = new Vector3(0f, 0f, 36f);
        Part(root, PrimitiveType.Capsule, "Poncho de Silverio", new Vector3(0, 0.95f, 0), new Vector3(0.9f, 1.05f, 0.55f), new Color(0.85f, 0.16f, 0.12f));
        Part(root, PrimitiveType.Sphere, "Rostro de Silverio", new Vector3(0, 2.2f, 0), Vector3.one * 0.52f, new Color(0.78f, 0.52f, 0.32f));
        return root;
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

    void BuildFinish(Transform parent)
    {
        var line = GameObject.CreatePrimitive(PrimitiveType.Cube);
        line.name = "Meta del nivel";
        line.transform.SetParent(parent, false);
        line.transform.position = new Vector3(0, 0.07f, 680f);
        line.transform.localScale = new Vector3(RoadWidth, 0.16f, 1.4f);
        line.GetComponent<Renderer>().sharedMaterial = new Material(RealisticEnvironmentGenerator.LitShader) { color = new Color(1.0f, 0.82f, 0.08f) };
        Destroy(line.GetComponent<Collider>());
        finishLine = line.transform;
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

        if (waitingToStart)
        {
            if (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)
                waitingToStart = false;
            return;
        }

        if (minigameActive)
        {
            UpdateActiveMinigame(keyboard, Time.deltaTime);
            return;
        }

        if (keyboard.escapeKey.wasPressedThisFrame && !finished && !gameOver)
        {
            paused = !paused;
            Time.timeScale = paused ? 0 : 1;
        }
        if (paused) return;

        if (finished || gameOver)
        {
            if (keyboard.rKey.wasPressedThisFrame) ApplyStage(selectedStageIndex, showReadyScreen: false);
            if (finished && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame))
                AdvanceToNextLevel();
            return;
        }

        float dt = Time.deltaTime;
        levelElapsedSeconds += dt;
        messageTimer = Mathf.Max(0f, messageTimer - dt);

        windGustTimer -= dt;
        if (windGustTimer <= -3.5f)
        {
            windGustTimer = Random.Range(3.2f, 5.2f);
            windGustDirection = Random.value < 0.5f ? -1f : 1f;
        }

        float leadDistance = 0f;

        // Actualizar ambos competidores (si es 1 jugador, Silverio J2 es conducido por IA competitiva)
        for (int i = 0; i < 2; i++)
        {
            var p = players[i];
            if (p.eliminated || p.finished) continue;

            if (i == 1 && !isTwoPlayerMode)
                UpdateAIRivalCyclist(p, dt);
            else
                UpdateCyclistControlsAndPhysics(p, keyboard, dt);

            if (p.distance > leadDistance) leadDistance = p.distance;
        }

        if (silverio != null)
        {
            float silverioZ = Mathf.Min(currentStage.finishDistance - 4f, leadDistance + 35f);
            float silverioLocalX = Mathf.Sin(Time.time * 1.65f) * 4.2f;
            silverio.position = RoadWorldPoint(silverioZ, silverioLocalX, 0f);
            silverio.rotation = RoadRotation(silverioZ);
        }

        EvaluateSlalomGatesRealtime();
        ThrowFromSilverio(dt, leadDistance);
        UpdateRampsAndCoins(dt, 2);
        UpdateAnimals(dt, 2);
        UpdateChallengeStations(leadDistance);
        UpdateHazards(dt, 2);
        UpdateLifePickups(2);
        CheckStageCompletion();
    }

    void UpdateAIRivalCyclist(CyclistState ai, float dt)
    {
        ai.hitCooldown = Mathf.Max(0f, ai.hitCooldown - dt);
        ai.boostTimer = Mathf.Max(0f, ai.boostTimer - dt);
        ai.mudSlowTimer = Mathf.Max(0f, ai.mudSlowTimer - dt);

        float targetLane = Mathf.Sin(ai.distance * 0.045f + 1.2f) * 3.1f;
        float steer = Mathf.Clamp((targetLane - ai.lane) * 1.6f, -1f, 1f);
        float targetSpd = currentStage.baseSpeed + 12f + Mathf.Sin(Time.time * 0.9f) * 6f;
        if (ai.mudSlowTimer > 0f) targetSpd *= 0.65f;

        ai.speed = Mathf.MoveTowards(ai.speed, targetSpd, 18f * dt);
        ai.lane = Mathf.Clamp(ai.lane + steer * 6.5f * dt, -RoadWidth * 0.44f, RoadWidth * 0.44f);
        ai.distance += ai.speed / 3.6f * dt;

        if (ai.jumpY > 0f || ai.jumpVelocity > 0f)
        {
            ai.jumpY += ai.jumpVelocity * dt;
            ai.jumpVelocity -= 24f * dt;
            if (ai.jumpY <= 0f) { ai.jumpY = 0f; ai.jumpVelocity = 0f; }
        }

        if (ai.bike != null)
        {
            ai.bike.position = RoadWorldPoint(ai.distance, ai.lane, 0.48f + ai.jumpY);
            ai.bike.rotation = RoadRotation(ai.distance) * Quaternion.Euler(0f, steer * 6f, -steer * 7f);
        }
    }

    void UpdateCyclistControlsAndPhysics(CyclistState p, Keyboard keyboard, float dt)
    {
        p.hitCooldown = Mathf.Max(0f, p.hitCooldown - dt);
        p.boostTimer = Mathf.Max(0f, p.boostTimer - dt);
        p.shieldTimer = Mathf.Max(0f, p.shieldTimer - dt);
        p.mudSlowTimer = Mathf.Max(0f, p.mudSlowTimer - dt);
        p.iceSlideTimer = Mathf.Max(0f, p.iceSlideTimer - dt);

        if (p.shieldVisual != null)
        {
            bool hasShield = p.shieldTimer > 0f;
            if (p.shieldVisual.gameObject.activeSelf != hasShield)
                p.shieldVisual.gameObject.SetActive(hasShield);
            if (hasShield)
                p.shieldVisual.Rotate(0f, 140f * dt, 0f, Space.Self);
        }

        float steer = 0f;
        bool accel = false;
        bool brake = false;

        if (!isTwoPlayerMode)
        {
            steer = (keyboard.leftArrowKey.isPressed || keyboard.aKey.isPressed ? -1f : 0f) +
                    (keyboard.rightArrowKey.isPressed || keyboard.dKey.isPressed ? 1f : 0f);
            accel = keyboard.upArrowKey.isPressed || keyboard.wKey.isPressed;
            brake = keyboard.downArrowKey.isPressed || keyboard.sKey.isPressed;
        }
        else if (p.playerIndex == 0)
        {
            steer = (keyboard.aKey.isPressed ? -1f : 0f) + (keyboard.dKey.isPressed ? 1f : 0f);
            accel = keyboard.wKey.isPressed;
            brake = keyboard.sKey.isPressed;
        }
        else
        {
            steer = (keyboard.leftArrowKey.isPressed ? -1f : 0f) + (keyboard.rightArrowKey.isPressed ? 1f : 0f);
            accel = keyboard.upArrowKey.isPressed;
            brake = keyboard.downArrowKey.isPressed;
        }

        float topSpeed = currentStage.maxSpeed + (p.boostTimer > 0f ? 18f : 0f);
        if (p.mudSlowTimer > 0f)
            topSpeed *= 0.58f;

        if (accel)
            p.speed = Mathf.Min(topSpeed, p.speed + 23f * dt);
        else if (brake)
            p.speed = Mathf.Max(15f, p.speed - 30f * dt);
        else if (p.speed > topSpeed)
            p.speed = Mathf.MoveTowards(p.speed, topSpeed, 22f * dt);

        float steerFactor = p.mudSlowTimer > 0f ? 5.6f : 9.4f;
        float gustDrift = (windGustTimer > 0f ? windGustDirection * currentStage.windStrength * 1.1f : Mathf.Sin(Time.time * 1.4f + p.playerIndex) * currentStage.windStrength * 0.55f) * dt;
        float iceDrift = p.iceSlideTimer > 0f ? p.iceSlideDir * 4.2f * dt : 0f;
        // Fuerza centrífuga al tomar las curvas para que el jugador deba trazar activamente cada curva y curva en S
        float roadCurvature = GetRoadCurvature(p.distance);
        float centrifugalDrift = -roadCurvature * (p.speed * 0.038f) * dt;
        p.lane = Mathf.Clamp(p.lane + steer * steerFactor * dt + gustDrift + iceDrift + centrifugalDrift, -RoadWidth * 0.45f, RoadWidth * 0.45f);
        p.distance += p.speed / 3.6f * dt;

        // Registrar precisión en sector de curvas cuando mantiene el control cerca del centro/ápice
        if (Mathf.Abs(p.lane) < 2.6f)
        {
            p.curveTime += dt;
        }

        // Física de salto y aterrizaje
        if (p.jumpY > 0f || p.jumpVelocity > 0f)
        {
            p.jumpY += p.jumpVelocity * dt;
            p.jumpVelocity -= 24f * dt;
            p.trickFlipAngle += 360f * dt;
            if (p.jumpY <= 0f)
            {
                p.jumpY = 0f;
                p.jumpVelocity = 0f;
                p.trickFlipAngle = 0f;
                // Evaluar precisión de aterrizaje
                p.lastLandingPrecision = Mathf.Clamp01(1f - Mathf.Abs(steer) * 0.35f);
            }
        }

        p.bike.position = RoadWorldPoint(p.distance, p.lane, 0.48f + p.jumpY);
        float pitch = p.jumpY > 0.05f ? -Mathf.Clamp(p.jumpVelocity * 2.2f, -25f, 25f) : 0f;
        float iceYaw = p.iceSlideTimer > 0f ? Mathf.Sin(Time.time * 18f) * 12f : 0f;
        float curveBankRoll = -steer * 8.5f - Mathf.Clamp(roadCurvature * 4.2f, -10f, 10f);
        p.bike.rotation = RoadRotation(p.distance) * Quaternion.Euler(
            pitch,
            steer * 7.5f + iceYaw + (p.jumpY > 0.25f ? Mathf.Sin(p.trickFlipAngle * Mathf.Deg2Rad) * 18f : 0f),
            curveBankRoll);

        float spin = p.speed * 28f * dt;
        if (p.rearWheel != null) p.rearWheel.Rotate(Vector3.up, spin, Space.Self);
        if (p.frontWheel != null) p.frontWheel.Rotate(Vector3.up, spin, Space.Self);

        if (p.playerIndex == 0 && AndeanAudioSystem.Instance != null)
        {
            AndeanAudioSystem.Instance.UpdateBikeAcoustics(
                p.speed / currentStage.maxSpeed,
                accel,
                brake,
                p.jumpY > 0.15f,
                dt);
        }

        if (p.clipPlayable.IsValid() && sharedFlyingClip != null && sharedFlyingClip.length > 0.05f)
        {
            double animTime = p.clipPlayable.GetTime();
            if (animTime >= sharedFlyingClip.length)
                p.clipPlayable.SetTime(animTime % sharedFlyingClip.length);
            p.clipPlayable.SetSpeed(Mathf.Lerp(0.65f, 1.55f, p.speed / currentStage.maxSpeed));
        }

        if (p.cam != null && p.cam.gameObject.activeInHierarchy)
        {
            float camZ = p.distance - 9.2f;
            Vector3 targetCamPos = RoadWorldPoint(camZ, p.lane * 0.85f, 5.0f + p.jumpY * 0.45f);
            Vector3 lookTarget = RoadWorldPoint(p.distance + 10.5f, p.lane * 0.7f, 1.35f + p.jumpY * 0.6f);
            p.cam.transform.position = Vector3.Lerp(p.cam.transform.position, targetCamPos, 7.2f * dt);
            p.cam.transform.LookAt(lookTarget);
        }
    }

    void EvaluateSlalomGatesRealtime()
    {
        for (int g = 0; g < slalomGates.Count; g++)
        {
            var gate = slalomGates[g];
            for (int pIdx = 0; pIdx < 2; pIdx++)
            {
                var p = players[pIdx];
                bool alreadyEval = (pIdx == 0) ? gate.evaluatedP1 : gate.evaluatedP2;
                if (!alreadyEval && p.distance >= gate.z)
                {
                    if (pIdx == 0) gate.evaluatedP1 = true;
                    else gate.evaluatedP2 = true;

                    if (Mathf.Abs(p.lane - gate.centerX) <= gate.halfWidth)
                    {
                        p.slalomGatesPassed++;
                        int pts = PersistentGameManager.Instance.AwardPoints(
                            pIdx, PointRewardType.Precision, 0, "Puerta de Slalom Superada", p.bike.position, true, 10);
                        p.score = PersistentGameManager.Instance.GetPlayer(pIdx).levelScores[0];
                    }
                    else
                    {
                        p.slalomErrors++;
                    }
                }
            }
        }
    }

    void UpdateRampsAndCoins(float dt, int activeCount)
    {
        for (int r = 0; r < ramps.Count; r++)
        {
            var ramp = ramps[r];
            for (int i = 0; i < activeCount; i++)
            {
                var p = players[i];
                if (p.eliminated || p.finished || p.jumpY > 0.35f) continue;

                if (Mathf.Abs(p.distance - ramp.z) < ramp.length * 0.45f &&
                    Mathf.Abs(p.lane - ramp.x) < ramp.width * 0.52f)
                {
                    p.jumpVelocity = 12.2f;
                    p.jumpY = 0.42f;
                    p.boostTimer = 2.6f;
                    p.speed = Mathf.Min(currentStage.maxSpeed + 18f, p.speed + 16f);
                    p.lastJumpDistance = p.speed * 0.42f;
                    p.lastJumpBalanceScore = 92f;

                    PersistentGameManager.Instance.AwardPoints(
                        i, PointRewardType.BonificacionHabilidad, 0, "Salto en Rampa Acrobática", p.bike.position, true);
                    p.score = PersistentGameManager.Instance.GetPlayer(i).levelScores[0];

                    AndeanAudioSystem.Instance?.PlayJumpSound();
                    message = $"¡{p.competitorName} saltó la rampa! ({p.lastJumpDistance:0.0}m) +Habilidad y TURBO";
                    messageTimer = 2.4f;
                }
            }
        }

        // Recolección atómica de monedas y objetos especiales con animación y partículas
        for (int c = coins.Count - 1; c >= 0; c--)
        {
            var coin = coins[c];
            if (coin.transform == null) { coins.RemoveAt(c); continue; }

            coin.transform.Rotate(0f, 165f * dt, 0f, Space.World);
            float bob = Mathf.Sin(Time.time * 3.5f + coin.phase) * 0.12f;
            coin.transform.position = coin.basePos + new Vector3(0f, bob, 0f);

            // Determinar qué jugador está más cerca si ambos llegan al mismo tiempo
            int collectorIdx = -1;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < activeCount; i++)
            {
                var p = players[i];
                if (p.eliminated || p.finished || p.bike == null) continue;

                float dz = Mathf.Abs(coin.transform.position.z - p.distance);
                float dx = Mathf.Abs(coin.transform.position.x - p.bike.position.x);
                float dy = Mathf.Abs(coin.transform.position.y - (p.bike.position.y + 0.42f));

                if (dz < 1.75f && dx < 1.55f && dy < 1.95f)
                {
                    float dSq = dz * dz + dx * dx + dy * dy;
                    if (dSq < bestDistSq)
                    {
                        bestDistSq = dSq;
                        collectorIdx = i;
                    }
                }
            }

            if (collectorIdx >= 0)
            {
                var collector = players[collectorIdx];
                collector.coins++;

                PersistentGameManager.Instance.TryClaimUniqueCollectible(
                    coin.uniqueId, collectorIdx, coin.rewardType, coin.label, coin.transform.position);
                collector.score = PersistentGameManager.Instance.GetPlayer(collectorIdx).levelScores[0];

                if (collector.coins % 15 == 0 && collector.lives < MaximumLives)
                {
                    collector.lives++;
                    AndeanAudioSystem.Instance?.PlaySuccessSound();
                    message = $"¡15 Coleccionables! {collector.competitorName} gana +1 VIDA EXTRA ♥";
                    messageTimer = 2.5f;
                }

                Destroy(coin.transform.gameObject);
                coins.RemoveAt(c);
            }
        }
    }

    void UpdateAnimals(float dt, int activeCount)
    {
        for (int a = 0; a < animals.Count; a++)
        {
            var animal = animals[a];
            if (animal.root == null) continue;

            if (animal.isCondor)
            {
                float angle = Time.time * 0.65f + animal.phase;
                animal.root.position = animal.startPos + new Vector3(Mathf.Cos(angle) * 18f, Mathf.Sin(angle * 2f) * 1.5f, Mathf.Sin(angle) * 14f);
                Vector3 tangent = new Vector3(-Mathf.Sin(angle), 0f, Mathf.Cos(angle)).normalized;
                if (tangent.sqrMagnitude > 0.01f)
                    animal.root.rotation = Quaternion.LookRotation(tangent);

                float flap = Mathf.Sin(Time.time * 4.5f + animal.phase) * 22f;
                if (animal.leftWing != null) animal.leftWing.localRotation = Quaternion.Euler(0f, 0f, flap);
                if (animal.rightWing != null) animal.rightWing.localRotation = Quaternion.Euler(0f, 0f, -flap);
                continue;
            }

            float legSwing = Mathf.Sin(Time.time * 6f + animal.phase) * 24f;
            if (animal.legs != null && animal.legs.Length == 4)
            {
                animal.legs[0].localRotation = Quaternion.Euler(legSwing, 0f, 0f);
                animal.legs[1].localRotation = Quaternion.Euler(-legSwing, 0f, 0f);
                animal.legs[2].localRotation = Quaternion.Euler(-legSwing, 0f, 0f);
                animal.legs[3].localRotation = Quaternion.Euler(legSwing, 0f, 0f);
            }

            if (animal.crossesRoad)
            {
                float crossX = Mathf.Sin(Time.time * 0.85f + animal.phase) * (RoadWidth * 0.38f);
                float dir = Mathf.Cos(Time.time * 0.85f + animal.phase);
                animal.root.position = RoadWorldPoint(animal.startPos.z, crossX, 0f);
                animal.root.rotation = RoadRotation(animal.startPos.z) * Quaternion.Euler(0f, dir >= 0f ? 90f : -90f, 0f);

                for (int i = 0; i < activeCount; i++)
                {
                    var p = players[i];
                    if (p.eliminated || p.finished || p.jumpY > 1.15f) continue;
                    if (Mathf.Abs(p.distance - animal.startPos.z) < 1.25f &&
                        Mathf.Abs(p.lane - crossX) < 1.15f)
                    {
                        HitPlayer(p, "¡Cuidado con las llamas en la ruta! Salta o esquívalas.");
                    }
                }
            }
            else
            {
                float grazeZ = animal.startPos.z + Mathf.Sin(Time.time * 0.6f + animal.phase) * 2.5f;
                float localSideOffset = animal.startPos.x - GetRoadCenterOffset(animal.startPos.z);
                animal.root.position = RoadWorldPoint(grazeZ, localSideOffset, 0f);
            }
        }
    }

    void UpdateChallengeStations(float leadDistance)
    {
        for (int i = 0; i < stations.Count; i++)
        {
            var st = stations[i];
            if (!st.triggered && leadDistance >= st.zPosition)
            {
                st.triggered = true;
                StartDrivingChallenge(st);
                break;
            }
        }
    }

    public void TriggerManualChallengeStation(int stationType)
    {
        if (minigameActive || waitingToStart || paused || finished || gameOver) return;
        stationType = Mathf.Clamp(stationType, 0, stations.Count - 1);
        StartDrivingChallenge(stations[stationType]);
    }

    void StartDrivingChallenge(DrivingChallengeStation st)
    {
        AndeanAudioSystem.Instance?.PlayBikeBell();
        minigameActive = true;
        activeStation = st;
        minigameDuration = st.stationType == 4 ? 9.0f : 7.5f;
        minigameTimer = minigameDuration;
        p1MiniProgress = 0f;
        p2MiniProgress = 0f;
        p1MiniHits = 0;
        p2MiniHits = 0;
        p1MiniErrors = 0;
        p2MiniErrors = 0;
        minigameCursor = 0.5f;
    }

    void UpdateActiveMinigame(Keyboard keyboard, float dt)
    {
        minigameTimer -= dt;
        minigameCursor = 0.5f + Mathf.Sin(Time.time * 3.8f) * 0.46f;

        int stType = activeStation.stationType;

        if (stType == 0)
        {
            // MINIJUEGO 1: SLALOM COMPETITIVO (Precisión de paso por puertas izquierda/derecha)
            if (keyboard.aKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
            {
                if (minigameCursor >= 0.25f && minigameCursor <= 0.75f)
                {
                    p1MiniHits++;
                    p1MiniProgress = Mathf.Clamp01(p1MiniHits / 8f);
                    AndeanAudioSystem.Instance?.PlayCoinSound();
                }
                else p1MiniErrors++;
            }

            if (isTwoPlayerMode)
            {
                if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)
                {
                    if (minigameCursor >= 0.25f && minigameCursor <= 0.75f)
                    {
                        p2MiniHits++;
                        p2MiniProgress = Mathf.Clamp01(p2MiniHits / 8f);
                        AndeanAudioSystem.Instance?.PlayCoinSound();
                    }
                    else p2MiniErrors++;
                }
            }
            else
            {
                // Rival IA Silverio en modo 1J
                p2MiniProgress = Mathf.Clamp01(p2MiniProgress + 0.11f * dt);
                p2MiniHits = Mathf.RoundToInt(p2MiniProgress * 8f);
            }
        }
        else if (stType == 1)
        {
            // MINIJUEGO 2: DOMINIO DE CURVAS (Mantener control en la línea óptima)
            bool p1Hold = keyboard.wKey.isPressed || keyboard.aKey.isPressed || keyboard.dKey.isPressed || keyboard.spaceKey.isPressed;
            if (p1Hold)
            {
                p1MiniProgress = Mathf.Clamp01(p1MiniProgress + 0.18f * dt);
                p1MiniHits = Mathf.RoundToInt(p1MiniProgress * 10f);
            }
            if (isTwoPlayerMode)
            {
                bool p2Hold = keyboard.upArrowKey.isPressed || keyboard.leftArrowKey.isPressed || keyboard.rightArrowKey.isPressed;
                if (p2Hold)
                {
                    p2MiniProgress = Mathf.Clamp01(p2MiniProgress + 0.18f * dt);
                    p2MiniHits = Mathf.RoundToInt(p2MiniProgress * 10f);
                }
            }
            else
            {
                p2MiniProgress = Mathf.Clamp01(p2MiniProgress + 0.13f * dt);
                p2MiniHits = Mathf.RoundToInt(p2MiniProgress * 10f);
            }
        }
        else if (stType == 2)
        {
            // MINIJUEGO 3: CONTRARRELOJ INDIVIDUAL (Cadencia máxima por punto de control)
            if (keyboard.wKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame)
            {
                p1MiniHits++;
                p1MiniProgress = Mathf.Clamp01(p1MiniHits / 12f);
            }
            if (isTwoPlayerMode)
            {
                if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame)
                {
                    p2MiniHits++;
                    p2MiniProgress = Mathf.Clamp01(p2MiniHits / 12f);
                }
            }
            else
            {
                p2MiniProgress = Mathf.Clamp01(p2MiniProgress + 0.125f * dt);
                p2MiniHits = Mathf.RoundToInt(p2MiniProgress * 12f);
            }
        }
        else if (stType == 3)
        {
            // COOPERACIÓN TEMPORAL: EL PUENTE DE LOS DOS CICLISTAS
            if (keyboard.wKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
            {
                p1MiniHits++;
                players[0].bridgeContributionClicks++;
                p1MiniProgress = Mathf.Clamp01(p1MiniHits / 8f);
                AndeanAudioSystem.Instance?.PlayCoinSound();
            }
            if (isTwoPlayerMode)
            {
                if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)
                {
                    p2MiniHits++;
                    players[1].bridgeContributionClicks++;
                    p2MiniProgress = Mathf.Clamp01(p2MiniHits / 8f);
                    AndeanAudioSystem.Instance?.PlayCoinSound();
                }
            }
            else
            {
                p2MiniProgress = Mathf.Clamp01(p2MiniProgress + 0.13f * dt);
                p2MiniHits = Mathf.RoundToInt(p2MiniProgress * 8f);
            }
        }
        else if (stType == 4)
        {
            // MINIJUEGO 4: DESAFÍO DE ATAJOS (1 = Ruta Segura, 2 = Ruta Rápida, 3 = Ruta Difícil)
            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
            {
                SelectShortcutForPlayer(0, 0);
                if (!isTwoPlayerMode) SelectShortcutForPlayer(1, Random.Range(0, 3));
                FinishActiveDrivingChallenge();
                return;
            }
            if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
            {
                SelectShortcutForPlayer(0, 1);
                if (!isTwoPlayerMode) SelectShortcutForPlayer(1, Random.Range(0, 3));
                FinishActiveDrivingChallenge();
                return;
            }
            if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
            {
                SelectShortcutForPlayer(0, 2);
                if (!isTwoPlayerMode) SelectShortcutForPlayer(1, Random.Range(0, 3));
                FinishActiveDrivingChallenge();
                return;
            }
        }
        else if (stType == 5)
        {
            // MINIJUEGO 5: SALTO Y ATERRIZAJE (Distancia, Equilibrio y Aterrizaje)
            if (keyboard.spaceKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame)
            {
                float acc = 1f - Mathf.Abs(minigameCursor - 0.5f) * 2f;
                p1MiniHits++;
                p1MiniProgress = Mathf.Clamp01(p1MiniProgress + Mathf.Max(0.22f, acc * 0.45f));
                AndeanAudioSystem.Instance?.PlayJumpSound();
            }
            if (isTwoPlayerMode)
            {
                if (keyboard.enterKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame)
                {
                    float acc = 1f - Mathf.Abs(minigameCursor - 0.5f) * 2f;
                    p2MiniHits++;
                    p2MiniProgress = Mathf.Clamp01(p2MiniProgress + Mathf.Max(0.22f, acc * 0.45f));
                    AndeanAudioSystem.Instance?.PlayJumpSound();
                }
            }
            else
            {
                p2MiniProgress = Mathf.Clamp01(p2MiniProgress + 0.13f * dt);
                p2MiniHits = Mathf.RoundToInt(p2MiniProgress * 4f);
            }
        }

        if (minigameTimer <= 0f || (p1MiniProgress >= 1f && p2MiniProgress >= 1f))
        {
            FinishActiveDrivingChallenge();
        }
    }

    void SelectShortcutForPlayer(int playerIdx, int routeChoice)
    {
        var p = players[playerIdx];
        p.chosenShortcutRoute = routeChoice;
        if (routeChoice == 0)
        {
            p.lane = -4.2f; // Ruta Segura (izquierda)
            p.shieldTimer = 7f;
            p1MiniHits = 3;
        }
        else if (routeChoice == 1)
        {
            p.lane = 0f; // Ruta Rápida (centro con turbo)
            p.boostTimer = 5.5f;
            p.speed = Mathf.Min(currentStage.maxSpeed + 20f, p.speed + 22f);
            p1MiniHits = 4;
        }
        else
        {
            p.lane = 4.2f; // Ruta Difícil (derecha con objetos secretos y especiales)
            p.boostTimer = 4f;
            p.shieldTimer = 5f;
            p1MiniHits = 6;
        }
    }

    void FinishActiveDrivingChallenge()
    {
        if (activeStation == null)
        {
            minigameActive = false;
            return;
        }

        int stType = activeStation.stationType;
        string stTitle = activeStation.name;
        float elapsed = Mathf.Max(1.2f, minigameDuration - minigameTimer);
        minigameActive = false;

        var p1 = players[0];
        var p2 = players[1];

        MinigameModality mod = (stType == 3) ? MinigameModality.CooperacionTemporal : MinigameModality.CompetenciaIndividual;

        int p1Base = Mathf.RoundToInt(Mathf.Lerp(15f, 45f, Mathf.Clamp01(p1MiniProgress))) + p1.slalomGatesPassed * 3;
        int p2Base = Mathf.RoundToInt(Mathf.Lerp(15f, 45f, Mathf.Clamp01(p2MiniProgress))) + p2.slalomGatesPassed * 3;

        int p1Bonus = (p1MiniErrors == 0 && p1MiniProgress >= 0.7f) ? 25 : (p1MiniProgress >= p2MiniProgress ? 15 : 5);
        int p2Bonus = (p2MiniErrors == 0 && p2MiniProgress >= 0.7f) ? 25 : (p2MiniProgress > p1MiniProgress ? 15 : 5);

        int p1Pen = (p1MiniErrors + p1.slalomErrors) * 5;
        int p2Pen = (p2MiniErrors + p2.slalomErrors) * 5;

        string note = "";
        if (stType == 3)
        {
            // Cooperación Temporal: El Puente de los Dos Ciclistas (puntos según contribución individual)
            int totalClicks = Mathf.Max(1, p1MiniHits + p2MiniHits);
            p1Base = 25 + Mathf.RoundToInt(35f * ((float)p1MiniHits / totalClicks));
            p2Base = 25 + Mathf.RoundToInt(35f * ((float)p2MiniHits / totalClicks));
            note = $"Puente activado · Contribución Heleuterio: {p1MiniHits} impulsos | Silverio: {p2MiniHits} impulsos";
        }
        else if (stType == 4)
        {
            string[] rNames = { "Ruta Segura", "Ruta Rápida", "Ruta Difícil (Alta Recompensa)" };
            p1Base = p1.chosenShortcutRoute == 2 ? 50 : (p1.chosenShortcutRoute == 1 ? 35 : 25);
            p2Base = p2.chosenShortcutRoute == 2 ? 50 : (p2.chosenShortcutRoute == 1 ? 35 : 25);
            note = $"Heleuterio eligió {rNames[Mathf.Clamp(p1.chosenShortcutRoute, 0, 2)]} | Silverio eligió {rNames[Mathf.Clamp(p2.chosenShortcutRoute, 0, 2)]}";
        }
        else if (stType == 5)
        {
            float d1 = 22f + p1MiniProgress * 18f;
            float d2 = 22f + p2MiniProgress * 18f;
            note = $"Salto P1: {d1:0.0}m (Equilibrio {Mathf.RoundToInt(p1MiniProgress * 100)}%) | Salto P2: {d2:0.0}m";
        }

        // Dar impulso y escudo al terminar la actividad
        p1.boostTimer = 3.5f;
        p1.shieldTimer = 6.0f;
        p2.boostTimer = 3.5f;
        p2.shieldTimer = 6.0f;

        MinigameResult res = new MinigameResult
        {
            activityId = $"L1_Stage{selectedStageIndex}_Station{stType}",
            activityTitle = stTitle,
            levelIndex = 0,
            modality = mod,
            p1ScoreEarned = p1Base,
            p2ScoreEarned = p2Base,
            p1TimeSeconds = elapsed,
            p2TimeSeconds = Mathf.Max(1.2f, elapsed + (p1MiniProgress >= p2MiniProgress ? 0.6f : -0.5f)),
            p1ItemsCount = Mathf.Max(1, p1MiniHits),
            p2ItemsCount = Mathf.Max(1, p2MiniHits),
            p1Penalties = p1Pen,
            p2Penalties = p2Pen,
            p1BonusPoints = p1Bonus,
            p2BonusPoints = p2Bonus,
            summaryNote = note
        };

        PersistentGameManager.Instance.RecordMinigameResult(res, showModal: true);
        p1.score = PersistentGameManager.Instance.GetPlayer(0).levelScores[0];
        p2.score = PersistentGameManager.Instance.GetPlayer(1).levelScores[0];

        message = $"¡{stTitle} completado! Ganador de la actividad: {res.winnerName}";
        messageTimer = 4.0f;
        activeStation = null;
    }

    void LateUpdate()
    {
        for (int i = 0; i < players.Count; i++)
        {
            var p = players[i];
            if (p.characterRoot != null && p.characterHips != null && p.bike != null)
            {
                Vector3 seatPos = p.bike.TransformPoint(new Vector3(0f, 1.05f, -0.08f));
                p.characterRoot.position += seatPos - p.characterHips.position;
            }
        }
    }

    void AdvanceToNextLevel()
    {
        Time.timeScale = 1f;
        if (selectedStageIndex < Stages.Length - 1)
            ApplyStage(selectedStageIndex + 1, showReadyScreen: false);
        else
            SceneManager.LoadScene("Nivel2_Recoleccion");
    }

    void UpdateLifePickups(int activeCount)
    {
        for (int i = lifePickups.Count - 1; i >= 0; i--)
        {
            var kit = lifePickups[i];
            if (kit == null) { lifePickups.RemoveAt(i); continue; }
            kit.Rotate(0, 95f * Time.deltaTime, 0, Space.World);

            for (int pIdx = 0; pIdx < activeCount; pIdx++)
            {
                var p = players[pIdx];
                if (p.eliminated || p.finished || p.lives >= MaximumLives || p.bike == null) continue;
                if (Mathf.Abs(kit.position.z - p.distance) > 1.85f || Mathf.Abs(kit.position.x - p.bike.position.x) > 1.55f) continue;

                p.lives = Mathf.Min(MaximumLives, p.lives + 1);
                PersistentGameManager.Instance.AwardPoints(pIdx, PointRewardType.ObjetoEspecial, 0, "Botiquín de Ruta", kit.position);
                p.score = PersistentGameManager.Instance.GetPlayer(pIdx).levelScores[0];
                message = $"¡{p.competitorName} recogió un botiquín! +1 vida ♥";
                messageTimer = 2.4f;
                Destroy(kit.gameObject);
                lifePickups.RemoveAt(i);
                break;
            }
        }
    }

    void ThrowFromSilverio(float dt, float leadDistance)
    {
        if (silverio == null) return;
        throwTimer -= dt;
        if (throwTimer > 0) return;
        throwTimer = Random.Range(currentStage.throwIntervalMin, currentStage.throwIntervalMax);

        int count = currentStage.doubleRocks ? 2 : 1;
        for (int i = 0; i < count; i++)
        {
            float spawnZ = leadDistance + 35f + i * 6f;
            float localX = Random.Range(-4.4f, 4.4f);
            var rock = RealisticEnvironmentGenerator.CreateRealisticBoulder(
                stageDynamicRoot, "Roca rodante",
                RoadWorldPoint(spawnZ, localX, 0.65f),
                new Vector3(1.1f, 0.9f, 1.1f),
                new Color(0.56f, 0.38f, 0.24f), false);
            thrownObstacles.Add(rock.transform);
        }
    }

    void UpdateHazards(float dt, int activeCount)
    {
        float minPlayerDist = Mathf.Min(players[0].distance, players[1].distance);

        for (int i = 0; i < surfacePatches.Count; i++)
        {
            var patch = surfacePatches[i];
            if (patch.root == null) continue;

            for (int pIdx = 0; pIdx < activeCount; pIdx++)
            {
                var p = players[pIdx];
                if (p.eliminated || p.finished || p.jumpY > 0.35f) continue;

                if (Mathf.Abs(p.distance - patch.z) < patch.radiusZ &&
                    Mathf.Abs(p.lane - patch.x) < patch.radiusX)
                {
                    if (patch.isBoostPad)
                    {
                        if (p.boostTimer <= 0.2f)
                        {
                            p.boostTimer = 2.2f;
                            p.speed = Mathf.Min(currentStage.maxSpeed + 20f, p.speed + 16f);
                            PersistentGameManager.Instance.AwardPoints(pIdx, PointRewardType.BonificacionHabilidad, 0, "Zona de Aceleración", p.bike.position, true, 10);
                            p.score = PersistentGameManager.Instance.GetPlayer(pIdx).levelScores[0];
                        }
                        continue;
                    }

                    if (p.shieldTimer > 0f) continue;

                    if (patch.isIce)
                    {
                        if (p.iceSlideTimer <= 0.1f)
                        {
                            p.iceSlideDir = (p.lane >= patch.x) ? 1f : -1f;
                            message = $"¡{p.competitorName} pisó HIELO ANDINO! Controla el derrape.";
                            messageTimer = 2.0f;
                        }
                        p.iceSlideTimer = 1.35f;
                    }
                    else
                    {
                        if (p.mudSlowTimer <= 0.1f)
                        {
                            message = $"¡{p.competitorName} entró en TRAMO DE TIERRA PESADA!";
                            messageTimer = 2.0f;
                        }
                        p.mudSlowTimer = 1.25f;
                    }
                }
            }
        }

        for (int i = 0; i < movingBarriers.Count; i++)
        {
            var bar = movingBarriers[i];
            if (bar.root == null) continue;

            float xPos = Mathf.Sin(Time.time * bar.speed + bar.phase) * (RoadWidth * 0.34f);
            bar.root.position = RoadWorldPoint(bar.z, xPos, 0.56f);
            bar.root.Rotate(160f * dt, 0f, 0f, Space.Self);

            for (int pIdx = 0; pIdx < activeCount; pIdx++)
            {
                var p = players[pIdx];
                if (p.eliminated || p.finished || p.jumpY > 0.95f) continue;

                if (Mathf.Abs(p.distance - bar.z) < 1.15f &&
                    Mathf.Abs(p.lane - xPos) < bar.halfWidth)
                {
                    HitPlayer(p, $"¡{p.competitorName} chocó con un obstáculo móvil!");
                }
            }
        }

        for (int i = fixedObstacles.Count - 1; i >= 0; i--)
        {
            var hazard = fixedObstacles[i];
            if (hazard == null) { fixedObstacles.RemoveAt(i); continue; }
            if (hazard.position.z < minPlayerDist - 12f) { Destroy(hazard.gameObject); fixedObstacles.RemoveAt(i); continue; }

            for (int pIdx = 0; pIdx < activeCount; pIdx++)
            {
                var p = players[pIdx];
                if (p.eliminated || p.finished || p.jumpY > 0.85f || p.bike == null) continue;
                if (Mathf.Abs(hazard.position.z - p.distance) < 1.25f && Mathf.Abs(hazard.position.x - p.bike.position.x) < 1.15f)
                {
                    HitPlayer(p, $"¡{p.competitorName} chocó con una roca!");
                    Destroy(hazard.gameObject);
                    fixedObstacles.RemoveAt(i);
                    break;
                }
            }
        }

        for (int i = thrownObstacles.Count - 1; i >= 0; i--)
        {
            var hazard = thrownObstacles[i];
            if (hazard == null) { thrownObstacles.RemoveAt(i); continue; }
            float prevLocalX = hazard.position.x - GetRoadCenterOffset(hazard.position.z);
            float newZ = hazard.position.z - currentStage.rockSpeed * dt;
            hazard.position = RoadWorldPoint(newZ, prevLocalX, 0.65f);
            hazard.Rotate(190f * dt, 45f * dt, 95f * dt, Space.World);
            if (hazard.position.z < minPlayerDist - 12f) { Destroy(hazard.gameObject); thrownObstacles.RemoveAt(i); continue; }

            for (int pIdx = 0; pIdx < activeCount; pIdx++)
            {
                var p = players[pIdx];
                if (p.eliminated || p.finished || p.jumpY > 0.85f || p.bike == null) continue;
                if (Mathf.Abs(hazard.position.z - p.distance) < 1.35f && Mathf.Abs(hazard.position.x - p.bike.position.x) < 1.20f)
                {
                    HitPlayer(p, $"¡Roca rodante impactó a {p.competitorName}!");
                    Destroy(hazard.gameObject);
                    thrownObstacles.RemoveAt(i);
                    break;
                }
            }
        }
    }

    void HitPlayer(CyclistState p, string hitMsg)
    {
        if (p.hitCooldown > 0f) return;

        if (p.shieldTimer > 0f)
        {
            p.shieldTimer = 0f;
            p.hitCooldown = 1.0f;
            AndeanAudioSystem.Instance?.PlayBikeBell();
            message = $"★ ¡EL ESCUDO PROTEGIÓ A {p.competitorName}! ★";
            messageTimer = 2.6f;
            return;
        }

        p.hitCooldown = 1.2f;
        p.speed = Mathf.Max(15f, p.speed - 16f);
        p.curveCrashes++;
        p.lives = Mathf.Max(0, p.lives - 1);
        PersistentGameManager.Instance.AwardPoints(p.playerIndex, PointRewardType.Penalizacion, 0, "Choque con obstáculo", p.bike.position, false, -5);
        p.score = PersistentGameManager.Instance.GetPlayer(p.playerIndex).levelScores[0];

        AndeanAudioSystem.Instance?.PlayHitSound();
        message = p.lives > 0 ? $"{hitMsg} Vidas: {p.lives}" : $"¡{p.competitorName} se quedó sin vidas!";
        messageTimer = 2.6f;

        if (p.lives <= 0)
            p.eliminated = true;
    }

    void CheckStageCompletion()
    {
        for (int i = 0; i < 2; i++)
        {
            var p = players[i];
            if (!p.eliminated && !p.finished && p.distance >= currentStage.finishDistance)
            {
                p.finished = true;
                p.finishTimeSeconds = levelElapsedSeconds;

                if (firstArrivalPlayerId == -1)
                {
                    firstArrivalPlayerId = i;
                    // Bonificación por Terminar Primero (60 pts) y Medalla de Oro (50 pts)
                    PersistentGameManager.Instance.AwardPoints(i, PointRewardType.TerminarPrimero, 0, "1º en cruzar la Meta de Pucarani", p.bike.position);
                    PersistentGameManager.Instance.AwardPoints(i, PointRewardType.MedallaOro, 0, "Ganador de Carrera Nivel 1", null, false);
                    PersistentGameManager.Instance.AwardPoints(1 - i, PointRewardType.MedallaPlata, 0, "2º en Meta Nivel 1", null, false);
                }

                players[0].score = PersistentGameManager.Instance.GetPlayer(0).levelScores[0];
                players[1].score = PersistentGameManager.Instance.GetPlayer(1).levelScores[0];

                string raceW = players[firstArrivalPlayerId].competitorName;
                string ptsW = players[0].score >= players[1].score ? players[0].competitorName : players[1].competitorName;
                winnerBanner = $"🏁 1º en Meta: {raceW}  |  ⭐ Líder en Puntos: {ptsW} ({Mathf.Max(players[0].score, players[1].score)} PTS)";

                finished = true;
                message = winnerBanner;

                // Abrir el Podio del Nivel 1 y la Clasificación Acumulativa
                PersistentGameManager.Instance.OpenLevelPodium(
                    0,
                    firstArrivalPlayerId,
                    currentStage.title,
                    "Nivel2_Recoleccion");
                break;
            }
        }

        if (players[0].eliminated && (isTwoPlayerMode ? players[1].eliminated : true))
        {
            gameOver = true;
        }
    }

    static string BuildStatusBadge(CyclistState p)
    {
        if (p.shieldTimer > 0f) return $"  [ESCUDO {p.shieldTimer:0}s]";
        if (p.boostTimer > 0f) return "  [⚡TURBO]";
        if (p.iceSlideTimer > 0f) return "  [❄HIELO]";
        if (p.mudSlowTimer > 0f) return "  [TIERRA]";
        return "";
    }

    void PopulateRadarBlips()
    {
        radarBlipsBuffer.Clear();

        // Monedas y objetos especiales cercanos
        for (int i = 0; i < coins.Count; i++)
        {
            var c = coins[i];
            if (c.transform == null) continue;
            if (c.rewardType == PointRewardType.ObjetoSecreto || c.rewardType == PointRewardType.Estrella)
                radarBlipsBuffer.Add(new MinimapBlip(c.transform.position, new Color(0.95f, 0.35f, 1f), "★", 1.35f));
            else if (c.rewardType == PointRewardType.MonedaEspecial)
                radarBlipsBuffer.Add(new MinimapBlip(c.transform.position, new Color(1f, 0.55f, 0.15f), "$", 1.15f));
            else if (i % 3 == 0)
                radarBlipsBuffer.Add(new MinimapBlip(c.transform.position, new Color(1f, 0.86f, 0.18f), "", 0.85f));
        }

        // Estaciones de minijuegos / puntos de control
        for (int i = 0; i < stations.Count; i++)
        {
            var st = stations[i];
            if (st.root == null) continue;
            Color col = st.triggered ? new Color(0.45f, 0.55f, 0.45f) : new Color(0.25f, 0.95f, 1f);
            radarBlipsBuffer.Add(new MinimapBlip(st.root.position, col, "M", 1.4f));
        }

        // Rampas y atajos
        for (int i = 0; i < ramps.Count; i++)
        {
            var r = ramps[i];
            if (r.root == null) continue;
            radarBlipsBuffer.Add(new MinimapBlip(r.root.position, new Color(1f, 0.50f, 0.20f), "A", 1.15f));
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

        var p1ScoreData = PersistentGameManager.Instance.GetPlayer(0);
        var p2ScoreData = PersistentGameManager.Instance.GetPlayer(1);

        if (!isTwoPlayerMode)
        {
            var p1 = players[0];
            var p2 = players[1];
            Rect p1Box = new Rect(12f, 10f, 390f, 134f);
            RealisticEnvironmentGenerator.DrawStyledPanel(p1Box, $"HELEUTERIO ({p1ScoreData.currentRank}° LUGAR) vs RIVAL SILVERIO", goldBorder, darkPanel, 13);
            RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(24f, 38f, 366f, 22f),
                $"VELOCIDAD: {p1.speed:0} km/h  |  RECORRIDO: {Mathf.Min(p1.distance, currentStage.finishDistance):0}/{currentStage.finishDistance:0}m" + BuildStatusBadge(p1), 13, TextAnchor.MiddleLeft, Color.white);
            RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(24f, 60f, 366f, 22f),
                $"PTS NIVEL 1: {p1ScoreData.levelScores[0]} (Total: {p1ScoreData.totalScore})  |  Rival Silverio: {p2ScoreData.levelScores[0]} pts", 13, TextAnchor.MiddleLeft, new Color(1f, 0.88f, 0.35f));
            RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(24f, 82f, 366f, 22f),
                $"COLECCIONABLES: {p1ScoreData.TotalCollectibles}  |  MEDALLAS: 🥇{p1ScoreData.goldMedals} 🥈{p1ScoreData.silverMedals} 🥉{p1ScoreData.bronzeMedals}", 12, TextAnchor.MiddleLeft, new Color(0.75f, 0.95f, 1f));
            RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(24f, 104f, 366f, 22f),
                $"VIDAS: {new string('♥', p1.lives)}{new string('♡', MaximumLives - p1.lives)}", 14, TextAnchor.MiddleLeft, new Color(1f, 0.45f, 0.45f));
        }
        else
        {
            // Separador vertical central limpio con borde dorado
            RealisticEnvironmentGenerator.DrawSolidRect(new Rect(VirtualW * 0.5f - 3f, 0f, 6f, VirtualH), new Color(0.08f, 0.05f, 0.03f, 0.95f));
            RealisticEnvironmentGenerator.DrawSolidRect(new Rect(VirtualW * 0.5f - 1f, 0f, 2f, VirtualH), goldBorder);

            // Tarjeta Jugador 1: Heleuterio
            var p1 = players[0];
            Rect p1Box = new Rect(10f, 8f, 345f, 118f);
            RealisticEnvironmentGenerator.DrawStyledPanel(p1Box, $"J1: HELEUTERIO ({p1ScoreData.currentRank}° LUGAR · WASD)", new Color(0.28f, 0.68f, 1f, 1f), darkPanel, 12);
            RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(20f, 36f, 325f, 20f),
                $"VEL: {p1.speed:0} km/h | DIST: {Mathf.Min(p1.distance, currentStage.finishDistance):0}/{currentStage.finishDistance:0}m" + BuildStatusBadge(p1), 11, TextAnchor.MiddleLeft, Color.white);
            RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(20f, 56f, 325f, 20f),
                $"NIVEL 1: {p1ScoreData.levelScores[0]} PTS  |  TOTAL ACUMULADO: {p1ScoreData.totalScore} PTS", 11, TextAnchor.MiddleLeft, new Color(1f, 0.88f, 0.35f));
            RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(20f, 76f, 325f, 20f),
                $"MEDALLAS: 🥇{p1ScoreData.goldMedals} 🥈{p1ScoreData.silverMedals} 🥉{p1ScoreData.bronzeMedals}  |  COL: {p1ScoreData.TotalCollectibles}", 11, TextAnchor.MiddleLeft, new Color(0.78f, 0.95f, 1f));
            RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(20f, 96f, 325f, 22f),
                $"VIDAS: {new string('♥', p1.lives)}{new string('♡', MaximumLives - p1.lives)}", 13, TextAnchor.MiddleLeft, new Color(1f, 0.45f, 0.45f));

            // Tarjeta Jugador 2: Silverio
            var p2 = players[1];
            float rightX = VirtualW * 0.5f + 10f;
            Rect p2Box = new Rect(rightX, 8f, 345f, 118f);
            RealisticEnvironmentGenerator.DrawStyledPanel(p2Box, $"J2: SILVERIO ({p2ScoreData.currentRank}° LUGAR · FLECHAS)", new Color(1f, 0.42f, 0.36f, 1f), darkPanel, 12);
            RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(rightX + 10f, 36f, 325f, 20f),
                $"VEL: {p2.speed:0} km/h | DIST: {Mathf.Min(p2.distance, currentStage.finishDistance):0}/{currentStage.finishDistance:0}m" + BuildStatusBadge(p2), 11, TextAnchor.MiddleLeft, Color.white);
            RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(rightX + 10f, 56f, 325f, 20f),
                $"NIVEL 1: {p2ScoreData.levelScores[0]} PTS  |  TOTAL ACUMULADO: {p2ScoreData.totalScore} PTS", 11, TextAnchor.MiddleLeft, new Color(1f, 0.88f, 0.35f));
            RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(rightX + 10f, 76f, 325f, 20f),
                $"MEDALLAS: 🥇{p2ScoreData.goldMedals} 🥈{p2ScoreData.silverMedals} 🥉{p2ScoreData.bronzeMedals}  |  COL: {p2ScoreData.TotalCollectibles}", 11, TextAnchor.MiddleLeft, new Color(0.78f, 0.95f, 1f));
            RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(rightX + 10f, 96f, 325f, 22f),
                $"VIDAS: {new string('♥', p2.lives)}{new string('♡', MaximumLives - p2.lives)}", 13, TextAnchor.MiddleLeft, new Color(1f, 0.45f, 0.45f));
        }

        // Panel compacto superior derecho con accesos a Clasificación, Minijuegos del Nivel 1 y Siguiente Nivel
        Rect optBox = new Rect(VirtualW - 242f, 10f, 230f, 174f);
        RealisticEnvironmentGenerator.DrawStyledPanel(optBox, "COMPETENCIA Y DESAFÍOS", goldBorder, darkPanel, 12);

        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(optBox.x + 8f, optBox.y + 30f, 214f, 24f), "🏆 TABLA GENERAL [TAB]", new Color(0.78f, 0.56f, 0.12f, 0.96f), 11))
        {
            PersistentGameManager.Instance.showLeaderboardOverlay = !PersistentGameManager.Instance.showLeaderboardOverlay;
        }
        string togglePlayersText = isTwoPlayerMode ? "MODO: 1J vs IA" : "MODO: 2 RIVALES (2J)";
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(optBox.x + 8f, optBox.y + 58f, 104f, 24f), togglePlayersText, new Color(0.18f, 0.46f, 0.72f, 0.96f), 11))
        {
            SetTwoPlayerMode(!isTwoPlayerMode);
        }
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(optBox.x + 118f, optBox.y + 58f, 104f, 24f), "PUENTE COOP", new Color(0.20f, 0.58f, 0.34f, 0.96f), 11))
        {
            TriggerManualChallengeStation(3);
        }
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(optBox.x + 8f, optBox.y + 86f, 104f, 24f), "ATAJOS (3)", new Color(0.58f, 0.24f, 0.76f, 0.96f), 11))
        {
            TriggerManualChallengeStation(4);
        }
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(optBox.x + 118f, optBox.y + 86f, 104f, 24f), "GRAN SALTO", new Color(0.82f, 0.28f, 0.42f, 0.96f), 11))
        {
            TriggerManualChallengeStation(5);
        }
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(optBox.x + 8f, optBox.y + 114f, 214f, 24f), "IR A NIVEL 2: EL REPARTO ▶", new Color(0.20f, 0.54f, 0.26f, 0.96f), 11))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("Nivel2_Recoleccion");
        }
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(optBox.x + 8f, optBox.y + 142f, 214f, 24f), "IR A NIVEL 3: EL CALVARIO ▶", new Color(0.56f, 0.24f, 0.42f, 0.96f), 11))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("Nivel 3");
        }

        if ((messageTimer > 0 || finished || gameOver) && !waitingToStart && !minigameActive)
        {
            Rect msgBox = new Rect(VirtualW * 0.5f - 420f, VirtualH - 82f, 840f, 34f);
            RealisticEnvironmentGenerator.DrawStyledPanel(msgBox, "", goldBorder, new Color(0.12f, 0.08f, 0.04f, 0.94f));
            RealisticEnvironmentGenerator.DrawStyledLabel(msgBox, message, 14, TextAnchor.MiddleCenter, new Color(1f, 0.94f, 0.62f));
        }

        Rect helpBox = new Rect(VirtualW * 0.5f - 470f, VirtualH - 42f, 940f, 32f);
        RealisticEnvironmentGenerator.DrawStyledPanel(helpBox, "", new Color(0.72f, 0.56f, 0.22f, 0.9f), new Color(0.08f, 0.06f, 0.04f, 0.90f));
        RealisticEnvironmentGenerator.DrawStyledLabel(helpBox,
            "Heleuterio (J1): WASD | Silverio (J2): Flechas | TAB: Clasificación General | ESC: Pausa",
            13, TextAnchor.MiddleCenter, Color.white);

        if (minigameActive) DrawDrivingChallengeOverlay(VirtualW, VirtualH);
        else if (waitingToStart) DrawStartAndLevelSelectMenu(VirtualW, VirtualH);
        else if (paused) DrawPauseMenu(VirtualW, VirtualH);
        else if (gameOver) DrawGameOverMenu(VirtualW, VirtualH);

        GUI.matrix = prevMatrix;

        // Minimapa Circular y Brújula en coordenadas reales de pantalla para cada jugador
        if (!waitingToStart && !paused && !minigameActive && players.Count >= 2)
        {
            PopulateRadarBlips();
            Vector3 goalPos = finishLine != null ? finishLine.position : new Vector3(0f, 0f, currentStage.finishDistance);

            if (!isTwoPlayerMode)
            {
                Rect fullVp = new Rect(0f, 0f, Screen.width, Screen.height);
                MinimapRadarHUD.DrawCircularMinimap(fullVp, "J1 Heleuterio", players[0].bike, players[1].bike, goalPos, radarBlipsBuffer, 95f, true);
            }
            else
            {
                Rect leftVp = new Rect(0f, 0f, Screen.width * 0.5f, Screen.height);
                Rect rightVp = new Rect(Screen.width * 0.5f, 0f, Screen.width * 0.5f, Screen.height);
                MinimapRadarHUD.DrawCircularMinimap(leftVp, "J1 Heleuterio", players[0].bike, players[1].bike, goalPos, radarBlipsBuffer, 95f, true);
                MinimapRadarHUD.DrawCircularMinimap(rightVp, "J2 Silverio", players[1].bike, players[0].bike, goalPos, radarBlipsBuffer, 95f, true);
            }
        }
    }

    void DrawDrivingChallengeOverlay(float vw, float vh)
    {
        if (activeStation == null) return;
        int stType = activeStation.stationType;

        var box = new Rect(vw / 2f - 370f, vh / 2f - 185f, 740f, 370f);
        Color borderCol = stType == 3 ? new Color(0.25f, 0.95f, 0.52f, 1f) : new Color(1f, 0.82f, 0.22f, 1f);
        RealisticEnvironmentGenerator.DrawStyledPanel(box, "★ " + activeStation.name + " ★",
            borderCol, new Color(0.08f, 0.06f, 0.04f, 0.97f), 16);

        RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 28f, box.y + 40f, 684f, 44f),
            activeStation.description, 14, TextAnchor.MiddleCenter, Color.white);
        RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 28f, box.y + 84f, 684f, 24f),
            $"TIEMPO: {minigameTimer:0.0} s   |   SE COMPARA EL DESEMPEÑO DE HELEUTERIO (J1) vs SILVERIO (J2)",
            13, TextAnchor.MiddleCenter, new Color(1f, 0.90f, 0.45f));

        if (stType == 4)
        {
            // Desafío de Atajos: 3 botones de ruta
            string[] routes =
            {
                "[1] RUTA SEGURA (Izquierda · Sin obstáculos, +25 pts y Escudo)",
                "[2] RUTA RÁPIDA (Centro · Bandas de Aceleración Turbo, +35 pts)",
                "[3] RUTA DIFÍCIL (Derecha · Mayor riesgo + Objetos Especiales y Secretos, +50 pts)"
            };
            for (int r = 0; r < 3; r++)
            {
                Rect rBtn = new Rect(box.x + 50f, box.y + 124f + r * 58f, 640f, 46f);
                Color btnCol = r == 0 ? new Color(0.20f, 0.52f, 0.30f, 0.96f) : (r == 1 ? new Color(0.18f, 0.48f, 0.78f, 0.96f) : new Color(0.68f, 0.24f, 0.54f, 0.96f));
                if (RealisticEnvironmentGenerator.DrawStyledButton(rBtn, routes[r], btnCol, 14))
                {
                    SelectShortcutForPlayer(0, r);
                    SelectShortcutForPlayer(1, (r + 1) % 3);
                    FinishActiveDrivingChallenge();
                    return;
                }
            }
            return;
        }

        // Barras comparativas en vivo para J1 (Heleuterio) y J2 (Silverio)
        Rect p1BarBg = new Rect(box.x + 50f, box.y + 125f, 640f, 34f);
        RealisticEnvironmentGenerator.DrawStyledPanel(p1BarBg, "", new Color(0.28f, 0.68f, 1f), new Color(0.04f, 0.06f, 0.10f, 0.95f));
        RealisticEnvironmentGenerator.DrawSolidRect(new Rect(p1BarBg.x + 4f, p1BarBg.y + 4f, Mathf.Clamp01(p1MiniProgress) * 632f, 26f), new Color(0.20f, 0.68f, 0.98f, 0.95f));
        RealisticEnvironmentGenerator.DrawStyledLabel(p1BarBg, $"HELEUTERIO (J1): {Mathf.RoundToInt(p1MiniProgress * 100f)}%  (Aciertos: {p1MiniHits} · Errores: {p1MiniErrors})", 13, TextAnchor.MiddleCenter, Color.white);

        Rect p2BarBg = new Rect(box.x + 50f, box.y + 170f, 640f, 34f);
        RealisticEnvironmentGenerator.DrawStyledPanel(p2BarBg, "", new Color(1f, 0.42f, 0.36f), new Color(0.10f, 0.04f, 0.04f, 0.95f));
        RealisticEnvironmentGenerator.DrawSolidRect(new Rect(p2BarBg.x + 4f, p2BarBg.y + 4f, Mathf.Clamp01(p2MiniProgress) * 632f, 26f), new Color(0.95f, 0.35f, 0.28f, 0.95f));
        RealisticEnvironmentGenerator.DrawStyledLabel(p2BarBg, $"SILVERIO (J2): {Mathf.RoundToInt(p2MiniProgress * 100f)}%  (Aciertos: {p2MiniHits} · Errores: {p2MiniErrors})", 13, TextAnchor.MiddleCenter, Color.white);

        // Barra de sincronización/precisión
        Rect cursorBg = new Rect(box.x + 50f, box.y + 220f, 640f, 32f);
        RealisticEnvironmentGenerator.DrawStyledPanel(cursorBg, "", new Color(0.85f, 0.70f, 0.25f), new Color(0.05f, 0.05f, 0.05f, 0.95f));
        RealisticEnvironmentGenerator.DrawSolidRect(new Rect(cursorBg.x + 640f * 0.25f, cursorBg.y + 3f, 640f * 0.50f, 26f), new Color(0.18f, 0.78f, 0.34f, 0.65f));
        RealisticEnvironmentGenerator.DrawSolidRect(new Rect(cursorBg.x + minigameCursor * 626f, cursorBg.y - 3f, 14f, 38f), new Color(1f, 0.92f, 0.18f, 1f));

        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 60f, box.y + 275f, 300f, 48f),
            "IMPULSO HELEUTERIO [W / ESPACIO]", new Color(0.18f, 0.52f, 0.86f, 0.96f), 13))
        {
            p1MiniHits++;
            p1MiniProgress = Mathf.Clamp01(p1MiniProgress + 0.16f);
            AndeanAudioSystem.Instance?.PlayCoinSound();
        }
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 380f, box.y + 275f, 300f, 48f),
            "IMPULSO SILVERIO [↑ / ENTER]", new Color(0.86f, 0.32f, 0.24f, 0.96f), 13))
        {
            p2MiniHits++;
            p2MiniProgress = Mathf.Clamp01(p2MiniProgress + 0.16f);
            AndeanAudioSystem.Instance?.PlayCoinSound();
        }
    }

    void DrawStartAndLevelSelectMenu(float vw, float vh)
    {
        RealisticEnvironmentGenerator.DrawSolidRect(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.56f));
        var box = new Rect(vw / 2f - 340f, vh / 2f - 255f, 680f, 510f);
        RealisticEnvironmentGenerator.DrawStyledPanel(box, "★ NIVEL 1: POLVO EN LA PLAZA — LA GRAN CARRERA ★",
            new Color(0.96f, 0.76f, 0.22f, 1f), new Color(0.10f, 0.07f, 0.05f, 0.97f), 17);

        RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 30f, box.y + 38f, 620f, 24f),
            "\"DOS RIVALES, UNA COMPETENCIA Y UN SOLO GANADOR\" (Heleuterio vs Silverio)", 15, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.55f));
        RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 30f, box.y + 62f, 620f, 22f),
            currentStage.subtitle, 13, TextAnchor.MiddleCenter, new Color(0.88f, 0.88f, 0.88f));

        RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 30f, box.y + 94f, 620f, 24f),
            "1. ELIGE LA MODALIDAD DE PANTALLA:", 14, TextAnchor.MiddleLeft, new Color(1f, 0.86f, 0.42f));

        string p1Label = !isTwoPlayerMode ? "✔ 1 JUGADOR vs IA SILVERIO" : "1 JUGADOR vs IA SILVERIO";
        string p2Label = isTwoPlayerMode ? "✔ 2 JUGADORES (Pantalla Partida)" : "2 JUGADORES (Pantalla Partida)";

        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 30f, box.y + 122f, 300f, 44f), p1Label,
            !isTwoPlayerMode ? new Color(0.18f, 0.58f, 0.28f, 0.96f) : new Color(0.28f, 0.24f, 0.20f, 0.92f), 14))
        {
            AndeanAudioSystem.Instance?.PlayBikeBell();
            SetTwoPlayerMode(false);
        }
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 350f, box.y + 122f, 300f, 44f), p2Label,
            isTwoPlayerMode ? new Color(0.16f, 0.48f, 0.82f, 0.96f) : new Color(0.28f, 0.24f, 0.20f, 0.92f), 14))
        {
            AndeanAudioSystem.Instance?.PlayBikeBell();
            SetTwoPlayerMode(true);
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 30f, box.y + 180f, 620f, 52f),
            $"▶  ¡INICIAR CARRERA EN PUCARANI!  ({currentStage.title})",
            new Color(0.82f, 0.42f, 0.10f, 0.98f), 16))
        {
            AndeanAudioSystem.Instance?.PlayBikeBell();
            waitingToStart = false;
        }

        RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 30f, box.y + 244f, 620f, 24f),
            "2. SELECCIONA EL CIRCUITO / ETAPA DEL NIVEL 1:", 14, TextAnchor.MiddleLeft, new Color(1f, 0.86f, 0.42f));

        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 30f, box.y + 272f, 620f, 38f),
            "CIRCUITO 1: Polvo en la Plaza de Pucarani (680 m · 5 Minijuegos + Puente)", new Color(0.22f, 0.46f, 0.30f, 0.95f), 13))
        {
            ApplyStage(0, showReadyScreen: false);
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 30f, box.y + 318f, 620f, 38f),
            "CIRCUITO 2: Paso de la Cumbre (880 m · Curvas Cerradas y Contrarreloj)", new Color(0.64f, 0.38f, 0.14f, 0.95f), 13))
        {
            ApplyStage(1, showReadyScreen: false);
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 30f, box.y + 364f, 620f, 38f),
            "CIRCUITO 3: Descenso del Illimani (1200 m · Velocidad Extrema y Gran Salto)", new Color(0.58f, 0.20f, 0.36f, 0.95f), 13))
        {
            ApplyStage(2, showReadyScreen: false);
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 30f, box.y + 422f, 200f, 46f),
            "NIVEL 2: EL REPARTO", new Color(0.18f, 0.44f, 0.68f, 0.96f), 13))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("Nivel2_Recoleccion");
        }
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 240f, box.y + 422f, 200f, 46f),
            "NIVEL 3: CALVARIO", new Color(0.54f, 0.26f, 0.68f, 0.96f), 13))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("Nivel 3");
        }
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 450f, box.y + 422f, 200f, 46f),
            "MENÚ PRINCIPAL", new Color(0.45f, 0.22f, 0.18f, 0.96f), 13))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("Menu");
        }
    }

    void DrawPauseMenu(float vw, float vh)
    {
        RealisticEnvironmentGenerator.DrawSolidRect(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.55f));
        var box = new Rect(vw / 2f - 245f, vh / 2f - 205f, 490f, 410f);
        RealisticEnvironmentGenerator.DrawStyledPanel(box, "★ COMPETENCIA EN PAUSA ★",
            new Color(0.96f, 0.76f, 0.22f, 1f), new Color(0.10f, 0.07f, 0.05f, 0.97f), 17);

        RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 30f, box.y + 42f, 430f, 26f),
            currentStage.title, 14, TextAnchor.MiddleCenter, new Color(1f, 0.90f, 0.52f));
        RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 30f, box.y + 72f, 430f, 46f),
            "La puntuación acumulada se guarda automáticamente en JSON entre escenas y niveles.",
            13, TextAnchor.MiddleCenter, Color.white);
        RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 32f, box.y + 132f, 100f, 28f),
            "VOLUMEN", 14, TextAnchor.MiddleLeft, new Color(1f, 0.88f, 0.45f));

        float volume = AudioListener.volume;
        float newVolume = GUI.HorizontalSlider(new Rect(box.x + 135f, box.y + 140f, 310f, 24f), volume, 0f, 1f);
        if (!Mathf.Approximately(volume, newVolume))
        {
            AudioListener.volume = newVolume;
            PlayerPrefs.SetFloat("volumen_juego", newVolume);
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 32f, box.y + 178f, 426f, 40f),
            "VER TABLA DE CLASIFICACIÓN GENERAL", new Color(0.78f, 0.56f, 0.12f, 0.96f), 14))
        {
            PersistentGameManager.Instance.showLeaderboardOverlay = true;
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 32f, box.y + 232f, 205f, 44f),
            "CONTINUAR", new Color(0.20f, 0.56f, 0.28f, 0.96f), 14))
        {
            paused = false;
            Time.timeScale = 1f;
        }
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 253f, box.y + 232f, 205f, 44f),
            "CIRCUITOS NIVEL 1", new Color(0.68f, 0.38f, 0.14f, 0.96f), 14))
        {
            paused = false;
            Time.timeScale = 1f;
            waitingToStart = true;
        }
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 32f, box.y + 288f, 205f, 44f),
            "IR A NIVEL 2 ▶", new Color(0.56f, 0.26f, 0.48f, 0.96f), 14))
        {
            paused = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene("Nivel2_Recoleccion");
        }
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 253f, box.y + 288f, 205f, 44f),
            "MENÚ PRINCIPAL", new Color(0.48f, 0.20f, 0.18f, 0.96f), 14))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("Menu");
        }
    }

    void DrawGameOverMenu(float vw, float vh)
    {
        RealisticEnvironmentGenerator.DrawSolidRect(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.55f));
        var box = new Rect(vw / 2f - 255f, vh / 2f - 125f, 510f, 250f);
        RealisticEnvironmentGenerator.DrawStyledPanel(box, "★ CARRERA INTERRUMPIDA ★",
            new Color(0.95f, 0.32f, 0.26f, 1f), new Color(0.10f, 0.06f, 0.05f, 0.97f), 17);

        RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 35f, box.y + 52f, 440f, 36f),
            "Tus puntos obtenidos ya están guardados. ¡Reintenta el circuito o avanza!", 14, TextAnchor.MiddleCenter, Color.white);
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 35f, box.y + 115f, 140f, 46f),
            "REINTENTAR (R)", new Color(0.20f, 0.56f, 0.28f, 0.96f), 14))
            ApplyStage(selectedStageIndex, showReadyScreen: false);
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 188f, box.y + 115f, 140f, 46f),
            "NIVEL 2 ▶", new Color(0.68f, 0.38f, 0.14f, 0.96f), 14))
            SceneManager.LoadScene("Nivel2_Recoleccion");
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 340f, box.y + 115f, 135f, 46f),
            "MENÚ", new Color(0.48f, 0.20f, 0.18f, 0.96f), 14))
            SceneManager.LoadScene("Menu");
    }
}
