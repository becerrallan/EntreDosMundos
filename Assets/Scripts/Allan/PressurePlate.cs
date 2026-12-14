using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Placa de presión interdimensional del Nivel 1 activada por piedra rúnica — Autor: Allan Becerra
/// <summary>
/// Placa de presión interdimensional (Nivel 1).
/// Al dejar una PiedraRunica sobre la placa en el Mundo Ecos, abre y mantiene
/// abiertas las LinkedDoor vinculadas incluso cuando el jugador vuelve al Mundo Real.
/// </summary>
[RequireComponent(typeof(WorldObject))]
public class PressurePlate : MonoBehaviour
{
    public static event Action<bool> OnAnyPlateStateChanged;
    public event Action<bool> OnPlateStateChanged;

    [Header("Detección")]
    [SerializeField] private string requiredItemId = "PiedraRunica";
    [SerializeField] private bool allowPlayerWeight = false;
    [SerializeField] private float detectionRadius = 0.65f;

    [Header("Puertas Vinculadas")]
    [SerializeField] private List<LinkedDoor> linkedDoors = new List<LinkedDoor>();

    [Header("Visuales")]
    [SerializeField] private SpriteRenderer plateRenderer;
    [SerializeField] private LineRenderer energyConduit;
    [SerializeField] private Color unpressedColor = new Color(0.28f, 0.45f, 0.65f, 1f);
    [SerializeField] private Color pressedColor = new Color(0.2f, 1f, 0.8f, 1f);
    [SerializeField] private Light2D plateLight;
    [SerializeField] private float unpressedLightIntensity = 0.3f;
    [SerializeField] private float pressedLightIntensity = 1.8f;

    public bool IsPressed { get; private set; }

    private WorldObject _worldObject;

    private void Awake()
    {
        _worldObject = GetComponent<WorldObject>();
        if (plateRenderer == null)
        {
            plateRenderer = GetComponent<SpriteRenderer>();
        }

        ApplyVisualState();
    }

    private void Start()
    {
        NotifyDoors(IsPressed);
    }

    private void FixedUpdate()
    {
        bool detected = CheckWeightPresent();
        if (detected != IsPressed)
        {
            IsPressed = detected;
            ApplyVisualState();
            NotifyDoors(IsPressed);
            OnPlateStateChanged?.Invoke(IsPressed);
            OnAnyPlateStateChanged?.Invoke(IsPressed);
        }
    }

    private bool CheckWeightPresent()
    {
        WorldType plateWorld = _worldObject != null ? _worldObject.BelongsToWorld : WorldType.Echo;
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, detectionRadius);

        for (int i = 0; i < hits.Length; i++)
        {
            Collider2D hit = hits[i];
            if (hit == null || hit.gameObject == gameObject)
            {
                continue;
            }

            CarryableItem item = hit.GetComponent<CarryableItem>();
            if (item == null)
            {
                item = hit.GetComponentInParent<CarryableItem>();
            }

            if (item != null && !item.IsCarried && item.MatchesId(requiredItemId))
            {
                WorldType itemWorld = item.WorldObj != null ? item.WorldObj.BelongsToWorld : plateWorld;
                if (itemWorld == plateWorld)
                {
                    return true;
                }
            }

            if (allowPlayerWeight && hit.CompareTag("Player"))
            {
                if (WorldManager.Instance == null || WorldManager.Instance.CurrentWorld == plateWorld)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void NotifyDoors(bool open)
    {
        for (int i = 0; i < linkedDoors.Count; i++)
        {
            if (linkedDoors[i] != null)
            {
                linkedDoors[i].SetOpen(open);
            }
        }
    }

    private void ApplyVisualState()
    {
        if (plateRenderer != null)
        {
            Color c = IsPressed ? pressedColor : unpressedColor;
            c.a = plateRenderer.color.a;
            plateRenderer.color = c;
        }

        if (plateLight != null)
        {
            plateLight.color = IsPressed ? pressedColor : unpressedColor;
            plateLight.intensity = IsPressed ? pressedLightIntensity : unpressedLightIntensity;
        }

        if (energyConduit != null)
        {
            Color conduitColor = IsPressed
                ? new Color(0.22f, 1f, 0.78f, 0.92f)
                : new Color(0.45f, 0.55f, 0.72f, 0.28f);
            energyConduit.startColor = conduitColor;
            energyConduit.endColor = conduitColor;
            energyConduit.startWidth = IsPressed ? 0.14f : 0.06f;
            energyConduit.endWidth = IsPressed ? 0.14f : 0.06f;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = IsPressed ? Color.green : Color.cyan;
        Gizmos.DrawWireSphere(transform.position, detectionRadius);

        if (linkedDoors != null)
        {
            Gizmos.color = Color.yellow;
            for (int i = 0; i < linkedDoors.Count; i++)
            {
                if (linkedDoors[i] != null)
                {
                    Gizmos.DrawLine(transform.position, linkedDoors[i].transform.position);
                }
            }
        }
    }
}
