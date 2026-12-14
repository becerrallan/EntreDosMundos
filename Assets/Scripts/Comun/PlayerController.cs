using System;
using UnityEngine;

// Controlador top-down del jugador, interacción con E y animación — Autor: Allan Becerra
/// <summary>
/// Controlador Top-Down 2D del jugador con movimiento fluido (aceleración/desaceleración),
/// animación procedural de caminata (squash & stretch + balanceo), polvo de pasos,
/// anillo de selección sobre el interactuable activo, tecla E y reinicio con R.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PlayerInventory))]
public class PlayerController : MonoBehaviour
{
    public static event Action OnPlayerFootstep;

    /// <summary>
    /// Gancho opcional para transiciones de escena (conectado por SceneFadeTransition).
    /// </summary>
    public static Action<string> CustomSceneLoader { get; set; }

    [Header("Movimiento Fluido")]
    [SerializeField] private float moveSpeed = 5.8f;
    [SerializeField] private float acceleration = 46f;
    [SerializeField] private float deceleration = 40f;
    [SerializeField] private float footstepInterval = 0.30f;

    [Header("Interacción")]
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private KeyCode restartKey = KeyCode.R;
    [SerializeField] private float interactRadius = 1.35f;
    [SerializeField] private LayerMask interactableMask;

    [Header("Visuales y Animación Procedural")]
    [SerializeField] private SpriteRenderer bodyRenderer;
    [SerializeField] private Transform visualRoot;
    [SerializeField] private ParticleSystem footstepParticles;
    [SerializeField] private Transform interactionHighlightRing;
    [SerializeField] private float walkBobSpeed = 13f;
    [SerializeField] private float walkBobHeight = 0.065f;
    [SerializeField] private float walkTiltAngle = 5.5f;

    public Vector2 LastFacingDirection { get; private set; } = Vector2.down;
    public Vector2 CurrentVelocity => _rb != null ? _rb.linearVelocity : Vector2.zero;
    public IInteractable CurrentInteractable { get; private set; }
    public string CurrentPrompt { get; private set; } = string.Empty;
    public bool ControlsEnabled { get; private set; } = true;
    public PlayerInventory Inventory => _inventory;

    private GuardianVisual guardian;
    private Rigidbody2D _rb;
    private PhysicsMaterial2D slideMaterial;
    private PlayerInventory _inventory;
    private Vector2 _moveInput;
    private Vector2 _smoothedVelocity;
    private float _footstepTimer;
    private float _walkAnimTime;
    private float _squashTimer;
    private Vector3 _baseVisualScale = Vector3.one;
    private Vector3 _baseVisualLocalPos = Vector3.zero;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _inventory = GetComponent<PlayerInventory>();

        // Sin fricción lateral, el personaje puede seguir avanzando paralelo al muro.
        if (_rb.sharedMaterial == null)
        {
            slideMaterial = new PhysicsMaterial2D("Deslizamiento del jugador") { friction = 0f, bounciness = 0f };
            _rb.sharedMaterial = slideMaterial;
        }
        _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        _rb.gravityScale = 0f;
        _rb.freezeRotation = true;
        _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        if (bodyRenderer == null)
        {
            bodyRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (visualRoot == null && bodyRenderer != null && bodyRenderer.transform != transform)
        {
            visualRoot = bodyRenderer.transform;
        }

        if (visualRoot != null)
        {
            _baseVisualScale = visualRoot.localScale;
            _baseVisualLocalPos = visualRoot.localPosition;
        }

        if (interactableMask.value == 0)
        {
            int interactableLayer = LayerMask.NameToLayer("Interactable");
            interactableMask = interactableLayer != -1 ? (LayerMask)(1 << interactableLayer) : ~0;
        }
    }

    private void Start()
    {
        guardian = GuardianVisual.Create(bodyRenderer);
        if (guardian == null) return;
        guardian.Animate(LastFacingDirection, false, 0f, 0f);
        if (_inventory.HoldPoint != null)
            _inventory.HoldPoint.localPosition = Vector3.up * 1.03f;
    }

    private void OnDestroy()
    {
        guardian?.Dispose();
        if (slideMaterial != null) Destroy(slideMaterial);
    }

    private void OnEnable()
    {
        WorldManager.OnWorldChanged += HandleWorldChangedPop;
        PlayerInventory.OnAnyItemPickedUp += HandleItemPop;
        PlayerInventory.OnAnyItemDropped += HandleItemPop;
    }

