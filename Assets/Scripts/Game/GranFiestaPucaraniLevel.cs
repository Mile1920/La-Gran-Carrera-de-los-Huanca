using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;

/// <summary>
/// NIVEL 3: LA GRAN FIESTA DE PUCARANI — LA BICICLETA DE LOS HUANCA: LA GRAN CARRERA.
/// Gran Kermés y Verbena Nocturna en la Plaza Principal de Pucarani con DOS CÁMARAS INDEPENDIENTES
/// (Pantalla Dividida: Cámara Izquierda para Heleuterio J1 y Cámara Derecha para Silverio J2)
/// y 6 MINIJUEGOS DE ACCIÓN Y HABILIDAD 100% EN 3D EN TIEMPO REAL:
///   1. MINIJUEGO 1: GIRO DE FUEGO (El Reloj Mecánico 3D — saltar sobre brazos láser giratorios y atrapar estrellas)
///   2. MINIJUEGO 2: LLUVIA DE PIÑATAS Y METEOROS 3D (Atrapar piñatas doradas que caen del cielo y esquivar bombas)
///   3. MINIJUEGO 3: EL PUENTE DE CRISTAL 3D (Memoria y saltos en las alturas sobre baldosas firmes vs frágiles)
///   4. MINIJUEGO 4: LABERINTO DE LOS CENTINELAS 3D (Caza de reliquias doradas del Ekeko esquivando guardianes)
///   5. COOPERACIÓN TEMPORAL: LAS ANTORCHAS DEL PADRE JUSTINO (Portar la llama sagrada y encender 4 pebeteros 3D)
///   6. MINIJUEGO 5 (FINAL): CAPTURA LA CORONA REAL 3D (Duelo de persecución 3D por la Corona Dorada de Pucarani)
/// </summary>
public sealed class GranFiestaPucaraniLevel : MonoBehaviour
{
    const string WalkCharacterFbxPath = "Assets/Personajes/Catwalk Walk Forward 03.fbx";
    const string AltCharacterFbxPath = "Assets/Personajes/Flying Bicycle Kick.fbx";

    public enum FiestaGameMode
    {
        Individual_1J = 0,
        Rivales_2J = 1,
        Equipos_2vs2 = 2
    }

    sealed class FestivalParticipant
    {
        public int playerIndex; // 0 = Heleuterio (J1), 1 = Silverio (J2)
        public string label;
        public string competitorName;
        public Transform root;
        public Transform visualModel;
        public Transform bikeVisual;
        public Transform crownVisual;
        public Transform torchFlameVisual;
        public Transform guideArrow;
        public PlayableGraph graph;
        public AnimationClipPlayable walkPlayable;
        public Camera cam;

        public Vector3 worldPos;
        public float verticalY;
        public float verticalVel;
        public float headingYaw;
        public float moveSpeed;
        public float dashTimer;
        public float dashCooldown;
        public float hitStunTimer;
        public bool mountedOnOptionalBike;
        public bool carryingSacredFlame;
        public int currentBridgeRow = -1;

        // Pregunta individual por cámara al recolectar Estrellas de la Fiesta (NO afecta a la otra cámara)
        public bool hasActiveQuestion;
        public string questionTitle;
        public string questionText;
        public string[] questionOptions;
        public int correctOptionIndex;
        public float questionTimer;
    }

    sealed class FestivalBooth
    {
        public int boothId; // 0=GiroFuego, 1=Pinatas, 2=PuenteCristal, 3=Laberinto, 4=AntorchasCoop, 5=CoronaReal
        public string title;
        public string subtitle;
        public string hostNpcName;
        public Vector3 worldPos;
        public Color themeColor;
        public Transform root;
        public Transform ringIndicator;
        public bool completedByP1;
        public bool completedByP2;
        public int bestScoreP1;
        public int bestScoreP2;
    }

    sealed class AnimatedTownsperson
    {
        public Transform root;
        public Vector3 basePos;
        public float bobSpeed;
        public float phase;
        public bool isMusician;
    }

    sealed class FiestaCollectible
    {
        public string uniqueId;
        public PointRewardType rewardType;
        public string label;
        public int points;
        public Transform transform;
        public Vector3 basePos;
    }

    sealed class FireworkSpark3D
    {
        public Transform transform;
        public Vector3 velocity;
        public float life;
    }

    // Objetos dinámicos 3D de los minijuegos en tiempo real
    sealed class FallingPinata3D
    {
        public Transform transform;
        public Vector3 pos;
        public float fallSpeed;
        public bool isBomb;
        public int points;
    }

    sealed class GlassBridgePair3D
    {
        public Transform leftTile;
        public Transform rightTile;
        public Vector3 leftPos;
        public Vector3 rightPos;
        public int safeSide; // 0 = Izquierda firme, 1 = Derecha firme
        public bool leftBroken;
        public bool rightBroken;
    }

    sealed class MazeSentinel3D
    {
        public Transform transform;
        public Vector3 pointA;
        public Vector3 pointB;
        public float speed;
        public float phase;
    }

    sealed class SacredBrazier3D
    {
        public Transform root;
        public Transform flameObj;
        public Vector3 worldPos;
        public bool isLit;
        public float burnTimer;
    }

    readonly List<FestivalParticipant> participants = new List<FestivalParticipant>();
    readonly List<FestivalBooth> booths = new List<FestivalBooth>();
    readonly List<AnimatedTownsperson> townspeople = new List<AnimatedTownsperson>();
    readonly List<FiestaCollectible> collectibles = new List<FiestaCollectible>();
    readonly List<FireworkSpark3D> fireworkSparks = new List<FireworkSpark3D>();
    readonly List<MinimapBlip> radarBlipsBuffer = new List<MinimapBlip>();

    // Listas de elementos 3D de cada minijuego activo
    readonly List<Transform> arenaSpawnedObjects = new List<Transform>();
    readonly List<Transform> arenaBonusStars = new List<Transform>();
    readonly List<FallingPinata3D> fallingPinatas = new List<FallingPinata3D>();
    readonly List<GlassBridgePair3D> bridgePairs = new List<GlassBridgePair3D>();
    readonly List<MazeSentinel3D> mazeSentinels = new List<MazeSentinel3D>();
    readonly List<SacredBrazier3D> sacredBraziers = new List<SacredBrazier3D>();

    // Volúmenes de colisión sólida 2D (XZ) para impedir que los personajes atraviesen paredes, casas, muros o tarimas
    readonly List<Rect> plazaSolidRects = new List<Rect>();
    readonly List<Rect> arenaSolidRects = new List<Rect>();

    AnimationClip sharedWalkClip;
    Transform worldRoot;
    Transform dynamicArenaRoot;
    Transform mainStageTransform;
    Transform padreJustinoTransform;
    Transform bikeRackTransform;
    Transform ferrisWheelRotor;
    Transform carouselRotor;

    // Objetos específicos de minijuegos 3D
    Transform sweeperPivot3D;
    Transform sweeperArmLow3D;
    Transform sweeperArmHigh3D;
    float sweeperAngle = 0f;
    Transform bridgeGoalPlatform3D;
    float bridgeRevealTimer = 0f;
    Transform floatingCrown3D;
    int crownHolderPlayerIdx = -1; // -1 = libre en la arena, 0 = J1 Heleuterio, 1 = J2 Silverio
    float crownTickTimer = 0f;
    float pinataSpawnTimer = 0f;
    float nextFireworkTimer = 0.8f;

    FiestaGameMode currentMode = FiestaGameMode.Rivales_2J;
    bool paused = false;
    string statusMessage = "¡BIENVENIDOS AL NIVEL 1: LA GRAN FIESTA DE PUCARANI! Dos jugadores con cámaras independientes. Supera los juegos tradicionales y habla con Padre Justino para avanzar al Nivel 2.";
    float statusTimer = 6.5f;

    // Estado del Minijuego 3D en Tiempo Real
    bool minigameActive = false;
    FestivalBooth activeBooth;
    float minigameElapsed = 0f;
    float minigameTimeLimit = 35f;

    // Puntuaciones en vivo (0=Heleuterio J1, 1=Silverio J2, 2=Lucía Eq1, 3=Mateo Eq2)
    int[] liveScores = new int[4];
    int[] liveHits = new int[4];
    int[] liveErrors = new int[4];
    int[] liveBonus = new int[4];
    string liveFeedbackP1 = "¡Salta con [ESPACIO] y usa [SHIFT IZQ] para impulso!";
    string liveFeedbackP2 = "¡Salta con [ENTER] y usa [SHIFT DER] para impulso!";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void RegisterFiestaSceneHook()
    {
        SceneManager.sceneLoaded -= OnFiestaSceneLoaded;
        SceneManager.sceneLoaded += OnFiestaSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoBootstrapFiesta()
    {
        EnsureFiestaControllerForScene(SceneManager.GetActiveScene());
    }

    static void OnFiestaSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureFiestaControllerForScene(scene);
    }

    static void EnsureFiestaControllerForScene(Scene scene)
    {
        string sceneName = scene.name ?? "";
        string lower = sceneName.ToLowerInvariant();
        if ((lower == "nivel 3" || lower == "nivel3" || lower == "samplescene" || scene.buildIndex == 4)
            && FindAnyObjectByType<GranFiestaPucaraniLevel>() == null)
        {
            new GameObject("Control_Nivel3_Gran_Fiesta_Pucarani").AddComponent<GranFiestaPucaraniLevel>();
        }
    }

    void Start()
    {
        Time.timeScale = 1f;
        AudioListener.volume = PlayerPrefs.GetFloat("volumen_juego", 0.8f);
        AndeanAudioSystem.EnsureInstance().StopBikeLoopSounds();
        PersistentGameManager.Instance.SyncCurrentLevelFromScene("Nivel 3");

        // Garantizar que ningún controlador de Nivel 1 o Nivel 2 esté activo en el Nivel 3
        foreach (var oldCalvario in FindObjectsByType<ThirdCalvarioLevel>())
        {
            if (oldCalvario != null) DestroyImmediate(oldCalvario.gameObject);
        }
        foreach (var oldBike in FindObjectsByType<FirstBikeLevel>())
        {
            if (oldBike != null) DestroyImmediate(oldBike.gameObject);
        }
        GameObject oldFbx = GameObject.Find("Mapa_Pucarani completo");
        if (oldFbx != null) DestroyImmediate(oldFbx);

        if (PersistentGameManager.Instance.tournamentData != null && PersistentGameManager.Instance.tournamentData.is2v2TeamMode)
        {
            currentMode = FiestaGameMode.Equipos_2vs2;
        }
        else
        {
            currentMode = FiestaGameMode.Rivales_2J;
        }

        ApplyFestiveNightAtmosphere();
        BuildGranFiestaPlazaWorld();
        SetupFestivalParticipants();
    }

    void ApplyFestiveNightAtmosphere()
    {
        // Cielo y Post-procesamiento realista andino: atardecer dorado festivo en Pucarani
        RealisticEnvironmentGenerator.ApplyRealisticSkyAndPostProcessing(
            new Color(1f, 0.88f, 0.72f), // Sol dorado cálido
            24f, -32f, 1.25f
        );

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.0018f;
        RenderSettings.fogColor = new Color(0.78f, 0.65f, 0.52f, 1f); // Tono cálido altiplánico
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.55f, 0.68f, 0.88f, 1f); // Azul cielo andino
        RenderSettings.ambientEquatorColor = new Color(0.88f, 0.70f, 0.48f, 1f); // Horizonte dorado
        RenderSettings.ambientGroundColor = new Color(0.42f, 0.35f, 0.25f, 1f); // Tierra altiplánica

