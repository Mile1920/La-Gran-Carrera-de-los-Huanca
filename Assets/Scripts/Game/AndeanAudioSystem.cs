using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Sistema integral de sonido, música y efectos sonoros de la bicicleta (pedaleo, frenos, viento)
/// y melodías de ambientación andina para dar inmersión a cada nivel.
/// </summary>
public sealed class AndeanAudioSystem : MonoBehaviour
{
    public static AndeanAudioSystem Instance { get; private set; }

    AudioSource musicSource;
    AudioSource windSource;
    AudioSource pedalSource;
    AudioSource sfxSource;

    AudioClip windLoopClip;
    AudioClip pedalClickClip;
    AudioClip brakeScreechClip;
    AudioClip coinChimeClip;
    AudioClip jumpWhooshClip;
    AudioClip hitCrashClip;
    AudioClip successFanfareClip;
    AudioClip bikeBellClip;
    AudioClip andeanMelodyClip;
    AudioClip mainSoundtrackClip;
    AudioClip[] instrumentNoteClips = new AudioClip[4]; // 0=Zampoña, 1=Quena, 2=Charango, 3=Bombo

    float pedalTimer;
    float brakeCooldown;

    public float MasterVolume { get; private set; } = 0.8f;
    public float MusicVolume { get; private set; } = 0.75f;
    public float SfxVolume { get; private set; } = 0.85f;

    public void SetMasterVolume(float vol)
    {
        MasterVolume = Mathf.Clamp01(vol);
        AudioListener.volume = MasterVolume;
        PlayerPrefs.SetFloat("volumen_juego", MasterVolume);
        ApplyVolumes();
    }

    public void SetMusicVolume(float vol)
    {
        MusicVolume = Mathf.Clamp01(vol);
        PlayerPrefs.SetFloat("volumen_musica", MusicVolume);
        ApplyVolumes();
    }

    public void SetSfxVolume(float vol)
    {
        SfxVolume = Mathf.Clamp01(vol);
        PlayerPrefs.SetFloat("volumen_sfx", SfxVolume);
        ApplyVolumes();
    }

    public void ApplyVolumes()
    {
        if (musicSource != null) musicSource.volume = 0.36f * MusicVolume;
        if (windSource != null) windSource.volume = windSource.isPlaying ? 0.10f * SfxVolume : 0f;
        if (pedalSource != null) pedalSource.volume = 0.35f * SfxVolume;
        if (sfxSource != null) sfxSource.volume = 0.65f * SfxVolume;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoEnsureAudioOnStartup()
    {
        EnsureInstance();
    }

    public static AndeanAudioSystem EnsureInstance()
    {
        if (Instance != null) return Instance;
        var existing = FindAnyObjectByType<AndeanAudioSystem>();
        if (existing != null)
        {
            Instance = existing;
            return Instance;
        }
        var go = new GameObject("Sistema_Audio_Andino");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<AndeanAudioSystem>();
        return Instance;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;

        GenerateProceduralAudioClips();
        SetupAudioSources();
    }

    void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SynchronizeSceneAudio(scene);
    }

