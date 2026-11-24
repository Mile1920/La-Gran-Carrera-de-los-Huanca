using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

/// <summary>Local keyboard controller for a bicycle in Level 2 with realistic Flying Bicycle Kick 3D character and individual competitive stats.</summary>
public sealed class JugadorNivel2 : MonoBehaviour
{
    const string FlyingCharacterFbxPath = "Assets/Personajes/Flying Bicycle Kick.fbx";

    [SerializeField] int playerNumber = 1;
    [SerializeField] float moveSpeed = 16.5f;
    [SerializeField] float turnSpeed = 145f;
    [SerializeField] Transform visual;
    [SerializeField] GameObject characterPrefab;
    [SerializeField] AnimationClip characterClip;

    float bob;
    Transform rearWheel, frontWheel, pedals, handlebar;
    Transform characterRoot, characterHips;
    PlayableGraph playableGraph;
    AnimationClipPlayable clipPlayable;
    ParticleSystem dustTrail;
    float pedalPhase;
    float currentSpeed, speedMultiplier = 1f, speedBoostTime, gravityVelocity, hitCooldown;
    CharacterController body;

    // Estadísticas individuales del Nivel 2 (Heleuterio J1 vs Silverio J2)
    public int encargosRecolectados;
    public int tesorosEncontrados;
    public int intercambiosRealizados;
    public int productosMercadoUrgente;
    public int componentesMecanicosUrgente;
    public bool inputLockedByModal;

    public int PlayerNumber => playerNumber;
    public int CompetitorId => Mathf.Clamp(playerNumber - 1, 0, 1);
    public string CompetitorName => playerNumber == 1 ? "Heleuterio" : "Silverio";
    public Key InteractKey => playerNumber == 1 ? Key.E : Key.NumpadEnter;
    public bool HasSpeedBoost => speedBoostTime > 0f;

    public void Configure(int number, Transform bikeVisual, GameObject flyingPrefab = null, AnimationClip flyingClip = null)
    {
        playerNumber = number;
        visual = bikeVisual;
        if (flyingPrefab != null) characterPrefab = flyingPrefab;
        if (flyingClip != null) characterClip = flyingClip;
    }

    void Start()
    {
        var oldCollider = GetComponent<CapsuleCollider>();
        if (oldCollider != null) Destroy(oldCollider);
        body = GetComponent<CharacterController>();
        if (body == null) body = gameObject.AddComponent<CharacterController>();
        body.height = 2.6f;
        body.radius = .55f;
        body.center = new Vector3(0, 1.3f, 0);
        body.stepOffset = .35f;
        body.slopeLimit = 45f;
        foreach (var visualCollider in GetComponentsInChildren<Collider>())
            if (visualCollider != body) Destroy(visualCollider);

        if (visual == null)
            visual = transform.Find("Bicicleta y ciclista");
        if (visual == null) return;

        visual.localScale = Vector3.one * 1.45f;

        rearWheel = visual.Find("Rueda trasera");
        frontWheel = visual.Find("Rueda delantera");
        handlebar = visual.Find("Manubrio");
        pedals = visual.Find("Pedales animados");
        if (pedals == null) pedals = CreatePedals();

        SetupFlyingCharacter();
        EnsureBikeVisualEnhancements();
        CreateDustTrail();
    }

    void SetupFlyingCharacter()
    {
#if UNITY_EDITOR
        if (characterPrefab == null)
            characterPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(FlyingCharacterFbxPath);
        if (characterClip == null)
        {
            var assets = UnityEditor.AssetDatabase.LoadAllAssetsAtPath(FlyingCharacterFbxPath);
            foreach (var asset in assets)
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    characterClip = clip;
                    break;
                }
            }
        }
