using System.Collections;
using UnityEngine;

public sealed class ObjetoRecolectable : MonoBehaviour
{
    [SerializeField] string displayName;
    [SerializeField] string uniqueId;
    [SerializeField] PointRewardType rewardType = PointRewardType.ObjetoEspecial;
    [SerializeField] int customPointValue = 20;

    bool collected;
    int collectedByPlayerId = -1;
    Vector3 startPosition;
    Transform marker, outerRing, beam, label;
    float phase;

    public string DisplayName => displayName;
    public string UniqueId => string.IsNullOrEmpty(uniqueId) ? $"L2_Item_{displayName}_{Mathf.RoundToInt(startPosition.x)}_{Mathf.RoundToInt(startPosition.z)}" : uniqueId;
    public PointRewardType RewardType => rewardType;
    public int CustomPointValue => customPointValue;
    public bool Collected => collected;
    public int CollectedByPlayerId => collectedByPlayerId;

    public void Initialize(string itemName)
    {
        displayName = itemName;
        rewardType = PointRewardType.ObjetoEspecial;
        customPointValue = 20;
    }

    public void InitializeCompetitive(string itemName, string id, PointRewardType type, int points)
    {
        displayName = itemName;
        uniqueId = id;
        rewardType = type;
        customPointValue = points;
    }

    void Start()
    {
        startPosition = transform.position;
        phase = Random.Range(0f, 6.28f);
        BuildMarker();
    }

