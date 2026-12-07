using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// NIVEL 2: EL REPARTO Y EL DESPIECE — LA BICICLETA DE LOS HUANCA: LA GRAN CARRERA.
/// Integra el mapa real "Assets/Mapa_blender/Mapa_Pucarani completo.fbx" junto con la Plaza Principal,
/// Calles, Zona Comercial, Caminos Secundarios, Zona Rural, Taller, Espacios Ocultos y Puntos de Interés.
/// Incluye los 5 Minijuegos Exclusivos del Nivel 2 + el desafío cooperativo temporal "El Pedido Urgente",
/// puntuación individual persistente para Heleuterio (J1) y Silverio (J2), y Minimapa Circular + Brújula.
/// </summary>
public sealed class Nivel2Manager : MonoBehaviour
{
    static void SafeDestroy(Object obj)
    {
        if (obj == null) return;
        if (Application.isPlaying) Destroy(obj);
        else DestroyImmediate(obj);
    }

    // Etapas variadas del Minijuego 5: Reparación de Bicicleta
    struct RepairStageSpec
    {
        public string stageTitle;
        public string prompt;
        public string[] options;
        public int correctIndex;
    }

    static readonly RepairStageSpec[] TechnicalRepairStages =
    {
        new RepairStageSpec
        {
            stageTitle = "ETAPA 1 DE 5 · DIAGNÓSTICO DEL PROBLEMA",
            prompt = "La bicicleta pierde tracción al subir pendientes y la rueda trasera salta al pedalear fuerte. ¿Cuál es el diagnóstico técnico correcto?",
            options = new[]
            {
                "1) Desgaste en dientes del piñón trasero y cadena destensada",
                "2) Falta de pintura en el guardabarros delantero",
                "3) Exceso de aire en el timbre del manubrio"
            },
            correctIndex = 0
        },
        new RepairStageSpec
        {
            stageTitle = "ETAPA 2 DE 5 · SELECCIÓN DE HERRAMIENTA CORRECTA",
            prompt = "Para desmontar el piñón dañado y ajustar el eje trasero sin barrer las roscas, ¿qué herramientas debes seleccionar del tablero?",
            options = new[]
            {
                "1) Martillo de carpintero y serrucho de madera",
                "2) Extractor de piñón, llave fija de 15 mm y tronchacadenas",
                "3) Brocha de pintura y espátula de yeso"
            },
            correctIndex = 1
        },
        new RepairStageSpec
        {
            stageTitle = "ETAPA 3 DE 5 · ELECCIÓN DE PIEZA ADECUADA",
            prompt = "La etapa siguiente será el ascenso al Calvario. ¿Qué conjunto de repuesto ofrece la mejor relación de torque y resistencia?",
            options = new[]
            {
                "1) Piñón pequeño oxidado de paseo urbano (12 dientes)",
                "2) Cadena plástica decorativa sin lubricación",
                "3) Piñón de acero templado de montaña (22 dientes) + Cadena reforzada"
            },
            correctIndex = 2
        },
        new RepairStageSpec
        {
            stageTitle = "ETAPA 4 DE 5 · INSTALACIÓN Y CALIBRACIÓN DE TENSIÓN",
            prompt = "Instala el conjunto aplicando la holgura reglamentaria en la cadena (10 a 15 mm) y alineando la rueda en las punteras del cuadro:",
            options = new[]
            {
                "1) Calibrar tensión a 12 mm, centrar rueda y apretar tuercas a torque parejo",
                "2) Dejar la cadena totalmente suelta rozando el suelo",
                "3) Tensar al extremo hasta bloquear el giro de los pedales"
            },
            correctIndex = 0
        },
        new RepairStageSpec
        {
            stageTitle = "ETAPA 5 DE 5 · VERIFICACIÓN FINAL DE RODAJE Y FRENOS",
            prompt = "Antes de salir del taller hacia el Calvario, realiza la verificación final de seguridad:",
            options = new[]
            {
                "1) Salir sin probar frenos ni lubricar la transmisión",
                "2) Girar transmisión en vacío, lubricar eslabones y verificar frenado simétrico",
                "3) Aflojar el manubrio para que gire libremente sin control"
            },
            correctIndex = 1
        }
    };

    // Piezas para el Minijuego 3: Clasificación de Piezas
    struct PartClassificationItem
    {
        public string name;
        public string description;
        public bool isValidBikePart;
    }

    static readonly PartClassificationItem[] ClassificationCatalog =
    {
        new PartClassificationItem { name = "PIÑÓN DE ACERO TEMPLADO 22T", description = "Engranaje trasero con dientes intactos para ascenso andino.", isValidBikePart = true },
        new PartClassificationItem { name = "ESLABÓN DE CADENA FISURADO Y OXIDADO", description = "Pieza fatigada con riesgo de rotura inmediata en subida.", isValidBikePart = false },
        new PartClassificationItem { name = "ZAPATAS DE FRENO DE CAUCHO DE ALTA FRICCIÓN", description = "Par de pastillas nuevas para frenado seguro en tierra y roca.", isValidBikePart = true },
        new PartClassificationItem { name = "ENGRANAJE DE RELOJ DE PARED ANTIGUO", description = "Pieza de bronce ornamental que no pertenece a una bicicleta.", isValidBikePart = false },
        new PartClassificationItem { name = "RODAMIENTO SELLADO DE EJE CENTRAL (CAJA PEDALIER)", description = "Balero engrasado de giro suave sin juego axial.", isValidBikePart = true },
        new PartClassificationItem { name = "RAYO DOBLADO SIN ROSCA DE CABECILLA", description = "Varilla metálica deformada que descentra el aro de la rueda.", isValidBikePart = false }
    };

    // Tareas para el Minijuego 4: Organización del Taller
    struct WorkshopOrderTask
    {
        public string itemLabel;
        public string detail;
        public int correctStationIndex; // 0 = Bancada Transmisión, 1 = Bancada Ruedas/Frenos, 2 = Estante Cuadro/Dirección
    }

    static readonly WorkshopOrderTask[] OrganizationCatalog =
    {
        new WorkshopOrderTask { itemLabel = "CADENA REFORZADA, TRONCHACADENAS Y GRASA GRAFITADA", detail = "Componentes del sistema de tracción y pedaleo.", correctStationIndex = 0 },
        new WorkshopOrderTask { itemLabel = "LLAVE DE RAYOS, CÁMARA DE CAUCHO Y CABLES DE FRENO", detail = "Elementos de centrado de llantas y detención.", correctStationIndex = 1 },
        new WorkshopOrderTask { itemLabel = "JUEGO DE DIRECCIÓN, POTENCIA DE MANUBRIO Y TIJA DE ASIENTO", detail = "Componentes estructurales de control y postura.", correctStationIndex = 2 },
        new WorkshopOrderTask { itemLabel = "PLATOS DE BIELA, PEDALES METÁLICOS Y EXTRACTOR DE PIÑÓN", detail = "Conjunto de transmisión mecánica principal.", correctStationIndex = 0 },
        new WorkshopOrderTask { itemLabel = "ARO DE ALUMINIO 26\", PARCHES VULCANIZADOS Y BOMBA DE AIRE", detail = "Insumos de neumáticos y rodamiento.", correctStationIndex = 1 }
    };

    readonly List<ObjetoRecolectable> items = new List<ObjetoRecolectable>();
    readonly List<JugadorNivel2> players = new List<JugadorNivel2>();
    readonly List<MinimapBlip> radarBlipsBuffer = new List<MinimapBlip>();

    int repairStep;
    bool won, paused;
    float messageTimer;
    string message = "¡DOS RIVALES EN PUCARANI! Explora las zonas del pueblo, compite en los 5 minijuegos y repara tu bicicleta.";
    Text counterText, messageText, promptLeftText, promptRightText, scoreText, missionText, secondaryMissionText;
    GameObject pausePanel;
    Camera levelCamera, secondCamera;
    JugadorNivel2 playerOne, playerTwo;

    sealed class Pickup { public Transform target; public bool boost; public bool used; }
    readonly List<Pickup> pickups = new List<Pickup>();

    sealed class TreasureNode
    {
        public string uniqueId;
        public string title;
        public string hintText;
        public PointRewardType rewardType;
        public int pointValue;
        public Transform root;
        public bool collected;
    }
    readonly List<TreasureNode> treasures = new List<TreasureNode>();

    sealed class UrgentCargoNode
    {
        public string uniqueId;
        public string label;
        public bool isMarketProductForP1; // true = Producto de Mercado (Rol J1), false = Componente Mecánico (Rol J2)
        public Transform root;
        public bool collected;
    }
    readonly List<UrgentCargoNode> urgentCargos = new List<UrgentCargoNode>();

    readonly List<Transform> obstacles = new List<Transform>();
    readonly List<Transform> worldBillboards = new List<Transform>();
    readonly List<Transform> floatingRocks = new List<Transform>();
    readonly List<Transform> stationNpcs = new List<Transform>();
    readonly List<Rect> solidLevel2Rects = new List<Rect>();
    Transform questNpc, workshopRing;
    Light workshopReadyLight;

    // Estado INDEPENDIENTE por cámara para cada jugador (0 = Cámara Izquierda J1 Heleuterio, 1 = Cámara Derecha J2 Silverio)
    // De modo que cuando un jugador recolecta algo o entra a una pregunta/estación, SOLO afecta a su propia cámara.
    sealed class PerCameraModalStateL2
    {
        public int activeMinigameId; // 0=Ninguno, 1=Tesoros, 2=Vendedores, 3=Clasificar, 4=TallerOrg, 5=RepararBici, 6=PedidoCoop, 7=PreguntaRecoleccion
        public float timer;
        public int subStep;
        public int scoreEarned;
        public int hits;
        public int errors;
        public string collectedItemLabel;
        public int questionIndex;
    }

    readonly PerCameraModalStateL2[] playerModals =
    {
        new PerCameraModalStateL2(),
        new PerCameraModalStateL2()
    };

    string currentTreasureHint = "Pista de Tesoro: Revisa la Zona Comercial al Oeste y el Mirador Rural al Sur.";

    public void Register(ObjetoRecolectable item) { if (item != null && !items.Contains(item)) items.Add(item); }
    public void Register(JugadorNivel2 player) { if (player != null && !players.Contains(player)) players.Add(player); }

