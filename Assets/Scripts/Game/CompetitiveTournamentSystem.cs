using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Tipos de recompensas y puntos verificables en "LA BICICLETA DE LOS HUANCA: LA GRAN CARRERA".
/// </summary>
public enum PointRewardType
{
    Moneda,
    MonedaEspecial,
    MedallaBronce,
    MedallaPlata,
    MedallaOro,
    Estrella,
    ObjetoEspecial,
    ObjetoSecreto,
    DesafioCompletado,
    BonificacionHabilidad,
    MisionCompletada,
    TerminarPrimero,
    Precision,
    SinErrores,
    Penalizacion
}

/// <summary>
/// Modalidades de actividades y minijuegos.
/// </summary>
public enum MinigameModality
{
    CompetenciaIndividual,
    CooperacionTemporal,
    CompetenciaPostCooperacion
}

/// <summary>
/// Configuración modificable desde el Inspector de Unity para los valores de cada tipo de punto.
/// </summary>
[Serializable]
public class RewardValuesConfig
{
    public int moneda = 5;
    public int monedaEspecial = 15;
    public int medallaBronce = 20;
    public int medallaPlata = 35;
    public int medallaOro = 50;
    public int estrella = 40;
    public int objetoEspecial = 20;
    public int objetoSecreto = 25;
    public int desafioCompletado = 30;
    public int bonificacionHabilidad = 25;
    public int misionCompletada = 45;
    public int terminarPrimero = 60;
    public int precision = 30;
    public int sinErrores = 40;
    public int penalizacionEstandar = -10;

    public int GetValue(PointRewardType type)
    {
        switch (type)
        {
            case PointRewardType.Moneda: return moneda;
            case PointRewardType.MonedaEspecial: return monedaEspecial;
            case PointRewardType.MedallaBronce: return medallaBronce;
            case PointRewardType.MedallaPlata: return medallaPlata;
            case PointRewardType.MedallaOro: return medallaOro;
            case PointRewardType.Estrella: return estrella;
            case PointRewardType.ObjetoEspecial: return objetoEspecial;
            case PointRewardType.ObjetoSecreto: return objetoSecreto;
            case PointRewardType.DesafioCompletado: return desafioCompletado;
            case PointRewardType.BonificacionHabilidad: return bonificacionHabilidad;
            case PointRewardType.MisionCompletada: return misionCompletada;
            case PointRewardType.TerminarPrimero: return terminarPrimero;
            case PointRewardType.Precision: return precision;
            case PointRewardType.SinErrores: return sinErrores;
            case PointRewardType.Penalizacion: return penalizacionEstandar;
            default: return 5;
        }
    }
}

/// <summary>
/// Datos individuales persistentes de cada competidor (Heleuterio J1 y Silverio J2).
/// </summary>
[Serializable]
public class PlayerScore
{
    public int playerId; // 0 = J1 (Heleuterio), 1 = J2 (Silverio)
    public string playerName;
    public string selectedCharacter;
    public string selectedBicycle;
    public int totalScore;
    public int[] levelScores = new int[3]; // Nivel 1, Nivel 2, Nivel 3

    // Estadísticas detalladas y coleccionables
    public int coinsCollected;
    public int specialCoinsCollected;
    public int bronzeMedals;
    public int silverMedals;
    public int goldMedals;
    public int starsCollected;
    public int specialObjectsCollected;
    public int secretObjectsFound;
    public int completedChallenges;
    public int completedMissions;
    public int individualVictories;
    public int skillBonusesEarned;
    public int precisionBonusesEarned;
    public int flawlessBonusesEarned;
    public int penaltiesCount;
    public int currentRank = 1;

    // Componentes de Bicicleta conseguidos en Nivel 2 para la Gran Carrera (Nivel 3)
    public bool hasUpgradedFrame = false;    // Cuadro Reforzado: +estabilidad y resistencia
    public bool hasUpgradedPinion = false;   // Piñón de Montaña: +aceleración en subidas
    public bool hasUpgradedChain = false;    // Cadena Andina: +velocidad punta
    public bool hasUpgradedTires = false;    // Neumáticos de Tracción: +adherencia y frenado

    public float BikeAccelerationMultiplier => hasUpgradedPinion ? 1.25f : 1.0f;
    public float BikeTopSpeedMultiplier => hasUpgradedChain ? 1.20f : 1.0f;
    public float BikeHandlingMultiplier => hasUpgradedTires ? 1.30f : 1.0f;
    public float BikeStabilityMultiplier => hasUpgradedFrame ? 1.25f : 1.0f;

    public List<string> unlockedRewards = new List<string>();

    public PlayerScore() { }

    public PlayerScore(int id, string name, string character, string bike)
    {
        playerId = id;
        playerName = name;
        selectedCharacter = character;
        selectedBicycle = bike;
        totalScore = 0;
        levelScores = new int[3] { 0, 0, 0 };
        currentRank = id + 1;
    }

    public int TotalMedals => bronzeMedals + silverMedals + goldMedals;
    public int TotalCollectibles => coinsCollected + specialCoinsCollected + starsCollected + specialObjectsCollected + secretObjectsFound;

    public void RecalculateTotal()
    {
        if (levelScores == null || levelScores.Length < 3)
        {
            int[] fixedArr = new int[3];
            if (levelScores != null)
            {
                for (int i = 0; i < Mathf.Min(3, levelScores.Length); i++) fixedArr[i] = levelScores[i];
            }
            levelScores = fixedArr;
        }
        totalScore = Mathf.Max(0, levelScores[0] + levelScores[1] + levelScores[2]);
    }

    public void UnlockReward(string rewardName)
    {
        if (!string.IsNullOrEmpty(rewardName) && !unlockedRewards.Contains(rewardName))
        {
            unlockedRewards.Add(rewardName);
        }
    }
}

/// <summary>
/// Resultado comparativo al finalizar cualquier actividad o minijuego.
/// </summary>
[Serializable]
public class MinigameResult
{
    public string activityId;
    public string activityTitle;
    public int levelIndex; // 0=Nivel 1, 1=Nivel 2, 2=Nivel 3
    public MinigameModality modality;

    public int p1ScoreEarned;
    public int p2ScoreEarned;
    public float p1TimeSeconds;
    public float p2TimeSeconds;
    public int p1ItemsCount;
    public int p2ItemsCount;
    public int p1Penalties;
    public int p2Penalties;
    public int p1BonusPoints;
    public int p2BonusPoints;

    public int winnerPlayerId; // 0 = J1, 1 = J2, -1 = Empate
    public string winnerName;
    public string summaryNote;
}

/// <summary>
/// Estructura serializable en JSON para el guardado persistente de la partida.
/// </summary>
[Serializable]
public class TournamentSaveData
{
    public bool hasActiveMatch = false;
    public bool is2v2TeamMode = false;
    public int highestUnlockedLevel = 1;
    public int lastPlayedLevel = 1;
    public string lastSaveTimestamp = "";
    public PlayerScore player1 = new PlayerScore(0, "Heleuterio", "Heleuterio Huanca", "Chachapuma Andina");
    public PlayerScore player2 = new PlayerScore(1, "Silverio", "Silverio Huanca", "Cóndor del Altiplano");
    public PlayerScore player3 = new PlayerScore(2, "Lucía Huanca", "Lucía Huanca", "Equipo 1 · Huanca Norte");
    public PlayerScore player4 = new PlayerScore(3, "Mateo Huanca", "Mateo Huanca", "Equipo 2 · Huanca Sur");
    public List<string> collectedUniqueIds = new List<string>();
    public List<string> completedMissionIds = new List<string>();
    public List<MinigameResult> activityHistory = new List<MinigameResult>();
}

/// <summary>
/// Sistema de persistencia local en JSON para conservar puntuaciones entre escenas y sesiones.
/// </summary>
public static class SaveSystem
{
    private static string SaveFilePath => Path.Combine(Application.persistentDataPath, "gran_carrera_pucarani_save.json");

    public static bool HasSavedGame()
    {
        try
        {
            if (!File.Exists(SaveFilePath)) return false;
            string json = File.ReadAllText(SaveFilePath);
            if (string.IsNullOrEmpty(json)) return false;
            TournamentSaveData data = JsonUtility.FromJson<TournamentSaveData>(json);
            return data != null && data.hasActiveMatch;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SaveSystem] Error comprobando partida guardada: " + e.Message);
            return false;
        }
    }

    public static void SaveTournament(TournamentSaveData data)
    {
        if (data == null) return;
        try
        {
            data.hasActiveMatch = true;
            data.lastSaveTimestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            if (data.player1 != null) data.player1.RecalculateTotal();
            if (data.player2 != null) data.player2.RecalculateTotal();
            if (data.player3 != null) data.player3.RecalculateTotal();
            if (data.player4 != null) data.player4.RecalculateTotal();
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(SaveFilePath, json);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SaveSystem] Error guardando JSON: " + e.Message);
        }
    }

    public static TournamentSaveData LoadTournament()
    {
        try
        {
            if (File.Exists(SaveFilePath))
            {
                string json = File.ReadAllText(SaveFilePath);
                if (!string.IsNullOrEmpty(json))
                {
                    TournamentSaveData loaded = JsonUtility.FromJson<TournamentSaveData>(json);
                    if (loaded != null)
                    {
                        if (loaded.player1 == null) loaded.player1 = new PlayerScore(0, "Heleuterio", "Heleuterio Huanca", "Chachapuma Andina");
                        if (loaded.player2 == null) loaded.player2 = new PlayerScore(1, "Silverio", "Silverio Huanca", "Cóndor del Altiplano");
                        if (loaded.player3 == null) loaded.player3 = new PlayerScore(2, "Lucía Huanca", "Lucía Huanca", "Equipo 1 · Huanca Norte");
                        if (loaded.player4 == null) loaded.player4 = new PlayerScore(3, "Mateo Huanca", "Mateo Huanca", "Equipo 2 · Huanca Sur");
                        loaded.player1.RecalculateTotal();
                        loaded.player2.RecalculateTotal();
                        loaded.player3.RecalculateTotal();
                        loaded.player4.RecalculateTotal();
                        return loaded;
                    }
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[SaveSystem] Error cargando JSON: " + e.Message);
        }

        return CreateFreshTournamentData();
    }

    public static TournamentSaveData CreateFreshTournamentData()
    {
        TournamentSaveData fresh = new TournamentSaveData();
        fresh.hasActiveMatch = true;
        fresh.highestUnlockedLevel = 1;
        fresh.lastPlayedLevel = 1;
        fresh.lastSaveTimestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        fresh.player1 = new PlayerScore(0, "Heleuterio", "Heleuterio Huanca", "Chachapuma Andina");
        fresh.player2 = new PlayerScore(1, "Silverio", "Silverio Huanca", "Cóndor del Altiplano");
        fresh.player3 = new PlayerScore(2, "Lucía Huanca", "Lucía Huanca", "Equipo 1 · Huanca Norte");
        fresh.player4 = new PlayerScore(3, "Mateo Huanca", "Mateo Huanca", "Equipo 2 · Huanca Sur");
        SaveTournament(fresh);
        return fresh;
    }

    public static string GetSaveFilePath() => SaveFilePath;
}

/// <summary>
/// Efecto visual flotante (+pts) y partículas cuando un jugador obtiene puntos o recoge un objeto.
/// </summary>
public class FloatingScorePopup3D : MonoBehaviour
{
    private static FloatingScorePopup3D activePopup;
    public string text = "+5 PTS";
    public Color color = new Color(1f, 0.86f, 0.22f);
    private float elapsed = 0f;
    private float duration = 1.15f;
    private Vector3 startPos;

    public static void Spawn(Vector3 worldPos, string label, Color col)
    {
        if (activePopup != null)
        {
            Destroy(activePopup.gameObject);
            activePopup = null;
        }

        GameObject go = new GameObject("FloatingScorePopup3D");
        go.transform.position = worldPos + Vector3.up * 2.35f;
        FloatingScorePopup3D popup = go.AddComponent<FloatingScorePopup3D>();
        popup.text = label;
        popup.color = col;
        popup.startPos = go.transform.position;
        activePopup = popup;

        // Pequeño destello de partículas 3D
        SpawnBurstParticles(worldPos + Vector3.up * 0.9f, col);
    }

    private static void SpawnBurstParticles(Vector3 pos, Color col)
    {
        GameObject pObj = new GameObject("CollectibleSparkBurst");
        pObj.transform.position = pos;
        ParticleSystem ps = pObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 0.55f;
        main.startSpeed = 4.5f;
        main.startSize = 0.22f;
        main.startColor = col;
        main.maxParticles = 18;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 14) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.35f;

        ParticleSystemRenderer psr = pObj.GetComponent<ParticleSystemRenderer>();
        if (psr != null)
        {
            Shader sh = Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (sh != null)
            {
                Material m = new Material(sh);
                m.color = col;
                psr.material = m;
            }
        }
        Destroy(pObj, 0.9f);
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        transform.position = startPos + Vector3.up * (elapsed * 1.85f);
        if (elapsed >= duration)
        {
            Destroy(gameObject);
        }
    }

    private void OnGUI()
    {
        float alpha = Mathf.Clamp01(1f - (elapsed / duration));
        GUIStyle st = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            wordWrap = false,
            fontSize = 13
        };

        Camera[] cams = Camera.allCameras;
        for (int i = 0; i < cams.Length; i++)
        {
            Camera c = cams[i];
            if (c == null || !c.enabled) continue;
            Vector3 vp = c.WorldToViewportPoint(transform.position);
            if (vp.z <= 0f || vp.x < 0.05f || vp.x > 0.95f || vp.y < 0.15f || vp.y > 0.85f) continue;

            Vector3 sp = c.WorldToScreenPoint(transform.position);
            float guiY = Screen.height - sp.y;
            Rect r = new Rect(sp.x - 160f, guiY - 14f, 320f, 26f);

            GUI.color = new Color(0f, 0f, 0f, alpha * 0.85f);
            GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), text, st);
            GUI.color = new Color(color.r, color.g, color.b, alpha);
            GUI.Label(r, text, st);
        }
        GUI.color = Color.white;
    }
}

