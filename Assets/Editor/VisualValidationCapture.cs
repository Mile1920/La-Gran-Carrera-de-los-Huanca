#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Renderiza capturas reales desde cámaras URP (GPU) de personajes, bicicletas MTB
/// y las 3 escenas del juego, ejecutando auditoría automática de materiales y jerarquías.
/// </summary>
public static class VisualValidationCapture
{
    const string OutDir = @"C:\Users\MaiMi\.gemini\antigravity\brain\821a90f8-28e1-4ead-b18d-03e4a77b8951\validation_captures";
    const string ManualOutDir = @"C:\Users\MaiMi\.gemini\antigravity\brain\821a90f8-28e1-4ead-b18d-03e4a77b8951\manual_captures";

    static readonly string[] ForbiddenLegacyNames =
    {
        "Poncho_Andino_NPC",
        "Personaje Flying",
        "Catwalk Walk Forward",
        "Ladera_Cerro_Calvario",
        "Faro Guia Estacion",
        "Haz Dorado Cumbre",
        "Ciclista provisional",
        "Haz Luz Apacheta",
        "Columna Mirador",
        "Alfombra_Aguayo_Ceremonial",
        "Mosaico_Dorado_Fiesta",
        "Anillo Luminoso",
        "Sendero_Expedicion_Calvario",
        "Mojon_Ruta_Blender",
        "Pampa_Altiplanica_Pucarani",
        "Pampa_Base_Mapa_Blender",
        "Avenida_Transversal_Este_Oeste",
        "Zona de entrega del taller",
        "Aro Estación",
        "Aro Luz",
        "Aro Recuperación",
        "Parcela_Tierra_1",
        "Surco_Cultivo_",
        "Pico_Andino_"
    };

    [MenuItem("Juego/Capturar Validación Visual Completa")]
    public static void CaptureAllValidationViews()
    {
        Directory.CreateDirectory(OutDir);
        try
        {
            CaptureCharacterLineupAndBikes(OutDir);
            CaptureLevel1FiestaViews(OutDir);
            CaptureLevel2VillageViews(OutDir, includeManualExtras: false);
            CaptureLevel3CalvarioViews(OutDir, includeManualExtras: false);
        }
        finally
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
        Debug.Log("[VisualValidationCapture] 8 capturas URP completadas en: " + OutDir);
    }

    [MenuItem("Juego/Capturar Ilustraciones para Manual de Usuario")]
    public static void CaptureAllManualViews()
    {
        Directory.CreateDirectory(ManualOutDir);
        try
        {
            CaptureCanvasSceneToPng("Assets/Scenes/Menu.unity", Path.Combine(ManualOutDir, "00_Menu_Principal.png"), true);
            CaptureCanvasSceneToPng("Assets/Scenes/Opciones.unity", Path.Combine(ManualOutDir, "00b_Pantalla_Opciones.png"), false);
            CaptureCharacterLineupAndBikes(ManualOutDir);
            CaptureLevel1FiestaViews(ManualOutDir);
            CaptureLevel2VillageViews(ManualOutDir, includeManualExtras: true);
            CaptureLevel3CalvarioViews(ManualOutDir, includeManualExtras: true);
        }
        finally
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
        Debug.Log("[VisualValidationCapture] 12 capturas URP para manual completadas en: " + ManualOutDir);
    }

    static void PoseHumanoid(GameObject root, AndeanCharacterSystem.CharacterAnimState state, float sampleTime = 0.35f)
    {
        if (root == null) return;
        var anim = root.GetComponentInChildren<Animator>(true);
        if (anim != null && anim.runtimeAnimatorController != null)
        {
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            anim.Rebind();
            anim.SetInteger("AnimState", (int)state);
            anim.SetFloat("AnimSpeed", 1f);
            anim.Update(0.01f);
            anim.Update(0.25f);
            anim.Update(sampleTime);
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

    static Camera CreateCaptureCamera(string name, Vector3 pos, Vector3 lookAt, float fov = 50f)
    {
        var go = new GameObject(name);
        var cam = go.AddComponent<Camera>();
        cam.transform.position = pos;
        cam.transform.LookAt(lookAt);
        cam.fieldOfView = fov;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 1400f;
        cam.clearFlags = RenderSettings.skybox != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.35f, 0.65f, 0.94f, 1f);
        var urp = go.AddComponent<UniversalAdditionalCameraData>();
        urp.renderPostProcessing = true;
        urp.renderShadows = true;
        return cam;
    }

    static void OrientAllTextMeshesToCamera(Camera cam)
    {
        if (cam == null) return;
        foreach (var tm in UnityEngine.Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Exclude))
        {
            if (tm == null) continue;
            Vector3 dirXZ = tm.transform.position - cam.transform.position;
            dirXZ.y = 0f;
            if (dirXZ.sqrMagnitude > 0.001f)
            {
                tm.transform.rotation = Quaternion.LookRotation(dirXZ.normalized, Vector3.up);
            }
        }
    }

