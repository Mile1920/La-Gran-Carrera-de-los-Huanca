using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Controlador local de bicicleta en el Nivel 2 con modelo MTB 3D detallado y personaje Humanoid oficial (Heleuterio / Silverio).</summary>
public sealed class JugadorNivel2 : MonoBehaviour
{
    [SerializeField] int playerNumber = 1;
    [SerializeField] float moveSpeed = 16.5f;
    [SerializeField] float turnSpeed = 145f;
    [SerializeField] Transform visual;
    [SerializeField] GameObject characterPrefab;
    [SerializeField] AnimationClip characterClip;

    float bob;
    Transform rearWheel, frontWheel, pedals, handlebar;
    Transform characterRoot, characterHips;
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

        EnsureBikeVisualEnhancements();
        visual.localScale = Vector3.one * 1.45f;

        rearWheel = visual.Find("Rueda trasera");
        frontWheel = visual.Find("Rueda delantera");
        handlebar = visual.Find("Manubrio");
        pedals = visual.Find("Pedales animados");

        SetupCyclistCharacter();
        CreateDustTrail();
    }

    static void SafeDestroy(Object obj)
    {
        if (obj == null) return;
        if (Application.isPlaying) Destroy(obj);
        else DestroyImmediate(obj);
    }

    void SetupCyclistCharacter()
    {
        var legacyChar = visual.Find("Personaje Flying");
        if (legacyChar != null) SafeDestroy(legacyChar.gameObject);

        string[] oldParts = { "Poncho del ciclista", "Rostro", "Sombrero", "Franja de aguayo" };
        foreach (var partName in oldParts)
        {
            var old = visual.Find(partName);
            if (old != null) SafeDestroy(old.gameObject);
        }

        var existingChar = visual.Find("Personaje Ciclista");
        float targetWorldHeight = 1.78f * 1.45f;

        if (existingChar != null)
        {
            characterRoot = existingChar;
            characterRoot.localPosition = new Vector3(0f, 0.25f, -0.22f);
            characterRoot.localRotation = Quaternion.identity;
            foreach (var col in characterRoot.GetComponentsInChildren<Collider>(true)) SafeDestroy(col);
            RealisticEnvironmentGenerator.NormalizeCharacterHeight(characterRoot, targetWorldHeight);
            var anim = characterRoot.GetComponent<Animator>();
            if (anim != null)
            {
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            AndeanCharacterSystem.SetAnimationState(characterRoot, AndeanCharacterSystem.CharacterAnimState.Cycle, 1f);
        }
        else
        {
            var spawned = AndeanCharacterSystem.SpawnPlayerPrefab(
                visual, CompetitorId, targetWorldHeight, AndeanCharacterSystem.CharacterAnimState.Cycle);
            if (spawned != null)
            {
                spawned.name = "Personaje Ciclista";
                characterRoot = spawned.transform;
                characterRoot.localPosition = new Vector3(0f, 0.25f, -0.22f);
                characterRoot.localRotation = Quaternion.identity;
            }
        }

        if (characterRoot == null) return;

        characterHips = null;
        foreach (var t in characterRoot.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.ToLowerInvariant().Contains("hips"))
            {
                characterHips = t;
                break;
            }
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

        if (characterRoot != null)
        {
            float animSpd = Mathf.Lerp(0.35f, 1.55f, cadence) * (speedBoostTime > 0 ? 1.3f : 1f);
            AndeanCharacterSystem.SetAnimationState(characterRoot, AndeanCharacterSystem.CharacterAnimState.Cycle, animSpd);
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
            Vector3 seatAnchor = visual.TransformPoint(new Vector3(0f, 0.96f, -0.26f));
            Vector3 delta = seatAnchor - characterHips.position;
            characterRoot.position += delta;
        }
    }

#if UNITY_EDITOR
    public void EditorEnsureRiderSetup()
    {
        if (visual == null) visual = transform.Find("Bicicleta y ciclista");
        if (visual == null) return;
        EnsureBikeVisualEnhancements();
        visual.localScale = Vector3.one * 1.45f;
        rearWheel = visual.Find("Rueda trasera");
        frontWheel = visual.Find("Rueda delantera");
        handlebar = visual.Find("Manubrio");
        pedals = visual.Find("Pedales animados");
        SetupCyclistCharacter();
    }

    public Transform GetBikeVisual() => visual;
    public Transform GetCharacterRoot() => characterRoot;
#endif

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
        var oldBar = visual.Find("Barra del cuadro");
        var frameMf = oldFrame != null ? oldFrame.GetComponent<MeshFilter>() : null;
        bool isLegacyCubeBike = oldBar != null || (frameMf != null && frameMf.sharedMesh != null && frameMf.sharedMesh.vertexCount < 64);
        if (isLegacyCubeBike)
        {
            Color frameColor = playerNumber == 1 ? new Color(0.14f, 0.48f, 0.94f) : new Color(0.90f, 0.20f, 0.16f);
            Color accentColor = playerNumber == 1 ? new Color(0.98f, 0.78f, 0.16f) : new Color(0.14f, 0.86f, 0.80f);
            var charRoot = visual.Find("Personaje Ciclista");
            if (charRoot != null) charRoot.SetParent(transform, false);

            SafeDestroy(visual.gameObject);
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
}