    AudioClip ResolveMainSoundtrackClip()
    {
        if (mainSoundtrackClip != null && mainSoundtrackClip != andeanMelodyClip)
            return mainSoundtrackClip;

        var fromResources = Resources.Load<AudioClip>("Audio/Caporales Alegre");
        if (fromResources != null)
        {
            mainSoundtrackClip = fromResources;
            return mainSoundtrackClip;
        }

        foreach (var src in FindObjectsByType<AudioSource>(FindObjectsInactive.Include))
        {
            if (src == null || src.gameObject == gameObject || src.clip == null) continue;
            if (src.gameObject.name == "Audio"
                || src.clip.name.IndexOf("Caporales", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                mainSoundtrackClip = src.clip;
                return mainSoundtrackClip;
            }
        }

#if UNITY_EDITOR
        var fromEditor = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Caporales Alegre.mp3");
        if (fromEditor != null)
        {
            mainSoundtrackClip = fromEditor;
            return mainSoundtrackClip;
        }
#endif

        if (mainSoundtrackClip == null)
            mainSoundtrackClip = andeanMelodyClip;
        return mainSoundtrackClip;
    }

    void SynchronizeSceneAudio(Scene scene)
    {
        AudioClip targetClip = ResolveMainSoundtrackClip();

        // Silenciar/deshabilitar fuentes duplicadas de música en escenas (ej. "Audio" en Menu.unity)
        foreach (var src in FindObjectsByType<AudioSource>(FindObjectsInactive.Include))
        {
            if (src == null || src.gameObject == gameObject) continue;
            bool isSceneMusic = src.gameObject.name == "Audio"
                || (targetClip != null && src.clip == targetClip)
                || (src.clip != null && src.clip.name.IndexOf("Caporales", System.StringComparison.OrdinalIgnoreCase) >= 0);
            if (isSceneMusic)
            {
                if (src.isPlaying) src.Stop();
                src.mute = true;
                src.playOnAwake = false;
                src.enabled = false;
            }
        }

        if (musicSource != null)
        {
            if (targetClip != null && musicSource.clip != targetClip)
            {
                musicSource.clip = targetClip;
                musicSource.loop = true;
                musicSource.Play();
            }
            else if (!musicSource.isPlaying && musicSource.clip != null)
            {
                musicSource.loop = true;
                musicSource.Play();
            }
        }

        if (FindAnyObjectByType<AudioListener>() == null)
        {
            var listenerGo = new GameObject("AudioListener_Escena");
            listenerGo.AddComponent<AudioListener>();
            if (scene.IsValid() && scene.isLoaded)
                SceneManager.MoveGameObjectToScene(listenerGo, scene);
        }

        string lower = (scene.name ?? string.Empty).ToLowerInvariant();
        if (lower == "menu" || lower == "opciones" || lower == "nivel 3" || lower == "nivel3" || lower == "samplescene")
        {
            StopBikeLoopSounds();
        }

        AudioListener.volume = MasterVolume;
        ApplyVolumes();
    }

    void GenerateProceduralAudioClips()
    {
        windLoopClip = CreateWindClip(4.0f);
        pedalClickClip = CreatePedalChainClip();
        brakeScreechClip = CreateBrakeClip();
        coinChimeClip = CreateCoinClip();
        jumpWhooshClip = CreateJumpClip();
        hitCrashClip = CreateHitClip();
        successFanfareClip = CreateSuccessFanfareClip();
        bikeBellClip = CreateBikeBellClip();
        andeanMelodyClip = CreateAndeanMelodyLoopClip(12.0f);
        instrumentNoteClips[0] = CreateAndeanInstrumentClip("Zampona_Mi5", 659.25f, 0.38f, 0);
        instrumentNoteClips[1] = CreateAndeanInstrumentClip("Quena_Sol4", 392.00f, 0.38f, 1);
        instrumentNoteClips[2] = CreateAndeanInstrumentClip("Charango_La4", 440.00f, 0.36f, 2);
        instrumentNoteClips[3] = CreateAndeanInstrumentClip("Bombo_Re3", 110.00f, 0.36f, 3);
    }

    void SetupAudioSources()
    {
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.spatialBlend = 0f;
        musicSource.volume = 0.27f;
        musicSource.clip = ResolveMainSoundtrackClip();
        musicSource.Play();

        windSource = gameObject.AddComponent<AudioSource>();
        windSource.clip = windLoopClip;
        windSource.loop = true;
        windSource.spatialBlend = 0f;
        windSource.volume = 0f;
        windSource.playOnAwake = false;

        pedalSource = gameObject.AddComponent<AudioSource>();
        pedalSource.spatialBlend = 0f;
        pedalSource.volume = 0.32f;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.spatialBlend = 0f;
        sfxSource.volume = 0.55f;

        MasterVolume = PlayerPrefs.GetFloat("volumen_juego", 0.8f);
        MusicVolume = PlayerPrefs.GetFloat("volumen_musica", 0.75f);
        SfxVolume = PlayerPrefs.GetFloat("volumen_sfx", 0.85f);
        AudioListener.volume = MasterVolume;
        SynchronizeSceneAudio(SceneManager.GetActiveScene());
    }

    /// <summary>
    /// Actualiza en cada frame los sonidos dinámicos de la bicicleta: pedaleo, viento y frenos.
    /// </summary>
    public void UpdateBikeAcoustics(float normalizedSpeed, bool isPedaling, bool isBraking, bool isAirborne, float dt)
    {
        normalizedSpeed = Mathf.Clamp01(normalizedSpeed);
        brakeCooldown = Mathf.Max(0f, brakeCooldown - dt);

        // 1. Sonido de Viento del Altiplano (aumenta con la velocidad y la altura de salto)
        if (windSource != null)
        {
            if (normalizedSpeed > 0.05f || isAirborne)
            {
                float targetWindVol = (Mathf.Lerp(0.04f, 0.32f, normalizedSpeed) + (isAirborne ? 0.12f : 0f)) * SfxVolume;
                windSource.volume = Mathf.Lerp(windSource.volume, targetWindVol, dt * 5f);
                windSource.pitch = Mathf.Lerp(0.82f, 1.45f, normalizedSpeed) + (isAirborne ? 0.2f : 0f);
                if (!windSource.isPlaying) windSource.Play();
            }
            else
            {
                windSource.volume = Mathf.Lerp(windSource.volume, 0f, dt * 8f);
                if (windSource.volume <= 0.005f && windSource.isPlaying)
                {
                    windSource.volume = 0f;
                    windSource.Stop();
                }
            }
        }

        // 2. Sonido rítmico de Pedaleo y Cadena de la bicicleta
        if (normalizedSpeed > 0.05f && !isAirborne)
        {
            float stepInterval = Mathf.Lerp(0.28f, 0.085f, normalizedSpeed);
            pedalTimer -= dt;
            if (pedalTimer <= 0f)
            {
                pedalTimer = stepInterval;
                if (pedalSource != null && pedalClickClip != null)
                {
                    pedalSource.pitch = Mathf.Lerp(0.88f, 1.32f, normalizedSpeed) * (isPedaling ? 1.08f : 0.94f);
                    float vol = isPedaling ? 0.36f : 0.18f;
                    pedalSource.PlayOneShot(pedalClickClip, vol);
                }
            }
        }

        // 3. Sonido de Frenos de la bicicleta
        if (isBraking && normalizedSpeed > 0.15f && !isAirborne && brakeCooldown <= 0f)
        {
            brakeCooldown = 0.42f;
            PlayBrakeSound();
        }
    }

    public void StopBikeLoopSounds()
    {
        if (windSource != null)
        {
            windSource.volume = 0f;
            if (windSource.isPlaying) windSource.Stop();
        }
    }

    public void PlayBrakeSound()
    {
        if (sfxSource != null && brakeScreechClip != null)
            sfxSource.PlayOneShot(brakeScreechClip, 0.45f);
    }

    public void PlayCoinSound()
    {
        if (sfxSource != null && coinChimeClip != null)
            sfxSource.PlayOneShot(coinChimeClip, 0.65f);
    }

    public void PlayJumpSound()
    {
        if (sfxSource != null && jumpWhooshClip != null)
            sfxSource.PlayOneShot(jumpWhooshClip, 0.65f);
    }

    public void PlayHitSound()
    {
        if (sfxSource != null && hitCrashClip != null)
            sfxSource.PlayOneShot(hitCrashClip, 0.75f);
    }

    public void PlaySuccessSound()
    {
        if (sfxSource != null && successFanfareClip != null)
            sfxSource.PlayOneShot(successFanfareClip, 0.72f);
    }

    public void PlayBikeBell()
    {
        if (sfxSource != null && bikeBellClip != null)
            sfxSource.PlayOneShot(bikeBellClip, 0.65f);
    }

    public void PlayMenuClick() => PlayBikeBell();
    public void PlayCollectCoin() => PlayCoinSound();
    public void PlaySuccessChime() => PlaySuccessSound();
    public void PlayVictoryFanfare() => PlaySuccessSound();

    /// <summary>
    /// Reproduce una nota instrumental andina diferenciada (0=Zampoña, 1=Quena, 2=Charango, 3=Bombo Legüero)
    /// para los minijuegos de memoria musical ("El Eco de los Andes") y ritmo ("¡Que Viva la Fiesta!").
    /// </summary>
    public void PlayAndeanInstrumentNote(int instrumentIndex)
    {
        if (sfxSource == null || instrumentNoteClips == null || instrumentNoteClips.Length == 0) return;
        int idx = Mathf.Clamp(instrumentIndex, 0, instrumentNoteClips.Length - 1);
        if (instrumentNoteClips[idx] != null)
        {
            sfxSource.PlayOneShot(instrumentNoteClips[idx], 0.78f);
        }
    }

    static AudioClip CreateAndeanInstrumentClip(string name, float freq, float duration, int timbreType)
    {
        int sampleRate = 22050;
        int samples = Mathf.CeilToInt(sampleRate * duration);
        var data = new float[samples];
        var rng = new System.Random(505 + timbreType * 31);

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)sampleRate;
            float norm = i / (float)samples;
            float s = 0f;

            if (timbreType == 0) // Zampoña (soplo armónico cálido)
            {
                float env = Mathf.Sin(norm * Mathf.PI) * Mathf.Exp(-norm * 1.4f);
                float breath = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.08f;
                s = (Mathf.Sin(2f * Mathf.PI * freq * t) * 0.62f + Mathf.Sin(6f * Mathf.PI * freq * t) * 0.18f + breath) * env;
            }
            else if (timbreType == 1) // Quena (vibrato expresivo)
            {
                float env = Mathf.Sin(norm * Mathf.PI);
                float vib = Mathf.Sin(2f * Mathf.PI * 6f * t) * 4.5f;
                s = (Mathf.Sin(2f * Mathf.PI * (freq + vib) * t) * 0.58f + Mathf.Sin(4f * Mathf.PI * (freq + vib) * t) * 0.24f) * env;
            }
            else if (timbreType == 2) // Charango (cuerda pulsada brillante)
            {
                float env = Mathf.Exp(-t * 8.5f);
                s = (Mathf.Sin(2f * Mathf.PI * freq * t) * 0.55f +
                     Mathf.Sin(4f * Mathf.PI * freq * t) * 0.30f +
                     Mathf.Sin(6f * Mathf.PI * freq * t) * 0.15f) * env;
            }
            else // Bombo Legüero (percusión grave de cuero y aro de madera)
            {
                float env = Mathf.Exp(-t * 11f);
                float pitchDrop = Mathf.Lerp(freq * 1.35f, freq * 0.68f, norm);
                float rimClick = t < 0.025f ? (float)(rng.NextDouble() * 2.0 - 1.0) * 0.35f : 0f;
                s = (Mathf.Sin(2f * Mathf.PI * pitchDrop * t) * 0.78f + rimClick) * env;
            }
            data[i] = Mathf.Clamp(s, -0.92f, 0.92f);
        }