    void Start()
    {
        Time.timeScale = 1f;
        PersistentGameManager.Instance.SyncCurrentLevelFromScene("Nivel2_Recoleccion");

        foreach (var item in FindObjectsByType<ObjetoRecolectable>()) Register(item);
        foreach (var player in FindObjectsByType<JugadorNivel2>()) Register(player);
        playerOne = players.Find(player => player.PlayerNumber == 1);
        playerTwo = players.Find(player => player.PlayerNumber == 2);

        // Asignar valores diferenciados y distribuir los 6 encargos iniciales por los distritos ampliados de Pucarani
        int[] baseValues = { 20, 25, 30, 20, 25, 35 };
        Vector3[] spreadItemPositions =
        {
            new Vector3(-52f, 0.38f, -18f), // Sector Feria Comercial Sur-Oeste
            new Vector3(56f, 0.38f, -24f),  // Sector Rural Sur-Este
            new Vector3(-44f, 0.38f, 46f),  // Sector Residencial Nor-Oeste
            new Vector3(48f, 0.38f, 44f),   // Sector Agrícola Nor-Este
            new Vector3(0f, 0.38f, -64f),   // Avenida de Entrada Sur
            new Vector3(-66f, 0.38f, 14f)   // Gran Feria Oeste
        };
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] == null) continue;
            int val = baseValues[i % baseValues.Length];
            PointRewardType rt = (i % 2 == 0) ? PointRewardType.ObjetoEspecial : PointRewardType.MonedaEspecial;
            items[i].InitializeCompetitive(items[i].DisplayName, $"L2_Encargo_{i}_{items[i].DisplayName}", rt, val);
            if (i < spreadItemPositions.Length)
            {
                items[i].transform.position = spreadItemPositions[i];
            }
        }

        SetupVerticalSplitScreenCameras();
        RealisticEnvironmentGenerator.ApplyRealisticSkyAndPostProcessing(new Color(1f, 0.88f, 0.72f), 28f, -35f, 1.32f);
        UpgradeExistingSceneMaterialsToRealisticPbr();
        AudioListener.volume = PlayerPrefs.GetFloat("volumen_juego", 0.8f);
        AndeanAudioSystem.EnsureInstance();

        BuildExpandedPucaraniMapAndZones();
        BuildWorldFeatures();
        BuildRealisticAndeanLandscape();
        BuildAtmosphericParticles();
        BuildHud();
        UpdateScore();
        SetMessage(message);
    }

    void SetupVerticalSplitScreenCameras()
    {
        levelCamera = Camera.main;
        if (levelCamera == null) levelCamera = FindAnyObjectByType<Camera>();
        var secondCameraObject = GameObject.Find("Camera - Jugador 2");
        if (secondCameraObject != null) secondCamera = secondCameraObject.GetComponent<Camera>();
        if (secondCamera == null)
        {
            foreach (var candidate in FindObjectsByType<Camera>())
                if (candidate != levelCamera) { secondCamera = candidate; break; }
        }
        if (levelCamera != null && secondCamera == null)
        {
            var copy = Instantiate(levelCamera.gameObject);
            copy.name = "Camera - Jugador 2";
            copy.tag = "Untagged";
            secondCamera = copy.GetComponent<Camera>();
            var extraListener = copy.GetComponent<AudioListener>();
            if (extraListener != null) Destroy(extraListener);
        }

        if (levelCamera != null)
        {
            levelCamera.rect = new Rect(0f, 0f, 0.5f, 1f);
            levelCamera.fieldOfView = 60f;
            levelCamera.nearClipPlane = 0.15f;
            levelCamera.farClipPlane = 1400f;
            levelCamera.enabled = true;
        }
        if (secondCamera != null)
        {
            secondCamera.rect = new Rect(0.5f, 0f, 0.5f, 1f);
            secondCamera.fieldOfView = 60f;
            secondCamera.nearClipPlane = 0.15f;
            secondCamera.farClipPlane = 1400f;
            secondCamera.enabled = true;
        }
    }

    void UpgradeExistingSceneMaterialsToRealisticPbr()
    {
        // 1. Desactivar los muros invisibles estrechos ("Límites del área jugable") que encerraban a los jugadores
        var oldBounds = GameObject.Find("Límites del área jugable");
        if (oldBounds != null) oldBounds.SetActive(false);

        foreach (var col in FindObjectsByType<Collider>())
        {
            if (col == null) continue;
            string cn = col.gameObject.name;
            if (cn.Contains("Límite") || cn.Contains("Limite"))
            {
                col.enabled = false;
                col.gameObject.SetActive(false);
            }
        }

        // 2. Separar y ampliar las construcciones originales de la escena para abrir una Gran Plaza y Avenidas amplias
        solidLevel2Rects.Clear();
        // Registrar colisión de la Fuente de Piedra central
        RegisterSolidRectL2(0f, 0f, 4.4f, 4.4f);

        string[] expandableRoots =
        {
            "Casa de adobe norte", "Casa de adobe sur", "Vivienda rural oeste", "Vivienda rural este",
            "Posada del Altiplano", "Puesto del mercado", "Taller"
        };
        foreach (string rName in expandableRoots)
        {
            var go = GameObject.Find(rName);
            if (go != null)
            {
                Vector3 p = go.transform.position;
                go.transform.position = new Vector3(p.x * 2.55f, p.y, p.z * 2.35f);
                RegisterSolidRectL2(go.transform.position.x, go.transform.position.z, 8.5f, 8.5f);
            }
        }

        foreach (var r in FindObjectsByType<MeshRenderer>())
        {
            string n = r.gameObject.name;
            if (n.Contains("Cerro lejano") || n.Contains("Cumbre") || n.Contains("Montaña") || n.Contains("Tallo de ichu")
                || n.Contains("Límite") || n.Contains("Pampa") || n.Contains("Camino del pueblo")
                || n.Contains("Plazoleta") || n.Contains("Círculo central"))
            {
                r.gameObject.SetActive(false);
                continue;
            }
            if (n.Contains("Muros de adobe"))
                r.sharedMaterial = RealisticEnvironmentGenerator.GetAdobeWallMaterial(new Color(0.82f, 0.66f, 0.48f), new Vector2(3f, 2f));
            else if (n.Contains("Techo inclinado") || n.Contains("Cumbrera"))
                r.sharedMaterial = RealisticEnvironmentGenerator.GetTerracottaRoofMaterial(new Vector2(4f, 3f));
            else if (n.Contains("Puerta") || n.Contains("Poste") || n.Contains("Travesaño") || n.Contains("Tabla") || n.Contains("Marco") || n.Contains("Dintel"))
                r.sharedMaterial = RealisticEnvironmentGenerator.GetWoodMaterial(new Vector2(2f, 2f));
            else if (n.Contains("Zócalo") || n.Contains("Borde") || n.Contains("Piedra") || n.Contains("Chimenea"))
                r.sharedMaterial = RealisticEnvironmentGenerator.GetRockMaterial(new Color(0.45f, 0.42f, 0.38f), new Vector2(3f, 2f));
        }
    }

    /// <summary>
    /// Construye el Mapa Urbano y Rural Expandido de Pucarani (330m x 330m):
    /// Avenidas transversales, Gran Feria Comercial (Oeste), Zona Rural y Silos (Este),
    /// Complejo del Taller (Norte), Camino del Valle (Sur), Espacios Ocultos y Puntos de Interés.
    /// </summary>
    void BuildExpandedPucaraniMapAndZones()
    {
        var mapRoot = new GameObject("Mapa_Expandido_Pucarani_Nivel2").transform;

        // Nota: La red vial, plaza empedrada y senderos rurales están pintados orgánicamente sobre el
        // Terreno Unity (AndeanTerrainSystem.BuildVillageTerrain), sin cubos planos flotantes.

        // Barrios de Casonas Coloniales estilizadas de Pucarani a lo largo de las avenidas ampliadas
        Vector3[] houseLocations =
        {
            new Vector3(-36f, 0f, -34f), new Vector3(-36f, 0f, 34f),
            new Vector3(36f, 0f, -34f),  new Vector3(36f, 0f, 34f),
            new Vector3(-78f, 0f, -42f), new Vector3(-78f, 0f, 42f),
            new Vector3(78f, 0f, -42f),  new Vector3(78f, 0f, 42f),
            new Vector3(-34f, 0f, -82f), new Vector3(34f, 0f, -82f),
            new Vector3(-38f, 0f, 84f),  new Vector3(38f, 0f, 84f)
        };
        string[] housePrefabs =
        {
            "Prefabs/Entorno/Prefab_Casa_Adobe_A",
            "Prefabs/Entorno/Prefab_Casa_Adobe_B",
            "Prefabs/Entorno/Prefab_Posada_Andina"
        };
        for (int i = 0; i < houseLocations.Length; i++)
        {
            float yaw = houseLocations[i].x < 0f ? -90f : 90f;
            var hGo = AndeanCharacterSystem.SpawnStylizedPrefab(
                housePrefabs[i % housePrefabs.Length],
                mapRoot,
                "Casona_Pucarani_Expandida_" + (i + 1),
                houseLocations[i],
                Quaternion.Euler(0f, yaw, 0f),
                Vector3.one * 1.05f);
            if (hGo != null)
            {
                var bc = hGo.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, 2.2f, 0f);
                bc.size = new Vector3(8.8f, 4.4f, 7.0f);
            }
            RegisterSolidRectL2(houseLocations[i].x, houseLocations[i].z, 8.8f, 8.8f);
        }

        // 1. GRAN ZONA COMERCIAL / FERIA DE PUCARANI (Sector Oeste fuera de la calzada)
        var marketRoot = new GameObject("Zona_Comercial_Feria_Pucarani").transform;
        marketRoot.SetParent(mapRoot, false);
        marketRoot.position = new Vector3(-76f, 0f, 24f);

        for (int i = 0; i < 6; i++)
        {
            float sideX = (i % 2 == 0) ? -6.5f : 6.5f;
            float rowZ = -18f + (i / 2) * 18f;
            float yaw = (i % 2 == 0) ? 90f : -90f;
            var stall = AndeanCharacterSystem.SpawnStylizedPrefab(
                "Prefabs/Entorno/Prefab_Puesto_Mercado_Andino",
                marketRoot,
                "Puesto Comercial " + (i + 1),
                new Vector3(sideX, 0f, rowZ),
                Quaternion.Euler(0f, yaw, 0f),
                Vector3.one * 1.15f);
            if (stall != null)
            {
                var bc = stall.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, 1.3f, 0f);
                bc.size = new Vector3(4.8f, 2.6f, 3.0f);
            }
            RegisterSolidRectL2(-76f + sideX, 24f + rowZ, 4.2f, 5.2f);
        }
        worldBillboards.Add(AddWorldLabel(marketRoot, "GRAN FERIA COMERCIAL DE PUCARANI (OESTE)\n[INTERCAMBIO CON VENDEDORES]", 5.2f, new Color(1f, 0.88f, 0.35f)));

        // 2. GRAN ZONA RURAL Y VALLE AGRÍCOLA (Sector Este fuera de la calzada)
        var ruralRoot = new GameObject("Zona_Rural_Y_Caminos_Secundarios").transform;
        ruralRoot.SetParent(mapRoot, false);
        ruralRoot.position = new Vector3(76f, 0f, -28f);
        var corralRural = AndeanCharacterSystem.SpawnStylizedPrefab("Prefabs/Entorno/Prefab_Corral_Pirca", ruralRoot, "Corral de Piedra Norte", Vector3.zero, Quaternion.identity, Vector3.one);
        if (corralRural != null)
        {
            var bc = corralRural.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.7f, 0f);
            bc.size = new Vector3(13.8f, 1.4f, 13.8f);
        }
        var silo1 = AndeanCharacterSystem.SpawnStylizedPrefab("Prefabs/Entorno/Prefab_Silo_Andino", ruralRoot, "Silo Agrícola 1", new Vector3(10.5f, 0f, 6f), Quaternion.identity, Vector3.one);
        if (silo1 != null) { var sc = silo1.AddComponent<CapsuleCollider>(); sc.center = new Vector3(0f, 2.8f, 0f); sc.radius = 2.0f; sc.height = 5.8f; }
        var silo2 = AndeanCharacterSystem.SpawnStylizedPrefab("Prefabs/Entorno/Prefab_Silo_Andino", ruralRoot, "Silo Agrícola 2", new Vector3(10.5f, 0f, -6f), Quaternion.identity, Vector3.one);
        if (silo2 != null) { var sc = silo2.AddComponent<CapsuleCollider>(); sc.center = new Vector3(0f, 2.8f, 0f); sc.radius = 2.0f; sc.height = 5.8f; }
        RegisterSolidRectL2(76f, -28f, 14.4f, 14.4f);
        RegisterSolidRectL2(86.5f, -22f, 4.4f, 4.4f);
        RegisterSolidRectL2(86.5f, -34f, 4.4f, 4.4f);
        worldBillboards.Add(AddWorldLabel(ruralRoot, "ZONA RURAL Y SILOS AGRÍCOLAS (ESTE)\n[TESOROS Y REPUESTOS OCULTOS]", 5.2f, new Color(0.55f, 1f, 0.68f)));

        // 3. ESPACIOS OCULTOS Y PUNTOS DE INTERÉS DISTRIBUIDOS POR EL MAPA AMPLIADO (Minijuego 1)
        SpawnTreasureNode(mapRoot, "L2_Treasure_GoldChest_Rural", "Cofre de Oro de los Huanca",
            "Pista 1: Oculto junto a los Silos Agrícolas en la Zona Rural (Este, X=+72).", PointRewardType.MedallaOro, 50, new Vector3(72f, 0.35f, -12f), new Color(1f, 0.84f, 0.12f));
        SpawnTreasureNode(mapRoot, "L2_Treasure_Star_Market", "Estrella Comercial de Pucarani",
            "Pista 2: Al fondo de la Gran Feria Comercial (Oeste, X=-68).", PointRewardType.Estrella, 40, new Vector3(-68f, 0.38f, 22f), new Color(0.28f, 0.94f, 1f));
        SpawnTreasureNode(mapRoot, "L2_Treasure_Secret_South", "Reliquia Secreta del Camino Sur",
            "Pista 3: En el portal de piedra al extremo Sur (Z=-78).", PointRewardType.ObjetoSecreto, 25, new Vector3(26f, 0.38f, -78f), new Color(0.88f, 0.32f, 1f));
        SpawnTreasureNode(mapRoot, "L2_Treasure_Secret_NorthWest", "Herramienta Ancestral Escondida",
            "Pista 4: En el barrio colonial Noroeste (X=-58, Z=+62).", PointRewardType.ObjetoSecreto, 25, new Vector3(-58f, 0.38f, 62f), new Color(0.95f, 0.45f, 0.20f));
        SpawnTreasureNode(mapRoot, "L2_Treasure_SpecialCoin_Plaza", "Moneda Especial de la Plaza",
            "Pista 5: En el cruce de la Avenida Este-Oeste con la Plaza Central.", PointRewardType.MonedaEspecial, 15, new Vector3(14f, 0.38f, -14f), new Color(1f, 0.62f, 0.15f));
        SpawnTreasureNode(mapRoot, "L2_Treasure_SpecialCoin_East", "Moneda Especial del Mirador Este",
            "Pista 6: Por la avenida secundaria Noreste (X=+58, Z=+58).", PointRewardType.MonedaEspecial, 15, new Vector3(58f, 0.38f, 58f), new Color(1f, 0.62f, 0.15f));

        // 4. CARGAS PARA COOPERACIÓN TEMPORAL: "EL PEDIDO URGENTE" DISTRIBUIDAS EN FERIA (OESTE) Y TALLER/RURAL (ESTE)
        SpawnUrgentCargo(mapRoot, "L2_Urgent_Mkt1", "Alforja de Quinua Real (Rol J1)", true, new Vector3(-48f, 0.38f, -24f));
        SpawnUrgentCargo(mapRoot, "L2_Urgent_Mkt2", "Saco de Chuño Selecto (Rol J1)", true, new Vector3(-48f, 0.38f, 0f));
        SpawnUrgentCargo(mapRoot, "L2_Urgent_Mkt3", "Fardo de Tejido Aguayo (Rol J1)", true, new Vector3(-48f, 0.38f, 24f));

        SpawnUrgentCargo(mapRoot, "L2_Urgent_Mech1", "Caja de Rodamientos Sellados (Rol J2)", false, new Vector3(48f, 0.38f, -28f));
        SpawnUrgentCargo(mapRoot, "L2_Urgent_Mech2", "Bobina de Cable de Freno (Rol J2)", false, new Vector3(48f, 0.38f, 4f));
        SpawnUrgentCargo(mapRoot, "L2_Urgent_Mech3", "Tambor de Grasa Grafitada (Rol J2)", false, new Vector3(48f, 0.38f, 34f));
    }

    void SpawnTreasureNode(Transform parent, string id, string title, string hint, PointRewardType type, int pts, Vector3 pos, Color col)
    {
        var root = new GameObject("Tesoro_" + title).transform;
        root.SetParent(parent, false);
        root.position = pos;

        string prefabPath = type == PointRewardType.MedallaOro ? "Prefabs/Items/Prefab_Item_CofreOro"
            : (type == PointRewardType.Estrella ? "Prefabs/Items/Prefab_Item_EstrellaAndina" : "Prefabs/Items/Prefab_Item_MonedaAndina");
        AndeanCharacterSystem.SpawnStylizedPrefab(prefabPath, root, title + "_Modelo", Vector3.zero, Quaternion.identity, Vector3.one * 0.95f);
        var ltGo = new GameObject("Luz_Tesoro");
        ltGo.transform.SetParent(root, false);
        ltGo.transform.localPosition = new Vector3(0f, 0.7f, 0f);
        var lt = ltGo.AddComponent<Light>();
        lt.type = LightType.Point;
        lt.color = col;
        lt.intensity = 1.4f;
        lt.range = 4.5f;
        worldBillboards.Add(AddWorldLabel(root, $"★ {title.ToUpperInvariant()} (+{pts} PTS) ★\n[ACÉRCATE O PULSA E / ENTER]", 1.6f, col));

        treasures.Add(new TreasureNode
        {
            uniqueId = id,
            title = title,
            hintText = hint,
            rewardType = type,
            pointValue = pts,
            root = root,
            collected = false
        });
    }

    void SpawnUrgentCargo(Transform parent, string id, string label, bool forP1Market, Vector3 pos)
    {
        var root = new GameObject("PedidoUrgente_" + label).transform;
        root.SetParent(parent, false);
        root.position = pos;

        Color col = forP1Market ? new Color(0.22f, 0.75f, 1f) : new Color(1f, 0.45f, 0.28f);
        string prefabPath = forP1Market ? "Prefabs/Items/Prefab_Item_Chuno" : "Prefabs/Items/Prefab_Item_Tuercas";
        AndeanCharacterSystem.SpawnStylizedPrefab(prefabPath, root, label + "_Modelo", Vector3.zero, Quaternion.identity, Vector3.one * 0.95f);
        worldBillboards.Add(AddWorldLabel(root, $"PEDIDO URGENTE: {label}\n[RECOGER AUTOMÁTICO]", 1.35f, col));

        urgentCargos.Add(new UrgentCargoNode
        {
            uniqueId = id,
            label = label,
            isMarketProductForP1 = forP1Market,
            root = root,
            collected = false
        });
    }

    struct CollectionQuestionL2
    {
        public string prompt;
        public string[] options;
        public int correctIndex;
    }

    static readonly CollectionQuestionL2[] CollectionQuestions =
    {
        new CollectionQuestionL2
        {
            prompt = "¿Qué elemento de seguridad debes revisar antes de repartir encargos pesados en Pucarani?",
            options = new[] { "1) Frenos, presión de llantas y sujeción de la carga (+15 PTS)", "2) Solo tocar el timbre sin mirar el camino", "3) Quitar los pedales de la bicicleta" },
            correctIndex = 0
        },
        new CollectionQuestionL2
        {
            prompt = "¿Qué producto andino tradicional de Pucarani aporta energía duradera a los ciclistas?",
            options = new[] { "1) Aceite de cadena", "2) Quinua real, chuño y cebada del altiplano (+15 PTS)", "3) Tornillos oxidados" },
            correctIndex = 1
        },
        new CollectionQuestionL2
        {
            prompt = "Para entregar los encargos del pueblo a tiempo en dos zonas distintas, ¿qué conviene usar?",
            options = new[] { "1) Atajos y coordinación de zonas según la brújula (+15 PTS)", "2) Girar en círculos en la fuente", "3) Ignorar el mapa y chocar contra las casas" },
            correctIndex = 0
        }
    };

    void Update()
    {
        if (PersistentGameManager.Instance.showActivityResultModal ||
            PersistentGameManager.Instance.showLevelPodiumModal ||
            PersistentGameManager.Instance.showGrandFinaleCeremony)
        {
            if (playerOne != null) playerOne.inputLockedByModal = true;
            if (playerTwo != null) playerTwo.inputLockedByModal = true;
            return;
        }

        if (messageTimer > 0)
        {
            messageTimer -= Time.deltaTime;
            if (messageTimer <= 0 && messageText != null) messageText.text = "";
        }

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            if (playerModals[0].activeMinigameId != 0 || playerModals[1].activeMinigameId != 0)
            {
                ClosePlayerL2Modal(0);
                ClosePlayerL2Modal(1);
                return;
            }
            TogglePause();
            return;
        }

        if (paused) return;

        // Sincronizar bloqueo de movimiento independiente por jugador/cámara
        if (playerOne != null) playerOne.inputLockedByModal = (playerModals[0].activeMinigameId != 0);
        if (playerTwo != null) playerTwo.inputLockedByModal = (playerModals[1].activeMinigameId != 0);

        // Temporizadores e input independientes para cada cámara que tenga pregunta/minijuego abierto
        for (int pIdx = 0; pIdx < 2; pIdx++)
        {
            var m = playerModals[pIdx];
            if (m.activeMinigameId != 0)
            {
                m.timer -= Time.deltaTime;
                if (kb != null) HandlePerCameraModalKeyboardInput(pIdx, kb);
                if (m.timer <= 0f) FinalizePlayerL2Minigame(pIdx);
            }
        }

        // Atajos rápidos [1-5] y [R] (solo se activan para J1 cuando no tiene ventana abierta)
        if (kb != null && playerModals[0].activeMinigameId == 0)
        {
            if (kb.digit1Key.wasPressedThisFrame) { OpenPlayerL2Minigame(0, 1); }
            else if (kb.digit2Key.wasPressedThisFrame) { OpenPlayerL2Minigame(0, 2); }
            else if (kb.digit3Key.wasPressedThisFrame) { OpenPlayerL2Minigame(0, 3); }
            else if (kb.digit4Key.wasPressedThisFrame) { OpenPlayerL2Minigame(0, 4); }
            else if (kb.digit5Key.wasPressedThisFrame) { OpenPlayerL2Minigame(0, 5); }
            else if (kb.rKey.wasPressedThisFrame) { OpenPlayerL2Minigame(0, 6); }
        }

        // Colisiones sólidas físicas contra casas, puestos, corral, silos, fuente y límite del pueblo
        EnforceSolidCollisionsL2(playerOne);
        EnforceSolidCollisionsL2(playerTwo);

        // Interacción independiente de Heleuterio (J1) y Silverio (J2) con encargos y estaciones
        foreach (var player in players)
        {
            if (player == null || kb == null) continue;
            int pIdx = player.CompetitorId;
            if (playerModals[pIdx].activeMinigameId != 0) continue;

            var nearby = FindNearestItem(player.transform.position, 3.2f);
            bool pressedInteract = kb[player.InteractKey].wasPressedThisFrame ||
                                   (player.PlayerNumber == 2 && kb.enterKey.wasPressedThisFrame);

            if (nearby != null && (pressedInteract || Vector3.Distance(player.transform.position, nearby.transform.position) < 2.2f))
            {
                if (nearby.TryCollectByPlayer(pIdx))
                {
                    player.encargosRecolectados++;
                    AndeanAudioSystem.Instance?.PlayCoinSound();
                    int count = CollectedCount();
                    SetMessage($"¡{player.CompetitorName} (J{player.PlayerNumber}) recogió {nearby.DisplayName} (+{nearby.CustomPointValue} pts)!");
                    if (counterText != null) counterText.text = $"ENCARGOS {count}/6 (J1:{playerOne?.encargosRecolectados ?? 0} | J2:{playerTwo?.encargosRecolectados ?? 0})";
                    UpdateScore();

                    // Pregunta rápida EXCLUSIVA en la cámara del jugador que recolectó el encargo
                    OpenCollectionQuestionForPlayer(pIdx, nearby.DisplayName);

                    if (count >= 6)
                    {
                        if (missionText != null) missionText.text = "¡ENCARGOS LISTOS! VE AL TALLER (NORTE) O ABRE LA REPARACIÓN [5]";
                        HighlightWorkshopRing();
                    }
                }
                continue;
            }

            if (pressedInteract)
            {
                var workshop = GameObject.Find("Taller - entrada");
                if (workshop != null && Vector3.Distance(player.transform.position, workshop.transform.position) < 6.5f)
                {
                    OpenPlayerL2Minigame(pIdx, 5);
                    continue;
                }
                if (questNpc != null && Vector3.Distance(player.transform.position, questNpc.position) < 5.2f)
                {
                    OpenPlayerL2Minigame(pIdx, 2);
                    continue;
                }
                int stIdx = GetNearestStationNpcIndex(player.transform.position, 5.2f);
                if (stIdx >= 0)
                {
                    OpenPlayerL2Minigame(pIdx, stIdx == 0 ? 3 : (stIdx == 1 ? 4 : 6));
                    continue;
                }
            }
        }

        UpdateWorldFeatures();
        if (levelCamera != null && playerOne != null) FollowCamera(levelCamera, playerOne);
        if (secondCamera != null && playerTwo != null) FollowCamera(secondCamera, playerTwo);
    }

    int GetNearestStationNpcIndex(Vector3 pos, float maxDist)
    {
        for (int i = 0; i < stationNpcs.Count; i++)
        {
            if (stationNpcs[i] != null && Vector3.Distance(pos, stationNpcs[i].position) <= maxDist)
                return i;
        }
        return -1;
    }

    void BuildWorldFeatures()
    {
        var shader = RealisticEnvironmentGenerator.LitShader;

        // Doña Tomasa (Líder de Vendedores en la entrada de la Gran Feria Comercial Oeste)
        var npc = new GameObject("Doña Tomasa - Intercambio Comercial");
        questNpc = npc.transform;
        questNpc.position = new Vector3(-34f, 0f, 8f);
        questNpc.rotation = Quaternion.Euler(0, 95f, 0);
        questNpc.localScale = Vector3.one;

        var tomasaModel = AndeanCharacterSystem.SpawnCharacterPrefab(
            "Prefab_DonaTomasa", questNpc, "Modelo 3D Doña Tomasa",
            Vector3.zero, Quaternion.identity, 2.50f, AndeanCharacterSystem.CharacterAnimState.Idle);
        if (tomasaModel == null)
        {
            AndeanCharacterSystem.SpawnAndeanNpc(questNpc, AndeanCharacterSystem.CharacterRole.DonaTomasa, 2.50f);
        }
        worldBillboards.Add(AddWorldLabel(questNpc, "DOÑA TOMASA · INTERCAMBIO CON VENDEDORES\n[PULSA E / ENTER O TECLA 2]", 3.0f, new Color(1f, .92f, .64f)));

        BuildChallengeMasterNpcs();

        // Power-ups de impulso
        Vector3[] boostPositions = { new Vector3(0, .82f, -20), new Vector3(-2.2f, .82f, 8), new Vector3(2.2f, .82f, 27) };
        for (int i = 0; i < boostPositions.Length; i++)
        {
            var boostRoot = new GameObject("Power-up - impulso " + (i + 1)).transform;
            boostRoot.position = boostPositions[i];
            AndeanCharacterSystem.SpawnStylizedPrefab("Prefabs/Items/Prefab_Item_EstrellaAndina", boostRoot, "Impulso_Velocidad", Vector3.zero, Quaternion.identity, Vector3.one * 1.1f);
            pickups.Add(new Pickup { target = boostRoot, boost = true });
        }

        Vector3[] rockPositions = { new Vector3(-3.6f, 0f, -17), new Vector3(3.5f, 0f, 1), new Vector3(-3.5f, 0f, 23) };
        foreach (var pos in rockPositions)
        {
            var rock = RealisticEnvironmentGenerator.CreateRealisticBoulder(null, "Roca del camino", pos, new Vector3(1.85f, 1.15f, 1.55f), new Color(0.46f, 0.41f, 0.36f), true);
            obstacles.Add(rock.transform);
        }

        var workshopTrigger = GameObject.Find("Taller - entrada");
        Vector3 workshopPos = workshopTrigger != null ? workshopTrigger.transform.position : new Vector3(0, 0, 74f);
        if (workshopPos.z < 50f) workshopPos = new Vector3(0f, 0f, 74f);
        var umbralGo = AndeanCharacterSystem.SpawnStylizedPrefab(
            "Prefabs/Entorno/Prefab_Umbral_Taller_Andino",
            null,
            "Umbral_Taller_Don_Braulio",
            new Vector3(workshopPos.x, 0f, workshopPos.z),
            Quaternion.identity,
            Vector3.one);
        if (umbralGo == null)
        {
            umbralGo = new GameObject("Umbral_Taller_Don_Braulio");
            umbralGo.transform.position = new Vector3(workshopPos.x, 0f, workshopPos.z);
        }
        workshopRing = umbralGo.transform;
        var wLightGo = new GameObject("Luz_Umbral_Taller");
        wLightGo.transform.SetParent(workshopRing, false);
        wLightGo.transform.localPosition = new Vector3(0f, 1.8f, 0f);
        workshopReadyLight = wLightGo.AddComponent<Light>();
        workshopReadyLight.type = LightType.Point;
        workshopReadyLight.color = new Color(1f, 0.80f, 0.35f);
        workshopReadyLight.intensity = 1.6f;
        workshopReadyLight.range = 10f;
        worldBillboards.Add(AddWorldLabel(workshopRing, "TALLER DE LOS HUANCA (NORTE) · REPARACIÓN EN 5 ETAPAS\n[PULSA E / ENTER O TECLA 5]", 2.2f, new Color(1f, .92f, .58f)));

        BuildDonBraulioWorkshop(workshopPos);
        BuildVillageOrchardsAndCorrals();
    }

    /// <summary>
    /// Construye el Complejo del Taller de Don Braulio usando el Prefab estilizado de Blender
    /// junto con 2 MTB reales en exhibición, Don Braulio, Tato Huanca y faroles cálidos.
    /// </summary>
    void BuildDonBraulioWorkshop(Vector3 entryPos)
    {
        var tallerObj = GameObject.Find("Taller");
        if (tallerObj != null)
        {
            foreach (Transform ch in tallerObj.transform)
            {
                if (ch.name != "Taller - entrada")
                    ch.gameObject.SetActive(false);
            }
        }

        var root = new GameObject("Taller_Don_Braulio_Complejo").transform;
        root.position = new Vector3(entryPos.x, 0f, entryPos.z + 9f);

        AndeanCharacterSystem.SpawnStylizedPrefab(
            "Prefabs/Entorno/Prefab_Taller_Don_Braulio",
            root,
            "Edificio_Taller_Don_Braulio",
            Vector3.zero,
            Quaternion.Euler(0f, 180f, 0f),
            Vector3.one * 1.05f);

        worldBillboards.Add(AddWorldLabel(root, "TALLER DE BICICLETAS DON BRAULIO\n★ MAESTRO MECÁNICO DE LOS HUANCAS ★", 5.6f, new Color(1f, 0.94f, 0.55f)));

        // 2 bicicletas MTB detalladas en los puestos de armado dentro del taller
        var bike1 = MountainBikeBuilder.BuildDetailedMtb(root, "Bici_Taller_1", new Color(0.88f, 0.22f, 0.18f), new Color(0.98f, 0.78f, 0.16f), 0.95f);
        bike1.transform.localPosition = new Vector3(-2.2f, 0.05f, 1.0f);
        bike1.transform.localRotation = Quaternion.Euler(0f, 35f, 0f);

        var bike2 = MountainBikeBuilder.BuildDetailedMtb(root, "Bici_Taller_2", new Color(0.18f, 0.55f, 0.92f), new Color(0.98f, 0.78f, 0.16f), 0.95f);
        bike2.transform.localPosition = new Vector3(2.2f, 0.05f, 1.0f);
        bike2.transform.localRotation = Quaternion.Euler(0f, -35f, 0f);

        // Don Braulio (Maestro Mecánico de los Huancas) frente a su banco
        var donBraulioObj = AndeanCharacterSystem.SpawnCharacterPrefab(
            "Prefab_DonBraulio", root, "Don_Braulio_Maestro",
            new Vector3(-3.6f, 0.16f, 2.5f), Quaternion.Euler(0f, 175f, 0f),
            2.55f, AndeanCharacterSystem.CharacterAnimState.Idle);
        if (donBraulioObj != null)
            worldBillboards.Add(AddWorldLabel(donBraulioObj.transform, "DON BRAULIO\n★ MAESTRO MECÁNICO DE LOS HUANCAS ★", 2.95f, new Color(1f, 0.94f, 0.55f)));

        // Tato Huanca (Joven Aprendiz y Juez) junto al acceso del taller
        var tatoObj = AndeanCharacterSystem.SpawnCharacterPrefab(
            "Prefab_TatoHuanca", root, "Tato_Huanca_Aprendiz",
            new Vector3(2.4f, 0.16f, -1.6f), Quaternion.Euler(0f, 165f, 0f),
            2.45f, AndeanCharacterSystem.CharacterAnimState.Idle);
        if (tatoObj != null)
            worldBillboards.Add(AddWorldLabel(tatoObj.transform, "TATO HUANCA\n★ APRENDIZ MECÁNICO Y JUEZ DE PISTA ★", 2.85f, new Color(0.4f, 0.95f, 1f)));

        // Iluminación cálida interior del taller
        var lamp1 = new GameObject("Farol_Calido_Taller_1");
        lamp1.transform.SetParent(root, false);
        lamp1.transform.localPosition = new Vector3(-2.8f, 3.8f, 2.2f);
        var light1 = lamp1.AddComponent<Light>();
        light1.type = LightType.Point;
        light1.color = new Color(1f, 0.78f, 0.42f);
        light1.intensity = 2.6f;
        light1.range = 16f;

        var lamp2 = new GameObject("Farol_Calido_Taller_2");
        lamp2.transform.SetParent(root, false);
        lamp2.transform.localPosition = new Vector3(3.2f, 3.8f, 2.2f);
        var light2 = lamp2.AddComponent<Light>();
        light2.type = LightType.Point;
        light2.color = new Color(1f, 0.72f, 0.38f);
        light2.intensity = 2.4f;
        light2.range = 16f;

        float rz = entryPos.z + 9f;
        RegisterSolidRectL2(entryPos.x, rz + 6.2f, 16f, 1.2f);
        RegisterSolidRectL2(entryPos.x - 7.4f, rz, 1.2f, 13f);
        RegisterSolidRectL2(entryPos.x + 7.4f, rz, 1.2f, 13f);
        RegisterSolidRectL2(entryPos.x - 3.8f, rz + 4.4f, 4.8f, 1.8f);
        RegisterSolidRectL2(entryPos.x + 4.6f, rz - 1.8f, 3.0f, 2.2f);
    }

    /// <summary>
    /// Construye chacras andinas con surcos reales, corrales de pirca de piedra,
    /// cercos de madera, ichu dorado y cactus cardón.
    /// </summary>
    void BuildVillageOrchardsAndCorrals()
    {
        var root = new GameObject("Chacras_Y_Corrales_Andinos_Nivel2").transform;

        // 1. CHACRA DE PAPA Y QUINUA CON SURCOS ESCULPIDOS EN BLENDER (Sector Suroeste: X = -38, Z = -58)
        var plot1 = new GameObject("Chacra_Papas_Quinua").transform;
        plot1.SetParent(root, false);
        plot1.position = new Vector3(-38f, 0.01f, -58f);

        AndeanCharacterSystem.SpawnStylizedPrefab(
            "Prefabs/Entorno/Prefab_Chacra_Andina",
            plot1,
            "Terreno_Chacra_Esculpida",
            Vector3.zero,
            Quaternion.identity,
            Vector3.one);

        for (int row = -6; row <= 6; row += 3)
        {
            for (float px = -7f; px <= 7f; px += 2.8f)
            {
                AndeanCharacterSystem.SpawnStylizedPrefab(
                    "Prefabs/Entorno/Prefab_Mata_Cultivo_Andino",
                    plot1,
                    "Mata_Cultivo",
                    new Vector3(px, 0.28f, row),
                    Quaternion.Euler(0f, Mathf.Abs(px * 43f + row * 17f) % 360f, 0f),
                    Vector3.one * 1.15f);
            }
        }

        for (int f = -1; f <= 1; f += 2)
        {
            for (float fx = -6f; fx <= 6f; fx += 6f)
            {
                AndeanCharacterSystem.SpawnStylizedPrefab(
                    "Prefabs/Entorno/Prefab_Cerca_Madera",
                    plot1,
                    "Cerco_Chacra",
                    new Vector3(fx, 0f, f * 8.4f),
                    Quaternion.identity,
                    Vector3.one);
            }
        }
        RegisterSolidRectL2(-38f, -58f, 18.5f, 16.5f);

        // 2. CORRAL TRADICIONAL DE PIRCAS DE PIEDRA (Sector Sureste: X = 38, Z = -58)
        var corral = AndeanCharacterSystem.SpawnStylizedPrefab(
            "Prefabs/Entorno/Prefab_Corral_Pirca",
            root,
            "Corral_Piedra_Andino",
            new Vector3(38f, 0.02f, -58f),
            Quaternion.identity,
            Vector3.one);
        if (corral != null)
        {
            var bc = corral.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.7f, 0f);
            bc.size = new Vector3(14.5f, 1.4f, 14.5f);
        }
        RegisterSolidRectL2(38f, -58f, 14.8f, 14.8f);

        // 3. BOSQUE DE QUEÑUAS ANDINAS, ICHU DORADO Y CACTUS CARDÓN
        Vector3[] quenuaPositions =
        {
            new Vector3(-48f, 0f, -48f),
            new Vector3(-54f, 0f, -32f),
            new Vector3(-52f, 0f, -68f),
            new Vector3(48f, 0f, -48f),
            new Vector3(54f, 0f, -32f),
            new Vector3(52f, 0f, -68f),
            new Vector3(-20f, 0f, 88f),
            new Vector3(20f, 0f, 88f),
            new Vector3(0f, 0f, 102f)
        };
        for (int i = 0; i < quenuaPositions.Length; i++)
        {
            RealisticEnvironmentGenerator.CreateAndeanTree(root, quenuaPositions[i], 1.25f);
            AndeanCharacterSystem.SpawnStylizedPrefab(
                "Prefabs/Entorno/Prefab_Ichu_Paja",
                root,
                "Ichu_Orilla_" + i,
                quenuaPositions[i] + new Vector3(2.2f, 0f, -1.8f),
                Quaternion.Euler(0f, i * 47f, 0f),
                Vector3.one * 1.4f);
            if (i % 2 == 0)
            {
                AndeanCharacterSystem.SpawnStylizedPrefab(
                    "Prefabs/Entorno/Prefab_Cactus_Cardon",
                    root,
                    "Cardon_" + i,
                    quenuaPositions[i] + new Vector3(-3.0f, 0f, 2.5f),
                    Quaternion.Euler(0f, i * 65f, 0f),
                    Vector3.one * 1.05f);
            }
        }
    }

    void BuildChallengeMasterNpcs()
    {
        Vector3[] positions =
        {
            new Vector3(-24f, 0f, 48f),
            new Vector3(24f, 0f, 48f),
            new Vector3(0f, 0f, -44f)
        };
        float[] rotations = { 145f, -145f, 0f };
        string[] prefabIds = { "Prefab_Aldeano_1", "Prefab_Aldeano_2", "Prefab_Cholita_Magenta" };
        string[] labels =
        {
            "MAESTRO DE DESPIECE · CLASIFICACIÓN DE PIEZAS\n[E / ENTER O TECLA 3]",
            "JEFE DE BANCADA · ORGANIZACIÓN DEL TALLER\n[E / ENTER O TECLA 4]",
            "COORDINADOR COMERCIAL · EL PEDIDO URGENTE (COOP)\n[E / ENTER O TECLA R]"
        };
        Color[] colors =
        {
            new Color(0.95f, 0.58f, 0.14f),
            new Color(0.18f, 0.78f, 0.92f),
            new Color(0.24f, 0.88f, 0.46f)
        };

        for (int i = 0; i < positions.Length; i++)
        {
            var stRoot = new GameObject("Encargado_Minijuego_Nivel2_" + (i + 1)).transform;
            stRoot.position = positions[i];
            stRoot.rotation = Quaternion.Euler(0f, rotations[i], 0f);
            stRoot.localScale = Vector3.one;

            AndeanCharacterSystem.SpawnStylizedPrefab(
                "Prefabs/Entorno/Prefab_Farol_Colonial",
                stRoot,
                "Farol_Estacion_" + (i + 1),
                new Vector3(1.65f, 0f, 0.4f),
                Quaternion.Euler(0f, 180f, 0f),
                Vector3.one * 0.65f);

            AndeanCharacterSystem.SpawnCharacterPrefab(
                prefabIds[i],
                stRoot,
                "Modelo Encargado " + (i + 1),
                Vector3.zero,
                Quaternion.identity,
                2.50f,
                AndeanCharacterSystem.CharacterAnimState.Idle);

            worldBillboards.Add(AddWorldLabel(stRoot, labels[i], 3.0f, new Color(1f, 0.95f, 0.45f)));
            stationNpcs.Add(stRoot);
        }
    }

    void BuildRealisticAndeanLandscape()
    {
        var oldDecor1 = GameObject.Find("Decoracion_Surrealista_V3");
        if (oldDecor1 != null) SafeDestroy(oldDecor1);
        var oldDecor2 = GameObject.Find("Decoracion_Andina_V2");
        if (oldDecor2 != null) SafeDestroy(oldDecor2);

        if (GameObject.Find("Paisaje_Realista_Andino") != null) return;
        var root = new GameObject("Paisaje_Realista_Andino").transform;

        if (GameObject.Find("Terreno_Pucarani_Nivel2") == null)
        {
            AndeanTerrainSystem.BuildVillageTerrain(root);
        }
        else
        {
            AndeanTerrainSystem.BuildCordilleraHorizon(root, Vector3.zero, 1.05f);
        }

        Vector3[] treePositions =
        {
            new Vector3(-26f, 0f, -26f), new Vector3(26f, 0f, -26f),
            new Vector3(-26f, 0f, 26f),  new Vector3(26f, 0f, 26f),
            new Vector3(-48f, 0f, 14f),  new Vector3(48f, 0f, 14f),
            new Vector3(-32f, 0f, 68f),  new Vector3(32f, 0f, 68f),
            new Vector3(-45f, 0f, -68f), new Vector3(45f, 0f, -68f),
            new Vector3(-88f, 0f, -25f), new Vector3(88f, 0f, 25f)
        };
        for (int i = 0; i < treePositions.Length; i++)
        {
            RealisticEnvironmentGenerator.CreateAndeanTree(root, treePositions[i], 0.95f + (i % 3) * 0.18f);
        }

        Vector3[] boulderCoords =
        {
            new Vector3(-16f, 0f, -26f), new Vector3(17f, 0f, -22f),
            new Vector3(-29f, 0f, -8f),  new Vector3(29f, 0f, 14f),
            new Vector3(-19f, 0f, 26f),  new Vector3(20f, 0f, 24f)
        };
        foreach (var bPos in boulderCoords)
        {
            RealisticEnvironmentGenerator.CreateRealisticBoulder(root, "Peñasco Andino", bPos, new Vector3(2.8f, 1.7f, 2.4f), new Color(0.48f, 0.42f, 0.36f), true);
        }

        // Fuente Colonial de Piedra en la Plaza de Pucarani
        var well = AndeanCharacterSystem.SpawnStylizedPrefab(
            "Prefabs/Entorno/Prefab_Fuente_Colonial",
            root,
            "Fuente Colonial de la Plaza",
            Vector3.zero,
            Quaternion.identity,
            Vector3.one);
        if (well != null)
        {
            var wellCol = well.AddComponent<SphereCollider>();
            wellCol.center = new Vector3(0f, 0.8f, 0f);
            wellCol.radius = 2.4f;
        }
    }

