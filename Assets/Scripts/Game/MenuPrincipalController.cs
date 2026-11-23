using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MenuPrincipalController : MonoBehaviour
{
    enum ModalType
    {
        None,
        AllModes,       // Abierto desde INICIO
        TwoPlayersOnly  // Abierto desde 2vs2 (solo muestra opciones de 2 jugadores)
    }

    ModalType currentModal = ModalType.None;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void RegisterSceneHook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "Menu" && FindAnyObjectByType<MenuPrincipalController>() == null)
            new GameObject("Control del menú principal").AddComponent<MenuPrincipalController>();
    }

    void Awake()
    {
        AdaptMenuCanvasToFullScreen();
    }

    void Start()
    {
        AudioListener.volume = PlayerPrefs.GetFloat("volumen_juego", 0.8f);
        AndeanAudioSystem.EnsureInstance().StopBikeLoopSounds();
        var _ = PersistentGameManager.Instance;
        AdaptMenuCanvasToFullScreen();
    }

    void AdaptMenuCanvasToFullScreen()
    {
        var canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) return;

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvas.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        var bgTransform = canvas.transform.Find("Image") as RectTransform;
        if (bgTransform != null)
        {
            bgTransform.SetAsFirstSibling();
            bgTransform.anchorMin = Vector2.zero;
            bgTransform.anchorMax = Vector2.one;
            bgTransform.pivot = new Vector2(0.5f, 0.5f);
            bgTransform.anchoredPosition = Vector2.zero;
            bgTransform.sizeDelta = Vector2.zero;
            bgTransform.offsetMin = Vector2.zero;
            bgTransform.offsetMax = Vector2.zero;

            var bgImg = bgTransform.GetComponent<Image>();
            if (bgImg != null)
                bgImg.preserveAspect = false;
        }

        var titleTransform = canvas.transform.Find("Text (TMP)") as RectTransform;
        if (titleTransform != null)
        {
            titleTransform.anchorMin = new Vector2(0.5f, 1f);
            titleTransform.anchorMax = new Vector2(0.5f, 1f);
            titleTransform.pivot = new Vector2(0.5f, 1f);
            titleTransform.anchoredPosition = new Vector2(0f, -34f);
            titleTransform.sizeDelta = new Vector2(980f, 145f);
        }

        Color btnFill = new Color(0.90f, 0.82f, 0.68f, 0.96f);
        ConfigureMenuButton(canvas.transform, "Button", new Vector2(0f, -20f), new Vector2(290f, 52f), btnFill);
        ConfigureMenuButton(canvas.transform, "Multijugador", new Vector2(0f, -86f), new Vector2(290f, 52f), btnFill);
        ConfigureMenuButton(canvas.transform, "Opciones", new Vector2(0f, -152f), new Vector2(290f, 52f), btnFill);
        ConfigureMenuButton(canvas.transform, "Salida", new Vector2(0f, -218f), new Vector2(290f, 52f), btnFill);
    }

    static void ConfigureMenuButton(Transform canvasRoot, string childName, Vector2 anchoredPos, Vector2 size, Color bgColor)
    {
        var rt = canvasRoot.Find(childName) as RectTransform;
        if (rt == null) return;

        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = size;

        var img = rt.GetComponent<Image>();
        if (img != null)
            img.color = bgColor;

        var btn = rt.GetComponent<Button>();
        if (btn != null)
        {
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.95f, 0.75f, 1f);
            colors.pressedColor = new Color(0.85f, 0.75f, 0.55f, 1f);
            colors.selectedColor = Color.white;
            btn.colors = colors;
        }
    }

    public void Play()
    {
        Time.timeScale = 1f;
        AndeanAudioSystem.EnsureInstance().PlayBikeBell();
        currentModal = ModalType.AllModes;
    }

    public void OpenOptions()
    {
        AndeanAudioSystem.EnsureInstance().PlayCoinSound();
        SceneManager.LoadScene("Opciones");
    }

    public void OpenMultiplayer()
    {
        Time.timeScale = 1f;
        AndeanAudioSystem.EnsureInstance().PlayBikeBell();
        currentModal = ModalType.TwoPlayersOnly;
    }

    public void ContinueSavedTournament()
    {
        Time.timeScale = 1f;
        AndeanAudioSystem.EnsureInstance().PlayBikeBell();
        int lastLvl = PersistentGameManager.Instance.tournamentData.lastPlayedLevel;
        if (lastLvl == 2)
            SceneManager.LoadScene("Nivel2_Recoleccion");
        else if (lastLvl == 3)
            SceneManager.LoadScene("Nivel 3");
        else
        {
            FirstBikeLevel.LaunchWithMode(twoPlayers: true, stageIndex: 0);
            SceneManager.LoadScene("Mapa_Jugable");
        }
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void OnGUI()
    {
        if (PersistentGameManager.Instance.showLeaderboardOverlay || PersistentGameManager.Instance.showGrandFinaleCeremony)
            return;

        // El menú desplegable solo debe aparecer cuando el usuario presiona "INICIO" o "2vs2"
        if (currentModal == ModalType.None)
            return;

        Matrix4x4 prevMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1280f, Screen.height / 720f, 1f));

        RealisticEnvironmentGenerator.DrawSolidRect(new Rect(0f, 0f, 1280f, 720f), new Color(0f, 0f, 0f, 0.65f));
        if (currentModal == ModalType.TwoPlayersOnly)
            DrawTwoPlayersOnlyModal();
        else
            DrawAllModesModal();

        GUI.matrix = prevMatrix;
    }

    void DrawTwoPlayersOnlyModal()
    {
        var box = new Rect(640f - 350f, 360f - 235f, 700f, 470f);
        RealisticEnvironmentGenerator.DrawStyledPanel(
            box,
            "★ COMPETENCIA MULTIJUGADOR Y 2VS2 (EQUIPOS E INDIVIDUAL) ★",
            new Color(0.96f, 0.76f, 0.22f, 1f),
            new Color(0.11f, 0.08f, 0.05f, 0.97f),
            17);

        RealisticEnvironmentGenerator.DrawStyledLabel(
            new Rect(box.x + 30f, box.y + 42f, 640f, 28f),
            "DOS RIVALES / DOS EQUIPOS (2vs2) · Puntuación Individual y Acumulada en los 3 Niveles:",
            14, TextAnchor.MiddleCenter, new Color(1f, 0.90f, 0.58f));

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 40f, box.y + 82f, 620f, 60f),
            "⛰  NIVEL 1: EL DESAFÍO DEL CALVARIO (2J / 2vs2)\nMapa Real de Blender + Orientación, Equilibrio, Resistencia, Viento y El Paso de los Dos Rivales",
            new Color(0.16f, 0.46f, 0.78f, 0.96f), 13))
        {
            AndeanAudioSystem.EnsureInstance().PlayBikeBell();
            PersistentGameManager.Instance.Set2v2TeamMode(true);
            FirstBikeLevel.LaunchWithMode(twoPlayers: true, stageIndex: 0);
            SceneManager.LoadScene("Mapa_Jugable");
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 40f, box.y + 154f, 620f, 60f),
            "★  NIVEL 2: EL REPARTO Y LA GRAN RECOLECCIÓN (2J / 2vs2)\nExploración Extensa de Pucarani, Productos Tradicionales, Inventarios, Taller y Feria",
            new Color(0.76f, 0.38f, 0.12f, 0.96f), 13))
        {
            AndeanAudioSystem.EnsureInstance().PlayBikeBell();
            PersistentGameManager.Instance.Set2v2TeamMode(true);
            SceneManager.LoadScene("Nivel2_Recoleccion");
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 40f, box.y + 226f, 620f, 60f),
            "🎉  NIVEL 3: LA GRAN FIESTA DE PUCARANI (2J / 2vs2 · 4 Participantes)\nSapo de la Suerte, ¡Que Viva la Fiesta!, Aros, Eco de los Andes, Comparsa y Padre Justino",
            new Color(0.56f, 0.24f, 0.68f, 0.96f), 13))
        {
            AndeanAudioSystem.EnsureInstance().PlayBikeBell();
            PersistentGameManager.Instance.Set2v2TeamMode(true);
            SceneManager.LoadScene("Nivel 3");
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 40f, box.y + 302f, 300f, 46f),
            "▶ CONTINUAR PARTIDA GUARDADA",
            new Color(0.18f, 0.58f, 0.28f, 0.96f), 13))
        {
            PersistentGameManager.Instance.Set2v2TeamMode(true);
            ContinueSavedTournament();
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 360f, box.y + 302f, 300f, 46f),
            "↻ NUEVA PARTIDA 2VS2 (REINICIAR PTS)",
            new Color(0.55f, 0.24f, 0.18f, 0.96f), 13))
        {
            PersistentGameManager.Instance.StartNewTournament();
            PersistentGameManager.Instance.Set2v2TeamMode(true);
            FirstBikeLevel.LaunchWithMode(twoPlayers: true, stageIndex: 0);
            SceneManager.LoadScene("Mapa_Jugable");
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 230f, box.y + 400f, 240f, 46f),
            "CERRAR / VOLVER",
            new Color(0.45f, 0.18f, 0.16f, 0.96f), 15))
        {
            currentModal = ModalType.None;
        }
    }

    void DrawAllModesModal()
    {
        var box = new Rect(640f - 350f, 360f - 250f, 700f, 500f);
        RealisticEnvironmentGenerator.DrawStyledPanel(
            box,
            "★ INICIO · LA GRAN CARRERA DE PUCARANI ★",
            new Color(0.96f, 0.76f, 0.22f, 1f),
            new Color(0.11f, 0.08f, 0.05f, 0.97f),
            18);

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 40f, box.y + 48f, 300f, 46f),
            $"▶ CONTINUAR PARTIDA (NIVEL {PersistentGameManager.Instance.tournamentData.lastPlayedLevel})",
            new Color(0.18f, 0.58f, 0.28f, 0.96f), 13))
        {
            ContinueSavedTournament();
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 360f, box.y + 48f, 300f, 46f),
            "↻ NUEVA GRAN CARRERA (DESDE CERO)",
            new Color(0.62f, 0.28f, 0.16f, 0.96f), 13))
        {
            PersistentGameManager.Instance.StartNewTournament();
            PersistentGameManager.Instance.Set2v2TeamMode(false);
            FirstBikeLevel.LaunchWithMode(twoPlayers: true, stageIndex: 0);
            SceneManager.LoadScene("Mapa_Jugable");
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 40f, box.y + 110f, 620f, 52f),
            "⛰  NIVEL 1: EL DESAFÍO DEL CALVARIO  ·  MODO INDIVIDUAL (1J)",
            new Color(0.16f, 0.54f, 0.26f, 0.96f), 14))
        {
            AndeanAudioSystem.EnsureInstance().PlayBikeBell();
            PersistentGameManager.Instance.Set2v2TeamMode(false);
            FirstBikeLevel.LaunchWithMode(twoPlayers: false, stageIndex: 0);
            SceneManager.LoadScene("Mapa_Jugable");
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 40f, box.y + 172f, 620f, 52f),
            "⛰⛰  NIVEL 1: EL DESAFÍO DEL CALVARIO  ·  2 JUGADORES (Pantalla Partida)",
            new Color(0.16f, 0.44f, 0.76f, 0.96f), 14))
        {
            AndeanAudioSystem.EnsureInstance().PlayBikeBell();
            PersistentGameManager.Instance.Set2v2TeamMode(false);
            FirstBikeLevel.LaunchWithMode(twoPlayers: true, stageIndex: 0);
            SceneManager.LoadScene("Mapa_Jugable");
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 40f, box.y + 234f, 620f, 52f),
            "★  NIVEL 2: EL REPARTO Y LA GRAN RECOLECCIÓN  ·  Exploración de Pucarani",
            new Color(0.76f, 0.38f, 0.12f, 0.96f), 14))
        {
            AndeanAudioSystem.EnsureInstance().PlayBikeBell();
            SceneManager.LoadScene("Nivel2_Recoleccion");
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 40f, box.y + 296f, 620f, 52f),
            "🎉  NIVEL 3: LA GRAN FIESTA DE PUCARANI  ·  Festival de Habilidades y Clausura",
            new Color(0.56f, 0.24f, 0.68f, 0.96f), 14))
        {
            AndeanAudioSystem.EnsureInstance().PlayBikeBell();
            SceneManager.LoadScene("Nivel 3");
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 40f, box.y + 360f, 620f, 44f),
            "🏆 VER TABLA DE CLASIFICACIÓN GENERAL Y CEREMONIA",
            new Color(0.76f, 0.54f, 0.12f, 0.96f), 14))
        {
            currentModal = ModalType.None;
            PersistentGameManager.Instance.showLeaderboardOverlay = true;
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 230f, box.y + 426f, 240f, 46f),
            "CERRAR / VOLVER",
            new Color(0.45f, 0.18f, 0.16f, 0.96f), 15))
        {
            currentModal = ModalType.None;
        }
    }
}
