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
    Transform marker, label;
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
        transform.position = startPosition + Vector3.up * (.06f + Mathf.Sin(t) * .06f);
        transform.Rotate(Vector3.up, 38f * Time.deltaTime, Space.World);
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

        var lightGo = new GameObject("Luz Objeto - " + safeName);
        lightGo.transform.SetParent(transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.75f, 0f);
        var pt = lightGo.AddComponent<Light>();
        pt.type = LightType.Point;
        pt.color = color;
        pt.range = 4.2f;
        pt.intensity = 1.4f;
        marker = lightGo.transform;

        var labelObject = new GameObject("Nombre del objeto - " + safeName, typeof(TextMesh));
        label = labelObject.transform;
        label.SetParent(transform, false);
        label.localPosition = new Vector3(0, 2.0f, 0);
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