        var clip = AudioClip.Create(name, samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip CreateWindClip(float duration)
    {
        int sampleRate = 22050;
        int samples = Mathf.CeilToInt(sampleRate * duration);
        var data = new float[samples];
        float lp1 = 0f, lp2 = 0f;
        var rng = new System.Random(101);

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)sampleRate;
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            float mod = 0.08f + 0.05f * Mathf.Sin(t * Mathf.PI * 0.5f);
            lp1 += mod * (white - lp1);
            lp2 += mod * (lp1 - lp2);
            // Quena/zampoña airy harmonic undertone in the wind
            float whistle = Mathf.Sin(2f * Mathf.PI * 293.66f * t) * 0.04f * (0.5f + 0.5f * Mathf.Sin(t * 1.8f));
            data[i] = Mathf.Clamp(lp2 * 2.4f + whistle, -0.9f, 0.9f);
        }

        var clip = AudioClip.Create("VientoAndinoLoop", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip CreatePedalChainClip()
    {
        int sampleRate = 22050;
        int samples = Mathf.CeilToInt(sampleRate * 0.065f);
        var data = new float[samples];
        var rng = new System.Random(202);

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)samples;
            float env = Mathf.Exp(-t * 18f);
            float click = Mathf.Sin(2f * Mathf.PI * 1150f * (i / (float)sampleRate)) * 0.55f;
            float gear = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.45f;
            data[i] = (click + gear) * env;
        }