#endif
        var existingChar = visual.Find("Personaje Flying");
        if (existingChar != null)
        {
            characterRoot = existingChar;
        }
        else if (characterPrefab != null)
        {
            var instance = Instantiate(characterPrefab, visual);
            instance.name = "Personaje Flying";
            characterRoot = instance.transform;
            characterRoot.localPosition = new Vector3(0f, 0.55f, -0.1f);
            characterRoot.localRotation = Quaternion.identity;
            characterRoot.localScale = Vector3.one;
        }

        if (characterRoot == null) return;

        string[] oldParts = { "Poncho del ciclista", "Rostro", "Sombrero", "Franja de aguayo" };
        foreach (var partName in oldParts)
        {
            var old = visual.Find(partName);
            if (old != null) old.gameObject.SetActive(false);
        }

        foreach (var col in characterRoot.GetComponentsInChildren<Collider>())
            Destroy(col);

        Bounds bounds = default;
        bool hasBounds = false;
        foreach (var r in characterRoot.GetComponentsInChildren<Renderer>())
        {
            if (!hasBounds) { bounds = r.bounds; hasBounds = true; }
            else bounds.Encapsulate(r.bounds);
        }
        if (hasBounds && bounds.size.y > 0.05f)
        {
            float targetHeight = 2.15f;
            float factor = Mathf.Clamp(targetHeight / bounds.size.y, 0.2f, 6f);
            characterRoot.localScale = Vector3.one * factor;
        }

        Color subtleAccent = playerNumber == 1 ? new Color(.22f, .48f, .92f) : new Color(.92f, .28f, .22f);
        AndeanCharacterSystem.ApplyStylizedMaterials(characterRoot, CompetitorName, subtleAccent);

        foreach (var t in characterRoot.GetComponentsInChildren<Transform>())
        {
            if (characterHips == null && t.name.ToLowerInvariant().Contains("hips"))
            {
                characterHips = t;
                break;
            }
        }

        if (characterClip != null)
        {
            var animator = characterRoot.GetComponent<Animator>();
            if (animator == null) animator = characterRoot.gameObject.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            playableGraph = PlayableGraph.Create("FlyingBicycleKickGraph_P" + playerNumber);
            playableGraph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var output = AnimationPlayableOutput.Create(playableGraph, "Animation", animator);
            clipPlayable = AnimationClipPlayable.Create(playableGraph, characterClip);
            output.SetSourcePlayable(clipPlayable);
            playableGraph.Play();
        }
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (inputLockedByModal)
        {
            currentSpeed = 0f;
            return;
        }
        float forward = 0f, turn = 0f;
        if (playerNumber == 1)
        {
            if (keyboard.wKey.isPressed) forward += 1;
            if (keyboard.sKey.isPressed) forward -= 1;
            if (keyboard.aKey.isPressed) turn -= 1;
            if (keyboard.dKey.isPressed) turn += 1;
        }
        else
        {
            if (keyboard.upArrowKey.isPressed) forward += 1;
            if (keyboard.downArrowKey.isPressed) forward -= 1;
            if (keyboard.leftArrowKey.isPressed) turn -= 1;
            if (keyboard.rightArrowKey.isPressed) turn += 1;
        }
        float desiredSpeed = forward * moveSpeed * speedMultiplier;
        float response = Mathf.Abs(forward) < .01f ? 3.5f : (Mathf.Sign(desiredSpeed) != Mathf.Sign(currentSpeed) && Mathf.Abs(currentSpeed) > .1f ? 14f : 8.5f);
        currentSpeed = Mathf.MoveTowards(currentSpeed, desiredSpeed, response * Time.deltaTime);
        float steering = Mathf.Lerp(.42f, 1f, Mathf.Clamp01(Mathf.Abs(currentSpeed) / moveSpeed));
        transform.Rotate(0, turn * turnSpeed * steering * Time.deltaTime, 0);
        if (body != null && body.enabled)
        {
            if (body.isGrounded) gravityVelocity = -1.2f;
            else gravityVelocity -= 22f * Time.deltaTime;
            body.Move((transform.forward * currentSpeed + Vector3.up * gravityVelocity) * Time.deltaTime);
        }
        else transform.position += transform.forward * (currentSpeed * Time.deltaTime);

        // Límites del valle urbano y rural de Pucarani (evitando atravesar las colinas perimetrales)
        Vector3 pos = transform.position;
        transform.position = new Vector3(
            Mathf.Clamp(pos.x, -98f, 98f),
            Mathf.Clamp(pos.y, 0f, 1.2f),
            Mathf.Clamp(pos.z, -98f, 98f)
        );

        if (speedBoostTime > 0 && (speedBoostTime -= Time.deltaTime) <= 0) speedMultiplier = 1f;
        hitCooldown = Mathf.Max(0, hitCooldown - Time.deltaTime);

        float cadence = Mathf.Clamp01(Mathf.Abs(currentSpeed) / moveSpeed);
        if (visual != null)
        {
            bob += Time.deltaTime * (1.8f + cadence * 7.5f);
            visual.localRotation = Quaternion.Euler(0, 0, -turn * 9.5f + Mathf.Sin(bob) * (cadence > 0 ? 1.8f : .4f));
            if (handlebar != null)
                handlebar.localRotation = Quaternion.Euler(0, turn * 18f, 0);
            if (cadence > 0.02f)
            {
                float spin = currentSpeed * 95f * Time.deltaTime;
                if (rearWheel != null) rearWheel.Rotate(Vector3.right, spin, Space.Self);
                if (frontWheel != null) frontWheel.Rotate(Vector3.right, spin, Space.Self);
                pedalPhase += forward * 560f * Time.deltaTime;
            }
            if (pedals != null) pedals.localRotation = Quaternion.Euler(pedalPhase, 0, 0);
        }

        if (clipPlayable.IsValid() && characterClip != null && characterClip.length > 0.05f)
        {
            double animTime = clipPlayable.GetTime();
            if (animTime >= characterClip.length)
                clipPlayable.SetTime(animTime % characterClip.length);
            clipPlayable.SetSpeed(Mathf.Lerp(0.45f, 1.45f, cadence) * (speedBoostTime > 0 ? 1.3f : 1f));
        }

        if (dustTrail != null)
        {
            var emission = dustTrail.emission;
            emission.rateOverTime = Mathf.Abs(currentSpeed) > 1.8f ? (speedBoostTime > 0 ? 28f : 12f) : 0f;
        }

        if (playerNumber == 1 && AndeanAudioSystem.Instance != null)
        {
            bool isBraking = forward < 0f && currentSpeed > 1.5f;
            AndeanAudioSystem.Instance.UpdateBikeAcoustics(cadence, Mathf.Abs(forward) > 0.1f, isBraking, false, Time.deltaTime);
        }
    }

    void LateUpdate()
    {
        if (characterRoot != null && characterHips != null && visual != null)
        {
            Vector3 seatAnchor = visual.TransformPoint(new Vector3(0f, 1.50f, -0.08f));
            Vector3 delta = seatAnchor - characterHips.position;
            characterRoot.position += delta;
        }
    }

    public void ApplySpeedBoost(float multiplier, float seconds)
    {
        speedMultiplier = Mathf.Max(speedMultiplier, multiplier);
        speedBoostTime = Mathf.Max(speedBoostTime, seconds);
    }

    public bool HitObstacle()
    {
        if (hitCooldown > 0) return false;
        hitCooldown = 1.8f;
        currentSpeed *= -.32f;
        return true;
    }

    void EnsureBikeVisualEnhancements()
    {
        if (visual == null) return;
        var oldFrame = visual.Find("Cuadro");
        if (oldFrame != null && oldFrame.childCount == 0)
        {
            Color frameColor = playerNumber == 1 ? new Color(0.14f, 0.52f, 0.96f) : new Color(0.92f, 0.22f, 0.18f);
            Color accentColor = playerNumber == 1 ? new Color(1.0f, 0.82f, 0.18f) : new Color(0.18f, 0.88f, 0.75f);
            var charRoot = visual.Find("Personaje Flying");
            if (charRoot != null) charRoot.SetParent(transform, false);

            Destroy(visual.gameObject);
            visual = MountainBikeBuilder.BuildDetailedMtb(transform, "Bicicleta y ciclista", frameColor, accentColor);
            visual.localScale = Vector3.one * 1.45f;
            rearWheel = visual.Find("Rueda trasera");
            frontWheel = visual.Find("Rueda delantera");
            handlebar = visual.Find("Manubrio");
            pedals = visual.Find("Pedales animados");

            if (charRoot != null)
            {
                charRoot.SetParent(visual, false);
                characterRoot = charRoot;
            }
        }
        else if (visual.Find("Faro delantero") == null)
        {
            var shader = RealisticEnvironmentGenerator.LitShader;
            Color warmLight = new Color(1f, .88f, .62f);
            var lampMat = new Material(shader) { color = warmLight };
            if (lampMat.HasProperty("_EmissionColor"))
            {
                lampMat.EnableKeyword("_EMISSION");
                lampMat.SetColor("_EmissionColor", warmLight * 1.8f);
            }
            var lamp = CreatePart(visual, PrimitiveType.Sphere, "Faro delantero", new Vector3(0, 1.18f, 1.12f), new Vector3(.16f, .16f, .14f), lampMat);
            var lightGo = new GameObject("Luz faro");
            lightGo.transform.SetParent(lamp, false);
            lightGo.transform.localPosition = new Vector3(0, 0, .2f);
            var point = lightGo.AddComponent<Light>();
            point.type = LightType.Point;
            point.range = 7.5f;
            point.intensity = 1.2f;
            point.color = warmLight;
        }
    }

    void CreateDustTrail()
    {
        var dustObj = new GameObject("Estela de polvo");
        dustObj.transform.SetParent(transform, false);
        dustObj.transform.localPosition = new Vector3(0, .15f, -1.05f);
        dustTrail = dustObj.AddComponent<ParticleSystem>();
        var main = dustTrail.main;
        main.startLifetime = 0.6f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.36f);
        main.startColor = new Color(.68f, .54f, .38f, .45f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 60;
        var emission = dustTrail.emission;
        emission.rateOverTime = 0f;
        var shape = dustTrail.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.18f;
        var renderer = dustObj.GetComponent<ParticleSystemRenderer>();
        var particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
        if (particleShader != null) renderer.sharedMaterial = new Material(particleShader);
    }

    Transform CreatePedals()
    {
        var root = new GameObject("Pedales animados").transform;
        root.SetParent(visual, false);
        root.localPosition = new Vector3(0, .95f, 0);
        var material = new Material(RealisticEnvironmentGenerator.LitShader) { color = new Color(.25f, .25f, .25f) };
        CreatePart(root, PrimitiveType.Cube, "Biela izquierda", new Vector3(0, -.32f, 0), new Vector3(.08f, .62f, .08f), material);
        CreatePart(root, PrimitiveType.Cube, "Biela derecha", new Vector3(0, .32f, 0), new Vector3(.08f, .62f, .08f), material);
        CreatePart(root, PrimitiveType.Cube, "Pedal izquierdo", new Vector3(0, -.62f, .18f), new Vector3(.30f, .08f, .16f), material);
        CreatePart(root, PrimitiveType.Cube, "Pedal derecho", new Vector3(0, .62f, -.18f), new Vector3(.30f, .08f, .16f), material);
        return root;
    }

    static Transform CreatePart(Transform parent, PrimitiveType type, string partName, Vector3 position, Vector3 scale, Material material, Vector3 rotation = default)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = partName;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = scale;
        part.transform.localEulerAngles = rotation;
        part.GetComponent<Renderer>().sharedMaterial = material;
        var collider = part.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        return part.transform;
    }

    void OnDestroy()
    {
        if (playableGraph.IsValid())
            playableGraph.Destroy();
    }
}
