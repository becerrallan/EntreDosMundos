using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

// Controla el cambio entre Mundo Real y Mundo de los Ecos con seguridad — Autor: Allan Becerra
/// <summary>
/// Controlador central de las dos dimensiones (Mundo Real y Mundo de los Ecos).
/// Gestiona el cambio de mundo, las colisiones por Layer, el modo silueta fantasma (alpha 0.18),
/// la comprobación anti-atasco y el bloqueo por zonas NoShiftZone.
/// </summary>
public class WorldManager : MonoBehaviour
{
    public static WorldManager Instance { get; private set; }

    /// <summary>
    /// Se dispara cada vez que cambia el mundo activo.
    /// </summary>
    public static event Action<WorldType> OnWorldChanged;

    /// <summary>
    /// Se dispara cuando el jugador intenta cambiar de mundo pero el cambio es cancelado
    /// (por pared en destino, zona NoShiftZone o cooldown).
    /// </summary>
    public static event Action<ShiftBlockReason> OnShiftBlocked;

    [Header("Estado Inicial")]
    [SerializeField] private WorldType startingWorld = WorldType.Real;

    [Header("Raíces de los Dos Mundos")]
    [SerializeField] private Transform realWorldRoot;
    [SerializeField] private Transform echoWorldRoot;

    [Header("Referencia al Jugador")]
    [Tooltip("Si se deja vacío, buscará automáticamente el GameObject con Tag 'Player'.")]
    [SerializeField] private Transform playerTransform;

    [Header("Input de Cambio de Mundo")]
    [SerializeField] private bool enableShiftInput = true;
    [SerializeField] private KeyCode shiftKey = KeyCode.Space;
    [SerializeField] private float shiftCooldown = 0.2f;

    [Header("Seguridad Anti-Atasco")]
    [SerializeField] private float overlapCheckRadius = 0.32f;
    [SerializeField] private Vector2 overlapCheckOffset = Vector2.zero;
    [SerializeField] private LayerMask wallsRealMask;
    [SerializeField] private LayerMask wallsEchoMask;

    [Header("Layers (Coinciden con Project Settings)")]
    [SerializeField] private string playerLayerName = "Player";
    [SerializeField] private string wallsRealLayerName = "Walls_Real";
    [SerializeField] private string wallsEchoLayerName = "Walls_Echo";

    [Header("Efecto Visual (Modo Silueta Fantasma)")]
    [Range(0.05f, 0.5f)]
    [SerializeField] private float ghostAlpha = 0.18f;
    [SerializeField] private float visualTransitionSpeed = 10f;
    [Range(0f, 0.5f)]
    [SerializeField] private float inactiveLightMultiplier = 0.08f;

    [Header("Luz Global 2D Opcional (URP)")]
    [SerializeField] private Light2D globalLight2D;
    [SerializeField] private Color realGlobalLightColor = new Color(1f, 0.95f, 0.85f, 1f);
    [SerializeField] private float realGlobalLightIntensity = 0.95f;
    [SerializeField] private Color echoGlobalLightColor = new Color(0.55f, 0.78f, 1f, 1f);
    [SerializeField] private float echoGlobalLightIntensity = 0.55f;

    public WorldType CurrentWorld { get; private set; }
    public bool IsShiftBlocked => _shiftBlockers.Count > 0;
    public float GhostAlpha => ghostAlpha;
    public Transform RealWorldRoot => realWorldRoot;
    public Transform EchoWorldRoot => echoWorldRoot;
    public Transform PlayerTransform => playerTransform;

    private int _playerLayer = 6;
    private int _wallsRealLayer = 7;
    private int _wallsEchoLayer = 8;

    private float _lastShiftTime = -10f;
    private float _currentRealFactor = 1f;
    private float _currentEchoFactor = 0.18f;

    private readonly HashSet<object> _shiftBlockers = new HashSet<object>();
    private readonly List<WorldObject> _registeredWorldObjects = new List<WorldObject>();

