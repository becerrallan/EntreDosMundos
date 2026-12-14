// Traslado entre cámaras — Autor: Bryan
using System;
using UnityEngine;

/// <summary>
/// Espejo teletransportador del Nivel 2 (activo en el Mundo Ecos) que conecta
/// dos cámaras cerradas con cooldown anti-bucle.
/// </summary>
[RequireComponent(typeof(WorldObject))]
[RequireComponent(typeof(Collider2D))]
public class WarpMirror : MonoBehaviour, IInteractable
{
    public static event Action OnAnyWarpMirrorUsed;

    [Header("Conexión")]
    [SerializeField] private WarpMirror destinationMirror;
    [SerializeField] private Transform customArrivalPoint;
    [SerializeField] private bool warpOnTouch = true;
    [SerializeField] private float warpCooldown = 0.85f;

    public Transform InteractionTransform => transform;
    public int InteractionPriority => 12;

    private WorldObject _worldObject;
    private float _cooldownUntil;

    private void Awake()
    {
        _worldObject = GetComponent<WorldObject>();
        Collider2D col = GetComponent<Collider2D>();
        col.isTrigger = true;
    }

    public bool CanInteract(GameObject interactor)
    {
        return destinationMirror != null &&
               Time.time >= _cooldownUntil &&
               (_worldObject == null || _worldObject.IsInActiveWorld);
    }

    public void Interact(GameObject interactor)
    {
        if (interactor != null)
        {
            TryWarp(interactor);
        }
    }

    public string GetInteractionPrompt(GameObject interactor)
    {
        if (!CanInteract(interactor))
        {
            return string.Empty;
        }

        return "[E] Cruzar Espejo Astral";
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!warpOnTouch || !other.CompareTag("Player"))
        {
            return;
        }

        TryWarp(other.gameObject);
    }

    private void TryWarp(GameObject playerObject)
    {
        if (destinationMirror == null || Time.time < _cooldownUntil)
        {
            return;
        }

        if (_worldObject != null && !_worldObject.IsInActiveWorld)
        {
            return;
        }

        Vector3 arrival = destinationMirror.GetArrivalPosition();

        // Activar cooldown en ambos espejos para evitar bucles infinitos.
        _cooldownUntil = Time.time + warpCooldown;
        destinationMirror.SetCooldown(warpCooldown);

        PlayerController player = playerObject.GetComponent<PlayerController>();
        if (player != null)
        {
            player.TeleportTo(arrival);
        }
        else
        {
            playerObject.transform.position = arrival;
        }

        OnAnyWarpMirrorUsed?.Invoke();
    }

    public Vector3 GetArrivalPosition()
    {
        return customArrivalPoint != null ? customArrivalPoint.position : transform.position;
    }

    public void SetCooldown(float duration)
    {
        _cooldownUntil = Mathf.Max(_cooldownUntil, Time.time + duration);
    }

    private void OnDrawGizmosSelected()
    {
        if (destinationMirror != null)
        {
            Gizmos.color = new Color(0.75f, 0.3f, 1f, 0.85f);
            Gizmos.DrawLine(transform.position, destinationMirror.GetArrivalPosition());
        }
    }
}
