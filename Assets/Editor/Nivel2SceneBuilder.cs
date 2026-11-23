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
    const string FlyingCharacterFbxPath = "Assets/Personajes/Flying Bicycle Kick.fbx";
    const string UpgradeMarkerName = "Paisaje_Realista_Andino";
    const string UpgradePrefKey = "Nivel2_RealisticAndean_V5";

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
        if (!EditorUtility.DisplayDialog("Nivel 2", "Se reemplazará solo la escena Nivel2_Recoleccion con la versión realista y los 2 personajes de Flying Bicycle Kick. ¿Continuar?", "Crear escena", "Cancelar")) return;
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
        Scene scene;

        if (wasViewingNivel2)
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

        if (!wasViewingNivel2)
        {
            if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("Escena Nivel2_Recoleccion reconstruida con terreno 3D realista, materiales PBR, personajes Flying Bicycle Kick y cámaras partidas verticalmente.");
    }

    static void BuildEnvironment(Material dirt, Material path, Material plaster, Material cream, Material roof, Material wood, Material stone, Material gold, Material warmWindow)
    {
        var world = Group("Escenario");
        Cube(world, "Pampa del Altiplano", new Vector3(0, -.45f, 0), new Vector3(130, .8f, 140), dirt);
        Cube(world, "Camino del pueblo", new Vector3(0, .015f, -1), new Vector3(11.4f, .12f, 102), path);

        var plazaMat = MaterialAsset("PiedraPlaza", new Color(.50f, .44f, .38f));
        Cube(world, "Plazoleta del mercado", new Vector3(0, .025f, 0), new Vector3(29, .12f, 23), plazaMat);
        Cylinder(world, "Círculo central de piedra", new Vector3(0, .04f, 0), new Vector3(13.5f, .04f, 13.5f), stone, false);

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

        var boundary = Group("Límites del área jugable", world);
        Cube(boundary, "Límite oeste", new Vector3(-47, 1, 0), new Vector3(1, 2.2f, 104), stone);
        Cube(boundary, "Límite este", new Vector3(47, 1, 0), new Vector3(1, 2.2f, 104), stone);
        Cube(boundary, "Límite norte", new Vector3(0, 1, 51), new Vector3(94, 2.2f, 1), stone);
        Cube(boundary, "Límite sur", new Vector3(0, 1, -51), new Vector3(94, 2.2f, 1), stone);
        Sign(world, "PLAZA DEL PUEBLO", new Vector3(0, 0, 9.5f), wood, gold);
    }

    static void House(Transform parent, string name, Vector3 p, Material wall, Material roof, Material wood, Material stone, Material warmWindow, float width, float depth)
    {
        var g = Group(name, parent);
        Cube(g, "Zócalo de piedra", p + Vector3.up * .32f, new Vector3(width + .22f, .64f, depth + .22f), stone, false);
        Cube(g, "Muros de adobe", p + Vector3.up * 1.85f, new Vector3(width, 3.5f, depth), wall);
        var top = p + Vector3.up * 3.8f;
        Cube(g, "Techo inclinado A", top + new Vector3(-width * .25f, .2f, 0), new Vector3(width * .74f, .36f, depth + 1.35f), roof, false).transform.rotation = Quaternion.Euler(0, 0, -28);
        Cube(g, "Techo inclinado B", top + new Vector3(width * .25f, .2f, 0), new Vector3(width * .74f, .36f, depth + 1.35f), roof, false).transform.rotation = Quaternion.Euler(0, 0, 28);
        Cube(g, "Cumbrera de teja", top + new Vector3(0, .95f, 0), new Vector3(.45f, .28f, depth + 1.4f), roof, false);
        Cube(g, "Chimenea de adobe", top + new Vector3(width * .26f, .95f, depth * .22f), new Vector3(.65f, 1.2f, .65f), stone, false);
        Cube(g, "Puerta de madera", p + new Vector3(0, 1.1f, -depth * .5f - .07f), new Vector3(1.4f, 2.2f, .18f), wood, false);
        for (int side = -1; side <= 1; side += 2)
        {
            Cube(g, "Marco de ventana", p + new Vector3(side * width * .29f, 2.15f, -depth * .5f - .08f), new Vector3(1.18f, .92f, .14f), wood, false);
            Cube(g, "Cristal iluminado", p + new Vector3(side * width * .29f, 2.15f, -depth * .5f - .12f), new Vector3(.92f, .68f, .08f), warmWindow, false);
        }
        Cube(g, "Dintel de madera", p + new Vector3(0, 2.38f, -depth * .5f - .16f), new Vector3(2.2f, .20f, .22f), wood, false);
    }

    static void Fence(Transform parent, Vector3 a, Vector3 b, Material wood)
    {
        var g = Group("Cerca de madera", parent);
        int count = 9;
        for (int i = 0; i <= count; i++)
        {
            Vector3 p = Vector3.Lerp(a, b, (float)i / count);
            Cylinder(g, "Poste", p + Vector3.up * .55f, new Vector3(.18f, .58f, .18f), wood, false);
        }
        for (int y = 0; y < 2; y++)
            Cube(g, "Travesaño", (a + b) * .5f + Vector3.up * (.38f + y * .45f), new Vector3(.12f, .12f, Vector3.Distance(a, b)), wood, false);
    }

    static void Sign(Transform parent, string label, Vector3 p, Material wood, Material gold)
    {
        var g = Group("Señal de bienvenida", parent);
        Cylinder(g, "Poste izq", p + new Vector3(-1.35f, 1.4f, 0), new Vector3(.18f, 1.4f, .18f), wood, false);
        Cylinder(g, "Poste der", p + new Vector3(1.35f, 1.4f, 0), new Vector3(.18f, 1.4f, .18f), wood, false);
        Cube(g, "Tabla del letrero", p + Vector3.up * 2.55f, new Vector3(3.4f, .95f, .22f), wood, false);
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
        var stone = MaterialAsset("Piedra", new Color(.46f, .42f, .38f));
        House(g, "Taller rústico", p, plaster, roof, wood, stone, warmWindow, 13.5f, 9.2f);
        Cube(g, "Letrero del taller", p + new Vector3(0, 4.2f, -4.75f), new Vector3(5.6f, .95f, .24f), wood, false);

        Cylinder(g, "Rueda repuesto izq", p + new Vector3(-4.2f, .65f, -4.75f), new Vector3(.65f, .08f, .65f), dark, false).transform.rotation = Quaternion.Euler(90, 0, 0);
        Cylinder(g, "Rueda repuesto der", p + new Vector3(4.2f, .65f, -4.75f), new Vector3(.65f, .08f, .65f), dark, false).transform.rotation = Quaternion.Euler(90, 0, 0);

        var tm = new GameObject("TALLER - letrero", typeof(TextMesh)).GetComponent<TextMesh>();
        tm.transform.SetParent(g);
        tm.transform.position = p + new Vector3(0, 4.2f, -4.90f);
        tm.transform.rotation = Quaternion.Euler(0, 0, 0);
        tm.text = "TALLER DE BICICLETAS";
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
            Material m = i == 2 || i == 5 ? gold : i == 3 ? MaterialAsset("MaizDorado", new Color(.95f, .74f, .15f)) : i == 4 ? blue : i == 0 ? MaterialAsset("PanDeLaja", new Color(.80f, .60f, .34f)) : wood;
            GameObject shape;
            if (i == 2)
            {
                shape = Primitive(item, PrimitiveType.Cylinder, "Llave", new Vector3(0, .9f, 0), new Vector3(.18f, .65f, .18f), m);
                shape.transform.rotation = Quaternion.Euler(90, 0, 0);
                Sphere(item, "Cabeza de llave", new Vector3(0, 1.5f, 0), Vector3.one * .45f, m, false);
            }
            else if (i == 5)
            {
                for (int n = 0; n < 3; n++) Primitive(item, PrimitiveType.Cylinder, "Tuerca", new Vector3((n - 1) * .35f, .75f, 0), Vector3.one * .3f, m);
                shape = Sphere(item, "Brillo", new Vector3(0, .95f, 0), Vector3.one * .2f, m, false);
            }
            else if (i == 3)
            {
                shape = Primitive(item, PrimitiveType.Capsule, "Mazorca", new Vector3(0, .8f, 0), new Vector3(.55f, .35f, .35f), m);
                shape.transform.rotation = Quaternion.Euler(0, 0, 90);
                for (int n = -1; n <= 1; n++) Primitive(item, PrimitiveType.Cube, "Grano", new Vector3(n * .16f, .82f, -.22f), Vector3.one * .10f, MaterialAsset("GranoMaiz", new Color(1, .84f, .22f)));
            }
            else if (i == 4)
            {
                shape = Primitive(item, PrimitiveType.Cylinder, "Botella de refresco", new Vector3(0, .72f, 0), new Vector3(.25f, .62f, .25f), m);
                Primitive(item, PrimitiveType.Cylinder, "Tapa", new Vector3(0, 1.38f, 0), new Vector3(.12f, .1f, .12f), gold);
            }
            else
            {
                shape = Primitive(item, PrimitiveType.Sphere, names[i], new Vector3(0, .68f, 0), new Vector3(.75f, .42f, .65f), m);
            }
            Primitive(item, PrimitiveType.Cylinder, "Base de objeto", new Vector3(0, .08f, 0), new Vector3(.85f, .07f, .85f), gold);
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

        var flyingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FlyingCharacterFbxPath);
        AnimationClip flyingClip = null;
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(FlyingCharacterFbxPath))
        {
            if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
            {
                flyingClip = clip;
                break;
            }
        }

        for (int p = 1; p <= 2; p++)
        {
            var player = new GameObject("Jugador " + p + " - bicicleta");
            player.transform.SetParent(root);
            player.transform.position = new Vector3(p == 1 ? -2.6f : 2.6f, 0, -39);
            player.AddComponent<CapsuleCollider>().height = 2.6f;
            var bike = new GameObject("Bicicleta y ciclista").transform;
            bike.SetParent(player.transform, false);
            var frame = p == 1 ? blue : red;
            Wheel(bike, "Rueda trasera", new Vector3(0, .55f, -.95f), dark);
            Wheel(bike, "Rueda delantera", new Vector3(0, .55f, .95f), dark);
            Primitive(bike, PrimitiveType.Cube, "Cuadro", new Vector3(0, .95f, 0), new Vector3(.13f, .13f, 1.7f), frame);
            Primitive(bike, PrimitiveType.Cube, "Barra del cuadro", new Vector3(0, .88f, .48f), new Vector3(.11f, .85f, .11f), frame, new Vector3(24, 0, 0));
            Primitive(bike, PrimitiveType.Cube, "Manubrio", new Vector3(0, 1.15f, 1.02f), new Vector3(.82f, .08f, .08f), dark);
            Primitive(bike, PrimitiveType.Cube, "Asiento", new Vector3(0, 1.38f, -.35f), new Vector3(.48f, .12f, .25f), dark);

            if (flyingPrefab != null)
            {
                var flyingChar = (GameObject)PrefabUtility.InstantiatePrefab(flyingPrefab, bike);
                flyingChar.name = "Personaje Flying";
                flyingChar.transform.localPosition = new Vector3(0f, 0.55f, -0.1f);
                flyingChar.transform.localRotation = Quaternion.identity;
                flyingChar.transform.localScale = Vector3.one;
            }
            else
            {
                Primitive(bike, PrimitiveType.Capsule, "Poncho del ciclista", new Vector3(0, 2.15f, -.05f), new Vector3(.68f, .95f, .5f), frame, new Vector3(-10, 0, 0));
                Sphere(bike, "Rostro", new Vector3(0, 3.05f, .13f), new Vector3(.55f, .62f, .55f), skin, false);
                Primitive(bike, PrimitiveType.Cylinder, "Sombrero", new Vector3(0, 3.43f, .1f), new Vector3(.82f, .15f, .82f), p == 1 ? gold : dark);
            }

            var controller = player.AddComponent<JugadorNivel2>();
            controller.Configure(p, bike, flyingPrefab, flyingClip);
            manager.Register(controller);
        }
    }

    static void Wheel(Transform parent, string name, Vector3 pos, Material mat)
    {
        Primitive(parent, PrimitiveType.Cylinder, name, pos, new Vector3(.12f, .47f, .47f), mat, new Vector3(90, 0, 90));
        Primitive(parent, PrimitiveType.Cylinder, "Buje", pos, new Vector3(.15f, .09f, .09f), MaterialAsset("Metal", new Color(.65f, .65f, .60f)), new Vector3(90, 0, 90));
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
        camera.farClipPlane = 350;
        camera.clearFlags = CameraClearFlags.Skybox;
        camera.rect = new Rect(0f, 0f, 0.5f, 1f);

        // Cámara Jugador 2: Mitad DERECHA (división vertical)
        var cameraTwo = new GameObject("Camera - Jugador 2", typeof(Camera));
        cameraTwo.transform.position = new Vector3(2.6f, 8.2f, -50.2f);
        cameraTwo.transform.rotation = Quaternion.Euler(22, 0, 0);
        var cameraTwoComponent = cameraTwo.GetComponent<Camera>();
        cameraTwoComponent.fieldOfView = 60;
        cameraTwoComponent.nearClipPlane = .15f;
        cameraTwoComponent.farClipPlane = 350;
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
