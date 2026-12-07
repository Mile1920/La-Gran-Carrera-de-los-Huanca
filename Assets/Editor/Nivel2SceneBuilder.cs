#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class Nivel2SceneBuilder
{
    const string ScenePath = "Assets/Scenes/Nivel2_Recoleccion.unity";
    const string MaterialsPath = "Assets/Materials/Nivel2";
    const string UpgradeMarkerName = "Terreno_Pucarani_Nivel2";
    const string UpgradePrefKey = "Nivel2_Stylized3D_V7";

    static Nivel2SceneBuilder()
    {
        EditorSceneManager.sceneOpened -= OnSceneOpened;
        EditorSceneManager.sceneOpened += OnSceneOpened;
        EditorApplication.delayCall += EnsureSceneExists;
    }

    static void OnSceneOpened(Scene scene, OpenSceneMode mode)
    {
        if (scene.path == ScenePath && GameObject.Find(UpgradeMarkerName) == null)
            EditorApplication.delayCall += EnsureSceneExists;
    }

    static void EnsureSceneExists()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefabs/Entorno/Prefab_Casa_Adobe_A.prefab") == null)
            return;
        bool missing = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null;
        bool needsUpgrade = !EditorPrefs.GetBool(UpgradePrefKey, false);
        var active = SceneManager.GetActiveScene();
        if (active.path == ScenePath && GameObject.Find(UpgradeMarkerName) == null)
            needsUpgrade = true;
        if (!missing && !needsUpgrade) return;
        try
        {
            CreateScene();
            EditorPrefs.SetBool(UpgradePrefKey, true);
        }
        catch (System.Exception e) { Debug.LogError("No se pudo crear Nivel2_Recoleccion: " + e); }
    }

    [MenuItem("Juego/Crear o reconstruir Nivel 2 independiente")]
    static void RebuildFromMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorUtility.DisplayDialog("Nivel 2", "Se reemplazará solo la escena Nivel2_Recoleccion con la versión estilizada 3D y los Prefabs de Heleuterio y Silverio. ¿Continuar?", "Crear escena", "Cancelar")) return;
        CreateScene();
        EditorPrefs.SetBool(UpgradePrefKey, true);
    }

    public static void CreateFromBatch()
    {
        CreateScene();
        EditorPrefs.SetBool(UpgradePrefKey, true);
    }

    static void CreateScene()
    {
        EnsureFolder("Assets/Materials", "Nivel2");
        var dirt = MaterialAsset("TierraAltiplano", new Color(.52f, .38f, .25f));
        var path = MaterialAsset("CaminoCompactado", new Color(.32f, .28f, .25f));
        var plaster = MaterialAsset("AdobeClaro", new Color(.80f, .64f, .46f));
        var plasterLight = MaterialAsset("AdobeCrema", new Color(.88f, .76f, .58f));
        var roof = MaterialAsset("TejaTerracota", new Color(.58f, .24f, .14f));
        var wood = MaterialAsset("MaderaOscura", new Color(.30f, .19f, .11f));
        var rock = MaterialAsset("Piedra", new Color(.46f, .42f, .38f));
        var blue = MaterialAsset("AzulCiclista", new Color(.12f, .34f, .76f));
        var red = MaterialAsset("RojoCiclista", new Color(.78f, .16f, .12f));
        var skin = MaterialAsset("Piel", new Color(.68f, .41f, .24f));
        var dark = MaterialAsset("Caucho", new Color(.10f, .10f, .11f));
        var gold = MaterialAsset("Dorado", new Color(.92f, .68f, .18f));
        var warmWindow = EmissiveMaterialAsset("VentanaCalida", new Color(1f, .84f, .48f), 1.3f);

        Scene previous = SceneManager.GetActiveScene();
        bool wasViewingNivel2 = previous.path == ScenePath;
        bool useSingleScene = wasViewingNivel2 || string.IsNullOrEmpty(previous.path);
        Scene scene;

        if (useSingleScene)
        {
            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneManager.SetActiveScene(scene);
        }
        else
        {
            var loadedNivel2 = SceneManager.GetSceneByPath(ScenePath);
            if (loadedNivel2.IsValid() && loadedNivel2.isLoaded)
                EditorSceneManager.CloseScene(loadedNivel2, true);
            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
        }

        BuildEnvironment(dirt, path, plaster, plasterLight, roof, wood, rock, gold, warmWindow);
        BuildWorkshop(plaster, roof, wood, gold, dark, warmWindow);
        BuildCollectibles(gold, wood, red, blue);
        BuildPlayers(blue, red, skin, dark, gold);
        BuildLightingAndCamera();
        BuildEventSystem();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);

        if (!useSingleScene)
        {
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Escena Nivel2_Recoleccion reconstruida con Prefabs estilizados 3D, bicicletas MTB detalladas y personajes Heleuterio/Silverio.");
    }

    static void BuildEnvironment(Material dirt, Material path, Material plaster, Material cream, Material roof, Material wood, Material stone, Material gold, Material warmWindow)
    {
        var world = Group("Escenario");
        AndeanTerrainSystem.BuildVillageTerrain(world, "Assets/Materials/Nivel2/Terrain/Nivel2_TerrainData.asset");

        House(world, "Casa de adobe norte", new Vector3(-18, 0, 18), plaster, roof, wood, stone, warmWindow, 7.8f, 6.6f);
        House(world, "Casa de adobe sur", new Vector3(18, 0, 15), cream, roof, wood, stone, warmWindow, 8.2f, 7f);
        House(world, "Puesto del mercado", new Vector3(-20, 0, -2), cream, roof, wood, stone, warmWindow, 8f, 6.2f);
        House(world, "Casa de la plaza", new Vector3(19, 0, -8), plaster, roof, wood, stone, warmWindow, 7.4f, 6.2f);
        House(world, "Vivienda rural oeste", new Vector3(-27, 0, -24), plaster, roof, wood, stone, warmWindow, 9f, 7f);
        House(world, "Vivienda rural este", new Vector3(26, 0, -28), cream, roof, wood, stone, warmWindow, 9f, 7f);
        House(world, "Posada del Altiplano", new Vector3(-24, 0, 32), cream, roof, wood, stone, warmWindow, 8.5f, 6.5f);
        House(world, "Almacén de granos", new Vector3(24, 0, 32), plaster, roof, wood, stone, warmWindow, 8.5f, 6.5f);

        Fence(world, new Vector3(-30, .1f, 5), new Vector3(-30, .1f, 31), wood);
        Fence(world, new Vector3(30, .1f, -16), new Vector3(30, .1f, 12), wood);

        // Colisionadores perimetrales invisibles (sin muros de piedra geométricos visibles)
        var boundary = Group("Límites del área jugable", world);
        CreateInvisibleWall(boundary, "Límite oeste", new Vector3(-102, 1, 0), new Vector3(2, 4f, 206));
        CreateInvisibleWall(boundary, "Límite este",  new Vector3( 102, 1, 0), new Vector3(2, 4f, 206));
        CreateInvisibleWall(boundary, "Límite norte", new Vector3(0, 1,  102), new Vector3(206, 4f, 2));
        CreateInvisibleWall(boundary, "Límite sur",   new Vector3(0, 1, -102), new Vector3(206, 4f, 2));
        Sign(world, "PLAZA DEL PUEBLO", new Vector3(0, 0, 11.5f), wood, gold);
    }

    static void CreateInvisibleWall(Transform parent, string name, Vector3 pos, Vector3 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var bc = go.AddComponent<BoxCollider>();
        bc.size = size;
    }

    static void House(Transform parent, string name, Vector3 p, Material wall, Material roof, Material wood, Material stone, Material warmWindow, float width, float depth)
    {
        string prefabPath = name.Contains("Posada")
            ? "Assets/Resources/Prefabs/Entorno/Prefab_Posada_Andina.prefab"
            : (Mathf.Abs(name.GetHashCode()) % 2 == 0
                ? "Assets/Resources/Prefabs/Entorno/Prefab_Casa_Adobe_A.prefab"
                : "Assets/Resources/Prefabs/Entorno/Prefab_Casa_Adobe_B.prefab");

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab != null)
        {
            var g = Group(name, parent);
            g.position = p;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, g);
            inst.name = prefab.name;
            inst.transform.localPosition = Vector3.zero;
            float yaw = p.x < -5f ? -90f : (p.x > 5f ? 90f : (p.z > 0f ? 0f : 180f));
            inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            inst.transform.localScale = new Vector3(width / 8.2f, 1f, depth / 6.5f);
            var col = g.gameObject.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 2.1f, 0f);
            col.size = new Vector3(width, 4.2f, depth);
            return;
        }

        var fg = Group(name, parent);
        Cube(fg, "Muros de adobe", p + Vector3.up * 1.85f, new Vector3(width, 3.5f, depth), wall);
    }

    static void Fence(Transform parent, Vector3 a, Vector3 b, Material wood)
    {
        var g = Group("Cerca de madera", parent);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefabs/Entorno/Prefab_Cerca_Madera.prefab");
        float dist = Vector3.Distance(a, b);
        Vector3 dir = (b - a).normalized;
        if (prefab != null && dist > 0.5f)
        {
            int segs = Mathf.Max(1, Mathf.RoundToInt(dist / 5.8f));
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(0f, 90f, 0f);
            for (int i = 0; i < segs; i++)
            {
                Vector3 pos = Vector3.Lerp(a, b, (i + 0.5f) / segs);
                var seg = (GameObject)PrefabUtility.InstantiatePrefab(prefab, g);
                seg.name = "Cerca_Madera_" + i;
                seg.transform.position = pos;
                seg.transform.rotation = rot;
            }
            return;
        }
        Cube(g, "Travesaño", (a + b) * .5f + Vector3.up * .55f, new Vector3(.12f, .12f, dist), wood, false);
    }

    static void Sign(Transform parent, string label, Vector3 p, Material wood, Material gold)
    {
        var g = Group("Señal de bienvenida", parent);
        var senalPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefabs/Entorno/Prefab_Senal_Ruta_Andina.prefab");
        if (senalPrefab != null)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(senalPrefab, g);
            inst.name = "Poste_Plaza_Andino";
            inst.transform.position = p;
            inst.transform.localScale = Vector3.one * 1.45f;
        }
        else
        {
            Cylinder(g, "Poste izq", p + new Vector3(-1.35f, 1.4f, 0), new Vector3(.18f, 1.4f, .18f), wood, false);
            Cylinder(g, "Poste der", p + new Vector3(1.35f, 1.4f, 0), new Vector3(.18f, 1.4f, .18f), wood, false);
            Cube(g, "Tabla del letrero", p + Vector3.up * 2.55f, new Vector3(3.4f, .95f, .22f), wood, false);
        }
        TextMesh text = new GameObject("Texto - " + label, typeof(TextMesh)).GetComponent<TextMesh>();
        text.transform.SetParent(g);
        text.transform.position = p + new Vector3(0, 2.55f, -.14f);
        text.transform.rotation = Quaternion.Euler(0, 0, 0);
        text.text = label;
        text.fontSize = 48;
        text.characterSize = .075f;
        text.fontStyle = FontStyle.Bold;
        text.anchor = TextAnchor.MiddleCenter;
        text.color = new Color(1f, .95f, .78f);
    }

    static void BuildWorkshop(Material plaster, Material roof, Material wood, Material gold, Material dark, Material warmWindow)
    {
        var g = Group("Taller");
        Vector3 p = new Vector3(0, 0, 39);
        var tallerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefabs/Entorno/Prefab_Taller_Don_Braulio.prefab");
        if (tallerPrefab != null)
        {
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(tallerPrefab, g);
            inst.name = "Taller_Don_Braulio_Edificio";
            inst.transform.position = p;
            inst.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
        }
        else
        {
            var stone = MaterialAsset("Piedra", new Color(.46f, .42f, .38f));
            House(g, "Taller rústico", p, plaster, roof, wood, stone, warmWindow, 13.5f, 9.2f);
        }

        var tm = new GameObject("TALLER - letrero", typeof(TextMesh)).GetComponent<TextMesh>();
        tm.transform.SetParent(g);
        tm.transform.position = p + new Vector3(0, 4.45f, -6.2f);
        tm.transform.rotation = Quaternion.Euler(0, 0, 0);
        tm.text = "TALLER DE BICICLETAS DON BRAULIO";
        tm.fontSize = 48;
        tm.characterSize = .085f;
        tm.fontStyle = FontStyle.Bold;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = new Color(1f, .92f, .62f);

        var trigger = new GameObject("Taller - entrada");
        trigger.transform.position = p + new Vector3(0, 0, -5);
        trigger.transform.SetParent(g);
        var box = trigger.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(10, 3, 3.5f);
    }

    static void BuildCollectibles(Material gold, Material wood, Material red, Material blue)
    {
        var root = Group("ObjetosRecolectables");
        string[] names = { "Pan de Laja", "Chuño", "Llave inglesa", "Choclo", "Refresco hervido", "Tuercas" };
        string[] prefabFiles =
        {
            "Prefab_Item_PanDeLaja.prefab",
            "Prefab_Item_Chuno.prefab",
            "Prefab_Item_LlaveInglesa.prefab",
            "Prefab_Item_Choclo.prefab",
            "Prefab_Item_RefrescoHervido.prefab",
            "Prefab_Item_Tuercas.prefab"
        };
        Vector3[] positions =
        {
            new Vector3(-9, 0, -23), new Vector3(11, 0, -13),
            new Vector3(-12, 0, -2), new Vector3(10, 0, 6),
            new Vector3(-8, 0, 20), new Vector3(7, 0, 27)
        };
        for (int i = 0; i < names.Length; i++)
        {
            var item = Group(names[i], root);
            item.position = positions[i];
            var itemPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefabs/Items/" + prefabFiles[i]);
            if (itemPrefab != null)
            {
                var model = (GameObject)PrefabUtility.InstantiatePrefab(itemPrefab, item);
                model.name = prefabFiles[i].Replace(".prefab", "");
                model.transform.localPosition = new Vector3(0f, 0.45f, 0f);
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = Vector3.one * 1.35f;
            }
            else
            {
                Primitive(item, PrimitiveType.Sphere, names[i], new Vector3(0, .68f, 0), new Vector3(.75f, .42f, .65f), gold, default, false);
            }

            var trigger = item.gameObject.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 1.65f;
            var pickup = item.gameObject.AddComponent<ObjetoRecolectable>();
            pickup.Initialize(names[i]);
            var manager = Object.FindAnyObjectByType<Nivel2Manager>();
            if (manager != null) manager.Register(pickup);
        }
    }

    static void BuildPlayers(Material blue, Material red, Material skin, Material dark, Material gold)
    {
        var root = Group("Jugadores");
        var managerObject = new GameObject("Sistemas - Nivel2Manager");
        managerObject.transform.SetParent(Group("Sistemas"));
        var manager = managerObject.AddComponent<Nivel2Manager>();

        var bike1Prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefabs/Bikes/Prefab_MTB_Heleuterio.prefab");
        var bike2Prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefabs/Bikes/Prefab_MTB_Silverio.prefab");
        var char1Prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefabs/Personajes/Prefab_Heleuterio.prefab");
        var char2Prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefabs/Personajes/Prefab_Silverio.prefab");

        for (int p = 1; p <= 2; p++)
        {
            var player = new GameObject("Jugador " + p + " - bicicleta");
            player.transform.SetParent(root);
            player.transform.position = new Vector3(p == 1 ? -2.6f : 2.6f, 0, -39);
            player.AddComponent<CapsuleCollider>().height = 2.6f;

            var bPrefab = p == 1 ? bike1Prefab : bike2Prefab;
            Transform bike;
            if (bPrefab != null)
            {
                var bikeGo = (GameObject)PrefabUtility.InstantiatePrefab(bPrefab, player.transform);
                bikeGo.name = "Bicicleta y ciclista";
                bike = bikeGo.transform;
                bike.localPosition = Vector3.zero;
                bike.localRotation = Quaternion.identity;
            }
            else
            {
                bike = MountainBikeBuilder.BuildDetailedMtb(player.transform, "Bicicleta y ciclista",
                    p == 1 ? new Color(0.14f, 0.48f, 0.94f) : new Color(0.90f, 0.20f, 0.16f),
                    p == 1 ? new Color(0.98f, 0.78f, 0.16f) : new Color(0.14f, 0.86f, 0.80f), false);
            }

            var cPrefab = p == 1 ? char1Prefab : char2Prefab;
            if (cPrefab != null)
            {
                var rider = (GameObject)PrefabUtility.InstantiatePrefab(cPrefab, bike);
                rider.name = "Personaje Ciclista";
                rider.transform.localPosition = new Vector3(0f, 0.25f, -0.26f);
                rider.transform.localRotation = Quaternion.identity;
                RealisticEnvironmentGenerator.NormalizeCharacterHeight(rider.transform, 1.78f);
                AndeanCharacterSystem.SetAnimationState(rider.transform, AndeanCharacterSystem.CharacterAnimState.Cycle, 1f);
            }

            var controller = player.AddComponent<JugadorNivel2>();
            controller.Configure(p, bike, null, null);
            manager.Register(controller);
        }
    }

    static void BuildLightingAndCamera()
    {
        var lightGo = new GameObject("Luz del atardecer", typeof(Light));
        var light = lightGo.GetComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.5f;
        light.color = new Color(1f, .88f, .72f);
        light.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(28, -35, 0);

        var fillLightGo = new GameObject("Luz de relleno andina", typeof(Light));
        var fillLight = fillLightGo.GetComponent<Light>();
        fillLight.type = LightType.Directional;
        fillLight.intensity = 0.4f;
        fillLight.color = new Color(.62f, .72f, .88f);
        fillLight.shadows = LightShadows.None;
        fillLightGo.transform.rotation = Quaternion.Euler(28, 145, 0);

        // Cámara Jugador 1: Mitad IZQUIERDA (división vertical)
        var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cam.tag = "MainCamera";
        cam.transform.position = new Vector3(-2.6f, 8.2f, -50.2f);
        cam.transform.rotation = Quaternion.Euler(22, 0, 0);
        var camera = cam.GetComponent<Camera>();
        camera.fieldOfView = 60;
        camera.nearClipPlane = .15f;
        camera.farClipPlane = 1400;
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.rect = new Rect(0f, 0f, 0.5f, 1f);

        // Cámara Jugador 2: Mitad DERECHA (división vertical)
        var cameraTwo = new GameObject("Camera - Jugador 2", typeof(Camera));
        cameraTwo.transform.position = new Vector3(2.6f, 8.2f, -50.2f);
        cameraTwo.transform.rotation = Quaternion.Euler(22, 0, 0);
        var cameraTwoComponent = cameraTwo.GetComponent<Camera>();
        cameraTwoComponent.fieldOfView = 60;
        cameraTwoComponent.nearClipPlane = .15f;
        cameraTwoComponent.farClipPlane = 1400;
        cameraTwoComponent.clearFlags = CameraClearFlags.Skybox;
        cameraTwoComponent.rect = new Rect(0.5f, 0f, 0.5f, 1f);
    }

    static void BuildEventSystem()
    {
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    static Transform Group(string name, Transform parent = null)
    {
        var g = new GameObject(name).transform;
        if (parent != null) g.SetParent(parent, false);
        return g;
    }

    static GameObject Cube(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool collider = true) =>
        Primitive(parent, PrimitiveType.Cube, name, pos, scale, mat, Vector3.zero, collider);

    static GameObject Sphere(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool collider = true) =>
        Primitive(parent, PrimitiveType.Sphere, name, pos, scale, mat, Vector3.zero, collider);

    static GameObject Cylinder(Transform parent, string name, Vector3 pos, Vector3 scale, Material mat, bool collider = true) =>
        Primitive(parent, PrimitiveType.Cylinder, name, pos, scale, mat, Vector3.zero, collider);

    static GameObject Primitive(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat, Vector3 rotation = default, bool collider = true)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.transform.localEulerAngles = rotation;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            AssetDatabase.CreateFolder(parent, name);
    }

    static Material MaterialAsset(string name, Color color)
    {
        string path = MaterialsPath + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader) { name = name, color = color };
            AssetDatabase.CreateAsset(mat, path);
        }
        else mat.color = color;
        return mat;
    }

    static Material EmissiveMaterialAsset(string name, Color color, float intensity)
    {
        var mat = MaterialAsset(name, color);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * intensity);
        }
        return mat;
    }
}
#endif