        foreach (var l in FindObjectsByType<Light>())
        {
            if (l.type == LightType.Directional)
            {
                l.color = new Color(1f, 0.90f, 0.75f);
                l.intensity = 1.6f;
                l.shadows = LightShadows.Soft;
                l.shadowStrength = 0.75f;
                l.transform.rotation = Quaternion.Euler(28f, -35f, 0f);
                RenderSettings.sun = l;
            }
        }
    }

    void OnDestroy()
    {
        for (int i = 0; i < participants.Count; i++)
        {
            if (participants[i].graph.IsValid())
                participants[i].graph.Destroy();
        }
    }

    // =========================================================================================
    // CONSTRUCCIÓN DEL ESCENARIO FESTIVO 3D: LA GRAN FIESTA DE PUCARANI
    // =========================================================================================
    void BuildGranFiestaPlazaWorld()
    {
        if (worldRoot != null) Destroy(worldRoot.gameObject);
        worldRoot = new GameObject("Mundo_Nivel1_Gran_Fiesta_Pucarani").transform;

        // 1. Suelo base de la Pampa Altiplánica con texturas PBR reales de tierra e ichu
        var pampaBase = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pampaBase.name = "Pampa_Altiplanica_Pucarani";
        pampaBase.transform.SetParent(worldRoot, false);
        pampaBase.transform.position = new Vector3(0f, -0.25f, 0f);
        pampaBase.transform.localScale = new Vector3(480f, 0.30f, 480f);
        pampaBase.GetComponent<Renderer>().sharedMaterial = RealisticEnvironmentGenerator.GetAndeanTerrainMaterial(new Vector2(40f, 40f));

        // 2. Explanada y Plaza Principal de Pucarani con Empedrado Colonial y mapa de normales
        var plazaCobble = GameObject.CreatePrimitive(PrimitiveType.Cube);
        plazaCobble.name = "Plaza_Empedrado_Colonial_Pucarani";
        plazaCobble.transform.SetParent(worldRoot, false);
        plazaCobble.transform.position = new Vector3(0f, 0.02f, 4f);
        plazaCobble.transform.localScale = new Vector3(124f, 0.06f, 124f);
        plazaCobble.GetComponent<Renderer>().sharedMaterial = RealisticEnvironmentGenerator.GetCobblestoneMaterial(new Vector2(20f, 20f));
        Destroy(plazaCobble.GetComponent<Collider>());

        // 3. Horizonte Panorámico de la Cordillera Real (Illimani, Huayna Potosí y cerros altiplánicos)
        RealisticEnvironmentGenerator.BuildAndeanMountainBackdrop(worldRoot, 215f, 80f, 20);

        // 4. Tapiz Ceremonial de Aguayo Multicolor cruzando la Plaza hacia el Escenario Principal
        var aguayoMat = RealisticEnvironmentGenerator.GetAguayoMaterial(new Color(0.92f, 0.18f, 0.32f), new Vector2(2f, 24f));
        var tapiz = GameObject.CreatePrimitive(PrimitiveType.Cube);
        tapiz.name = "Alfombra_Aguayo_Ceremonial";
        tapiz.transform.SetParent(worldRoot, false);
        tapiz.transform.position = new Vector3(0f, 0.06f, 4f);
        tapiz.transform.localScale = new Vector3(10.5f, 0.03f, 92f);
        tapiz.GetComponent<Renderer>().sharedMaterial = aguayoMat;
        Destroy(tapiz.GetComponent<Collider>());

        // Mosaico Central de la Fiesta Patronal
        Part(worldRoot, PrimitiveType.Cylinder, "Mosaico_Dorado_Fiesta", new Vector3(0f, 0.07f, -4f), new Vector3(22f, 0.04f, 22f), new Color(0.98f, 0.76f, 0.16f));
        Part(worldRoot, PrimitiveType.Cylinder, "Mosaico_Magenta_Fiesta", new Vector3(0f, 0.09f, -4f), new Vector3(16f, 0.04f, 16f), new Color(0.82f, 0.16f, 0.48f));
        Part(worldRoot, PrimitiveType.Cylinder, "Mosaico_Turquesa_Fiesta", new Vector3(0f, 0.11f, -4f), new Vector3(10f, 0.04f, 10f), new Color(0.14f, 0.78f, 0.88f));

        plazaSolidRects.Clear();
        arenaSolidRects.Clear();

        BuildMainFestivalStage();
        BuildColonialAndeanChurch();
        BuildGiantFerrisWheelAndCarousel();
        BuildFestivePennantGarlands();
        BuildColonialFestivalPerimeter();
        BuildFestivalMinigameBooths();
        BuildOptionalBicycleRack();
        BuildFestivalCrowdAndDancers();
        BuildFestivalCollectibles();
    }

    /// <summary>
    /// Construye la imponente Iglesia Colonial Andina de Pucarani con campanarios gemelos,
    /// campanas de bronce, muros de adobe encalado, portada de piedra y tejas coloniales.
    /// </summary>
    void BuildColonialAndeanChurch()
    {
        var churchRoot = new GameObject("Iglesia_Colonial_Pucarani").transform;
        churchRoot.SetParent(worldRoot, false);
        churchRoot.position = new Vector3(0f, 0f, -60f);

        var adobeMat = RealisticEnvironmentGenerator.GetAdobeWallMaterial(new Color(0.92f, 0.90f, 0.84f), new Vector2(4f, 3f));
        var roofMat = RealisticEnvironmentGenerator.GetTerracottaRoofMaterial(new Vector2(3f, 3f));
        var stoneMat = RealisticEnvironmentGenerator.GetRockMaterial(new Color(0.55f, 0.48f, 0.40f), new Vector2(2f, 2f));
        var woodMat = RealisticEnvironmentGenerator.GetWoodMaterial(new Vector2(2f, 2f));

        // Nave Central de la Iglesia
        var nave = GameObject.CreatePrimitive(PrimitiveType.Cube);
        nave.name = "Nave_Principal";
        nave.transform.SetParent(churchRoot, false);
        nave.transform.localPosition = new Vector3(0f, 6.5f, 0f);
        nave.transform.localScale = new Vector3(20f, 13f, 8f);
        nave.GetComponent<Renderer>().sharedMaterial = adobeMat;

        // Frontis Triangular Superior
        var frontis = GameObject.CreatePrimitive(PrimitiveType.Cube);
        frontis.name = "Frontispicio";
        frontis.transform.SetParent(churchRoot, false);
        frontis.transform.localPosition = new Vector3(0f, 14.5f, 0f);
        frontis.transform.localScale = new Vector3(16f, 3.5f, 7.5f);
        frontis.GetComponent<Renderer>().sharedMaterial = adobeMat;
        Destroy(frontis.GetComponent<Collider>());

        // Campanario Izquierdo
        var towerL = GameObject.CreatePrimitive(PrimitiveType.Cube);
        towerL.name = "Campanario_Izquierdo";
        towerL.transform.SetParent(churchRoot, false);
        towerL.transform.localPosition = new Vector3(-13.5f, 10f, 0f);
        towerL.transform.localScale = new Vector3(7f, 20f, 8f);
        towerL.GetComponent<Renderer>().sharedMaterial = adobeMat;

        var roofL = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        roofL.name = "Cupula_Torre_Izq";
        roofL.transform.SetParent(churchRoot, false);
        roofL.transform.localPosition = new Vector3(-13.5f, 21.5f, 0f);
        roofL.transform.localScale = new Vector3(7.5f, 3f, 7.5f);
        roofL.GetComponent<Renderer>().sharedMaterial = roofMat;
        Destroy(roofL.GetComponent<Collider>());

        // Campanario Derecho
        var towerR = GameObject.CreatePrimitive(PrimitiveType.Cube);
        towerR.name = "Campanario_Derecho";
        towerR.transform.SetParent(churchRoot, false);
        towerR.transform.localPosition = new Vector3(13.5f, 10f, 0f);
        towerR.transform.localScale = new Vector3(7f, 20f, 8f);
        towerR.GetComponent<Renderer>().sharedMaterial = adobeMat;

        var roofR = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        roofR.name = "Cupula_Torre_Der";
        roofR.transform.SetParent(churchRoot, false);
        roofR.transform.localPosition = new Vector3(13.5f, 21.5f, 0f);
        roofR.transform.localScale = new Vector3(7.5f, 3f, 7.5f);
        roofR.GetComponent<Renderer>().sharedMaterial = roofMat;
        Destroy(roofR.GetComponent<Collider>());

        // Portada Barroca Mestiza tallada en piedra
        var portal = GameObject.CreatePrimitive(PrimitiveType.Cube);
        portal.name = "Portada_Piedra";
        portal.transform.SetParent(churchRoot, false);
        portal.transform.localPosition = new Vector3(0f, 4.2f, 4.2f);
        portal.transform.localScale = new Vector3(8.5f, 8.4f, 0.8f);
        portal.GetComponent<Renderer>().sharedMaterial = stoneMat;

        // Portón Colonial de Madera Tallada
        var door = GameObject.CreatePrimitive(PrimitiveType.Cube);
        door.name = "Porton_Madera";
        door.transform.SetParent(churchRoot, false);
        door.transform.localPosition = new Vector3(0f, 3.2f, 4.65f);
        door.transform.localScale = new Vector3(4.8f, 6.4f, 0.4f);
        door.GetComponent<Renderer>().sharedMaterial = woodMat;
        Destroy(door.GetComponent<Collider>());

        // Cruz de Piedra en la Cúspide
        Part(churchRoot, PrimitiveType.Cube, "Cruz_Piedra_V", new Vector3(0f, 17.5f, 0f), new Vector3(0.55f, 3.2f, 0.55f), new Color(0.96f, 0.84f, 0.28f));
        Part(churchRoot, PrimitiveType.Cube, "Cruz_Piedra_H", new Vector3(0f, 18.0f, 0f), new Vector3(2.2f, 0.55f, 0.55f), new Color(0.96f, 0.84f, 0.28f));

        // Registrar colisión sólida de la iglesia en la plaza
        RegisterPlazaObstacle(0f, -60f, 36f, 9f);
    }

    void RegisterPlazaObstacle(float centerX, float centerZ, float sizeX, float sizeZ)
    {
        plazaSolidRects.Add(new Rect(centerX - sizeX * 0.5f, centerZ - sizeZ * 0.5f, sizeX, sizeZ));
    }

    void RegisterArenaObstacle(float centerX, float centerZ, float sizeX, float sizeZ)
    {
        arenaSolidRects.Add(new Rect(centerX - sizeX * 0.5f, centerZ - sizeZ * 0.5f, sizeX, sizeZ));
    }

    void BuildMainFestivalStage()
    {
        mainStageTransform = new GameObject("Escenario_Principal_Fiesta").transform;
        mainStageTransform.SetParent(worldRoot, false);
        mainStageTransform.position = new Vector3(0f, 0f, 52f);

        Part(mainStageTransform, PrimitiveType.Cube, "Tarima_Base_Piedra", new Vector3(0f, 0.65f, 0f), new Vector3(28f, 1.3f, 12f), new Color(0.46f, 0.40f, 0.34f));
        Part(mainStageTransform, PrimitiveType.Cube, "Alfombra_Roja_Escenario", new Vector3(0f, 1.32f, 0f), new Vector3(24f, 0.08f, 10f), new Color(0.78f, 0.16f, 0.18f));
        Part(mainStageTransform, PrimitiveType.Cube, "Escalinata_Central", new Vector3(0f, 0.35f, -6.8f), new Vector3(8f, 0.7f, 2.4f), new Color(0.58f, 0.50f, 0.40f));

        Part(mainStageTransform, PrimitiveType.Cube, "Telon_Fondo_Fiesta", new Vector3(0f, 4.8f, 4.8f), new Vector3(26f, 7.2f, 0.6f), new Color(0.22f, 0.12f, 0.38f));
        Part(mainStageTransform, PrimitiveType.Cylinder, "Columna_Escenario_Izq", new Vector3(-12.5f, 4.8f, 3.8f), new Vector3(0.9f, 4.8f, 0.9f), new Color(0.96f, 0.78f, 0.20f));
        Part(mainStageTransform, PrimitiveType.Cylinder, "Columna_Escenario_Der", new Vector3(12.5f, 4.8f, 3.8f), new Vector3(0.9f, 4.8f, 0.9f), new Color(0.96f, 0.78f, 0.20f));
        Part(mainStageTransform, PrimitiveType.Cube, "Friso_Dorado_Superior", new Vector3(0f, 8.6f, 3.8f), new Vector3(27f, 1.2f, 1.4f), new Color(0.96f, 0.78f, 0.20f));

        // Colisiones sólidas del Escenario Principal: muros laterales y telón trasero (dejando libre la Escalinata Central en X [-4, 4])
        RegisterPlazaObstacle(-9.2f, 46.2f, 9.6f, 1.2f);
        RegisterPlazaObstacle(9.2f, 46.2f, 9.6f, 1.2f);
        RegisterPlazaObstacle(-13.8f, 52.0f, 1.2f, 12.0f);
        RegisterPlazaObstacle(13.8f, 52.0f, 1.2f, 12.0f);
        RegisterPlazaObstacle(0f, 56.5f, 28.0f, 1.5f);

        padreJustinoTransform = CreateFestivalNpc(mainStageTransform, "Padre Justino (Anfitrión de la Fiesta)",
            new Vector3(0f, 1.35f, -2.2f), 180f, new Color(0.18f, 0.18f, 0.22f), new Color(0.95f, 0.82f, 0.28f), false);

        Color[] musicianPonchos =
        {
            new Color(0.88f, 0.22f, 0.18f),
            new Color(0.18f, 0.62f, 0.88f),
            new Color(0.92f, 0.68f, 0.14f),
            new Color(0.24f, 0.76f, 0.38f)
        };
        string[] musicianNames = { "Músico Zampoñero", "Maestro Quenista", "Charanguista de Pucarani", "Bombo Legüero" };
        for (int m = 0; m < 4; m++)
        {
            float mx = -7.5f + m * 5.0f;
            CreateFestivalNpc(mainStageTransform, musicianNames[m], new Vector3(mx, 1.35f, 1.6f), 180f, musicianPonchos[m], new Color(0.92f, 0.45f, 0.15f), true);
        }
    }

    void BuildGiantFerrisWheelAndCarousel()
    {
        var ferrisRoot = new GameObject("Gran_Rueda_Feria_Pucarani").transform;
        ferrisRoot.SetParent(worldRoot, false);
        ferrisRoot.position = new Vector3(-54f, 0f, 16f);
        ferrisRoot.rotation = Quaternion.Euler(0f, 65f, 0f);

        Part(ferrisRoot, PrimitiveType.Cube, "Base_Noria", new Vector3(0f, 0.6f, 0f), new Vector3(16f, 1.2f, 8f), new Color(0.32f, 0.20f, 0.44f));
        RegisterPlazaObstacle(-54f, 16f, 13f, 13f);
        Part(ferrisRoot, PrimitiveType.Cylinder, "Pilar_Noria_Izq", new Vector3(-5f, 11f, -1.6f), new Vector3(0.75f, 11.5f, 0.75f), new Color(1f, 0.80f, 0.18f), new Vector3(0f, 0f, -22f));
        Part(ferrisRoot, PrimitiveType.Cylinder, "Pilar_Noria_Der", new Vector3(5f, 11f, -1.6f), new Vector3(0.75f, 11.5f, 0.75f), new Color(1f, 0.80f, 0.18f), new Vector3(0f, 0f, 22f));

        ferrisWheelRotor = new GameObject("Rotor_Noria_Giratoria").transform;
        ferrisWheelRotor.SetParent(ferrisRoot, false);
        ferrisWheelRotor.localPosition = new Vector3(0f, 20f, 0f);

        Color[] cabinCols =
        {
            new Color(1f, 0.24f, 0.48f), new Color(0.18f, 0.86f, 1f),
            new Color(1f, 0.84f, 0.14f), new Color(0.28f, 0.96f, 0.52f)
        };
        for (int i = 0; i < 8; i++)
        {
            float ang = i * 45f;
            float rad = ang * Mathf.Deg2Rad;
            Vector3 spokeDir = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f);
            Part(ferrisWheelRotor, PrimitiveType.Cube, "Rayo_" + i, spokeDir * 6.5f, new Vector3(13f, 0.28f, 0.28f), new Color(1f, 0.88f, 0.30f), new Vector3(0f, 0f, ang));
            Part(ferrisWheelRotor, PrimitiveType.Sphere, "Cabina_Luminosa_" + i, spokeDir * 12.8f, new Vector3(2.4f, 2.4f, 2.4f), cabinCols[i % cabinCols.Length]);
        }

        var carouselRoot = new GameObject("Gran_Carrusel_Andino").transform;
        carouselRoot.SetParent(worldRoot, false);
        carouselRoot.position = new Vector3(54f, 0f, 16f);

        Part(carouselRoot, PrimitiveType.Cylinder, "Plataforma_Carrusel", new Vector3(0f, 0.45f, 0f), new Vector3(16f, 0.45f, 16f), new Color(0.88f, 0.22f, 0.42f));
        RegisterPlazaObstacle(54f, 16f, 15.5f, 15.5f);
        Part(carouselRoot, PrimitiveType.Cylinder, "Eje_Central_Carrusel", new Vector3(0f, 4.5f, 0f), new Vector3(1.2f, 4.5f, 1.2f), new Color(1f, 0.84f, 0.20f));
        Part(carouselRoot, PrimitiveType.Cylinder, "Cupula_Carrusel", new Vector3(0f, 8.6f, 0f), new Vector3(17f, 0.8f, 17f), new Color(0.64f, 0.20f, 0.92f));

        carouselRotor = new GameObject("Rotor_Carrusel").transform;
        carouselRotor.SetParent(carouselRoot, false);
        carouselRotor.localPosition = new Vector3(0f, 1.2f, 0f);

        for (int c = 0; c < 6; c++)
        {
            float rad = (c * 60f) * Mathf.Deg2Rad;
            Vector3 p = new Vector3(Mathf.Cos(rad) * 5.8f, 1.5f, Mathf.Sin(rad) * 5.8f);
            Part(carouselRotor, PrimitiveType.Cylinder, "Barra_" + c, new Vector3(p.x, 3.0f, p.z), new Vector3(0.18f, 3.2f, 0.18f), new Color(1f, 0.90f, 0.35f));
            Part(carouselRotor, PrimitiveType.Capsule, "Corcel_Andino_" + c, p, new Vector3(0.9f, 1.1f, 1.6f), cabinCols[c % cabinCols.Length], new Vector3(90f, c * 60f + 90f, 0f));
        }
    }

    void BuildFestivePennantGarlands()
    {
        var garlandsRoot = new GameObject("Banderines_Festivos_Plaza").transform;
        garlandsRoot.SetParent(worldRoot, false);

        Color[] fiestaColors =
        {
            new Color(0.95f, 0.20f, 0.22f),
            new Color(1.00f, 0.78f, 0.12f),
            new Color(0.18f, 0.82f, 0.42f),
            new Color(0.16f, 0.68f, 0.98f),
            new Color(0.76f, 0.26f, 0.92f),
            new Color(1.00f, 0.48f, 0.14f)
        };

        float[] zRows = { -32f, -16f, 0f, 16f, 32f };
        for (int r = 0; r < zRows.Length; r++)
        {
            float z = zRows[r];
            for (int i = -5; i <= 5; i++)
            {
                float x = i * 7.5f;
                float sag = Mathf.Cos((i / 5f) * Mathf.PI * 0.5f) * 1.4f;
                float y = 8.4f - sag;
                Color col = fiestaColors[Mathf.Abs(i + r) % fiestaColors.Length];
                Part(garlandsRoot, PrimitiveType.Cube, "Banderin", new Vector3(x, y, z), new Vector3(0.95f, 0.65f, 0.12f), col, new Vector3(0f, 0f, 45f));
            }
        }
    }

    void BuildColonialFestivalPerimeter()
    {
        var perimRoot = new GameObject("Casonas_Y_Faroles_Fiesta").transform;
        perimRoot.SetParent(worldRoot, false);

        var adobeMat = RealisticEnvironmentGenerator.GetAdobeWallMaterial(new Color(0.88f, 0.72f, 0.52f), new Vector2(3f, 2f));
        var roofMat = RealisticEnvironmentGenerator.GetTerracottaRoofMaterial(new Vector2(4f, 3f));

        Vector3[] housePos =
        {
            new Vector3(-58f, 0f, -32f), new Vector3(-58f, 0f, -4f),
            new Vector3(58f, 0f, -32f),  new Vector3(58f, 0f, -4f),
            new Vector3(-34f, 0f, -54f), new Vector3(34f, 0f, -54f)
        };

        for (int i = 0; i < housePos.Length; i++)
        {
            var h = new GameObject("Casona_Festiva_" + (i + 1)).transform;
            h.SetParent(perimRoot, false);
            h.position = housePos[i];
            h.LookAt(new Vector3(0f, 0f, 0f));

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.transform.SetParent(h, false);
            body.transform.localPosition = new Vector3(0f, 3.0f, 0f);
            body.transform.localScale = new Vector3(14f, 6.0f, 9f);
            body.GetComponent<Renderer>().sharedMaterial = adobeMat;

            var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.transform.SetParent(h, false);
            roof.transform.localPosition = new Vector3(0f, 6.3f, 0f);
            roof.transform.localScale = new Vector3(15f, 0.7f, 10f);
            roof.GetComponent<Renderer>().sharedMaterial = roofMat;
            Destroy(roof.GetComponent<Collider>());

            Part(h, PrimitiveType.Cube, "Balcon_Festivo", new Vector3(0f, 3.6f, 4.7f), new Vector3(7.5f, 0.8f, 1.1f), new Color(0.42f, 0.26f, 0.14f));
            RegisterPlazaObstacle(housePos[i].x, housePos[i].z, 13.5f, 11.5f);
        }

        Vector3[] lampCoords =
        {
            new Vector3(-22f, 0f, -28f), new Vector3(22f, 0f, -28f),
            new Vector3(-22f, 0f, 0f),   new Vector3(22f, 0f, 0f),
            new Vector3(-22f, 0f, 28f),  new Vector3(22f, 0f, 28f)
        };
        for (int i = 0; i < lampCoords.Length; i++)
        {
            var l = new GameObject("Farol_Fiesta_" + (i + 1)).transform;
            l.SetParent(perimRoot, false);
            l.position = lampCoords[i];
            Part(l, PrimitiveType.Cylinder, "Poste Farol", new Vector3(0f, 2.8f, 0f), new Vector3(0.22f, 2.8f, 0.22f), new Color(0.18f, 0.18f, 0.20f));
            Part(l, PrimitiveType.Sphere, "Luminaria Calida", new Vector3(0f, 5.8f, 0f), new Vector3(0.85f, 0.85f, 0.85f), new Color(1f, 0.88f, 0.35f));
            RegisterPlazaObstacle(lampCoords[i].x, lampCoords[i].z, 0.8f, 0.8f);
        }
    }

    void BuildFestivalMinigameBooths()
    {
        booths.Clear();

        var defs = new[]
        {
            new
            {
                id = 0,
                title = "MINIJUEGO 1: EL SAPO DE LA SUERTE",
                subtitle = "¡Apunta dirección, regula la fuerza oscilante y lanza fichas a la Boca del Sapo Dorado!",
                npc = "Don Braulio (Maestro del Sapo)",
                pos = new Vector3(-34f, 0f, -18f),
                col = new Color(1.0f, 0.78f, 0.16f)
            },
            new
            {
                id = 1,
                title = "MINIJUEGO 2: ¡QUE VIVA LA FIESTA! (RITMO)",
                subtitle = "¡Sigue el compás de los caporales y presiona las notas musicales en el momento exacto!",
                npc = "Cholita Kantuta (Reina del Ritmo)",
                pos = new Vector3(-34f, 0f, 18f),
                col = new Color(0.95f, 0.22f, 0.62f)
            },
            new
            {
                id = 2,
                title = "MINIJUEGO 3: EL DESAFÍO DE LOS AROS",
                subtitle = "¡Calcula el arco de tiro y lanza los aros hacia las botellas de chicha y artesanías tradicionales!",
                npc = "Amauta Calixto (Maestro de Puntería)",
                pos = new Vector3(34f, 0f, -18f),
                col = new Color(0.18f, 0.82f, 1.0f)
            },
            new
            {
                id = 3,
                title = "MINIJUEGO 4: EL ECO DE LOS ANDES (MEMORIA)",
                subtitle = "¡Escucha y memoriza la melodía de las 4 zampoñas andinas y repite la secuencia de notas!",
                npc = "Músico Wari (Guardián de los Sikus)",
                pos = new Vector3(34f, 0f, 18f),
                col = new Color(0.24f, 0.92f, 0.48f)
            },
            new
            {
                id = 4,
                title = "DESAFÍO COOPERATIVO: LAS ANTORCHAS SAGRADAS",
                subtitle = "¡Tomen el fuego sagrado de la plaza y enciendan los 4 pebeteros antes de que se extinga la llama!",
                npc = "Caporal Fermín (Guardián del Fuego)",
                pos = new Vector3(0f, 0f, -4f),
                col = new Color(1.0f, 0.52f, 0.12f)
            },
            new
            {
                id = 5,
                title = "MINIJUEGO 5: LA PRUEBA DEL EKEKO (AGILIDAD)",
                subtitle = "¡Recolecta las miniaturas de la abundancia del Ekeko en la arena esquivando los torbellinos andinos!",
                npc = "Abuelo Ekeko (Dador de Fortuna)",
                pos = new Vector3(0f, 0f, 32f),
                col = new Color(0.72f, 0.28f, 1.0f)
            }
        };

        for (int i = 0; i < defs.Length; i++)
        {
            var d = defs[i];
            var bRoot = new GameObject($"Arena_Fiesta_{d.id + 1}_{d.title}").transform;
            bRoot.SetParent(worldRoot, false);
            bRoot.position = d.pos;

            // Plataforma de Arena 3D con empedrado y anillo luminoso temático
            var cobbleMat = RealisticEnvironmentGenerator.GetCobblestoneMaterial(new Vector2(3f, 3f));
            var woodMat = RealisticEnvironmentGenerator.GetWoodMaterial(new Vector2(1f, 2f));
            var aguayoRoofMat = RealisticEnvironmentGenerator.GetAguayoMaterial(d.col, new Vector2(2f, 2f));

            var plat = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            plat.name = "Plataforma Arena";
            plat.transform.SetParent(bRoot, false);
            plat.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            plat.transform.localScale = new Vector3(13.5f, 0.08f, 13.5f);
            plat.GetComponent<Renderer>().sharedMaterial = cobbleMat;
            Destroy(plat.GetComponent<Collider>());

            var ring = Part(bRoot, PrimitiveType.Cylinder, "Anillo Luminoso", new Vector3(0f, 0.12f, 0f), new Vector3(12.6f, 0.04f, 12.6f), d.col);

            // Puesto de Feria Tradicional: 4 postes de madera rústica y mesa de artesanías
            var postL1 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            postL1.name = "Poste_Madera_Feria_1";
            postL1.transform.SetParent(bRoot, false);
            postL1.transform.localPosition = new Vector3(-4.8f, 2.6f, -4.2f);
            postL1.transform.localScale = new Vector3(0.32f, 2.6f, 0.32f);
            postL1.GetComponent<Renderer>().sharedMaterial = woodMat;
            Destroy(postL1.GetComponent<Collider>());

            var postR1 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            postR1.name = "Poste_Madera_Feria_2";
            postR1.transform.SetParent(bRoot, false);
            postR1.transform.localPosition = new Vector3(4.8f, 2.6f, -4.2f);
            postR1.transform.localScale = new Vector3(0.32f, 2.6f, 0.32f);
            postR1.GetComponent<Renderer>().sharedMaterial = woodMat;
            Destroy(postR1.GetComponent<Collider>());

            // Mostrador artesanal de madera
            var counter = GameObject.CreatePrimitive(PrimitiveType.Cube);
            counter.name = "Mostrador_Feria";
            counter.transform.SetParent(bRoot, false);
            counter.transform.localPosition = new Vector3(0f, 1.1f, -4.2f);
            counter.transform.localScale = new Vector3(7.8f, 1.1f, 1.4f);
            counter.GetComponent<Renderer>().sharedMaterial = woodMat;
            Destroy(counter.GetComponent<Collider>());

            // Toldo de Aguayo tejido tradicional
            var awning = GameObject.CreatePrimitive(PrimitiveType.Cube);
            awning.name = "Toldo_Aguayo_Feria";
            awning.transform.SetParent(bRoot, false);
            awning.transform.localPosition = new Vector3(0f, 5.2f, -4.0f);
            awning.transform.localScale = new Vector3(10.5f, 0.35f, 3.2f);
            awning.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
            awning.GetComponent<Renderer>().sharedMaterial = aguayoRoofMat;
            Destroy(awning.GetComponent<Collider>());

            // Linterna festiva cálida bajo el toldo
            Part(bRoot, PrimitiveType.Sphere, "Luminaria_Puesto", new Vector3(0f, 4.4f, -4.0f), Vector3.one * 0.65f, new Color(1f, 0.88f, 0.40f));

            // Utilería cultural 3D específica para cada uno de los 6 desafíos
            if (d.id == 0) // El Sapo de la Suerte
            {
                Part(bRoot, PrimitiveType.Cube, "Cajon_Sapo", new Vector3(0f, 1.85f, -4.2f), new Vector3(2.2f, 0.4f, 1.2f), new Color(0.38f, 0.22f, 0.12f));
                Part(bRoot, PrimitiveType.Sphere, "Sapo_Dorado_Cuerpo", new Vector3(0f, 2.2f, -4.2f), new Vector3(0.6f, 0.45f, 0.7f), new Color(1f, 0.85f, 0.22f));
                Part(bRoot, PrimitiveType.Cube, "Boca_Sapo", new Vector3(0f, 2.28f, -3.9f), new Vector3(0.35f, 0.12f, 0.15f), new Color(0.12f, 0.10f, 0.08f));
            }
            else if (d.id == 1) // ¡Que Viva la Fiesta! (Ritmo / Caporales)
            {
                Part(bRoot, PrimitiveType.Cylinder, "Bombo_Leguero", new Vector3(0f, 1.95f, -4.2f), new Vector3(0.9f, 0.7f, 0.9f), new Color(0.55f, 0.35f, 0.20f), new Vector3(90f, 0f, 0f));
                Part(bRoot, PrimitiveType.Cylinder, "Parche_Bombo", new Vector3(0f, 1.95f, -3.8f), new Vector3(0.85f, 0.05f, 0.85f), new Color(0.92f, 0.88f, 0.78f), new Vector3(90f, 0f, 0f));
            }
            else if (d.id == 2) // El Desafío de los Aros
            {
                Part(bRoot, PrimitiveType.Cylinder, "Botella_Chicha_1", new Vector3(-1.2f, 1.95f, -4.2f), new Vector3(0.22f, 0.65f, 0.22f), new Color(0.75f, 0.40f, 0.20f));
                Part(bRoot, PrimitiveType.Cylinder, "Botella_Chicha_2", new Vector3(0f, 1.95f, -4.2f), new Vector3(0.25f, 0.75f, 0.25f), new Color(0.25f, 0.65f, 0.35f));
                Part(bRoot, PrimitiveType.Cylinder, "Botella_Chicha_3", new Vector3(1.2f, 1.95f, -4.2f), new Vector3(0.22f, 0.65f, 0.22f), new Color(0.85f, 0.55f, 0.25f));
                Part(bRoot, PrimitiveType.Cylinder, "Aro_Dorado_Muestra", new Vector3(0f, 2.05f, -4.2f), new Vector3(0.6f, 0.04f, 0.6f), new Color(1f, 0.85f, 0.20f));
            }
            else if (d.id == 3) // El Eco de los Andes (Memoria / Zampoñas)
            {
                for (int zIdx = 0; zIdx < 4; zIdx++)
                {
                    float zx = -1.2f + zIdx * 0.8f;
                    float zh = 0.5f + zIdx * 0.2f;
                    Part(bRoot, PrimitiveType.Cylinder, "Siku_" + zIdx, new Vector3(zx, 1.7f + zh * 0.5f, -4.2f), new Vector3(0.12f, zh * 0.5f, 0.12f), new Color(0.92f, 0.78f, 0.45f));
                }
            }
            else if (d.id == 4) // Las Antorchas Sagradas (Cooperativo)
            {
                Part(bRoot, PrimitiveType.Cylinder, "Pebetero_Piedra", new Vector3(0f, 1.8f, -4.2f), new Vector3(1.1f, 0.45f, 1.1f), new Color(0.45f, 0.42f, 0.38f));
                Part(bRoot, PrimitiveType.Sphere, "Fuego_Sagrado", new Vector3(0f, 2.25f, -4.2f), new Vector3(0.65f, 0.85f, 0.65f), new Color(1f, 0.55f, 0.10f));
            }
            else if (d.id == 5) // La Prueba del Ekeko
            {
                Part(bRoot, PrimitiveType.Cube, "Altar_Ekeko", new Vector3(0f, 1.85f, -4.2f), new Vector3(1.8f, 0.4f, 1.1f), new Color(0.42f, 0.26f, 0.15f));
                Part(bRoot, PrimitiveType.Sphere, "Bolsita_Cereal_1", new Vector3(-0.6f, 2.15f, -4.2f), Vector3.one * 0.28f, new Color(0.85f, 0.75f, 0.55f));
                Part(bRoot, PrimitiveType.Sphere, "Bolsita_Cereal_2", new Vector3(0.6f, 2.15f, -4.2f), Vector3.one * 0.28f, new Color(0.88f, 0.35f, 0.25f));
                Part(bRoot, PrimitiveType.Sphere, "Figura_Ekeko_Mini", new Vector3(0f, 2.25f, -4.2f), new Vector3(0.45f, 0.55f, 0.35f), new Color(0.95f, 0.82f, 0.25f));
            }

            // Registrar pilares sólidos del portal y anfitrión en la plaza
            RegisterPlazaObstacle(d.pos.x - 4.8f, d.pos.z - 4.2f, 1.1f, 1.1f);
            RegisterPlazaObstacle(d.pos.x + 4.8f, d.pos.z - 4.2f, 1.1f, 1.1f);
            RegisterPlazaObstacle(d.pos.x, d.pos.z - 5.2f, 1.1f, 1.1f);

            CreateFestivalNpc(bRoot, d.npc, new Vector3(0f, 0.15f, -5.2f), 0f, d.col, new Color(1f, 0.88f, 0.32f), false);

            booths.Add(new FestivalBooth
            {
                boothId = d.id,
                title = d.title,
                subtitle = d.subtitle,
                hostNpcName = d.npc,
                worldPos = d.pos,
                themeColor = d.col,
                root = bRoot,
                ringIndicator = ring,
                completedByP1 = false,
                completedByP2 = false,
                bestScoreP1 = 0,
                bestScoreP2 = 0
            });
        }
    }

    void BuildOptionalBicycleRack()
    {
        bikeRackTransform = new GameObject("Estacionamiento_Bicicletas_Transporte_Opcional").transform;
        bikeRackTransform.SetParent(worldRoot, false);
        bikeRackTransform.position = new Vector3(-16f, 0f, -42f);

        Part(bikeRackTransform, PrimitiveType.Cube, "Base Estacionamiento", new Vector3(0f, 0.1f, 0f), new Vector3(7.5f, 0.2f, 3.2f), new Color(0.35f, 0.32f, 0.28f));
        Part(bikeRackTransform, PrimitiveType.Cube, "Barra Soporte", new Vector3(0f, 0.85f, 0f), new Vector3(6.8f, 0.15f, 0.15f), new Color(0.85f, 0.72f, 0.22f));
        RegisterPlazaObstacle(-16f, -42f, 7.2f, 2.8f);
    }

    void BuildFestivalCrowdAndDancers()
    {
        townspeople.Clear();
        Vector3[] crowdCoords =
        {
            new Vector3(-12f, 0f, 40f), new Vector3(12f, 0f, 40f),
            new Vector3(-20f, 0f, 28f), new Vector3(20f, 0f, 28f),
            new Vector3(-22f, 0f, -4f), new Vector3(22f, 0f, -4f),
            new Vector3(-14f, 0f, -26f), new Vector3(14f, 0f, -26f),
            new Vector3(-46f, 0f, 0f),  new Vector3(46f, 0f, 0f)
        };
        Color[] crowdColors =
        {
            new Color(0.92f, 0.26f, 0.38f),
            new Color(0.22f, 0.68f, 0.92f),
            new Color(0.95f, 0.76f, 0.18f),
            new Color(0.28f, 0.82f, 0.44f),
            new Color(0.74f, 0.32f, 0.90f)
        };

        for (int i = 0; i < crowdCoords.Length; i++)
        {
            Color c = crowdColors[i % crowdColors.Length];
            CreateFestivalNpc(worldRoot, "Público Festivo " + (i + 1), crowdCoords[i], i * 36f, c, new Color(0.95f, 0.85f, 0.40f), false);
        }
    }

    Transform CreateFestivalNpc(Transform parent, string name, Vector3 localPos, float yaw, Color ponchoCol, Color hatCol, bool isMusician)
    {
        var npc = new GameObject(name).transform;
        npc.SetParent(parent, false);
        npc.localPosition = localPos;
        npc.localRotation = Quaternion.Euler(0f, yaw, 0f);

        // Botas de cuero y pantalones
        Part(npc, PrimitiveType.Cube, "Botas", new Vector3(0f, 0.20f, 0f), new Vector3(0.55f, 0.38f, 0.45f), new Color(0.24f, 0.16f, 0.10f));
        Part(npc, PrimitiveType.Cylinder, "Piernas", new Vector3(0f, 0.65f, 0f), new Vector3(0.42f, 0.50f, 0.32f), new Color(0.18f, 0.16f, 0.14f));

        // Poncho Andino con tejido de aguayo
        var poncho = GameObject.CreatePrimitive(PrimitiveType.Cube);
        poncho.name = "Poncho_Andino_NPC";
        poncho.transform.SetParent(npc, false);
        poncho.transform.localPosition = new Vector3(0f, 1.35f, 0f);
        poncho.transform.localScale = new Vector3(0.98f, 0.92f, 0.64f);
        poncho.GetComponent<Renderer>().sharedMaterial = RealisticEnvironmentGenerator.GetAguayoMaterial(ponchoCol, new Vector2(1f, 1f));
        Destroy(poncho.GetComponent<Collider>());

        // Cabeza con piel andina cálida
        Color skinCol = new Color(0.76f, 0.52f, 0.36f);
        Part(npc, PrimitiveType.Sphere, "Cabeza", new Vector3(0f, 2.15f, 0f), Vector3.one * 0.46f, skinCol);

        // Sombrero tradicional andino / Bombín paceño
        Part(npc, PrimitiveType.Cylinder, "Ala_Sombrero", new Vector3(0f, 2.38f, 0f), new Vector3(0.78f, 0.08f, 0.78f), hatCol);
        Part(npc, PrimitiveType.Cylinder, "Copa_Sombrero", new Vector3(0f, 2.56f, 0f), new Vector3(0.52f, 0.28f, 0.52f), hatCol);

        // Instrumento musical tradicional para los integrantes de la comparsa
        if (isMusician)
        {
            // Zampoña andina de caña de bambú
            Part(npc, PrimitiveType.Cube, "Zamponea_Andina", new Vector3(0.14f, 1.45f, 0.36f), new Vector3(0.38f, 0.52f, 0.08f), new Color(0.88f, 0.72f, 0.38f));
            Part(npc, PrimitiveType.Cube, "Hilo_Aguayo_Zamponea", new Vector3(0.14f, 1.50f, 0.38f), new Vector3(0.40f, 0.08f, 0.10f), new Color(0.95f, 0.22f, 0.25f));
        }

        // Si es Padre Justino: vestimenta sacerdotal con estola litúrgica morada y cruz pectoral dorada
        if (name.Contains("Padre Justino"))
        {
            Part(npc, PrimitiveType.Cube, "Estola_Liturgica", new Vector3(0f, 1.25f, 0.33f), new Vector3(0.32f, 0.92f, 0.06f), new Color(0.52f, 0.12f, 0.65f));
            Part(npc, PrimitiveType.Cube, "Cruz_Pectoral_V", new Vector3(0f, 1.15f, 0.37f), new Vector3(0.06f, 0.26f, 0.04f), new Color(1f, 0.85f, 0.18f));
            Part(npc, PrimitiveType.Cube, "Cruz_Pectoral_H", new Vector3(0f, 1.22f, 0.37f), new Vector3(0.20f, 0.06f, 0.04f), new Color(1f, 0.85f, 0.18f));
        }

        townspeople.Add(new AnimatedTownsperson
        {
            root = npc,
            basePos = npc.localPosition,
            bobSpeed = isMusician ? 4.5f : 2.8f,
            phase = localPos.x * 0.5f + localPos.z * 0.3f,
            isMusician = isMusician
        });

        return npc;
    }

    void BuildFestivalCollectibles()
    {
        collectibles.Clear();
        Vector3[] coinSpots =
        {
            new Vector3(-18f, 0.9f, -18f), new Vector3(18f, 0.9f, -18f),
            new Vector3(-18f, 0.9f, 18f),  new Vector3(18f, 0.9f, 18f),
            new Vector3(-44f, 0.9f, -18f), new Vector3(44f, 0.9f, -18f),
            new Vector3(-44f, 0.9f, 18f),  new Vector3(44f, 0.9f, 18f),
            new Vector3(-10f, 0.9f, 22f),  new Vector3(10f, 0.9f, 22f),
            new Vector3(-8f, 0.9f, -32f),  new Vector3(8f, 0.9f, -32f)
        };

        for (int i = 0; i < coinSpots.Length; i++)
        {
            bool isStar = (i % 4 == 0);
            PointRewardType rt = isStar ? PointRewardType.Estrella : PointRewardType.MonedaEspecial;
            int pts = isStar ? 40 : 15;
            string lbl = isStar ? "Estrella de la Fiesta de Pucarani" : "Ficha Dorada de Feria";
            string uid = $"L3_Fiesta_Col_{i}";

            if (PersistentGameManager.Instance.IsCollectibleAlreadyTaken(uid)) continue;

            var go = GameObject.CreatePrimitive(isStar ? PrimitiveType.Sphere : PrimitiveType.Cylinder);
            go.name = lbl;
            go.transform.SetParent(worldRoot, false);
            go.transform.position = coinSpots[i];
            go.transform.localScale = isStar ? Vector3.one * 0.78f : new Vector3(0.72f, 0.08f, 0.72f);
            if (!isStar) go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Destroy(go.GetComponent<Collider>());

            Color col = isStar ? new Color(0.28f, 0.95f, 1f) : new Color(1f, 0.84f, 0.14f);
            go.GetComponent<Renderer>().sharedMaterial = new Material(RealisticEnvironmentGenerator.LitShader) { color = col };

            collectibles.Add(new FiestaCollectible
            {
                uniqueId = uid,
                rewardType = rt,
                label = lbl,
                points = pts,
                transform = go.transform,
                basePos = coinSpots[i]
            });
        }
    }

    // =========================================================================================
    // CONFIGURACIÓN DE LOS 2 PARTICIPANTES CON SUS DOS CÁMARAS INDEPENDIENTES
    // =========================================================================================
    void SetupFestivalParticipants()
    {
        GameObject walkPrefab = null;
#if UNITY_EDITOR
        walkPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(WalkCharacterFbxPath);
        if (walkPrefab == null)
            walkPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(AltCharacterFbxPath);

        if (walkPrefab != null)
        {
            string path = UnityEditor.AssetDatabase.GetAssetPath(walkPrefab);
            foreach (var asset in UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    sharedWalkClip = clip;
                    break;
                }
            }
        }