        var clip = AudioClip.Create("PedaleoCadena", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip CreateBrakeClip()
    {
        int sampleRate = 22050;
        int samples = Mathf.CeilToInt(sampleRate * 0.32f);
        var data = new float[samples];
        var rng = new System.Random(303);

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)sampleRate;
            float norm = i / (float)samples;
            float env = Mathf.Sin(norm * Mathf.PI) * (1f - norm * 0.4f);
            float freq = Mathf.Lerp(1650f, 1180f, norm);
            float squeak = Mathf.Sin(2f * Mathf.PI * freq * t + Mathf.Sin(t * 90f) * 1.5f) * 0.35f;
            float friction = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.28f;
            data[i] = (squeak + friction) * env;
        }

        var clip = AudioClip.Create("FrenoBicicleta", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip CreateCoinClip()
    {
        int sampleRate = 22050;
        int samples = Mathf.CeilToInt(sampleRate * 0.28f);
        var data = new float[samples];

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)sampleRate;
            float freq = t < 0.08f ? 987.77f : 1318.51f; // B5 -> E6
            float env = Mathf.Exp(-t * 10f);
            data[i] = (Mathf.Sin(2f * Mathf.PI * freq * t) * 0.65f + Mathf.Sin(4f * Mathf.PI * freq * t) * 0.2f) * env;
        }

