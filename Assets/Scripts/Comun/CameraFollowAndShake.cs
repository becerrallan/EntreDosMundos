using UnityEngine;

// Seguimiento suave de cámara 2D, sacudida y encuadre — Autor: Allan Becerra
/// <summary>
/// Seguimiento suave de cámara Top-Down 2D con look-ahead direccional,
/// zoom punch sutil al cambiar de dimensión y sacudida (Camera Shake) al fallar
/// o ser atrapado por un centinela.
/// </summary>
public class CameraFollowAndShake : MonoBehaviour
{
    public static CameraFollowAndShake Instance { get; private set; }

    [Header("Seguimiento")]
    [SerializeField] private Transform target;
    [SerializeField] private float smoothSpeed = 6.5f;
    [SerializeField] private float lookAheadDistance = 0.55f;
    [SerializeField] private float lookAheadSmooth = 4.5f;
    [SerializeField] private Vector3 followOffset = new Vector3(0f, 0f, -10f);

    [Header("Límites Opcionales")]
    [SerializeField] private bool useBounds = false;
    [SerializeField] private Vector2 minBounds = new Vector2(-20f, -15f);
    [SerializeField] private Vector2 maxBounds = new Vector2(20f, 15f);

    [Header("Intensidades de Shake y Zoom Punch")]
    [SerializeField] private float shiftBlockedMagnitude = 0.24f;
    [SerializeField] private float shiftBlockedDuration = 0.22f;
    [SerializeField] private float worldShiftMagnitude = 0.08f;
    [SerializeField] private float worldShiftDuration = 0.12f;
    [SerializeField] private float worldShiftZoomPunch = -0.28f;
    [SerializeField] private float caughtMagnitude = 0.36f;
    [SerializeField] private float caughtDuration = 0.32f;

    private Camera _cam;
    private PlayerController _playerController;
    private float _baseOrthoSize = 6.2f;
    private float _currentZoomOffset;
    private Vector2 _currentLookAhead;
    private float _shakeTimer;
    private float _shakeDuration;
    private float _shakeMagnitude;

    private void Awake()
    {
        Instance = this;
        _cam = GetComponent<Camera>();
        if (_cam != null)
        {
            _baseOrthoSize = _cam.orthographicSize;
        }
    }

    private void OnEnable()
    {
        WorldManager.OnWorldChanged += HandleWorldChanged;
        WorldManager.OnShiftBlocked += HandleShiftBlocked;
        ShadowPatrol.OnPlayerCaughtByShadow += HandleCaughtByShadow;
        GoalPedestal.OnAnyPedestalFilled += HandlePedestalFilled;
    }

    private void OnDisable()
    {
        WorldManager.OnWorldChanged -= HandleWorldChanged;
        WorldManager.OnShiftBlocked -= HandleShiftBlocked;
        ShadowPatrol.OnPlayerCaughtByShadow -= HandleCaughtByShadow;
        GoalPedestal.OnAnyPedestalFilled -= HandlePedestalFilled;
    }

    private void Start()
    {
        if (target == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                target = player.transform;
            }
        }

        if (target != null)
        {
            _playerController = target.GetComponent<PlayerController>();
            transform.position = CalculateDesiredPosition();
        }
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        if (_playerController != null)
        {
            Vector2 vel = _playerController.CurrentVelocity;
            Vector2 desiredLook = vel.sqrMagnitude > 0.25f ? vel.normalized * lookAheadDistance : Vector2.zero;
            _currentLookAhead = Vector2.Lerp(_currentLookAhead, desiredLook, lookAheadSmooth * Time.deltaTime);
        }

        Vector3 desiredPos = CalculateDesiredPosition();
        Vector3 smoothed = Vector3.Lerp(transform.position, desiredPos, smoothSpeed * Time.deltaTime);

        if (_shakeTimer > 0f)
        {
            _shakeTimer -= Time.unscaledDeltaTime;
            float decay = _shakeDuration > 0f ? Mathf.Clamp01(_shakeTimer / _shakeDuration) : 0f;
            Vector2 jitter = Random.insideUnitCircle * (_shakeMagnitude * decay);
            smoothed.x += jitter.x;
            smoothed.y += jitter.y;
        }

        transform.position = smoothed;

        if (_cam != null)
        {
            _currentZoomOffset = Mathf.Lerp(_currentZoomOffset, 0f, Time.unscaledDeltaTime * 7.5f);
            _cam.orthographicSize = _baseOrthoSize + _currentZoomOffset;
        }
    }

    public void TriggerShake(float magnitude, float duration)
    {
        if (magnitude >= _shakeMagnitude || _shakeTimer <= 0f)
        {
            _shakeMagnitude = magnitude;
            _shakeDuration = duration;
            _shakeTimer = duration;
        }
    }

    public void TriggerZoomPunch(float deltaOrtho)
    {
        _currentZoomOffset = deltaOrtho;
    }

    private Transform gardenTree;

    public void FrameGarden(Transform tree)
    {
        gardenTree = tree;
    }

    private Vector3 CalculateDesiredPosition()
    {
        Vector3 pos = target.position + (Vector3)_currentLookAhead + followOffset;
        if (gardenTree)
        {
            float nearTree = 1f - Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(3f, 7f, Mathf.Abs(target.position.x - gardenTree.position.x)));
            float lift = Mathf.Clamp(gardenTree.position.y + 4.9f - _baseOrthoSize - pos.y, 0f, 2.6f);
            pos.y += nearTree * lift;
        }
        if (useBounds)
        {
            pos.x = Mathf.Clamp(pos.x, minBounds.x, maxBounds.x);
            pos.y = Mathf.Clamp(pos.y, minBounds.y, maxBounds.y);
        }

        pos.z = followOffset.z;
        return pos;
    }

    private void HandleWorldChanged(WorldType world)
    {
        TriggerShake(worldShiftMagnitude, worldShiftDuration);
        TriggerZoomPunch(worldShiftZoomPunch);
    }

    private void HandleShiftBlocked(ShiftBlockReason reason)
    {
        if (reason != ShiftBlockReason.Cooldown)
        {
            TriggerShake(shiftBlockedMagnitude, shiftBlockedDuration);
        }
    }

    private void HandleCaughtByShadow()
    {
        TriggerShake(caughtMagnitude, caughtDuration);
        TriggerZoomPunch(0.35f);
    }

    private void HandlePedestalFilled(GoalPedestal pedestal)
    {
        TriggerShake(0.14f, 0.18f);
        TriggerZoomPunch(-0.32f);
    }
}
