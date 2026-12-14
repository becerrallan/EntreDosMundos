using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Sincroniza visibilidad y colisión de un objeto según el mundo activo — Autor: Allan Becerra
/// <summary>
/// Marca a qué dimensión pertenece un GameObject interactivo o mecánico (Real o Echo).
/// Permite saber si el objeto está en el mundo activo, cambiarlo de dimensión al soltarlo
/// y mantenerlo 100% opaco mientras el jugador lo carga.
/// </summary>
public class WorldObject : MonoBehaviour
{
    [Header("Dimensión del Objeto")]
    [SerializeField] private WorldType belongsToWorld = WorldType.Real;

    [Tooltip("Si es true, al iniciar se colocará automáticamente como hijo del WorldRoot correspondiente.")]
    [SerializeField] private bool autoParentToWorldRoot = true;

    [Tooltip("Actívalo solo si este objeto NO usa Layers Walls_Real/Walls_Echo y necesita apagar sus Collider2D al estar en el mundo inactivo.")]
    [SerializeField] private bool disableCollidersWhenInactive = false;

    [Tooltip("Si es true, WorldManager nunca reducirá la opacidad de este objeto.")]
    [SerializeField] private bool ignoreWorldFade = false;

    /// <summary>
    /// Se dispara cuando cambia el estado activo de este objeto en el mundo actual.
    /// </summary>
    public event Action<bool> OnActiveStateChanged;

    public WorldType BelongsToWorld => belongsToWorld;
    public bool IsCarried { get; private set; }
    public bool IgnoreWorldFade => ignoreWorldFade || IsCarried;

    /// <summary>
    /// Devuelve true si este objeto está siendo cargado o pertenece al mundo activo actual.
    /// </summary>
    public bool IsInActiveWorld =>
        IsCarried ||
        WorldManager.Instance == null ||
        WorldManager.Instance.CurrentWorld == belongsToWorld;

    private Collider2D[] _cachedColliders;
    private SpriteRenderer[] _cachedSprites;
    private Light2D[] _cachedLights;
    private readonly Dictionary<SpriteRenderer, float> _originalSpriteAlphas = new Dictionary<SpriteRenderer, float>();
    private readonly Dictionary<Light2D, float> _originalLightIntensities = new Dictionary<Light2D, float>();
    private bool _lastActiveState = true;

    private void Awake()
    {
        CacheOwnComponents();
    }

    private void Start()
    {
        if (WorldManager.Instance != null)
        {
            if (autoParentToWorldRoot && !IsCarried)
            {
                ReparentToWorldRoot(belongsToWorld);
            }

            WorldManager.Instance.RegisterWorldObject(this);
            WorldManager.Instance.RefreshWorldCaches();
            ApplyWorldState(WorldManager.Instance.CurrentWorld, immediate: true);
        }
    }

    private void OnDestroy()
    {
        if (WorldManager.Instance != null)
        {
            WorldManager.Instance.UnregisterWorldObject(this);
        }
    }

    private void CacheOwnComponents()
    {
        _cachedColliders = GetComponentsInChildren<Collider2D>(includeInactive: true);
        _cachedSprites = GetComponentsInChildren<SpriteRenderer>(includeInactive: true);
        _cachedLights = GetComponentsInChildren<Light2D>(includeInactive: true);

        _originalSpriteAlphas.Clear();
        for (int i = 0; i < _cachedSprites.Length; i++)
        {
            _originalSpriteAlphas[_cachedSprites[i]] = _cachedSprites[i].color.a;
        }

        _originalLightIntensities.Clear();
        for (int i = 0; i < _cachedLights.Length; i++)
        {
            _originalLightIntensities[_cachedLights[i]] = _cachedLights[i].intensity;
        }
    }

