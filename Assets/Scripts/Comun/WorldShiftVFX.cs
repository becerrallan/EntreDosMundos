using UnityEngine;

// Efectos de onda y partículas al cambiar de mundo o recoger objetos — Autor: Allan Becerra
/// <summary>
/// Efecto visual de onda expansiva y ráfaga de partículas al cambiar entre dimensiones,
/// al intentar un cambio bloqueado o al usar un espejo/pedestal.
/// </summary>
public class WorldShiftVFX : MonoBehaviour
{
    [Header("Onda Expansiva")]
    [SerializeField] private SpriteRenderer ringRenderer;
    [SerializeField] private float expandDuration = 0.34f;
    [SerializeField] private float maxRingScale = 4.2f;

    [Header("Colores")]
    [SerializeField] private Color realShiftColor = new Color(1f, 0.82f, 0.36f, 0.85f);
    [SerializeField] private Color echoShiftColor = new Color(0.3f, 0.92f, 1f, 0.85f);
    [SerializeField] private Color blockedColor = new Color(1f, 0.22f, 0.28f, 0.9f);

    [Header("Partículas de Ráfaga")]
    [SerializeField] private ParticleSystem burstParticles;

    private float _timer;
    private float _targetScale;
    private Color _activeColor;
    private bool _hasInitializedWorld;

    private void Awake()
    {
        if (ringRenderer != null)
        {
            ringRenderer.enabled = false;
        }
    }

    private void OnEnable()
    {
        WorldManager.OnWorldChanged += HandleWorldChanged;
        WorldManager.OnShiftBlocked += HandleShiftBlocked;
        WarpMirror.OnAnyWarpMirrorUsed += HandleWarp;
        PlayerInventory.OnAnyItemPickedUp += HandlePickup;
        GoalPedestal.OnAnyPedestalFilled += HandlePedestal;
    }

    private void OnDisable()
    {
        WorldManager.OnWorldChanged -= HandleWorldChanged;
        WorldManager.OnShiftBlocked -= HandleShiftBlocked;
        WarpMirror.OnAnyWarpMirrorUsed -= HandleWarp;
        PlayerInventory.OnAnyItemPickedUp -= HandlePickup;
        GoalPedestal.OnAnyPedestalFilled -= HandlePedestal;
    }

    private void Update()
    {
        if (_timer <= 0f || ringRenderer == null)
        {
            return;
        }

        _timer -= Time.unscaledDeltaTime;
        float progress = 1f - Mathf.Clamp01(_timer / expandDuration);
        float eased = 1f - Mathf.Pow(1f - progress, 3f);

        float scale = Mathf.Lerp(0.45f, _targetScale, eased);
        ringRenderer.transform.localScale = new Vector3(scale, scale, 1f);

        Color c = _activeColor;
        c.a = _activeColor.a * (1f - progress);
        ringRenderer.color = c;

        if (_timer <= 0f)
        {
            ringRenderer.enabled = false;
        }
    }

    private void HandleWorldChanged(WorldType world)
    {
        if (!_hasInitializedWorld)
        {
            _hasInitializedWorld = true;
            return;
        }

        Color col = world == WorldType.Real ? realShiftColor : echoShiftColor;
        PlayPulse(col, maxRingScale, 18);
    }

    private void HandleShiftBlocked(ShiftBlockReason reason)
    {
        if (reason != ShiftBlockReason.Cooldown)
        {
            PlayPulse(blockedColor, 1.85f, 10);
        }
    }

    private void HandlePickup(CarryableItem item)
    {
        if (!burstParticles) return;
        var burst = new ParticleSystem.EmitParams
        {
            startColor = WorldManager.Instance != null && WorldManager.Instance.CurrentWorld == WorldType.Echo
                ? echoShiftColor : realShiftColor,
            startSize = 0.11f
        };
        burstParticles.Emit(burst, 8);
    }

    private void HandleWarp()
    {
        PlayPulse(new Color(0.85f, 0.35f, 1f, 0.9f), 3.4f, 20);
    }

    private void HandlePedestal(GoalPedestal pedestal)
    {
        PlayPulse(new Color(1f, 0.92f, 0.45f, 0.9f), 3.2f, 22);
    }

    private void PlayPulse(Color color, float scale, int particleCount)
    {
        _activeColor = color;
        _targetScale = scale;
        _timer = expandDuration;

        if (ringRenderer != null)
        {
            ringRenderer.enabled = true;
            ringRenderer.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
            ringRenderer.color = color;
        }

        if (burstParticles != null)
        {
            ParticleSystem.MainModule main = burstParticles.main;
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.white);
            burstParticles.Emit(particleCount);
        }
    }
}