    private readonly List<SpriteRenderer> _realSprites = new List<SpriteRenderer>();
    private readonly List<SpriteRenderer> _echoSprites = new List<SpriteRenderer>();
    private readonly List<Tilemap> _realTilemaps = new List<Tilemap>();
    private readonly List<Tilemap> _echoTilemaps = new List<Tilemap>();
    private readonly List<Light2D> _realLights = new List<Light2D>();
    private readonly List<Light2D> _echoLights = new List<Light2D>();

    private readonly Dictionary<SpriteRenderer, float> _originalSpriteAlphas = new Dictionary<SpriteRenderer, float>();
    private readonly Dictionary<Tilemap, float> _originalTilemapAlphas = new Dictionary<Tilemap, float>();
    private readonly Dictionary<Light2D, float> _originalLightIntensities = new Dictionary<Light2D, float>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        ResolveLayersAndMasks();
        ResolvePlayerReference();
        EnsureTilemapCollidersBuilt();
    }

    /// <summary>
    /// Garantiza que todos los TilemapCollider2D y CompositeCollider2D de ambos mundos
    /// tengan geometría sólida (Polygons) generada antes del primer frame.
    /// </summary>
    private void EnsureTilemapCollidersBuilt()
    {
        RebuildCollidersUnder(realWorldRoot);
        RebuildCollidersUnder(echoWorldRoot);
    }

    private void RebuildCollidersUnder(Transform root)
    {
        if (root == null)
        {
            return;
        }

        TilemapCollider2D[] tilemapColliders = root.GetComponentsInChildren<TilemapCollider2D>(includeInactive: true);
        for (int i = 0; i < tilemapColliders.Length; i++)
        {
            if (tilemapColliders[i] != null)
            {
                tilemapColliders[i].ProcessTilemapChanges();
            }
        }

        CompositeCollider2D[] composites = root.GetComponentsInChildren<CompositeCollider2D>(includeInactive: true);
        for (int i = 0; i < composites.Length; i++)
        {
            if (composites[i] != null)
            {
                composites[i].geometryType = CompositeCollider2D.GeometryType.Polygons;
                composites[i].GenerateGeometry();
            }
        }
    }

    private void Start()
    {
        RefreshWorldCaches();
        ForceSetWorld(startingWorld, immediate: true);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        if (enableShiftInput && Time.timeScale > 0f && Input.GetKeyDown(shiftKey))
        {
            TryToggleWorld();
        }

        UpdateVisualTransition(Time.deltaTime);
    }

    private void ResolveLayersAndMasks()
    {
        _playerLayer = ResolveLayerIndex(playerLayerName, 6);
        _wallsRealLayer = ResolveLayerIndex(wallsRealLayerName, 7);
        _wallsEchoLayer = ResolveLayerIndex(wallsEchoLayerName, 8);

        if (wallsRealMask.value == 0)
        {
            wallsRealMask = 1 << _wallsRealLayer;
        }

        if (wallsEchoMask.value == 0)
        {
            wallsEchoMask = 1 << _wallsEchoLayer;
        }
    }

    private int ResolveLayerIndex(string layerName, int fallbackIndex)
    {
        int index = LayerMask.NameToLayer(layerName);
        if (index == -1)
        {
            Debug.LogWarning($"[WorldManager] No se encontró la Layer '{layerName}'. Usando índice de respaldo {fallbackIndex}.");
            return fallbackIndex;
        }

        return index;
    }

    private void ResolvePlayerReference()
    {
        if (playerTransform != null)
        {
            return;
        }

        GameObject taggedPlayer = GameObject.FindGameObjectWithTag("Player");
        if (taggedPlayer != null)
        {
            playerTransform = taggedPlayer.transform;
        }
    }

    /// <summary>
    /// Devuelve el Transform padre correspondiente al mundo indicado.
    /// </summary>
    public Transform GetWorldRoot(WorldType world)
    {
        return world == WorldType.Real ? realWorldRoot : echoWorldRoot;
    }

    /// <summary>
    /// Devuelve la LayerMask de paredes del mundo indicado.
    /// </summary>
    public LayerMask GetWallMask(WorldType world)
    {
        return world == WorldType.Real ? wallsRealMask : wallsEchoMask;
    }

    /// <summary>
    /// Habilita o deshabilita la lectura directa de la tecla Espacio para cambiar de mundo.
    /// </summary>
    public void SetInputEnabled(bool enabled)
    {
        enableShiftInput = enabled;
    }

    /// <summary>
    /// Registra un bloqueador activo de cambio de mundo (por ejemplo, una NoShiftZone).
    /// </summary>
    public void AddShiftBlock(object source)
    {
        if (source != null)
        {
            _shiftBlockers.Add(source);
        }
    }

    /// <summary>
    /// Elimina un bloqueador de cambio de mundo.
    /// </summary>
    public void RemoveShiftBlock(object source)
    {
        if (source != null)
        {
            _shiftBlockers.Remove(source);
        }
    }

    /// <summary>
    /// Registra un WorldObject para mantenerlo sincronizado en cada cambio de dimensión.
    /// </summary>
    public void RegisterWorldObject(WorldObject worldObject)
    {
        if (worldObject != null && !_registeredWorldObjects.Contains(worldObject))
        {
            _registeredWorldObjects.Add(worldObject);
        }
    }

    /// <summary>
    /// Da de baja un WorldObject cuando se destruye.
    /// </summary>
    public void UnregisterWorldObject(WorldObject worldObject)
    {
        if (worldObject != null)
        {
            _registeredWorldObjects.Remove(worldObject);
        }
    }

    /// <summary>
    /// Intenta alternar entre Mundo Real y Mundo de los Ecos aplicando todas las validaciones.
    /// </summary>
    public bool TryToggleWorld()
    {
        return TryShiftToWorld(CurrentWorld.GetOpposite());
    }

    /// <summary>
    /// Intenta cambiar al mundo indicado comprobando NoShiftZone, cooldown y colisiones anti-atasco.
    /// </summary>
    public bool TryShiftToWorld(WorldType targetWorld)
    {
        if (targetWorld == CurrentWorld)
        {
            return false;
        }

        if (IsShiftBlocked)
        {
            OnShiftBlocked?.Invoke(ShiftBlockReason.NoShiftZone);
            return false;
        }

        if (Time.time - _lastShiftTime < shiftCooldown)
        {
            OnShiftBlocked?.Invoke(ShiftBlockReason.Cooldown);
            return false;
        }

        ResolvePlayerReference();
        if (playerTransform != null && !CanShiftAtPosition(playerTransform.position, targetWorld))
        {
            OnShiftBlocked?.Invoke(ShiftBlockReason.WallObstructed);
            return false;
        }

        _lastShiftTime = Time.time;
        ApplyWorld(targetWorld, immediate: false);
        return true;
    }

    /// <summary>
    /// Cambia el mundo de forma forzada (útil para inicialización o respawn de ShadowPatrol).
    /// </summary>
    public void ForceSetWorld(WorldType targetWorld, bool immediate = false)
    {
        ApplyWorld(targetWorld, immediate);
    }

    /// <summary>
    /// Comprueba con Physics2D.OverlapCircle si hay una pared en el mundo destino en la posición dada.
    /// </summary>
    public bool CanShiftAtPosition(Vector2 position, WorldType targetWorld)
    {
        LayerMask targetMask = GetWallMask(targetWorld);
        Vector2 checkPoint = position + overlapCheckOffset;
        float radius = overlapCheckRadius;
        if (playerTransform != null && playerTransform.TryGetComponent(out CircleCollider2D body))
        {
            Vector3 scale = body.transform.lossyScale;
            radius = Mathf.Max(radius, body.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y)));
            checkPoint += (Vector2)body.transform.TransformVector(body.offset);
        }
        Collider2D hit = Physics2D.OverlapCircle(checkPoint, radius, targetMask);
        return hit == null;
    }

    private void ApplyWorld(WorldType targetWorld, bool immediate)
    {
        CurrentWorld = targetWorld;

        bool isRealActive = CurrentWorld == WorldType.Real;

        // El jugador solo colisiona con las paredes del mundo activo.
        // Los colliders siguen habilitados para que OverlapCircle y las PressurePlates sigan funcionando.
        Physics2D.IgnoreLayerCollision(_playerLayer, _wallsRealLayer, !isRealActive);
        Physics2D.IgnoreLayerCollision(_playerLayer, _wallsEchoLayer, isRealActive);

        for (int i = _registeredWorldObjects.Count - 1; i >= 0; i--)
        {
            if (_registeredWorldObjects[i] == null)
            {
                _registeredWorldObjects.RemoveAt(i);
                continue;
            }

            _registeredWorldObjects[i].ApplyWorldState(CurrentWorld, immediate);
        }

        if (immediate)
        {
            _currentRealFactor = isRealActive ? 1f : ghostAlpha;
            _currentEchoFactor = isRealActive ? ghostAlpha : 1f;
            ApplyVisualFactors(_currentRealFactor, _currentEchoFactor);
            ApplyGlobalLightImmediate(isRealActive);
        }

        OnWorldChanged?.Invoke(CurrentWorld);
    }

    /// <summary>
    /// Re-escanea los SpriteRenderers, Tilemaps y Light2D dentro de RealWorldRoot y EchoWorldRoot.
    /// Se llama al iniciar y cada vez que un objeto cambia de mundo (por ejemplo, al soltar un CarryableItem).
    /// </summary>
    public void RefreshWorldCaches()
    {
        CacheRootVisuals(realWorldRoot, _realSprites, _realTilemaps, _realLights);
        CacheRootVisuals(echoWorldRoot, _echoSprites, _echoTilemaps, _echoLights);
        ApplyVisualFactors(_currentRealFactor, _currentEchoFactor);
    }

    private void CacheRootVisuals(
        Transform root,
        List<SpriteRenderer> spriteList,
        List<Tilemap> tilemapList,
        List<Light2D> lightList)
    {
        spriteList.Clear();
        tilemapList.Clear();
        lightList.Clear();

        if (root == null)
        {
            return;
        }

        SpriteRenderer[] sprites = root.GetComponentsInChildren<SpriteRenderer>(includeInactive: true);
        for (int i = 0; i < sprites.Length; i++)
        {
            SpriteRenderer sr = sprites[i];
            if (ShouldIgnoreFade(sr.transform))
            {
                continue;
            }

            if (!_originalSpriteAlphas.ContainsKey(sr))
            {
                _originalSpriteAlphas[sr] = sr.color.a;
            }

            spriteList.Add(sr);
        }

        Tilemap[] tilemaps = root.GetComponentsInChildren<Tilemap>(includeInactive: true);
        for (int i = 0; i < tilemaps.Length; i++)
        {
            Tilemap tm = tilemaps[i];
            if (ShouldIgnoreFade(tm.transform))
            {
                continue;
            }

            if (!_originalTilemapAlphas.ContainsKey(tm))
            {
                _originalTilemapAlphas[tm] = tm.color.a;
            }

            tilemapList.Add(tm);
        }

        Light2D[] lights = root.GetComponentsInChildren<Light2D>(includeInactive: true);
        for (int i = 0; i < lights.Length; i++)
        {
            Light2D light2D = lights[i];
            if (ShouldIgnoreFade(light2D.transform))
            {
                continue;
            }

            if (!_originalLightIntensities.ContainsKey(light2D))
            {
                _originalLightIntensities[light2D] = light2D.intensity;
            }

            lightList.Add(light2D);
        }
    }

    private bool ShouldIgnoreFade(Transform target)
    {
        WorldObject wo = target.GetComponentInParent<WorldObject>();
        return wo != null && wo.IgnoreWorldFade;
    }

    private void UpdateVisualTransition(float deltaTime)
    {
        bool isRealActive = CurrentWorld == WorldType.Real;
        float targetRealFactor = isRealActive ? 1f : ghostAlpha;
        float targetEchoFactor = isRealActive ? ghostAlpha : 1f;

        float step = deltaTime * visualTransitionSpeed;

        bool changed = false;
        if (!Mathf.Approximately(_currentRealFactor, targetRealFactor))
        {
            _currentRealFactor = Mathf.MoveTowards(_currentRealFactor, targetRealFactor, step);
            changed = true;
        }

        if (!Mathf.Approximately(_currentEchoFactor, targetEchoFactor))
        {
            _currentEchoFactor = Mathf.MoveTowards(_currentEchoFactor, targetEchoFactor, step);
            changed = true;
        }

        if (changed)
        {
            ApplyVisualFactors(_currentRealFactor, _currentEchoFactor);
        }

        if (globalLight2D != null)
        {
            Color targetColor = isRealActive ? realGlobalLightColor : echoGlobalLightColor;
            float targetIntensity = isRealActive ? realGlobalLightIntensity : echoGlobalLightIntensity;

            globalLight2D.color = Color.Lerp(globalLight2D.color, targetColor, step);
            globalLight2D.intensity = Mathf.Lerp(globalLight2D.intensity, targetIntensity, step);
        }
    }

    private void ApplyGlobalLightImmediate(bool isRealActive)
    {
        if (globalLight2D == null)
        {
            return;
        }

        globalLight2D.color = isRealActive ? realGlobalLightColor : echoGlobalLightColor;
        globalLight2D.intensity = isRealActive ? realGlobalLightIntensity : echoGlobalLightIntensity;
    }

    private void ApplyVisualFactors(float realFactor, float echoFactor)
    {
        ApplyGroupVisuals(_realSprites, _realTilemaps, _realLights, realFactor);
        ApplyGroupVisuals(_echoSprites, _echoTilemaps, _echoLights, echoFactor);
    }

    private void ApplyGroupVisuals(
        List<SpriteRenderer> sprites,
        List<Tilemap> tilemaps,
        List<Light2D> lights,
        float factor)
    {
        for (int i = sprites.Count - 1; i >= 0; i--)
        {
            SpriteRenderer sr = sprites[i];
            if (sr == null)
            {
                sprites.RemoveAt(i);
                continue;
            }

            float baseAlpha = _originalSpriteAlphas.TryGetValue(sr, out float stored) ? stored : 1f;
            Color c = sr.color;
            c.a = baseAlpha * factor;
            sr.color = c;
        }

        for (int i = tilemaps.Count - 1; i >= 0; i--)
        {
            Tilemap tm = tilemaps[i];
            if (tm == null)
            {
                tilemaps.RemoveAt(i);
                continue;
            }

            float baseAlpha = _originalTilemapAlphas.TryGetValue(tm, out float stored) ? stored : 1f;
            Color c = tm.color;
            c.a = baseAlpha * factor;
            tm.color = c;
        }

        float lightFactor = Mathf.InverseLerp(ghostAlpha, 1f, factor);
        float lightMult = Mathf.Lerp(inactiveLightMultiplier, 1f, lightFactor);

        for (int i = lights.Count - 1; i >= 0; i--)
        {
            Light2D light2D = lights[i];
            if (light2D == null)
            {
                lights.RemoveAt(i);
                continue;
            }

            float baseIntensity = _originalLightIntensities.TryGetValue(light2D, out float stored) ? stored : 1f;
            light2D.intensity = baseIntensity * lightMult;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Transform target = playerTransform;
        if (target == null)
        {
            return;
        }

        Vector3 checkPos = target.position + (Vector3)overlapCheckOffset;
        WorldType otherWorld = Application.isPlaying ? CurrentWorld.GetOpposite() : WorldType.Echo;
        bool clear = !Application.isPlaying || CanShiftAtPosition(target.position, otherWorld);

        Gizmos.color = clear ? new Color(0.2f, 1f, 0.4f, 0.7f) : new Color(1f, 0.2f, 0.2f, 0.85f);
        Gizmos.DrawWireSphere(checkPos, overlapCheckRadius);
    }
}