    void Update()
    {
        if (collected) return;
        float t = Time.time * 2.2f + phase;
        transform.position = startPosition + Vector3.up * (.12f + Mathf.Sin(t) * .11f);
        transform.Rotate(Vector3.up, 38f * Time.deltaTime, Space.World);
        if (marker != null)
        {
            marker.Rotate(Vector3.up, -70f * Time.deltaTime, Space.World);
            float pulse = 1f + Mathf.Sin(t * 1.6f) * .09f;
            marker.localScale = new Vector3(1.35f * pulse, .045f, 1.35f * pulse);
        }
        if (outerRing != null)
        {
            outerRing.Rotate(Vector3.up, 45f * Time.deltaTime, Space.World);
            float pulse2 = 1f + Mathf.Cos(t * 1.6f) * .07f;
            outerRing.localScale = new Vector3(1.75f * pulse2, .025f, 1.75f * pulse2);
        }
        if (beam != null)
        {
            float beamPulse = .22f + Mathf.Sin(t * 2f) * .04f;
            beam.localScale = new Vector3(beamPulse, 1.45f, beamPulse);
        }
        if (label != null && Camera.main != null)
        {
            Vector3 dir = label.position - Camera.main.transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f)
                label.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }
    }

    void BuildMarker()
    {
        string safeName = string.IsNullOrEmpty(displayName) ? "Encargo" : displayName;
        Color color = Color.Lerp(new Color(1f, .76f, .18f), new Color(.25f, .92f, 1f), Mathf.Abs(safeName.GetHashCode() % 100) / 100f);
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "Indicador luminoso - " + safeName;
        ring.transform.SetParent(transform, false);
        ring.transform.localPosition = new Vector3(0, .06f, 0);
        ring.transform.localScale = new Vector3(1.35f, .045f, 1.35f);
        var ringCollider = ring.GetComponent<Collider>();
        if (ringCollider != null) Destroy(ringCollider);
        var mat = new Material(shader) { color = color };
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 2.1f);
        }
        ring.GetComponent<Renderer>().sharedMaterial = mat;
        marker = ring.transform;

        var secondRing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        secondRing.name = "Aro exterior - " + safeName;
        secondRing.transform.SetParent(transform, false);
        secondRing.transform.localPosition = new Vector3(0, .03f, 0);
        secondRing.transform.localScale = new Vector3(1.75f, .025f, 1.75f);
        var secondCollider = secondRing.GetComponent<Collider>();
        if (secondCollider != null) Destroy(secondCollider);
        var outerColor = new Color(1f, .86f, .35f);
        var outerMat = new Material(shader) { color = outerColor };
        if (outerMat.HasProperty("_EmissionColor"))
        {
            outerMat.EnableKeyword("_EMISSION");
            outerMat.SetColor("_EmissionColor", outerColor * 1.4f);
        }
        secondRing.GetComponent<Renderer>().sharedMaterial = outerMat;
        outerRing = secondRing.transform;

        var lightColumn = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        lightColumn.name = "Haz de luz - " + safeName;
        lightColumn.transform.SetParent(transform, false);
        lightColumn.transform.localPosition = new Vector3(0, 1.2f, 0);
        lightColumn.transform.localScale = new Vector3(.22f, 1.45f, .22f);
        var columnCollider = lightColumn.GetComponent<Collider>();
        if (columnCollider != null) Destroy(columnCollider);
        var beamMat = new Material(shader) { color = Color.Lerp(color, Color.white, 0.35f) };
        if (beamMat.HasProperty("_EmissionColor"))
        {
            beamMat.EnableKeyword("_EMISSION");
            beamMat.SetColor("_EmissionColor", color * 1.5f);
        }
        lightColumn.GetComponent<Renderer>().sharedMaterial = beamMat;
        beam = lightColumn.transform;

        var labelObject = new GameObject("Nombre del objeto - " + safeName, typeof(TextMesh));
        label = labelObject.transform;
        label.SetParent(transform, false);
        label.localPosition = new Vector3(0, 2.35f, 0);
        var text = labelObject.GetComponent<TextMesh>();
        text.text = $"★ {safeName.ToUpperInvariant()} (+{customPointValue} PTS) ★\n[E / ENTER]";
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 64;
        text.characterSize = .085f;
        text.fontStyle = FontStyle.Bold;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = new Color(1f, .96f, .78f);

        var shadowObject = new GameObject("Sombra del nombre", typeof(TextMesh));
        shadowObject.transform.SetParent(label, false);
        shadowObject.transform.localPosition = new Vector3(.035f, -.035f, .02f);
        var shadow = shadowObject.GetComponent<TextMesh>();
        shadow.text = text.text;
        shadow.font = text.font;
        shadow.fontSize = text.fontSize;
        shadow.characterSize = text.characterSize;
        shadow.fontStyle = FontStyle.Bold;
        shadow.anchor = text.anchor;
        shadow.alignment = text.alignment;
        shadow.color = new Color(.02f, .01f, .005f, .96f);
    }

    /// <summary>
    /// Gestiona atómicamente qué jugador recoge primero el objeto para que no se contabilice dos veces.
    /// </summary>
    public bool TryCollectByPlayer(int playerId)
    {
        if (collected) return false;
        collected = true;
        collectedByPlayerId = playerId;

        PersistentGameManager.Instance.TryClaimUniqueCollectible(
            UniqueId,
            playerId,
            rewardType,
            DisplayName,
            transform.position,
            customPointValue);

        StartCoroutine(CollectAnimation());
        return true;
    }

    public void Collect()
    {
        TryCollectByPlayer(0);
    }

    IEnumerator CollectAnimation()
    {
        Vector3 initialScale = transform.localScale;
        float elapsed = 0;
        SpawnSparkle();
        while (elapsed < .22f)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / .22f);
            transform.localScale = Vector3.Lerp(initialScale, initialScale * 1.32f, t) * (1 - t);
            yield return null;
        }
        gameObject.SetActive(false);
    }

    void SpawnSparkle()
    {
        var effectObject = new GameObject("Destello de recolección");
        effectObject.transform.position = transform.position + Vector3.up * 0.9f;
        var particles = effectObject.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.duration = .55f;
        main.loop = false;
        main.startLifetime = .55f;
        main.startSpeed = 3.4f;
        main.startSize = .16f;
        main.startColor = new Color(1f, .82f, .28f);
        main.maxParticles = 32;
        var emission = particles.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0, 24) });
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = .4f;
        var particleRenderer = effectObject.GetComponent<ParticleSystemRenderer>();
        var particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
        if (particleShader != null) particleRenderer.sharedMaterial = new Material(particleShader);
        particles.Play();
        Destroy(effectObject, 1.3f);
    }
}
