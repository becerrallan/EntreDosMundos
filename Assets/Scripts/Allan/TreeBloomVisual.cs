using UnityEngine;
using UnityEngine.Rendering.Universal;

// Efecto visual del Gran Árbol del Nivel 1 e inicializador de peligros del Jardín — Autor: Allan Becerra
public class TreeBloomVisual : MonoBehaviour
{
    [Header("Referencias Visuales")]
    [SerializeField] private SpriteRenderer canopyRenderer;
    [SerializeField] private SpriteRenderer trunkRenderer;
    [SerializeField] private Light2D treeLight;

    [Header("Colores de Florecimiento")]
    [SerializeField] private Color witheredColor = new Color(0.55f, 0.38f, 0.28f, 1f);
    [SerializeField] private Color midBloomColor = new Color(0.88f, 0.78f, 0.32f, 1f);
    [SerializeField] private Color fullBloomColor = new Color(0.32f, 1f, 0.65f, 1f);
    [SerializeField] private float colorTransitionSpeed = 3f;

    [Header("Luz y Pulso")]
    [SerializeField] private float baseLightIntensity = 0.4f;
    [SerializeField] private float fullLightIntensity = 2.6f;
    [SerializeField] private float fullLightRadius = 7.5f;
    [SerializeField] private float bloomPulseAmount = 0.05f;
    [SerializeField] private float bloomPulseSpeed = 2.2f;

    private float _progress;
    private bool _isFullyBloomed;
    private Vector3 _initialScale;
    private Color _targetCanopyColor;
    private float _targetLightIntensity;

    private void Awake()
    {
        if (canopyRenderer == null)
        {
            canopyRenderer = GetComponent<SpriteRenderer>();
        }

        _initialScale = transform.localScale;
        _targetCanopyColor = witheredColor;
        _targetLightIntensity = baseLightIntensity;
    }

    private void Start()
    {
        var controlador = new GameObject("ControladorJardin").AddComponent<ControladorJardin>();
        controlador.InicializarPeligros();

        var garden = new GameObject("Ruinas de la Luna").AddComponent<MoonGarden>();
        if (!garden.Build(transform.position))
        {
            Destroy(garden.gameObject);
            return;
        }

        if (trunkRenderer) trunkRenderer.enabled = false;
        if (canopyRenderer) canopyRenderer.enabled = false;
        if (CameraFollowAndShake.Instance) CameraFollowAndShake.Instance.FrameGarden(transform);
    }

    private void OnEnable()
    {
        LevelGoalManager.OnProgressChanged += HandleProgressChanged;
        LevelGoalManager.OnLevelGoalCompleted += HandleGoalCompleted;
    }

    private void OnDisable()
    {
        LevelGoalManager.OnProgressChanged -= HandleProgressChanged;
        LevelGoalManager.OnLevelGoalCompleted -= HandleGoalCompleted;
    }

    private void Update()
    {
        if (canopyRenderer != null)
        {
            Color current = canopyRenderer.color;
            Color target = _targetCanopyColor;
            target.a = current.a;
            canopyRenderer.color = Color.Lerp(current, target, Time.deltaTime * colorTransitionSpeed);
        }

        if (treeLight != null)
        {
            treeLight.intensity = Mathf.Lerp(treeLight.intensity, _targetLightIntensity, Time.deltaTime * colorTransitionSpeed);
            Color lightColor = Color.Lerp(witheredColor, fullBloomColor, _progress);
            treeLight.color = Color.Lerp(treeLight.color, lightColor, Time.deltaTime * colorTransitionSpeed);

            if (_isFullyBloomed)
            {
                treeLight.pointLightOuterRadius = Mathf.Lerp(treeLight.pointLightOuterRadius, fullLightRadius, Time.deltaTime * 2f);
            }
        }

        if (_isFullyBloomed)
        {
            float pulse = 1f + Mathf.Sin(Time.time * bloomPulseSpeed) * bloomPulseAmount;
            transform.localScale = _initialScale * pulse;
        }
    }

    private void HandleProgressChanged(int filled, int total)
    {
        _progress = total > 0 ? Mathf.Clamp01((float)filled / total) : 0f;

        if (_progress < 0.5f)
        {
            _targetCanopyColor = Color.Lerp(witheredColor, midBloomColor, _progress * 2f);
        }
        else
        {
            _targetCanopyColor = Color.Lerp(midBloomColor, fullBloomColor, (_progress - 0.5f) * 2f);
        }

        _targetLightIntensity = Mathf.Lerp(baseLightIntensity, fullLightIntensity, _progress);
    }

    private void HandleGoalCompleted(LevelGoalManager manager)
    {
        _isFullyBloomed = true;
        _progress = 1f;
        _targetCanopyColor = fullBloomColor;
        _targetLightIntensity = fullLightIntensity;
    }
}