#if UNITY_EDITOR
    public void EditorPreviewBuild()
    {
        SetupVerticalSplitScreenCameras();
        RealisticEnvironmentGenerator.ApplyRealisticSkyAndPostProcessing(new Color(1f, 0.88f, 0.72f), 28f, -35f, 1.32f);
        UpgradeExistingSceneMaterialsToRealisticPbr();
        BuildExpandedPucaraniMapAndZones();
        BuildWorldFeatures();
        BuildRealisticAndeanLandscape();
    }
#endif

    void BuildAtmosphericParticles()
    {
        if (GameObject.Find("Brisa_Dorada_Altiplano") != null) return;
        var go = new GameObject("Brisa_Dorada_Altiplano");
        go.transform.position = new Vector3(0, 2.5f, 0);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.75f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
        main.startColor = new Color(1f, 0.88f, 0.58f, 0.55f);
        main.maxParticles = 120;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission;
        emission.rateOverTime = 16f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(80f, 10f, 90f);
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        var particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
        if (particleShader != null) renderer.sharedMaterial = new Material(particleShader);
    }

    void HighlightWorkshopRing()
    {
        if (workshopReadyLight == null) return;
        workshopReadyLight.color = new Color(.25f, .96f, .48f);
        workshopReadyLight.intensity = 3.2f;
        workshopReadyLight.range = 14f;
    }

    void UpdateWorldFeatures()
    {
        float dt = Time.deltaTime;
        float t = Time.time;

        foreach (var pickup in pickups)
        {
            if (!pickup.used && pickup.target != null && pickup.target.gameObject.activeSelf)
                pickup.target.Rotate(0, 95f * dt, 0, Space.World);
        }
        for (int i = 0; i < treasures.Count; i++)
        {
            var tr = treasures[i];
            if (!tr.collected && tr.root != null)
                tr.root.Rotate(0f, 75f * dt, 0f, Space.World);
        }
        for (int i = 0; i < urgentCargos.Count; i++)
        {
            var uc = urgentCargos[i];
            if (!uc.collected && uc.root != null)
                uc.root.Rotate(0f, 85f * dt, 0f, Space.World);
        }

        if (workshopReadyLight != null)
        {
            workshopReadyLight.intensity = 1.6f + Mathf.Sin(t * 2.5f) * 0.4f;
        }
        if (levelCamera != null)
        {
            foreach (var bb in worldBillboards)
            {
                if (bb == null) continue;
                // Mostrar los letreros 3D solo cuando algún jugador esté a menos de 32m para evitar saturación visual
                bool nearAny = false;
                if (playerOne != null && Vector3.Distance(playerOne.transform.position, bb.position) < 32f) nearAny = true;
                if (playerTwo != null && Vector3.Distance(playerTwo.transform.position, bb.position) < 32f) nearAny = true;
                if (bb.gameObject.activeSelf != nearAny) bb.gameObject.SetActive(nearAny);
                if (!nearAny) continue;

                Vector3 dir = bb.position - levelCamera.transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.001f)
                    bb.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }
        }

        // Recolección de Tesoros (Minijuego 1), Cargas del Pedido Urgente (Coop), PowerUps y Rocas
        foreach (var player in players)
        {
            if (player == null) continue;

            // Tesoros en el mapa
            for (int i = 0; i < treasures.Count; i++)
            {
                var tr = treasures[i];
                if (!tr.collected && tr.root != null && Vector3.Distance(player.transform.position, tr.root.position) < 2.65f)
                {
                    tr.collected = true;
                    tr.root.gameObject.SetActive(false);
                    player.tesorosEncontrados++;
                    PersistentGameManager.Instance.TryClaimUniqueCollectible(
                        tr.uniqueId, player.CompetitorId, tr.rewardType, tr.title, tr.root.position, tr.pointValue);
                    UpdateScore();
                    SetMessage($"¡TESORO ENCONTRADO! {player.CompetitorName} descubrió {tr.title} (+{tr.pointValue} PTS)");

                    // Actualizar pista al siguiente tesoro disponible
                    UpdateNextTreasureHint();
                }
            }

            // Cargas de "El Pedido Urgente" (Rol J1: Mercado, Rol J2: Mecánico)
            for (int i = 0; i < urgentCargos.Count; i++)
            {
                var uc = urgentCargos[i];
                if (!uc.collected && uc.root != null && Vector3.Distance(player.transform.position, uc.root.position) < 2.5f)
                {
                    // Verificar rol diferenciado o permitir apoyo con bonificación mayor al rol titular
                    uc.collected = true;
                    uc.root.gameObject.SetActive(false);

                    bool matchesRole = (uc.isMarketProductForP1 && player.PlayerNumber == 1) || (!uc.isMarketProductForP1 && player.PlayerNumber == 2);
                    int pts = matchesRole ? 25 : 15;
                    if (uc.isMarketProductForP1) player.productosMercadoUrgente++;
                    else player.componentesMecanicosUrgente++;

                    PersistentGameManager.Instance.TryClaimUniqueCollectible(
                        uc.uniqueId, player.CompetitorId, PointRewardType.MisionCompletada, uc.label, uc.root.position, pts);
                    UpdateScore();
                    SetMessage($"¡PEDIDO URGENTE! {player.CompetitorName} recogió {uc.label} (+{pts} PTS)");

                    CheckUrgentOrderFieldCompletion();
                }
            }

            foreach (var pickup in pickups)
            {
                if (pickup.used || pickup.target == null || Vector3.Distance(player.transform.position, pickup.target.position) > 1.85f) continue;
                pickup.used = true;
                pickup.target.gameObject.SetActive(false);
                PersistentGameManager.Instance.AwardPoints(player.CompetitorId, PointRewardType.BonificacionHabilidad, 1, "Impulso de Velocidad", pickup.target.position, true, 15);
                UpdateScore();
                if (pickup.boost) player.ApplySpeedBoost(1.65f, 7f);
                SetMessage($"¡{player.CompetitorName} activó IMPULSO DE VELOCIDAD! (+15 PTS)");
            }

            foreach (var obstacle in obstacles)
            {
                if (obstacle != null && Vector3.Distance(player.transform.position, obstacle.position) < 1.35f && player.HitObstacle())
                {
                    PersistentGameManager.Instance.AwardPoints(player.CompetitorId, PointRewardType.Penalizacion, 1, "Choque con roca", player.transform.position, false, -5);
                    UpdateScore();
                    SetMessage($"¡{player.CompetitorName} chocó con una roca! (-5 PTS)");
                }
            }
        }
    }

    void UpdateNextTreasureHint()
    {
        for (int i = 0; i < treasures.Count; i++)
        {
            if (!treasures[i].collected)
            {
                currentTreasureHint = treasures[i].hintText;
                if (secondaryMissionText != null) secondaryMissionText.text = currentTreasureHint;
                return;
            }
        }
        currentTreasureHint = "¡Todos los tesoros de Pucarani fueron descubiertos!";
        if (secondaryMissionText != null) secondaryMissionText.text = currentTreasureHint;
    }

    void CheckUrgentOrderFieldCompletion()
    {
        int done = 0;
        for (int i = 0; i < urgentCargos.Count; i++)
            if (urgentCargos[i].collected) done++;

        if (done >= urgentCargos.Count)
        {
            int p1Contrib = (playerOne != null ? playerOne.productosMercadoUrgente + playerOne.componentesMecanicosUrgente : 3);
            int p2Contrib = (playerTwo != null ? playerTwo.productosMercadoUrgente + playerTwo.componentesMecanicosUrgente : 3);
            MinigameResult res = new MinigameResult
            {
                activityId = "L2_Coop_PedidoUrgente_Campo",
                activityTitle = "EL PEDIDO URGENTE (COOPERACIÓN TEMPORAL)",
                levelIndex = 1,
                modality = MinigameModality.CooperacionTemporal,
                p1ScoreEarned = 30,
                p2ScoreEarned = 30,
                p1TimeSeconds = 18f,
                p2TimeSeconds = 18f,
                p1ItemsCount = p1Contrib,
                p2ItemsCount = p2Contrib,
                p1BonusPoints = p1Contrib * 12,
                p2BonusPoints = p2Contrib * 12,
                p1Penalties = 0,
                p2Penalties = 0,
                summaryNote = "Roles diferenciados completados: Mercado (J1) + Mecánica (J2)"
            };
            PersistentGameManager.Instance.RecordMinigameResult(res, showModal: true);
            UpdateScore();
        }
    }

    void UpdateScore()
    {
        var p1 = PersistentGameManager.Instance.GetPlayer(0);
        var p2 = PersistentGameManager.Instance.GetPlayer(1);
        if (scoreText != null)
            scoreText.text = $"J1 HELEUTERIO: {p1.levelScores[1]} (TOT:{p1.totalScore}) | J2 SILVERIO: {p2.levelScores[1]} (TOT:{p2.totalScore})";
    }

    static GameObject MakePart(Transform parent, PrimitiveType type, string label, Vector3 localPosition, Vector3 scale, Color color, bool emissive = false, bool keepCollider = false)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = label;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = scale;
        var mat = new Material(RealisticEnvironmentGenerator.LitShader) { color = color };
        if (emissive && mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 1.45f);
        }
        part.GetComponent<Renderer>().sharedMaterial = mat;
        if (!keepCollider)
        {
            var collider = part.GetComponent<Collider>();
            if (collider != null) SafeDestroy(collider);
        }
        return part;
    }

    static GameObject MakePart(Transform parent, PrimitiveType type, string label, Vector3 localPosition, Vector3 scale, Material material, bool keepCollider = false)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = label;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = scale;
        if (material != null) part.GetComponent<Renderer>().sharedMaterial = material;
        if (!keepCollider)
        {
            var collider = part.GetComponent<Collider>();
            if (collider != null) SafeDestroy(collider);
        }
        return part;
    }

    void RegisterSolidRectL2(float centerX, float centerZ, float sizeX, float sizeZ)
    {
        solidLevel2Rects.Add(new Rect(centerX - sizeX * 0.5f, centerZ - sizeZ * 0.5f, sizeX, sizeZ));
    }

    void EnforceSolidCollisionsL2(JugadorNivel2 player, float radius = 0.88f)
    {
        if (player == null) return;
        Vector3 p3 = player.transform.position;
        Vector2 pos = new Vector2(Mathf.Clamp(p3.x, -96f, 96f), Mathf.Clamp(p3.z, -96f, 96f));

        for (int iter = 0; iter < 2; iter++)
        {
            for (int i = 0; i < solidLevel2Rects.Count; i++)
            {
                Rect r = solidLevel2Rects[i];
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

        // Separación física entre las 2 bicicletas para que no se atraviesen
        if (playerOne != null && playerTwo != null)
        {
            JugadorNivel2 other = (player == playerOne) ? playerTwo : playerOne;
            Vector2 otherPos = new Vector2(other.transform.position.x, other.transform.position.z);
            Vector2 diff = pos - otherPos;
            float minDist = 1.45f;
            float d = diff.magnitude;
            if (d > 0.001f && d < minDist)
            {
                pos += diff.normalized * ((minDist - d) * 0.5f);
            }
        }

        player.transform.position = new Vector3(pos.x, p3.y, pos.y);
    }

    static Transform AddWorldLabel(Transform parent, string label, float y, Color color)
    {
        var go = new GameObject("Diálogo - " + label, typeof(TextMesh));
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0, y, 0);
        var text = go.GetComponent<TextMesh>();
        text.text = label;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 46;
        text.characterSize = .044f;
        text.fontStyle = FontStyle.Bold;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = color;

        var shadowGo = new GameObject("Sombra", typeof(TextMesh));
        shadowGo.transform.SetParent(go.transform, false);
        shadowGo.transform.localPosition = new Vector3(.03f, -.03f, .02f);
        var shadow = shadowGo.GetComponent<TextMesh>();
        shadow.text = label;
        shadow.font = text.font;
        shadow.fontSize = text.fontSize;
        shadow.characterSize = text.characterSize;
        shadow.fontStyle = FontStyle.Bold;
        shadow.anchor = TextAnchor.MiddleCenter;
        shadow.alignment = TextAlignment.Center;
        shadow.color = new Color(.03f, .02f, .01f, .95f);
        return go.transform;
    }

    static void FollowCamera(Camera cameraToMove, JugadorNivel2 player)
    {
        Vector3 focus = player.transform.position;
        Vector3 backDir = Vector3.Lerp(Vector3.back, -player.transform.forward, 0.48f).normalized;
        Vector3 target = focus + backDir * 10.8f + Vector3.up * 7.2f;
        cameraToMove.transform.position = Vector3.Lerp(cameraToMove.transform.position, target, Time.deltaTime * 5.2f);
        cameraToMove.transform.LookAt(focus + player.transform.forward * 2.4f + Vector3.up * 1.45f);
    }

    ObjetoRecolectable FindNearestItem(Vector3 position, float radius)
    {
        ObjetoRecolectable best = null;
        float bestDistance = radius;
        foreach (var item in items)
            if (item != null && !item.Collected && item.gameObject.activeInHierarchy)
            {
                float d = Vector3.Distance(position, item.transform.position);
                if (d < bestDistance) { best = item; bestDistance = d; }
            }
        return best;
    }

    int CollectedCount()
    {
        int n = 0;
        foreach (var i in items)
            if (i == null || i.Collected || !i.gameObject.activeSelf) n++;
        return n;
    }

    void BuildHud()
    {
        var canvasObject = new GameObject("Interfaz - Nivel 2", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.matchWidthOrHeight = 0.5f;

        var dividerShadow = new GameObject("Borde separador vertical", typeof(RectTransform), typeof(Image));
        dividerShadow.transform.SetParent(canvas.transform, false);
        var shadowRect = dividerShadow.GetComponent<RectTransform>();
        shadowRect.anchorMin = new Vector2(0.5f, 0f);
        shadowRect.anchorMax = new Vector2(0.5f, 1f);
        shadowRect.sizeDelta = new Vector2(8f, 0f);
        var shadowImg = dividerShadow.GetComponent<Image>();
        shadowImg.color = new Color(.08f, .05f, .03f, .95f);
        shadowImg.raycastTarget = false;

        var divider = new GameObject("Separador vertical de pantalla", typeof(RectTransform), typeof(Image));
        divider.transform.SetParent(canvas.transform, false);
        var dividerRect = divider.GetComponent<RectTransform>();
        dividerRect.anchorMin = new Vector2(0.5f, 0f);
        dividerRect.anchorMax = new Vector2(0.5f, 1f);
        dividerRect.sizeDelta = new Vector2(3f, 0f);
        var dividerImage = divider.GetComponent<Image>();
        dividerImage.color = new Color(.94f, .72f, .28f, .95f);
        dividerImage.raycastTarget = false;

        counterText = AddText(canvas.transform, "ENCARGOS 0/6 (J1:0 | J2:0)", 20, TextAnchor.MiddleCenter,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(215, -28), new Vector2(405, 42),
            new Color(.10f, .07f, .04f, .90f));
        missionText = AddText(canvas.transform, "MISIÓN: Recolecta encargos, busca tesoros y repara la bicicleta", 15, TextAnchor.MiddleCenter,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(250, -68), new Vector2(475, 30),
            new Color(.14f, .10f, .06f, .86f));

        AddText(canvas.transform, "NIVEL 2 · EL DESAFÍO DE LOS HUANCAS (REPARTO Y TALLER)", 18, TextAnchor.MiddleCenter,
            new Vector2(.5f, 1f), new Vector2(.5f, 1f), new Vector2(0, -28), new Vector2(560, 42),
            new Color(.14f, .09f, .05f, .94f));

        scoreText = AddText(canvas.transform, "J1 HELEUTERIO: 0 | J2 SILVERIO: 0", 17, TextAnchor.MiddleCenter,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-245, -28), new Vector2(465, 42),
            new Color(.10f, .07f, .04f, .90f));
        secondaryMissionText = AddText(canvas.transform, currentTreasureHint, 14, TextAnchor.MiddleCenter,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-250, -68), new Vector2(475, 30),
            new Color(.14f, .10f, .06f, .86f));

        promptLeftText = AddText(canvas.transform, "J1 HELEUTERIO: WASD + [E] Interactuar | [1-5] Minijuegos | [TAB] Ranking", 15, TextAnchor.MiddleCenter,
            new Vector2(0.25f, 0f), new Vector2(0.25f, 0f), new Vector2(0, 20), new Vector2(650, 30),
            new Color(.08f, .14f, .24f, .88f));
        promptRightText = AddText(canvas.transform, "J2 SILVERIO: FLECHAS + [ENTER NUM] Interactuar | [R] Pedido Urgente", 15, TextAnchor.MiddleCenter,
            new Vector2(0.75f, 0f), new Vector2(0.75f, 0f), new Vector2(0, 20), new Vector2(650, 30),
            new Color(.24f, .09f, .08f, .88f));

        messageText = AddText(canvas.transform, "", 19, TextAnchor.MiddleCenter,
            new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0, 58), new Vector2(820, 38),
            new Color(.10f, .07f, .04f, .92f));

        pausePanel = BuildPanel(canvas.transform, "COMPETENCIA EN PAUSA — NIVEL 2",
            "Los puntos acumulados por Heleuterio y Silverio se guardan en JSON automáticamente.", false);
        BuildButton(pausePanel.transform, "CONTINUAR", TogglePause, new Vector2(-220, -115), new Vector2(190, 48));
        BuildButton(pausePanel.transform, "NIVEL 3: LA GRAN CARRERA ▶", () => { Time.timeScale = 1f; FirstBikeLevel.LaunchWithMode(twoPlayers: true, stageIndex: 0); SceneManager.LoadScene("Mapa_Jugable"); }, new Vector2(0, -115), new Vector2(250, 48));
        BuildButton(pausePanel.transform, "MENÚ PRINCIPAL", () => { Time.timeScale = 1f; SceneManager.LoadScene("Menu"); }, new Vector2(220, -115), new Vector2(190, 48));
    }

    GameObject BuildPanel(Transform parent, string title, string subtitle, bool active)
    {
        var panel = new GameObject(title, typeof(RectTransform), typeof(Image), typeof(Outline));
        panel.transform.SetParent(parent, false);
        var rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f);
        rt.sizeDelta = new Vector2(820, 380);
        panel.GetComponent<Image>().color = new Color(.12f, .09f, .06f, .96f);
        var outline = panel.GetComponent<Outline>();
        outline.effectColor = new Color(.92f, .70f, .28f, .92f);
        outline.effectDistance = new Vector2(2.5f, 2.5f);

        AddText(panel.transform, title, 30, TextAnchor.MiddleCenter, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -46), new Vector2(760, 58), new Color(.20f, .13f, .07f, .95f));
        AddText(panel.transform, subtitle, 20, TextAnchor.MiddleCenter, new Vector2(.5f, .68f), new Vector2(.5f, .68f), Vector2.zero, new Vector2(740, 96), Color.clear);
        panel.SetActive(active);
        return panel;
    }

    Text AddText(Transform parent, string value, int size, TextAnchor alignment, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 dimensions, Color backing)
    {
        var holder = new GameObject(value + " - panel", typeof(RectTransform), typeof(Image));
        holder.transform.SetParent(parent, false);
        var rt = holder.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.anchoredPosition = position;
        rt.sizeDelta = dimensions;
        var bg = holder.GetComponent<Image>();
        bg.color = backing;
        bg.raycastTarget = false;

        var textGo = new GameObject("Texto", typeof(RectTransform), typeof(Text), typeof(Outline));
        textGo.transform.SetParent(holder.transform, false);
        var textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(8, 2);
        textRt.offsetMax = new Vector2(-8, -2);

        var text = textGo.GetComponent<Text>();
        text.text = value;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.alignment = alignment;
        text.color = new Color(1f, .97f, .88f);
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;

        var outline = textGo.GetComponent<Outline>();
        outline.effectColor = new Color(.03f, .02f, .01f, .96f);
        outline.effectDistance = new Vector2(1.8f, -1.8f);
        return text;
    }

    void BuildButton(Transform parent, string label, UnityEngine.Events.UnityAction action, Vector2 position, Vector2 size)
    {
        var go = new GameObject("Botón " + label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.color = new Color(.68f, .36f, .14f);
        var btn = go.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(action);
        var outline = go.GetComponent<Outline>();
        outline.effectColor = new Color(1f, .80f, .32f, .85f);
        outline.effectDistance = new Vector2(1.5f, 1.5f);

        var labelText = AddText(go.transform, label, 18, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.clear);
        labelText.transform.parent.GetComponent<RectTransform>().offsetMin = Vector2.zero;
        labelText.transform.parent.GetComponent<RectTransform>().offsetMax = Vector2.zero;
    }

    /// <summary>
    /// Abre un minijuego o estación EXCLUSIVAMENTE en la cámara del jugador indicado (0=Izquierda J1, 1=Derecha J2).
    /// </summary>
    public void OpenPlayerL2Minigame(int pIdx, int minigameId)
    {
        if (paused) return;
        pIdx = Mathf.Clamp(pIdx, 0, 1);
        AndeanAudioSystem.Instance?.PlayBikeBell();
        var m = playerModals[pIdx];
        m.activeMinigameId = minigameId;
        m.timer = 26f;
        m.subStep = 0;
        m.scoreEarned = 0;
        m.hits = 0;
        m.errors = 0;
        m.collectedItemLabel = "";
    }

    void OpenCollectionQuestionForPlayer(int pIdx, string itemLabel)
    {
        if (paused) return;
        pIdx = Mathf.Clamp(pIdx, 0, 1);
        var m = playerModals[pIdx];
        m.activeMinigameId = 7;
        m.timer = 14f;
        m.subStep = 0;
        m.scoreEarned = 0;
        m.hits = 0;
        m.errors = 0;
        m.collectedItemLabel = itemLabel;
        m.questionIndex = UnityEngine.Random.Range(0, CollectionQuestions.Length);
    }

    void ClosePlayerL2Modal(int pIdx)
    {
        pIdx = Mathf.Clamp(pIdx, 0, 1);
        playerModals[pIdx].activeMinigameId = 0;
    }

    void HandlePerCameraModalKeyboardInput(int pIdx, Keyboard kb)
    {
        var m = playerModals[pIdx];
        int choice = -1;
        if (pIdx == 0)
        {
            if (kb.zKey.wasPressedThisFrame) choice = 0;
            else if (kb.xKey.wasPressedThisFrame) choice = 1;
            else if (kb.cKey.wasPressedThisFrame) choice = 2;
        }
        else
        {
            if (kb.numpad1Key.wasPressedThisFrame || kb.iKey.wasPressedThisFrame) choice = 0;
            else if (kb.numpad2Key.wasPressedThisFrame || kb.oKey.wasPressedThisFrame) choice = 1;
            else if (kb.numpad3Key.wasPressedThisFrame || kb.pKey.wasPressedThisFrame) choice = 2;
        }

        if (choice < 0) return;

        if (m.activeMinigameId == 7)
        {
            var q = CollectionQuestions[Mathf.Clamp(m.questionIndex, 0, CollectionQuestions.Length - 1)];
            if (choice == q.correctIndex)
            {
                m.scoreEarned += 15;
                m.hits++;
                AndeanAudioSystem.Instance?.PlaySuccessSound();
            }
            else
            {
                m.errors++;
                AndeanAudioSystem.Instance?.PlayHitSound();
            }
            FinalizePlayerL2Minigame(pIdx);
        }
        else if (m.activeMinigameId == 3 && choice <= 1)
        {
            var item = ClassificationCatalog[m.subStep % ClassificationCatalog.Length];
            EvaluatePartClassification(pIdx, (choice == 0) == item.isValidBikePart);
        }
        else if (m.activeMinigameId == 4)
        {
            var task = OrganizationCatalog[m.subStep % OrganizationCatalog.Length];
            if (choice == task.correctStationIndex)
            {
                m.scoreEarned += 25;
                m.hits++;
                AndeanAudioSystem.Instance?.PlaySuccessSound();
            }
            else
            {
                m.errors++;
                AndeanAudioSystem.Instance?.PlayHitSound();
            }
            m.subStep++;
            if (m.subStep >= OrganizationCatalog.Length) FinalizePlayerL2Minigame(pIdx);
        }
        else if (m.activeMinigameId == 5)
        {
            var stage = TechnicalRepairStages[Mathf.Clamp(m.subStep, 0, TechnicalRepairStages.Length - 1)];
            if (choice == stage.correctIndex)
            {
                m.scoreEarned += 30;
                m.hits++;
                m.subStep++;
                repairStep = Mathf.Max(repairStep, m.subStep);
                AndeanAudioSystem.Instance?.PlaySuccessSound();
                if (m.subStep >= TechnicalRepairStages.Length) FinalizePlayerL2Minigame(pIdx);
            }
            else
            {
                m.errors++;
                AndeanAudioSystem.Instance?.PlayHitSound();
            }
        }
    }

    void FinalizePlayerL2Minigame(int pIdx)
    {
        pIdx = Mathf.Clamp(pIdx, 0, 1);
        var m = playerModals[pIdx];
        int mgId = m.activeMinigameId;
        if (mgId == 0) return;
        m.activeMinigameId = 0;

        string pName = pIdx == 0 ? "Heleuterio" : "Silverio";
        Vector3 pPos = (pIdx == 0 && playerOne != null) ? playerOne.transform.position
                     : (pIdx == 1 && playerTwo != null) ? playerTwo.transform.position : Vector3.zero;

        if (mgId == 7)
        {
            if (m.scoreEarned > 0)
            {
                PersistentGameManager.Instance.AwardPoints(pIdx, PointRewardType.BonificacionHabilidad, 1, $"Pregunta de Recolección: {m.collectedItemLabel}", pPos, true, m.scoreEarned);
                SetMessage($"¡{pName} respondió correctamente (+{m.scoreEarned} PTS) en su cámara!");
            }
            else
            {
                SetMessage($"{pName} continuó su recorrido tras recoger {m.collectedItemLabel}.");
            }
            UpdateScore();
            return;
        }

        int finalPts = Mathf.Max(15, m.scoreEarned);
        string[] titles =
        {
            "",
            "Búsqueda del Tesoro",
            "Intercambio con Vendedores",
            "Clasificación de Piezas",
            "Organización del Taller",
            "Reparación de Bicicleta (5 Etapas)",
            "Pedido Urgente Cooperativo"
        };
        string actTitle = titles[Mathf.Clamp(mgId, 1, 6)];

        PersistentGameManager.Instance.AwardPoints(
            pIdx,
            mgId == 5 ? PointRewardType.MisionCompletada : PointRewardType.BonificacionHabilidad,
            Mathf.Max(1, m.hits),
            $"{actTitle} ({pName})",
            pPos,
            true,
            finalPts);

        UpdateScore();
        SetMessage($"¡{pName} (J{pIdx + 1}) completó {actTitle} (+{finalPts} PTS en su cámara)!");

        if (mgId == 1) PersistentGameManager.Instance.UnlockBicycleComponent(pIdx, "cuadro");
        if (mgId == 2) PersistentGameManager.Instance.UnlockBicycleComponent(pIdx, "neumaticos");
        if (mgId == 3) PersistentGameManager.Instance.UnlockBicycleComponent(pIdx, "cadena");
        if (mgId == 4) PersistentGameManager.Instance.UnlockBicycleComponent(pIdx, "pinion");

        if (mgId == 5)
        {
            won = true;
            // Desbloquear kit completo de mejoras de bicicleta para el Nivel 3 (Gran Carrera)
            PersistentGameManager.Instance.UnlockBicycleComponent(pIdx, "cuadro");
            PersistentGameManager.Instance.UnlockBicycleComponent(pIdx, "pinion");
            PersistentGameManager.Instance.UnlockBicycleComponent(pIdx, "cadena");
            PersistentGameManager.Instance.UnlockBicycleComponent(pIdx, "neumaticos");

            int leader = PersistentGameManager.Instance.GetPlayer(0).levelScores[1] >= PersistentGameManager.Instance.GetPlayer(1).levelScores[1] ? 0 : 1;
            PersistentGameManager.Instance.OpenLevelPodium(
                1,
                leader,
                "NIVEL 2: EL DESAFÍO DE LOS HUANCAS",
                "Mapa_Jugable");
        }
    }

    void PopulateRadarBlips()
    {
        radarBlipsBuffer.Clear();

        // Encargos principales
        for (int i = 0; i < items.Count; i++)
        {
            var it = items[i];
            if (it != null && !it.Collected && it.gameObject.activeInHierarchy)
                radarBlipsBuffer.Add(new MinimapBlip(it.transform.position, new Color(1f, 0.86f, 0.20f), "$", 1.25f));
        }

        // Tesoros y secretos (Minijuego 1)
        for (int i = 0; i < treasures.Count; i++)
        {
            var tr = treasures[i];
            if (!tr.collected && tr.root != null)
                radarBlipsBuffer.Add(new MinimapBlip(tr.root.position, new Color(0.95f, 0.35f, 1f), "★", 1.35f));
        }

        // Cargas de El Pedido Urgente (Coop)
        for (int i = 0; i < urgentCargos.Count; i++)
        {
            var uc = urgentCargos[i];
            if (!uc.collected && uc.root != null)
            {
                Color c = uc.isMarketProductForP1 ? new Color(0.25f, 0.80f, 1f) : new Color(1f, 0.48f, 0.25f);
                radarBlipsBuffer.Add(new MinimapBlip(uc.root.position, c, "P", 1.2f));
            }
        }

        // Vendedores y encargados de minijuegos
        if (questNpc != null)
            radarBlipsBuffer.Add(new MinimapBlip(questNpc.position, new Color(0.35f, 1f, 0.55f), "M", 1.3f));

        for (int i = 0; i < stationNpcs.Count; i++)
        {
            if (stationNpcs[i] != null)
                radarBlipsBuffer.Add(new MinimapBlip(stationNpcs[i].position, new Color(0.25f, 0.92f, 1f), "M", 1.25f));
        }
    }

    void OnGUI()
    {
        const float VirtualW = 1280f;
        const float VirtualH = 720f;
        Matrix4x4 prevMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / VirtualW, Screen.height / VirtualH, 1f));

        bool anyTournamentModal = PersistentGameManager.Instance.showActivityResultModal ||
                                  PersistentGameManager.Instance.showLevelPodiumModal ||
                                  PersistentGameManager.Instance.showGrandFinaleCeremony;

        // Barra superior central de acceso rápido (solo si J1 está libre y no hay modal global)
        if (!paused && !anyTournamentModal)
        {
            Rect bar = new Rect(VirtualW * 0.5f - 460f, 78f, 920f, 32f);
            RealisticEnvironmentGenerator.DrawStyledPanel(bar, "", new Color(0.95f, 0.76f, 0.22f, 0.95f), new Color(0.08f, 0.05f, 0.03f, 0.92f));

            float bw = 126f;
            float bx = bar.x + 6f;
            if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(bx, bar.y + 3f, bw, 25f), "[1] TESOROS", new Color(0.68f, 0.46f, 0.12f, 0.96f), 11))
                OpenPlayerL2Minigame(0, 1);
            if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(bx + 130f, bar.y + 3f, bw, 25f), "[2] VENDEDORES", new Color(0.18f, 0.54f, 0.32f, 0.96f), 11))
                OpenPlayerL2Minigame(0, 2);
            if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(bx + 260f, bar.y + 3f, bw, 25f), "[3] CLASIFICAR", new Color(0.18f, 0.48f, 0.78f, 0.96f), 11))
                OpenPlayerL2Minigame(0, 3);
            if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(bx + 390f, bar.y + 3f, bw, 25f), "[4] TALLER ORG", new Color(0.56f, 0.26f, 0.74f, 0.96f), 11))
                OpenPlayerL2Minigame(0, 4);
            if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(bx + 520f, bar.y + 3f, bw, 25f), "[5] REPARAR BICI", new Color(0.84f, 0.32f, 0.16f, 0.96f), 11))
                OpenPlayerL2Minigame(0, 5);
            if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(bx + 650f, bar.y + 3f, bw, 25f), "[R] PEDIDO COOP", new Color(0.16f, 0.64f, 0.56f, 0.96f), 11))
                OpenPlayerL2Minigame(0, 6);
            if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(bx + 780f, bar.y + 3f, 128f, 25f), "NIVEL 3 ▶", new Color(0.72f, 0.20f, 0.38f, 0.96f), 11))
            {
                Time.timeScale = 1f;
                FirstBikeLevel.LaunchWithMode(twoPlayers: true, stageIndex: 0);
                SceneManager.LoadScene("Mapa_Jugable");
            }
        }

        // Dibujar el modal INDEPENDIENTE solo en la mitad de pantalla del jugador que lo activó
        for (int pIdx = 0; pIdx < 2; pIdx++)
        {
            if (playerModals[pIdx].activeMinigameId != 0 && !anyTournamentModal)
            {
                DrawPerCameraL2Modal(pIdx, VirtualW, VirtualH);
            }
        }

        GUI.matrix = prevMatrix;

        // Minimapa Circular y Brújula independiente para Heleuterio (J1) y Silverio (J2)
        if (!paused && playerOne != null && playerTwo != null)
        {
            PopulateRadarBlips();
            Vector3 workshopGoal = workshopRing != null ? workshopRing.position : new Vector3(0f, 0f, 34f);

            if (playerModals[0].activeMinigameId == 0)
            {
                Rect leftVp = new Rect(0f, 0f, Screen.width * 0.5f, Screen.height);
                MinimapRadarHUD.DrawCircularMinimap(leftVp, "J1 Heleuterio", playerOne.transform, playerTwo.transform, workshopGoal, radarBlipsBuffer, 110f, true);
            }
            if (playerModals[1].activeMinigameId == 0)
            {
                Rect rightVp = new Rect(Screen.width * 0.5f, 0f, Screen.width * 0.5f, Screen.height);
                MinimapRadarHUD.DrawCircularMinimap(rightVp, "J2 Silverio", playerTwo.transform, playerOne.transform, workshopGoal, radarBlipsBuffer, 110f, true);
            }
        }
    }

    void DrawPerCameraL2Modal(int pIdx, float vw, float vh)
    {
        var m = playerModals[pIdx];
        int mgId = m.activeMinigameId;
        float halfW = vw * 0.5f;
        float startX = pIdx == 0 ? 18f : halfW + 18f;
        Rect box = new Rect(startX, 122f, halfW - 36f, 470f);

        string pName = pIdx == 0 ? "HELEUTERIO (J1)" : "SILVERIO (J2)";
        Color pBorder = pIdx == 0 ? new Color(0.28f, 0.72f, 1f) : new Color(1f, 0.42f, 0.34f);
        string keyHint = pIdx == 0 ? "[Z] [X] [C]" : "[1] [2] [3] Num / [I] [O] [P]";

        if (mgId == 7)
        {
            var q = CollectionQuestions[Mathf.Clamp(m.questionIndex, 0, CollectionQuestions.Length - 1)];
            RealisticEnvironmentGenerator.DrawStyledPanel(box,
                $"★ PREGUNTA EXCLUSIVA {pName} ({m.timer:0.0}s) ★",
                pBorder, new Color(0.08f, 0.06f, 0.04f, 0.96f), 14);

            RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 18f, box.y + 40f, box.width - 36f, 28f),
                $"Recolectaste: {m.collectedItemLabel} · Solo afecta tu cámara · Teclas {keyHint}",
                12, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.35f));

            RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 22f, box.y + 78f, box.width - 44f, 74f),
                q.prompt, 14, TextAnchor.MiddleCenter, Color.white);

            for (int i = 0; i < q.options.Length; i++)
            {
                Rect optRect = new Rect(box.x + 26f, box.y + 166f + i * 62f, box.width - 52f, 50f);
                if (RealisticEnvironmentGenerator.DrawStyledButton(optRect, q.options[i], new Color(0.20f, 0.48f, 0.36f, 0.96f), 12))
                {
                    if (i == q.correctIndex) { m.scoreEarned += 15; m.hits++; AndeanAudioSystem.Instance?.PlaySuccessSound(); }
                    else { m.errors++; AndeanAudioSystem.Instance?.PlayHitSound(); }
                    FinalizePlayerL2Minigame(pIdx);
                    return;
                }
            }
        }
        else if (mgId == 1)
        {
            RealisticEnvironmentGenerator.DrawStyledPanel(box, $"★ {pName}: TESOROS DE PUCARANI ({m.timer:0.0}s) ★",
                pBorder, new Color(0.08f, 0.06f, 0.04f, 0.96f), 14);

            RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 16f, box.y + 38f, box.width - 32f, 28f),
                currentTreasureHint, 11, TextAnchor.MiddleCenter, new Color(1f, 0.90f, 0.45f));

            int maxRows = Mathf.Min(treasures.Count, 5);
            for (int i = 0; i < maxRows; i++)
            {
                var tr = treasures[i];
                Rect row = new Rect(box.x + 18f, box.y + 74f + i * 56f, box.width - 36f, 48f);
                string status = tr.collected ? "✔ DESCUBIERTO" : $"+{tr.pointValue} PTS";
                RealisticEnvironmentGenerator.DrawStyledPanel(row, "", new Color(0.65f, 0.52f, 0.22f), new Color(0.14f, 0.10f, 0.06f, 0.94f));
                RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(row.x + 10f, row.y + 4f, row.width - 132f, 40f),
                    $"{tr.title} ({status})", 11, TextAnchor.MiddleLeft, tr.collected ? new Color(0.45f, 1f, 0.58f) : Color.white);

                if (!tr.collected && RealisticEnvironmentGenerator.DrawStyledButton(new Rect(row.xMax - 114f, row.y + 8f, 104f, 32f), "RECLAMAR", new Color(0.18f, 0.52f, 0.84f, 0.96f), 11))
                {
                    tr.collected = true;
                    if (tr.root != null) tr.root.gameObject.SetActive(false);
                    m.scoreEarned += tr.pointValue;
                    m.hits++;
                    Vector3 pos = (pIdx == 0 && playerOne != null) ? playerOne.transform.position : (playerTwo != null ? playerTwo.transform.position : Vector3.zero);
                    PersistentGameManager.Instance.TryClaimUniqueCollectible(tr.uniqueId, pIdx, tr.rewardType, tr.title, pos, tr.pointValue);
                    UpdateNextTreasureHint();
                    UpdateScore();
                }
            }
        }
        else if (mgId == 2)
        {
            RealisticEnvironmentGenerator.DrawStyledPanel(box, $"★ {pName}: FERIA DE VENDEDORES ({m.timer:0.0}s) ★",
                pBorder, new Color(0.08f, 0.06f, 0.04f, 0.96f), 14);

            RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 16f, box.y + 40f, box.width - 32f, 26f),
                $"Puntos ganados en estación: {m.scoreEarned} PTS", 13, TextAnchor.MiddleCenter, Color.white);

            string[] deals =
            {
                "DOÑA TOMASA: Alforja de Quinua → +35 PTS + Turbo",
                "DON GREGORIO: Kit de Transmisión → +30 PTS",
                "MAMÁ KANTUTA: Tejido Andino → +40 PTS"
            };
            int[] dealValues = { 35, 30, 40 };

            for (int d = 0; d < deals.Length; d++)
            {
                Rect dBtn = new Rect(box.x + 22f, box.y + 88f + d * 82f, box.width - 44f, 62f);
                if (RealisticEnvironmentGenerator.DrawStyledButton(dBtn, deals[d], new Color(0.20f, 0.48f, 0.34f, 0.96f), 12))
                {
                    m.scoreEarned += dealValues[d];
                    m.hits++;
                    if (pIdx == 0 && playerOne != null) playerOne.ApplySpeedBoost(1.65f, 8f);
                    if (pIdx == 1 && playerTwo != null) playerTwo.ApplySpeedBoost(1.65f, 8f);
                    AndeanAudioSystem.Instance?.PlayCoinSound();
                    m.subStep++;
                    if (m.subStep >= 2) FinalizePlayerL2Minigame(pIdx);
                    return;
                }
            }
        }
        else if (mgId == 3)
        {
            var item = ClassificationCatalog[m.subStep % ClassificationCatalog.Length];
            RealisticEnvironmentGenerator.DrawStyledPanel(box, $"★ {pName}: CLASIFICAR PIEZAS ({m.timer:0.0}s) ★",
                pBorder, new Color(0.08f, 0.06f, 0.04f, 0.96f), 14);

            RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 16f, box.y + 38f, box.width - 32f, 24f),
                $"Pieza {m.subStep + 1}/{ClassificationCatalog.Length} · Puntos: {m.scoreEarned}", 12, TextAnchor.MiddleCenter, Color.white);

            Rect card = new Rect(box.x + 22f, box.y + 72f, box.width - 44f, 130f);
            RealisticEnvironmentGenerator.DrawStyledPanel(card, item.name, new Color(1f, 0.84f, 0.25f), new Color(0.14f, 0.10f, 0.06f, 0.95f), 13);
            RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(card.x + 14f, card.y + 38f, card.width - 28f, 80f),
                item.description + "\n¿Es válida para bicicleta de montaña?", 12, TextAnchor.MiddleCenter, Color.white);

            if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 24f, box.y + 225f, (box.width - 60f) * 0.5f, 64f),
                "✔ VÁLIDA (+25 PTS)", new Color(0.18f, 0.58f, 0.28f, 0.96f), 12))
            {
                EvaluatePartClassification(pIdx, item.isValidBikePart == true);
                return;
            }
            if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 36f + (box.width - 60f) * 0.5f, box.y + 225f, (box.width - 60f) * 0.5f, 64f),
                "✖ DEFECTUOSA (+25 PTS)", new Color(0.76f, 0.24f, 0.22f, 0.96f), 12))
            {
                EvaluatePartClassification(pIdx, item.isValidBikePart == false);
                return;
            }
        }
        else if (mgId == 4)
        {
            var task = OrganizationCatalog[m.subStep % OrganizationCatalog.Length];
            RealisticEnvironmentGenerator.DrawStyledPanel(box, $"★ {pName}: TALLER MECÁNICO ({m.timer:0.0}s) ★",
                pBorder, new Color(0.08f, 0.06f, 0.04f, 0.96f), 14);

            RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 16f, box.y + 38f, box.width - 32f, 24f),
                $"Lote {m.subStep + 1}/{OrganizationCatalog.Length} · Puntos: {m.scoreEarned} · Teclas {keyHint}", 12, TextAnchor.MiddleCenter, Color.white);

            Rect card = new Rect(box.x + 20f, box.y + 68f, box.width - 40f, 102f);
            RealisticEnvironmentGenerator.DrawStyledPanel(card, "LOTE A ORDENAR", new Color(1f, 0.84f, 0.25f), new Color(0.14f, 0.10f, 0.06f, 0.95f), 13);
            RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(card.x + 12f, card.y + 34f, card.width - 24f, 60f),
                $"{task.itemLabel}\n({task.detail})", 12, TextAnchor.MiddleCenter, Color.white);

            string[] stations =
            {
                "1) BANCADA DE TRANSMISIÓN Y PEDALEO",
                "2) BANCADA DE RUEDAS, NEUMÁTICOS Y FRENOS",
                "3) ESTANTE DE CUADRO, DIRECCIÓN Y ASIENTO"
            };
            for (int s = 0; s < 3; s++)
            {
                Rect sBtn = new Rect(box.x + 24f, box.y + 186f + s * 60f, box.width - 48f, 48f);
                if (RealisticEnvironmentGenerator.DrawStyledButton(sBtn, stations[s], new Color(0.24f, 0.44f, 0.72f, 0.96f), 12))
                {
                    if (s == task.correctStationIndex) { m.scoreEarned += 25; m.hits++; AndeanAudioSystem.Instance?.PlaySuccessSound(); }
                    else { m.errors++; AndeanAudioSystem.Instance?.PlayHitSound(); }
                    m.subStep++;
                    if (m.subStep >= OrganizationCatalog.Length) FinalizePlayerL2Minigame(pIdx);
                    return;
                }
            }
        }
        else if (mgId == 5)
        {
            var stage = TechnicalRepairStages[Mathf.Clamp(m.subStep, 0, TechnicalRepairStages.Length - 1)];
            RealisticEnvironmentGenerator.DrawStyledPanel(box, $"★ {pName}: REPARACIÓN ({m.timer:0.0}s) ★",
                pBorder, new Color(0.08f, 0.06f, 0.04f, 0.96f), 14);

            RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 16f, box.y + 38f, box.width - 32f, 24f),
                $"{stage.stageTitle} · {m.scoreEarned} PTS · Teclas {keyHint}", 11, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.4f));

            RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 20f, box.y + 68f, box.width - 40f, 76f),
                stage.prompt, 12, TextAnchor.MiddleCenter, Color.white);

            for (int i = 0; i < stage.options.Length; i++)
            {
                Rect optRect = new Rect(box.x + 22f, box.y + 158f + i * 68f, box.width - 44f, 54f);
                if (RealisticEnvironmentGenerator.DrawStyledButton(optRect, stage.options[i], new Color(0.68f, 0.36f, 0.14f, 0.96f), 12))
                {
                    if (i == stage.correctIndex)
                    {
                        AndeanAudioSystem.Instance?.PlaySuccessSound();
                        m.scoreEarned += 30;
                        m.hits++;
                        m.subStep++;
                        repairStep = Mathf.Max(repairStep, m.subStep);
                        if (m.subStep >= TechnicalRepairStages.Length) FinalizePlayerL2Minigame(pIdx);
                    }
                    else
                    {
                        AndeanAudioSystem.Instance?.PlayHitSound();
                        m.errors++;
                    }
                    return;
                }
            }
        }
        else if (mgId == 6)
        {
            RealisticEnvironmentGenerator.DrawStyledPanel(box, $"★ {pName}: PEDIDO URGENTE ({m.timer:0.0}s) ★",
                pBorder, new Color(0.08f, 0.06f, 0.04f, 0.96f), 14);

            string roleTitle = pIdx == 0 ? "DESPACHAR QUINUA Y AGUAYO (+20 PTS)" : "DESPACHAR RODAMIENTOS Y FRENOS (+20 PTS)";
            RealisticEnvironmentGenerator.DrawStyledLabel(new Rect(box.x + 20f, box.y + 52f, box.width - 40f, 64f),
                $"Despachos completados por {pName}: {m.hits}\nContribución acumulada: +{m.scoreEarned} PTS", 13, TextAnchor.MiddleCenter, Color.white);

            if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 36f, box.y + 160f, box.width - 72f, 64f),
                roleTitle, pIdx == 0 ? new Color(0.18f, 0.52f, 0.86f, 0.96f) : new Color(0.86f, 0.32f, 0.24f, 0.96f), 13))
            {
                m.hits++;
                m.scoreEarned += 20;
                AndeanAudioSystem.Instance?.PlayCoinSound();
                if (m.hits >= 3) FinalizePlayerL2Minigame(pIdx);
                return;
            }
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 26f, box.yMax - 52f, (box.width - 64f) * 0.5f, 38f),
            "FINALIZAR Y REGISTRAR", new Color(0.20f, 0.58f, 0.30f, 0.96f), 12))
        {
            FinalizePlayerL2Minigame(pIdx);
        }
        if (RealisticEnvironmentGenerator.DrawStyledButton(new Rect(box.x + 38f + (box.width - 64f) * 0.5f, box.yMax - 52f, (box.width - 64f) * 0.5f, 38f),
            "CERRAR [ESC]", new Color(0.48f, 0.22f, 0.18f, 0.96f), 12))
        {
            ClosePlayerL2Modal(pIdx);
        }
    }

    void EvaluatePartClassification(int pIdx, bool isCorrect)
    {
        var m = playerModals[pIdx];
        if (isCorrect)
        {
            AndeanAudioSystem.Instance?.PlaySuccessSound();
            m.scoreEarned += 25;
            m.hits++;
        }
        else
        {
            AndeanAudioSystem.Instance?.PlayHitSound();
            m.errors++;
        }

        m.subStep++;
        if (m.subStep >= ClassificationCatalog.Length)
        {
            FinalizePlayerL2Minigame(pIdx);
        }
    }

    void SetMessage(string value)
    {
        message = value;
        if (messageText != null) messageText.text = value;
        messageTimer = 4.2f;
    }

    void TogglePause()
    {
        if (won) return;
        paused = !paused;
        Time.timeScale = paused ? 0f : 1f;
        if (pausePanel != null) pausePanel.SetActive(paused);
    }

    void OnDestroy() { Time.timeScale = 1f; }
}