/// <summary>
/// Gestor General Persistente de la Competencia ("DOS RIVALES, UNA COMPETENCIA Y UN SOLO GANADOR").
/// Se mantiene entre escenas con DontDestroyOnLoad y sincroniza el guardado JSON.
/// </summary>
public class PersistentGameManager : MonoBehaviour
{
    private static PersistentGameManager instance;
    public static PersistentGameManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindAnyObjectByType<PersistentGameManager>();
                if (instance == null)
                {
                    GameObject go = new GameObject("PersistentGameManager_GranCarrera");
                    instance = go.AddComponent<PersistentGameManager>();
                }
            }
            return instance;
        }
    }

    [Header("Configuración de Puntos y Recompensas")]
    public RewardValuesConfig rewardValues = new RewardValuesConfig();

    [Header("Datos del Torneo Actual")]
    public TournamentSaveData tournamentData;
    public int currentLevelIndex = 0; // 0 = Nivel 1, 1 = Nivel 2, 2 = Nivel 3

    // Ventanas Superpuestas (Resultados de Actividad, Tabla General, Podio de Nivel y Gran Final)
    public bool showLeaderboardOverlay = false;
    public bool showActivityResultModal = false;
    public MinigameResult currentActivityResult;
    public bool showLevelPodiumModal = false;
    public int levelPodiumRaceWinnerId = 0;
    public string levelPodiumTitle = "";
    public string levelPodiumNextScene = "";

    // Gran Ceremonia de Premiación Final y Sistema de Desempate
    public bool showGrandFinaleCeremony = false;
    public bool tieBreakerActive = false;
    public float tieBreakerTimer = 8f;
    public int tieBreakerP1Clicks = 0;
    public int tieBreakerP2Clicks = 0;
    public string tieBreakerResolutionReason = "";

    // Notificación reciente en pantalla
    private string recentNotification = "";
    private float recentNotificationTimer = 0f;
    private Texture2D solidTex;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBootstrap()
    {
        var _ = Instance;
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);

        tournamentData = SaveSystem.LoadTournament();
        UpdateRankings();
        SyncCurrentLevelFromScene(SceneManager.GetActiveScene().name);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SyncCurrentLevelFromScene(scene.name);
        showActivityResultModal = false;
        showLevelPodiumModal = false;
        if (scene.name == "Menu")
        {
            showGrandFinaleCeremony = false;
            showLeaderboardOverlay = false;
        }
    }

    public void SyncCurrentLevelFromScene(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return;
        string lower = sceneName.ToLowerInvariant();
        if (lower.Contains("sample") || lower.Contains("nivel3") || lower.Contains("nivel 3") || lower.Contains("fiesta"))
        {
            // NIVEL 1: LA GRAN FIESTA DE PUCARANI
            currentLevelIndex = 0;
            tournamentData.lastPlayedLevel = 1;
        }
        else if (lower.Contains("nivel2") || lower.Contains("recoleccion") || lower.Contains("desafio"))
        {
            // NIVEL 2: EL DESAFÍO DE LOS HUANCAS
            currentLevelIndex = 1;
            tournamentData.lastPlayedLevel = 2;
            if (tournamentData.highestUnlockedLevel < 2) tournamentData.highestUnlockedLevel = 2;
        }
        else if (lower.Contains("mapa_jugable") || lower.Contains("carrera") || lower.Contains("calvario"))
        {
            // NIVEL 3: LA GRAN CARRERA DE LOS HUANCAS
            currentLevelIndex = 2;
            tournamentData.lastPlayedLevel = 3;
            if (tournamentData.highestUnlockedLevel < 3) tournamentData.highestUnlockedLevel = 3;
        }
        SaveSystem.SaveTournament(tournamentData);
    }

    private void Update()
    {
        if (recentNotificationTimer > 0f)
        {
            recentNotificationTimer -= Time.unscaledDeltaTime;
        }

        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        // Tecla TAB para abrir/cerrar la Tabla de Clasificación General (solo dentro de los niveles o si ya está abierta)
        if (keyboard.tabKey.wasPressedThisFrame && SceneManager.GetActiveScene().name != "Menu")
        {
            showLeaderboardOverlay = !showLeaderboardOverlay;
            AndeanAudioSystem.Instance?.PlayMenuClick();
        }

        // Desafío Relámpago de Desempate si ambos empataron en puntos, medallas de oro y victorias individuales
        if (showGrandFinaleCeremony && tieBreakerActive)
        {
            tieBreakerTimer -= Time.unscaledDeltaTime;
            if (keyboard.wKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
            {
                tieBreakerP1Clicks++;
                AndeanAudioSystem.Instance?.PlayCollectCoin();
            }
            if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                tieBreakerP2Clicks++;
                AndeanAudioSystem.Instance?.PlayCollectCoin();
            }

            if (tieBreakerTimer <= 0f)
            {
                tieBreakerActive = false;
                if (tieBreakerP1Clicks >= tieBreakerP2Clicks)
                {
                    AwardPoints(0, PointRewardType.DesafioCompletado, 2, "Ganador del Sprint de Desempate", null, false);
                    tieBreakerResolutionReason = "Desempate resuelto por Desafío Relámpago de Pedaleo a favor de " + GetPlayer(0).playerName;
                }
                else
                {
                    AwardPoints(1, PointRewardType.DesafioCompletado, 2, "Ganador del Sprint de Desempate", null, false);
                    tieBreakerResolutionReason = "Desempate resuelto por Desafío Relámpago de Pedaleo a favor de " + GetPlayer(1).playerName;
                }
            }
        }
    }

    public PlayerScore GetPlayer(int playerId)
    {
        if (tournamentData == null) tournamentData = SaveSystem.LoadTournament();
        if (playerId == 0) return tournamentData.player1;
        if (playerId == 1) return tournamentData.player2;
        if (playerId == 2) return tournamentData.player3 ?? (tournamentData.player3 = new PlayerScore(2, "Lucía Huanca", "Lucía Huanca", "Equipo 1 · Huanca Norte"));
        return tournamentData.player4 ?? (tournamentData.player4 = new PlayerScore(3, "Mateo Huanca", "Mateo Huanca", "Equipo 2 · Huanca Sur"));
    }

    public int GetTeamTotalScore(int teamIndex)
    {
        if (teamIndex == 0)
            return GetPlayer(0).totalScore + (tournamentData != null && tournamentData.is2v2TeamMode ? GetPlayer(2).totalScore : 0);
        return GetPlayer(1).totalScore + (tournamentData != null && tournamentData.is2v2TeamMode ? GetPlayer(3).totalScore : 0);
    }

    public void Set2v2TeamMode(bool enabled2v2)
    {
        if (tournamentData == null) tournamentData = SaveSystem.LoadTournament();
        tournamentData.is2v2TeamMode = enabled2v2;
        SaveSystem.SaveTournament(tournamentData);
    }

    public void StartNewTournament(string p1Char = "Heleuterio Huanca", string p1Bike = "Chachapuma Andina", string p2Char = "Silverio Huanca", string p2Bike = "Cóndor del Altiplano")
    {
        tournamentData = SaveSystem.CreateFreshTournamentData();
        tournamentData.player1.selectedCharacter = p1Char;
        tournamentData.player1.selectedBicycle = p1Bike;
        tournamentData.player2.selectedCharacter = p2Char;
        tournamentData.player2.selectedBicycle = p2Bike;
        UpdateRankings();
        SaveSystem.SaveTournament(tournamentData);
        Notify("¡Nueva Gran Carrera iniciada! Heleuterio vs Silverio.");
    }

    public bool IsCollectibleAlreadyTaken(string uniqueId)
    {
        if (string.IsNullOrEmpty(uniqueId) || tournamentData == null) return false;
        return tournamentData.collectedUniqueIds.Contains(uniqueId);
    }

    /// <summary>
    /// Registra de forma atómica que un coleccionable único fue tomado por el primer jugador en alcanzarlo.
    /// </summary>
    public bool TryClaimUniqueCollectible(string uniqueId, int playerId, PointRewardType rewardType, string label, Vector3? worldPos = null, int? customPoints = null)
    {
        if (!string.IsNullOrEmpty(uniqueId))
        {
            if (tournamentData.collectedUniqueIds.Contains(uniqueId))
            {
                return false; // Ya fue recogido
            }
            tournamentData.collectedUniqueIds.Add(uniqueId);
        }

        AwardPoints(playerId, rewardType, currentLevelIndex, label, worldPos, true, customPoints);
        return true;
    }

    /// <summary>
    /// Otorga puntos verificables a un jugador en el nivel indicado, actualiza estadísticas y guarda en JSON.
    /// </summary>
    public int AwardPoints(int playerId, PointRewardType type, int levelIdx, string reason, Vector3? worldPos = null, bool playAudio = true, int? overridePoints = null)
    {
        levelIdx = Mathf.Clamp(levelIdx, 0, 2);
        PlayerScore p = GetPlayer(playerId);
        int delta = overridePoints.HasValue ? overridePoints.Value : rewardValues.GetValue(type);

        p.levelScores[levelIdx] = Mathf.Max(0, p.levelScores[levelIdx] + delta);
        p.RecalculateTotal();

        // Actualizar contadores específicos
        switch (type)
        {
            case PointRewardType.Moneda:
                p.coinsCollected++;
                if (playAudio) AndeanAudioSystem.Instance?.PlayCollectCoin();
                break;
            case PointRewardType.MonedaEspecial:
                p.specialCoinsCollected++;
                if (playAudio) AndeanAudioSystem.Instance?.PlayCollectCoin();
                break;
            case PointRewardType.MedallaBronce:
                p.bronzeMedals++;
                p.UnlockReward("Medalla de Bronce: " + reason);
                if (playAudio) AndeanAudioSystem.Instance?.PlaySuccessChime();
                break;
            case PointRewardType.MedallaPlata:
                p.silverMedals++;
                p.UnlockReward("Medalla de Plata: " + reason);
                if (playAudio) AndeanAudioSystem.Instance?.PlaySuccessChime();
                break;
            case PointRewardType.MedallaOro:
                p.goldMedals++;
                p.UnlockReward("Medalla de Oro: " + reason);
                if (playAudio) AndeanAudioSystem.Instance?.PlaySuccessChime();
                break;
            case PointRewardType.Estrella:
                p.starsCollected++;
                p.UnlockReward("Estrella Andina: " + reason);
                if (playAudio) AndeanAudioSystem.Instance?.PlaySuccessChime();
                break;
            case PointRewardType.ObjetoEspecial:
                p.specialObjectsCollected++;
                if (playAudio) AndeanAudioSystem.Instance?.PlayCollectCoin();
                break;
            case PointRewardType.ObjetoSecreto:
                p.secretObjectsFound++;
                p.UnlockReward("Secreto de Pucarani: " + reason);
                if (playAudio) AndeanAudioSystem.Instance?.PlaySuccessChime();
                break;
            case PointRewardType.DesafioCompletado:
                p.completedChallenges++;
                if (playAudio) AndeanAudioSystem.Instance?.PlaySuccessChime();
                break;
            case PointRewardType.BonificacionHabilidad:
                p.skillBonusesEarned++;
                break;
            case PointRewardType.MisionCompletada:
                p.completedMissions++;
                if (playAudio) AndeanAudioSystem.Instance?.PlaySuccessChime();
                break;
            case PointRewardType.TerminarPrimero:
                p.individualVictories++;
                p.UnlockReward("Victoria Individual: " + reason);
                if (playAudio) AndeanAudioSystem.Instance?.PlayVictoryFanfare();
                break;
            case PointRewardType.Precision:
                p.precisionBonusesEarned++;
                break;
            case PointRewardType.SinErrores:
                p.flawlessBonusesEarned++;
                break;
            case PointRewardType.Penalizacion:
                p.penaltiesCount++;
                break;
        }

        UpdateRankings();
        SaveSystem.SaveTournament(tournamentData);

        string sign = delta >= 0 ? "+" : "";
        string popupText = $"{p.playerName}: {sign}{delta} PTS ({reason})";
        Notify(popupText);

        if (worldPos.HasValue)
        {
            Color popCol = delta < 0
                ? new Color(1f, 0.35f, 0.3f)
                : (playerId == 0 ? new Color(1f, 0.85f, 0.22f) : new Color(0.3f, 0.92f, 1f));
            FloatingScorePopup3D.Spawn(worldPos.Value, $"{sign}{delta} PTS · {reason}", popCol);
        }

        return delta;
    }

    /// <summary>
    /// Desbloquea un componente de bicicleta en el Nivel 2, otorgando mejoras directas de física para el Nivel 3.
    /// </summary>
    public void UnlockBicycleComponent(int playerId, string componentKey)
    {
        var p = GetPlayer(playerId);
        if (p == null) return;
        string lower = (componentKey ?? "").ToLowerInvariant();
        string partName = "Componente";
        if (lower.Contains("cuadro") || lower.Contains("frame"))
        {
            p.hasUpgradedFrame = true;
            partName = "Cuadro Reforzado (+25% Estabilidad)";
        }
        else if (lower.Contains("piñon") || lower.Contains("pinion") || lower.Contains("piñón"))
        {
            p.hasUpgradedPinion = true;
            partName = "Piñón de Montaña (+25% Aceleración)";
        }
        else if (lower.Contains("cadena") || lower.Contains("chain"))
        {
            p.hasUpgradedChain = true;
            partName = "Cadena Andina (+20% Velocidad Punta)";
        }
        else if (lower.Contains("neumatico") || lower.Contains("neumático") || lower.Contains("llanta") || lower.Contains("tire"))
        {
            p.hasUpgradedTires = true;
            partName = "Neumáticos de Tracción (+30% Agarre/Curvas)";
        }

        SaveSystem.SaveTournament(tournamentData);
        Notify($"🔧 {p.playerName} instaló: {partName}!");
        AndeanAudioSystem.Instance?.PlaySuccessChime();
    }

    /// <summary>
    /// Registra el resultado completo de un minijuego, incorpora los puntos al marcador general y abre la pantalla de resultados si se solicita.
    /// </summary>
    public void RecordMinigameResult(MinigameResult result, bool showModal = true)
    {
        if (result == null) return;
        result.levelIndex = Mathf.Clamp(result.levelIndex, 0, 2);

        PlayerScore p1 = GetPlayer(0);
        PlayerScore p2 = GetPlayer(1);

        int p1Net = Mathf.Max(0, result.p1ScoreEarned + result.p1BonusPoints - result.p1Penalties);
        int p2Net = Mathf.Max(0, result.p2ScoreEarned + result.p2BonusPoints - result.p2Penalties);

        p1.levelScores[result.levelIndex] += p1Net;
        p2.levelScores[result.levelIndex] += p2Net;
        p1.completedChallenges++;
        p2.completedChallenges++;

        if (p1Net > p2Net)
        {
            result.winnerPlayerId = 0;
            result.winnerName = p1.playerName;
            p1.individualVictories++;
            p1.goldMedals++;
            p2.silverMedals++;
        }
        else if (p2Net > p1Net)
        {
            result.winnerPlayerId = 1;
            result.winnerName = p2.playerName;
            p2.individualVictories++;
            p2.goldMedals++;
            p1.silverMedals++;
        }
        else
        {
            // Desempate por menor tiempo si aplica
            if (result.p1TimeSeconds > 0f && result.p2TimeSeconds > 0f && Mathf.Abs(result.p1TimeSeconds - result.p2TimeSeconds) > 0.05f)
            {
                if (result.p1TimeSeconds < result.p2TimeSeconds)
                {
                    result.winnerPlayerId = 0;
                    result.winnerName = p1.playerName + " (Por mejor tiempo)";
                    p1.individualVictories++;
                }
                else
                {
                    result.winnerPlayerId = 1;
                    result.winnerName = p2.playerName + " (Por mejor tiempo)";
                    p2.individualVictories++;
                }
            }
            else
            {
                result.winnerPlayerId = -1;
                result.winnerName = "Empate Técnico";
            }
        }

        p1.RecalculateTotal();
        p2.RecalculateTotal();
        UpdateRankings();

        tournamentData.activityHistory.Add(result);
        SaveSystem.SaveTournament(tournamentData);

        currentActivityResult = result;
        if (showModal)
        {
            showActivityResultModal = true;
            AndeanAudioSystem.Instance?.PlaySuccessChime();
        }
    }

    /// <summary>
    /// Registra el resultado individual de un jugador en un minijuego independiente.
    /// Permite que J1 y J2 jueguen a su propio ritmo sin bloquear ni interferir con el otro.
    /// </summary>
    public void RecordPlayerMinigameResult(int playerId, string activityId, string activityTitle, int levelIndex, int scoreEarned, int hits, int errors, float timeSeconds, int medal, bool isCoop = false)
    {
        levelIndex = Mathf.Clamp(levelIndex, 0, 2);
        playerId = Mathf.Clamp(playerId, 0, 1);
        PlayerScore p = GetPlayer(playerId);
        if (p == null) return;

        int net = Mathf.Max(0, scoreEarned);
        p.levelScores[levelIndex] += net;
        p.completedChallenges++;
        if (medal == 1) p.goldMedals++;
        else if (medal == 2) p.silverMedals++;
        else if (medal == 3) p.bronzeMedals++;
        p.RecalculateTotal();
        UpdateRankings();

        MinigameResult res = new MinigameResult
        {
            activityId = activityId,
            activityTitle = activityTitle,
            levelIndex = levelIndex,
            winnerPlayerId = playerId,
            winnerName = p.playerName,
            p1ScoreEarned = (playerId == 0) ? net : 0,
            p2ScoreEarned = (playerId == 1) ? net : 0,
            p1ItemsCount = (playerId == 0) ? hits : 0,
            p2ItemsCount = (playerId == 1) ? hits : 0,
            p1Penalties = (playerId == 0) ? errors : 0,
            p2Penalties = (playerId == 1) ? errors : 0,
            p1TimeSeconds = (playerId == 0) ? timeSeconds : 0f,
            p2TimeSeconds = (playerId == 1) ? timeSeconds : 0f,
            summaryNote = isCoop ? "Ofrenda a la Pachamama" : ("Medalla: " + (medal == 1 ? "Oro" : medal == 2 ? "Plata" : "Bronce"))
        };
        tournamentData.activityHistory.Add(res);
        SaveSystem.SaveTournament(tournamentData);
    }

    public void OpenLevelPodium(int levelIdx, int raceArrivalWinnerId, string title, string nextSceneName)
    {
        currentLevelIndex = Mathf.Clamp(levelIdx, 0, 2);
        levelPodiumRaceWinnerId = raceArrivalWinnerId;
        levelPodiumTitle = title;
        levelPodiumNextScene = nextSceneName;

        if (currentLevelIndex == 0 && tournamentData.highestUnlockedLevel < 2) tournamentData.highestUnlockedLevel = 2;
        if (currentLevelIndex == 1 && tournamentData.highestUnlockedLevel < 3) tournamentData.highestUnlockedLevel = 3;

        UpdateRankings();
        SaveSystem.SaveTournament(tournamentData);
        showLevelPodiumModal = true;
        AndeanAudioSystem.Instance?.PlayVictoryFanfare();
    }

    public void OpenGrandFinaleCeremony()
    {
        UpdateRankings();
        CheckTieBreakerState();
        SaveSystem.SaveTournament(tournamentData);
        showLevelPodiumModal = false;
        showActivityResultModal = false;
        showGrandFinaleCeremony = true;
        AndeanAudioSystem.Instance?.PlayVictoryFanfare();
    }

    private void CheckTieBreakerState()
    {
        PlayerScore p1 = GetPlayer(0);
        PlayerScore p2 = GetPlayer(1);
        tieBreakerActive = false;
        tieBreakerResolutionReason = "";

        if (p1.totalScore != p2.totalScore)
        {
            return;
        }

        // 1. Mayor cantidad de medallas de oro
        if (p1.goldMedals != p2.goldMedals)
        {
            string winner = p1.goldMedals > p2.goldMedals ? p1.playerName : p2.playerName;
            tieBreakerResolutionReason = $"Empate en puntos totales ({p1.totalScore} pts) resuelto por 1º Criterio: Mayor cantidad de Medallas de Oro ({Mathf.Max(p1.goldMedals, p2.goldMedals)}) -> Ganador: {winner}.";
            return;
        }

        // 2. Mayor cantidad de victorias individuales
        if (p1.individualVictories != p2.individualVictories)
        {
            string winner = p1.individualVictories > p2.individualVictories ? p1.playerName : p2.playerName;
            tieBreakerResolutionReason = $"Empate en puntos y oros resuelto por 2º Criterio: Mayor cantidad de Victorias Individuales ({Mathf.Max(p1.individualVictories, p2.individualVictories)}) -> Ganador: {winner}.";
            return;
        }

        // 3. Prueba de desempate interactiva en vivo
        tieBreakerActive = true;
        tieBreakerTimer = 8f;
        tieBreakerP1Clicks = 0;
        tieBreakerP2Clicks = 0;
        tieBreakerResolutionReason = "¡EMPATE ABSOLUTO! 3º Criterio Activado: Sprint Relámpago de Desempate.";
    }

    public int GetOverallChampionPlayerId()
    {
        PlayerScore p1 = GetPlayer(0);
        PlayerScore p2 = GetPlayer(1);
        if (p1.totalScore > p2.totalScore) return 0;
        if (p2.totalScore > p1.totalScore) return 1;
        if (p1.goldMedals > p2.goldMedals) return 0;
        if (p2.goldMedals > p1.goldMedals) return 1;
        if (p1.individualVictories >= p2.individualVictories) return 0;
        return 1;
    }

    public void UpdateRankings()
    {
        if (tournamentData == null) return;
        PlayerScore p1 = tournamentData.player1;
        PlayerScore p2 = tournamentData.player2;
        p1.RecalculateTotal();
        p2.RecalculateTotal();

        int champ = GetOverallChampionPlayerId();
        if (champ == 0)
        {
            p1.currentRank = 1;
            p2.currentRank = 2;
        }
        else
        {
            p2.currentRank = 1;
            p1.currentRank = 2;
        }
    }

    public void Notify(string msg)
    {
        recentNotification = msg;
        recentNotificationTimer = 3.6f;
    }

    private void EnsureTextures()
    {
        if (solidTex == null)
        {
            solidTex = new Texture2D(1, 1);
            solidTex.SetPixel(0, 0, Color.white);
            solidTex.Apply();
        }
    }

    private void DrawBox(Rect r, Color bg, Color border, float borderThickness = 1.2f)
    {
        EnsureTextures();
        // Sombra exterior suave moderna
        if (borderThickness > 0.4f)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.40f);
            GUI.DrawTexture(new Rect(r.x + 2f, r.y + 3f, r.width, r.height), solidTex);
        }

        // Fondo traslúcido
        GUI.color = bg;
        GUI.DrawTexture(r, solidTex);

        // Borde fino estilizado
        if (borderThickness > 0f && border.a > 0.01f)
        {
            GUI.color = border;
            float b = borderThickness;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, b), solidTex);
            GUI.DrawTexture(new Rect(r.x, r.yMax - b, r.width, b), solidTex);
            GUI.DrawTexture(new Rect(r.x, r.y, b, r.height), solidTex);
            GUI.DrawTexture(new Rect(r.xMax - b, r.y, b, r.height), solidTex);
        }
        GUI.color = Color.white;
    }

    private void OnGUI()
    {
        EnsureTextures();
        GUI.depth = -50; // Encima de HUD de niveles

        float uiScale = Mathf.Clamp(Screen.height / 900f, 0.78f, 1.25f);

        // Banner de notificación reciente ubicado debajo de las tarjetas superiores para no tapar nunca el HUD de J1/J2
        if (recentNotificationTimer > 0f && !string.IsNullOrEmpty(recentNotification) && !showGrandFinaleCeremony && !showLevelPodiumModal && !showActivityResultModal)
        {
            float alpha = Mathf.Clamp01(recentNotificationTimer * 1.4f);
            float bw = Mathf.Min(Screen.width * 0.46f, 440f * uiScale);
            float bh = 28f * uiScale;
            Rect nr = new Rect((Screen.width - bw) * 0.5f, 134f * uiScale, bw, bh);
            DrawBox(nr, new Color(0.08f, 0.05f, 0.03f, 0.88f * alpha), new Color(0.95f, 0.75f, 0.22f, alpha), 1.5f);

            GUIStyle nStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = Mathf.RoundToInt(12 * uiScale)
            };
            nStyle.normal.textColor = new Color(1f, 0.94f, 0.72f, alpha);
            GUI.Label(nr, "★ " + recentNotification, nStyle);
        }

        if (showActivityResultModal && currentActivityResult != null)
        {
            DrawActivityResultModal(uiScale);
        }

        if (showLevelPodiumModal)
        {
            DrawLevelPodiumModal(uiScale);
        }

        if (showLeaderboardOverlay && !showGrandFinaleCeremony)
        {
            DrawGeneralLeaderboardModal(uiScale);
        }

        if (showGrandFinaleCeremony)
        {
            DrawGrandFinaleCeremonyModal(uiScale);
        }
    }

    private void DrawActivityResultModal(float s)
    {
        // Fondo oscurecido semi-transparente para centrar atención en el modal
        GUI.color = new Color(0f, 0f, 0f, 0.52f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), solidTex);
        GUI.color = Color.white;

        float mw = Mathf.Min(Screen.width * 0.82f, 660f * s);
        float mh = Mathf.Min(Screen.height * 0.82f, 430f * s);
        Rect mr = new Rect((Screen.width - mw) * 0.5f, (Screen.height - mh) * 0.5f, mw, mh);

        // Tarjeta moderna traslúcida con borde dorado sutil
        DrawBox(mr, new Color(0.08f, 0.10f, 0.15f, 0.94f), new Color(0.96f, 0.78f, 0.28f, 0.75f), 1.2f);

        // Listón de aguayo multicolor festivo en el borde superior
        float stripeW = mr.width / 5f;
        Color[] ribbonCols = { new Color(0.92f, 0.22f, 0.35f), new Color(0.96f, 0.78f, 0.16f), new Color(0.18f, 0.82f, 0.48f), new Color(0.16f, 0.68f, 0.95f), new Color(0.72f, 0.25f, 0.88f) };
        for (int i = 0; i < 5; i++)
        {
            GUI.color = ribbonCols[i];
            GUI.DrawTexture(new Rect(mr.x + i * stripeW, mr.y, stripeW, 3f * s), solidTex);
        }
        GUI.color = Color.white;

        GUIStyle titleSt = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            wordWrap = true,
            fontSize = Mathf.RoundToInt(15 * s)
        };
        titleSt.normal.textColor = new Color(1f, 0.90f, 0.45f);

        GUIStyle subSt = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Normal,
            fontSize = Mathf.RoundToInt(11 * s)
        };
        subSt.normal.textColor = new Color(0.78f, 0.82f, 0.90f);

        string modLabel = currentActivityResult.modality == MinigameModality.CooperacionTemporal
            ? "MODALIDAD: COOPERACIÓN TEMPORAL (Puntos por Contribución)"
            : (currentActivityResult.modality == MinigameModality.CompetenciaPostCooperacion
                ? "MODALIDAD: COMPETENCIA TRAS ACTIVIDAD CONJUNTA"
                : "MODALIDAD: COMPETENCIA INDIVIDUAL EN SIMULTÁNEO");

        GUI.Label(new Rect(mr.x + 16f, mr.y + 10f * s, mr.width - 32f, 26f * s), "★ " + currentActivityResult.activityTitle.ToUpperInvariant() + " ★", titleSt);
        GUI.Label(new Rect(mr.x + 16f, mr.y + 36f * s, mr.width - 32f, 18f * s), modLabel, subSt);

        // Tabla comparativa Jugador 1 vs Jugador 2
        PlayerScore p1 = GetPlayer(0);
        PlayerScore p2 = GetPlayer(1);

        float tableY = mr.y + 58f * s;
        float colW = (mr.width - 36f) / 3f;
        float rowH = 30f * s;

        DrawTableRow(mr.x + 18f, tableY, colW, rowH, "CRITERIO", p1.playerName.ToUpperInvariant() + " (J1)", p2.playerName.ToUpperInvariant() + " (J2)", true, s);
        DrawTableRow(mr.x + 18f, tableY + rowH * 1f, colW, rowH, "Puntuación Base", $"{currentActivityResult.p1ScoreEarned} pts", $"{currentActivityResult.p2ScoreEarned} pts", false, s);
        DrawTableRow(mr.x + 18f, tableY + rowH * 2f, colW, rowH, "Tiempo Registrado", $"{currentActivityResult.p1TimeSeconds:0.0} s", $"{currentActivityResult.p2TimeSeconds:0.0} s", false, s);
        DrawTableRow(mr.x + 18f, tableY + rowH * 3f, colW, rowH, "Metas / Aciertos", $"{currentActivityResult.p1ItemsCount}", $"{currentActivityResult.p2ItemsCount}", false, s);
        DrawTableRow(mr.x + 18f, tableY + rowH * 4f, colW, rowH, "Bonificaciones", $"+{currentActivityResult.p1BonusPoints} pts", $"+{currentActivityResult.p2BonusPoints} pts", false, s);
        DrawTableRow(mr.x + 18f, tableY + rowH * 5f, colW, rowH, "Penalizaciones", $"-{currentActivityResult.p1Penalties} pts", $"-{currentActivityResult.p2Penalties} pts", false, s);

        int p1Net = Mathf.Max(0, currentActivityResult.p1ScoreEarned + currentActivityResult.p1BonusPoints - currentActivityResult.p1Penalties);
        int p2Net = Mathf.Max(0, currentActivityResult.p2ScoreEarned + currentActivityResult.p2BonusPoints - currentActivityResult.p2Penalties);
        DrawTableRow(mr.x + 18f, tableY + rowH * 6f, colW, rowH, "TOTAL AGREGADO", $"+{p1Net} PTS ({p1.totalScore})", $"+{p2Net} PTS ({p2.totalScore})", true, s);

        Rect winBox = new Rect(mr.x + 18f, tableY + rowH * 7.15f, mr.width - 36f, 38f * s);
        DrawBox(winBox, new Color(0.08f, 0.22f, 0.14f, 0.90f), new Color(0.35f, 0.95f, 0.55f, 0.75f), 1f);
        GUIStyle winSt = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(13 * s)
        };
        winSt.normal.textColor = new Color(0.55f, 1f, 0.68f);
        string note = string.IsNullOrEmpty(currentActivityResult.summaryNote) ? "" : " · " + currentActivityResult.summaryNote;
        GUI.Label(winBox, $"🏆 GANADOR DE LA ACTIVIDAD: {currentActivityResult.winnerName.ToUpperInvariant()}{note}", winSt);

        Rect closeBtn = new Rect(mr.x + (mr.width - 240f * s) * 0.5f, mr.yMax - 44f * s, 240f * s, 32f * s);
        if (RealisticEnvironmentGenerator.DrawStyledButton(closeBtn, "CONTINUAR LA COMPETENCIA", new Color(0.22f, 0.58f, 0.38f, 0.96f), Mathf.RoundToInt(12 * s)))
        {
            showActivityResultModal = false;
            AndeanAudioSystem.Instance?.PlayMenuClick();
        }
    }

    private void DrawTableRow(float x, float y, float colW, float rowH, string c1, string c2, string c3, bool header, float s)
    {
        Color bg = header ? new Color(0.16f, 0.20f, 0.28f, 0.92f) : new Color(0.10f, 0.12f, 0.17f, 0.70f);
        Color brd = header ? new Color(0.95f, 0.78f, 0.30f, 0.60f) : new Color(1f, 1f, 1f, 0.08f);

        // Fila continua limpia sin cuadrícula agresiva
        DrawBox(new Rect(x, y, colW * 3f, rowH), bg, brd, 1f);

        GUIStyle stLeft = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontStyle = header ? FontStyle.Bold : FontStyle.Normal,
            fontSize = Mathf.RoundToInt((header ? 12 : 11) * s)
        };
        stLeft.normal.textColor = header ? new Color(1f, 0.88f, 0.45f) : new Color(0.92f, 0.92f, 0.94f);

        GUIStyle stCenter = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = header ? FontStyle.Bold : FontStyle.Normal,
            fontSize = Mathf.RoundToInt((header ? 12 : 11) * s)
        };
        stCenter.normal.textColor = header ? new Color(1f, 0.88f, 0.45f) : Color.white;

        GUI.Label(new Rect(x + 12f * s, y, colW - 14f * s, rowH), c1, stLeft);
        GUI.Label(new Rect(x + colW, y, colW, rowH), c2, stCenter);
        GUI.Label(new Rect(x + colW * 2f, y, colW, rowH), c3, stCenter);
    }

    private void DrawLevelPodiumModal(float s)
    {
        float mw = Mathf.Min(Screen.width * 0.94f, 820f * s);
        float mh = Mathf.Min(Screen.height * 0.90f, 540f * s);
        Rect mr = new Rect((Screen.width - mw) * 0.5f, (Screen.height - mh) * 0.5f, mw, mh);

        DrawBox(mr, new Color(0.06f, 0.04f, 0.02f, 0.98f), new Color(1f, 0.80f, 0.22f, 1f), 3f);

        GUIStyle h1 = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(22 * s)
        };
        h1.normal.textColor = new Color(1f, 0.86f, 0.25f);
        GUI.Label(new Rect(mr.x + 16f, mr.y + 14f, mr.width - 32f, 30f * s), "PODIO Y CLASIFICACIÓN — " + levelPodiumTitle.ToUpperInvariant(), h1);

        PlayerScore p1 = GetPlayer(0);
        PlayerScore p2 = GetPlayer(1);

        int lvl = Mathf.Clamp(currentLevelIndex, 0, 2);
        string raceWinnerName = levelPodiumRaceWinnerId == 0 ? p1.playerName : p2.playerName;
        string pointsWinnerName = p1.levelScores[lvl] >= p2.levelScores[lvl] ? p1.playerName : p2.playerName;

        GUIStyle sub = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(13 * s)
        };
        sub.normal.textColor = new Color(0.55f, 0.95f, 0.68f);
        GUI.Label(new Rect(mr.x + 20f, mr.y + 46f * s, mr.width - 40f, 24f * s),
            $"🏁 1º en Llegar a Meta: {raceWinnerName}   |   ⭐ Mayor Puntuación del Nivel: {pointsWinnerName} ({Mathf.Max(p1.levelScores[lvl], p2.levelScores[lvl])} pts)", sub);

        // Podio visual (1º y 2º Lugar del acumulado general)
        int leaderId = GetOverallChampionPlayerId();
        PlayerScore first = GetPlayer(leaderId);
        PlayerScore second = GetPlayer(1 - leaderId);

        float podY = mr.y + 82f * s;
        float podW = 240f * s;
        Rect firstBox = new Rect(mr.x + mr.width * 0.5f - podW - 12f, podY, podW, 118f * s);
        Rect secondBox = new Rect(mr.x + mr.width * 0.5f + 12f, podY + 18f * s, podW, 100f * s);

        DrawBox(firstBox, new Color(0.26f, 0.18f, 0.04f, 0.96f), new Color(1f, 0.84f, 0.20f, 1f), 2.5f);
        DrawBox(secondBox, new Color(0.14f, 0.16f, 0.20f, 0.96f), new Color(0.75f, 0.82f, 0.90f, 1f), 2f);

        GUIStyle podSt = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            wordWrap = true,
            fontSize = Mathf.RoundToInt(13 * s)
        };
        podSt.normal.textColor = Color.white;

        GUI.Label(firstBox, $"🥇 1° LUGAR GENERAL\n{first.playerName.ToUpperInvariant()}\nBicicleta: {first.selectedBicycle}\nTotal Acumulado: {first.totalScore} PTS\nMedallas: 🥇{first.goldMedals} 🥈{first.silverMedals} 🥉{first.bronzeMedals}", podSt);
        GUI.Label(secondBox, $"🥈 2° LUGAR GENERAL\n{second.playerName.ToUpperInvariant()}\nBicicleta: {second.selectedBicycle}\nTotal Acumulado: {second.totalScore} PTS\nMedallas: 🥇{second.goldMedals} 🥈{second.silverMedals} 🥉{second.bronzeMedals}", podSt);

        // Tabla acumulativa oficial Nivel 1 | Nivel 2 | Nivel 3 | Total
        DrawCumulativeScoreTable(new Rect(mr.x + 28f, mr.y + 216f * s, mr.width - 56f, 195f * s), s);

        float btnY = mr.yMax - 54f * s;
        float btnW = 240f * s;
        if (!string.IsNullOrEmpty(levelPodiumNextScene))
        {
            if (GUI.Button(new Rect(mr.x + mr.width * 0.5f - btnW - 14f, btnY, btnW, 40f * s), "AVANZAR AL SIGUIENTE NIVEL ▶"))
            {
                showLevelPodiumModal = false;
                Time.timeScale = 1f;
                SceneManager.LoadScene(levelPodiumNextScene);
            }
            if (GUI.Button(new Rect(mr.x + mr.width * 0.5f + 14f, btnY, btnW, 40f * s), "CONTINUAR EXPLORANDO"))
            {
                showLevelPodiumModal = false;
            }
        }
        else
        {
            if (GUI.Button(new Rect(mr.x + (mr.width - 320f * s) * 0.5f, btnY, 320f * s, 40f * s), "🏆 ABRIR CEREMONIA FINAL DE PREMIACIÓN"))
            {
                OpenGrandFinaleCeremony();
            }
        }
    }

    private void DrawGeneralLeaderboardModal(float s)
    {
        float mw = Mathf.Min(Screen.width * 0.94f, 840f * s);
        float mh = Mathf.Min(Screen.height * 0.90f, 520f * s);
        Rect mr = new Rect((Screen.width - mw) * 0.5f, (Screen.height - mh) * 0.5f, mw, mh);

        DrawBox(mr, new Color(0.05f, 0.04f, 0.02f, 0.97f), new Color(0.96f, 0.76f, 0.24f, 1f), 3f);

        GUIStyle h1 = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(20 * s)
        };
        h1.normal.textColor = new Color(1f, 0.86f, 0.26f);
        GUI.Label(new Rect(mr.x + 16f, mr.y + 14f, mr.width - 32f, 28f * s), "CLASIFICACIÓN GENERAL — LA GRAN CARRERA DE PUCARANI", h1);

        GUIStyle sub = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.RoundToInt(12 * s)
        };
        sub.normal.textColor = new Color(0.85f, 0.82f, 0.72f);
        GUI.Label(new Rect(mr.x + 16f, mr.y + 42f * s, mr.width - 32f, 20f * s),
            "\"DOS RIVALES, UNA COMPETENCIA Y UN SOLO GANADOR\" · Guardado Persistente JSON Activo", sub);

        DrawCumulativeScoreTable(new Rect(mr.x + 26f, mr.y + 72f * s, mr.width - 52f, 210f * s), s);

        // Desglose de coleccionables, medallas y recompensas desbloqueadas
        PlayerScore p1 = GetPlayer(0);
        PlayerScore p2 = GetPlayer(1);
        Rect statBox1 = new Rect(mr.x + 26f, mr.y + 292f * s, (mr.width - 68f) * 0.5f, 155f * s);
        Rect statBox2 = new Rect(statBox1.xMax + 16f, mr.y + 292f * s, (mr.width - 68f) * 0.5f, 155f * s);

        DrawPlayerBreakdownCard(statBox1, p1, new Color(1f, 0.84f, 0.24f), s);
        DrawPlayerBreakdownCard(statBox2, p2, new Color(0.35f, 0.90f, 1f), s);

        if (GUI.Button(new Rect(mr.x + (mr.width - 240f * s) * 0.5f, mr.yMax - 48f * s, 240f * s, 36f * s), "CERRAR CLASIFICACIÓN [TAB]"))
        {
            showLeaderboardOverlay = false;
            AndeanAudioSystem.Instance?.PlayMenuClick();
        }
    }

    private void DrawPlayerBreakdownCard(Rect r, PlayerScore p, Color accent, float s)
    {
        DrawBox(r, new Color(0.11f, 0.08f, 0.05f, 0.94f), accent, 1.5f);
        GUIStyle st = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.UpperLeft,
            wordWrap = true,
            fontSize = Mathf.RoundToInt(11.5f * s)
        };
        st.normal.textColor = Color.white;

        string rewardsStr = p.unlockedRewards != null && p.unlockedRewards.Count > 0
            ? string.Join(", ", p.unlockedRewards.GetRange(Mathf.Max(0, p.unlockedRewards.Count - 3), Mathf.Min(3, p.unlockedRewards.Count)))
            : "En búsqueda de trofeos";

        string txt =
            $"<b>{p.playerName.ToUpperInvariant()} ({p.currentRank}° PUESTO)</b> — {p.selectedBicycle}\n" +
            $"• Monedas: {p.coinsCollected}  |  Monedas Especiales: {p.specialCoinsCollected}  |  Estrellas: {p.starsCollected}\n" +
            $"• Medallas: 🥇 Oro ({p.goldMedals}) · 🥈 Plata ({p.silverMedals}) · 🥉 Bronce ({p.bronzeMedals})\n" +
            $"• Secretos Encontrados: {p.secretObjectsFound}  |  Objetos Especiales: {p.specialObjectsCollected}\n" +
            $"• Victorias Individuales: {p.individualVictories}  |  Desafíos: {p.completedChallenges}  |  Misiones: {p.completedMissions}\n" +
            $"• Últimas Recompensas: {rewardsStr}";

        st.richText = true;
        GUI.Label(new Rect(r.x + 10f, r.y + 8f, r.width - 20f, r.height - 16f), txt, st);
    }

    public void DrawCumulativeScoreTable(Rect area, float s)
    {
        PlayerScore p1 = GetPlayer(0);
        PlayerScore p2 = GetPlayer(1);

        float rowH = area.height / 3.2f;
        float c0 = area.width * 0.28f;
        float cN = (area.width - c0) / 4f;

        DrawScoreRow5(area.x, area.y, c0, cN, rowH, "COMPETIDOR", "NIVEL 1 (LA FIESTA)", "NIVEL 2 (DESAFÍO HUANCAS)", "NIVEL 3 (LA GRAN CARRERA)", "TOTAL ACUMULADO", true, s);

        // Ordenar por clasificación actual
        PlayerScore first = p1.currentRank == 1 ? p1 : p2;
        PlayerScore second = p1.currentRank == 1 ? p2 : p1;

        DrawScoreRow5(area.x, area.y + rowH, c0, cN, rowH,
            $"🥇 1° {first.playerName}", $"{first.levelScores[0]} pts", $"{first.levelScores[1]} pts", $"{first.levelScores[2]} pts", $"{first.totalScore} PTS", false, s);
        DrawScoreRow5(area.x, area.y + rowH * 2f, c0, cN, rowH,
            $"🥈 2° {second.playerName}", $"{second.levelScores[0]} pts", $"{second.levelScores[1]} pts", $"{second.levelScores[2]} pts", $"{second.totalScore} PTS", false, s);
    }

    private void DrawScoreRow5(float x, float y, float c0, float cN, float h, string v0, string v1, string v2, string v3, string v4, bool header, float s)
    {
        Color bg = header ? new Color(0.28f, 0.16f, 0.05f, 0.96f) : new Color(0.14f, 0.10f, 0.06f, 0.92f);
        Color brd = header ? new Color(1f, 0.80f, 0.22f, 0.95f) : new Color(0.50f, 0.38f, 0.22f, 0.75f);

        DrawBox(new Rect(x, y, c0, h), bg, brd, 1f);
        DrawBox(new Rect(x + c0, y, cN, h), bg, brd, 1f);
        DrawBox(new Rect(x + c0 + cN, y, cN, h), bg, brd, 1f);
        DrawBox(new Rect(x + c0 + cN * 2f, y, cN, h), bg, brd, 1f);
        DrawBox(new Rect(x + c0 + cN * 3f, y, cN, h), bg, brd, 1f);

        GUIStyle st = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = header ? FontStyle.Bold : FontStyle.Bold,
            fontSize = Mathf.RoundToInt((header ? 13 : 13) * s)
        };
        st.normal.textColor = header ? new Color(1f, 0.88f, 0.36f) : Color.white;

        GUI.Label(new Rect(x + 4f, y, c0 - 8f, h), v0, st);
        GUI.Label(new Rect(x + c0 + 4f, y, cN - 8f, h), v1, st);
        GUI.Label(new Rect(x + c0 + cN + 4f, y, cN - 8f, h), v2, st);
        GUI.Label(new Rect(x + c0 + cN * 2f + 4f, y, cN - 8f, h), v3, st);
        st.normal.textColor = header ? new Color(1f, 0.88f, 0.36f) : new Color(0.45f, 1f, 0.58f);
        GUI.Label(new Rect(x + c0 + cN * 3f + 4f, y, cN - 8f, h), v4, st);
    }

    private void DrawGrandFinaleCeremonyModal(float s)
    {
        float mw = Mathf.Min(Screen.width * 0.96f, 920f * s);
        float mh = Mathf.Min(Screen.height * 0.94f, 635f * s);
        Rect mr = new Rect((Screen.width - mw) * 0.5f, (Screen.height - mh) * 0.5f, mw, mh);

        DrawBox(mr, new Color(0.05f, 0.03f, 0.01f, 0.98f), new Color(1f, 0.84f, 0.22f, 1f), 3.5f);

        int champId = GetOverallChampionPlayerId();
        PlayerScore champ = GetPlayer(champId);
        PlayerScore runnerUp = GetPlayer(1 - champId);

        GUIStyle crownSt = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(22 * s)
        };
        crownSt.normal.textColor = new Color(1f, 0.88f, 0.24f);
        GUI.Label(new Rect(mr.x + 16f, mr.y + 10f, mr.width - 32f, 28f * s), "🏆 CAMPEÓN DE LA GRAN CARRERA DE PUCARANI 🏆", crownSt);

        GUIStyle winnerBanner = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(15 * s)
        };
        winnerBanner.normal.textColor = new Color(0.45f, 1f, 0.62f);
        int team1Total = GetTeamTotalScore(0);
        int team2Total = GetTeamTotalScore(1);
        string teamBanner = (tournamentData != null && tournamentData.is2v2TeamMode)
            ? $"  |  EQUIPO 1 (Norte): {team1Total} PTS vs EQUIPO 2 (Sur): {team2Total} PTS"
            : "";
        GUI.Label(new Rect(mr.x + 16f, mr.y + 38f * s, mr.width - 32f, 24f * s),
            $"★ PADRE JUSTINO ANUNCIA: {champ.playerName.ToUpperInvariant()} SE CORONA CAMPEÓN ({champ.totalScore} PTS){teamBanner} ★", winnerBanner);

        if (tieBreakerActive)
        {
            Rect tbBox = new Rect(mr.x + 30f, mr.y + 68f * s, mr.width - 60f, 84f * s);
            DrawBox(tbBox, new Color(0.32f, 0.08f, 0.04f, 0.96f), new Color(1f, 0.55f, 0.20f, 1f), 2f);
            GUIStyle tbSt = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                fontSize = Mathf.RoundToInt(13.5f * s)
            };
            tbSt.normal.textColor = Color.white;
            GUI.Label(tbBox,
                $"⚡ PRUEBA DE DESEMPATE EN VIVO ({tieBreakerTimer:0.0}s) ⚡\n" +
                $"Heleuterio (Pulsa [W] o [ESPACIO]): {tieBreakerP1Clicks} aciertos   |   Silverio (Pulsa [FLECHA ARRIBA] o [ENTER]): {tieBreakerP2Clicks} aciertos", tbSt);
        }
        else
        {
            // Podio Escalonado 1° y 2° Lugar con animación de celebración
            float bounce = Mathf.Sin(Time.unscaledTime * 5f) * 3.5f * s;
            Rect goldPod = new Rect(mr.x + 32f, mr.y + 66f * s + bounce, (mr.width - 80f) * 0.54f, 104f * s);
            Rect silvPod = new Rect(goldPod.xMax + 16f, mr.y + 78f * s, (mr.width - 80f) * 0.46f, 92f * s);

            DrawBox(goldPod, new Color(0.28f, 0.20f, 0.04f, 0.96f), new Color(1f, 0.86f, 0.20f, 1f), 2.5f);
            DrawBox(silvPod, new Color(0.14f, 0.16f, 0.20f, 0.96f), new Color(0.75f, 0.82f, 0.92f, 1f), 2f);

            GUIStyle pSt = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                fontSize = Mathf.RoundToInt(11.5f * s)
            };
            pSt.normal.textColor = Color.white;

            GUI.Label(goldPod,
                $"🥇 TÍTULO OFICIAL: CAMPEÓN DE LA GRAN CARRERA DE PUCARANI\n" +
                $"{champ.playerName.ToUpperInvariant()} · Total 3 Niveles: {champ.totalScore} PTS\n" +
                $"Medallas: 🥇{champ.goldMedals} 🥈{champ.silverMedals} 🥉{champ.bronzeMedals} · Coleccionables: {champ.TotalCollectibles} · Victorias: {champ.individualVictories}\n" +
                $"Equipos: Eq.1 Huanca Norte ({team1Total} pts) vs Eq.2 Huanca Sur ({team2Total} pts)", pSt);

            GUI.Label(silvPod,
                $"🥈 2° LUGAR GENERAL — GRAN RIVAL DE HONOR: {runnerUp.playerName.ToUpperInvariant()}\n" +
                $"Total 3 Niveles: {runnerUp.totalScore} PTS (N1:{runnerUp.levelScores[0]} | N2:{runnerUp.levelScores[1]} | N3:{runnerUp.levelScores[2]})\n" +
                $"Medallas: 🥇{runnerUp.goldMedals} 🥈{runnerUp.silverMedals} 🥉{runnerUp.bronzeMedals} · Coleccionables: {runnerUp.TotalCollectibles} · Victorias: {runnerUp.individualVictories}", pSt);
        }

        // Resumen completo de los 3 niveles (Nivel 1: El Calvario | Nivel 2: La Recolección | Nivel 3: La Gran Fiesta)
        DrawCumulativeScoreTable(new Rect(mr.x + 32f, mr.y + 178f * s, mr.width - 64f, 148f * s), s);

        // Historial reciente de resultados de minijuegos y puntuación por equipos / individual
        Rect histBox = new Rect(mr.x + 32f, mr.y + 334f * s, mr.width - 64f, 54f * s);
        DrawBox(histBox, new Color(0.11f, 0.08f, 0.04f, 0.94f), new Color(0.85f, 0.68f, 0.25f, 0.9f), 1.5f);
        GUIStyle histSt = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            wordWrap = true,
            fontSize = Mathf.RoundToInt(11f * s)
        };
        histSt.normal.textColor = new Color(0.95f, 0.92f, 0.80f);
        string recentGames = "Minijuegos Registrados: ";
        if (tournamentData != null && tournamentData.activityHistory != null && tournamentData.activityHistory.Count > 0)
        {
            int startIdx = Mathf.Max(0, tournamentData.activityHistory.Count - 4);
            List<string> items = new List<string>();
            for (int i = startIdx; i < tournamentData.activityHistory.Count; i++)
            {
                var a = tournamentData.activityHistory[i];
                items.Add($"{a.activityTitle} (J1:+{a.p1ScoreEarned} / J2:+{a.p2ScoreEarned} -> {a.winnerName})");
            }
            recentGames += string.Join(" · ", items);
        }
        else
        {
            recentGames += "El Camino de las Señales · El Sapo de la Suerte · ¡Que Viva la Fiesta! · El Desafío de los Aros · El Eco de los Andes";
        }
        PlayerScore p3 = GetPlayer(2);
        PlayerScore p4 = GetPlayer(3);
        string teamDetail = $"Puntuación Individual y Equipos (2vs2) — Equipo 1: Heleuterio ({GetPlayer(0).totalScore}) + {p3.playerName} ({p3.totalScore}) = {team1Total} PTS  |  Equipo 2: Silverio ({GetPlayer(1).totalScore}) + {p4.playerName} ({p4.totalScore}) = {team2Total} PTS";
        GUI.Label(histBox, recentGames + "\n" + teamDetail, histSt);

        // Tarjetas de estadísticas finales
        Rect card1 = new Rect(mr.x + 32f, mr.y + 394f * s, (mr.width - 80f) * 0.5f, 114f * s);
        Rect card2 = new Rect(card1.xMax + 16f, mr.y + 394f * s, (mr.width - 80f) * 0.5f, 114f * s);
        DrawPlayerBreakdownCard(card1, GetPlayer(0), new Color(1f, 0.84f, 0.24f), s);
        DrawPlayerBreakdownCard(card2, GetPlayer(1), new Color(0.35f, 0.90f, 1f), s);

        // Mensaje final de Padre Justino cerrando la historia
        Rect storyBox = new Rect(mr.x + 32f, mr.y + 514f * s, mr.width - 64f, 44f * s);
        DrawBox(storyBox, new Color(0.14f, 0.10f, 0.05f, 0.94f), new Color(0.85f, 0.68f, 0.28f, 0.9f), 1.5f);
        GUIStyle storySt = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Italic,
            wordWrap = true,
            fontSize = Mathf.RoundToInt(11f * s)
        };
        storySt.normal.textColor = new Color(1f, 0.94f, 0.78f);
        string tieNote = string.IsNullOrEmpty(tieBreakerResolutionReason) ? "" : (" (" + tieBreakerResolutionReason + ")");
        GUI.Label(storyBox,
            $"Padre Justino: \"Tras demostrar su ingenio en la Gran Fiesta de Pucarani (Nivel 1), completar el Desafío de los Huancas preparando las bicicletas (Nivel 2) y coronarse en la Gran Carrera de los Huancas (Nivel 3), " +
            $"{champ.playerName} recibe el título de GRAN CAMPEÓN DE LOS HUANCAS.\"{tieNote}", storySt);

        float btnY = mr.yMax - 48f * s;
        if (GUI.Button(new Rect(mr.x + mr.width * 0.5f - 290f * s, btnY, 270f * s, 36f * s), "NUEVA GRAN CARRERA (REINICIAR)"))
        {
            showGrandFinaleCeremony = false;
            StartNewTournament();
            SceneManager.LoadScene("Nivel 3");
        }
        if (GUI.Button(new Rect(mr.x + mr.width * 0.5f + 20f * s, btnY, 270f * s, 36f * s), "VOLVER AL MENÚ PRINCIPAL"))
        {
            showGrandFinaleCeremony = false;
            SceneManager.LoadScene("Menu");
        }
    }
}