    /// <summary>
    /// Cambia la pertenencia dimensional del objeto (usado al soltar un CarryableItem o al reaparecerlo).
    /// </summary>
    public void SetWorld(WorldType newWorld, bool reparentToRoot = true)
    {
        belongsToWorld = newWorld;

        if (reparentToRoot && !IsCarried)
        {
            ReparentToWorldRoot(newWorld);
        }

        if (WorldManager.Instance != null)
        {
            WorldManager.Instance.RefreshWorldCaches();
            ApplyWorldState(WorldManager.Instance.CurrentWorld, immediate: true);
        }
    }

    /// <summary>
    /// Marca si el objeto está siendo cargado actualmente por el jugador.
    /// Mientras se carga, siempre permanece totalmente opaco y viaja entre dimensiones.
    /// </summary>
    public void SetCarried(bool carried)
    {
        IsCarried = carried;

        if (carried)
        {
            RestoreFullOpacity();
        }

        if (WorldManager.Instance != null)
        {
            WorldManager.Instance.RefreshWorldCaches();
            ApplyWorldState(WorldManager.Instance.CurrentWorld, immediate: true);
        }
    }

    /// <summary>
    /// Actualiza colisiones locales y notifica cambios cuando cambia la dimensión activa.
    /// </summary>
    public void ApplyWorldState(WorldType activeWorld, bool immediate = false)
    {
        bool isActive = IsCarried || activeWorld == belongsToWorld;

        if (disableCollidersWhenInactive && !IsCarried && _cachedColliders != null)
        {
            for (int i = 0; i < _cachedColliders.Length; i++)
            {
                if (_cachedColliders[i] != null)
                {
                    _cachedColliders[i].enabled = isActive;
                }
            }
        }

        // Si el objeto NO está debajo de ningún WorldRoot y no ignora fade, aplicamos su opacidad aquí como respaldo.
        if (!IgnoreWorldFade && !IsUnderAnyWorldRoot())
        {
            float factor = isActive ? 1f : (WorldManager.Instance != null ? WorldManager.Instance.GhostAlpha : 0.18f);
            ApplyOwnVisualFactor(factor);
        }

        if (immediate || isActive != _lastActiveState)
        {
            _lastActiveState = isActive;
            OnActiveStateChanged?.Invoke(isActive);
        }
    }

    /// <summary>
    /// Restaura la opacidad y brillo originales de los sprites y luces propios del objeto.
    /// </summary>
    public void RestoreFullOpacity()
    {
        ApplyOwnVisualFactor(1f);
    }

    private void ReparentToWorldRoot(WorldType targetWorld)
    {
        if (WorldManager.Instance == null)
        {
            return;
        }

        Transform root = WorldManager.Instance.GetWorldRoot(targetWorld);
        if (root != null && transform.parent != root)
        {
            transform.SetParent(root, worldPositionStays: true);
        }
    }

    private bool IsUnderAnyWorldRoot()
    {
        if (WorldManager.Instance == null)
        {
            return false;
        }

        Transform realRoot = WorldManager.Instance.RealWorldRoot;
        Transform echoRoot = WorldManager.Instance.EchoWorldRoot;

        return (realRoot != null && transform.IsChildOf(realRoot)) ||
               (echoRoot != null && transform.IsChildOf(echoRoot));
    }

    private void ApplyOwnVisualFactor(float factor)
    {
        if (_cachedSprites != null)
        {
            for (int i = 0; i < _cachedSprites.Length; i++)
            {
                SpriteRenderer sr = _cachedSprites[i];
                if (sr == null)
                {
                    continue;
                }

                float baseAlpha = _originalSpriteAlphas.TryGetValue(sr, out float stored) ? stored : 1f;
                Color c = sr.color;
                c.a = baseAlpha * factor;
                sr.color = c;
            }
        }

        if (_cachedLights != null)
        {
            for (int i = 0; i < _cachedLights.Length; i++)
            {
                Light2D light2D = _cachedLights[i];
                if (light2D == null)
                {
                    continue;
                }

                float baseIntensity = _originalLightIntensities.TryGetValue(light2D, out float stored) ? stored : 1f;
                light2D.intensity = baseIntensity * factor;
            }
        }
    }
}
