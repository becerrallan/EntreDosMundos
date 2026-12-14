using System;
using UnityEngine;

// Objeto cargable que implementa IInteractable y viaja entre dimensiones — Autor: Allan Becerra
/// <summary>
/// Objeto transportable que el jugador puede recoger con E, llevar entre dimensiones
/// y soltar en el mundo que esté activo en ese momento.
/// </summary>
[RequireComponent(typeof(WorldObject))]
[RequireComponent(typeof(Collider2D))]
public class CarryableItem : MonoBehaviour, IInteractable
{
    [Header("Identidad del Objeto")]
    [SerializeField] private string itemId = "SemillaLuz";
    [SerializeField] private string displayName = "Semilla de Luz";
    [SerializeField] private Sprite iconSprite;

    [Header("Visual al Cargar")]
    [SerializeField] private int carriedSortingOrderOffset = 15;

    public string ItemId => itemId;
    public string DisplayName => displayName;
    public Sprite IconSprite => iconSprite != null ? iconSprite : (_spriteRenderer != null ? _spriteRenderer.sprite : null);
    public WorldObject WorldObj => _worldObject;
    public bool IsCarried => _worldObject != null && _worldObject.IsCarried;
    public bool IsLockedInGoal { get; private set; }

    public Transform InteractionTransform => transform;
    public int InteractionPriority => 5;

    private WorldObject _worldObject;
    private Collider2D _collider2D;
    private SpriteRenderer _spriteRenderer;
    private Vector3 _initialPosition;
    private WorldType _initialWorld;
    private int _originalSortingOrder;
    private bool _originRecorded;

    private void Awake()
    {
        _worldObject = GetComponent<WorldObject>();
        _collider2D = GetComponent<Collider2D>();
        _spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (_spriteRenderer != null)
        {
            _originalSortingOrder = _spriteRenderer.sortingOrder;
        }
    }

    private void Start()
    {
        RecordOriginIfNeeded();
    }

    private void RecordOriginIfNeeded()
    {
        if (_originRecorded)
        {
            return;
        }

        _initialPosition = transform.position;
        _initialWorld = _worldObject != null ? _worldObject.BelongsToWorld : WorldType.Real;
        _originRecorded = true;
    }

    public bool CanInteract(GameObject interactor)
    {
        if (IsCarried || IsLockedInGoal || interactor == null)
        {
            return false;
        }

        if (_worldObject != null && !_worldObject.IsInActiveWorld)
        {
            return false;
        }

        PlayerInventory inventory = interactor.GetComponent<PlayerInventory>();
        return inventory != null && !inventory.HasItem;
    }

    public void Interact(GameObject interactor)
    {
        if (!CanInteract(interactor))
        {
            return;
        }

        PlayerInventory inventory = interactor.GetComponent<PlayerInventory>();
        if (inventory != null)
        {
            inventory.PickUp(this);
        }
    }

    public string GetInteractionPrompt(GameObject interactor)
    {
        if (IsCarried || IsLockedInGoal)
        {
            return string.Empty;
        }

        if (_worldObject != null && !_worldObject.IsInActiveWorld)
        {
            return string.Empty;
        }

        PlayerInventory inventory = interactor != null ? interactor.GetComponent<PlayerInventory>() : null;
        if (inventory != null && inventory.HasItem)
        {
            return string.Empty;
        }

        return $"[E] Recoger {displayName}";
    }

    /// <summary>
    /// Llamado por PlayerInventory cuando el jugador recoge este objeto.
    /// </summary>
    public void OnPickedUp(Transform holdPoint)
    {
        RecordOriginIfNeeded();

        if (_collider2D != null)
        {
            _collider2D.enabled = false;
        }

        transform.SetParent(holdPoint, worldPositionStays: false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;

        if (_spriteRenderer != null)
        {
            _spriteRenderer.sortingOrder = _originalSortingOrder + carriedSortingOrderOffset;
        }

        if (_worldObject != null)
        {
            _worldObject.SetCarried(true);
        }
    }

    /// <summary>
    /// Llamado por PlayerInventory cuando el jugador suelta este objeto en el mundo activo.
    /// </summary>
    public void OnDropped(Vector3 worldPosition, WorldType targetWorld)
    {
        transform.SetParent(null, worldPositionStays: true);
        transform.position = worldPosition;
        transform.rotation = Quaternion.identity;

        if (_spriteRenderer != null)
        {
            _spriteRenderer.sortingOrder = _originalSortingOrder;
        }

        if (_worldObject != null)
        {
            _worldObject.SetCarried(false);
            _worldObject.SetWorld(targetWorld, reparentToRoot: true);
        }

        if (_collider2D != null)
        {
            _collider2D.enabled = true;
        }
    }

    /// <summary>
    /// Coloca el objeto permanentemente dentro de un GoalPedestal.
    /// </summary>
    public void OnPlacedInPedestal(Transform socketPoint, WorldType pedestalWorld)
    {
        IsLockedInGoal = true;

        if (_collider2D != null)
        {
            _collider2D.enabled = false;
        }

        transform.SetParent(socketPoint, worldPositionStays: false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;

        if (_spriteRenderer != null)
        {
            _spriteRenderer.sortingOrder = _originalSortingOrder + 2;
        }

        if (_worldObject != null)
        {
            _worldObject.SetCarried(false);
            _worldObject.SetWorld(pedestalWorld, reparentToRoot: false);
        }
    }

    /// <summary>
    /// Devuelve el objeto a su posición y dimensión original (usado por ShadowPatrol).
    /// </summary>
    public void ResetToOrigin()
    {
        RecordOriginIfNeeded();
        IsLockedInGoal = false;

        transform.SetParent(null, worldPositionStays: true);
        transform.position = _initialPosition;
        transform.rotation = Quaternion.identity;

        if (_spriteRenderer != null)
        {
            _spriteRenderer.sortingOrder = _originalSortingOrder;
        }

        if (_worldObject != null)
        {
            _worldObject.SetCarried(false);
            _worldObject.SetWorld(_initialWorld, reparentToRoot: true);
        }

        if (_collider2D != null)
        {
            _collider2D.enabled = true;
        }
    }

    public bool MatchesId(string targetId)
    {
        if (string.IsNullOrWhiteSpace(targetId))
        {
            return true;
        }

        return string.Equals(itemId?.Trim(), targetId.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
