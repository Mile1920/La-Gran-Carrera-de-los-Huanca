using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using Huancas.Minigames;

/// <summary>
/// NIVEL 1: LA GRAN FIESTA DE PUCARANI — LA BICICLETA DE LOS HUANCAS: LA GRAN CARRERA.
/// Plaza andina con DOS CÁMARAS INDEPENDIENTES (J1 izquierda, J2 derecha) y minijuegos tradicionales
/// vinculados a la historia de la bicicleta de los Huancas. Cada jugador tiene su propia PlayerMinigameSession:
///   1. La puntería del ciclista   2. Ritmo de los Andes   3. El desafío de los aros
///   4. Memoria de los Huancas     5. Preparación del campeón   +  Ofrenda a la Pachamama (cooperativo).
/// Entrar a un minijuego NO mueve ni bloquea al otro jugador.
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
        public bool walker;
        public Vector3 walkAxis;
        public float walkRange;
        public float walkSpeed;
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

    readonly List<FestivalParticipant> participants = new List<FestivalParticipant>();
    readonly List<FestivalBooth> booths = new List<FestivalBooth>();
    readonly List<AnimatedTownsperson> townspeople = new List<AnimatedTownsperson>();
    readonly List<FiestaCollectible> collectibles = new List<FiestaCollectible>();
    readonly List<FireworkSpark3D> fireworkSparks = new List<FireworkSpark3D>();
    readonly List<MinimapBlip> radarBlipsBuffer = new List<MinimapBlip>();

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

    float nextFireworkTimer = 0.8f;

    FiestaGameMode currentMode = FiestaGameMode.Rivales_2J;
    bool paused = false;
    string statusMessage = "¡BIENVENIDOS AL NIVEL 1: LA GRAN FIESTA DE PUCARANI! Dos jugadores con cámaras independientes. Supera los juegos tradicionales y habla con Padre Justino para avanzar al Nivel 2.";
    float statusTimer = 6.5f;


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
                title = "LA PUNTERÍA DEL CICLISTA",
                subtitle = "Lanza las fichas al blanco decorado con la chakana",
                npc = "Don Braulio (Maestro de Puntería)",
                pos = new Vector3(-34f, 0f, -18f),
                col = new Color(1.0f, 0.78f, 0.16f)
            },
            new
            {
                id = 1,
                title = "RITMO DE LOS ANDES",
                subtitle = "Sigue el compás de zampoña, quena, charango y bombo",
                npc = "Cholita Kantuta (Reina del Ritmo)",
                pos = new Vector3(-34f, 0f, 18f),
                col = new Color(0.95f, 0.22f, 0.62f)
            },
            new
            {
                id = 2,
                title = "EL DESAFÍO DE LOS AROS",
                subtitle = "Lanza aros a los objetivos artesanales de la feria",
                npc = "Amauta Calixto (Maestro de Aros)",
                pos = new Vector3(34f, 0f, -18f),
                col = new Color(0.18f, 0.82f, 1.0f)
            },
            new
            {
                id = 3,
                title = "MEMORIA DE LOS HUANCAS",
                subtitle = "Recuerda las señales y símbolos de la gran carrera",
                npc = "Abuela Pascuala (Guardiana de las Señales)",
                pos = new Vector3(34f, 0f, 18f),
                col = new Color(0.24f, 0.92f, 0.48f)
            },
            new
            {
                id = 4,
                title = "PREPARACIÓN DEL CAMPEÓN",
                subtitle = "Repara la bicicleta con la herramienta correcta",
                npc = "Mecánico Fermín (Taller de la Fiesta)",
                pos = new Vector3(0f, 0f, -4f),
                col = new Color(1.0f, 0.52f, 0.12f)
            },
            new
            {
                id = 5,
                title = "OFRENDA A LA PACHAMAMA (COOPERATIVO)",
                subtitle = "Los dos jugadores entregan la ofrenda por turnos",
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
            if (d.id == 0) // La puntería del ciclista: blanco decorado con motivos andinos
            {
                Part(bRoot, PrimitiveType.Cylinder, "Blanco_Exterior", new Vector3(0f, 3.0f, -4.5f), new Vector3(3.6f, 0.08f, 3.6f), new Color(0.72f, 0.16f, 0.18f), new Vector3(90f, 0f, 0f));
                Part(bRoot, PrimitiveType.Cylinder, "Blanco_Medio", new Vector3(0f, 3.0f, -4.42f), new Vector3(2.5f, 0.08f, 2.5f), new Color(0.95f, 0.93f, 0.86f), new Vector3(90f, 0f, 0f));
                Part(bRoot, PrimitiveType.Cylinder, "Blanco_Centro", new Vector3(0f, 3.0f, -4.34f), new Vector3(1.2f, 0.08f, 1.2f), new Color(1f, 0.84f, 0.22f), new Vector3(90f, 0f, 0f));
                Part(bRoot, PrimitiveType.Cube, "Chakana_Blanco", new Vector3(0f, 3.0f, -4.30f), new Vector3(0.5f, 0.12f, 0.06f), new Color(0.20f, 0.10f, 0.06f));
                Part(bRoot, PrimitiveType.Cylinder, "Soporte_Blanco", new Vector3(0f, 1.5f, -4.6f), new Vector3(0.2f, 1.5f, 0.2f), new Color(0.38f, 0.24f, 0.12f));
                for (int f = 0; f < 6; f++)
                    Part(bRoot, PrimitiveType.Cylinder, "Ficha_Muestra_" + f, new Vector3(-1.2f + f * 0.48f, 1.72f, -3.9f), new Vector3(0.3f, 0.04f, 0.3f), new Color(1f, 0.84f, 0.22f));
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
            else if (d.id == 4) // Preparación del campeón: banco de trabajo con rueda, cuadro y herramientas
            {
                Part(bRoot, PrimitiveType.Cylinder, "Rueda_Reparacion", new Vector3(-1.9f, 2.9f, -4.4f), new Vector3(1.7f, 0.07f, 1.7f), new Color(0.10f, 0.10f, 0.11f), new Vector3(90f, 0f, 0f));
                Part(bRoot, PrimitiveType.Cylinder, "Llanta_Interior", new Vector3(-1.9f, 2.9f, -4.34f), new Vector3(1.25f, 0.08f, 1.25f), new Color(0.62f, 0.66f, 0.72f), new Vector3(90f, 0f, 0f));
                Part(bRoot, PrimitiveType.Cylinder, "Eje_Rueda", new Vector3(-1.9f, 2.9f, -4.3f), new Vector3(0.22f, 0.12f, 0.22f), new Color(0.85f, 0.72f, 0.22f), new Vector3(90f, 0f, 0f));
                for (int sp = 0; sp < 6; sp++)
                    Part(bRoot, PrimitiveType.Cube, "Radio_" + sp, new Vector3(-1.9f, 2.9f, -4.32f), new Vector3(1.2f, 0.03f, 0.03f), new Color(0.8f, 0.8f, 0.85f), new Vector3(0f, 0f, sp * 30f));
                Part(bRoot, PrimitiveType.Cube, "Cuadro_Bicicleta_Taller", new Vector3(1.0f, 2.35f, -4.4f), new Vector3(2.0f, 0.12f, 0.12f), new Color(0.82f, 0.18f, 0.20f), new Vector3(0f, 0f, 18f));
                Part(bRoot, PrimitiveType.Cube, "Cuadro_Tubo2", new Vector3(1.0f, 2.05f, -4.4f), new Vector3(1.4f, 0.12f, 0.12f), new Color(0.82f, 0.18f, 0.20f), new Vector3(0f, 0f, -42f));
                Part(bRoot, PrimitiveType.Cube, "Llave_Fija", new Vector3(-0.2f, 1.74f, -3.95f), new Vector3(0.9f, 0.08f, 0.14f), new Color(0.65f, 0.68f, 0.75f), new Vector3(0f, 22f, 0f));
                Part(bRoot, PrimitiveType.Cylinder, "Lata_Aceite", new Vector3(0.9f, 1.85f, -3.95f), new Vector3(0.28f, 0.22f, 0.28f), new Color(0.92f, 0.72f, 0.20f));
                Part(bRoot, PrimitiveType.Cube, "Destornillador", new Vector3(1.6f, 1.72f, -3.95f), new Vector3(0.7f, 0.07f, 0.07f), new Color(0.88f, 0.40f, 0.30f), new Vector3(0f, -18f, 0f));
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

        // Estacionar 2 bicicletas MTB detalladas con radios y discos en el soporte
        var b1 = MountainBikeBuilder.BuildDetailedMtb(bikeRackTransform, "MTB_Aparcada_1", new Color(0.18f, 0.55f, 0.92f), new Color(1f, 0.85f, 0.2f), false);
        b1.localPosition = new Vector3(-1.8f, 0f, 0f);
        var b2 = MountainBikeBuilder.BuildDetailedMtb(bikeRackTransform, "MTB_Aparcada_2", new Color(0.92f, 0.25f, 0.18f), new Color(0.2f, 0.85f, 0.75f), false);
        b2.localPosition = new Vector3(1.8f, 0f, 0f);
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
            if (i % 3 == 0 && townspeople.Count > 0)
            {
                var wk = townspeople[townspeople.Count - 1];
                wk.walker = true;
                wk.walkAxis = (i % 2 == 0) ? Vector3.right : Vector3.forward;
                wk.walkRange = 3.2f;
                wk.walkSpeed = 0.55f;
            }
        }

        // Incorporación de los 3 Nuevos Personajes Oficiales de Pucarani en la Fiesta
        var braulioNpc = AndeanCharacterSystem.SpawnAndeanNpc(worldRoot, "DonBraulio", "Don_Braulio_Plaza", new Vector3(-6f, 0f, 44f), Quaternion.Euler(0f, 170f, 0f), 2.5f);
        if (braulioNpc != null) AddWorldLabel(braulioNpc.transform, "DON BRAULIO\n★ MAESTRO DE LOS HUANCAS ★", 2.9f, new Color(1f, 0.92f, 0.55f));

        var tomasaNpc = AndeanCharacterSystem.SpawnAndeanNpc(worldRoot, "DonaTomasa", "Dona_Tomasa_Plaza", new Vector3(-18f, 0f, 12f), Quaternion.Euler(0f, 90f, 0f), 2.4f);
        if (tomasaNpc != null) AddWorldLabel(tomasaNpc.transform, "DOÑA TOMASA\n★ ARTESANA DE PUCARANI ★", 2.8f, new Color(0.95f, 0.75f, 1f));

        var tatoNpc = AndeanCharacterSystem.SpawnAndeanNpc(worldRoot, "TatoHuanca", "Tato_Huanca_Plaza", new Vector3(18f, 0f, 12f), Quaternion.Euler(0f, -90f, 0f), 2.45f);
        if (tatoNpc != null) AddWorldLabel(tatoNpc.transform, "TATO HUANCA\n★ JUEZ DE CARRERA ★", 2.8f, new Color(0.45f, 0.95f, 1f));
    }

    static Transform AddWorldLabel(Transform parent, string label, float y, Color color) => AndeanCharacterSystem.AddWorldLabel(parent, label, y, color);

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
            AndeanCharacterSystem.ApplyStylizedMaterials(fp.visualModel, compName, accent);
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

        // Bicicleta opcional secundaria MTB detallada con radios y discos
        var bikeVis = MountainBikeBuilder.BuildDetailedMtb(root, "Bicicleta_Opcional_Transporte", accent, new Color(0.95f, 0.82f, 0.20f));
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
            paused = !paused;
            Time.timeScale = paused ? 0f : 1f;
            return;
        }
        if (paused) return;

        float dt = Time.deltaTime;
        statusTimer = Mathf.Max(0f, statusTimer - dt);

        // Ambos jugadores se mueven, saltan e impulsan en 3D en todo momento (con su propia cámara)
        UpdateParticipant3DMovementAndCamera(participants[0], keyboard, dt, true);
        if (currentMode != FiestaGameMode.Individual_1J)
        {
            UpdateParticipant3DMovementAndCamera(participants[1], keyboard, dt, false);
        }

        UpdateAnimatedCrowdAndCollectibles(dt);
        UpdateFestiveAttractionsAndFireworks(dt);

        // Cada jugador avanza SU propia sesión; entrar a un puesto nunca modifica al otro jugador
        UpdateMinigameSessions(keyboard, dt);
        CheckProximityToBoothsAndStage(keyboard);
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

        // Sesión de minijuego PROPIA de este jugador: solo él queda en su puesto; el otro jugador no se ve afectado
        var sess = sessions[fp.playerIndex & 1];
        bool locked = sess.IsActive;
        if (locked) { turn = 0f; forward = 0f; jumpPressed = false; dashPressed = false; toggleBikePressed = false; }

        if (toggleBikePressed)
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

        if (locked)
        {
            var standBooth = GetBoothById(sess.BoothId);
            if (standBooth != null)
            {
                Vector3 stand = GetSessionStandPos(standBooth, fp.playerIndex);
                float k = 1f - Mathf.Exp(-6f * dt);
                fp.worldPos.x = Mathf.Lerp(fp.worldPos.x, stand.x, k);
                fp.worldPos.z = Mathf.Lerp(fp.worldPos.z, stand.z, k);
                fp.headingYaw = Mathf.MoveTowardsAngle(fp.headingYaw, 180f, 360f * dt);
            }
        }

        // Limitar posición a la plaza y resolver colisiones sólidas contra muros/casas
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
            Vector3 camLocalOffset = locked ? new Vector3(0f, 3.6f, -5.6f) : new Vector3(0f, 5.2f, -9.2f);
            Vector3 camOffset = Quaternion.Euler(0f, fp.headingYaw, 0f) * camLocalOffset;
            Vector3 desiredCam = fp.worldPos + camOffset;
            fp.cam.transform.position = Vector3.Lerp(fp.cam.transform.position, desiredCam, 8.5f * dt);
            Vector3 lookAt = fp.worldPos + moveDir * 4.5f + new Vector3(0f, 1.8f, 0f);
            if (locked)
            {
                var lookBooth = GetBoothById(sess.BoothId);
                if (lookBooth != null) lookAt = new Vector3(fp.worldPos.x, 2.0f, lookBooth.worldPos.z - 4.2f);
            }
            fp.cam.transform.LookAt(lookAt);
        }
    }

    float GetGroundHeightForParticipant(FestivalParticipant fp)
    {
        // En la Plaza Principal: si el jugador sube por la Escalinata Central hacia el Escenario del Padre Justino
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
        List<Rect> activeObstacles = plazaSolidRects;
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
        bool isCrownChase = false;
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
        fp.worldPos.x = Mathf.Clamp(fp.worldPos.x, -50f, 50f);
        fp.worldPos.z = Mathf.Clamp(fp.worldPos.z, -46f, 55.5f);
    }

    Vector3 GetCurrentGoalPositionForPlayer(FestivalParticipant fp)
    {
        // Meta propia de cada jugador: su puesto activo o el primer desafío que le falta
        var s = sessions[fp.playerIndex & 1];
        if (s.IsActive)
        {
            var activeB = GetBoothById(s.BoothId);
            if (activeB != null) return activeB.worldPos;
        }

        for (int i = 0; i < booths.Count; i++)
        {
            bool done = fp.playerIndex == 0 ? booths[i].completedByP1 : booths[i].completedByP2;
            if (!done) return booths[i].worldPos;
        }
        return padreJustinoTransform != null ? padreJustinoTransform.position : new Vector3(0f, 0f, 48f);
    }

    // =========================================================================================
    // MINIJUEGOS DE LA FIESTA: UNA SESIÓN INDEPENDIENTE POR JUGADOR
    // Cada jugador tiene su PlayerMinigameSession (estado, temporizador, puntos, progreso y resultado propios).
    // No hay teletransportes ni variables globales de "minijuego activo": el otro jugador sigue libre.
    // =========================================================================================
    readonly PlayerMinigameSession[] sessions = { new PlayerMinigameSession(0), new PlayerMinigameSession(1) };
    readonly PlayerProgress[] progress = { new PlayerProgress(0), new PlayerProgress(1) };
    readonly CoopLink coopLink = new CoopLink();
    readonly SessionResult[] lastResult = new SessionResult[2];
    readonly float[] resultCardTimer = new float[2];
    readonly int[] lastEventSeen = new int[2];
    readonly List<SessionFx> sessionFx = new List<SessionFx>();
    int sessionSeedCounter = 17;

    sealed class SessionFx
    {
        public Transform t;
        public Vector3 from, to;
        public float life, duration, arc;
    }

    int ActivePlayerCount { get { return currentMode == FiestaGameMode.Individual_1J ? 1 : 2; } }

    FestivalBooth GetBoothById(int id)
    {
        for (int i = 0; i < booths.Count; i++) if (booths[i].boothId == id) return booths[i];
        return null;
    }

    Vector3 GetSessionStandPos(FestivalBooth b, int playerIdx)
    {
        float side = ActivePlayerCount == 1 ? 0f : (playerIdx == 0 ? -1.8f : 1.8f);
        return new Vector3(b.worldPos.x + side, 0f, b.worldPos.z - 1.6f);
    }

    /// <summary>Inicia el minijuego del puesto SOLO para el jugador indicado. El otro jugador no se modifica.</summary>
    public void OpenFestivalBoothForPlayer(int playerIdx, int boothIndex)
    {
        if (playerIdx < 0 || playerIdx >= ActivePlayerCount) return;
        if (boothIndex < 0 || boothIndex >= booths.Count) return;
        var s = sessions[playerIdx];
        if (s.IsActive) return;

        var booth = booths[boothIndex];
        var kind = (MinigameKind)booth.boothId;
        s.Begin(kind, sessionSeedCounter++ * 7919 + playerIdx, MinigameInfo.IsCooperative(kind) ? coopLink : null);
        s.BoothId = booth.boothId;
        lastEventSeen[playerIdx] = s.EventSeq;
        resultCardTimer[playerIdx] = 0f;

        var fp = participants[playerIdx];
        fp.mountedOnOptionalBike = false;
        fp.hasActiveQuestion = false;
        if (fp.bikeVisual != null) fp.bikeVisual.gameObject.SetActive(false);
        AndeanAudioSystem.Instance?.PlayBikeBell();
    }

    SessionInput BuildSessionInput(int p, Keyboard kb)
    {
        var inp = new SessionInput();
        bool solo = currentMode == FiestaGameMode.Individual_1J;
        if (p == 0)
        {
            inp.Up = kb.wKey.wasPressedThisFrame || (solo && kb.upArrowKey.wasPressedThisFrame);
            inp.Down = kb.sKey.wasPressedThisFrame || (solo && kb.downArrowKey.wasPressedThisFrame);
            inp.Left = kb.aKey.wasPressedThisFrame || (solo && kb.leftArrowKey.wasPressedThisFrame);
            inp.Right = kb.dKey.wasPressedThisFrame || (solo && kb.rightArrowKey.wasPressedThisFrame);
            inp.Action = kb.spaceKey.wasPressedThisFrame || (solo && kb.enterKey.wasPressedThisFrame);
            inp.Cancel = kb.backspaceKey.wasPressedThisFrame;
        }
        else
        {
            inp.Up = kb.upArrowKey.wasPressedThisFrame;
            inp.Down = kb.downArrowKey.wasPressedThisFrame;
            inp.Left = kb.leftArrowKey.wasPressedThisFrame;
            inp.Right = kb.rightArrowKey.wasPressedThisFrame;
            inp.Action = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.numpad0Key.wasPressedThisFrame;
            inp.Cancel = kb.deleteKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame;
        }
        return inp;
    }

    void UpdateMinigameSessions(Keyboard kb, float dt)
    {
        coopLink.Tick(dt);
        for (int p = 0; p < ActivePlayerCount; p++)
        {
            resultCardTimer[p] = Mathf.Max(0f, resultCardTimer[p] - dt);
            var s = sessions[p];
            if (!s.IsActive) continue;

            s.Tick(dt, BuildSessionInput(p, kb));

            if (s.EventSeq != lastEventSeen[p])
            {
                lastEventSeen[p] = s.EventSeq;
                SpawnSessionFx(p, s);
            }

            if (s.State == SessionState.Finished) CompleteMinigameSession(p);
            else if (s.State == SessionState.Idle) s.BoothId = -1; // el propio jugador salió del minijuego
        }
        UpdateSessionFx(dt);
    }

    void CompleteMinigameSession(int p)
    {
        var s = sessions[p];
        var r = s.Result;
        var booth = GetBoothById((int)s.Kind);
        s.BoothId = -1;
        if (r == null) { s.Reset(); return; }

        progress[p].Record(r);
        if (booth != null)
        {
            if (p == 0) { booth.completedByP1 = true; booth.bestScoreP1 = Mathf.Max(booth.bestScoreP1, r.Score); }
            else { booth.completedByP2 = true; booth.bestScoreP2 = Mathf.Max(booth.bestScoreP2, r.Score); }
        }

        PersistentGameManager.Instance.RecordPlayerMinigameResult(
            p, "L1_Fiesta_" + r.Kind, MinigameInfo.Title(r.Kind), 0,
            r.Score, r.Hits, r.Errors, r.Time, r.Medal, MinigameInfo.IsCooperative(r.Kind));

        if (currentMode == FiestaGameMode.Equipos_2vs2)
        {
            var mate = PersistentGameManager.Instance.GetPlayer(p + 2);
            mate.levelScores[0] += r.Score / 2;
            mate.RecalculateTotal();
        }

        lastResult[p] = r;
        resultCardTimer[p] = 8f;
        s.Reset();
        AndeanAudioSystem.Instance?.PlaySuccessChime();
    }

    // ---- Efectos 3D de cada jugador (fichas, aros y destellos) ----
    void SpawnSessionFx(int p, PlayerMinigameSession s)
    {
        var fp = participants[p];
        var booth = GetBoothById((int)s.Kind);
        if (booth == null || worldRoot == null) return;
        Color playerCol = p == 0 ? new Color(0.30f, 0.75f, 1f) : new Color(1f, 0.48f, 0.38f);
        Vector3 hand = fp.worldPos + Vector3.up * 1.7f;

        if (s.Kind == MinigameKind.Punteria || s.Kind == MinigameKind.Aros)
        {
            bool isRing = s.Kind == MinigameKind.Aros;
            float lx = isRing ? s.LastLandX * 2.6f : s.LastThrowCursor * 1.5f;
            Vector3 target = isRing
                ? new Vector3(booth.worldPos.x + lx, 2.0f, booth.worldPos.z - 4.2f)
                : new Vector3(booth.worldPos.x + lx, 2.9f, booth.worldPos.z - 4.25f);

            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = isRing ? "Aro_Lanzado_J" + (p + 1) : "Ficha_Lanzada_J" + (p + 1);
            go.transform.SetParent(worldRoot, false);
            go.transform.localScale = isRing ? new Vector3(0.85f, 0.05f, 0.85f) : new Vector3(0.34f, 0.05f, 0.34f);
            go.transform.rotation = isRing ? Quaternion.identity : Quaternion.Euler(90f, 0f, 0f);
            go.GetComponent<Renderer>().sharedMaterial = new Material(RealisticEnvironmentGenerator.LitShader) { color = isRing ? playerCol : new Color(1f, 0.84f, 0.2f) };
            Destroy(go.GetComponent<Collider>());
            sessionFx.Add(new SessionFx { t = go.transform, from = hand, to = target, life = 0f, duration = 0.55f, arc = 1.6f });
        }

        if (s.LastPoints > 0)
        {
            SpawnFireworkBurst3D(fp.worldPos + Vector3.up * 3.2f);
        }
    }

    void UpdateSessionFx(float dt)
    {
        for (int i = sessionFx.Count - 1; i >= 0; i--)
        {
            var f = sessionFx[i];
            if (f.t == null) { sessionFx.RemoveAt(i); continue; }
            f.life += dt;
            float u = Mathf.Clamp01(f.life / f.duration);
            f.t.position = Vector3.Lerp(f.from, f.to, u) + Vector3.up * (f.arc * 4f * u * (1f - u));
            if (f.life > f.duration + 1.4f)
            {
                Destroy(f.t.gameObject);
                sessionFx.RemoveAt(i);
            }
        }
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
            Vector3 walkOffset = Vector3.zero;
            if (tp.walker)
            {
                float ph = t * tp.walkSpeed + tp.phase;
                walkOffset = tp.walkAxis * (Mathf.Sin(ph) * tp.walkRange);
                float dirSign = Mathf.Cos(ph) >= 0f ? 1f : -1f;
                tp.root.localRotation = Quaternion.LookRotation(tp.walkAxis * dirSign, Vector3.up);
            }
            tp.root.localPosition = tp.basePos + walkOffset + new Vector3(0f, bob, 0f);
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
                if (sessions[pIdx].IsActive) continue; // quien está en un minijuego no recoge objetos de la plaza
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

        for (int pIdx = 0; pIdx < ActivePlayerCount; pIdx++)
        {
            var fp = participants[pIdx];
            if (sessions[pIdx].IsActive || fp.hasActiveQuestion) continue;
            bool pressed = pIdx == 0 ? interactP1 : interactP2;
            if (!pressed) continue;

            Vector2 pos = new Vector2(fp.worldPos.x, fp.worldPos.z);
            if (padreJustinoTransform != null && Vector2.Distance(pos, new Vector2(0f, 48f)) < 8.5f)
            {
                OpenLevelOnePodium();
                return;
            }

            for (int b = 0; b < booths.Count; b++)
            {
                if (Vector2.Distance(pos, new Vector2(booths[b].worldPos.x, booths[b].worldPos.z)) < 6.2f)
                {
                    OpenFestivalBoothForPlayer(pIdx, b);
                    break;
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
                string sym = b.boothId == 5 ? "C" : (i + 1).ToString();
                radarBlipsBuffer.Add(new MinimapBlip(b.worldPos, b.themeColor, sym, 1.35f));
            }
        }
    }

    // =========================================================================================
    // INTERFAZ: UNA TARJETA LIMPIA POR JUGADOR + PANEL DE MINIJUEGO SOLO EN SU PROPIA MITAD DE PANTALLA
    // =========================================================================================
    static void Fill(Rect r, Color c) { RealisticEnvironmentGenerator.DrawSolidRect(r, c); }
    static void Txt(Rect r, string t, int size, TextAnchor a, Color c) { RealisticEnvironmentGenerator.DrawStyledLabel(r, t, size, a, c); }

    static string KeyFor(int p, int dir) // 0 arriba, 1 derecha, 2 abajo, 3 izquierda
    {
        if (p == 0) return dir == 0 ? "W" : (dir == 1 ? "D" : (dir == 2 ? "S" : "A"));
        return dir == 0 ? "↑" : (dir == 1 ? "→" : (dir == 2 ? "↓" : "←"));
    }
    static string ActionKey(int p) { return p == 0 ? "ESPACIO" : "ENTER"; }
    static string CancelKey(int p) { return p == 0 ? "RETROCESO" : "SUPR"; }
    static string InteractKey(int p) { return p == 0 ? "E" : "CTRL DER"; }

    Rect HalfArea(int p)
    {
        if (ActivePlayerCount == 1) return new Rect(320f, 0f, 640f, 720f);
        return new Rect(p == 0 ? 0f : 640f, 0f, 640f, 720f);
    }

    static Color PlayerAccent(int p) { return p == 0 ? new Color(0.30f, 0.75f, 1f) : new Color(1f, 0.48f, 0.38f); }

    void OnGUI()
    {
        const float VirtualW = 1280f;
        const float VirtualH = 720f;
        Matrix4x4 prevMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / VirtualW, Screen.height / VirtualH, 1f));

        Color gold = new Color(1.0f, 0.80f, 0.20f, 1f);
        int count = ActivePlayerCount;

        if (count == 2) Fill(new Rect(VirtualW * 0.5f - 1.5f, 0f, 3f, VirtualH), new Color(0.05f, 0.04f, 0.08f, 0.9f));

        for (int p = 0; p < count; p++)
        {
            DrawFestivalPlayerCard(p);
            DrawPlayerSessionHud(p);
        }

        // Menú compacto superior derecho (sin título ni marcos pesados)
        if (!paused)
        {
            Rect mb = new Rect(VirtualW - 214f, 10f, 204f, 24f);
            if (RealisticEnvironmentGenerator.DrawStyledButton(mb, "🏆 BENDICIÓN DE PADRE JUSTINO", new Color(0.80f, 0.54f, 0.12f, 0.92f), 10))
            {
                int leaderId = PersistentGameManager.Instance.GetOverallChampionPlayerId();
                PersistentGameManager.Instance.OpenLevelPodium(0, leaderId, "NIVEL 1: LA GRAN FIESTA DE PUCARANI", "Nivel2_Recoleccion");
            }
            mb.y += 28f;
            string modeBtnLabel = currentMode == FiestaGameMode.Individual_1J
                ? "MODO: 1 JUGADOR"
                : (currentMode == FiestaGameMode.Equipos_2vs2 ? "MODO: 2VS2" : "MODO: 2 JUGADORES");
            if (RealisticEnvironmentGenerator.DrawStyledButton(mb, modeBtnLabel, new Color(0.20f, 0.42f, 0.60f, 0.92f), 10))
            {
                currentMode = (FiestaGameMode)(((int)currentMode + 1) % 3);
                PersistentGameManager.Instance.Set2v2TeamMode(currentMode == FiestaGameMode.Equipos_2vs2);
                for (int i = 0; i < sessions.Length; i++) sessions[i].Reset(); // cambio explícito de modo: se cierran las sesiones
                ConfigureTwoPlayerCameras();
            }
            mb.y += 28f;
            if (RealisticEnvironmentGenerator.DrawStyledButton(mb, "CLASIFICACIÓN [TAB]", new Color(0.28f, 0.34f, 0.58f, 0.92f), 10))
            {
                PersistentGameManager.Instance.showLeaderboardOverlay = !PersistentGameManager.Instance.showLeaderboardOverlay;
            }
        }

        // Pregunta de la fiesta: SOLO en la mitad de pantalla del jugador que recogió la estrella
        for (int pIdx = 0; pIdx < participants.Count; pIdx++)
        {
            if (participants[pIdx].hasActiveQuestion) DrawPerCameraFiestaQuestion(participants[pIdx], VirtualW, VirtualH);
        }

        if (!sessions[0].IsActive && !sessions[1].IsActive)
        {
            Txt(new Rect(VirtualW * 0.5f - 360f, VirtualH - 28f, 720f, 22f),
                "J1: WASD + E interactuar   ·   J2: Flechas + CTRL DER interactuar   ·   ESC pausa",
                11, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.82f));
        }

        if (paused) DrawFiestaPauseMenu(VirtualW, VirtualH);

        GUI.matrix = prevMatrix;

        // Minimapa circular y brújula en cada cámara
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

    void DrawFestivalPlayerCard(int p)
    {
        var ps = PersistentGameManager.Instance.GetPlayer(p);
        Rect h = HalfArea(p);
        Rect box = new Rect(h.x + 12f, 10f, 290f, 58f);
        Color accent = PlayerAccent(p);
        string head = ps.playerName.ToUpperInvariant();
        if (currentMode == FiestaGameMode.Equipos_2vs2) head += (p == 0 ? "  +  LUCÍA" : "  +  MATEO");

        RealisticEnvironmentGenerator.DrawStyledCard(box, head, accent, new Color(0.07f, 0.09f, 0.14f, 0.82f), 11);
        Txt(new Rect(box.x + 10f, box.y + 24f, 150f, 18f), "★ " + ps.totalScore + " pts", 12, TextAnchor.MiddleLeft, new Color(1f, 0.88f, 0.35f));
        Txt(new Rect(box.x + 150f, box.y + 24f, 130f, 18f), "🥇" + ps.goldMedals + " 🥈" + ps.silverMedals + " 🥉" + ps.bronzeMedals, 10, TextAnchor.MiddleRight, Color.white);
        for (int i = 0; i < 5; i++)
            Fill(new Rect(box.x + 10f + i * 22f, box.y + 46f, 18f, 5f), progress[p].IsDone((MinigameKind)i) ? accent : new Color(1f, 1f, 1f, 0.16f));
        Fill(new Rect(box.x + 10f + 5 * 22f + 8f, box.y + 46f, 18f, 5f), progress[p].IsDone(MinigameKind.OfrendaCoop) ? new Color(1f, 0.84f, 0.25f) : new Color(1f, 1f, 1f, 0.16f));
    }

    void DrawPlayerSessionHud(int p)
    {
        var s = sessions[p];
        Rect half = HalfArea(p);
        Color accent = PlayerAccent(p);
        if (s.IsActive) DrawActiveSessionPanel(p, s, half, accent);
        else if (resultCardTimer[p] > 0f && lastResult[p] != null) DrawResultCard(p, half, accent);
        else DrawBoothPrompt(p, half);
    }

    void DrawBoothPrompt(int p, Rect half)
    {
        var fp = participants[p];
        if (fp.hasActiveQuestion) return;
        Vector2 pos = new Vector2(fp.worldPos.x, fp.worldPos.z);
        Rect pr = new Rect(half.x + half.width * 0.5f - 250f, 720f - 70f, 500f, 32f);

        if (padreJustinoTransform != null && Vector2.Distance(pos, new Vector2(0f, 48f)) < 8.5f)
        {
            if (RealisticEnvironmentGenerator.DrawStyledButton(pr, "🏆 PADRE JUSTINO · COMPLETAR NIVEL 1  [" + InteractKey(p) + "]", new Color(0.88f, 0.62f, 0.14f, 0.95f), 11))
                OpenLevelOnePodium();
            return;
        }

        for (int b = 0; b < booths.Count; b++)
        {
            var booth = booths[b];
            if (Vector2.Distance(pos, new Vector2(booth.worldPos.x, booth.worldPos.z)) >= 6.2f) continue;
            var kind = (MinigameKind)booth.boothId;
            string label = "[" + InteractKey(p) + "]  " + MinigameInfo.Title(kind);
            if (MinigameInfo.IsCooperative(kind)) label += "  ·  COOPERATIVO (2 jugadores)";
            else if (progress[p].IsDone(kind)) label += "  ·  ✔ repetir";
            if (RealisticEnvironmentGenerator.DrawStyledButton(pr, label, booth.themeColor, 11))
                OpenFestivalBoothForPlayer(p, b);
            break;
        }
    }

    void OpenLevelOnePodium()
    {
        int leaderId = PersistentGameManager.Instance.GetOverallChampionPlayerId();
        PersistentGameManager.Instance.OpenLevelPodium(0, leaderId, "NIVEL 1: LA GRAN FIESTA DE PUCARANI", "Nivel2_Recoleccion");
    }

    void DrawResultCard(int p, Rect half, Color accent)
    {
        var r = lastResult[p];
        Rect box = new Rect(half.x + 90f, 720f - 210f, 460f, 150f);
        RealisticEnvironmentGenerator.DrawStyledCard(box, "RESULTADO · " + MinigameInfo.Title(r.Kind), accent, new Color(0.07f, 0.09f, 0.14f, 0.90f), 11);
        Txt(new Rect(box.x + 14f, box.y + 34f, box.width - 28f, 24f), r.Score + " puntos   ·   " + r.Hits + " aciertos   ·   " + r.Errors + " errores", 13, TextAnchor.MiddleCenter, Color.white);
        string medal = r.Medal == 3 ? "🥇 Medalla de oro" : (r.Medal == 2 ? "🥈 Medalla de plata" : (r.Medal == 1 ? "🥉 Medalla de bronce" : "Sin medalla · ¡inténtalo otra vez!"));
        Txt(new Rect(box.x + 14f, box.y + 62f, box.width - 28f, 26f), medal, 15, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.35f));
        int done = 0;
        for (int i = 0; i < 5; i++) if (progress[p].IsDone((MinigameKind)i)) done++;
        Txt(new Rect(box.x + 14f, box.y + 96f, box.width - 28f, 20f), "Desafíos completados: " + done + "/5   ·   camina a otro puesto cuando quieras", 11, TextAnchor.MiddleCenter, new Color(0.8f, 0.9f, 1f));
        Fill(new Rect(box.x + 14f, box.yMax - 22f, (box.width - 28f) * Mathf.Clamp01(resultCardTimer[p] / 8f), 3f), accent);
    }

    void DrawActiveSessionPanel(int p, PlayerMinigameSession s, Rect half, Color accent)
    {
        Rect box = new Rect(half.x + 50f, 720f - 292f, 540f, 244f);
        RealisticEnvironmentGenerator.DrawStyledCard(box, MinigameInfo.Title(s.Kind), accent, new Color(0.07f, 0.09f, 0.14f, 0.90f), 12);

        if (s.State == SessionState.WaitingPartner)
        {
            Txt(new Rect(box.x + 20f, box.y + 60f, box.width - 40f, 70f), "Esperando a tu compañero...\nEsta ofrenda necesita a LOS DOS jugadores", 15, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.45f));
            Txt(new Rect(box.x + 20f, box.yMax - 36f, box.width - 40f, 22f), CancelKey(p) + " para salir", 10, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.7f));
            return;
        }

        float rem = Mathf.Max(0f, s.TimeLimit - s.Elapsed);
        Txt(new Rect(box.xMax - 190f, box.y + 4f, 180f, 20f), "★ " + s.Score + "    ⏱ " + rem.ToString("0") + "s", 12, TextAnchor.MiddleRight, new Color(1f, 0.9f, 0.45f));
        float tFrac = Mathf.Clamp01(s.Elapsed / Mathf.Max(0.1f, s.TimeLimit));
        Fill(new Rect(box.x + 8f, box.y + 26f, box.width - 16f, 3f), new Color(1f, 1f, 1f, 0.12f));
        Fill(new Rect(box.x + 8f, box.y + 26f, (box.width - 16f) * (1f - tFrac), 3f), accent);
        Txt(new Rect(box.x + 14f, box.y + 32f, box.width - 28f, 18f), MinigameInfo.Hint(s.Kind), 10, TextAnchor.MiddleCenter, new Color(0.85f, 0.9f, 1f));

        Rect c = new Rect(box.x + 16f, box.y + 54f, box.width - 32f, 130f);
        switch (s.Kind)
        {
            case MinigameKind.Punteria: DrawPunteriaWidget(s, c); break;
            case MinigameKind.RitmoAndes: DrawRitmoWidget(p, s, c); break;
            case MinigameKind.Aros: DrawArosWidget(s, c); break;
            case MinigameKind.Memoria: DrawMemoriaWidget(p, s, c); break;
            case MinigameKind.Preparacion: DrawPreparacionWidget(p, s, c); break;
            case MinigameKind.OfrendaCoop: DrawCoopWidget(p, s, c); break;
        }

        if (s.FeedbackTimer > 0f)
            Txt(new Rect(box.x + 14f, box.yMax - 52f, box.width - 28f, 22f), s.Feedback, 12, TextAnchor.MiddleCenter, new Color(1f, 0.93f, 0.55f));
        Txt(new Rect(box.x + 14f, box.yMax - 28f, box.width - 28f, 20f), ActionKey(p) + " acción   ·   " + CancelKey(p) + " salir", 10, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.65f));
    }

    // ---- La puntería del ciclista ----
    void DrawPunteriaWidget(PlayerMinigameSession s, Rect c)
    {
        Rect track = new Rect(c.x + 10f, c.y + 34f, c.width - 20f, 28f);
        Fill(track, new Color(0.14f, 0.11f, 0.09f, 0.95f));
        float unit = track.width * 0.5f;
        float cx = track.x + (s.TargetX * 0.5f + 0.5f) * track.width;
        Fill(new Rect(cx - 0.45f * unit, track.y, 0.90f * unit, track.height), new Color(0.58f, 0.22f, 0.20f, 0.95f));
        Fill(new Rect(cx - 0.25f * unit, track.y, 0.50f * unit, track.height), new Color(0.92f, 0.92f, 0.86f, 0.95f));
        Fill(new Rect(cx - 0.10f * unit, track.y, 0.20f * unit, track.height), new Color(1f, 0.84f, 0.22f, 1f));
        float mx = track.x + (s.Cursor * 0.5f + 0.5f) * track.width;
        Fill(new Rect(mx - 2f, track.y - 8f, 4f, track.height + 16f), new Color(0.30f, 0.90f, 1f));
        Txt(new Rect(c.x, c.y + 70f, 80f, 20f), "FICHAS", 10, TextAnchor.MiddleLeft, new Color(1f, 1f, 1f, 0.75f));
        for (int i = 0; i < PlayerMinigameSession.PunteriaThrows; i++)
            Fill(new Rect(c.x + 70f + i * 28f, c.y + 76f, 20f, 10f), i >= s.Throws ? new Color(1f, 0.84f, 0.22f) : new Color(1f, 1f, 1f, 0.14f));
    }

    // ---- Ritmo de los Andes ----
    void DrawRitmoWidget(int p, PlayerMinigameSession s, Rect c)
    {
        string[] names = { "Zampoña", "Quena", "Charango", "Bombo" };
        int[] laneDir = { 3, 2, 0, 1 };
        Color[] cols = { new Color(0.96f, 0.72f, 0.18f), new Color(0.22f, 0.82f, 0.92f), new Color(0.92f, 0.28f, 0.60f), new Color(0.36f, 0.88f, 0.44f) };
        float laneW = 96f, gap = 8f;
        float total = 4f * laneW + 3f * gap;
        float x0 = c.x + (c.width - total) * 0.5f;
        float hitY = c.y + 86f;
        for (int lane = 0; lane < 4; lane++)
        {
            Rect lr = new Rect(x0 + lane * (laneW + gap), c.y, laneW, 100f);
            Fill(lr, new Color(1f, 1f, 1f, 0.06f));
            Txt(new Rect(lr.x, c.y + 104f, laneW, 22f), names[lane] + " [" + KeyFor(p, laneDir[lane]) + "]", 10, TextAnchor.MiddleCenter, cols[lane]);
        }
        Fill(new Rect(x0, hitY, total, 3f), new Color(1f, 0.86f, 0.3f));
        for (int i = 0; i < s.Notes.Count; i++)
        {
            var n = s.Notes[i];
            float dt = n.Time - s.Elapsed;
            if (dt < -0.4f || dt > 0.8f) continue;
            float y = hitY - dt * 100f;
            Color nc = n.State == 1 ? new Color(0.5f, 1f, 0.6f, 0.35f) : (n.State == 2 ? new Color(0.5f, 0.5f, 0.5f, 0.35f) : cols[n.Lane]);
            Fill(new Rect(x0 + n.Lane * (laneW + gap) + 10f, y - 7f, laneW - 20f, 14f), nc);
        }
    }

    // ---- El desafío de los aros ----
    void DrawArosWidget(PlayerMinigameSession s, Rect c)
    {
        Rect field = new Rect(c.x + 8f, c.y, 250f, 126f);
        Fill(field, new Color(0.18f, 0.12f, 0.08f, 0.95f));
        for (int i = 0; i < s.Targets.Count; i++)
        {
            var t = s.Targets[i];
            float px = field.x + (t.X * 0.5f + 0.5f) * field.width;
            float py = field.yMax - t.Y * field.height;
            float rad = t.Radius * field.width * 0.5f;
            Fill(new Rect(px - rad, py - rad, rad * 2f, rad * 2f), t.Ringed ? new Color(0.30f, 0.85f, 0.45f, 0.9f) : new Color(0.95f, 0.72f, 0.20f, 0.95f));
            Txt(new Rect(px - 16f, py - 8f, 32f, 16f), t.Points.ToString(), 9, TextAnchor.MiddleCenter, new Color(0.15f, 0.08f, 0.04f));
        }
        float gx = field.x + ((s.Stage == 0 ? s.AngleValue : s.LockedAngle) * 0.5f + 0.5f) * field.width;
        Fill(new Rect(gx - 1f, field.y, 2f, field.height), new Color(0.30f, 0.90f, 1f));
        if (s.Stage == 1)
            Fill(new Rect(field.x, field.yMax - s.PowerValue * field.height - 1f, field.width, 2f), new Color(1f, 1f, 1f));
        if (s.EventSeq > 0)
        {
            float lx = field.x + (s.LastLandX * 0.5f + 0.5f) * field.width;
            float ly = field.yMax - s.LastLandY * field.height;
            Fill(new Rect(lx - 3f, ly - 3f, 6f, 6f), new Color(1f, 0.35f, 0.30f));
        }
        Txt(new Rect(field.xMax + 14f, c.y + 6f, c.width - field.width - 36f, 24f), "Aros: " + s.RingsLeft, 14, TextAnchor.MiddleLeft, new Color(1f, 0.9f, 0.45f));
        Txt(new Rect(field.xMax + 14f, c.y + 34f, c.width - field.width - 36f, 40f), s.Stage == 0 ? "① Fija el ÁNGULO\n(línea celeste)" : "② Fija la FUERZA\n(línea blanca)", 11, TextAnchor.UpperLeft, Color.white);
        Txt(new Rect(field.xMax + 14f, c.y + 82f, c.width - field.width - 36f, 40f), "Los 4 objetivos = bonificación +25", 10, TextAnchor.UpperLeft, new Color(0.8f, 0.9f, 1f));
    }

    // ---- Memoria de los Huancas ----
    void DrawMemoriaWidget(int p, PlayerMinigameSession s, Rect c)
    {
        string[] names = { "Chakana", "Llama", "Sol", "Bicicleta" };
        Color[] cols = { new Color(0.96f, 0.72f, 0.18f), new Color(0.22f, 0.82f, 0.92f), new Color(0.95f, 0.45f, 0.22f), new Color(0.36f, 0.88f, 0.44f) };
        Vector2[] offs = { new Vector2(0f, -1f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(-1f, 0f) };
        Vector2 center = new Vector2(c.x + 140f, c.y + 62f);
        for (int sym = 0; sym < 4; sym++)
        {
            Rect pad = new Rect(center.x + offs[sym].x * 72f - 34f, center.y + offs[sym].y * 44f - 20f, 68f, 40f);
            bool lit = s.LitSymbol == sym;
            Fill(new Rect(pad.x - 2f, pad.y - 2f, pad.width + 4f, pad.height + 4f), lit ? Color.white : new Color(1f, 1f, 1f, 0.10f));
            Fill(pad, lit ? cols[sym] : cols[sym] * 0.40f);
            Txt(pad, names[sym] + "\n[" + KeyFor(p, sym) + "]", 9, TextAnchor.MiddleCenter, Color.white);
        }
        int len = 2 + s.MemRound;
        string phase = s.MemPhase == 0 ? "Observa la secuencia..." : (s.MemPhase == 1 ? "Tu turno: " + s.MemInputIdx + "/" + len : "Prepárate...");
        Txt(new Rect(c.x + 290f, c.y + 6f, c.width - 300f, 26f), "Ronda " + Mathf.Min(6, s.MemRound) + "/6", 14, TextAnchor.MiddleLeft, new Color(1f, 0.9f, 0.45f));
        Txt(new Rect(c.x + 290f, c.y + 38f, c.width - 300f, 24f), phase, 12, TextAnchor.MiddleLeft, Color.white);
        Txt(new Rect(c.x + 290f, c.y + 68f, c.width - 300f, 24f), "Intentos: " + new string('●', Mathf.Max(0, s.Lives)), 12, TextAnchor.MiddleLeft, new Color(1f, 0.55f, 0.50f));
    }

    // ---- Preparación del campeón ----
    void DrawPreparacionWidget(int p, PlayerMinigameSession s, Rect c)
    {
        if (s.TaskIdx >= s.Tasks.Count) return;
        string[] tools = { "Llave", "Bomba y parche", "Aceite", "Destornillador" };
        Color[] cols = { new Color(0.62f, 0.66f, 0.74f), new Color(0.30f, 0.62f, 0.92f), new Color(0.92f, 0.72f, 0.20f), new Color(0.88f, 0.40f, 0.30f) };
        Txt(new Rect(c.x, c.y, c.width, 16f), "Avería " + (s.TaskIdx + 1) + "/" + s.Tasks.Count, 10, TextAnchor.MiddleCenter, new Color(0.8f, 0.9f, 1f));
        Txt(new Rect(c.x, c.y + 16f, c.width, 30f), s.Tasks[s.TaskIdx].Problem.ToUpperInvariant(), 16, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.35f));
        float bonus = Mathf.Clamp01(1f - s.TaskTimer / 3f);
        Fill(new Rect(c.x + 40f, c.y + 50f, c.width - 80f, 5f), new Color(1f, 1f, 1f, 0.12f));
        Fill(new Rect(c.x + 40f, c.y + 50f, (c.width - 80f) * bonus, 5f), new Color(1f, 0.84f, 0.25f));
        float w = (c.width - 30f) / 4f;
        for (int t = 0; t < 4; t++)
        {
            Rect tr = new Rect(c.x + t * (w + 4f), c.y + 66f, w, 58f);
            Fill(tr, cols[t] * 0.55f);
            Fill(new Rect(tr.x, tr.y, tr.width, 3f), cols[t]);
            Txt(tr, "[" + KeyFor(p, t) + "]\n" + tools[t], 10, TextAnchor.MiddleCenter, Color.white);
        }
    }

    // ---- Ofrenda a la Pachamama (cooperativo) ----
    void DrawCoopWidget(int p, PlayerMinigameSession s, Rect c)
    {
        float x0 = c.x + 24f;
        float span = c.width - 48f;
        for (int i = 0; i < CoopLink.BeatCount; i++)
        {
            float x = x0 + i * span / (CoopLink.BeatCount - 1);
            Color owner = CoopLink.BeatOwner(i) == 0 ? new Color(0.30f, 0.75f, 1f) : new Color(1f, 0.48f, 0.38f);
            int st = coopLink.BeatState[i];
            Color col = st == 1 ? new Color(0.35f, 0.95f, 0.50f) : (st == 2 ? new Color(0.55f, 0.15f, 0.15f) : owner);
            float size = CoopLink.BeatOwner(i) == p ? 24f : 16f;
            Fill(new Rect(x - size * 0.5f, c.y + 44f - size * 0.5f, size, size), col);
        }
        float u = Mathf.Clamp01((coopLink.Clock - CoopLink.FirstBeat) / ((CoopLink.BeatCount - 1) * CoopLink.BeatGap));
        Fill(new Rect(x0 + u * span - 1.5f, c.y + 20f, 3f, 48f), Color.white);

        int next = -1;
        for (int i = 0; i < CoopLink.BeatCount; i++)
            if (coopLink.BeatState[i] == 0 && CoopLink.BeatTime(i) + CoopLink.Window > coopLink.Clock) { next = i; break; }
        bool mine = next >= 0 && CoopLink.BeatOwner(next) == p;
        string turn = next < 0 ? "¡Ofrenda completa!" : (mine ? "¡TU TURNO!" : "Turno de tu compañero");
        Color tc = mine ? new Color(1f, 0.88f, 0.3f) : new Color(0.8f, 0.9f, 1f);
        Txt(new Rect(c.x, c.y + 80f, c.width, 28f), turn, mine ? 18 : 13, TextAnchor.MiddleCenter, tc);
        Txt(new Rect(c.x, c.y + 108f, c.width, 20f), "Cadena x" + coopLink.Chain + "  ·  grande = tus golpes", 10, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.8f));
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
