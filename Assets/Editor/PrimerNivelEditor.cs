#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
static class PrimerNivelEditor
{
    const string ScenePath = "Assets/Scenes/Mapa_Jugable.unity";
    const string RootName = "NIVEL 1 - RUTA DEL ALTIPLANO";
    const string MaterialFolder = "Assets/Materials/Nivel1";
    const string FlyingCharacterFbxPath = "Assets/Personajes/Flying Bicycle Kick.fbx";
    const string SilverioFbxPath = "Assets/Personajes/Catwalk Walk Forward 03.fbx";
    const string UpgradePrefKey = "Nivel1_RealisticAndean_V2";

    static PrimerNivelEditor()
    {
        EditorSceneManager.sceneOpened -= SceneOpened;
        EditorSceneManager.sceneOpened += SceneOpened;
        EditorApplication.delayCall += BuildActiveSceneIfNeeded;
    }

    static void SceneOpened(Scene scene, OpenSceneMode mode) { EditorApplication.delayCall += BuildActiveSceneIfNeeded; }

    static void BuildActiveSceneIfNeeded()
    {
        // Desactivado: La progresión oficial definitiva establece que:
        // - Nivel 1 es La Gran Fiesta de Pucarani (Assets/Scenes/Nivel 3.unity gestionado por GranFiestaPucaraniLevel.cs).
        // - Nivel 2 es El Desafío de los Huancas (Assets/Scenes/Nivel2_Recoleccion.unity gestionado por Nivel2Manager.cs).
        // - Nivel 3 es La Gran Carrera de los Huancas (Assets/Scenes/Mapa_Jugable.unity gestionado por ThirdCalvarioLevel.cs con el mapa de Blender).
        return;
    }

