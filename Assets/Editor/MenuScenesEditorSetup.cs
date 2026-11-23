#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
static class MenuScenesEditorSetup
{
    const string MenuPath = "Assets/Scenes/Menu.unity";
    const string OptionsPath = "Assets/Scenes/Opciones.unity";
    const string MapPath = "Assets/Scenes/Mapa_Jugable.unity";
    const string Level2Path = "Assets/Scenes/Nivel2_Recoleccion.unity";
    const string BackgroundPath = "Assets/Art/Backgrounds/Duelo ciclista al atardecer andino (1).png";

    static MenuScenesEditorSetup() { EditorApplication.delayCall += EnsureScenesAndButtons; }

    static void EnsureScenesAndButtons()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        RecoverAbandonedOptionsScene();
        try
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(OptionsPath) == null) CreateOptionsScene();
            WireMenuButtons();
            ConfigureBuildScenes();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
        catch (System.Exception exception) { Debug.LogError("No se pudo preparar las escenas del menú: " + exception); }
    }

    static void RecoverAbandonedOptionsScene()
    {
        var scenes = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).Where(scene => scene.isLoaded).ToArray();
        var abandoned = scenes.FirstOrDefault(scene => string.IsNullOrEmpty(scene.path) &&
            (scene.name.StartsWith("Untitled") || scene.name.Length == 0));
        if (!abandoned.IsValid()) return;
        var roots = abandoned.GetRootGameObjects();
        bool generatedByOptions = roots.Length == 0 || roots.Any(root => root.name == "Canvas - Opciones" || root.name == "Control de opciones");
        if (abandoned.isDirty && !generatedByOptions) return;
        var previous = scenes.FirstOrDefault(scene => scene.path == MapPath);
        if (!previous.IsValid()) previous = scenes.FirstOrDefault(scene => scene.path == MenuPath);
        if (!previous.IsValid()) previous = scenes.FirstOrDefault(scene => !string.IsNullOrEmpty(scene.path));
        if (previous.IsValid()) SceneManager.SetActiveScene(previous);
        EditorSceneManager.CloseScene(abandoned, true);
    }
    static void CreateOptionsScene()
    {
        var options = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        var previous = SceneManager.GetActiveScene();
        SceneManager.SetActiveScene(options);

        var canvasObject = new GameObject("Canvas - Opciones", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.layer = LayerMask.NameToLayer("UI");
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var background = new GameObject("Fondo - menú principal", typeof(RectTransform), typeof(RawImage));
        background.layer = LayerMask.NameToLayer("UI");
        background.transform.SetParent(canvasObject.transform, false);
        var bgRect = background.GetComponent<RectTransform>();
        bgRect.anchorMin = Vector2.zero; bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero; bgRect.offsetMax = Vector2.zero;
        var raw = background.GetComponent<RawImage>();
        raw.texture = AssetDatabase.LoadAssetAtPath<Texture2D>(BackgroundPath);
        raw.color = raw.texture == null ? new Color(0.18f, 0.13f, 0.1f) : Color.white;
        raw.raycastTarget = false;

        var shade = UiImage("Sombra cálida", canvasObject.transform, new Color(0.08f, 0.07f, 0.06f, 0.62f), Vector2.zero, new Vector2(1920, 1080));
        shade.GetComponent<Image>().raycastTarget = false;
        var panel = UiImage("Panel de opciones", canvasObject.transform, new Color(0.12f, 0.1f, 0.08f, 0.94f), new Vector2(0, 10), new Vector2(790, 760));

        UiText("Título", panel.transform, "OPCIONES", 44, FontStyle.Bold, new Color(1f, 0.78f, 0.28f), new Vector2(0, 286), new Vector2(650, 72), TextAnchor.MiddleCenter);
        UiText("Subtítulo", panel.transform, "LA BICICLETA DE LOS HUANCA", 19, FontStyle.Normal, Color.white, new Vector2(0, 238), new Vector2(650, 38), TextAnchor.MiddleCenter);
        UiText("Sonido", panel.transform, "SONIDO", 23, FontStyle.Bold, Color.white, new Vector2(-265, 156), new Vector2(150, 34), TextAnchor.MiddleLeft);
        UiText("Etiqueta de volumen", panel.transform, "Volumen general", 18, FontStyle.Normal, new Color(0.91f, 0.88f, 0.82f), new Vector2(-205, 105), new Vector2(250, 34), TextAnchor.MiddleLeft);
        var slider = CreateVolumeSlider(panel.transform, new Vector2(120, 105));
        var volumeText = UiText("Porcentaje de volumen", panel.transform, "80 %", 18, FontStyle.Bold, new Color(1f, 0.78f, 0.28f), new Vector2(315, 105), new Vector2(90, 34), TextAnchor.MiddleRight);
        UiText("Controles", panel.transform, "CONTROLES · NIVEL 1", 23, FontStyle.Bold, Color.white, new Vector2(-220, 18), new Vector2(430, 36), TextAnchor.MiddleLeft);
        UiText("Ayuda de controles", panel.transform, "A / D  o  ← / →       Esquivar obstáculos\nW / S  o  ↑ / ↓       Acelerar y frenar\nESC                          Pausa durante la carrera", 19, FontStyle.Normal, new Color(0.91f, 0.88f, 0.82f), new Vector2(0, -60), new Vector2(610, 128), TextAnchor.MiddleLeft);
        UiText("Consejo", panel.transform, "Consejo: guarda velocidad antes de las curvas y vigila las piedras de Silverio.", 16, FontStyle.Italic, new Color(1f, 0.82f, 0.5f), new Vector2(0, -160), new Vector2(650, 42), TextAnchor.MiddleCenter);
        var back = CreateButton("Volver al menú", panel.transform, "VOLVER", new Vector2(-150, -270));
        var play = CreateButton("Ir al nivel", panel.transform, "¡A PEDALEAR!", new Vector2(150, -270));

        var controlObject = new GameObject("Control de opciones");
        var controller = controlObject.AddComponent<OptionsSceneController>();
        controller.volumeSlider = slider; controller.volumeValue = volumeText;
        controller.backButton = back; controller.playButton = play;

        DuplicateMenuEventSystem(options);
        EditorSceneManager.MarkSceneDirty(options);
        EditorSceneManager.SaveScene(options, OptionsPath);
        if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
        EditorSceneManager.CloseScene(options, true);
        Debug.Log("Creada la escena Opciones con control de volumen, controles y navegación.");
    }

    static void DuplicateMenuEventSystem(Scene options)
    {
        var menu = SceneManager.GetSceneByPath(MenuPath);
        bool opened = false;
        if (!menu.IsValid() || !menu.isLoaded) { menu = EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Additive); opened = true; }
        var source = menu.GetRootGameObjects().FirstOrDefault(obj => obj.GetComponent<EventSystem>() != null);
        if (source != null)
        {
            var copy = Object.Instantiate(source);
            copy.name = "EventSystem";
            SceneManager.MoveGameObjectToScene(copy, options);
        }
        if (opened) EditorSceneManager.CloseScene(menu, true);
    }

    static void WireMenuButtons()
    {
        var menu = SceneManager.GetSceneByPath(MenuPath);
        bool opened = false;
        if (!menu.IsValid() || !menu.isLoaded) { menu = EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Additive); opened = true; }
        var controllerObject = menu.GetRootGameObjects().FirstOrDefault(obj => obj.name == "Control del menú principal");
        if (controllerObject == null)
        {
            controllerObject = new GameObject("Control del menú principal");
            SceneManager.MoveGameObjectToScene(controllerObject, menu);
        }
        var controller = controllerObject.GetComponent<MenuPrincipalController>();
        if (controller == null) controller = controllerObject.AddComponent<MenuPrincipalController>();
        var buttons = menu.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Button>(true)).ToArray();
        Wire(buttons.FirstOrDefault(button => button.name == "Button"), controller.Play);
        Wire(buttons.FirstOrDefault(button => button.name == "Opciones"), controller.OpenOptions);
        Wire(buttons.FirstOrDefault(button => button.name == "Multijugador"), controller.OpenMultiplayer);
        Wire(buttons.FirstOrDefault(button => button.name == "Salida"), controller.Quit);
        EditorSceneManager.MarkSceneDirty(menu);
        EditorSceneManager.SaveScene(menu);
        if (opened) EditorSceneManager.CloseScene(menu, true);
        Debug.Log("Conectados INICIO → Mapa_Jugable, OPCIONES → Opciones, 2vs2 → Nivel2_Recoleccion y SALIDA.");
    }

    static void Wire(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null) { Debug.LogWarning("No se encontró uno de los botones del menú."); return; }
        while (button.onClick.GetPersistentEventCount() > 0)
            UnityEventTools.RemovePersistentListener(button.onClick, button.onClick.GetPersistentEventCount() - 1);
        UnityEventTools.AddPersistentListener(button.onClick, action);
        EditorUtility.SetDirty(button);
    }

    static void ConfigureBuildScenes()
    {
        var paths = new[] { MenuPath, OptionsPath, MapPath, Level2Path, "Assets/Scenes/Nivel 3.unity" };
        EditorBuildSettings.scenes = paths
            .Where(path => AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
            .Select(path => new EditorBuildSettingsScene(path, true)).ToArray();
    }

    static GameObject UiImage(string name, Transform parent, Color color, Vector2 position, Vector2 size)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        obj.layer = LayerMask.NameToLayer("UI"); obj.transform.SetParent(parent, false);
        var rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f); rect.anchoredPosition = position; rect.sizeDelta = size;
        obj.GetComponent<Image>().color = color;
        return obj;
    }

    static Text UiText(string name, Transform parent, string content, int size, FontStyle style, Color color, Vector2 position, Vector2 dimensions, TextAnchor alignment)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        obj.layer = LayerMask.NameToLayer("UI"); obj.transform.SetParent(parent, false);
        var rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f); rect.anchoredPosition = position; rect.sizeDelta = dimensions;
        var text = obj.GetComponent<Text>();
        text.text = content; text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size; text.fontStyle = style; text.color = color; text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow; text.raycastTarget = false;
        return text;
    }

    static Button CreateButton(string name, Transform parent, string label, Vector2 position)
    {
        var obj = UiImage(name, parent, new Color(0.62f, 0.29f, 0.1f), position, new Vector2(270, 64));
        var button = obj.AddComponent<Button>(); button.targetGraphic = obj.GetComponent<Image>();
        var colors = button.colors; colors.normalColor = new Color(0.72f, 0.36f, 0.13f);
        colors.highlightedColor = new Color(0.9f, 0.56f, 0.2f); colors.pressedColor = new Color(0.45f, 0.22f, 0.1f); button.colors = colors;
        UiText("Texto", obj.transform, label, 20, FontStyle.Bold, Color.white, Vector2.zero, new Vector2(250, 54), TextAnchor.MiddleCenter);
        return button;
    }

    static Slider CreateVolumeSlider(Transform parent, Vector2 position)
    {
        var root = new GameObject("Control deslizante de volumen", typeof(RectTransform), typeof(Slider));
        root.layer = LayerMask.NameToLayer("UI"); root.transform.SetParent(parent, false);
        var rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f); rootRect.anchoredPosition = position; rootRect.sizeDelta = new Vector2(320, 34);
        var track = UiImage("Barra", root.transform, new Color(0.35f, 0.31f, 0.25f), Vector2.zero, new Vector2(320, 12));
        var fill = UiImage("Relleno", root.transform, new Color(1f, 0.67f, 0.16f), Vector2.zero, new Vector2(320, 12));
        var fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = new Vector2(0, 0.25f); fillRect.anchorMax = new Vector2(1, 0.75f); fillRect.offsetMin = Vector2.zero; fillRect.offsetMax = Vector2.zero;
        var handle = UiImage("Pomo", root.transform, Color.white, Vector2.zero, new Vector2(24, 28));
        var handleRect = handle.GetComponent<RectTransform>();
        handleRect.anchorMin = new Vector2(0, 0); handleRect.anchorMax = new Vector2(0, 1); handleRect.pivot = new Vector2(0.5f, 0.5f);
        var slider = root.GetComponent<Slider>();
        slider.minValue = 0; slider.maxValue = 1; slider.wholeNumbers = false;
        slider.direction = Slider.Direction.LeftToRight; slider.targetGraphic = handle.GetComponent<Image>();
        slider.fillRect = fillRect; slider.handleRect = handleRect;
        track.GetComponent<Image>().raycastTarget = true;
        return slider;
    }
}
#endif




