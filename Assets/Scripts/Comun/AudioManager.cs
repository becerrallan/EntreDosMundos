using UnityEngine;

// Gestor global de audio dual y efectos de sonido — Autor: Allan Becerra
/// <summary>
/// Gestor global de audio (DontDestroyOnLoad) con música ambiental dual que realiza
/// crossfade en tiempo real entre Mundo Real (cálido) y Mundo de los Ecos (etéreo),
/// además de efectos de sonido armónicos sintetizados automáticamente.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Volúmenes")]
    [Range(0f, 1f)]
    [SerializeField] private float sfxVolume = 0.65f;
    [Range(0f, 1f)]
    [SerializeField] private float musicVolume = 0.28f;
    [SerializeField] private float musicCrossfadeSpeed = 3.2f;

    [Header("Música Ambiental Dual (Opcional — si están vacías se sintetizan)")]
    [SerializeField] private AudioClip realWorldMusicClip;
    [SerializeField] private AudioClip echoWorldMusicClip;
    [SerializeField] private bool playMusicOnStart = true;

    [Header("Clips SFX Opcionales (si están vacíos se sintetizan automáticamente)")]
    [SerializeField] private AudioClip shiftToRealClip;
    [SerializeField] private AudioClip shiftToEchoClip;
    [SerializeField] private AudioClip shiftErrorClip;
    [SerializeField] private AudioClip pickupClip;
    [SerializeField] private AudioClip dropClip;
    [SerializeField] private AudioClip pedestalClip;
    [SerializeField] private AudioClip plateClip;
    [SerializeField] private AudioClip doorUnlockClip;
    [SerializeField] private AudioClip warpClip;
    [SerializeField] private AudioClip caughtClip;
    [SerializeField] private AudioClip victoryClip;
    [SerializeField] private AudioClip footstepClip;
    [SerializeField] private AudioClip uiHoverClip;
    [SerializeField] private AudioClip uiClickClip;

    private AudioSource _sfxSource;
    private AudioSource _realMusicSource;
    private AudioSource _echoMusicSource;
    private float _targetEchoMix;
    private float _currentEchoMix;
    private bool _hasInitializedWorld;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        _sfxSource = GetComponent<AudioSource>();
        if (_sfxSource == null)
        {
            _sfxSource = gameObject.AddComponent<AudioSource>();
        }
        _sfxSource.playOnAwake = false;
        _sfxSource.spatialBlend = 0f;

        _realMusicSource = CreateMusicSource("RealMusic");
        _echoMusicSource = CreateMusicSource("EchoMusic");

        GenerateFallbackClips();

        if (playMusicOnStart)
        {
            StartDualAmbientMusic();
        }
    }

    private AudioSource CreateMusicSource(string label)
    {
        AudioSource src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.loop = true;
        src.spatialBlend = 0f;
        src.volume = 0f;
        return src;
    }

    private void OnEnable()
    {
        WorldManager.OnWorldChanged += HandleWorldChanged;
        WorldManager.OnShiftBlocked += HandleShiftBlocked;
        PlayerInventory.OnAnyItemPickedUp += HandlePickup;
        PlayerInventory.OnAnyItemDropped += HandleDrop;
        GoalPedestal.OnAnyPedestalFilled += HandlePedestalFilled;
        LevelGoalManager.OnLevelGoalCompleted += HandleGoalCompleted;
        PressurePlate.OnAnyPlateStateChanged += HandlePlateChanged;
        LockedDoor.OnAnyLockedDoorOpened += HandleDoorUnlocked;
        WarpMirror.OnAnyWarpMirrorUsed += HandleWarpUsed;
        ShadowPatrol.OnPlayerCaughtByShadow += HandleCaught;
        PlayerController.OnPlayerFootstep += HandleFootstep;
    }

    private void OnDisable()
    {
        WorldManager.OnWorldChanged -= HandleWorldChanged;
        WorldManager.OnShiftBlocked -= HandleShiftBlocked;
        PlayerInventory.OnAnyItemPickedUp -= HandlePickup;
        PlayerInventory.OnAnyItemDropped -= HandleDrop;
        GoalPedestal.OnAnyPedestalFilled -= HandlePedestalFilled;
        LevelGoalManager.OnLevelGoalCompleted -= HandleGoalCompleted;
        PressurePlate.OnAnyPlateStateChanged -= HandlePlateChanged;
        LockedDoor.OnAnyLockedDoorOpened -= HandleDoorUnlocked;
        WarpMirror.OnAnyWarpMirrorUsed -= HandleWarpUsed;
        ShadowPatrol.OnPlayerCaughtByShadow -= HandleCaught;
        PlayerController.OnPlayerFootstep -= HandleFootstep;
    }

    private void Update()
    {
        if (_realMusicSource == null || _echoMusicSource == null)
        {
            return;
        }

        _currentEchoMix = Mathf.MoveTowards(_currentEchoMix, _targetEchoMix, Time.unscaledDeltaTime * musicCrossfadeSpeed);
        _realMusicSource.volume = musicVolume * (1f - _currentEchoMix);
        _echoMusicSource.volume = musicVolume * _currentEchoMix;
    }

    private void StartDualAmbientMusic()
    {
        if (realWorldMusicClip != null)
        {
            _realMusicSource.clip = realWorldMusicClip;
            _realMusicSource.volume = musicVolume;
            _realMusicSource.Play();
        }

        if (echoWorldMusicClip != null)
        {
            _echoMusicSource.clip = echoWorldMusicClip;
            _echoMusicSource.volume = 0f;
            _echoMusicSource.Play();
        }
    }

    public void PlaySfx(AudioClip clip, float volumeMultiplier = 1f, float pitch = 1f)
    {
        if (clip == null || _sfxSource == null)
        {
            return;
        }

        _sfxSource.pitch = pitch;
        _sfxSource.PlayOneShot(clip, sfxVolume * volumeMultiplier);
    }

    public void PlayUiHover() => PlaySfx(uiHoverClip, 0.35f, 1.1f);
    public void PlayUiClick() => PlaySfx(uiClickClip, 0.55f, 1f);

    private void HandleWorldChanged(WorldType world)
    {
        _targetEchoMix = world == WorldType.Echo ? 1f : 0f;

        if (!_hasInitializedWorld)
        {
            _hasInitializedWorld = true;
            _currentEchoMix = _targetEchoMix;
            return;
        }

        PlaySfx(world == WorldType.Real ? shiftToRealClip : shiftToEchoClip, 0.9f, 1f);
    }

    private void HandleShiftBlocked(ShiftBlockReason reason)
    {
        if (reason != ShiftBlockReason.Cooldown)
        {
            PlaySfx(shiftErrorClip, 0.85f, 1f);
        }
    }

    private void HandlePickup(CarryableItem item) => PlaySfx(pickupClip, 0.8f, 1.04f);
    private void HandleDrop(CarryableItem item) => PlaySfx(dropClip, 0.7f, 0.95f);
    private void HandlePedestalFilled(GoalPedestal pedestal) => PlaySfx(pedestalClip, 0.95f, 1f);
    private void HandleGoalCompleted(LevelGoalManager manager) => PlaySfx(victoryClip, 1f, 1f);
    private void HandlePlateChanged(bool pressed) => PlaySfx(plateClip, 0.8f, pressed ? 1.15f : 0.82f);
    private void HandleDoorUnlocked(string keyName) => PlaySfx(doorUnlockClip, 0.92f, 1f);
    private void HandleWarpUsed() => PlaySfx(warpClip, 0.9f, 1f);
    private void HandleCaught() => PlaySfx(caughtClip, 0.95f, 1f);
    private void HandleFootstep() => PlaySfx(footstepClip, 0.24f, Random.Range(0.92f, 1.1f));

    private void GenerateFallbackClips()
    {
        if (realWorldMusicClip == null)
            realWorldMusicClip = CreateAmbientPadLoop("Music_Real", new[] { 196.0f, 246.94f, 293.66f, 392.0f }, new[] { 293.66f, 329.63f, 392.0f, 440.0f }, 8.0f, 0.22f);
        if (echoWorldMusicClip == null)
            echoWorldMusicClip = CreateAmbientPadLoop("Music_Echo", new[] { 164.81f, 246.94f, 329.63f, 493.88f }, new[] { 493.88f, 587.33f, 659.25f, 739.99f }, 8.0f, 0.20f);

        if (shiftToRealClip == null) shiftToRealClip = CreateShimmerSweep("ShiftReal", 320f, 640f, 0.26f, 0.36f);
        if (shiftToEchoClip == null) shiftToEchoClip = CreateShimmerSweep("ShiftEcho", 660f, 290f, 0.28f, 0.36f);
        if (shiftErrorClip == null) shiftErrorClip = CreateErrorThud("ShiftError", 145f, 0.2f, 0.36f);
        if (pickupClip == null) pickupClip = CreateArpeggio("Pickup", new[] { 523.25f, 659.25f, 783.99f }, 0.18f, 0.32f);
        if (dropClip == null) dropClip = CreateShimmerSweep("Drop", 310f, 185f, 0.11f, 0.28f);
        if (pedestalClip == null) pedestalClip = CreateArpeggio("Pedestal", new[] { 392.0f, 493.88f, 587.33f, 783.99f }, 0.55f, 0.38f);
        if (plateClip == null) plateClip = CreateArpeggio("Plate", new[] { 330f, 495f }, 0.14f, 0.3f);
        if (doorUnlockClip == null) doorUnlockClip = CreateArpeggio("DoorUnlock", new[] { 392f, 523.25f, 659.25f, 783.99f }, 0.44f, 0.38f);
        if (warpClip == null) warpClip = CreateArpeggio("Warp", new[] { 440f, 659.25f, 880f, 1174.66f }, 0.34f, 0.32f);
        if (caughtClip == null) caughtClip = CreateErrorThud("Caught", 98f, 0.36f, 0.44f);
        if (victoryClip == null) victoryClip = CreateArpeggio("Victory", new[] { 392f, 493.88f, 587.33f, 783.99f, 987.77f, 1174.66f }, 1.05f, 0.38f);
        if (footstepClip == null) footstepClip = CreateShimmerSweep("Footstep", 155f, 90f, 0.045f, 0.2f);
        if (uiHoverClip == null) uiHoverClip = CreateShimmerSweep("UiHover", 620f, 740f, 0.05f, 0.2f);
        if (uiClickClip == null) uiClickClip = CreateShimmerSweep("UiClick", 480f, 660f, 0.08f, 0.28f);
    }

    private static AudioClip CreateAmbientPadLoop(string name, float[] padNotes, float[] harpNotes, float duration, float gain)
    {
        const int sampleRate = 22050;
        int sampleCount = Mathf.RoundToInt(sampleRate * duration);
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float tSec = (float)i / sampleRate;
            float loopPhase = (float)i / sampleCount;

            // Pad respiratorio suave con ciclos exactos para un loop sin cortes
            float breath = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * loopPhase * 2f);
            float pad = 0f;
            for (int n = 0; n < padNotes.Length; n++)
            {
                // Ajustar frecuencia a múltiplo entero del loop para transición 100% limpia
                float quantFreq = Mathf.Round(padNotes[n] * duration) / duration;
                pad += Mathf.Sin(2f * Mathf.PI * quantFreq * tSec) * (1f / padNotes.Length);
            }

            // Notas suaves de arpa espaciadas cada 2 segundos
            float noteSlot = (tSec % 2.0f) / 2.0f;
            int noteIdx = Mathf.FloorToInt(tSec / 2.0f) % harpNotes.Length;
            float harpEnv = Mathf.Exp(-noteSlot * 4.5f) * Mathf.Min(1f, noteSlot * 35f);
            float harp = Mathf.Sin(2f * Mathf.PI * harpNotes[noteIdx] * tSec) * harpEnv * 0.32f;

            samples[i] = (pad * breath * 0.68f + harp) * gain;
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateShimmerSweep(string name, float startFreq, float endFreq, float duration, float gain)
    {
        const int sampleRate = 22050;
        int sampleCount = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
        float[] samples = new float[sampleCount];
        float phase = 0f;
        float phase2 = 0f;

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float freq = Mathf.Lerp(startFreq, endFreq, t * t);
            phase += 2f * Mathf.PI * freq / sampleRate;
            phase2 += 2f * Mathf.PI * (freq * 1.5f) / sampleRate;
            float env = Mathf.Sin(t * Mathf.PI) * (1f - t * 0.25f);
            samples[i] = (Mathf.Sin(phase) * 0.72f + Mathf.Sin(phase2) * 0.28f) * env * gain;
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateErrorThud(string name, float freq, float duration, float gain)
    {
        const int sampleRate = 22050;
        int sampleCount = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
        float[] samples = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = (float)i / sampleCount;
            float tSec = (float)i / sampleRate;
            float env = Mathf.Exp(-t * 4.5f);
            float low = Mathf.Sin(2f * Mathf.PI * freq * tSec);
            float dissonant = Mathf.Sin(2f * Mathf.PI * (freq * 1.414f) * tSec) * 0.45f;
            samples[i] = (low + dissonant) * env * gain;
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private static AudioClip CreateArpeggio(string name, float[] notes, float duration, float gain)
    {
        const int sampleRate = 22050;
        int sampleCount = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
        float[] samples = new float[sampleCount];
        float stepDur = duration / Mathf.Max(1, notes.Length);

        for (int i = 0; i < sampleCount; i++)
        {
            float tSec = (float)i / sampleRate;
            float sum = 0f;
            for (int n = 0; n < notes.Length; n++)
            {
                float start = n * stepDur * 0.55f;
                if (tSec < start) continue;
                float localT = tSec - start;
                float env = Mathf.Exp(-localT * 6.0f) * Mathf.Min(1f, localT * 80f);
                sum += (Mathf.Sin(2f * Mathf.PI * notes[n] * localT) * 0.75f +
                        Mathf.Sin(2f * Mathf.PI * notes[n] * 2f * localT) * 0.25f) * env;
            }

            samples[i] = Mathf.Clamp(sum / Mathf.Sqrt(notes.Length) * gain, -0.95f, 0.95f);
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, sampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
