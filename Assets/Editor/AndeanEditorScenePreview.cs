#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Mantiene visible automáticamente en el modo Editor (Scene View / Edit Mode) el contenido 3D y UI
/// de todas las escenas del proyecto, enfocando la cámara del Scene View correctamente (2D hacia +Z
/// para Menú/Opciones y 3D para los tres niveles) y limpiando todo objeto temporal antes de guardar
/// o iniciar Play Mode.
/// </summary>
[InitializeOnLoad]
public static class AndeanEditorScenePreview
{
    const string SessionInitKey = "AndeanEditorScenePreview_InitDone";

    static readonly List<GameObject> spawnedPreviewRoots = new List<GameObject>();
    static readonly string[] KnownPreviewRootNames =
    {
        "Mundo_Nivel1_Gran_Fiesta_Pucarani",
        "Mundo_Nivel3_Gran_Fiesta",
        "Mundo_Nivel3_El_Calvario",
        "Camara_Jugador2_Fiesta",
        "Camara_Jugador2_Calvario",
        "Global Post-Processing Volume"
    };

    static Camera savedMainCam;
    static Rect savedMainCamRect;
    static bool hasSavedMainCamRect;

    static bool refreshPending;
    static bool pendingForceFrame;
    static string lastFramedScenePath = string.Empty;

    static AndeanEditorScenePreview()
    {
        EditorSceneManager.sceneOpened += OnSceneOpened;
        EditorSceneManager.sceneSaving += OnSceneSaving;
        EditorSceneManager.sceneSaved += OnSceneSaved;
        EditorSceneManager.sceneClosing += OnSceneClosing;
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;

        ScheduleRefresh(forceFrame: false);
    }

    static bool ShouldSkipPreview()
    {
        return Application.isBatchMode
            || EditorApplication.isPlayingOrWillChangePlaymode
            || BuildPipeline.isBuildingPlayer;
    }

    static void OnSceneOpened(Scene scene, OpenSceneMode mode)
    {
        ScheduleRefresh(forceFrame: true);
    }

    static void OnSceneSaving(Scene scene, string path)
    {
        ClearPreview();
    }

    static void OnSceneSaved(Scene scene)
    {
        ScheduleRefresh(forceFrame: false);
    }

    static void OnSceneClosing(Scene scene, bool removingScene)
    {
        ClearPreview();
    }