    private void OnDisable()
    {
        WorldManager.OnWorldChanged -= HandleWorldChangedPop;
        PlayerInventory.OnAnyItemPickedUp -= HandleItemPop;
        PlayerInventory.OnAnyItemDropped -= HandleItemPop;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || !ControlsEnabled)
        {
            _moveInput = Vector2.zero;
            CurrentPrompt = string.Empty;
            UpdateHighlightRing(null);
            return;
        }

        ReadMovementInput();
        UpdateInteractionTarget();
        UpdateProceduralAnimation(Time.deltaTime);

        if (Input.GetKeyDown(interactKey))
        {
            HandleInteractPressed();
        }

        if (Input.GetKeyDown(restartKey))
        {
            RestartCurrentLevel();
        }
    }

    private void FixedUpdate()
    {
        if (Time.timeScale <= 0f || !ControlsEnabled)
        {
            _smoothedVelocity = Vector2.zero;
            _rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 targetVel = _moveInput * moveSpeed;
        float rate = _moveInput.sqrMagnitude > 0.01f ? acceleration : deceleration;
        _smoothedVelocity = Vector2.MoveTowards(_smoothedVelocity, targetVel, rate * Time.fixedDeltaTime);
        _rb.linearVelocity = _smoothedVelocity;
    }

    private void ReadMovementInput()
    {
        float x = Input.GetAxisRaw("Horizontal");
        float y = Input.GetAxisRaw("Vertical");

        Vector2 raw = new Vector2(x, y);
        _moveInput = raw.sqrMagnitude > 1f ? raw.normalized : raw;

        if (_moveInput.sqrMagnitude > 0.01f)
        {
            LastFacingDirection = _moveInput.normalized;

            if (guardian == null && bodyRenderer != null && Mathf.Abs(_moveInput.x) > 0.05f)
            {
                bodyRenderer.flipX = _moveInput.x < 0f;
            }

            _footstepTimer -= Time.deltaTime;
            if (_footstepTimer <= 0f)
            {
                _footstepTimer = footstepInterval;
                OnPlayerFootstep?.Invoke();
                if (footstepParticles != null)
                {
                    footstepParticles.Emit(3);
                }
            }
        }
        else
        {
            _footstepTimer = 0.06f;
        }
    }

    private void UpdateProceduralAnimation(float dt)
    {
        if (visualRoot == null)
        {
            return;
        }

        bool isMoving = _smoothedVelocity.sqrMagnitude > 0.2f;
        Vector3 targetScale = _baseVisualScale;
        Vector3 targetLocalPos = _baseVisualLocalPos;
        float targetZRot = 0f;

        if (isMoving)
        {
            _walkAnimTime += dt * walkBobSpeed;
            float bob = Mathf.Abs(Mathf.Sin(_walkAnimTime)) * walkBobHeight;
            float tilt = Mathf.Sin(_walkAnimTime) * walkTiltAngle;
            targetLocalPos.y += bob;
            targetZRot = tilt;
            targetScale.x *= 1f - bob * 0.65f;
            targetScale.y *= 1f + bob * 0.9f;
        }
        else
        {
            float breath = Mathf.Sin(Time.time * 2.8f) * 0.025f;
            targetScale.x *= 1f + breath;
            targetScale.y *= 1f - breath;
        }

        guardian?.Animate(LastFacingDirection, isMoving, _walkAnimTime, dt);

        if (_squashTimer > 0f)
        {
            _squashTimer -= dt;
            float pop = Mathf.Clamp01(_squashTimer / 0.16f);
            targetScale.x *= 1f + pop * 0.18f;
            targetScale.y *= 1f - pop * 0.14f;
        }

        visualRoot.localPosition = Vector3.Lerp(visualRoot.localPosition, targetLocalPos, dt * 18f);
        visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, targetScale, dt * 18f);
        visualRoot.localRotation = Quaternion.Lerp(visualRoot.localRotation, Quaternion.Euler(0f, 0f, targetZRot), dt * 16f);
    }

    private void UpdateInteractionTarget()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, interactRadius, interactableMask);

        IInteractable bestActionable = null;
        int bestPriority = int.MinValue;
        float bestDistSqr = float.MaxValue;

        string fallbackHint = string.Empty;
        float fallbackDistSqr = float.MaxValue;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D col = hits[i];
            if (col == null || col.gameObject == gameObject)
            {
                continue;
            }

            IInteractable interactable = col.GetComponent<IInteractable>();
            if (interactable == null)
            {
                interactable = col.GetComponentInParent<IInteractable>();
            }

            if (interactable == null)
            {
                continue;
            }

            Transform targetTransform = interactable.InteractionTransform != null
                ? interactable.InteractionTransform
                : col.transform;

            // Las llaves y semillas no se pueden recoger a través de una pared.
            var world = WorldManager.Instance;
            if (interactable is CarryableItem && world != null &&
                Physics2D.Linecast(_rb.position, targetTransform.position, world.GetWallMask(world.CurrentWorld)))
                continue;

            float distSqr = ((Vector2)targetTransform.position - (Vector2)transform.position).sqrMagnitude;

            if (interactable.CanInteract(gameObject))
            {
                int priority = interactable.InteractionPriority;
                if (priority > bestPriority || (priority == bestPriority && distSqr < bestDistSqr))
                {
                    bestPriority = priority;
                    bestDistSqr = distSqr;
                    bestActionable = interactable;
                }
            }
            else
            {
                string hint = interactable.GetInteractionPrompt(gameObject);
                if (!string.IsNullOrEmpty(hint) && distSqr < fallbackDistSqr)
                {
                    fallbackDistSqr = distSqr;
                    fallbackHint = hint;
                }
            }
        }

        CurrentInteractable = bestActionable;
        UpdateHighlightRing(CurrentInteractable);

        if (CurrentInteractable != null)
        {
            CurrentPrompt = CurrentInteractable.GetInteractionPrompt(gameObject);
        }
        else if (!string.IsNullOrEmpty(fallbackHint))
        {
            CurrentPrompt = _inventory.HasItem ? $"{fallbackHint} · [E] Soltar" : fallbackHint;
        }
        else if (_inventory.HasItem)
        {
            CurrentPrompt = $"[E] Soltar {_inventory.CurrentItem.DisplayName}";
        }
        else
        {
            CurrentPrompt = string.Empty;
        }
    }

    private void UpdateHighlightRing(IInteractable target)
    {
        if (interactionHighlightRing == null)
        {
            return;
        }

        if (target == null || target.InteractionTransform == null)
        {
            if (interactionHighlightRing.gameObject.activeSelf)
            {
                interactionHighlightRing.gameObject.SetActive(false);
            }

            return;
        }

        if (!interactionHighlightRing.gameObject.activeSelf)
        {
            interactionHighlightRing.gameObject.SetActive(true);
            interactionHighlightRing.position = target.InteractionTransform.position;
        }
        else
        {
            interactionHighlightRing.position = Vector3.Lerp(
                interactionHighlightRing.position,
                target.InteractionTransform.position,
                Time.deltaTime * 20f);
        }

        float pulse = 1.05f + Mathf.Sin(Time.time * 6f) * 0.1f;
        interactionHighlightRing.localScale = new Vector3(pulse, pulse, 1f);
        interactionHighlightRing.Rotate(0f, 0f, 55f * Time.deltaTime);
    }

    private void HandleInteractPressed()
    {
        if (CurrentInteractable != null && CurrentInteractable.CanInteract(gameObject))
        {
            CurrentInteractable.Interact(gameObject);
            TriggerSquashPop();
            return;
        }

        if (_inventory.HasItem)
        {
            if (_inventory.DropCurrentItem(LastFacingDirection))
                TriggerSquashPop();
            else
                FindAnyObjectByType<GameHUD>()?.ShowAlert("No hay espacio para soltar el objeto.");
        }
    }

    private void HandleWorldChangedPop(WorldType world)
    {
        guardian?.Pulse();
        TriggerSquashPop();
    }
    private void HandleItemPop(CarryableItem item) => TriggerSquashPop();

    public void TriggerSquashPop()
    {
        _squashTimer = 0.16f;
    }

    /// <summary>
    /// Teletransporta al jugador de forma segura limpiando su velocidad física.
    /// </summary>
    public void TeleportTo(Vector3 targetPosition)
    {
        _smoothedVelocity = Vector2.zero;
        _rb.linearVelocity = Vector2.zero;
        transform.position = new Vector3(targetPosition.x, targetPosition.y, transform.position.z);
        TriggerSquashPop();
    }

    /// <summary>
    /// Habilita o bloquea el control del jugador.
    /// </summary>
    public void SetControlsEnabled(bool enabled)
    {
        ControlsEnabled = enabled;
        if (!enabled)
        {
            _moveInput = Vector2.zero;
            _smoothedVelocity = Vector2.zero;
            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
            }
        }
    }

    /// <summary>
    /// Pide confirmación antes de descartar el progreso.
    /// </summary>
    public void RestartCurrentLevel()
    {
        FindAnyObjectByType<PauseMenuUI>()?.RestartLevel();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, interactRadius);
    }
}
