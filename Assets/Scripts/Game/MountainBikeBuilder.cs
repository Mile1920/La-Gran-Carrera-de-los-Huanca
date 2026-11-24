using UnityEngine;

/// <summary>
/// CONSTRUCTOR DE BICICLETAS DE MONTAÑA (MTB) ESTILIZADAS DE ALTA CALIDAD.
/// Diseña y ensambla una bicicleta de montaña completa con geometría realista:
/// - Cuadro MTB hidroformado (tubo superior inclinado, tubo diagonal grueso, vainas y tirantes).
/// - Horquilla delantera con barras de suspensión y puente de arco.
/// - Manubrio con potencia, barra con sweep, puños de goma texturizados y manetas de freno.
/// - Ruedas circulares con aros metálicos, neumáticos con tacos de montaña, bujes centrales,
///   radios individuales metálicos, discos de freno ventilados y pinzas de freno de disco.
/// - Transmisión completa: pedalier, bielas, pedales de plataforma dentados, plato delantero,
///   cadena tensada, cassette de piñones traseros y pata de cambio (desviador).
/// - Sillín ergonómico de montaña con hendidura y tija con abrazadera.
/// - Mantiene intacta la jerarquía para que los scripts existentes ("Rueda trasera", "Rueda delantera",
///   "Manubrio", "Pedales animados") continúen animando la rotación, giro y pedaleo.
/// </summary>
public static class MountainBikeBuilder
{
    public static GameObject BuildDetailedMtb(Transform parent, string objectName, Color frameColor, float scale = 1.0f)
    {
        var accentColor = new Color(frameColor.r * 1.25f, frameColor.g * 1.25f, frameColor.b * 1.25f);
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
        var root = new GameObject(objectName).transform;
        if (parent != null) root.SetParent(parent, false);

        var shader = RealisticEnvironmentGenerator.LitShader;

        // Materiales PBR especializados
        var frameMat = new Material(shader) { color = frameColor };
        if (frameMat.HasProperty("_Metallic")) frameMat.SetFloat("_Metallic", 0.72f);
        if (frameMat.HasProperty("_Smoothness")) frameMat.SetFloat("_Smoothness", 0.78f);

        var accentMat = new Material(shader) { color = accentColor };
        if (accentMat.HasProperty("_Metallic")) accentMat.SetFloat("_Metallic", 0.65f);
        if (accentMat.HasProperty("_Smoothness")) accentMat.SetFloat("_Smoothness", 0.70f);

        var rubberMat = new Material(shader) { color = new Color(0.12f, 0.12f, 0.12f) };
        if (rubberMat.HasProperty("_Metallic")) rubberMat.SetFloat("_Metallic", 0.05f);
        if (rubberMat.HasProperty("_Smoothness")) rubberMat.SetFloat("_Smoothness", 0.18f);

        var chromeMat = new Material(shader) { color = new Color(0.88f, 0.90f, 0.94f) };
        if (chromeMat.HasProperty("_Metallic")) chromeMat.SetFloat("_Metallic", 0.92f);
        if (chromeMat.HasProperty("_Smoothness")) chromeMat.SetFloat("_Smoothness", 0.88f);

        var darkMetalMat = new Material(shader) { color = new Color(0.22f, 0.23f, 0.25f) };
        if (darkMetalMat.HasProperty("_Metallic")) darkMetalMat.SetFloat("_Metallic", 0.80f);
        if (darkMetalMat.HasProperty("_Smoothness")) darkMetalMat.SetFloat("_Smoothness", 0.50f);

        var saddleMat = new Material(shader) { color = new Color(0.16f, 0.15f, 0.14f) };
        if (saddleMat.HasProperty("_Smoothness")) saddleMat.SetFloat("_Smoothness", 0.35f);

        // Geometría base: centros de ruedas en Z = -0.95 (trasera) y Z = +0.95 (delantera), radio R ≈ 0.46
        const float WheelBaseZ = 0.95f;
        const float HubY = 0.46f;
        const float BbZ = 0.0f;       // Eje de pedalier
        const float BbY = 0.48f;
        const float HeadTubeZ = 0.72f; // Tubo de dirección
        const float HeadTubeY = 0.90f;
        const float SeatClusterZ = -0.22f; // Unión tubo de asiento y tirantes
        const float SeatClusterY = 0.84f;

        // 1. RUEDA TRASERA (Objeto que rota con la marcha)
        var rearWheelRoot = new GameObject("Rueda trasera").transform;
        rearWheelRoot.SetParent(root, false);
        rearWheelRoot.localPosition = new Vector3(0f, HubY, -WheelBaseZ);
        BuildWheelAssembly(rearWheelRoot, rubberMat, darkMetalMat, chromeMat, isRear: true);

        // 2. RUEDA DELANTERA (Objeto que rota con la marcha)
        var frontWheelRoot = new GameObject("Rueda delantera").transform;
        frontWheelRoot.SetParent(root, false);
        frontWheelRoot.localPosition = new Vector3(0f, HubY, WheelBaseZ);
        BuildWheelAssembly(frontWheelRoot, rubberMat, darkMetalMat, chromeMat, isRear: false);

        // 3. CUADRO PRINCIPAL MTB (Geometría de tubos hidroformados)
        var frameRoot = new GameObject("Cuadro").transform;
        frameRoot.SetParent(root, false);
        frameRoot.localPosition = Vector3.zero;

        // Tubo de dirección (Head tube)
        AddTube(frameRoot, PrimitiveType.Cylinder, "Tubo_Direccion",
            new Vector3(0f, HeadTubeY, HeadTubeZ),
            new Vector3(0.08f, 0.18f, 0.08f),
            frameMat, new Vector3(20f, 0f, 0f));

        // Tubo superior inclinado (Top tube tipo sloping)
        AddConnectingTube(frameRoot, "Tubo_Superior",
            new Vector3(0f, HeadTubeY - 0.04f, HeadTubeZ),
            new Vector3(0f, SeatClusterY, SeatClusterZ),
            0.065f, frameMat);

        // Tubo diagonal hidroformado robusto (Down tube)
        AddConnectingTube(frameRoot, "Tubo_Diagonal",
            new Vector3(0f, HeadTubeY - 0.08f, HeadTubeZ),
            new Vector3(0f, BbY, BbZ),
            0.085f, frameMat);

        // Tubo de asiento (Seat tube)
        AddConnectingTube(frameRoot, "Tubo_Asiento",
            new Vector3(0f, BbY, BbZ),
            new Vector3(0f, SeatClusterY + 0.06f, SeatClusterZ),
            0.07f, frameMat);

        // Vainas inferiores traseras (Chainstays izquierda y derecha)
        AddConnectingTube(frameRoot, "Vaina_Inferior_Izq",
            new Vector3(-0.06f, BbY, BbZ),
            new Vector3(-0.075f, HubY, -WheelBaseZ),
            0.04f, frameMat);
        AddConnectingTube(frameRoot, "Vaina_Inferior_Der",
            new Vector3(0.06f, BbY, BbZ),
            new Vector3(0.075f, HubY, -WheelBaseZ),
            0.04f, frameMat);

        // Tirantes superiores traseros (Seatstays izquierda y derecha)
        AddConnectingTube(frameRoot, "Tirante_Superior_Izq",
            new Vector3(-0.05f, SeatClusterY, SeatClusterZ),
            new Vector3(-0.075f, HubY, -WheelBaseZ),
            0.038f, frameMat);
        AddConnectingTube(frameRoot, "Tirante_Superior_Der",
            new Vector3(0.05f, SeatClusterY, SeatClusterZ),
            new Vector3(0.075f, HubY, -WheelBaseZ),
            0.038f, frameMat);

        // Tija de sillín y sillín ergonómico
        var seatpost = AddPart(frameRoot, PrimitiveType.Cylinder, "Tija_Sillin",
            new Vector3(0f, SeatClusterY + 0.16f, SeatClusterZ - 0.04f),
            new Vector3(0.042f, 0.18f, 0.042f),
            darkMetalMat, new Vector3(18f, 0f, 0f));

        // Sillín MTB estilizado con perfil ergonómico
        var saddle = AddPart(frameRoot, PrimitiveType.Cube, "Sillin_MTB",
            new Vector3(0f, SeatClusterY + 0.28f, SeatClusterZ - 0.08f),
            new Vector3(0.18f, 0.055f, 0.32f),
            saddleMat, new Vector3(4f, 0f, 0f));
        // Punta del sillín perfilada
        AddPart(saddle, PrimitiveType.Cube, "Punta_Sillin",
            new Vector3(0f, -0.1f, 0.55f),
            new Vector3(0.55f, 0.85f, 0.55f),
            saddleMat);

        // Portabidón y caramañola en el tubo diagonal
        var bottle = AddPart(frameRoot, PrimitiveType.Cylinder, "Caramanola_Agua",
            new Vector3(0f, BbY + 0.20f, BbZ + 0.28f),
            new Vector3(0.085f, 0.16f, 0.085f),
            accentMat, new Vector3(-35f, 0f, 0f));
        AddPart(bottle, PrimitiveType.Cylinder, "Tapa_Caramanola",
            new Vector3(0f, 1.1f, 0f), new Vector3(0.6f, 0.2f, 0.6f), darkMetalMat);

        // Pinzas de freno de disco traseras montadas en la vaina
        AddPart(frameRoot, PrimitiveType.Cube, "Pinza_Freno_Trasera",
            new Vector3(-0.085f, HubY + 0.08f, -WheelBaseZ + 0.08f),
            new Vector3(0.035f, 0.06f, 0.08f),
            accentMat, new Vector3(25f, 0f, 0f));

        // Desviador trasero (Rear Derailleur)
        var derailleur = AddPart(frameRoot, PrimitiveType.Cube, "Pata_Cambio_Trasero",
            new Vector3(0.095f, HubY - 0.06f, -WheelBaseZ),
            new Vector3(0.04f, 0.14f, 0.08f),
            darkMetalMat, new Vector3(15f, 0f, 0f));
        AddPart(derailleur, PrimitiveType.Cylinder, "Roldana_1",
            new Vector3(0f, -0.4f, 0.2f), new Vector3(0.6f, 0.15f, 0.6f), accentMat, new Vector3(0f, 0f, 90f));
        AddPart(derailleur, PrimitiveType.Cylinder, "Roldana_2",
            new Vector3(0f, 0.4f, -0.2f), new Vector3(0.6f, 0.15f, 0.6f), accentMat, new Vector3(0f, 0f, 90f));

        // 4. HORQUILLA Y MANUBRIO (Objeto que gira con la dirección)
        var handlebarRoot = new GameObject("Manubrio").transform;
        handlebarRoot.SetParent(root, false);
        handlebarRoot.localPosition = new Vector3(0f, HeadTubeY, HeadTubeZ);

        // Barras superiores de suspensión (Stanchions dorados/cromo)
        AddConnectingTube(handlebarRoot, "Barra_Suspension_Izq",
            new Vector3(-0.075f, 0f, 0f),
            new Vector3(-0.075f, HubY - HeadTubeY + 0.18f, WheelBaseZ - HeadTubeZ + 0.06f),
            0.036f, chromeMat);
        AddConnectingTube(handlebarRoot, "Barra_Suspension_Der",
            new Vector3(0.075f, 0f, 0f),
            new Vector3(0.075f, HubY - HeadTubeY + 0.18f, WheelBaseZ - HeadTubeZ + 0.06f),
            0.036f, chromeMat);

        // Botellas inferiores de suspensión (Lowers color carrocería)
        AddConnectingTube(handlebarRoot, "Botella_Suspension_Izq",
            new Vector3(-0.075f, HubY - HeadTubeY + 0.20f, WheelBaseZ - HeadTubeZ + 0.07f),
            new Vector3(-0.075f, HubY - HeadTubeY, WheelBaseZ - HeadTubeZ),
            0.052f, frameMat);
        AddConnectingTube(handlebarRoot, "Botella_Suspension_Der",
            new Vector3(0.075f, HubY - HeadTubeY + 0.20f, WheelBaseZ - HeadTubeZ + 0.07f),
            new Vector3(0.075f, HubY - HeadTubeY, WheelBaseZ - HeadTubeZ),
            0.052f, frameMat);

        // Puente de arco de la horquilla (Fork brace)
        AddPart(handlebarRoot, PrimitiveType.Cube, "Puente_Horquilla",
            new Vector3(0f, HubY - HeadTubeY + 0.21f, WheelBaseZ - HeadTubeZ + 0.07f),
            new Vector3(0.18f, 0.035f, 0.045f),
            frameMat);

        // Pinza de freno delantera montada en botella izquierda
        AddPart(handlebarRoot, PrimitiveType.Cube, "Pinza_Freno_Delantera",
            new Vector3(-0.088f, HubY - HeadTubeY + 0.08f, WheelBaseZ - HeadTubeZ - 0.06f),
            new Vector3(0.035f, 0.06f, 0.08f),
            accentMat, new Vector3(-25f, 0f, 0f));

        // Potencia de dirección (Stem)
        AddPart(handlebarRoot, PrimitiveType.Cube, "Potencia_Manubrio",
            new Vector3(0f, 0.06f, 0.05f),
            new Vector3(0.05f, 0.05f, 0.14f),
            darkMetalMat, new Vector3(-15f, 0f, 0f));

        // Barra del manubrio con sweep
        AddPart(handlebarRoot, PrimitiveType.Cylinder, "Barra_Manubrio",
            new Vector3(0f, 0.08f, 0.10f),
            new Vector3(0.034f, 0.38f, 0.034f),
            darkMetalMat, new Vector3(0f, 0f, 90f));

        // Puños ergonómicos de goma
        AddPart(handlebarRoot, PrimitiveType.Cylinder, "Puno_Izq",
            new Vector3(-0.33f, 0.08f, 0.09f),
            new Vector3(0.042f, 0.08f, 0.042f),
            rubberMat, new Vector3(0f, 0f, 90f));
        AddPart(handlebarRoot, PrimitiveType.Cylinder, "Puno_Der",
            new Vector3(0.33f, 0.08f, 0.09f),
            new Vector3(0.042f, 0.08f, 0.042f),
            rubberMat, new Vector3(0f, 0f, 90f));

        // Manetas de freno de aluminio
        AddPart(handlebarRoot, PrimitiveType.Cube, "Maneta_Freno_Izq",
            new Vector3(-0.24f, 0.06f, 0.14f),
            new Vector3(0.02f, 0.015f, 0.10f),
            chromeMat, new Vector3(0f, 25f, 0f));
        AddPart(handlebarRoot, PrimitiveType.Cube, "Maneta_Freno_Der",
            new Vector3(0.24f, 0.06f, 0.14f),
            new Vector3(0.02f, 0.015f, 0.10f),
            chromeMat, new Vector3(0f, -25f, 0f));

        // Faro delantero deportivo
        if (addLantern)
        {
            var lamp = AddPart(handlebarRoot, PrimitiveType.Cylinder, "Faro delantero",
                new Vector3(0f, 0.14f, 0.16f),
                new Vector3(0.085f, 0.07f, 0.085f),
                darkMetalMat, new Vector3(90f, 0f, 0f));
            var lensMat = new Material(shader) { color = new Color(1f, 0.95f, 0.75f) };
            if (lensMat.HasProperty("_EmissionColor"))
            {
                lensMat.EnableKeyword("_EMISSION");
                lensMat.SetColor("_EmissionColor", new Color(1f, 0.95f, 0.75f) * 2.2f);
            }
            AddPart(lamp, PrimitiveType.Cylinder, "Lente_Faro",
                new Vector3(0f, 0.8f, 0f), new Vector3(0.85f, 0.2f, 0.85f), lensMat);
        }

        // 5. PEDALES Y TRANSMISIÓN (Objeto que rota con la cadencia de pedaleo)
        var pedalsRoot = new GameObject("Pedales animados").transform;
        pedalsRoot.SetParent(root, false);
        pedalsRoot.localPosition = new Vector3(0f, BbY, BbZ);

        // Eje de pedalier
        AddPart(pedalsRoot, PrimitiveType.Cylinder, "Eje_Pedalier",
            Vector3.zero, new Vector3(0.045f, 0.11f, 0.045f), chromeMat, new Vector3(0f, 0f, 90f));

        // Plato de transmisión dentado (Chainring)
        AddPart(pedalsRoot, PrimitiveType.Cylinder, "Plato_Cadena",
            new Vector3(0.065f, 0f, 0f), new Vector3(0.18f, 0.012f, 0.18f), darkMetalMat, new Vector3(0f, 0f, 90f));

        // Bielas izquierda y derecha
        AddPart(pedalsRoot, PrimitiveType.Cube, "Biela izquierda",
            new Vector3(-0.09f, -0.10f, 0f), new Vector3(0.035f, 0.20f, 0.035f), darkMetalMat);
        AddPart(pedalsRoot, PrimitiveType.Cube, "Biela derecha",
            new Vector3(0.09f, 0.10f, 0f), new Vector3(0.035f, 0.20f, 0.035f), darkMetalMat);

        // Plataformas de pedales dentadas
        AddPart(pedalsRoot, PrimitiveType.Cube, "Pedal izquierdo",
            new Vector3(-0.14f, -0.20f, 0f), new Vector3(0.08f, 0.03f, 0.10f), accentMat);
        AddPart(pedalsRoot, PrimitiveType.Cube, "Pedal derecho",
            new Vector3(0.14f, 0.20f, 0f), new Vector3(0.08f, 0.03f, 0.10f), accentMat);

        // Cadena de transmisión (Cadena fija entre plato y piñón trasero)
        var chainLoopTop = AddConnectingTube(frameRoot, "Cadena_Superior",
            new Vector3(0.065f, BbY + 0.09f, BbZ),
            new Vector3(0.065f, HubY + 0.06f, -WheelBaseZ),
            0.014f, darkMetalMat);
        var chainLoopBottom = AddConnectingTube(frameRoot, "Cadena_Inferior",
            new Vector3(0.065f, BbY - 0.09f, BbZ),
            new Vector3(0.065f, HubY - 0.06f, -WheelBaseZ),
            0.014f, darkMetalMat);

        return root;
    }