    static void RenderCameraToPng(Camera cam, string filePath, int width = 1280, int height = 720, bool enablePostProcessing = true)
    {
        if (cam == null) return;
        var prevRt = cam.targetTexture;
        var prevRect = cam.rect;
        cam.rect = new Rect(0f, 0f, 1f, 1f);

        var urp = cam.GetComponent<UniversalAdditionalCameraData>() ?? cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
        urp.renderPostProcessing = enablePostProcessing;
        urp.renderShadows = enablePostProcessing;

        OrientAllTextMeshesToCamera(cam);

        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        rt.antiAliasing = 2;
        cam.targetTexture = rt;

        // Warmup render so URP finishes async shader variant compilation & skybox GI before saving PNG
        cam.Render();
        int tries = 0;
        while (ShaderUtil.anythingCompiling && tries < 300)
        {
            Thread.Sleep(50);
            tries++;
        }
        DynamicGI.UpdateEnvironment();

        RenderTexture.active = rt;
        cam.Render();

        var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        tex.Apply();
        File.WriteAllBytes(filePath, tex.EncodeToPNG());

        RenderTexture.active = null;
        cam.targetTexture = prevRt;
        cam.rect = prevRect;
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(tex);
        Debug.Log("[VisualValidationCapture] Guardado screenshot: " + filePath);
    }

    static void CaptureCanvasSceneToPng(string scenePath, string outPath, bool isMenu)
    {
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        if (isMenu)
        {
            var menuCtrl = UnityEngine.Object.FindAnyObjectByType<MenuPrincipalController>();
            if (menuCtrl != null) menuCtrl.EditorApplyLayoutPreview();
        }
        else
        {
            OptionsSceneController.EditorApplyLayoutPreview();
        }

        Camera cam = Camera.main ?? UnityEngine.Object.FindAnyObjectByType<Camera>();
        if (cam == null)
        {
            var camGo = new GameObject("CaptureUiCamera");
            cam = camGo.AddComponent<Camera>();
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.transform.rotation = Quaternion.identity;
        }
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = isMenu ? new Color(0.08f, 0.06f, 0.05f, 1f) : new Color(0.12f, 0.10f, 0.08f, 1f);

        var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        if (canvas != null)
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 10f;
            Canvas.ForceUpdateCanvases();
        }