/// <summary>
/// Elemento que aparece en el Minimapa Circular y Brújula de cada jugador.
/// </summary>
public struct MinimapBlip
{
    public Vector3 worldPosition;
    public Color color;
    public string symbol; // Ej: "M" misión, "$" moneda, "★" secreto/pista, "C" control, "A" atajo, "P" POI, "⚑" meta
    public float sizeMultiplier;

    public MinimapBlip(Vector3 pos, Color col, string sym = "", float size = 1f)
    {
        worldPosition = pos;
        color = col;
        symbol = sym;
        sizeMultiplier = size;
    }
}

/// <summary>
/// Sistema de Minimapa Topográfico Realista + Brújula Cardinal independiente para cada jugador en pantalla dividida o individual.
/// </summary>
public static class MinimapRadarHUD
{
    private static Texture2D topoCircleTex;
    private static Texture2D bezelRingTex;
    private static Texture2D fovConeTex;
    private static Texture2D dotTex;
    private static Texture2D playerArrowTex;
    private static Texture2D solidTex;

    private static void EnsureRadarTextures()
    {
        if (solidTex == null)
        {
            solidTex = new Texture2D(1, 1);
            solidTex.SetPixel(0, 0, Color.white);
            solidTex.Apply();
        }

        if (topoCircleTex == null)
        {
            int res = 256;
            topoCircleTex = new Texture2D(res, res, TextureFormat.ARGB32, false);
            topoCircleTex.wrapMode = TextureWrapMode.Clamp;
            bezelRingTex = new Texture2D(res, res, TextureFormat.ARGB32, false);
            bezelRingTex.wrapMode = TextureWrapMode.Clamp;
            fovConeTex = new Texture2D(res, res, TextureFormat.ARGB32, false);
            fovConeTex.wrapMode = TextureWrapMode.Clamp;

            float center = (res - 1) * 0.5f;
            float maxR = center;

            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / maxR;

                    if (d <= 1f)
                    {
                        float edgeAlpha = Mathf.Clamp01((1f - d) * 24f);

                        // Relieve topográfico realista del Altiplano de Pucarani (curvas de nivel, praderas, terrazas y caminos)
                        float nx = x * 0.045f;
                        float ny = y * 0.045f;
                        float elev = Mathf.PerlinNoise(nx + 1.7f, ny + 2.3f) * 0.65f
                                   + Mathf.PerlinNoise(nx * 2.4f + 5.1f, ny * 2.4f + 3.8f) * 0.35f;

                        // Colores cartográficos por altitud: valle verde oliva, pampa ocre, ladera rocosa
                        Color lowVal = new Color(0.14f, 0.23f, 0.13f, 0.94f);
                        Color midTerrace = new Color(0.24f, 0.25f, 0.16f, 0.94f);
                        Color highRidge = new Color(0.34f, 0.29f, 0.20f, 0.94f);
                        Color terrainCol = elev < 0.48f
                            ? Color.Lerp(lowVal, midTerrace, elev / 0.48f)
                            : Color.Lerp(midTerrace, highRidge, (elev - 0.48f) / 0.52f);

                        // Líneas de contorno topográfico (curvas de nivel cada 0.12 de elevación)
                        float contourPhase = Mathf.Abs((elev * 8.5f) - Mathf.Round(elev * 8.5f));
                        if (contourPhase < 0.055f)
                        {
                            terrainCol = Color.Lerp(terrainCol, new Color(0.58f, 0.50f, 0.34f, 0.95f), 0.38f);
                        }

                        // Retícula cartográfica sutil cada 32 px
                        if ((x % 32 == 0 || y % 32 == 0) && d < 0.88f)
                        {
                            terrainCol = Color.Lerp(terrainCol, new Color(0.75f, 0.82f, 0.70f, 0.95f), 0.12f);
                        }

                        // Viñeta periférica para dar profundidad de lente de exploración
                        float vignette = Mathf.Clamp01(1f - Mathf.Pow(d, 2.6f) * 0.42f);
                        terrainCol.r *= vignette;
                        terrainCol.g *= vignette;
                        terrainCol.b *= vignette;
                        terrainCol.a = 0.94f * edgeAlpha;
                        topoCircleTex.SetPixel(x, y, terrainCol);

                        // Bisel metálico dorado/bronce con graduaciones de brújula cada 15° y anillos de escala
                        float angleDeg = (Mathf.Atan2(dx, dy) * Mathf.Rad2Deg + 360f) % 360f;
                        float tick15 = Mathf.Abs((angleDeg / 15f) - Mathf.Round(angleDeg / 15f));
                        float tick45 = Mathf.Abs((angleDeg / 45f) - Mathf.Round(angleDeg / 45f));

                        bool isOuterFrame = d >= 0.89f && d <= 1.0f;
                        bool isInnerGoldLip = Mathf.Abs(d - 0.89f) < 0.014f || Mathf.Abs(d - 0.985f) < 0.015f;
                        bool isDegreeTick = (d >= 0.83f && d <= 0.89f && tick15 < 0.045f) || (d >= 0.79f && d <= 0.89f && tick45 < 0.06f);
                        bool isScaleRing = Mathf.Abs(d - 0.46f) < 0.010f;

                        if (isInnerGoldLip || isDegreeTick)
                        {
                            bezelRingTex.SetPixel(x, y, new Color(1f, 0.84f, 0.32f, edgeAlpha));
                        }
                        else if (isOuterFrame)
                        {
                            bezelRingTex.SetPixel(x, y, new Color(0.20f, 0.14f, 0.07f, 0.96f * edgeAlpha));
                        }
                        else if (isScaleRing)
                        {
                            bezelRingTex.SetPixel(x, y, new Color(0.92f, 0.84f, 0.55f, 0.28f));
                        }
                        else
                        {
                            bezelRingTex.SetPixel(x, y, Color.clear);
                        }

                        // Cono de visión hacia adelante (arriba en la textura = +Y)
                        if (dy > 0f && d < 0.86f)
                        {
                            float halfAngle = Mathf.Atan2(Mathf.Abs(dx), dy) * Mathf.Rad2Deg;
                            if (halfAngle <= 32f)
                            {
                                float coneAlpha = (1f - (halfAngle / 32f)) * (1f - d) * 0.26f;
                                fovConeTex.SetPixel(x, y, new Color(0.55f, 0.95f, 1f, coneAlpha));
                            }
                            else
                            {
                                fovConeTex.SetPixel(x, y, Color.clear);
                            }
                        }
                        else
                        {
                            fovConeTex.SetPixel(x, y, Color.clear);
                        }
                    }
                    else
                    {
                        topoCircleTex.SetPixel(x, y, Color.clear);
                        bezelRingTex.SetPixel(x, y, Color.clear);
                        fovConeTex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            topoCircleTex.Apply();
            bezelRingTex.Apply();
            fovConeTex.Apply();
        }

        if (dotTex == null)
        {
            int res = 32;
            dotTex = new Texture2D(res, res, TextureFormat.ARGB32, false);
            float c = (res - 1) * 0.5f;
            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / c;
                    if (d <= 1f)
                    {
                        // Borde oscuro exterior y centro brillante para que cada marcador destaque con nitidez
                        float alpha = Mathf.Clamp01((1f - d) * 6f);
                        Color col = d > 0.72f ? new Color(0.08f, 0.06f, 0.04f, alpha) : new Color(1f, 1f, 1f, alpha);
                        dotTex.SetPixel(x, y, col);
                    }
                    else
                    {
                        dotTex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            dotTex.Apply();
        }

        if (playerArrowTex == null)
        {
            int res = 36;
            playerArrowTex = new Texture2D(res, res, TextureFormat.ARGB32, false);
            float cx = (res - 1) * 0.5f;
            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    float nx = (x - cx) / cx; // -1..1
                    float ny = (y - cx) / cx; // -1..1 (arriba es +1)
                    // Flecha tipo chevron apuntando hacia arriba (+ny)
                    bool insideArrow = ny <= 0.78f && ny >= -0.62f
                                       && Mathf.Abs(nx) <= (0.78f - ny) * 0.48f
                                       && !(ny < -0.18f && Mathf.Abs(nx) < (-0.18f - ny) * 0.55f);
                    if (insideArrow)
                    {
                        bool border = Mathf.Abs(Mathf.Abs(nx) - (0.78f - ny) * 0.48f) < 0.09f || ny > 0.65f;
                        playerArrowTex.SetPixel(x, y, border ? new Color(0.12f, 0.08f, 0.02f, 1f) : new Color(1f, 0.92f, 0.22f, 1f));
                    }
                    else
                    {
                        playerArrowTex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            playerArrowTex.Apply();
        }
    }

    /// <summary>
    /// Dibuja un minimapa topográfico realista de exploración con trazado de ruta, cono de visión, brújula N/S/E/O,
    /// jugador, rival, monedas, misiones, controles, atajos, POIs y meta, ubicado limpiamente sin solapar barras inferiores.
    /// </summary>
    public static void DrawCircularMinimap(
        Rect viewportPixelRect,
        string playerTitle,
        Transform playerTransform,
        Transform rivalTransform,
        Vector3? goalWorldPos,
        List<MinimapBlip> blips,
        float radarRangeMeters = 85f,
        bool alignBottomRightOfViewport = true)
    {
        if (playerTransform == null) return;
        EnsureRadarTextures();

        float uiScale = Mathf.Clamp(Screen.height / 900f, 0.72f, 1.2f);
        float diameter = Mathf.Clamp(Mathf.Min(viewportPixelRect.width, viewportPixelRect.height) * 0.23f, 114f * uiScale, 152f * uiScale);
        float margin = 14f * uiScale;

        // Convertir viewportPixelRect (origen abajo-izquierda) a coordenadas GUI (origen arriba-izquierda)
        float guiViewBottom = Screen.height - viewportPixelRect.y;

        float mapX = alignBottomRightOfViewport
            ? (viewportPixelRect.x + viewportPixelRect.width - diameter - margin)
            : (viewportPixelRect.x + margin);

        // Elevar el minimapa por encima de las barras inferiores de controles/mensajes (94px * uiScale de margen inferior)
        float mapY = guiViewBottom - diameter - 94f * uiScale;

        Rect mapRect = new Rect(mapX, mapY, diameter, diameter);
        Vector2 mapCenter = mapRect.center;
        float radius = diameter * 0.44f;

        // 1. Fondo topográfico realista y cono de visión de cámara
        GUI.color = Color.white;
        GUI.DrawTexture(mapRect, topoCircleTex);
        GUI.DrawTexture(mapRect, fovConeTex);

        float playerYaw = playerTransform.eulerAngles.y;
        float radYaw = playerYaw * Mathf.Deg2Rad;
        Vector3 pPos = playerTransform.position;

        // 2. Trazado dinámico de caminos/calles sobre el minimapa para dar realismo de exploración
        DrawRoadNetworkOnMinimap(mapCenter, pPos, radYaw, radarRangeMeters, radius * 0.84f, goalWorldPos, uiScale);

        // 3. Bisel metálico graduado y brújula cardinal rotativa (N, S, E, O)
        GUI.color = Color.white;
        GUI.DrawTexture(mapRect, bezelRingTex);

        DrawCardinalLetter(mapCenter, radius * 0.93f, 0f - playerYaw, "N", new Color(1f, 0.32f, 0.26f), uiScale);
        DrawCardinalLetter(mapCenter, radius * 0.93f, 90f - playerYaw, "E", new Color(1f, 0.92f, 0.68f), uiScale);
        DrawCardinalLetter(mapCenter, radius * 0.93f, 180f - playerYaw, "S", new Color(0.92f, 0.86f, 0.68f), uiScale);
        DrawCardinalLetter(mapCenter, radius * 0.93f, 270f - playerYaw, "O", new Color(0.92f, 0.86f, 0.68f), uiScale);

        // 4. Dibujar blips (monedas, objetos secretos, misiones, controles, atajos, POIs)
        if (blips != null)
        {
            GUIStyle symSt = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                fontSize = Mathf.RoundToInt(9f * uiScale)
            };

            for (int i = 0; i < blips.Count; i++)
            {
                MinimapBlip b = blips[i];
                Vector2 offset2D = WorldToRadarOffset(pPos, b.worldPosition, radYaw, radarRangeMeters, radius * 0.82f);
                Vector2 pt = mapCenter + offset2D;
                float dotSz = Mathf.Clamp(7.2f * b.sizeMultiplier * uiScale, 5.5f, 13.5f);

                GUI.color = b.color;
                GUI.DrawTexture(new Rect(pt.x - dotSz * 0.5f, pt.y - dotSz * 0.5f, dotSz, dotSz), dotTex);

                if (!string.IsNullOrEmpty(b.symbol))
                {
                    symSt.normal.textColor = Color.white;
                    GUI.Label(new Rect(pt.x - 10f, pt.y - 9f, 20f, 18f), b.symbol, symSt);
                }
            }
        }

        // 5. Meta / Objetivo principal con pulso luminoso
        if (goalWorldPos.HasValue)
        {
            Vector2 goalOff = WorldToRadarOffset(pPos, goalWorldPos.Value, radYaw, radarRangeMeters, radius * 0.85f);
            Vector2 gpt = mapCenter + goalOff;
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.16f;
            float gSz = 12f * uiScale * pulse;
            GUI.color = new Color(0.20f, 1f, 0.48f, 1f);
            GUI.DrawTexture(new Rect(gpt.x - gSz * 0.5f, gpt.y - gSz * 0.5f, gSz, gSz), dotTex);
        }

        // 6. Rival en el radar con etiqueta "R"
        if (rivalTransform != null)
        {
            Vector2 rivOff = WorldToRadarOffset(pPos, rivalTransform.position, radYaw, radarRangeMeters, radius * 0.83f);
            Vector2 rpt = mapCenter + rivOff;
            float rSz = 11.5f * uiScale;
            GUI.color = new Color(1f, 0.28f, 0.24f, 1f);
            GUI.DrawTexture(new Rect(rpt.x - rSz * 0.5f, rpt.y - rSz * 0.5f, rSz, rSz), dotTex);
        }

        // 7. Flecha direccional del jugador en el centro del minimapa
        float arrowSz = 15f * uiScale;
        GUI.color = Color.white;
        GUI.DrawTexture(new Rect(mapCenter.x - arrowSz * 0.5f, mapCenter.y - arrowSz * 0.5f, arrowSz, arrowSz), playerArrowTex);

        // 8. Placa cartográfica inferior con rumbo, coordenadas y leyenda compacta
        string headingDir = GetCardinalHeadingName(playerYaw);
        Rect capRect = new Rect(mapRect.x - 6f, mapRect.yMax + 2f, mapRect.width + 12f, 22f * uiScale);
        GUI.color = new Color(0.88f, 0.70f, 0.24f, 0.92f);
        GUI.DrawTexture(capRect, solidTex);
        GUI.color = new Color(0.08f, 0.06f, 0.04f, 0.94f);
        GUI.DrawTexture(new Rect(capRect.x + 1.5f, capRect.y + 1.5f, capRect.width - 3f, capRect.height - 3f), solidTex);
        GUI.color = Color.white;

        GUIStyle capSt = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(9f * uiScale)
        };
        capSt.normal.textColor = new Color(1f, 0.90f, 0.48f);
        GUI.Label(capRect, $"{playerTitle} · {headingDir} ({Mathf.RoundToInt(playerYaw)}°) · {Mathf.RoundToInt(radarRangeMeters)}m", capSt);
    }

    private static void DrawRoadNetworkOnMinimap(Vector2 mapCenter, Vector3 pPos, float radYaw, float range, float maxPixR, Vector3? goalPos, float uiScale)
    {
        // Dibuja segmentos del camino principal y calles transversales de Pucarani dentro del círculo del minimapa
        float stepZ = 8f;
        float startZ = Mathf.Floor((pPos.z - range) / stepZ) * stepZ;
        float endZ = pPos.z + range;

        Color roadBorderCol = new Color(0.22f, 0.18f, 0.13f, 0.78f);
        Color roadFillCol = new Color(0.54f, 0.47f, 0.36f, 0.82f);

        for (float z = startZ; z <= endZ; z += stepZ)
        {
            Vector3 wPt = new Vector3(0f, pPos.y, z);
            Vector2 off = WorldToRadarOffset(pPos, wPt, radYaw, range, maxPixR);
            if (off.magnitude < maxPixR * 0.92f)
            {
                Vector2 pt = mapCenter + off;
                float rW = 6.5f * uiScale;
                GUI.color = roadBorderCol;
                GUI.DrawTexture(new Rect(pt.x - rW * 0.5f - 1f, pt.y - rW * 0.5f - 1f, rW + 2f, rW + 2f), solidTex);
                GUI.color = roadFillCol;
                GUI.DrawTexture(new Rect(pt.x - rW * 0.5f, pt.y - rW * 0.5f, rW, rW), solidTex);
            }
        }

        // Si estamos en la plaza/pueblo (cerca de Z = -60..60), dibujar también el anillo vial de la plaza
        if (Mathf.Abs(pPos.z) < 95f)
        {
            for (float x = -48f; x <= 48f; x += 8f)
            {
                Vector2 offX = WorldToRadarOffset(pPos, new Vector3(x, pPos.y, 0f), radYaw, range, maxPixR);
                if (offX.magnitude < maxPixR * 0.90f)
                {
                    Vector2 pt = mapCenter + offX;
                    float rW = 5.2f * uiScale;
                    GUI.color = roadFillCol;
                    GUI.DrawTexture(new Rect(pt.x - rW * 0.5f, pt.y - rW * 0.5f, rW, rW), solidTex);
                }
            }
        }

        // Línea guía punteada hacia el objetivo activo
        if (goalPos.HasValue)
        {
            GUI.color = new Color(0.35f, 1f, 0.62f, 0.45f);
            for (int s = 1; s <= 5; s++)
            {
                Vector3 sample = Vector3.Lerp(pPos, goalPos.Value, s / 6f);
                Vector2 off = WorldToRadarOffset(pPos, sample, radYaw, range, maxPixR);
                Vector2 pt = mapCenter + off;
                GUI.DrawTexture(new Rect(pt.x - 1.5f, pt.y - 1.5f, 3f, 3f), solidTex);
            }
        }
        GUI.color = Color.white;
    }

    private static Vector2 WorldToRadarOffset(Vector3 playerPos, Vector3 targetPos, float playerYawRad, float maxRange, float maxPixelRadius)
    {
        float dx = targetPos.x - playerPos.x;
        float dz = targetPos.z - playerPos.z;

        // Rotar según hacia dónde mira el jugador (arriba en el radar = frente del jugador)
        float cos = Mathf.Cos(playerYawRad);
        float sin = Mathf.Sin(playerYawRad);
        float localX = dx * cos - dz * sin;
        float localZ = dx * sin + dz * cos;

        Vector2 norm = new Vector2(localX, localZ) / Mathf.Max(1f, maxRange);
        if (norm.magnitude > 1f) norm.Normalize();

        // En GUI, Y positivo es hacia abajo, por lo que invertimos localZ
        return new Vector2(norm.x * maxPixelRadius, -norm.y * maxPixelRadius);
    }

    private static void DrawCardinalLetter(Vector2 center, float radius, float angleDeg, string letter, Color col, float s)
    {
        float rad = angleDeg * Mathf.Deg2Rad;
        Vector2 pos = center + new Vector2(Mathf.Sin(rad) * radius, -Mathf.Cos(rad) * radius);
        GUIStyle st = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontStyle = FontStyle.Bold,
            fontSize = Mathf.RoundToInt(10.5f * s)
        };
        st.normal.textColor = col;
        GUI.color = Color.white;
        GUI.Label(new Rect(pos.x - 10f, pos.y - 9f, 20f, 18f), letter, st);
    }