    static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode)
        {
            ClearPreview();
        }
        else if (state == PlayModeStateChange.EnteredEditMode)
        {
            ScheduleRefresh(forceFrame: false);
        }
    }

    [MenuItem("Juego/Refrescar Vista Previa en Editor")]
    public static void MenuRefreshPreview()
    {
        RefreshActiveScenePreview(forceFrame: true);
    }

    [MenuItem("Juego/Enfocar Escena Actual en Scene View")]
    public static void MenuFrameActiveScene()
    {
        FrameActiveSceneInSceneView();
    }

    static void ScheduleRefresh(bool forceFrame)
    {
        if (ShouldSkipPreview()) return;
        pendingForceFrame |= forceFrame;
        if (refreshPending) return;
        refreshPending = true;
        EditorApplication.delayCall += RunScheduledRefresh;
    }

    static void RunScheduledRefresh()
    {
        EditorApplication.delayCall -= RunScheduledRefresh;
        refreshPending = false;
        bool force = pendingForceFrame;
        pendingForceFrame = false;
        if (ShouldSkipPreview()) return;
        RefreshActiveScenePreview(force);
    }

    public static void ClearPreview()
    {
        for (int i = spawnedPreviewRoots.Count - 1; i >= 0; i--)
        {
            var go = spawnedPreviewRoots[i];
            if (go != null)
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }
        spawnedPreviewRoots.Clear();

        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.IsValid() && activeScene.isLoaded)
        {
            foreach (var go in activeScene.GetRootGameObjects())
            {
                if (go == null) continue;
                bool hasDontSave = (go.hideFlags & HideFlags.DontSaveInEditor) != 0;
                if (!hasDontSave) continue;

                string n = go.name;
                bool matches = n.StartsWith("Preview_", StringComparison.Ordinal);
                if (!matches)
                {
                    for (int i = 0; i < KnownPreviewRootNames.Length; i++)
                    {
                        if (string.Equals(n, KnownPreviewRootNames[i], StringComparison.Ordinal))
                        {
                            matches = true;
                            break;
                        }
                    }
                }
                if (matches)
                {
                    UnityEngine.Object.DestroyImmediate(go);
                }
            }
        }

        if (hasSavedMainCamRect && savedMainCam != null)
        {
            savedMainCam.rect = savedMainCamRect;
        }
        savedMainCam = null;
        hasSavedMainCamRect = false;
    }

    static void MarkPreviewDontSave(GameObject root)
    {
        if (root == null) return;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t == null) continue;
            t.gameObject.hideFlags |= HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild;
        }
    }

    public static void RefreshActiveScenePreview(bool forceFrame)
    {
        if (ShouldSkipPreview()) return;

        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || !activeScene.isLoaded) return;

        Tools.visibleLayers = ~0;
        SceneVisibilityManager.instance.ShowAll();

        ClearPreview();

        bool firstInit = !SessionState.GetBool(SessionInitKey, false);
        bool shouldFrame = forceFrame || firstInit || !string.Equals(lastFramedScenePath, activeScene.path, StringComparison.Ordinal);

        string lower = (activeScene.name ?? string.Empty).ToLowerInvariant();
        if (lower == "menu")
        {
            var menuCtrl = UnityEngine.Object.FindAnyObjectByType<MenuPrincipalController>();
            if (menuCtrl != null) menuCtrl.EditorApplyLayoutPreview();
            Canvas.ForceUpdateCanvases();
        }
        else if (lower == "opciones")
        {
            OptionsSceneController.EditorApplyLayoutPreview();
            Canvas.ForceUpdateCanvases();

            if (UnityEngine.Object.FindAnyObjectByType<Camera>() == null)
            {
                var camGo = new GameObject("Preview_Cam_Opciones");
                var cam = camGo.AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.12f, 0.10f, 0.08f, 1f);
                MarkPreviewDontSave(camGo);
                spawnedPreviewRoots.Add(camGo);
            }
        }
        else if (lower == "nivel 3" || lower == "nivel3" || lower == "samplescene")
        {
            var before = CaptureRootSet(activeScene);
            SnapshotMainCameraRect();

            var ctrl = UnityEngine.Object.FindAnyObjectByType<GranFiestaPucaraniLevel>();
            if (ctrl == null)
            {
                var ctrlGo = new GameObject("Preview_Fiesta_Ctrl");
                ctrl = ctrlGo.AddComponent<GranFiestaPucaraniLevel>();
                MarkPreviewDontSave(ctrlGo);
                spawnedPreviewRoots.Add(ctrlGo);
            }

            ctrl.EditorPreviewBuild();
            TrackNewPreviewRoots(activeScene, before);
            PoseAllSceneAnimators();
        }
        else if (lower == "mapa_jugable")
        {
            var before = CaptureRootSet(activeScene);
            SnapshotMainCameraRect();

            var ctrl = UnityEngine.Object.FindAnyObjectByType<ThirdCalvarioLevel>();
            if (ctrl == null)
            {
                var ctrlGo = new GameObject("Preview_Calvario_Ctrl");
                ctrl = ctrlGo.AddComponent<ThirdCalvarioLevel>();
                MarkPreviewDontSave(ctrlGo);
                spawnedPreviewRoots.Add(ctrlGo);
            }

            ctrl.EditorPreviewBuild();
            TrackNewPreviewRoots(activeScene, before);
            PoseAllSceneAnimators();
            for (int i = 0; i < ctrl.EditorCyclistCount; i++)
            {
                var (bike, rider) = ctrl.EditorGetCyclist(i);
                AnchorRiderToBike(bike, rider);
            }
        }
        else if (lower == "nivel2_recoleccion")
        {
            PoseAllSceneAnimators();
        }

        if (shouldFrame)
        {
            if (FrameScene(activeScene))
            {
                SessionState.SetBool(SessionInitKey, true);
                lastFramedScenePath = activeScene.path;
            }
        }

        SceneView.RepaintAll();
        EditorApplication.RepaintHierarchyWindow();
    }

    public static void FrameActiveSceneInSceneView()
    {
        if (ShouldSkipPreview()) return;

        Tools.visibleLayers = ~0;
        SceneVisibilityManager.instance.ShowAll();

        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() || !activeScene.isLoaded) return;

        if (FrameScene(activeScene))
        {
            SessionState.SetBool(SessionInitKey, true);
            lastFramedScenePath = activeScene.path;
        }
        SceneView.RepaintAll();
    }

    static bool FrameScene(Scene scene)
    {
        var views = CollectSceneViews();
        if (views.Count == 0) return false;

        string lower = (scene.name ?? string.Empty).ToLowerInvariant();
        if (lower == "menu" || lower == "opciones")
        {
            GetCanvasFraming(out Vector3 center, out float size);
            for (int i = 0; i < views.Count; i++)
            {
                var sv = views[i];
                sv.in2DMode = true;
                sv.LookAtDirect(center, Quaternion.identity, size);
            }
            return true;
        }

        Vector3 pivot = new Vector3(0f, 4f, 6f);
        Quaternion rot = Quaternion.Euler(26f, 0f, 0f);
        float camSize = 62f;

        if (lower == "mapa_jugable")
        {
            pivot = new Vector3(0f, 5f, -95f);
            rot = Quaternion.Euler(22f, 10f, 0f);
            camSize = 46f;
        }
        else if (lower == "nivel2_recoleccion")
        {
            pivot = new Vector3(0f, 3f, -12f);
            rot = Quaternion.Euler(24f, 0f, 0f);
            camSize = 48f;
        }

        for (int i = 0; i < views.Count; i++)
        {
            var sv = views[i];
            sv.in2DMode = false;
            sv.LookAtDirect(pivot, rot, camSize);
        }
        return true;
    }

    static List<SceneView> CollectSceneViews()
    {
        var list = new List<SceneView>();
        if (SceneView.lastActiveSceneView != null)
        {
            list.Add(SceneView.lastActiveSceneView);
        }
        foreach (var obj in SceneView.sceneViews)
        {
            if (obj is SceneView sv && sv != null && !list.Contains(sv))
            {
                list.Add(sv);
            }
        }
        return list;
    }

    static void GetCanvasFraming(out Vector3 center, out float size)
    {
        var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        if (canvas != null && canvas.transform is RectTransform canvasRt)
        {
            var corners = new Vector3[4];
            canvasRt.GetWorldCorners(corners);
            Vector3 c = (corners[0] + corners[2]) * 0.5f;
            float w = Vector3.Distance(corners[0], corners[3]);
            float h = Vector3.Distance(corners[0], corners[1]);
            if (w >= 1f && h >= 1f)
            {
                center = c;
                size = Mathf.Clamp(Mathf.Max(w, h) * 0.65f, 400f, 1400f);
                return;
            }

            Vector3 rCenter = canvasRt.TransformPoint(canvasRt.rect.center);
            float rw = Mathf.Max(canvasRt.rect.width, 1920f);
            float rh = Mathf.Max(canvasRt.rect.height, 1080f);
            center = rCenter;
            size = Mathf.Clamp(Mathf.Max(rw, rh) * 0.65f, 400f, 1400f);
            return;
        }

        center = new Vector3(960f, 540f, 0f);
        size = 900f;
    }

    static HashSet<GameObject> CaptureRootSet(Scene scene)
    {
        var set = new HashSet<GameObject>();
        foreach (var go in scene.GetRootGameObjects())
        {
            if (go != null) set.Add(go);
        }
        return set;
    }

    static void TrackNewPreviewRoots(Scene scene, HashSet<GameObject> before)
    {
        foreach (var go in scene.GetRootGameObjects())
        {
            if (go == null || before.Contains(go)) continue;
            MarkPreviewDontSave(go);
            spawnedPreviewRoots.Add(go);
        }
    }

    static void SnapshotMainCameraRect()
    {
        savedMainCam = Camera.main;
        if (savedMainCam != null)
        {
            savedMainCamRect = savedMainCam.rect;
            hasSavedMainCamRect = true;
        }
        else
        {
            hasSavedMainCamRect = false;
        }
    }

    static void PoseAllSceneAnimators()
    {
        foreach (var anim in UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsInactive.Exclude))
        {
            if (anim == null || anim.runtimeAnimatorController == null) continue;
            string n = anim.gameObject.name.ToLowerInvariant();
            var state = AndeanCharacterSystem.CharacterAnimState.Idle;
            float t = 0.35f;
            Transform parent = anim.transform.parent;
            string pn = parent != null ? parent.name.ToLowerInvariant() : string.Empty;
            if (n.Contains("ciclista") || (parent != null && (pn.Contains("bici") || pn.Contains("mtb") || parent.Find("Cuadro") != null)))
            {
                state = AndeanCharacterSystem.CharacterAnimState.Cycle;
                t = 0.25f;
            }
            else if (n.Contains("musico") || n.Contains("músico") || n.Contains("juez") || n.Contains("cumbre"))
            {
                state = AndeanCharacterSystem.CharacterAnimState.Cheer;
                t = 0.40f;
            }
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            anim.Rebind();
            anim.SetInteger("AnimState", (int)state);
            anim.SetFloat("AnimSpeed", 1f);
            anim.Update(0.01f);
            anim.Update(0.25f);
            anim.Update(t);
        }
    }

    static void AnchorRiderToBike(Transform bike, Transform rider)
    {
        if (bike == null || rider == null) return;
        Transform hips = null;
        foreach (var t in rider.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.ToLowerInvariant().Contains("hips"))
            {
                hips = t;
                break;
            }
        }
        if (hips == null) return;
        Vector3 seat = bike.TransformPoint(new Vector3(0f, 0.96f, -0.26f));
        rider.position += seat - hips.position;
    }
}
#endif