        RenderCameraToPng(cam, outPath, 1280, 720, enablePostProcessing: false);
    }

    static void RenderSplitScreenToPng(Camera leftCam, Camera rightCam, string filePath, int width = 1280, int height = 720)
    {
        if (leftCam == null || rightCam == null) return;
        int halfW = width / 2;

        Texture2D RenderHalf(Camera cam)
        {
            var prevRt = cam.targetTexture;
            var prevRect = cam.rect;
            cam.rect = new Rect(0f, 0f, 1f, 1f);
            var urp = cam.GetComponent<UniversalAdditionalCameraData>() ?? cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            urp.renderPostProcessing = true;
            urp.renderShadows = true;
            OrientAllTextMeshesToCamera(cam);

            var rt = new RenderTexture(halfW, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.antiAliasing = 2;
            cam.targetTexture = rt;
            cam.Render();
            int tries = 0;
            while (ShaderUtil.anythingCompiling && tries < 300)
            {
                Thread.Sleep(50);
                tries++;
            }
            DynamicGI.UpdateEnvironment();
            RenderTexture.active = rt;
            cam.Render();

            var tex = new Texture2D(halfW, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, halfW, height), 0, 0);
            tex.Apply();

            RenderTexture.active = null;
            cam.targetTexture = prevRt;
            cam.rect = prevRect;
            UnityEngine.Object.DestroyImmediate(rt);
            return tex;
        }

        var leftTex = RenderHalf(leftCam);
        var rightTex = RenderHalf(rightCam);
        var fullTex = new Texture2D(width, height, TextureFormat.RGB24, false);
        fullTex.SetPixels(0, 0, halfW, height, leftTex.GetPixels());
        fullTex.SetPixels(halfW, 0, halfW, height, rightTex.GetPixels());

        var dividerCol = new Color(0.95f, 0.76f, 0.22f, 1f);
        for (int y = 0; y < height; y++)
        {
            fullTex.SetPixel(halfW - 2, y, Color.black);
            fullTex.SetPixel(halfW - 1, y, dividerCol);
            fullTex.SetPixel(halfW, y, dividerCol);
            fullTex.SetPixel(halfW + 1, y, Color.black);
        }
        fullTex.Apply();
        File.WriteAllBytes(filePath, fullTex.EncodeToPNG());

        UnityEngine.Object.DestroyImmediate(leftTex);
        UnityEngine.Object.DestroyImmediate(rightTex);
        UnityEngine.Object.DestroyImmediate(fullTex);
        Debug.Log("[VisualValidationCapture] Guardado split-screen screenshot: " + filePath);
    }

    static void AuditScene(string tag)
    {
        var renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude);
        int pinkOrNull = 0;
        int legacyHits = 0;
        var foundKeyNames = new HashSet<string>();

        foreach (var r in renderers)
        {
            if (r == null) continue;
            string goName = r.gameObject.name;
            foreach (var bad in ForbiddenLegacyNames)
            {
                if (goName.IndexOf(bad, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    Debug.LogError($"[Audit:{tag}] Objeto provisional prohibido activo: '{goName}'");
                    legacyHits++;
                }
            }

            foreach (var m in r.sharedMaterials)
            {
                if (m == null || m.shader == null || m.shader.name == "Hidden/InternalErrorShader")
                {
                    Debug.LogError($"[Audit:{tag}] Material nulo o shader rosa en '{goName}'");
                    pinkOrNull++;
                }
            }
        }

        foreach (var go in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
        {
            string n = go.name;
            if (n.Contains("Heleuterio")) foundKeyNames.Add("Heleuterio");
            if (n.Contains("Silverio")) foundKeyNames.Add("Silverio");
            if (n.Contains("Braulio")) foundKeyNames.Add("DonBraulio");
            if (n.Contains("Tomasa")) foundKeyNames.Add("DonaTomasa");
            if (n.Contains("Tato")) foundKeyNames.Add("TatoHuanca");
            if (n.Contains("Justino")) foundKeyNames.Add("PadreJustino");
            if (n.Contains("Cuadro")) foundKeyNames.Add("MTB");
        }

        Debug.Log($"[Audit:{tag}] Renderers={renderers.Length}, Pink/NullMats={pinkOrNull}, LegacyHits={legacyHits}, KeyEntities={string.Join(",", foundKeyNames)}");
    }

    static void SetupShowcaseLightingAndFloor(out GameObject floor)
    {
        RealisticEnvironmentGenerator.ApplyRealisticSkyAndPostProcessing(new Color(1f, 0.90f, 0.74f), 28f, -30f, 1.1f);

        var sunGo = new GameObject("Sun Light", typeof(Light));
        var sun = sunGo.GetComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.92f, 0.78f);
        sun.intensity = 1.75f;
        sun.shadows = LightShadows.Soft;
        sun.transform.rotation = Quaternion.Euler(30f, 25f, 0f);
        RenderSettings.sun = sun;

        var fillGo = new GameObject("Front Fill Light", typeof(Light));
        var fill = fillGo.GetComponent<Light>();
        fill.type = LightType.Directional;
        fill.color = new Color(0.75f, 0.85f, 1.0f);
        fill.intensity = 0.65f;
        fill.shadows = LightShadows.None;
        fill.transform.rotation = Quaternion.Euler(18f, -35f, 0f);
        DynamicGI.UpdateEnvironment();

        floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Ground";
        floor.transform.position = new Vector3(0f, -0.05f, 0f);
        floor.transform.localScale = new Vector3(50f, 0.10f, 50f);
        floor.GetComponent<Renderer>().sharedMaterial = RealisticEnvironmentGenerator.GetCobblestoneMaterial(new Vector2(12f, 12f));
    }

    static void CaptureCharacterLineupAndBikes(string outDir)
    {
        // 1. Lineup de 8 personajes
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SetupShowcaseLightingAndFloor(out _);

        string[] lineupPrefabs =
        {
            "Prefab_Heleuterio", "Prefab_Silverio", "Prefab_DonBraulio", "Prefab_DonaTomasa",
            "Prefab_TatoHuanca", "Prefab_PadreJustino", "Prefab_Cholita_Magenta", "Prefab_Musico_1"
        };
        float startX = -4.2f;
        for (int i = 0; i < lineupPrefabs.Length; i++)
        {
            var go = AndeanCharacterSystem.SpawnCharacterPrefab(
                lineupPrefabs[i], null, lineupPrefabs[i],
                new Vector3(startX + i * 1.20f, 0f, 0f),
                Quaternion.Euler(0f, 180f, 0f),
                1.80f,
                i == 7 ? AndeanCharacterSystem.CharacterAnimState.Cheer : AndeanCharacterSystem.CharacterAnimState.Idle);
            PoseHumanoid(go, i == 7 ? AndeanCharacterSystem.CharacterAnimState.Cheer : AndeanCharacterSystem.CharacterAnimState.Idle, 0.35f);
        }

        AuditScene("LineupPersonajes");
        var cam1 = CreateCaptureCamera("CamLineup", new Vector3(0f, 1.32f, -6.9f), new Vector3(0f, 1.05f, 0f), 42f);
        RenderCameraToPng(cam1, Path.Combine(outDir, "01_Personajes_Lineup.png"));

        // 2. Bicicletas MTB en detalle + ciclista sentado pedaleando
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SetupShowcaseLightingAndFloor(out _);

        var mtbLeft = AndeanCharacterSystem.SpawnStylizedPrefab(
            "Prefabs/Bikes/Prefab_MTB_Heleuterio", null, "MTB_Heleuterio_Showcase",
            new Vector3(-1.25f, 0f, 0f), Quaternion.Euler(0f, 55f, 0f), Vector3.one);

        var mtbRight = AndeanCharacterSystem.SpawnStylizedPrefab(
            "Prefabs/Bikes/Prefab_MTB_Silverio", null, "MTB_Silverio_Showcase",
            new Vector3(1.15f, 0f, 0f), Quaternion.Euler(0f, -55f, 0f), Vector3.one);
        if (mtbRight != null)
        {
            var rider = AndeanCharacterSystem.SpawnPlayerPrefab(mtbRight.transform, 1, 1.78f, AndeanCharacterSystem.CharacterAnimState.Cycle);
            PoseHumanoid(rider, AndeanCharacterSystem.CharacterAnimState.Cycle, 0.25f);
            AnchorRiderToBike(mtbRight.transform, rider?.transform);
        }

        AuditScene("ShowcaseBikes");
        var cam2 = CreateCaptureCamera("CamBikes", new Vector3(0f, 1.25f, -3.8f), new Vector3(0f, 0.90f, 0f), 42f);
        RenderCameraToPng(cam2, Path.Combine(outDir, "02_Bicicletas_MTB_Detalle.png"));
    }

    static void CaptureLevel1FiestaViews(string outDir)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Nivel 3.unity", OpenSceneMode.Single);
        var ctrl = UnityEngine.Object.FindAnyObjectByType<GranFiestaPucaraniLevel>();
        if (ctrl == null)
        {
            var ctrlGo = new GameObject("Preview_Fiesta_Ctrl");
            ctrl = ctrlGo.AddComponent<GranFiestaPucaraniLevel>();
        }
        ctrl.EditorPreviewBuild();

        PoseAllSceneAnimators();
        AuditScene("Nivel1_Fiesta");

        var cam3 = CreateCaptureCamera("CapL1Wide", new Vector3(0f, 19f, -46f), new Vector3(0f, 3.5f, 16f), 56f);
        RenderCameraToPng(cam3, Path.Combine(outDir, "03_Nivel1_Fiesta_General.png"));

        var cam4 = CreateCaptureCamera("CapL1Booths", new Vector3(-8f, 4.8f, -38f), new Vector3(-24f, 2.2f, -18f), 50f);
        RenderCameraToPng(cam4, Path.Combine(outDir, "04_Nivel1_Puestos_Minijuegos.png"));
    }

    static void CaptureLevel2VillageViews(string outDir, bool includeManualExtras)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Nivel2_Recoleccion.unity", OpenSceneMode.Single);
        var mgr = UnityEngine.Object.FindAnyObjectByType<Nivel2Manager>();
        if (mgr != null) mgr.EditorPreviewBuild();

        foreach (var j in UnityEngine.Object.FindObjectsByType<JugadorNivel2>(FindObjectsInactive.Exclude))
        {
            j.EditorEnsureRiderSetup();
        }

        PoseAllSceneAnimators();
        foreach (var j in UnityEngine.Object.FindObjectsByType<JugadorNivel2>(FindObjectsInactive.Exclude))
        {
            AnchorRiderToBike(j.GetBikeVisual(), j.GetCharacterRoot());
        }

        AuditScene("Nivel2_Pueblo");

        var cam5 = CreateCaptureCamera("CapL2Pueblo", new Vector3(-7f, 5.5f, -48f), new Vector3(0f, 1.8f, -24f), 54f);
        RenderCameraToPng(cam5, Path.Combine(outDir, "05_Nivel2_Pueblo_Ciclistas.png"));

        var workshop = GameObject.Find("Taller_Don_Braulio_Complejo");
        Vector3 wPos = workshop != null ? workshop.transform.position : new Vector3(0f, 0f, 95f);
        var cam6 = CreateCaptureCamera("CapL2Taller", wPos + new Vector3(0f, 3.8f, -16.5f), wPos + new Vector3(0f, 2.0f, 1.5f), 54f);
        RenderCameraToPng(cam6, Path.Combine(outDir, "06_Nivel2_Taller_DonBraulio.png"));

        if (includeManualExtras)
        {
            var j1 = GameObject.Find("Jugador 1 - bicicleta")?.transform;
            var j2 = GameObject.Find("Jugador 2 - bicicleta")?.transform;
            if (j1 != null && j2 != null)
            {
                Vector3 back1 = Vector3.Lerp(Vector3.back, -j1.forward, 0.48f).normalized;
                Vector3 back2 = Vector3.Lerp(Vector3.back, -j2.forward, 0.48f).normalized;
                var splitL = CreateCaptureCamera("CapL2SplitJ1", j1.position + back1 * 10.8f + Vector3.up * 7.2f, j1.position + j1.forward * 2.4f + Vector3.up * 1.45f, 60f);
                var splitR = CreateCaptureCamera("CapL2SplitJ2", j2.position + back2 * 10.8f + Vector3.up * 7.2f, j2.position + j2.forward * 2.4f + Vector3.up * 1.45f, 60f);
                RenderSplitScreenToPng(splitL, splitR, Path.Combine(outDir, "07_Nivel2_Pantalla_Dividida.png"));
            }
        }
    }

    static void CaptureLevel3CalvarioViews(string outDir, bool includeManualExtras)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Mapa_Jugable.unity", OpenSceneMode.Single);
        var ctrl = UnityEngine.Object.FindAnyObjectByType<ThirdCalvarioLevel>();
        if (ctrl == null)
        {
            var ctrlGo = new GameObject("Preview_Calvario_Ctrl");
            ctrl = ctrlGo.AddComponent<ThirdCalvarioLevel>();
        }
        ctrl.EditorPreviewBuild();

        PoseAllSceneAnimators();
        for (int i = 0; i < ctrl.EditorCyclistCount; i++)
        {
            var (bike, rider) = ctrl.EditorGetCyclist(i);
            AnchorRiderToBike(bike, rider);
        }

        AuditScene("Nivel3_Calvario");

        var cam7 = CreateCaptureCamera("CapL3Start", new Vector3(-6.5f, 5.8f, -132f), new Vector3(0f, 2.8f, -95f), 54f);
        string startName = includeManualExtras ? "08_Nivel3_Calvario_Salida.png" : "07_Nivel3_Calvario_Salida.png";
        RenderCameraToPng(cam7, Path.Combine(outDir, startName));

        var summit = GameObject.Find("Cumbre_Santuario_El_Calvario");
        Vector3 sPos = summit != null ? summit.transform.position : new Vector3(15f, 35f, 238f);
        var cam8 = CreateCaptureCamera("CapL3Summit", sPos + new Vector3(6f, 6.2f, -22f), sPos + new Vector3(0f, 3.8f, 10f), 54f);
        string summitName = includeManualExtras ? "09_Nivel3_Calvario_Cumbre.png" : "08_Nivel3_Calvario_Cumbre.png";
        RenderCameraToPng(cam8, Path.Combine(outDir, summitName));

        if (includeManualExtras && ctrl.EditorCyclistCount >= 2)
        {
            var b1 = ctrl.EditorGetCyclist(0).bike;
            var b2 = ctrl.EditorGetCyclist(1).bike;
            if (b1 != null && b2 != null)
            {
                var splitL = CreateCaptureCamera("CapL3SplitJ1", b1.TransformPoint(new Vector3(0f, 5.6f, -10.2f)), b1.position + b1.forward * 7.5f + new Vector3(0f, 1.4f, 0f), 62f);
                var splitR = CreateCaptureCamera("CapL3SplitJ2", b2.TransformPoint(new Vector3(0f, 5.6f, -10.2f)), b2.position + b2.forward * 7.5f + new Vector3(0f, 1.4f, 0f), 62f);
                RenderSplitScreenToPng(splitL, splitR, Path.Combine(outDir, "10_Nivel3_Pantalla_Dividida.png"));
            }
        }
    }
}
#endif