    [MenuItem("Juego/Reconstruir nivel 1 en la escena")]
    static void RebuildFromMenu()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath)
        {
            EditorUtility.DisplayDialog("Nivel 1", "Abre primero Assets/Scenes/Mapa_Jugable.unity.", "Aceptar");
            return;
        }
        var old = GameObject.Find(RootName);
        if (old != null) Undo.DestroyObjectImmediate(old);
        Build(scene);
        EditorPrefs.SetBool(UpgradePrefKey, true);
    }

    static void Build(Scene scene)
    {
        if (GameObject.Find(RootName) != null) return;
        EnsureMaterials();
        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Crear nivel 1 de bicicleta");

        var roadMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/Asfalto.mat");
        var stripeMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/Senalizacion.mat");
        var rockMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/Piedra.mat");
        var riderMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/Ciclista.mat");
        var redMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/Rojo.mat");
        var skinMat = AssetDatabase.LoadAssetAtPath<Material>(MaterialFolder + "/Piel.mat");

        // Carretera extendida para cubrir las 3 etapas (hasta 1200m)
        Cube(root.transform, "Carretera de carrera", new Vector3(0, -0.10f, 620), new Vector3(12, 0.24f, 1320), roadMat);
        for (int z = 0; z < 1240; z += 20)
            Cube(root.transform, "Línea central", new Vector3(0, 0.03f, z), new Vector3(0.14f, 0.035f, 8), stripeMat, false);

        for (int z = 32; z < 1220; z += 37)
        {
            float side = ((z / 37) % 2 == 0) ? -1 : 1;
            Cube(root.transform, "Borde de carretera", new Vector3(side * 6.3f, 0.12f, z), new Vector3(0.35f, 0.24f, 14), rockMat, false);
        }

        var bike = new GameObject("Bicicleta del jugador").transform;
        bike.SetParent(root.transform, false);
        bike.position = new Vector3(0, 0.48f, 0);
        Primitive(bike, PrimitiveType.Cylinder, "Rueda trasera", new Vector3(0, 0, -0.95f), new Vector3(0.12f, 0.48f, 0.48f), rockMat, new Vector3(90, 0, 90));
        Primitive(bike, PrimitiveType.Cylinder, "Rueda delantera", new Vector3(0, 0, 0.95f), new Vector3(0.12f, 0.48f, 0.48f), rockMat, new Vector3(90, 0, 90));
        Primitive(bike, PrimitiveType.Cube, "Cuadro de bicicleta", new Vector3(0, 0.48f, 0), new Vector3(0.1f, 0.1f, 1.6f), redMat);
        Primitive(bike, PrimitiveType.Cube, "Manubrio", new Vector3(0, 0.92f, 0.78f), new Vector3(0.72f, 0.07f, 0.08f), rockMat);

        var flyingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(FlyingCharacterFbxPath);
        if (flyingPrefab != null)
        {
            var flyingChar = (GameObject)PrefabUtility.InstantiatePrefab(flyingPrefab, bike);
            flyingChar.name = "Personaje Flying";
            flyingChar.transform.localPosition = new Vector3(0f, 0.48f, -0.08f);
            flyingChar.transform.localRotation = Quaternion.identity;
            flyingChar.transform.localScale = Vector3.one;
        }
        else
        {
            Primitive(bike, PrimitiveType.Capsule, "Ciclista - personaje provisional", new Vector3(0, 1.18f, 0), new Vector3(0.45f, 0.64f, 0.42f), riderMat, new Vector3(15, 0, 0));
        }

        var silverio = new GameObject("Silverio - rival").transform;
        silverio.SetParent(root.transform, false);
        silverio.position = new Vector3(0f, 0, 36f);
        var silverioPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SilverioFbxPath);
        if (silverioPrefab != null)
        {
            var silverioModel = (GameObject)PrefabUtility.InstantiatePrefab(silverioPrefab, silverio);
            silverioModel.name = "Modelo Silverio";
            silverioModel.transform.localPosition = Vector3.zero;
            silverioModel.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }
        else
        {
            Primitive(silverio, PrimitiveType.Capsule, "Poncho de Silverio", new Vector3(0, 0.95f, 0), new Vector3(0.9f, 1.05f, 0.55f), redMat);
            Primitive(silverio, PrimitiveType.Sphere, "Rostro de Silverio", new Vector3(0, 2.2f, 0), Vector3.one * 0.52f, skinMat);
        }

        Cube(root.transform, "Meta - fin del nivel", new Vector3(0, 0.08f, 580), new Vector3(12, 0.16f, 1.2f), stripeMat, false);
        var controller = new GameObject("Control del nivel 1");
        controller.transform.SetParent(root.transform);
        controller.AddComponent<FirstBikeLevel>();

        var camera = GameObject.FindWithTag("MainCamera")?.GetComponent<Camera>();
        if (camera != null)
        {
            camera.transform.position = new Vector3(0, 5.2f, -9.2f);
            camera.transform.LookAt(new Vector3(0, 1.35f, 8f));
            camera.fieldOfView = 62;
            camera.clearFlags = CameraClearFlags.Skybox;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Nivel 1 actualizado con pista de 3 etapas, personajes 3D y entorno realista.");
    }

    static GameObject Cube(Transform parent, string name, Vector3 position, Vector3 scale, Material material, bool collider = true)
    {
        var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.position = position;
        obj.transform.localScale = scale;
        obj.GetComponent<Renderer>().sharedMaterial = material;
        if (!collider) Object.DestroyImmediate(obj.GetComponent<Collider>());
        return obj;
    }

    static GameObject Primitive(Transform parent, PrimitiveType type, string name, Vector3 position, Vector3 scale, Material material, Vector3 rotation = default)
    {
        var obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = scale;
        obj.transform.localEulerAngles = rotation;
        obj.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(obj.GetComponent<Collider>());
        return obj;
    }

    static void EnsureMaterials()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");
        if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/Materials", "Nivel1");
        CreateMaterial("Asfalto", new Color(0.22f, 0.23f, 0.24f));
        CreateMaterial("TierraAltiplano", new Color(0.52f, 0.39f, 0.25f));
        CreateMaterial("Senalizacion", new Color(0.95f, 0.76f, 0.20f));
        CreateMaterial("Piedra", new Color(0.38f, 0.36f, 0.33f));
        CreateMaterial("Ciclista", new Color(0.12f, 0.34f, 0.78f));
        CreateMaterial("Rojo", new Color(0.78f, 0.12f, 0.08f));
        CreateMaterial("Sombrero", new Color(0.16f, 0.11f, 0.07f));
        CreateMaterial("Piel", new Color(0.70f, 0.43f, 0.24f));
        AssetDatabase.SaveAssets();
    }

    static void CreateMaterial(string name, Color color)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            material = new Material(shader) { name = name, color = color };
            AssetDatabase.CreateAsset(material, path);
        }
        else material.color = color;
    }
}
#endif