    private static string GetCardinalHeadingName(float yaw)
    {
        yaw = (yaw % 360f + 360f) % 360f;
        if (yaw >= 337.5f || yaw < 22.5f) return "N";
        if (yaw < 67.5f) return "NE";
        if (yaw < 112.5f) return "E";
        if (yaw < 157.5f) return "SE";
        if (yaw < 202.5f) return "S";
        if (yaw < 247.5f) return "SO";
        if (yaw < 292.5f) return "O";
        return "NO";
    }
}

/// <summary>
/// Cargador y normalizador del modelo de Blender "Assets/Mapa_blender/Mapa_Pucarani completo.fbx"
/// (contiene las mallas reales de Pucarani: map.osm_buildings, map.osm_roads_*, map.osm_vegetation).
/// Elimina cualquier cámara o luz interna exportada desde Blender, centra sus Bounds automáticamente
/// y aplica materiales andinos URP sin deslumbramiento.
/// </summary>
public static class PucaraniFbxLoader
{
    public const string CompleteMapFbxPath = "Assets/Mapa_blender/Mapa_Pucarani completo.fbx";
    public const string ReducedMapFbxPath = "Assets/Mapa_blender/Mapa_Jugable.fbx";

    public static GameObject InstantiatePucaraniCompleteMap(Transform parent, Vector3 targetPosition, Vector3 scale, float yRotation = 0f, float targetSpanMeters = 360f)
    {
        GameObject prefab = null;

#if UNITY_EDITOR
        // Inspeccionar los dos archivos FBX en Assets/Mapa_blender (mapa completo vs mapa reducido) y seleccionar el más adecuado
        GameObject completeFbx = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(CompleteMapFbxPath);
        GameObject reducedFbx = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(ReducedMapFbxPath);

        int completeMeshes = completeFbx != null ? completeFbx.GetComponentsInChildren<MeshFilter>(true).Length : 0;
        int reducedMeshes = reducedFbx != null ? reducedFbx.GetComponentsInChildren<MeshFilter>(true).Length : 0;

        if (completeFbx != null && completeMeshes >= reducedMeshes)
        {
            prefab = completeFbx;
        }
        else if (reducedFbx != null)
        {
            prefab = reducedFbx;
        }
#endif
        if (prefab == null)
        {
            prefab = Resources.Load<GameObject>("Mapa_Pucarani completo");
        }

        GameObject wrapper = new GameObject("Mapa_Blender_Pucarani_Completo");
        if (parent != null) wrapper.transform.SetParent(parent, false);
        wrapper.transform.position = targetPosition;
        wrapper.transform.rotation = Quaternion.Euler(0f, yRotation, 0f);

        if (prefab != null)
        {
            GameObject instance = UnityEngine.Object.Instantiate(prefab, wrapper.transform);
            instance.name = "Mapa_Pucarani_FBX_Mallas";
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = scale;

            SanitizeAndStyleFbxInstance(instance, targetPosition, targetSpanMeters);
            return wrapper;
        }

        return wrapper;
    }

