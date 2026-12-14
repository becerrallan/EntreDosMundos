using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Pedestal interactuable que recibe objetos meta del nivel — Autor: Allan Becerra
/// <summary>
/// Pedestal o ranura objetivo donde el jugador coloca un objeto específico (SemillaLuz,
/// Engranaje, CristalLunar o PenduloEstelar) en el Mundo Real.
/// </summary>
[RequireComponent(typeof(WorldObject))]
public class GoalPedestal : MonoBehaviour, IInteractable
{
    public static event Action<GoalPedestal> OnAnyPedestalFilled;
    public event Action<GoalPedestal> OnPedestalFilled;

    [Header("Configuración del Pedestal")]
    [SerializeField] private string requiredItemId = "SemillaLuz";
    [SerializeField] private string requiredDisplayName = "Semilla de Luz";
    [SerializeField] private Transform itemSocket;

    [Header("Feedback Visual")]
    [SerializeField] private SpriteRenderer pedestalRenderer;
    [SerializeField] private Color emptyColor = new Color(0.55f, 0.55f, 0.6f, 1f);
    [SerializeField] private Color filledColor = new Color(1f, 0.88f, 0.35f, 1f);
    [SerializeField] private Light2D pedestalLight;
    [SerializeField] private float emptyLightIntensity = 0.25f;
    [SerializeField] private float filledLightIntensity = 1.6f;

    public bool IsFilled { get; private set; }
    public string RequiredItemId => requiredItemId;
    public string RequiredDisplayName => requiredDisplayName;
    public Transform InteractionTransform => transform;
    public int InteractionPriority => 15;

    private WorldObject _worldObject;

    private void Awake()
    {
        _worldObject = GetComponent<WorldObject>();

        if (pedestalRenderer == null)
        {
            pedestalRenderer = GetComponent<SpriteRenderer>();
        }

        if (itemSocket == null)
        {
            GameObject socket = new GameObject("ItemSocket");
            socket.transform.SetParent(transform, false);
            socket.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            itemSocket = socket.transform;
        }

        ApplyVisualState();
    }

    public bool CanInteract(GameObject interactor)
    {
        if (IsFilled || interactor == null)
        {
            return false;
        }

        if (_worldObject != null && !_worldObject.IsInActiveWorld)
        {
            return false;
        }

        PlayerInventory inventory = interactor.GetComponent<PlayerInventory>();
        return inventory != null && inventory.HasItemWithId(requiredItemId);
    }

    public void Interact(GameObject interactor)
    {
        if (!CanInteract(interactor))
        {
            return;
        }

        PlayerInventory inventory = interactor.GetComponent<PlayerInventory>();
        CarryableItem placedItem = inventory.DetachCurrentItemForGoal();
        if (placedItem == null)
        {
            return;
        }

        IsFilled = true;
        WorldType pedestalWorld = _worldObject != null ? _worldObject.BelongsToWorld : WorldType.Real;
        placedItem.OnPlacedInPedestal(itemSocket, pedestalWorld);

        ApplyVisualState();

        OnPedestalFilled?.Invoke(this);
        OnAnyPedestalFilled?.Invoke(this);
    }

    public string GetInteractionPrompt(GameObject interactor)
    {
        if (IsFilled)
        {
            return string.Empty;
        }

        if (_worldObject != null && !_worldObject.IsInActiveWorld)
        {
            return string.Empty;
        }

        PlayerInventory inventory = interactor != null ? interactor.GetComponent<PlayerInventory>() : null;
        if (inventory != null && inventory.HasItemWithId(requiredItemId))
        {
            return $"[E] Colocar {requiredDisplayName}";
        }

        return $"Requiere: {requiredDisplayName}";
    }

    private void ApplyVisualState()
    {
        if (pedestalRenderer != null)
        {
            Color target = IsFilled ? filledColor : emptyColor;
            target.a = pedestalRenderer.color.a;
            pedestalRenderer.color = target;
        }

        if (pedestalLight != null)
        {
            pedestalLight.intensity = IsFilled ? filledLightIntensity : emptyLightIntensity;
            pedestalLight.color = IsFilled ? filledColor : Color.white;
        }
    }
}
