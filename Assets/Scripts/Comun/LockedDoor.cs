using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Puerta interactuable que consume su llave configurada al abrirse — Autor: Allan Becerra
/// <summary>
/// Puerta que consume la llave configurada para ella al abrirse con E.
/// </summary>
[RequireComponent(typeof(WorldObject))]
public class LockedDoor : MonoBehaviour, IInteractable
{
    public static event Action<string> OnAnyLockedDoorOpened;

    [Header("Llave Requerida")]
    [SerializeField] private string requiredKeyId = "LlaveAstral";
    [SerializeField] private string requiredKeyDisplayName = "Llave Astral";

    [Header("Referencias")]
    [SerializeField] private Collider2D solidCollider;
    [SerializeField] private Collider2D interactTriggerCollider;
    [SerializeField] private SpriteRenderer doorRenderer;
    [SerializeField] private Light2D doorLight;

    public bool IsUnlocked { get; private set; }
    public Transform InteractionTransform => transform;
    public int InteractionPriority => 18;

    private WorldObject _worldObject;

    private void Awake()
    {
        _worldObject = GetComponent<WorldObject>();

        if (solidCollider == null)
        {
            solidCollider = GetComponent<Collider2D>();
        }

        if (doorRenderer == null)
        {
            doorRenderer = GetComponentInChildren<SpriteRenderer>();
        }
    }

    public bool CanInteract(GameObject interactor)
    {
        if (IsUnlocked || interactor == null)
        {
            return false;
        }

        if (_worldObject != null && !_worldObject.IsInActiveWorld)
        {
            return false;
        }

        PlayerInventory inventory = interactor.GetComponent<PlayerInventory>();
        return inventory != null && inventory.HasItemWithId(requiredKeyId);
    }

    public void Interact(GameObject interactor)
    {
        if (!CanInteract(interactor))
        {
            return;
        }

        PlayerInventory inventory = interactor.GetComponent<PlayerInventory>();
        inventory.ConsumeCurrentItem();

        UnlockDoor();
    }

    public string GetInteractionPrompt(GameObject interactor)
    {
        if (IsUnlocked)
        {
            return string.Empty;
        }

        if (_worldObject != null && !_worldObject.IsInActiveWorld)
        {
            return string.Empty;
        }

        PlayerInventory inventory = interactor != null ? interactor.GetComponent<PlayerInventory>() : null;
        if (inventory != null && inventory.HasItemWithId(requiredKeyId))
        {
            return $"[E] Abrir puerta con {requiredKeyDisplayName}";
        }

        return $"Cerrada — Requiere: {requiredKeyDisplayName}";
    }

    private void UnlockDoor()
    {
        IsUnlocked = true;

        if (solidCollider != null)
        {
            solidCollider.enabled = false;
        }

        if (interactTriggerCollider != null)
        {
            interactTriggerCollider.enabled = false;
        }

        if (doorRenderer != null)
        {
            doorRenderer.enabled = false;
        }

        if (doorLight != null)
        {
            doorLight.enabled = false;
        }

        OnAnyLockedDoorOpened?.Invoke(requiredKeyDisplayName);
    }
}
