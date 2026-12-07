using UnityEngine;

/// <summary>
/// CONSTRUCTOR / INSTANCIADOR DE BICICLETAS DE MONTAÑA (MTB) ESTILIZADAS DE ALTA CALIDAD.
/// Instancia el Prefab modelado en Blender "MTB_Andina.fbx" con geometría completa:
/// - Cuadro hidroformado, horquilla de suspensión delantera, manubrio riser con puños y manetas.
/// - Ruedas con neumáticos con 36 tacos en relieve, aros, bujes, 24 radios cruzados y frenos de disco ventilados.
/// - Transmisión real: plato dentado, cassette de 7 piñones, cadena, desviador trasero y pedales de plataforma.
/// - Mantiene intactos los nodos y pivotes para animación ("Rueda trasera", "Rueda delantera", "Manubrio", "Pedales animados").
/// </summary>
public static class MountainBikeBuilder
{
    public static GameObject BuildDetailedMtb(Transform parent, string objectName, Color frameColor, float scale = 1.0f)
    {
        var accentColor = new Color(Mathf.Min(1f, frameColor.r * 1.25f), Mathf.Min(1f, frameColor.g * 1.25f), Mathf.Min(1f, frameColor.b * 1.25f));
        var t = BuildDetailedMtb(parent, objectName, frameColor, accentColor, false);
        t.localScale = Vector3.one * scale;
        return t.gameObject;
    }

    public static GameObject BuildDetailedMtb(Transform parent, string objectName, Color frameColor, Color accentColor, float scale)
    {
        var t = BuildDetailedMtb(parent, objectName, frameColor, accentColor, false);
        t.localScale = Vector3.one * scale;
        return t.gameObject;
    }

    public static Transform BuildDetailedMtb(Transform parent, string objectName, Color frameColor, Color accentColor, bool addLantern = true)
    {
        string lower = (objectName ?? "").ToLowerInvariant();
        string prefabName = "Prefab_MTB_Heleuterio";
        if (lower.Contains("silverio") || lower.Contains("j2") || (frameColor.r > 0.65f && frameColor.b < 0.35f))
            prefabName = "Prefab_MTB_Silverio";
        else if (lower.Contains("taller") || (frameColor.r > 0.55f && frameColor.g > 0.35f && frameColor.b < 0.3f))
            prefabName = "Prefab_MTB_Taller";

        var prefab = Resources.Load<GameObject>("Prefabs/Bikes/" + prefabName);
#if UNITY_EDITOR
        if (prefab == null)
            prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Resources/Prefabs/Bikes/{prefabName}.prefab");
#endif

        Transform root;
        if (prefab != null)
        {
            var go = Object.Instantiate(prefab, parent, false);
            go.name = objectName;
            root = go.transform;

            // Optional dynamic color override if custom colors deviate noticeably from variant defaults
            Material instFrame = null;
            Material instAcc = null;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool dirty = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string mn = mats[i].name;
                    if (mn.Contains("Mat_MTB_Frame"))
                    {
                        if (instFrame == null)
                        {
                            instFrame = new Material(mats[i]) { color = frameColor };
                            if (instFrame.HasProperty("_BaseColor")) instFrame.SetColor("_BaseColor", frameColor);
                        }
                        mats[i] = instFrame;
                        dirty = true;
                    }
                    else if (mn.Contains("Mat_MTB_Accent"))
                    {
                        if (instAcc == null)
                        {
                            instAcc = new Material(mats[i]) { color = accentColor };
                            if (instAcc.HasProperty("_BaseColor")) instAcc.SetColor("_BaseColor", accentColor);
                        }
                        mats[i] = instAcc;
                        dirty = true;
                    }
                }
                if (dirty) r.sharedMaterials = mats;
            }
        }
        else
        {
            // Minimal safe node skeleton fallback only if Prefab asset hasn't been built yet
            root = new GameObject(objectName).transform;
            if (parent != null) root.SetParent(parent, false);
            new GameObject("Cuadro").transform.SetParent(root, false);
            var rw = new GameObject("Rueda trasera").transform; rw.SetParent(root, false); rw.localPosition = new Vector3(0f, 0.46f, -0.95f);
            var fw = new GameObject("Rueda delantera").transform; fw.SetParent(root, false); fw.localPosition = new Vector3(0f, 0.46f, 0.95f);
            var hb = new GameObject("Manubrio").transform; hb.SetParent(root, false); hb.localPosition = new Vector3(0f, 0.90f, 0.72f);
            var pd = new GameObject("Pedales animados").transform; pd.SetParent(root, false); pd.localPosition = new Vector3(0f, 0.48f, 0f);
        }

        if (addLantern)
        {
            var hb = root.Find("Manubrio");
            if (hb != null && hb.Find("Luz faro") == null)
            {
                var lightGo = new GameObject("Luz faro");
                lightGo.transform.SetParent(hb, false);
                lightGo.transform.localPosition = new Vector3(0f, 0.12f, 0.25f);
                var pt = lightGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = new Color(1f, 0.90f, 0.62f);
                pt.intensity = 1.3f;
                pt.range = 8f;
            }
        }

        return root;
    }
}