    /// <summary>
    /// Limpia cámaras/luces exportadas desde Blender en una instancia de Mapa_Pucarani completo.fbx,
    /// centra sus mallas respecto a targetPosition y aplica materiales andinos mate.
    /// </summary>
    public static void SanitizeAndStyleFbxInstance(GameObject instance, Vector3 targetWorldAnchor, float targetSpanMeters = 360f)
    {
        if (instance == null) return;

        // 1. CRÍTICO: Eliminar Cámaras, AudioListeners y Luces internas exportadas desde Blender
        // (eran las que tapaban las cámaras de los jugadores con un plano marrón o quemaban la luz en blanco)
        Camera[] fbxCams = instance.GetComponentsInChildren<Camera>(true);
        for (int i = 0; i < fbxCams.Length; i++)
        {
            if (fbxCams[i] != null)
            {
                fbxCams[i].enabled = false;
                RealisticEnvironmentGenerator.SafeDestroy(fbxCams[i].gameObject);
            }
        }

        AudioListener[] fbxListeners = instance.GetComponentsInChildren<AudioListener>(true);
        for (int i = 0; i < fbxListeners.Length; i++)
        {
            if (fbxListeners[i] != null)
            {
                RealisticEnvironmentGenerator.SafeDestroy(fbxListeners[i]);
            }
        }

        Light[] fbxLights = instance.GetComponentsInChildren<Light>(true);
        for (int i = 0; i < fbxLights.Length; i++)
        {
            if (fbxLights[i] != null)
            {
                fbxLights[i].enabled = false;
                RealisticEnvironmentGenerator.SafeDestroy(fbxLights[i].gameObject);
            }
        }

        // 2. Aplicar materiales PBR con texturas orgánicas de 1024px y mapas de normales a edificios, calles y vegetación
        Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);

