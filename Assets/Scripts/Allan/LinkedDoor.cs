using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Reja del Nivel 1 controlada por una placa de presión interdimensional — Autor: Allan Becerra
/// <summary>
/// Reja o puerta controlada por una PressurePlate (incluso desde otra dimensión).
/// Cuando está abierta desactiva su Collider2D sólido y desliza/abre su visual.
/// </summary>
[RequireComponent(typeof(WorldObject))]
public class LinkedDoor : MonoBehaviour
{
    public static event Action<bool> OnAnyDoorStateChanged;

    [Header("Referencias")]
    [SerializeField] private Collider2D solidCollider;
    [SerializeField] private Transform visualTransform;
    [SerializeField] private SpriteRenderer doorRenderer;
    [SerializeField] private Light2D doorLight;

    [Header("Animación de Apertura")]
    [SerializeField] private Vector3 openLocalOffset = new Vector3(0f, 1.35f, 0f);
    [SerializeField] private float slideSpeed = 6f;
    [SerializeField] private Color closedColor = new Color(0.75f, 0.35f, 0.25f, 1f);
    [SerializeField] private Color openColor = new Color(0.25f, 0.9f, 0.7f, 1f);

    public bool IsOpen { get; private set; }

    private Vector3 _closedLocalPos;

    private void Awake()
    {
        if (solidCollider == null)
        {
            solidCollider = GetComponent<Collider2D>();
        }

        if (visualTransform == null)
        {
            visualTransform = transform;
        }

        if (doorRenderer == null)
        {
            doorRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        _closedLocalPos = visualTransform.localPosition;
        ApplyImmediateState();
    }

    private void Update()
    {
        if (visualTransform != null && visualTransform != transform)
        {
            Vector3 targetPos = IsOpen ? _closedLocalPos + openLocalOffset : _closedLocalPos;
            visualTransform.localPosition = Vector3.Lerp(visualTransform.localPosition, targetPos, Time.deltaTime * slideSpeed);
        }
    }

    /// <summary>
    /// Abre o cierra la puerta vinculada.
    /// </summary>
    public void SetOpen(bool open)
    {
        if (IsOpen == open)
        {
            return;
        }

        IsOpen = open;
        ApplyImmediateState();
        OnAnyDoorStateChanged?.Invoke(IsOpen);
    }

    private void ApplyImmediateState()
    {
        if (solidCollider != null)
        {
            solidCollider.enabled = !IsOpen;
        }

        if (doorRenderer != null)
        {
            Color c = IsOpen ? openColor : closedColor;
            c.a = doorRenderer.color.a;
            doorRenderer.color = c;

            if (visualTransform == transform)
            {
                doorRenderer.enabled = !IsOpen;
            }
        }

        if (doorLight != null)
        {
            doorLight.color = IsOpen ? openColor : closedColor;
            doorLight.intensity = IsOpen ? 1.5f : 0.35f;
        }
    }
}
