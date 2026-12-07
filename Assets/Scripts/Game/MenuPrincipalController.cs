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
        scaler.referenceResolution = new Vector2(1920f, 1080f);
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
            titleTransform.anchoredPosition = new Vector2(0f, -48f);
            titleTransform.sizeDelta = new Vector2(1380f, 180f);
        }

        Color btnFill = new Color(0.90f, 0.82f, 0.68f, 0.96f);
        ConfigureMenuButton(canvas.transform, "Button", new Vector2(0f, -28f), new Vector2(360f, 64f), btnFill);
        ConfigureMenuButton(canvas.transform, "Multijugador", new Vector2(0f, -112f), new Vector2(360f, 64f), btnFill);
        ConfigureMenuButton(canvas.transform, "Opciones", new Vector2(0f, -196f), new Vector2(360f, 64f), btnFill);
        ConfigureMenuButton(canvas.transform, "Salida", new Vector2(0f, -280f), new Vector2(360f, 64f), btnFill);
    }

#if UNITY_EDITOR
    public void EditorApplyLayoutPreview() => AdaptMenuCanvasToFullScreen();
#endif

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
        {
            FirstBikeLevel.LaunchWithMode(twoPlayers: true, stageIndex: 0);
            SceneManager.LoadScene("Mapa_Jugable");
        }
        else
        {
            SceneManager.LoadScene("Nivel 3");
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
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(Screen.width / 1920f, Screen.height / 1080f, 1f));

        RealisticEnvironmentGenerator.DrawSolidRect(new Rect(0f, 0f, 1920f, 1080f), new Color(0f, 0f, 0f, 0.65f));
        if (currentModal == ModalType.TwoPlayersOnly)
            DrawTwoPlayersOnlyModal();
        else
            DrawAllModesModal();

        GUI.matrix = prevMatrix;
    }

    void DrawTwoPlayersOnlyModal()
    {
        var box = new Rect(960f - 390f, 540f - 270f, 780f, 540f);
        RealisticEnvironmentGenerator.DrawStyledPanel(
            box,
            "★ COMPETENCIA MULTIJUGADOR Y 2VS2 (EQUIPOS E INDIVIDUAL) ★",
            new Color(0.96f, 0.76f, 0.22f, 1f),
            new Color(0.11f, 0.08f, 0.05f, 0.97f),
            17);

        RealisticEnvironmentGenerator.DrawStyledLabel(
            new Rect(box.x + 30f, box.y + 42f, 720f, 28f),
            "DOS RIVALES / DOS EQUIPOS (2vs2) · Puntuación Individual y Acumulada en los 3 Niveles:",
            14, TextAnchor.MiddleCenter, new Color(1f, 0.90f, 0.58f));

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 40f, box.y + 82f, 700f, 64f),
            "🎉  NIVEL 1: LA GRAN FIESTA DE PUCARANI (2J / 2vs2)\nFeria y Kermés Andina, Padre Justino, Juegos Tradicionales de Puntería, Ritmo y Memoria",
            new Color(0.56f, 0.24f, 0.68f, 0.96f), 13))
        {
            AndeanAudioSystem.EnsureInstance().PlayBikeBell();
            PersistentGameManager.Instance.Set2v2TeamMode(true);
            SceneManager.LoadScene("Nivel 3");
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 40f, box.y + 160f, 700f, 64f),
            "🛠  NIVEL 2: EL DESAFÍO DE LOS HUANCAS (2J / 2vs2)\nExploración Extensa de Pucarani, Preparación de Bicicletas, Repartos y Taller de Don Braulio",
            new Color(0.76f, 0.38f, 0.12f, 0.96f), 13))
        {
            AndeanAudioSystem.EnsureInstance().PlayBikeBell();
            PersistentGameManager.Instance.Set2v2TeamMode(true);
            SceneManager.LoadScene("Nivel2_Recoleccion");
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 40f, box.y + 238f, 700f, 64f),
            "⛰  NIVEL 3: LA GRAN CARRERA DE LOS HUANCAS (2J / 2vs2)\nGran Duelo Final de Ciclismo Andino en el Circuito Real de Montaña de Blender",
            new Color(0.16f, 0.46f, 0.78f, 0.96f), 13))
        {
            AndeanAudioSystem.EnsureInstance().PlayBikeBell();
            PersistentGameManager.Instance.Set2v2TeamMode(true);
            FirstBikeLevel.LaunchWithMode(twoPlayers: true, stageIndex: 0);
            SceneManager.LoadScene("Mapa_Jugable");
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 40f, box.y + 322f, 340f, 50f),
            "▶ CONTINUAR PARTIDA GUARDADA",
            new Color(0.18f, 0.58f, 0.28f, 0.96f), 13))
        {
            PersistentGameManager.Instance.Set2v2TeamMode(true);
            ContinueSavedTournament();
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 400f, box.y + 322f, 340f, 50f),
            "↻ NUEVA PARTIDA 2VS2 (REINICIAR PTS)",
            new Color(0.55f, 0.24f, 0.18f, 0.96f), 13))
        {
            PersistentGameManager.Instance.StartNewTournament();
            PersistentGameManager.Instance.Set2v2TeamMode(true);
            SceneManager.LoadScene("Nivel 3");
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 270f, box.y + 440f, 240f, 50f),
            "CERRAR / VOLVER",
            new Color(0.45f, 0.18f, 0.16f, 0.96f), 15))
        {
            currentModal = ModalType.None;
        }
    }

    void DrawAllModesModal()
    {
        var box = new Rect(960f - 410f, 540f - 300f, 820f, 600f);
        RealisticEnvironmentGenerator.DrawStyledPanel(
            box,
            "★ INICIO · LA GRAN CARRERA DE PUCARANI ★",
            new Color(0.96f, 0.76f, 0.22f, 1f),
            new Color(0.11f, 0.08f, 0.05f, 0.97f),
            18);

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 40f, box.y + 48f, 360f, 50f),
            $"▶ CONTINUAR PARTIDA (NIVEL {PersistentGameManager.Instance.tournamentData.lastPlayedLevel})",
            new Color(0.18f, 0.58f, 0.28f, 0.96f), 13))
        {
            ContinueSavedTournament();
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 420f, box.y + 48f, 360f, 50f),
            "↻ NUEVA GRAN CARRERA (DESDE CERO)",
            new Color(0.62f, 0.28f, 0.16f, 0.96f), 13))
        {
            PersistentGameManager.Instance.StartNewTournament();
            PersistentGameManager.Instance.Set2v2TeamMode(false);
            SceneManager.LoadScene("Nivel 3");
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 40f, box.y + 116f, 740f, 56f),
            "🎉  NIVEL 1: LA GRAN FIESTA DE PUCARANI  ·  MODO INDIVIDUAL (1J)",
            new Color(0.56f, 0.24f, 0.68f, 0.96f), 14))
        {
            AndeanAudioSystem.EnsureInstance().PlayBikeBell();
            PersistentGameManager.Instance.Set2v2TeamMode(false);
            SceneManager.LoadScene("Nivel 3");
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 40f, box.y + 184f, 740f, 56f),
            "🎉🎉  NIVEL 1: LA GRAN FIESTA DE PUCARANI  ·  2 JUGADORES (2 Cámaras)",
            new Color(0.16f, 0.44f, 0.76f, 0.96f), 14))
        {
            AndeanAudioSystem.EnsureInstance().PlayBikeBell();
            PersistentGameManager.Instance.Set2v2TeamMode(true);
            SceneManager.LoadScene("Nivel 3");
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 40f, box.y + 252f, 740f, 56f),
            "🛠  NIVEL 2: EL DESAFÍO DE LOS HUANCAS  ·  Exploración, Reparto y Taller",
            new Color(0.76f, 0.38f, 0.12f, 0.96f), 14))
        {
            AndeanAudioSystem.EnsureInstance().PlayBikeBell();
            SceneManager.LoadScene("Nivel2_Recoleccion");
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 40f, box.y + 320f, 740f, 56f),
            "⛰  NIVEL 3: LA GRAN CARRERA DE LOS HUANCAS  ·  Circuito de Montaña Blender",
            new Color(0.16f, 0.54f, 0.26f, 0.96f), 14))
        {
            AndeanAudioSystem.EnsureInstance().PlayBikeBell();
            FirstBikeLevel.LaunchWithMode(twoPlayers: true, stageIndex: 0);
            SceneManager.LoadScene("Mapa_Jugable");
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 40f, box.y + 392f, 740f, 48f),
            "🏆 VER TABLA DE CLASIFICACIÓN GENERAL Y CEREMONIA",
            new Color(0.76f, 0.54f, 0.12f, 0.96f), 14))
        {
            currentModal = ModalType.None;
            PersistentGameManager.Instance.showLeaderboardOverlay = true;
        }

        if (RealisticEnvironmentGenerator.DrawStyledButton(
            new Rect(box.x + 290f, box.y + 490f, 240f, 50f),
            "CERRAR / VOLVER",
            new Color(0.45f, 0.18f, 0.16f, 0.96f), 15))
        {
            currentModal = ModalType.None;
        }
    }
}