        if (lit != null)
        {
            Material wallMat = RealisticEnvironmentGenerator.GetAdobeWallMaterial(new Color(0.92f, 0.80f, 0.64f), new Vector2(3f, 3f));
            Material roofMat = RealisticEnvironmentGenerator.GetTerracottaRoofMaterial(new Vector2(4f, 4f));
            Material primaryRoadMat = RealisticEnvironmentGenerator.GetRockMaterial(new Color(0.56f, 0.50f, 0.42f), new Vector2(18f, 18f));
            Material cobbleRoadMat = RealisticEnvironmentGenerator.GetCobblestoneMaterial(new Vector2(22f, 22f));
            Material trailMat = RealisticEnvironmentGenerator.GetAndeanTerrainMaterial(new Vector2(20f, 20f));
            Material vegMat = RealisticEnvironmentGenerator.GetAltiplanoGrassMaterial(new Vector2(16f, 16f));

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                string n = r.gameObject.name.ToLowerInvariant();

                // Quitar cualquier MeshCollider automático que pueda bloquear el paso en la pista
                Collider existingCol = r.GetComponent<Collider>();
                if (existingCol != null)
                {
                    RealisticEnvironmentGenerator.SafeDestroy(existingCol);
                }

                if (n.Contains("profile"))
                {
                    // Ocultar plantillas de perfil 2D de Blender-OSM (profile_roads_*) para que no floten en la vista
                    r.enabled = false;
                    r.gameObject.SetActive(false);
                    continue;
                }
                else if (n.Contains("building"))
                {
                    Material[] mats = r.sharedMaterials;
                    if (mats != null && mats.Length >= 2)
                    {
                        r.sharedMaterials = new Material[] { wallMat, roofMat };
                    }
                    else
                    {
                        r.sharedMaterial = wallMat;
                    }
                }
                else if (n.Contains("primary") || n.Contains("tertiary"))
                {
                    r.sharedMaterial = primaryRoadMat;
                }
                else if (n.Contains("residential") || n.Contains("service"))
                {
                    r.sharedMaterial = cobbleRoadMat;
                }
                else if (n.Contains("road") || n.Contains("footway") || n.Contains("path"))
                {
                    r.sharedMaterial = trailMat;
                }
                else if (n.Contains("vegetation"))
                {
                    r.sharedMaterial = vegMat;
                }
                else
                {
                    r.sharedMaterial = wallMat;
                }
            }
        }

        // 3. Calcular el Bounds combinado real de las mallas para normalizar escala y centrar el mapa en targetWorldAnchor
        bool hasBounds = false;
        Bounds combined = new Bounds(instance.transform.position, Vector3.zero);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            if (!hasBounds)
            {
                combined = r.bounds;
                hasBounds = true;
            }
            else
            {
                combined.Encapsulate(r.bounds);
            }
        }

        if (hasBounds)
        {
            float currentSpan = Mathf.Max(combined.size.x, combined.size.z);
            if (currentSpan > 1f && targetSpanMeters > 10f)
            {
                float scaleFactor = Mathf.Clamp(targetSpanMeters / currentSpan, 0.02f, 8f);
                instance.transform.localScale *= scaleFactor;

                // Recalcular bounds tras ajustar escala
                hasBounds = false;
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer r = renderers[i];
                    if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                    if (!hasBounds) { combined = r.bounds; hasBounds = true; }
                    else combined.Encapsulate(r.bounds);
                }
            }

            // Tomar la altura base de las calles (roads/buildings) para que el mapa de Blender descanse exactamente sobre el suelo
            float roadMinY = combined.min.y;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                string rn = r.gameObject.name.ToLowerInvariant();
                if (rn.Contains("road") || rn.Contains("building"))
                {
                    roadMinY = r.bounds.min.y;
                    break;
                }
            }

            Vector3 offset = new Vector3(
                targetWorldAnchor.x - combined.center.x,
                targetWorldAnchor.y - roadMinY,
                targetWorldAnchor.z - combined.center.z);
            instance.transform.position += offset;
        }
    }

    private static Material CreateMatteMaterial(Shader shader, Color color)
    {
        Material m = new Material(shader) { color = color };
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.12f);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.12f);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        return m;
    }
}