#endif
        participants.Clear();

        var p1 = CreateParticipant(0, "HELEUTERIO (J1 · WASD + ESPACIO)", "Heleuterio", new Vector3(-5f, 0f, -34f), walkPrefab, new Color(0.16f, 0.56f, 0.98f));
        participants.Add(p1);

        var p2 = CreateParticipant(1, "SILVERIO (J2 · FLECHAS + ENTER)", "Silverio", new Vector3(5f, 0f, -34f), walkPrefab, new Color(0.96f, 0.28f, 0.22f));
        participants.Add(p2);

        ConfigureTwoPlayerCameras();
    }

    FestivalParticipant CreateParticipant(int idx, string label, string compName, Vector3 startPos, GameObject walkPrefab, Color accent)
    {
        var root = new GameObject($"Participante_Fiesta_{compName}").transform;
        root.SetParent(worldRoot, false);
        root.position = startPos;

        var fp = new FestivalParticipant
        {
            playerIndex = idx,
            label = label,
            competitorName = compName,
            root = root,
            worldPos = startPos,
            verticalY = 0f,
            verticalVel = 0f,
            headingYaw = 0f,
            moveSpeed = 0f,
            mountedOnOptionalBike = false
        };

        if (walkPrefab != null)
        {
            var inst = Instantiate(walkPrefab, root);
            inst.name = "Modelo_Caminando_" + compName;
            fp.visualModel = inst.transform;
            fp.visualModel.localPosition = Vector3.zero;
            fp.visualModel.localRotation = Quaternion.identity;

            foreach (var col in fp.visualModel.GetComponentsInChildren<Collider>()) Destroy(col);
            RealisticEnvironmentGenerator.UpgradeCharacterMaterialsRealistic(fp.visualModel, accent);
            RealisticEnvironmentGenerator.NormalizeCharacterHeight(fp.visualModel, 2.35f);

            // Chullo andino tradicional añadido sobre la cabeza del personaje 3D
            var chullo = new GameObject("Chullo_Andino_Festivo").transform;
            chullo.SetParent(fp.visualModel, false);
            chullo.localPosition = new Vector3(0f, 2.42f, 0f);
            Part(chullo, PrimitiveType.Cylinder, "Base_Chullo", Vector3.zero, new Vector3(0.52f, 0.22f, 0.52f), accent);
            Part(chullo, PrimitiveType.Sphere, "Pompon_Chullo", new Vector3(0f, 0.22f, 0f), Vector3.one * 0.24f, new Color(1f, 0.88f, 0.25f));
            Part(chullo, PrimitiveType.Cube, "Orejera_Izq", new Vector3(-0.25f, -0.15f, 0f), new Vector3(0.12f, 0.28f, 0.24f), accent);
            Part(chullo, PrimitiveType.Cube, "Orejera_Der", new Vector3(0.25f, -0.15f, 0f), new Vector3(0.12f, 0.28f, 0.24f), accent);

            if (sharedWalkClip != null)
            {
                var animator = fp.visualModel.GetComponent<Animator>();
                if (animator == null) animator = fp.visualModel.gameObject.AddComponent<Animator>();
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                fp.graph = PlayableGraph.Create("Fiesta_Walk_" + compName);
                fp.graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                var output = AnimationPlayableOutput.Create(fp.graph, "Animation", animator);
                fp.walkPlayable = AnimationClipPlayable.Create(fp.graph, sharedWalkClip);
                output.SetSourcePlayable(fp.walkPlayable);
                fp.graph.Play();
            }
        }
        else
        {
            // Modelo humanoide estilizado 3D con vestimenta tradicional andina (poncho de aguayo y chullo)
            var avatar = new GameObject("Avatar_Andino_Estilizado_" + compName).transform;
            avatar.SetParent(root, false);

            var aguayoMat = RealisticEnvironmentGenerator.GetAguayoMaterial(accent, new Vector2(1f, 1f));
            var skinCol = new Color(0.78f, 0.54f, 0.38f);
            var pantsCol = new Color(0.16f, 0.14f, 0.12f);
            var bootsCol = new Color(0.28f, 0.18f, 0.10f);

            // Botas de cuero
            Part(avatar, PrimitiveType.Cube, "Bota_Izq", new Vector3(-0.22f, 0.18f, 0.04f), new Vector3(0.22f, 0.35f, 0.38f), bootsCol);
            Part(avatar, PrimitiveType.Cube, "Bota_Der", new Vector3(0.22f, 0.18f, 0.04f), new Vector3(0.22f, 0.35f, 0.38f), bootsCol);

            // Pantalones de lana
            Part(avatar, PrimitiveType.Cylinder, "Pierna_Izq", new Vector3(-0.22f, 0.65f, 0f), new Vector3(0.20f, 0.45f, 0.20f), pantsCol);
            Part(avatar, PrimitiveType.Cylinder, "Pierna_Der", new Vector3(0.22f, 0.65f, 0f), new Vector3(0.20f, 0.45f, 0.20f), pantsCol);

            // Poncho Andino con tejido de aguayo
            var poncho = GameObject.CreatePrimitive(PrimitiveType.Cube);
            poncho.name = "Poncho_Andino";
            poncho.transform.SetParent(avatar, false);
            poncho.transform.localPosition = new Vector3(0f, 1.45f, 0f);
            poncho.transform.localScale = new Vector3(1.10f, 0.95f, 0.72f);
            poncho.GetComponent<Renderer>().sharedMaterial = aguayoMat;
            Destroy(poncho.GetComponent<Collider>());

            // Franja ceremonial cruzada
            Part(avatar, PrimitiveType.Cube, "Franja_Aguayo", new Vector3(0f, 1.48f, 0f), new Vector3(1.14f, 0.18f, 0.76f), new Color(1f, 0.84f, 0.18f));

            // Brazos y manos
            Part(avatar, PrimitiveType.Cylinder, "Brazo_Izq", new Vector3(-0.62f, 1.35f, 0f), new Vector3(0.16f, 0.42f, 0.16f), accent, new Vector3(0f, 0f, 15f));
            Part(avatar, PrimitiveType.Cylinder, "Brazo_Der", new Vector3(0.62f, 1.35f, 0f), new Vector3(0.16f, 0.42f, 0.16f), accent, new Vector3(0f, 0f, -15f));
            Part(avatar, PrimitiveType.Sphere, "Mano_Izq", new Vector3(-0.72f, 0.88f, 0f), Vector3.one * 0.18f, skinCol);
            Part(avatar, PrimitiveType.Sphere, "Mano_Der", new Vector3(0.72f, 0.88f, 0f), Vector3.one * 0.18f, skinCol);

            // Cabeza y rostro
            Part(avatar, PrimitiveType.Sphere, "Cabeza", new Vector3(0f, 2.22f, 0f), Vector3.one * 0.46f, skinCol);

            // Chullo Andino tejido con orejeras y pompón
            Part(avatar, PrimitiveType.Cylinder, "Cuerpo_Chullo", new Vector3(0f, 2.44f, 0f), new Vector3(0.50f, 0.20f, 0.50f), accent);
            Part(avatar, PrimitiveType.Sphere, "Pompon_Chullo", new Vector3(0f, 2.68f, 0f), Vector3.one * 0.22f, new Color(1f, 0.88f, 0.25f));
            Part(avatar, PrimitiveType.Cube, "Orejera_Izq", new Vector3(-0.24f, 2.30f, 0f), new Vector3(0.10f, 0.24f, 0.20f), accent);
            Part(avatar, PrimitiveType.Cube, "Orejera_Der", new Vector3(0.24f, 2.30f, 0f), new Vector3(0.10f, 0.24f, 0.20f), accent);

            fp.visualModel = avatar;
        }

        // Corona Dorada sobre la cabeza (visible cuando el jugador porta la Corona Real en el Minijuego Final)
        var crown = new GameObject("Corona_Real_Portada").transform;
        crown.SetParent(root, false);
        crown.localPosition = new Vector3(0f, 2.85f, 0f);
        Part(crown, PrimitiveType.Cylinder, "Aro_Corona", Vector3.zero, new Vector3(0.72f, 0.16f, 0.72f), new Color(1f, 0.84f, 0.12f));
        Part(crown, PrimitiveType.Sphere, "Joya_Corona", new Vector3(0f, 0.22f, 0f), Vector3.one * 0.36f, new Color(1f, 0.20f, 0.55f));
        crown.gameObject.SetActive(false);
        fp.crownVisual = crown;

        // Antorcha Sagrada (visible cuando el jugador porta el fuego en el Minijuego Cooperativo)
        var torch = new GameObject("Antorcha_Sagrada_Portada").transform;
        torch.SetParent(root, false);
        torch.localPosition = new Vector3(0.55f, 1.65f, 0.45f);
        Part(torch, PrimitiveType.Cylinder, "Mango_Antorcha", Vector3.zero, new Vector3(0.12f, 0.45f, 0.12f), new Color(0.45f, 0.28f, 0.14f));
        Part(torch, PrimitiveType.Sphere, "Llama_Viva", new Vector3(0f, 0.55f, 0f), new Vector3(0.45f, 0.65f, 0.45f), new Color(1f, 0.62f, 0.10f));
        torch.gameObject.SetActive(false);
        fp.torchFlameVisual = torch;

        // Bicicleta opcional secundaria
        var bikeVis = new GameObject("Bicicleta_Opcional_Transporte").transform;
        bikeVis.SetParent(root, false);
        Part(bikeVis, PrimitiveType.Cylinder, "Rueda_T", new Vector3(0f, 0.45f, -0.8f), new Vector3(0.85f, 0.06f, 0.85f), new Color(0.14f, 0.14f, 0.14f), new Vector3(0f, 0f, 90f));
        Part(bikeVis, PrimitiveType.Cylinder, "Rueda_D", new Vector3(0f, 0.45f, 0.8f), new Vector3(0.85f, 0.06f, 0.85f), new Color(0.14f, 0.14f, 0.14f), new Vector3(0f, 0f, 90f));
        Part(bikeVis, PrimitiveType.Cube, "Cuadro", new Vector3(0f, 0.78f, 0f), new Vector3(0.10f, 0.10f, 1.45f), accent);
        bikeVis.gameObject.SetActive(false);
        fp.bikeVisual = bikeVis;

        // Flecha guía sobre el personaje
        var arrow = new GameObject("Flecha_Guia_Puestos").transform;
        arrow.SetParent(root, false);
        arrow.localPosition = new Vector3(0f, 3.35f, 0f);
        Part(arrow, PrimitiveType.Cube, "Astil", Vector3.zero, new Vector3(0.16f, 0.08f, 0.65f), new Color(1f, 0.86f, 0.18f));
        Part(arrow, PrimitiveType.Cube, "PuntaIzq", new Vector3(-0.14f, 0f, 0.25f), new Vector3(0.32f, 0.08f, 0.12f), new Color(0.24f, 0.98f, 0.54f), new Vector3(0f, 38f, 0f));
        Part(arrow, PrimitiveType.Cube, "PuntaDer", new Vector3(0.14f, 0f, 0.25f), new Vector3(0.32f, 0.08f, 0.12f), new Color(0.24f, 0.98f, 0.54f), new Vector3(0f, -38f, 0f));
        fp.guideArrow = arrow;

        return fp;
    }

    /// <summary>
    /// Configura SIEMPRE DOS CÁMARAS INDEPENDIENTES (Cámara 1 Izquierda para Heleuterio J1 y Cámara 2 Derecha para Silverio J2)
    /// para que cada jugador tenga su propia vista 3D tanto explorando la kermés como dentro de cada minijuego 3D.
    /// </summary>
    void ConfigureTwoPlayerCameras()
    {
        if (participants.Count < 2) return;

        var cam1 = Camera.main;
        if (cam1 == null)
        {
            cam1 = new GameObject("Main Camera").AddComponent<Camera>();
            cam1.tag = "MainCamera";
            cam1.gameObject.AddComponent<AudioListener>();
        }
        cam1.clearFlags = CameraClearFlags.SolidColor;
        cam1.backgroundColor = new Color(0.08f, 0.04f, 0.18f, 1f);
        participants[0].cam = cam1;

        var cam2Obj = GameObject.Find("Camara_Jugador2_Fiesta");
        Camera cam2 = cam2Obj != null ? cam2Obj.GetComponent<Camera>() : null;
        if (cam2 == null)
        {
            cam2Obj = new GameObject("Camara_Jugador2_Fiesta");
            cam2 = cam2Obj.AddComponent<Camera>();
        }
        cam2.clearFlags = CameraClearFlags.SolidColor;
        cam2.backgroundColor = new Color(0.08f, 0.04f, 0.18f, 1f);
        participants[1].cam = cam2;

        if (currentMode == FiestaGameMode.Individual_1J)
        {
            cam1.rect = new Rect(0f, 0f, 1f, 1f);
            cam1.fieldOfView = 58f;
            cam2.gameObject.SetActive(false);
        }
        else
        {
            // Dos cámaras activas en todo momento: Izquierda (J1 Heleuterio) y Derecha (J2 Silverio)
            cam1.rect = new Rect(0f, 0f, 0.5f, 1f);
            cam1.fieldOfView = 58f;

            cam2.gameObject.SetActive(true);
            cam2.rect = new Rect(0.5f, 0f, 0.5f, 1f);
            cam2.fieldOfView = 58f;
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

    // =========================================================================================
    // BUCLE PRINCIPAL: MOVIMIENTO 3D + SALTO + IMPULSO EN AMBAS CÁMARAS Y ARENAS 3D
    // =========================================================================================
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

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            if (minigameActive)
            {
                CompleteActiveFestivalMinigame();
                return;
            }
            paused = !paused;
            Time.timeScale = paused ? 0f : 1f;
            return;
        }
        if (paused) return;

        float dt = Time.deltaTime;
        statusTimer = Mathf.Max(0f, statusTimer - dt);

        // Atajos directos 1..6 para iniciar cualquiera de las 6 Arenas 3D
        if (keyboard.digit1Key.wasPressedThisFrame) { Start3DMinigameArena(booths[0]); return; }
        if (keyboard.digit2Key.wasPressedThisFrame) { Start3DMinigameArena(booths[1]); return; }
        if (keyboard.digit3Key.wasPressedThisFrame) { Start3DMinigameArena(booths[2]); return; }
        if (keyboard.digit4Key.wasPressedThisFrame) { Start3DMinigameArena(booths[3]); return; }
        if (keyboard.cKey.wasPressedThisFrame)      { Start3DMinigameArena(booths[4]); return; }
        if (keyboard.digit5Key.wasPressedThisFrame) { Start3DMinigameArena(booths[5]); return; }

        // Ambos jugadores se mueven, saltan e impulsan en 3D en todo momento (con su propia cámara)
        UpdateParticipant3DMovementAndCamera(participants[0], keyboard, dt, true);
        if (currentMode != FiestaGameMode.Individual_1J)
        {
            UpdateParticipant3DMovementAndCamera(participants[1], keyboard, dt, false);
        }

        UpdateAnimatedCrowdAndCollectibles(dt);
        UpdateFestiveAttractionsAndFireworks(dt);

        if (minigameActive)
        {
            UpdateActive3DMinigameWorld(dt);
        }
        else
        {
            CheckProximityToBoothsAndStage(keyboard);
        }
    }

    void UpdateParticipant3DMovementAndCamera(FestivalParticipant fp, Keyboard keyboard, float dt, bool isPlayerOne)
    {
        float turn = 0f;
        float forward = 0f;
        bool jumpPressed = false;
        bool dashPressed = false;
        bool toggleBikePressed = false;

        if (currentMode == FiestaGameMode.Individual_1J && isPlayerOne)
        {
            turn = (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? -1f : 0f) +
                   (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1f : 0f);
            forward = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1f : 0f) -
                      (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 0.65f : 0f);
            jumpPressed = keyboard.spaceKey.wasPressedThisFrame;
            dashPressed = keyboard.leftShiftKey.wasPressedThisFrame || keyboard.rightShiftKey.wasPressedThisFrame;
            toggleBikePressed = keyboard.bKey.wasPressedThisFrame;
        }
        else if (isPlayerOne)
        {
            turn = (keyboard.aKey.isPressed ? -1f : 0f) + (keyboard.dKey.isPressed ? 1f : 0f);
            forward = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 0.65f : 0f);
            jumpPressed = keyboard.spaceKey.wasPressedThisFrame;
            dashPressed = keyboard.leftShiftKey.wasPressedThisFrame;
            toggleBikePressed = keyboard.bKey.wasPressedThisFrame;
        }
        else
        {
            turn = (keyboard.leftArrowKey.isPressed ? -1f : 0f) + (keyboard.rightArrowKey.isPressed ? 1f : 0f);
            forward = (keyboard.upArrowKey.isPressed ? 1f : 0f) - (keyboard.downArrowKey.isPressed ? 0.65f : 0f);
            jumpPressed = keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.numpad0Key.wasPressedThisFrame;
            dashPressed = keyboard.rightShiftKey.wasPressedThisFrame;
            toggleBikePressed = keyboard.mKey.wasPressedThisFrame;
        }

        if (!minigameActive && toggleBikePressed)
        {
            fp.mountedOnOptionalBike = !fp.mountedOnOptionalBike;
            if (fp.bikeVisual != null) fp.bikeVisual.gameObject.SetActive(fp.mountedOnOptionalBike);
            AndeanAudioSystem.Instance?.PlayBikeBell();
        }

        fp.dashCooldown = Mathf.Max(0f, fp.dashCooldown - dt);
        fp.dashTimer = Mathf.Max(0f, fp.dashTimer - dt);
        fp.hitStunTimer = Mathf.Max(0f, fp.hitStunTimer - dt);

        if (dashPressed && fp.dashCooldown <= 0f)
        {
            fp.dashTimer = 0.38f;
            fp.dashCooldown = 1.25f;
            AndeanAudioSystem.Instance?.PlayJumpSound();
        }

        // Salto físico en 3D (para esquivar el Reloj de Fuego, saltar en el Puente de Cristal o atrapar Piñatas altas)
        float groundHeight = GetGroundHeightForParticipant(fp);
        if (jumpPressed && fp.verticalY <= groundHeight + 0.08f)
        {
            fp.verticalVel = 9.8f;
            AndeanAudioSystem.Instance?.PlayJumpSound();
        }

        fp.verticalVel -= 22.5f * dt;
        fp.verticalY += fp.verticalVel * dt;
        if (fp.verticalY <= groundHeight)
        {
            fp.verticalY = groundHeight;
            fp.verticalVel = 0f;
        }

        fp.headingYaw += turn * 125f * dt;
        float topSpeed = fp.mountedOnOptionalBike ? 15.5f : 11.2f;
        if (fp.dashTimer > 0f) topSpeed *= 1.65f;
        if (fp.hitStunTimer > 0f) topSpeed *= 0.45f;

        fp.moveSpeed = Mathf.MoveTowards(fp.moveSpeed, forward * topSpeed, 34f * dt);

        Vector3 moveDir = Quaternion.Euler(0f, fp.headingYaw, 0f) * Vector3.forward;
        fp.worldPos += moveDir * (fp.moveSpeed * dt);

        // Limitar posición a la Arena 3D activa o a la Plaza General y resolver colisiones sólidas contra muros/casas
        ConstrainParticipantPosition(fp);
        ResolveParticipantSolidCollisions(fp, 0.72f);
        fp.worldPos.y = fp.verticalY;

        fp.root.position = fp.worldPos;
        fp.root.rotation = Quaternion.Euler(0f, fp.headingYaw, 0f);

        if (fp.walkPlayable.IsValid() && sharedWalkClip != null && sharedWalkClip.length > 0.05f)
        {
            double t = fp.walkPlayable.GetTime();
            if (t >= sharedWalkClip.length) fp.walkPlayable.SetTime(t % sharedWalkClip.length);
            fp.walkPlayable.SetSpeed(Mathf.Abs(fp.moveSpeed) > 0.25f ? Mathf.Lerp(0.85f, 1.75f, Mathf.Abs(fp.moveSpeed) / 12f) : 0f);
        }

        // Actualizar flecha guía hacia el objetivo actual
        Vector3 targetPos = GetCurrentGoalPositionForPlayer(fp);
        Vector3 toTarget = targetPos - fp.worldPos;
        toTarget.y = 0f;
        if (fp.guideArrow != null && toTarget.sqrMagnitude > 0.2f)
        {
            float yaw = Mathf.Atan2(toTarget.x, toTarget.z) * Mathf.Rad2Deg;
            fp.guideArrow.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        // CÁMARA 3D INDIVIDUAL DE CADA JUGADOR (Siempre activa siguiendo a su personaje)
        if (fp.cam != null && fp.cam.gameObject.activeInHierarchy)
        {
            Vector3 camLocalOffset = minigameActive ? new Vector3(0f, 6.2f, -10.5f) : new Vector3(0f, 5.2f, -9.2f);
            Vector3 camOffset = Quaternion.Euler(0f, fp.headingYaw, 0f) * camLocalOffset;
            Vector3 desiredCam = fp.worldPos + camOffset;
            fp.cam.transform.position = Vector3.Lerp(fp.cam.transform.position, desiredCam, 8.5f * dt);
            fp.cam.transform.LookAt(fp.worldPos + moveDir * 4.5f + new Vector3(0f, 1.8f, 0f));
        }
    }

    float GetGroundHeightForParticipant(FestivalParticipant fp)
    {
        if (minigameActive && activeBooth != null && activeBooth.boothId == 2)
        {
            // En el Puente de Cristal 3D, la plataforma elevada está a Y = 6.0m
            return 6.0f;
        }
        // En la Plaza Principal: si el jugador sube por la Escalinata Central hacia el Escenario del Padre Justino
        if (!minigameActive)
        {
            if (Mathf.Abs(fp.worldPos.x) <= 13.5f && fp.worldPos.z >= 46.2f && fp.worldPos.z <= 56.5f)
            {
                return 1.35f;
            }
            if (Mathf.Abs(fp.worldPos.x) <= 4.2f && fp.worldPos.z >= 43.8f && fp.worldPos.z < 46.2f)
            {
                float t = Mathf.InverseLerp(43.8f, 46.2f, fp.worldPos.z);
                return Mathf.Lerp(0f, 1.35f, t);
            }
        }
        return 0f;
    }

    /// <summary>
    /// Impide que los jugadores atraviesen paredes, casas coloniales, muros de cristal del laberinto,
    /// tarimas del escenario, pilares o se atraviesen entre sí como fantasmas.
    /// </summary>
    void ResolveParticipantSolidCollisions(FestivalParticipant fp, float radius)
    {
        List<Rect> activeObstacles = minigameActive ? arenaSolidRects : plazaSolidRects;
        Vector2 pos = new Vector2(fp.worldPos.x, fp.worldPos.z);

        for (int iter = 0; iter < 2; iter++)
        {
            for (int i = 0; i < activeObstacles.Count; i++)
            {
                Rect r = activeObstacles[i];
                float closestX = Mathf.Clamp(pos.x, r.xMin, r.xMax);
                float closestZ = Mathf.Clamp(pos.y, r.yMin, r.yMax);
                float dx = pos.x - closestX;
                float dz = pos.y - closestZ;
                float distSq = dx * dx + dz * dz;

                if (distSq < radius * radius)
                {
                    if (distSq > 0.0001f)
                    {
                        float dist = Mathf.Sqrt(distSq);
                        float push = radius - dist;
                        pos.x += (dx / dist) * push;
                        pos.y += (dz / dist) * push;
                    }
                    else
                    {
                        float leftPen = Mathf.Abs(pos.x - r.xMin);
                        float rightPen = Mathf.Abs(r.xMax - pos.x);
                        float bottomPen = Mathf.Abs(pos.y - r.yMin);
                        float topPen = Mathf.Abs(r.yMax - pos.y);
                        float minPen = Mathf.Min(Mathf.Min(leftPen, rightPen), Mathf.Min(bottomPen, topPen));
                        if (minPen == leftPen) pos.x = r.xMin - radius;
                        else if (minPen == rightPen) pos.x = r.xMax + radius;
                        else if (minPen == bottomPen) pos.y = r.yMin - radius;
                        else pos.y = r.yMax + radius;
                    }
                }
            }
        }

        // Colisión física cuerpo a cuerpo entre Jugador 1 y Jugador 2 (evita que se atraviesen salvo al robar la Corona Real)
        bool isCrownChase = minigameActive && activeBooth != null && activeBooth.boothId == 5;
        if (!isCrownChase && currentMode != FiestaGameMode.Individual_1J && participants.Count >= 2)
        {
            var other = participants[1 - fp.playerIndex];
            if (other != null && Mathf.Abs(fp.verticalY - other.verticalY) < 1.5f)
            {
                Vector2 otherPos = new Vector2(other.worldPos.x, other.worldPos.z);
                Vector2 diff = pos - otherPos;
                float minDist = 1.15f;
                float d = diff.magnitude;
                if (d > 0.001f && d < minDist)
                {
                    Vector2 push = diff.normalized * ((minDist - d) * 0.5f);
                    pos += push;
                }
            }
        }

        fp.worldPos.x = pos.x;
        fp.worldPos.z = pos.y;
    }

    void ConstrainParticipantPosition(FestivalParticipant fp)
    {
        if (!minigameActive || activeBooth == null)
        {
            fp.worldPos.x = Mathf.Clamp(fp.worldPos.x, -50f, 50f);
            fp.worldPos.z = Mathf.Clamp(fp.worldPos.z, -46f, 55.5f);
            return;
        }

        Vector3 center = activeBooth.worldPos;
        int bId = activeBooth.boothId;

        if (bId == 0) // Arena Circular del Reloj de Fuego (Radio 11m)
        {
            Vector2 offset = new Vector2(fp.worldPos.x - center.x, fp.worldPos.z - center.z);
            if (offset.magnitude > 10.8f)
            {
                offset = offset.normalized * 10.8f;
                fp.worldPos.x = center.x + offset.x;
                fp.worldPos.z = center.z + offset.y;
            }
        }
        else if (bId == 2) // Pasarela elevada del Puente de Cristal
        {
            fp.worldPos.x = Mathf.Clamp(fp.worldPos.x, center.x - 6.5f, center.x + 6.5f);
            fp.worldPos.z = Mathf.Clamp(fp.worldPos.z, center.z - 12f, center.z + 32f);
        }
        else if (bId == 3) // Laberinto de los Centinelas
        {
            fp.worldPos.x = Mathf.Clamp(fp.worldPos.x, center.x - 15f, center.x + 15f);
            fp.worldPos.z = Mathf.Clamp(fp.worldPos.z, center.z - 15f, center.z + 15f);
        }
        else
        {
            fp.worldPos.x = Mathf.Clamp(fp.worldPos.x, center.x - 16f, center.x + 16f);
            fp.worldPos.z = Mathf.Clamp(fp.worldPos.z, center.z - 16f, center.z + 16f);
        }
    }

    Vector3 GetCurrentGoalPositionForPlayer(FestivalParticipant fp)
    {
        if (minigameActive && activeBooth != null)
        {
            if (activeBooth.boothId == 2 && bridgeGoalPlatform3D != null)
                return bridgeGoalPlatform3D.position;
            if (activeBooth.boothId == 5 && floatingCrown3D != null && floatingCrown3D.gameObject.activeSelf)
                return floatingCrown3D.position;
            return activeBooth.worldPos;
        }

        for (int i = 0; i < booths.Count; i++)
        {
            bool done = fp.playerIndex == 0 ? booths[i].completedByP1 : booths[i].completedByP2;
            if (!done) return booths[i].worldPos;
        }
        return padreJustinoTransform != null ? padreJustinoTransform.position : new Vector3(0f, 0f, 48f);
    }

    // =========================================================================================
    // CONSTRUCCIÓN Y LÓGICA EN TIEMPO REAL DE LOS 6 MINIJUEGOS 3D
    // =========================================================================================
    public void OpenFestivalBoothByIndex(int index)
    {
        index = Mathf.Clamp(index, 0, booths.Count - 1);
        Start3DMinigameArena(booths[index]);
    }

    void Start3DMinigameArena(FestivalBooth booth)
    {
        if (booth == null) return;
        ClearDynamicArenaObjects();

        minigameActive = true;
        activeBooth = booth;
        minigameElapsed = 0f;
        crownHolderPlayerIdx = -1;

        for (int i = 0; i < 4; i++)
        {
            liveScores[i] = 0;
            liveHits[i] = 0;
            liveErrors[i] = 0;
            liveBonus[i] = 0;
        }

        for (int i = 0; i < participants.Count; i++)
        {
            participants[i].mountedOnOptionalBike = false;
            participants[i].carryingSacredFlame = false;
            participants[i].hasActiveQuestion = false;
            if (participants[i].bikeVisual != null) participants[i].bikeVisual.gameObject.SetActive(false);
            if (participants[i].crownVisual != null) participants[i].crownVisual.gameObject.SetActive(false);
            if (participants[i].torchFlameVisual != null) participants[i].torchFlameVisual.gameObject.SetActive(false);
        }

        // Ocultar temporalmente los portales de la plaza durante la Arena 3D para que no estorben dentro del minijuego
        for (int i = 0; i < booths.Count; i++)
        {
            if (booths[i].root != null) booths[i].root.gameObject.SetActive(false);
        }

        dynamicArenaRoot = new GameObject("Arena_Dinamica_3D_" + booth.title).transform;
        dynamicArenaRoot.SetParent(worldRoot, false);

        Vector3 center = booth.worldPos;
        int bId = booth.boothId;

        if (bId == 0)
        {
            // ARENA 1: EL RELOJ DE FUEGO 3D (Brazos giratorios + Estrellas de salto)
            minigameTimeLimit = 32f;
            BuildSweeperFireClockArena3D(center);
            TeleportPlayersToArena(center + new Vector3(-4.5f, 0f, -4.5f), center + new Vector3(4.5f, 0f, -4.5f), 0f);
            liveFeedbackP1 = "¡Salta con [ESPACIO] cuando pase la barra de fuego y recoge estrellas!";
            liveFeedbackP2 = "¡Salta con [ENTER] cuando pase la barra de fuego y recoge estrellas!";
        }
        else if (bId == 1)
        {
            // ARENA 2: LLUVIA DE PIÑATAS Y METEOROS 3D
            minigameTimeLimit = 32f;
            pinataSpawnTimer = 0.2f;
            BuildPinataRainArena3D(center);
            TeleportPlayersToArena(center + new Vector3(-5f, 0f, 0f), center + new Vector3(5f, 0f, 0f), 0f);
            liveFeedbackP1 = "¡Corre hacia las Piñatas Doradas que caen y aléjate de las Bombas Rojas!";
            liveFeedbackP2 = "¡Rompe más Piñatas Doradas que tu rival antes de que acabe el tiempo!";
        }
        else if (bId == 2)
        {
            // ARENA 3: EL PUENTE DE CRISTAL EN LAS ALTURAS 3D
            minigameTimeLimit = 40f;
            BuildGlassBridgeArena3D(center);
            TeleportPlayersToArena(center + new Vector3(-2.2f, 6.0f, -10.5f), center + new Vector3(2.2f, 6.0f, -10.5f), 0f);
            liveFeedbackP1 = "¡Fíjate qué baldosas brillan en VERDE y salta con [ESPACIO] hasta la meta!";
            liveFeedbackP2 = "¡Fíjate qué baldosas brillan en VERDE y salta con [ENTER] hasta la meta!";
        }
        else if (bId == 3)
        {
            // ARENA 4: LABERINTO DE LOS CENTINELAS 3D
            minigameTimeLimit = 38f;
            BuildCrystalMazeArena3D(center);
            TeleportPlayersToArena(center + new Vector3(-12f, 0f, -12f), center + new Vector3(12f, 0f, -12f), 0f);
            liveFeedbackP1 = "¡Recoge los Ídolos Dorados dentro del laberinto sin tocar a los Centinelas Rojos!";
            liveFeedbackP2 = "¡Usa [SHIFT DER] para impulsarte y atrapar más Ídolos que Heleuterio!";
        }
        else if (bId == 4)
        {
            // COOPERACIÓN 3D: LAS ANTORCHAS DEL PADRE JUSTINO
            minigameTimeLimit = 35f;
            BuildSacredTorchesArena3D(center);
            TeleportPlayersToArena(center + new Vector3(-4f, 0f, -3f), center + new Vector3(4f, 0f, -3f), 0f);
            liveFeedbackP1 = "¡Toma fuego del Altar Central y corre a encender los 4 Pebeteros de las esquinas!";
            liveFeedbackP2 = "¡Enciendan los 4 Pebeteros al mismo tiempo para lograr la Victoria Cooperativa!";
        }
        else if (bId == 5)
        {
            // GRAN FINAL 3D: CAPTURA LA CORONA REAL DE PUCARANI
            minigameTimeLimit = 36f;
            BuildRoyalCrownChaseArena3D(center);
            TeleportPlayersToArena(center + new Vector3(-6f, 0f, -5f), center + new Vector3(6f, 0f, -5f), 0f);
            liveFeedbackP1 = "¡Atrapa la Corona Dorada en 3D y mantenla o usa [SHIFT IZQ] para quitársela a Silverio!";
            liveFeedbackP2 = "¡Atrapa la Corona Dorada en 3D y mantenla o usa [SHIFT DER] para quitársela a Heleuterio!";
        }

        AndeanAudioSystem.Instance?.PlayBikeBell();
    }

    void TeleportPlayersToArena(Vector3 p1Pos, Vector3 p2Pos, float yaw)
    {
        if (participants.Count > 0)
        {
            participants[0].worldPos = p1Pos;
            participants[0].verticalY = p1Pos.y;
            participants[0].verticalVel = 0f;
            participants[0].headingYaw = yaw;
            participants[0].root.position = p1Pos;
        }
        if (participants.Count > 1)
        {
            participants[1].worldPos = p2Pos;
            participants[1].verticalY = p2Pos.y;
            participants[1].verticalVel = 0f;
            participants[1].headingYaw = yaw;
            participants[1].root.position = p2Pos;
        }
    }

    void ClearDynamicArenaObjects()
    {
        if (dynamicArenaRoot != null)
        {
            Destroy(dynamicArenaRoot.gameObject);
            dynamicArenaRoot = null;
        }
        arenaSpawnedObjects.Clear();
        arenaBonusStars.Clear();
        fallingPinatas.Clear();
        bridgePairs.Clear();
        mazeSentinels.Clear();
        sacredBraziers.Clear();
        arenaSolidRects.Clear();
    }

    // -----------------------------------------------------------------------------------------
    // 1. ARENA 3D: EL RELOJ DE FUEGO (BRAZOS GIRATORIOS + ESTRELLAS DE SALTO)
    // -----------------------------------------------------------------------------------------
    void BuildSweeperFireClockArena3D(Vector3 center)
    {
        Part(dynamicArenaRoot, PrimitiveType.Cylinder, "Coliseo_Reloj_Fuego", center + new Vector3(0f, 0.12f, 0f), new Vector3(22f, 0.12f, 22f), new Color(0.28f, 0.12f, 0.24f));
        Part(dynamicArenaRoot, PrimitiveType.Cylinder, "Borde_Dorado_Coliseo", center + new Vector3(0f, 0.08f, 0f), new Vector3(23.2f, 0.08f, 23.2f), new Color(1f, 0.78f, 0.16f));

        sweeperPivot3D = new GameObject("Pivote_Reloj_Fuego").transform;
        sweeperPivot3D.SetParent(dynamicArenaRoot, false);
        sweeperPivot3D.position = center;

        Part(sweeperPivot3D, PrimitiveType.Cylinder, "Torre_Central_Fuego", new Vector3(0f, 1.8f, 0f), new Vector3(1.6f, 1.8f, 1.6f), new Color(1f, 0.82f, 0.18f));
        RegisterArenaObstacle(center.x, center.z, 1.8f, 1.8f);
        sweeperArmLow3D = Part(sweeperPivot3D, PrimitiveType.Cube, "Brazo_Fuego_Bajo", new Vector3(0f, 0.55f, 0f), new Vector3(20.5f, 0.42f, 0.42f), new Color(1f, 0.32f, 0.10f));
        sweeperArmHigh3D = Part(sweeperPivot3D, PrimitiveType.Cube, "Brazo_Laser_Cian", new Vector3(0f, 0.55f, 0f), new Vector3(0.42f, 0.42f, 20.5f), new Color(0.18f, 0.92f, 1f));
        sweeperAngle = 0f;

        SpawnArenaBonusStars(center, 8, 9.2f, 0.8f);
    }

    // -----------------------------------------------------------------------------------------
    // 2. ARENA 3D: LLUVIA DE PIÑATAS Y METEOROS
    // -----------------------------------------------------------------------------------------
    void BuildPinataRainArena3D(Vector3 center)
    {
        Part(dynamicArenaRoot, PrimitiveType.Cylinder, "Explanada_Pinatas", center + new Vector3(0f, 0.10f, 0f), new Vector3(28f, 0.10f, 28f), new Color(0.32f, 0.14f, 0.38f));
        for (int i = 0; i < 6; i++)
        {
            SpawnSingleFallingPinata3D(center);
        }
    }

    void SpawnSingleFallingPinata3D(Vector3 center)
    {
        if (dynamicArenaRoot == null) return;
        bool isBomb = UnityEngine.Random.value < 0.28f;
        Vector3 spawnPos = center + new Vector3(UnityEngine.Random.Range(-12.5f, 12.5f), UnityEngine.Random.Range(12f, 18f), UnityEngine.Random.Range(-12.5f, 12.5f));

        var root = new GameObject(isBomb ? "Bomba_Carbon_3D" : "Pinata_Real_3D").transform;
        root.SetParent(dynamicArenaRoot, false);
        root.position = spawnPos;

        Color col = isBomb ? new Color(0.95f, 0.16f, 0.16f) : new Color(1f, 0.84f, 0.14f);
        Part(root, isBomb ? PrimitiveType.Sphere : PrimitiveType.Cube, "Cuerpo", Vector3.zero, Vector3.one * 1.25f, col);
        // Sombra indicadora en el suelo debajo de la piñata/bomba
        Part(root, PrimitiveType.Cylinder, "Indicador_Suelo", new Vector3(0f, -spawnPos.y + 0.15f, 0f), new Vector3(2.2f, 0.03f, 2.2f), col);

        fallingPinatas.Add(new FallingPinata3D
        {
            transform = root,
            pos = spawnPos,
            fallSpeed = UnityEngine.Random.Range(4.8f, 7.5f),
            isBomb = isBomb,
            points = isBomb ? -15 : 25
        });
    }

    // -----------------------------------------------------------------------------------------
    // 3. ARENA 3D: EL PUENTE DE CRISTAL EN LAS ALTURAS
    // -----------------------------------------------------------------------------------------
    void BuildGlassBridgeArena3D(Vector3 center)
    {
        bridgePairs.Clear();
        bridgeRevealTimer = 2.8f;

        // Plataforma de Salida elevada (Y = 6m)
        Part(dynamicArenaRoot, PrimitiveType.Cube, "Plataforma_Salida_Puente", center + new Vector3(0f, 5.8f, -10.5f), new Vector3(11f, 0.5f, 5f), new Color(0.28f, 0.22f, 0.42f));
        Part(dynamicArenaRoot, PrimitiveType.Cylinder, "Pilar_Salida_Izq", center + new Vector3(-4.5f, 2.9f, -10.5f), new Vector3(0.8f, 2.9f, 0.8f), new Color(0.95f, 0.78f, 0.20f));
        Part(dynamicArenaRoot, PrimitiveType.Cylinder, "Pilar_Salida_Der", center + new Vector3(4.5f, 2.9f, -10.5f), new Vector3(0.8f, 2.9f, 0.8f), new Color(0.95f, 0.78f, 0.20f));

        var rng = new System.Random(Mathf.RoundToInt(Time.time * 100f) + 31);
        for (int r = 0; r < 6; r++)
        {
            float z = center.z - 5.0f + r * 5.2f;
            Vector3 lPos = new Vector3(center.x - 2.3f, 5.9f, z);
            Vector3 rPos = new Vector3(center.x + 2.3f, 5.9f, z);

            Transform lTile = Part(dynamicArenaRoot, PrimitiveType.Cube, $"Cristal_Fila{r}_Izq", lPos, new Vector3(3.4f, 0.25f, 3.8f), new Color(0.25f, 0.82f, 1f));
            Transform rTile = Part(dynamicArenaRoot, PrimitiveType.Cube, $"Cristal_Fila{r}_Der", rPos, new Vector3(3.4f, 0.25f, 3.8f), new Color(0.25f, 0.82f, 1f));

            bridgePairs.Add(new GlassBridgePair3D
            {
                leftTile = lTile,
                rightTile = rTile,
                leftPos = lPos,
                rightPos = rPos,
                safeSide = rng.Next(0, 2),
                leftBroken = false,
                rightBroken = false
            });
        }

        // Plataforma de Meta con el Gran Trofeo Dorado del Puente
        Vector3 goalPos = new Vector3(center.x, 5.9f, center.z + 27.5f);
        bridgeGoalPlatform3D = Part(dynamicArenaRoot, PrimitiveType.Cube, "Plataforma_Meta_Puente", goalPos, new Vector3(11f, 0.5f, 6f), new Color(1f, 0.82f, 0.16f));
        Part(dynamicArenaRoot, PrimitiveType.Sphere, "Trofeo_Cumbre_Cristal", goalPos + new Vector3(0f, 1.8f, 0f), Vector3.one * 1.8f, new Color(1f, 0.90f, 0.20f));
    }

    // -----------------------------------------------------------------------------------------
    // 4. ARENA 3D: LABERINTO DE LOS CENTINELAS
    // -----------------------------------------------------------------------------------------
    void BuildCrystalMazeArena3D(Vector3 center)
    {
        mazeSentinels.Clear();
        Part(dynamicArenaRoot, PrimitiveType.Cube, "Suelo_Laberinto", center + new Vector3(0f, 0.08f, 0f), new Vector3(30f, 0.08f, 30f), new Color(0.16f, 0.22f, 0.32f));

        // Muros interiores y perimetrales de cristal luminoso con colisión física real
        Vector3[] wallOffsets =
        {
            new Vector3(-6f, 1.5f, -6f), new Vector3(6f, 1.5f, -6f),
            new Vector3(0f, 1.5f, 0f),
            new Vector3(-6f, 1.5f, 6f),  new Vector3(6f, 1.5f, 6f)
        };
        for (int i = 0; i < wallOffsets.Length; i++)
        {
            Vector3 wPos = center + wallOffsets[i];
            Part(dynamicArenaRoot, PrimitiveType.Cube, "Muro_Cristal_" + i, wPos, new Vector3(7.5f, 3.0f, 1.2f), new Color(0.20f, 0.78f, 0.95f));
            RegisterArenaObstacle(wPos.x, wPos.z, 7.6f, 1.3f);
        }

        // Muros verticales laterales del laberinto con colisión sólida
        Vector3[] vertWallOffsets =
        {
            new Vector3(-10.5f, 1.5f, 0f),
            new Vector3(10.5f, 1.5f, 0f)
        };
        for (int i = 0; i < vertWallOffsets.Length; i++)
        {
            Vector3 vPos = center + vertWallOffsets[i];
            Part(dynamicArenaRoot, PrimitiveType.Cube, "Muro_Vertical_Cristal_" + i, vPos, new Vector3(1.2f, 3.0f, 8.0f), new Color(0.32f, 0.88f, 1.0f));
            RegisterArenaObstacle(vPos.x, vPos.z, 1.3f, 8.1f);
        }

        // 4 Centinelas Rojos patrullando los pasillos en 3D
        Vector3[,] patrolRoutes =
        {
            { center + new Vector3(-11f, 1.2f, -3f), center + new Vector3(11f, 1.2f, -3f) },
            { center + new Vector3(11f, 1.2f, 3f),   center + new Vector3(-11f, 1.2f, 3f) },
            { center + new Vector3(-9f, 1.2f, -10f), center + new Vector3(-9f, 1.2f, 10f) },
            { center + new Vector3(9f, 1.2f, 10f),   center + new Vector3(9f, 1.2f, -10f) }
        };

        for (int s = 0; s < 4; s++)
        {
            var sent = new GameObject("Centinela_Guardian_" + s).transform;
            sent.SetParent(dynamicArenaRoot, false);
            sent.position = patrolRoutes[s, 0];
            Part(sent, PrimitiveType.Cylinder, "Nucleo_Centinela", Vector3.zero, new Vector3(1.5f, 1.2f, 1.5f), new Color(1f, 0.18f, 0.22f));
            Part(sent, PrimitiveType.Cube, "Aspa_Laser", Vector3.zero, new Vector3(3.6f, 0.3f, 0.3f), new Color(1f, 0.65f, 0.15f));

            mazeSentinels.Add(new MazeSentinel3D
            {
                transform = sent,
                pointA = patrolRoutes[s, 0],
                pointB = patrolRoutes[s, 1],
                speed = 1.35f + s * 0.25f,
                phase = s * 1.1f
            });
        }

        // 10 Ídolos Dorados del Ekeko repartidos por el laberinto
        SpawnArenaBonusStars(center, 10, 12.5f, 1.0f);
    }

    // -----------------------------------------------------------------------------------------
    // 5. COOPERACIÓN 3D: LAS ANTORCHAS DEL PADRE JUSTINO
    // -----------------------------------------------------------------------------------------
    void BuildSacredTorchesArena3D(Vector3 center)
    {
        sacredBraziers.Clear();

        // Fuente Central de la Llama Eterna
        Part(dynamicArenaRoot, PrimitiveType.Cylinder, "Altar_Llama_Eterna", center + new Vector3(0f, 0.8f, 0f), new Vector3(3.2f, 0.8f, 3.2f), new Color(0.95f, 0.78f, 0.20f));
        Part(dynamicArenaRoot, PrimitiveType.Sphere, "Fuego_Sagrado_Central", center + new Vector3(0f, 2.2f, 0f), new Vector3(1.8f, 2.4f, 1.8f), new Color(1f, 0.55f, 0.08f));
        RegisterArenaObstacle(center.x, center.z, 2.6f, 2.6f);

        Vector3[] corners =
        {
            center + new Vector3(-11f, 0f, -11f),
            center + new Vector3(11f, 0f, -11f),
            center + new Vector3(-11f, 0f, 11f),
            center + new Vector3(11f, 0f, 11f)
        };

        for (int i = 0; i < corners.Length; i++)
        {
            var bRoot = new GameObject("Pebetero_Sagrado_" + (i + 1)).transform;
            bRoot.SetParent(dynamicArenaRoot, false);
            bRoot.position = corners[i];

            Part(bRoot, PrimitiveType.Cylinder, "Pedestal_Pebetero", new Vector3(0f, 1.0f, 0f), new Vector3(2.0f, 1.0f, 2.0f), new Color(0.45f, 0.38f, 0.52f));
            RegisterArenaObstacle(corners[i].x, corners[i].z, 1.8f, 1.8f);
            var flame = Part(bRoot, PrimitiveType.Sphere, "Llama_Pebetero", new Vector3(0f, 2.5f, 0f), new Vector3(1.6f, 2.2f, 1.6f), new Color(0.25f, 0.98f, 0.48f));
            flame.gameObject.SetActive(false);

            sacredBraziers.Add(new SacredBrazier3D
            {
                root = bRoot,
                flameObj = flame,
                worldPos = corners[i],
                isLit = false,
                burnTimer = 0f
            });
        }

        SpawnArenaBonusStars(center, 6, 9.5f, 0.9f);
    }

    // -----------------------------------------------------------------------------------------
    // 6. GRAN FINAL 3D: CAPTURA LA CORONA REAL DE PUCARANI
    // -----------------------------------------------------------------------------------------
    void BuildRoyalCrownChaseArena3D(Vector3 center)
    {
        Part(dynamicArenaRoot, PrimitiveType.Cylinder, "Arena_Real_Campeones", center + new Vector3(0f, 0.10f, 0f), new Vector3(28f, 0.10f, 28f), new Color(0.32f, 0.14f, 0.48f));

        floatingCrown3D = new GameObject("Gran_Corona_Dorada_3D").transform;
        floatingCrown3D.SetParent(dynamicArenaRoot, false);
        floatingCrown3D.position = center + new Vector3(0f, 1.4f, 2f);
        Part(floatingCrown3D, PrimitiveType.Cylinder, "Base_Corona", Vector3.zero, new Vector3(1.8f, 0.45f, 1.8f), new Color(1f, 0.84f, 0.12f));
        Part(floatingCrown3D, PrimitiveType.Sphere, "Orbe_Real", new Vector3(0f, 0.65f, 0f), Vector3.one * 1.1f, new Color(1f, 0.22f, 0.58f));

        SpawnArenaBonusStars(center, 10, 12f, 1.0f);
    }

    void SpawnArenaBonusStars(Vector3 center, int count, float radius, float heightY)
    {
        arenaBonusStars.Clear();
        for (int i = 0; i < count; i++)
        {
            float rad = (i * (360f / count)) * Mathf.Deg2Rad;
            Vector3 pos = center + new Vector3(Mathf.Cos(rad) * radius, heightY, Mathf.Sin(rad) * radius);
            var st = Part(dynamicArenaRoot, PrimitiveType.Sphere, "Estrella_Arena_3D_" + i, pos, Vector3.one * 0.95f, new Color(1f, 0.88f, 0.16f));
            arenaBonusStars.Add(st);
        }
    }

    // =========================================================================================
    // ACTUALIZACIÓN FÍSICA 3D DE LA ARENA ACTIVA EN TIEMPO REAL
    // =========================================================================================
    void UpdateActive3DMinigameWorld(float dt)
    {
        minigameElapsed += dt;
        int bId = activeBooth.boothId;
        Vector3 center = activeBooth.worldPos;
        int maxP = currentMode == FiestaGameMode.Individual_1J ? 1 : 2;

        // Recolección de Estrellas/Ídolos 3D presentes en la arena
        for (int s = arenaBonusStars.Count - 1; s >= 0; s--)
        {
            var st = arenaBonusStars[s];
            if (st == null) { arenaBonusStars.RemoveAt(s); continue; }
            st.Rotate(0f, 160f * dt, 0f, Space.World);

            for (int p = 0; p < maxP; p++)
            {
                var fp = participants[p];
                if (Vector2.Distance(new Vector2(fp.worldPos.x, fp.worldPos.z), new Vector2(st.position.x, st.position.z)) < 2.1f)
                {
                    liveScores[p] += 25;
                    liveHits[p]++;
                    if (currentMode == FiestaGameMode.Equipos_2vs2) liveScores[p + 2] += 15;
                    AndeanAudioSystem.Instance?.PlayCoinSound();

                    // Reaparecer estrella en otra posición de la arena
                    float ang = UnityEngine.Random.Range(0f, 360f) * Mathf.Deg2Rad;
                    float r = UnityEngine.Random.Range(3.5f, 10.5f);
                    st.position = center + new Vector3(Mathf.Cos(ang) * r, st.position.y, Mathf.Sin(ang) * r);
                    if (p == 0) liveFeedbackP1 = "¡+25 PTS por Estrella Dorada atrapada en 3D!";
                    else liveFeedbackP2 = "¡+25 PTS por Estrella Dorada atrapada en 3D!";
                }
            }
        }

        if (bId == 0)
        {
            // 1. EL RELOJ DE FUEGO 3D: Rotar brazos y comprobar si los jugadores saltan por encima
            float rotSpeed = 75f + minigameElapsed * 3.2f;
            float prevAngle = sweeperAngle;
            sweeperAngle += rotSpeed * dt;
            if (sweeperPivot3D != null) sweeperPivot3D.rotation = Quaternion.Euler(0f, sweeperAngle, 0f);

            for (int p = 0; p < maxP; p++)
            {
                var fp = participants[p];
                Vector2 rel = new Vector2(fp.worldPos.x - center.x, fp.worldPos.z - center.z);
                if (rel.magnitude > 1.6f && rel.magnitude < 10.5f)
                {
                    float playerAng = Mathf.Atan2(rel.x, rel.y) * Mathf.Rad2Deg;
                    float diff1 = Mathf.Abs(Mathf.DeltaAngle(playerAng, sweeperAngle));
                    float diff2 = Mathf.Abs(Mathf.DeltaAngle(playerAng, sweeperAngle + 180f));
                    float diff3 = Mathf.Abs(Mathf.DeltaAngle(playerAng, sweeperAngle + 90f));
                    float diff4 = Mathf.Abs(Mathf.DeltaAngle(playerAng, sweeperAngle + 270f));
                    float minDiff = Mathf.Min(Mathf.Min(diff1, diff2), Mathf.Min(diff3, diff4));

                    if (minDiff < 7.5f && fp.hitStunTimer <= 0f)
                    {
                        if (fp.verticalY > 0.75f)
                        {
                            // ¡Salto limpio sobre el brazo de fuego!
                            fp.hitStunTimer = 0.45f;
                            liveScores[p] += 20;
                            liveBonus[p] += 10;
                            liveHits[p]++;
                            AndeanAudioSystem.Instance?.PlaySuccessSound();
                            if (p == 0) liveFeedbackP1 = "¡SALTO LIMPIO SOBRE EL FUEGO! +20 PTS";
                            else liveFeedbackP2 = "¡SALTO LIMPIO SOBRE EL FUEGO! +20 PTS";
                        }
                        else
                        {
                            // Golpeado por el brazo por no saltar a tiempo
                            fp.hitStunTimer = 0.85f;
                            fp.verticalVel = 5.5f;
                            liveErrors[p]++;
                            liveScores[p] = Mathf.Max(0, liveScores[p] - 5);
                            AndeanAudioSystem.Instance?.PlayHitSound();
                            if (p == 0) liveFeedbackP1 = "¡Golpeado por la barra! Salta con [ESPACIO] a tiempo.";
                            else liveFeedbackP2 = "¡Golpeado por la barra! Salta con [ENTER] a tiempo.";
                        }
                    }
                }
            }
        }
        else if (bId == 1)
        {
            // 2. LLUVIA DE PIÑATAS Y METEOROS 3D
            pinataSpawnTimer -= dt;
            if (pinataSpawnTimer <= 0f)
            {
                pinataSpawnTimer = 0.85f;
                SpawnSingleFallingPinata3D(center);
            }

            for (int i = fallingPinatas.Count - 1; i >= 0; i--)
            {
                var fpItem = fallingPinatas[i];
                if (fpItem.transform == null) { fallingPinatas.RemoveAt(i); continue; }

                fpItem.pos.y -= fpItem.fallSpeed * dt;
                fpItem.transform.position = fpItem.pos;
                fpItem.transform.Rotate(90f * dt, 140f * dt, 0f, Space.Self);

                bool collected = false;
                for (int p = 0; p < maxP; p++)
                {
                    var fp = participants[p];
                    if (Vector2.Distance(new Vector2(fp.worldPos.x, fp.worldPos.z), new Vector2(fpItem.pos.x, fpItem.pos.z)) < 2.4f && fpItem.pos.y < 3.2f)
                    {
                        if (fpItem.isBomb)
                        {
                            liveErrors[p]++;
                            liveScores[p] = Mathf.Max(0, liveScores[p] - 10);
                            fp.verticalVel = 6.5f;
                            AndeanAudioSystem.Instance?.PlayHitSound();
                            if (p == 0) liveFeedbackP1 = "¡Cuidado! Tocaste una Bomba de Carbón (-10 pts)";
                            else liveFeedbackP2 = "¡Cuidado! Tocaste una Bomba de Carbón (-10 pts)";
                        }
                        else
                        {
                            liveScores[p] += 30;
                            liveHits[p]++;
                            if (currentMode == FiestaGameMode.Equipos_2vs2) liveScores[p + 2] += 18;
                            AndeanAudioSystem.Instance?.PlaySuccessSound();
                            SpawnFireworkBurst3D(fpItem.pos + Vector3.up * 1.5f);
                            if (p == 0) liveFeedbackP1 = "¡PIÑATA DORADA ROTA EN 3D! +30 PTS";
                            else liveFeedbackP2 = "¡PIÑATA DORADA ROTA EN 3D! +30 PTS";
                        }
                        collected = true;
                        break;
                    }
                }

                if (collected || fpItem.pos.y <= 0.4f)
                {
                    Destroy(fpItem.transform.gameObject);
                    fallingPinatas.RemoveAt(i);
                }
            }
        }
        else if (bId == 2)
        {
            // 3. EL PUENTE DE CRISTAL EN LAS ALTURAS 3D
            bridgeRevealTimer -= dt;
            if (bridgeRevealTimer <= -3.2f) bridgeRevealTimer = 1.6f; // Brilla 1.6s cada 4.8s
            bool revealingSafeTiles = bridgeRevealTimer > 0f;

            for (int r = 0; r < bridgePairs.Count; r++)
            {
                var pair = bridgePairs[r];
                if (pair.leftTile != null && !pair.leftBroken)
                {
                    Color c = (revealingSafeTiles && pair.safeSide == 0) ? new Color(0.24f, 1f, 0.48f) : new Color(0.25f, 0.82f, 1f);
                    pair.leftTile.GetComponent<Renderer>().sharedMaterial.color = c;
                }
                if (pair.rightTile != null && !pair.rightBroken)
                {
                    Color c = (revealingSafeTiles && pair.safeSide == 1) ? new Color(0.24f, 1f, 0.48f) : new Color(0.25f, 0.82f, 1f);
                    pair.rightTile.GetComponent<Renderer>().sharedMaterial.color = c;
                }

                for (int p = 0; p < maxP; p++)
                {
                    var fp = participants[p];
                    if (fp.verticalY > 6.6f) continue; // Está saltando en el aire

                    if (!pair.leftBroken && Vector2.Distance(new Vector2(fp.worldPos.x, fp.worldPos.z), new Vector2(pair.leftPos.x, pair.leftPos.z)) < 1.85f)
                    {
                        if (pair.safeSide == 0)
                        {
                            if (fp.currentBridgeRow < r)
                            {
                                fp.currentBridgeRow = r;
                                liveScores[p] += 20;
                                liveHits[p]++;
                                AndeanAudioSystem.Instance?.PlayCoinSound();
                                if (p == 0) liveFeedbackP1 = $"¡Cristal Firme superado (Peldaño {r + 1}/6)! +20 PTS";
                                else liveFeedbackP2 = $"¡Cristal Firme superado (Peldaño {r + 1}/6)! +20 PTS";
                            }
                        }
                        else
                        {
                            // Cristal falso: se rompe y devuelve al jugador al inicio del puente
                            pair.leftBroken = true;
                            if (pair.leftTile != null) pair.leftTile.gameObject.SetActive(false);
                            liveErrors[p]++;
                            fp.currentBridgeRow = -1;
                            fp.worldPos = center + new Vector3(p == 0 ? -2.2f : 2.2f, 6.0f, -10.5f);
                            AndeanAudioSystem.Instance?.PlayHitSound();
                            if (p == 0) liveFeedbackP1 = "¡CRISTAL FRÁGIL ROTO! Regresas al inicio del puente.";
                            else liveFeedbackP2 = "¡CRISTAL FRÁGIL ROTO! Regresas al inicio del puente.";
                        }
                    }

                    if (!pair.rightBroken && Vector2.Distance(new Vector2(fp.worldPos.x, fp.worldPos.z), new Vector2(pair.rightPos.x, pair.rightPos.z)) < 1.85f)
                    {
                        if (pair.safeSide == 1)
                        {
                            if (fp.currentBridgeRow < r)
                            {
                                fp.currentBridgeRow = r;
                                liveScores[p] += 20;
                                liveHits[p]++;
                                AndeanAudioSystem.Instance?.PlayCoinSound();
                                if (p == 0) liveFeedbackP1 = $"¡Cristal Firme superado (Peldaño {r + 1}/6)! +20 PTS";
                                else liveFeedbackP2 = $"¡Cristal Firme superado (Peldaño {r + 1}/6)! +20 PTS";
                            }
                        }
                        else
                        {
                            pair.rightBroken = true;
                            if (pair.rightTile != null) pair.rightTile.gameObject.SetActive(false);
                            liveErrors[p]++;
                            fp.currentBridgeRow = -1;
                            fp.worldPos = center + new Vector3(p == 0 ? -2.2f : 2.2f, 6.0f, -10.5f);
                            AndeanAudioSystem.Instance?.PlayHitSound();
                            if (p == 0) liveFeedbackP1 = "¡CRISTAL FRÁGIL ROTO! Regresas al inicio del puente.";
                            else liveFeedbackP2 = "¡CRISTAL FRÁGIL ROTO! Regresas al inicio del puente.";
                        }
                    }
                }
            }

            // Comprobar llegada a la Plataforma del Trofeo al final del puente
            if (bridgeGoalPlatform3D != null)
            {
                for (int p = 0; p < maxP; p++)
                {
                    var fp = participants[p];
                    if (Vector2.Distance(new Vector2(fp.worldPos.x, fp.worldPos.z), new Vector2(bridgeGoalPlatform3D.position.x, bridgeGoalPlatform3D.position.z)) < 3.5f)
                    {
                        liveScores[p] += 80;
                        liveBonus[p] += 30;
                        liveHits[p]++;
                        AndeanAudioSystem.Instance?.PlaySuccessSound();
                        CompleteActiveFestivalMinigame();
                        return;
                    }
                }
            }
        }
        else if (bId == 3)
        {
            // 4. LABERINTO DE LOS CENTINELAS 3D
            float t = Time.time;
            for (int i = 0; i < mazeSentinels.Count; i++)
            {
                var ms = mazeSentinels[i];
                if (ms.transform == null) continue;
                float pingPong = Mathf.PingPong(t * ms.speed + ms.phase, 1f);
                ms.transform.position = Vector3.Lerp(ms.pointA, ms.pointB, pingPong);
                ms.transform.Rotate(0f, 220f * dt, 0f, Space.Self);

                for (int p = 0; p < maxP; p++)
                {
                    var fp = participants[p];
                    if (fp.hitStunTimer <= 0f &&
                        Vector2.Distance(new Vector2(fp.worldPos.x, fp.worldPos.z), new Vector2(ms.transform.position.x, ms.transform.position.z)) < 2.2f)
                    {
                        fp.hitStunTimer = 1.0f;
                        liveErrors[p]++;
                        liveScores[p] = Mathf.Max(0, liveScores[p] - 8);
                        AndeanAudioSystem.Instance?.PlayHitSound();
                        if (p == 0) liveFeedbackP1 = "¡Detectado por un Centinela! Esquiva sus aspas rojas.";
                        else liveFeedbackP2 = "¡Detectado por un Centinela! Esquiva sus aspas rojas.";
                    }
                }
            }
        }
        else if (bId == 4)
        {
            // 5. COOPERACIÓN 3D: LAS ANTORCHAS DEL PADRE JUSTINO
            for (int p = 0; p < maxP; p++)
            {
                var fp = participants[p];
                // Tomar fuego del Altar Central
                if (!fp.carryingSacredFlame && Vector2.Distance(new Vector2(fp.worldPos.x, fp.worldPos.z), new Vector2(center.x, center.z)) < 3.2f)
                {
                    fp.carryingSacredFlame = true;
                    if (fp.torchFlameVisual != null) fp.torchFlameVisual.gameObject.SetActive(true);
                    AndeanAudioSystem.Instance?.PlayCoinSound();
                    if (p == 0) liveFeedbackP1 = "¡Antorcha encendida! Corre hacia uno de los 4 Pebeteros de las esquinas.";
                    else liveFeedbackP2 = "¡Antorcha encendida! Corre hacia uno de los 4 Pebeteros de las esquinas.";
                }
            }

            int litCount = 0;
            for (int i = 0; i < sacredBraziers.Count; i++)
            {
                var br = sacredBraziers[i];
                if (br.isLit)
                {
                    br.burnTimer -= dt;
                    if (br.burnTimer <= 0f)
                    {
                        br.isLit = false;
                        if (br.flameObj != null) br.flameObj.gameObject.SetActive(false);
                    }
                    else
                    {
                        litCount++;
                    }
                }

                for (int p = 0; p < maxP; p++)
                {
                    var fp = participants[p];
                    if (fp.carryingSacredFlame && !br.isLit &&
                        Vector2.Distance(new Vector2(fp.worldPos.x, fp.worldPos.z), new Vector2(br.worldPos.x, br.worldPos.z)) < 2.8f)
                    {
                        br.isLit = true;
                        br.burnTimer = 18f;
                        if (br.flameObj != null) br.flameObj.gameObject.SetActive(true);
                        fp.carryingSacredFlame = false;
                        if (fp.torchFlameVisual != null) fp.torchFlameVisual.gameObject.SetActive(false);

                        liveScores[p] += 35;
                        liveHits[p]++;
                        AndeanAudioSystem.Instance?.PlaySuccessSound();
                        SpawnFireworkBurst3D(br.worldPos + Vector3.up * 3f);
                        if (p == 0) liveFeedbackP1 = $"¡Pebetero #{i + 1} encendido (+35 PTS)! Vuelve al centro por más fuego.";
                        else liveFeedbackP2 = $"¡Pebetero #{i + 1} encendido (+35 PTS)! Vuelve al centro por más fuego.";
                    }
                }
            }

            if (litCount >= 4)
            {
                liveBonus[0] += 30;
                liveBonus[1] += 30;
                CompleteActiveFestivalMinigame();
                return;
            }
        }
        else if (bId == 5)
        {
            // 6. GRAN FINAL 3D: CAPTURA LA CORONA REAL DE PUCARANI
            if (crownHolderPlayerIdx == -1 && floatingCrown3D != null)
            {
                floatingCrown3D.Rotate(0f, 150f * dt, 0f, Space.World);
                for (int p = 0; p < maxP; p++)
                {
                    var fp = participants[p];
                    if (Vector2.Distance(new Vector2(fp.worldPos.x, fp.worldPos.z), new Vector2(floatingCrown3D.position.x, floatingCrown3D.position.z)) < 2.4f)
                    {
                        crownHolderPlayerIdx = p;
                        floatingCrown3D.gameObject.SetActive(false);
                        if (fp.crownVisual != null) fp.crownVisual.gameObject.SetActive(true);
                        liveScores[p] += 25;
                        liveHits[p]++;
                        AndeanAudioSystem.Instance?.PlaySuccessSound();
                        liveFeedbackP1 = p == 0 ? "¡TIENES LA CORONA REAL! Corre para mantenerla (+10 pts/s)" : "¡Silverio tiene la Corona! Alcánzalo con [SHIFT IZQ] para robársela.";
                        liveFeedbackP2 = p == 1 ? "¡TIENES LA CORONA REAL! Corre para mantenerla (+10 pts/s)" : "¡Heleuterio tiene la Corona! Alcánzalo con [SHIFT DER] para robársela.";
                        break;
                    }
                }
            }
            else if (crownHolderPlayerIdx >= 0 && crownHolderPlayerIdx < participants.Count)
            {
                crownTickTimer += dt;
                if (crownTickTimer >= 1.0f)
                {
                    crownTickTimer = 0f;
                    liveScores[crownHolderPlayerIdx] += 10;
                    if (currentMode == FiestaGameMode.Equipos_2vs2) liveScores[crownHolderPlayerIdx + 2] += 6;
                }

                // Comprobar si el rival intercepta al portador de la Corona en 3D
                if (maxP > 1)
                {
                    int otherIdx = 1 - crownHolderPlayerIdx;
                    var holder = participants[crownHolderPlayerIdx];
                    var chaser = participants[otherIdx];
                    if (holder.hitStunTimer <= 0f &&
                        Vector2.Distance(new Vector2(holder.worldPos.x, holder.worldPos.z), new Vector2(chaser.worldPos.x, chaser.worldPos.z)) < 2.2f)
                    {
                        if (holder.crownVisual != null) holder.crownVisual.gameObject.SetActive(false);
                        if (chaser.crownVisual != null) chaser.crownVisual.gameObject.SetActive(true);
                        crownHolderPlayerIdx = otherIdx;
                        holder.hitStunTimer = 1.1f;
                        chaser.hitStunTimer = 0.6f;
                        liveScores[otherIdx] += 20;
                        liveHits[otherIdx]++;
                        AndeanAudioSystem.Instance?.PlaySuccessSound();
                        liveFeedbackP1 = otherIdx == 0 ? "¡ROBASTE LA CORONA REAL EN 3D! (+20 PTS)" : "¡Silverio te arrebató la Corona! Corre tras él.";
                        liveFeedbackP2 = otherIdx == 1 ? "¡ROBASTE LA CORONA REAL EN 3D! (+20 PTS)" : "¡Heleuterio te arrebató la Corona! Corre tras él.";
                    }
                }
            }
        }

        if (minigameElapsed >= minigameTimeLimit)
        {
            CompleteActiveFestivalMinigame();
        }
    }

    void CompleteActiveFestivalMinigame()
    {
        if (activeBooth == null)
        {
            minigameActive = false;
            ClearDynamicArenaObjects();
            return;
        }

        FestivalBooth booth = activeBooth;
        minigameActive = false;
        activeBooth = null;
        ClearDynamicArenaObjects();

        // Volver a mostrar los portales de las 6 Arenas en la Plaza Principal
        for (int i = 0; i < booths.Count; i++)
        {
            if (booths[i].root != null) booths[i].root.gameObject.SetActive(true);
        }

        for (int i = 0; i < participants.Count; i++)
        {
            participants[i].verticalY = 0f;
            participants[i].verticalVel = 0f;
            participants[i].worldPos.y = 0f;
            participants[i].carryingSacredFlame = false;
            if (participants[i].crownVisual != null) participants[i].crownVisual.gameObject.SetActive(false);
            if (participants[i].torchFlameVisual != null) participants[i].torchFlameVisual.gameObject.SetActive(false);
        }

        booth.completedByP1 = true;
        booth.completedByP2 = true;
        if (booth.ringIndicator != null)
        {
            booth.ringIndicator.GetComponent<Renderer>().sharedMaterial.color = new Color(0.24f, 0.96f, 0.48f);
        }

        if (currentMode == FiestaGameMode.Individual_1J && liveScores[1] == 0)
        {
            liveScores[1] = Mathf.Max(20, Mathf.RoundToInt(liveScores[0] * 0.75f));
            liveHits[1] = Mathf.Max(1, liveHits[0] - 1);
        }

        int p1Earned = Mathf.Max(20, liveScores[0]);
        int p2Earned = Mathf.Max(20, liveScores[1]);

        booth.bestScoreP1 = Mathf.Max(booth.bestScoreP1, p1Earned);
        booth.bestScoreP2 = Mathf.Max(booth.bestScoreP2, p2Earned);

        if (currentMode == FiestaGameMode.Equipos_2vs2)
        {
            PlayerScore p3 = PersistentGameManager.Instance.GetPlayer(2);
            PlayerScore p4 = PersistentGameManager.Instance.GetPlayer(3);
            p3.levelScores[2] += Mathf.Max(15, liveScores[2]);
            p4.levelScores[2] += Mathf.Max(15, liveScores[3]);
            p3.RecalculateTotal();
            p4.RecalculateTotal();
        }

        MinigameModality mod = booth.boothId == 4 ? MinigameModality.CooperacionTemporal : MinigameModality.CompetenciaIndividual;
        MinigameResult res = new MinigameResult
        {
            activityId = $"L3_Fiesta_Arena3D_{booth.boothId}",
            activityTitle = booth.title,
            levelIndex = 2,
            modality = mod,
            p1ScoreEarned = p1Earned,
            p2ScoreEarned = p2Earned,
            p1TimeSeconds = Mathf.Max(2f, minigameElapsed),
            p2TimeSeconds = Mathf.Max(2f, minigameElapsed + (p1Earned >= p2Earned ? 0.5f : -0.5f)),
            p1ItemsCount = Mathf.Max(1, liveHits[0]),
            p2ItemsCount = Mathf.Max(1, liveHits[1]),
            p1Penalties = liveErrors[0] * 5,
            p2Penalties = liveErrors[1] * 5,
            p1BonusPoints = liveBonus[0],
            p2BonusPoints = liveBonus[1],
            summaryNote = "Arena 3D de la Gran Kermés de Pucarani completada"
        };

        PersistentGameManager.Instance.RecordMinigameResult(res, showModal: true);
        statusMessage = $"¡{booth.title} completado! Camina hacia otra Arena 3D o visita al Padre Justino en el Escenario Principal.";
        statusTimer = 5.0f;
    }

    // =========================================================================================
    // ANIMACIÓN DEL PÚBLICO, NORIA, CARRUSEL Y FUEGOS ARTIFICIALES 3D
    // =========================================================================================
    void UpdateAnimatedCrowdAndCollectibles(float dt)
    {
        float t = Time.time;
        for (int i = 0; i < townspeople.Count; i++)
        {
            var tp = townspeople[i];
            if (tp.root == null) continue;
            float bob = Mathf.Abs(Mathf.Sin(t * tp.bobSpeed + tp.phase)) * 0.22f;
            tp.root.localPosition = tp.basePos + new Vector3(0f, bob, 0f);
        }

        for (int i = collectibles.Count - 1; i >= 0; i--)
        {
            var col = collectibles[i];
            if (col.transform == null) { collectibles.RemoveAt(i); continue; }
            col.transform.Rotate(0f, 140f * dt, 0f, Space.World);

            int maxP = currentMode == FiestaGameMode.Individual_1J ? 1 : 2;
            for (int pIdx = 0; pIdx < maxP; pIdx++)
            {
                var fp = participants[pIdx];
                if (Vector2.Distance(new Vector2(fp.worldPos.x, fp.worldPos.z), new Vector2(col.basePos.x, col.basePos.z)) < 2.5f)
                {
                    PersistentGameManager.Instance.TryClaimUniqueCollectible(
                        col.uniqueId, pIdx, col.rewardType, col.label, col.transform.position, col.points);
                    if (col.rewardType == PointRewardType.Estrella)
                    {
                        TriggerPerCameraFiestaQuestion(fp);
                    }
                    Destroy(col.transform.gameObject);
                    collectibles.RemoveAt(i);
                    break;
                }
            }
        }

        // Actualizar preguntas individuales por cámara (sin congelar al otro jugador)
        var kb = Keyboard.current;
        for (int pIdx = 0; pIdx < participants.Count; pIdx++)
        {
            var fp = participants[pIdx];
            if (!fp.hasActiveQuestion) continue;
            fp.questionTimer -= dt;
            if (fp.questionTimer <= 0f)
            {
                fp.hasActiveQuestion = false;
                continue;
            }
            if (kb != null)
            {
                int chosen = -1;
                if (pIdx == 0)
                {
                    if (kb.zKey.wasPressedThisFrame || kb.qKey.wasPressedThisFrame) chosen = 0;
                    else if (kb.xKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame) chosen = 1;
                    else if (kb.vKey.wasPressedThisFrame || kb.rKey.wasPressedThisFrame) chosen = 2;
                }
                else
                {
                    if (kb.numpad1Key.wasPressedThisFrame || kb.jKey.wasPressedThisFrame) chosen = 0;
                    else if (kb.numpad2Key.wasPressedThisFrame || kb.kKey.wasPressedThisFrame) chosen = 1;
                    else if (kb.numpad3Key.wasPressedThisFrame || kb.lKey.wasPressedThisFrame) chosen = 2;
                }
                if (chosen >= 0)
                {
                    AnswerPerCameraFiestaQuestion(fp, chosen);
                }
            }
        }
    }

    void TriggerPerCameraFiestaQuestion(FestivalParticipant fp)
    {
        var questions = new[]
        {
            new { q = "¿Dónde se celebra la Gran Kermés Final de los hermanos Huanca?", opts = new[] { "En la Plaza Principal de Pucarani", "En el desierto costero", "En una pista cerrada" }, ans = 0 },
            new { q = "¿Quién preside la premiación en el Escenario Principal?", opts = new[] { "Padre Justino", "Don Braulio", "El Guardián del Viento" }, ans = 0 },
            new { q = "¿Cómo se define al Campeón Único del videojuego?", opts = new[] { "Mayor puntaje acumulado en los 3 niveles", "Solo cuenta llegar primero en el Nivel 1", "Por sorteo al azar" }, ans = 0 }
        };
        var pick = questions[UnityEngine.Random.Range(0, questions.Length)];
        fp.hasActiveQuestion = true;
        fp.questionTitle = "★ PREGUNTA DE LA FIESTA (+20 PTS) ★";
        fp.questionText = pick.q;
        fp.questionOptions = pick.opts;
        fp.correctOptionIndex = pick.ans;
        fp.questionTimer = 14f;
    }

    void AnswerPerCameraFiestaQuestion(FestivalParticipant fp, int optionIdx)
    {
        if (!fp.hasActiveQuestion) return;
        fp.hasActiveQuestion = false;
        if (optionIdx == fp.correctOptionIndex)
        {
            PersistentGameManager.Instance.AwardPoints(
                fp.playerIndex,
                PointRewardType.BonificacionHabilidad,
                1,
                "Pregunta de la Fiesta Correcta",
                fp.worldPos + Vector3.up * 2f,
                true,
                20);
            AndeanAudioSystem.Instance?.PlaySuccessSound();
        }
        else
        {
            AndeanAudioSystem.Instance?.PlayHitSound();
        }
    }

    void UpdateFestiveAttractionsAndFireworks(float dt)
    {
        if (ferrisWheelRotor != null) ferrisWheelRotor.Rotate(0f, 0f, 18f * dt, Space.Self);
        if (carouselRotor != null) carouselRotor.Rotate(0f, 34f * dt, 0f, Space.Self);

        nextFireworkTimer -= dt;
        if (nextFireworkTimer <= 0f)
        {
            nextFireworkTimer = UnityEngine.Random.Range(1.4f, 2.5f);
            SpawnFireworkBurst3D(new Vector3(
                UnityEngine.Random.Range(-36f, 36f),
                UnityEngine.Random.Range(15f, 25f),
                UnityEngine.Random.Range(24f, 58f)));
        }

        for (int i = fireworkSparks.Count - 1; i >= 0; i--)
        {
            var sp = fireworkSparks[i];
            if (sp.transform == null) { fireworkSparks.RemoveAt(i); continue; }
            sp.life -= dt;
            if (sp.life <= 0f)
            {
                Destroy(sp.transform.gameObject);
                fireworkSparks.RemoveAt(i);
                continue;
            }
            sp.velocity.y -= 6.5f * dt;
            sp.transform.position += sp.velocity * dt;
            sp.transform.localScale = Vector3.one * Mathf.Clamp(sp.life * 0.85f, 0.15f, 0.95f);
        }
    }

    void SpawnFireworkBurst3D(Vector3 center)
    {
        if (worldRoot == null) return;
        Color[] fwCols =
        {
            new Color(1f, 0.86f, 0.18f),
            new Color(1f, 0.24f, 0.62f),
            new Color(0.18f, 0.92f, 1f),
            new Color(0.28f, 1f, 0.48f)
        };
        Color burstCol = fwCols[UnityEngine.Random.Range(0, fwCols.Length)];
        var mat = new Material(RealisticEnvironmentGenerator.LitShader) { color = burstCol };

        for (int i = 0; i < 10; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Chispa_Fuego_Artificial";
            go.transform.SetParent(worldRoot, false);
            go.transform.position = center;
            go.transform.localScale = Vector3.one * 0.72f;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Destroy(go.GetComponent<Collider>());

            fireworkSparks.Add(new FireworkSpark3D
            {
                transform = go.transform,
                velocity = UnityEngine.Random.onUnitSphere * UnityEngine.Random.Range(6f, 12f),
                life = UnityEngine.Random.Range(0.75f, 1.25f)
            });
        }
    }

    void CheckProximityToBoothsAndStage(Keyboard keyboard)
    {
        bool interactP1 = keyboard.eKey.wasPressedThisFrame || keyboard.fKey.wasPressedThisFrame;
        bool interactP2 = keyboard.rightCtrlKey.wasPressedThisFrame || keyboard.numpadPeriodKey.wasPressedThisFrame;

        int maxP = currentMode == FiestaGameMode.Individual_1J ? 1 : 2;
        for (int pIdx = 0; pIdx < maxP; pIdx++)
        {
            var fp = participants[pIdx];
            bool pressed = pIdx == 0 ? interactP1 : interactP2;

            if (padreJustinoTransform != null &&
                Vector2.Distance(new Vector2(fp.worldPos.x, fp.worldPos.z), new Vector2(0f, 48f)) < 8.5f && pressed)
            {
                PersistentGameManager.Instance.OpenGrandFinaleCeremony();
                return;
            }

            for (int b = 0; b < booths.Count; b++)
            {
                var booth = booths[b];
                float dist = Vector2.Distance(new Vector2(fp.worldPos.x, fp.worldPos.z), new Vector2(booth.worldPos.x, booth.worldPos.z));
                if (dist < 6.2f && pressed)
                {
                    Start3DMinigameArena(booth);
                    return;
                }
            }
        }
    }

    // =========================================================================================
    // INTERFAZ HUD DIVIDIDA PARA LAS 2 CÁMARAS (SIN VENTANAS GIGANTES QUE TAPEN EL JUEGO 3D)
    // =========================================================================================
    void PopulateRadarBlips()
    {
        radarBlipsBuffer.Clear();
        if (mainStageTransform != null)
            radarBlipsBuffer.Add(new MinimapBlip(mainStageTransform.position, new Color(1f, 0.88f, 0.22f), "⚑", 1.45f));

        for (int i = 0; i < booths.Count; i++)
        {
            var b = booths[i];
            if (b.root != null)
            {
                string sym = b.boothId == 4 ? "C" : (i + 1).ToString();
                radarBlipsBuffer.Add(new MinimapBlip(b.worldPos, b.themeColor, sym, 1.35f));
            }
        }
    }

    void OnGUI()
    {
        const float VirtualW = 1280f;
        const float VirtualH = 720f;
        Matrix4x4 prevMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / VirtualW, Screen.height / VirtualH, 1f));

        Color festiveGold = new Color(1.0f, 0.80f, 0.20f, 1f);
        Color darkPanel = new Color(0.10f, 0.06f, 0.14f, 0.92f);

        PlayerScore p1 = PersistentGameManager.Instance.GetPlayer(0);
        PlayerScore p2 = PersistentGameManager.Instance.GetPlayer(1);

        // Línea divisoria entre Cámara 1 (Izquierda: Heleuterio) y Cámara 2 (Derecha: Silverio)
        if (currentMode != FiestaGameMode.Individual_1J)
        {
            RealisticEnvironmentGenerator.DrawSolidRect(new Rect(VirtualW * 0.5f - 3f, 0f, 6f, VirtualH), new Color(0.08f, 0.04f, 0.12f, 0.95f));
            RealisticEnvironmentGenerator.DrawSolidRect(new Rect(VirtualW * 0.5f - 1f, 0f, 2f, VirtualH), festiveGold);
        }

        // Tarjeta HUD Cámara 1 (Arriba a la izquierda de la pantalla de Heleuterio J1)
        DrawFestivalPlayerCard(new Rect(12f, 10f, 345f, 96f), participants[0], p1, 0, new Color(0.24f, 0.72f, 1f));

        // Tarjeta HUD Cámara 2 (Arriba a la izquierda de la pantalla de Silverio J2)
        float rightX = currentMode != FiestaGameMode.Individual_1J ? (VirtualW * 0.5f + 12f) : 368f;
        DrawFestivalPlayerCard(new Rect(rightX, 10f, 345f, 96f), participants[1], p2, 1, new Color(1f, 0.42f, 0.36f));

        // Panel Superior Derecho compacto con acceso inmediato a los 6 Juegos 3D en Tiempo Real
        Rect menuBox = new Rect(VirtualW - 252f, 10f, 240f, 204f);
        RealisticEnvironmentGenerator.DrawStyledPanel(menuBox, "🎆 ARENAS 3D DE LA FIESTA", festiveGold, darkPanel, 11);

        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(menuBox.x + 8f, menuBox.y + 26f, 224f, 24f),
            "🏆 BENDICIÓN DE PADRE JUSTINO", new Color(0.86f, 0.58f, 0.12f, 0.98f), 11))
        {
            int leaderId = PersistentGameManager.Instance.GetOverallChampionPlayerId();
            PersistentGameManager.Instance.OpenLevelPodium(0, leaderId, "NIVEL 1: LA GRAN FIESTA DE PUCARANI", "Nivel2_Recoleccion");
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(menuBox.x + 8f, menuBox.y + 54f, 109f, 24f), "1. EL SAPO", new Color(0.92f, 0.72f, 0.14f, 0.96f), 10))
            OpenFestivalBoothByIndex(0);
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(menuBox.x + 122f, menuBox.y + 54f, 110f, 24f), "2. RITMO FIESTA", new Color(0.85f, 0.22f, 0.56f, 0.96f), 10))
            OpenFestivalBoothByIndex(1);

        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(menuBox.x + 8f, menuBox.y + 82f, 109f, 24f), "3. LOS AROS", new Color(0.16f, 0.68f, 0.92f, 0.96f), 10))
            OpenFestivalBoothByIndex(2);
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(menuBox.x + 122f, menuBox.y + 82f, 110f, 24f), "4. ECO ANDES", new Color(0.20f, 0.74f, 0.42f, 0.96f), 10))
            OpenFestivalBoothByIndex(3);

        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(menuBox.x + 8f, menuBox.y + 110f, 109f, 24f), "C. ANTORCHAS", new Color(0.92f, 0.54f, 0.14f, 0.96f), 10))
            OpenFestivalBoothByIndex(4);
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(menuBox.x + 122f, menuBox.y + 110f, 110f, 24f), "5. PRUEBA EKEKO", new Color(0.64f, 0.26f, 0.92f, 0.96f), 10))
            OpenFestivalBoothByIndex(5);

        string modeBtnLabel = currentMode == FiestaGameMode.Individual_1J
            ? "MODO: INDIVIDUAL (1J)"
            : (currentMode == FiestaGameMode.Equipos_2vs2 ? "MODO: 2VS2 (4 JUG. / 2 EQ.)" : "MODO: 2 JUGADORES (2 CÁMARAS)");
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(menuBox.x + 8f, menuBox.y + 140f, 224f, 24f), modeBtnLabel, new Color(0.22f, 0.48f, 0.68f, 0.96f), 10))
        {
            currentMode = (FiestaGameMode)(((int)currentMode + 1) % 3);
            PersistentGameManager.Instance.Set2v2TeamMode(currentMode == FiestaGameMode.Equipos_2vs2);
            ConfigureTwoPlayerCameras();
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(menuBox.x + 8f, menuBox.y + 168f, 224f, 24f), "CLASIFICACIÓN GENERAL [TAB]", new Color(0.32f, 0.38f, 0.64f, 0.96f), 10))
        {
            PersistentGameManager.Instance.showLeaderboardOverlay = !PersistentGameManager.Instance.showLeaderboardOverlay;
        }

        // Si hay un Minijuego 3D activo, mostrar únicamente una barra superior compacta (sin tapar las 2 cámaras 3D)
        if (minigameActive && activeBooth != null)
        {
            DrawCompact3DMinigameHUD(VirtualW, VirtualH);
        }
        else
        {
            DrawLevel1ObjectiveBanner(VirtualW);
            DrawNearbyBoothPrompt(VirtualW, VirtualH);
        }

        // Si un jugador recolectó una Estrella de la Fiesta, dibujar la pregunta ÚNICAMENTE en su propia cámara
        for (int pIdx = 0; pIdx < participants.Count; pIdx++)
        {
            if (participants[pIdx].hasActiveQuestion)
            {
                DrawPerCameraFiestaQuestion(participants[pIdx], VirtualW, VirtualH);
            }
        }

        Rect helpBox = new Rect(VirtualW * 0.5f - 485f, VirtualH - 36f, 970f, 28f);
        RealisticEnvironmentGenerator.DrawStyledPanel(helpBox, "", new Color(0.85f, 0.64f, 0.22f, 0.92f), new Color(0.08f, 0.05f, 0.12f, 0.92f));
        RealisticEnvironmentGenerator.DrawStyledLabel(helpBox,
            "J1 (Cámara Izq): WASD + [ESPACIO] Saltar + [SHIFT IZQ] Impulso  |  J2 (Cámara Der): FLECHAS + [ENTER] Saltar + [SHIFT DER] Impulso",
            11, TextAnchor.MiddleCenter, Color.white);

        if (paused)
        {
            DrawFiestaPauseMenu(VirtualW, VirtualH);
        }

        GUI.matrix = prevMatrix;

        // Minimapa Circular y Brújula en cada una de las 2 cámaras
        if (!paused && participants.Count >= 2)
        {
            PopulateRadarBlips();
            Vector3 g1 = GetCurrentGoalPositionForPlayer(participants[0]);

            if (currentMode == FiestaGameMode.Individual_1J)
            {
                Rect fullVp = new Rect(0f, 0f, Screen.width, Screen.height);
                MinimapRadarHUD.DrawCircularMinimap(fullVp, "J1 Heleuterio", participants[0].root, null, g1, radarBlipsBuffer, 68f, true);
            }
            else
            {
                Rect leftVp = new Rect(0f, 0f, Screen.width * 0.5f, Screen.height);
                Rect rightVp = new Rect(Screen.width * 0.5f, 0f, Screen.width * 0.5f, Screen.height);
                MinimapRadarHUD.DrawCircularMinimap(leftVp, "J1 Heleuterio", participants[0].root, participants[1].root, g1, radarBlipsBuffer, 68f, true);
                MinimapRadarHUD.DrawCircularMinimap(rightVp, "J2 Silverio", participants[1].root, participants[0].root, GetCurrentGoalPositionForPlayer(participants[1]), radarBlipsBuffer, 68f, true);
            }
        }
    }

    /// <summary>
    /// Barra superior e inferior compacta que permite ver el Minijuego 3D en ambas cámaras sin tapar la acción.
    /// </summary>
    void DrawCompact3DMinigameHUD(float vw, float vh)
    {
        Rect banner = new Rect(vw * 0.5f - 275f, 112f, 550f, 92f);
        RealisticEnvironmentGenerator.DrawStyledPanel(banner, "★ " + activeBooth.title + " ★",
            activeBooth.themeColor, new Color(0.08f, 0.04f, 0.14f, 0.90f), 12);

        RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(banner.x + 12f, banner.y + 26f, banner.width - 24f, 20f),
            activeBooth.subtitle, 10, TextAnchor.MiddleCenter, new Color(1f, 0.92f, 0.65f));

        float rem = Mathf.Max(0f, minigameTimeLimit - minigameElapsed);
        RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(banner.x + 12f, banner.y + 46f, banner.width - 24f, 20f),
            $"HELEUTERIO (J1): {liveScores[0]} PTS   |   TIEMPO: {rem:0.0}s   |   SILVERIO (J2): {liveScores[1]} PTS",
            12, TextAnchor.MiddleCenter, Color.white);

        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(banner.x + banner.width * 0.5f - 95f, banner.y + 66f, 190f, 22f),
            "FINALIZAR JUEGO Y GUARDAR", new Color(0.20f, 0.64f, 0.34f, 0.96f), 10))
        {
            CompleteActiveFestivalMinigame();
            return;
        }

        // Mensajes de acción en vivo en la parte inferior de cada cámara
        Rect fb1 = new Rect(20f, vh - 72f, 440f, 28f);
        RealisticEnvironmentGenerator.DrawStyledPanel(fb1, "", new Color(0.24f, 0.72f, 1f), new Color(0.08f, 0.05f, 0.14f, 0.88f));
        RealisticEnvironmentGenerator.DrawStyledLabel(fb1, "J1: " + liveFeedbackP1, 11, TextAnchor.MiddleCenter, new Color(0.68f, 0.92f, 1f));

        if (currentMode != FiestaGameMode.Individual_1J)
        {
            Rect fb2 = new Rect(vw * 0.5f + 20f, vh - 72f, 440f, 28f);
            RealisticEnvironmentGenerator.DrawStyledPanel(fb2, "", new Color(1f, 0.42f, 0.36f), new Color(0.08f, 0.05f, 0.14f, 0.88f));
            RealisticEnvironmentGenerator.DrawStyledLabel(fb2, "J2: " + liveFeedbackP2, 11, TextAnchor.MiddleCenter, new Color(1f, 0.78f, 0.72f));
        }
    }

    void DrawFestivalPlayerCard(Rect box, FestivalParticipant fp, PlayerScore ps, int teamIdx, Color borderCol)
    {
        string header = currentMode == FiestaGameMode.Equipos_2vs2
            ? (teamIdx == 0 ? $"EQUIPO 1: {ps.playerName.ToUpperInvariant()} + LUCÍA" : $"EQUIPO 2: {ps.playerName.ToUpperInvariant()} + MATEO")
            : $"{ps.playerName.ToUpperInvariant()} ({ps.currentRank}° LUGAR GENERAL)";

        RealisticEnvironmentGenerator.DrawStyledCard(box, header, borderCol, new Color(0.08f, 0.10f, 0.15f, 0.88f), 11);

        int completedCount = 0;
        for (int i = 0; i < booths.Count; i++)
        {
            if (teamIdx == 0 ? booths[i].completedByP1 : booths[i].completedByP2) completedCount++;
        }

        RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 10f, box.y + 26f, box.width - 20f, 18f),
            $"DESAFÍOS ANDINOS: {completedCount}/6  |  MEDALLAS: 🥇{ps.goldMedals} 🥈{ps.silverMedals} 🥉{ps.bronzeMedals}", 10, TextAnchor.MiddleLeft, Color.white);

        RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 10f, box.y + 46f, box.width - 20f, 18f),
            $"PTS NIVEL 1: {ps.levelScores[0]} PTS  |  ACUMULADO 3 NIVELES: {ps.totalScore} PTS", 10, TextAnchor.MiddleLeft, new Color(1f, 0.88f, 0.35f));

        RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 10f, box.y + 66f, box.width - 20f, 18f),
            $"N1 (Fiesta): {ps.levelScores[0]}  |  N2 (Desafío): {ps.levelScores[1]}  |  N3 (Carrera): {ps.levelScores[2]}", 10, TextAnchor.MiddleLeft, new Color(0.75f, 0.92f, 1f));
    }

    void DrawLevel1ObjectiveBanner(float vw)
    {
        int p1Done = 0, p2Done = 0;
        for (int i = 0; i < booths.Count; i++)
        {
            if (booths[i].completedByP1) p1Done++;
            if (booths[i].completedByP2) p2Done++;
        }
        Rect objBox = new Rect(vw * 0.5f - 320f, 110f, 640f, 52f);
        RealisticEnvironmentGenerator.DrawStyledPanel(objBox,
            "🎯 OBJETIVO DEL NIVEL 1: LA GRAN FIESTA DE PUCARANI",
            new Color(1f, 0.82f, 0.22f, 0.95f), new Color(0.08f, 0.10f, 0.15f, 0.88f), 11);
        RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(objBox.x + 10f, objBox.y + 24f, objBox.width - 20f, 24f),
            $"Supera los 6 Desafíos Tradicionales (J1: {p1Done}/6 | J2: {p2Done}/6), suma puntos y recibe la bendición del Padre Justino (Escenario Norte) para avanzar al Taller (Nivel 2).",
            10, TextAnchor.MiddleCenter, new Color(0.95f, 0.95f, 0.88f));
    }

    void DrawPerCameraFiestaQuestion(FestivalParticipant fp, float vw, float vh)
    {
        // Dibujar EXCLUSIVAMENTE dentro de la mitad de cámara del jugador que activó la pregunta
        float camBaseX = (fp.playerIndex == 0 || currentMode == FiestaGameMode.Individual_1J) ? 24f : (vw * 0.5f + 24f);
        Rect qBox = new Rect(camBaseX, 175f, 590f, 195f);
        Color borderCol = fp.playerIndex == 0 ? new Color(0.24f, 0.78f, 1f) : new Color(1f, 0.45f, 0.36f);

        RealisticEnvironmentGenerator.DrawStyledPanel(qBox,
            $"{fp.competitorName.ToUpperInvariant()} — {fp.questionTitle} ({fp.questionTimer:0}s)",
            borderCol, new Color(0.08f, 0.05f, 0.15f, 0.96f), 11);

        RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(qBox.x + 14f, qBox.y + 30f, qBox.width - 28f, 34f),
            fp.questionText, 11, TextAnchor.MiddleCenter, Color.white);

        string[] keyHints = fp.playerIndex == 0 ? new[] { "[Z / Q]", "[X / E]", "[V / R]" } : new[] { "[NUM 1 / J]", "[NUM 2 / K]", "[NUM 3 / L]" };
        for (int i = 0; i < fp.questionOptions.Length; i++)
        {
            Rect optBtn = new Rect(qBox.x + 18f, qBox.y + 68f + i * 38f, qBox.width - 36f, 32f);
            if (RealisticEnvironmentGenerator.DrawStyledButton(optBtn,
                $"{keyHints[i]}  {fp.questionOptions[i]}", new Color(0.20f, 0.44f, 0.68f, 0.96f), 11))
            {
                AnswerPerCameraFiestaQuestion(fp, i);
            }
        }
    }

    void DrawNearbyBoothPrompt(float vw, float vh)
    {
        int maxP = currentMode == FiestaGameMode.Individual_1J ? 1 : 2;
        for (int pIdx = 0; pIdx < maxP; pIdx++)
        {
            var fp = participants[pIdx];
            float camCenterX = (pIdx == 0 || currentMode == FiestaGameMode.Individual_1J) ? (vw * 0.25f) : (vw * 0.75f);
            if (currentMode == FiestaGameMode.Individual_1J) camCenterX = vw * 0.5f;
            string keyHint = pIdx == 0 ? "[E / F]" : "[CTRL DER / PUNTO NUM]";

            if (padreJustinoTransform != null &&
                Vector2.Distance(new Vector2(fp.worldPos.x, fp.worldPos.z), new Vector2(0f, 48f)) < 8.5f)
            {
                Rect pr = new Rect(camCenterX - 270f, vh - 86f, 540f, 36f);
                if (RealisticEnvironmentGenerator.DrawStyledButton(pr,
                    $"🏆 {fp.competitorName.ToUpperInvariant()}: HABLAR CON PADRE JUSTINO — COMPLETAR NIVEL 1 ({keyHint})",
                    new Color(0.92f, 0.68f, 0.14f, 0.96f), 11))
                {
                    int leaderId = PersistentGameManager.Instance.GetOverallChampionPlayerId();
                    PersistentGameManager.Instance.OpenLevelPodium(0, leaderId, "NIVEL 1: LA GRAN FIESTA DE PUCARANI", "Nivel2_Recoleccion");
                }
                continue;
            }

            for (int b = 0; b < booths.Count; b++)
            {
                var booth = booths[b];
                if (Vector2.Distance(new Vector2(fp.worldPos.x, fp.worldPos.z), new Vector2(booth.worldPos.x, booth.worldPos.z)) < 6.5f)
                {
                    Rect pr = new Rect(camCenterX - 270f, vh - 86f, 540f, 36f);
                    RealisticEnvironmentGenerator.DrawStyledPanel(pr, "", booth.themeColor, new Color(0.08f, 0.05f, 0.12f, 0.95f));
                    if (RealisticEnvironmentGenerator.DrawStyledButton(pr,
                        $"★ {fp.competitorName.ToUpperInvariant()}: ENTRAR A {booth.title} ({keyHint}) ★", booth.themeColor, 10))
                    {
                        Start3DMinigameArena(booth);
                    }
                    break;
                }
            }
        }
    }

    void DrawFiestaPauseMenu(float vw, float vh)
    {
        RealisticEnvironmentGenerator.DrawSolidRect(new Rect(0f, 0f, vw, vh), new Color(0f, 0f, 0f, 0.62f));
        Rect box = new Rect(vw * 0.5f - 260f, vh * 0.5f - 185f, 520f, 370f);
        RealisticEnvironmentGenerator.DrawStyledPanel(box, "★ PAUSA — NIVEL 1: LA GRAN FIESTA DE PUCARANI ★",
            new Color(1f, 0.80f, 0.22f, 1f), new Color(0.10f, 0.06f, 0.14f, 0.98f), 15);

        RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 30f, box.y + 44f, 460f, 42f),
            "Los puntos acumulados en los 3 niveles se conservan en JSON automáticamente.",
            13, TextAnchor.MiddleCenter, Color.white);

        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 45f, box.y + 100f, 430f, 42f),
            "CONTINUAR EN LA GRAN FIESTA", new Color(0.20f, 0.62f, 0.32f, 0.96f), 14))
        {
            paused = false;
            Time.timeScale = 1f;
        }
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 45f, box.y + 152f, 208f, 42f),
            "IR A NIVEL 2 (DESAFÍO)", new Color(0.68f, 0.38f, 0.14f, 0.96f), 12))
        {
            paused = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene("Nivel2_Recoleccion");
        }
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 267f, box.y + 152f, 208f, 42f),
            "IR A NIVEL 3 (CARRERA)", new Color(0.18f, 0.46f, 0.74f, 0.96f), 12))
        {
            paused = false;
            Time.timeScale = 1f;
            FirstBikeLevel.LaunchWithMode(twoPlayers: true, stageIndex: 0);
            SceneManager.LoadScene("Mapa_Jugable");
        }
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 45f, box.y + 204f, 430f, 42f),
            "🏆 COMPLETAR FIESTA Y AVANZAR CON PADRE JUSTINO", new Color(0.84f, 0.56f, 0.12f, 0.96f), 13))
        {
            paused = false;
            Time.timeScale = 1f;
            int leaderId = PersistentGameManager.Instance.GetOverallChampionPlayerId();
            PersistentGameManager.Instance.OpenLevelPodium(0, leaderId, "NIVEL 1: LA GRAN FIESTA DE PUCARANI", "Nivel2_Recoleccion");
        }
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 45f, box.y + 256f, 430f, 42f),
            "VOLVER AL MENÚ PRINCIPAL", new Color(0.52f, 0.20f, 0.20f, 0.96f), 13))
        {
            paused = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene("Menu");
        }
    }
}