        var clip = AudioClip.Create("MonedaSonido", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip CreateJumpClip()
    {
        int sampleRate = 22050;
        int samples = Mathf.CeilToInt(sampleRate * 0.42f);
        var data = new float[samples];

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)sampleRate;
            float norm = i / (float)samples;
            float freq = Mathf.Lerp(260f, 880f, norm * norm);
            float env = Mathf.Sin(norm * Mathf.PI);
            data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.6f * env;
        }

        var clip = AudioClip.Create("SaltoRampa", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip CreateHitClip()
    {
        int sampleRate = 22050;
        int samples = Mathf.CeilToInt(sampleRate * 0.36f);
        var data = new float[samples];
        var rng = new System.Random(404);

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)sampleRate;
            float env = Mathf.Exp(-t * 9.5f);
            float thud = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(150f, 52f, t / 0.36f) * t) * 0.65f;
            float crunch = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.45f;
            data[i] = (thud + crunch) * env;
        }

        var clip = AudioClip.Create("ChoqueRoca", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip CreateSuccessFanfareClip()
    {
        int sampleRate = 22050;
        int samples = Mathf.CeilToInt(sampleRate * 0.65f);
        var data = new float[samples];
        float[] notes = { 440f, 523.25f, 659.25f, 880f }; // A minor / C major Andean chord arpeggio

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)sampleRate;
            int idx = Mathf.Clamp((int)(t / 0.14f), 0, notes.Length - 1);
            float freq = notes[idx];
            float localT = t - idx * 0.14f;
            float env = Mathf.Exp(-localT * 6.5f);
            data[i] = (Mathf.Sin(2f * Mathf.PI * freq * t) * 0.55f + Mathf.Sin(4f * Mathf.PI * freq * t) * 0.25f) * env;
        }

        var clip = AudioClip.Create("FanfarriaExito", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip CreateBikeBellClip()
    {
        int sampleRate = 22050;
        int samples = Mathf.CeilToInt(sampleRate * 0.48f);
        var data = new float[samples];

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)sampleRate;
            float ringMod = (t < 0.18f || (t > 0.22f && t < 0.44f)) ? 1f : 0.25f;
            float env = Mathf.Exp(-t * 5.2f) * ringMod;
            float bell = Mathf.Sin(2f * Mathf.PI * 1760f * t) * 0.55f + Mathf.Sin(2f * Mathf.PI * 2637f * t) * 0.35f;
            data[i] = bell * env;
        }

        var clip = AudioClip.Create("TimbreBicicleta", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    /// <summary>
    /// Sintetiza una melodía instrumental andina (quena/zampoña pentatónica + bombo legüero) como respaldo musical.
    /// </summary>
    static AudioClip CreateAndeanMelodyLoopClip(float duration)
    {
        int sampleRate = 22050;
        int samples = Mathf.CeilToInt(sampleRate * duration);
        var data = new float[samples];
        // Escala pentatónica andina (La menor: E4, G4, A4, C5, D5, E5, G5, A5)
        float[] melody =
        {
            440.00f, 523.25f, 659.25f, 659.25f, 587.33f, 523.25f, 440.00f, 392.00f,
            329.63f, 392.00f, 440.00f, 523.25f, 587.33f, 523.25f, 440.00f, 440.00f
        };
        float stepDur = duration / melody.Length;

        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)sampleRate;
            int step = Mathf.Clamp((int)(t / stepDur), 0, melody.Length - 1);
            float localT = t - step * stepDur;
            float freq = melody[step];

            // Quena con vibrato suave
            float vibrato = Mathf.Sin(2f * Mathf.PI * 5.5f * t) * 3.2f;
            float quenaEnv = Mathf.Sin(Mathf.Clamp01(localT / stepDur) * Mathf.PI);
            float quena = (Mathf.Sin(2f * Mathf.PI * (freq + vibrato) * t) * 0.38f +
                           Mathf.Sin(4f * Mathf.PI * (freq + vibrato) * t) * 0.14f) * quenaEnv;

            // Bombo legüero andino cada medio tiempo
            float beatT = t % (stepDur * 0.5f);
            float bombo = Mathf.Sin(2f * Mathf.PI * 68f * beatT) * Mathf.Exp(-beatT * 14f) * 0.35f;

            data[i] = Mathf.Clamp(quena + bombo, -0.85f, 0.85f);
        }

        var clip = AudioClip.Create("MelodiaAndinaLoop", samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