    /// <summary>
    /// Construye una rueda completa: Neumático con dibujo de montaña, llanta metálica,
    /// buje central con eje, 16 radios individuales y disco de freno perforado.
    /// </summary>
    static void BuildWheelAssembly(Transform wheelRoot, Material rubberMat, Material rimMat, Material metalMat, bool isRear)
    {
        const float OuterRadius = 0.46f;
        const float RimRadius = 0.38f;
        const float HubRadius = 0.055f;

        // 1. Neumático de goma exterior (Tire)
        var tire = AddPart(wheelRoot, PrimitiveType.Cylinder, "Neumatico",
            Vector3.zero, new Vector3(OuterRadius * 2f, 0.075f, OuterRadius * 2f),
            rubberMat, new Vector3(0f, 0f, 90f));

        // Tacos de agarre del neumático alrededor del perímetro
        for (int i = 0; i < 16; i++)
        {
            float ang = i * (360f / 16f) * Mathf.Deg2Rad;
            float tz = Mathf.Cos(ang) * (OuterRadius - 0.01f);
            float ty = Mathf.Sin(ang) * (OuterRadius - 0.01f);
            AddPart(wheelRoot, PrimitiveType.Cube, "Taco_Goma_" + i,
                new Vector3(0f, ty, tz),
                new Vector3(0.085f, 0.025f, 0.045f),
                rubberMat, new Vector3(ang * Mathf.Rad2Deg, 0f, 0f));
        }

        // 2. Llanta / Aro metálico interno (Rim)
        AddPart(wheelRoot, PrimitiveType.Cylinder, "Aro_Llanta",
            Vector3.zero, new Vector3(RimRadius * 2f, 0.05f, RimRadius * 2f),
            rimMat, new Vector3(0f, 0f, 90f));

        // 3. Buje central (Hub)
        AddPart(wheelRoot, PrimitiveType.Cylinder, "Buje_Central",
            Vector3.zero, new Vector3(HubRadius * 2f, 0.12f, HubRadius * 2f),
            metalMat, new Vector3(0f, 0f, 90f));

        // 4. Radios individuales metálicos en patrón cruzado (16 radios)
        for (int s = 0; s < 16; s++)
        {
            float angle = s * (360f / 16f) * Mathf.Deg2Rad;
            float sideX = (s % 2 == 0) ? -0.025f : 0.025f;

            Vector3 hubPos = new Vector3(sideX, Mathf.Sin(angle) * HubRadius, Mathf.Cos(angle) * HubRadius);
            // El radio conecta hacia el aro con un ligero desfase tangencial cruzado
            float rimAngle = angle + ((s % 4 < 2) ? 0.18f : -0.18f);
            Vector3 rimPos = new Vector3(0f, Mathf.Sin(rimAngle) * (RimRadius - 0.02f), Mathf.Cos(rimAngle) * (RimRadius - 0.02f));

            AddConnectingTube(wheelRoot, "Radio_" + s, hubPos, rimPos, 0.0055f, metalMat);
        }

        // 5. Disco de freno ventilado de acero inoxidable (Rotor)
        var disc = AddPart(wheelRoot, PrimitiveType.Cylinder, "Disco_Freno",
            new Vector3(-0.065f, 0f, 0f),
            new Vector3(0.24f, 0.006f, 0.24f),
            metalMat, new Vector3(0f, 0f, 90f));

        // Ranuras / orificios de ventilación del disco de freno
        for (int d = 0; d < 6; d++)
        {
            float dang = d * 60f * Mathf.Deg2Rad;
            AddPart(disc, PrimitiveType.Cube, "Ranura_Disco_" + d,
                new Vector3(Mathf.Sin(dang) * 0.35f, 0f, Mathf.Cos(dang) * 0.35f),
                new Vector3(0.08f, 1.5f, 0.04f),
                rimMat);
        }

        // 6. Si es rueda trasera, agregar el Cassette de Piñones (Multi-gear cassette)
        if (isRear)
        {
            float[] cogs = { 0.22f, 0.19f, 0.16f, 0.13f, 0.10f };
            for (int c = 0; c < cogs.Length; c++)
            {
                AddPart(wheelRoot, PrimitiveType.Cylinder, "Pinon_Cassette_" + c,
                    new Vector3(0.045f + c * 0.009f, 0f, 0f),
                    new Vector3(cogs[c], 0.007f, cogs[c]),
                    metalMat, new Vector3(0f, 0f, 90f));
            }
        }
    }

    static Transform AddPart(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat, Vector3 rot = default)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = pos;
        part.transform.localScale = scale;
        part.transform.localEulerAngles = rot;
        if (mat != null) part.GetComponent<Renderer>().sharedMaterial = mat;
        var collider = part.GetComponent<Collider>();
        if (collider != null) Object.Destroy(collider);
        return part.transform;
    }

    static Transform AddTube(Transform parent, PrimitiveType type, string name, Vector3 pos, Vector3 scale, Material mat, Vector3 rot)
    {
        return AddPart(parent, type, name, pos, scale, mat, rot);
    }

    static Transform AddConnectingTube(Transform parent, string name, Vector3 pA, Vector3 pB, float diameter, Material mat)
    {
        Vector3 mid = (pA + pB) * 0.5f;
        Vector3 dir = pB - pA;
        float length = dir.magnitude;
        if (length < 0.001f) return null;

        var part = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = mid;
        part.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
        part.transform.localScale = new Vector3(diameter, length * 0.5f, diameter);
        if (mat != null) part.GetComponent<Renderer>().sharedMaterial = mat;
        var collider = part.GetComponent<Collider>();
        if (collider != null) Object.Destroy(collider);
        return part.transform;
    }
}
