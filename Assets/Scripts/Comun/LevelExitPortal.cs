using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Portal de salida que carga la siguiente escena al completar el nivel — Autor: Allan Becerra
/// <summary>
/// Portal de salida que se abre al completar todos los GoalPedestal del nivel.
/// Al entrar el jugador, carga la siguiente escena (por ejemplo 02_Nivel_Reloj).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class LevelExitPortal : MonoBehaviour
{
    [Header("Destino")]
    [SerializeField] private string nextSceneName = "02_Nivel_Reloj";
    [SerializeField] private bool activateOnLevelGoalCompleted = true;
    [SerializeField] private bool requireRealWorld = true;

    [Header("Visuales")]
    [SerializeField] private SpriteRenderer portalRenderer;
    [SerializeField] private Light2D portalLight;
    [SerializeField] private Color lockedColor = new Color(0.25f, 0.25f, 0.35f, 0.35f);
    [SerializeField] private Color activeColor = new Color(0.35f, 1f, 0.85f, 1f);
    [SerializeField] private float rotationSpeed = 65f;

    public bool IsActive { get; private set; }

    private Collider2D _triggerCollider;
    private bool _hasTriggeredExit;

    private void Awake()
    {
        _triggerCollider = GetComponent<Collider2D>();
        _triggerCollider.isTrigger = true;

        if (portalRenderer == null)
        {
            portalRenderer = GetComponent<SpriteRenderer>();
        }

        SetPortalState(false);
    }

    private void OnEnable()
    {
        LevelGoalManager.OnLevelGoalCompleted += HandleGoalCompleted;
    }

    private void OnDisable()
    {
        LevelGoalManager.OnLevelGoalCompleted -= HandleGoalCompleted;
    }

    private void Update()
    {
        if (IsActive && portalRenderer != null)
        {
            portalRenderer.transform.Rotate(0f, 0f, rotationSpeed * Time.deltaTime);
        }
    }

    private void HandleGoalCompleted(LevelGoalManager manager)
    {
        if (activateOnLevelGoalCompleted)
        {
            ActivatePortal();
        }
    }

    /// <summary>
    /// Activa el portal para que el jugador pueda cruzar al siguiente nivel.
    /// </summary>
    public void ActivatePortal()
    {
        SetPortalState(true);
    }

    private void SetPortalState(bool active)
    {
        IsActive = active;

        if (_triggerCollider != null)
        {
            _triggerCollider.enabled = active;
        }

        if (portalRenderer != null)
        {
            portalRenderer.color = active ? activeColor : lockedColor;
        }

        if (portalLight != null)
        {
            portalLight.enabled = active;
            portalLight.intensity = active ? 2.1f : 0f;
            portalLight.color = activeColor;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsActive || _hasTriggeredExit || !other.CompareTag("Player"))
        {
            return;
        }

        if (requireRealWorld && WorldManager.Instance != null && WorldManager.Instance.CurrentWorld != WorldType.Real)
        {
            return;
        }

        _hasTriggeredExit = true;

        PlayerController player = other.GetComponent<PlayerController>();
        if (player != null)
        {
            player.SetControlsEnabled(false);
        }

        if (PlayerController.CustomSceneLoader != null)
        {
            PlayerController.CustomSceneLoader.Invoke(nextSceneName);
        }
        else
        {
            SceneManager.LoadScene(nextSceneName);
        }
    }
}
