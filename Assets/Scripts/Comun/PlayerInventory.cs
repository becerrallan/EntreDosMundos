using System;
using UnityEngine;

// Inventario de un objeto que acompaña al jugador entre dimensiones — Autor: Allan Becerra
/// <summary>
/// Inventario de 1 solo objeto para el jugador.
/// El objeto cargado es hijo de HoldPoint y viaja con el jugador entre dimensiones.
/// </summary>
public class PlayerInventory : MonoBehaviour
{
    public static event Action<CarryableItem> OnAnyItemPickedUp;
    public static event Action<CarryableItem> OnAnyItemDropped;

    /// <summary>
    /// Evento local cada vez que cambia el objeto cargado (null si las manos quedan vacías).
    /// </summary>
    public event Action<CarryableItem> OnItemChanged;

    [Header("Referencias")]
    [SerializeField] private Transform holdPoint;

    [Header("Soltar Objeto")]
    [SerializeField] private float dropDistance = 0.6f;
    [SerializeField] private float dropWallCheckRadius = 0.25f;

    public CarryableItem CurrentItem { get; private set; }
    public bool HasItem => CurrentItem != null;
    public Transform HoldPoint => holdPoint;

    private void Awake()
    {
        if (holdPoint == null)
        {
            GameObject go = new GameObject("HoldPoint");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            holdPoint = go.transform;
        }
    }

    /// <summary>
    /// Comprueba si el jugador carga un objeto con el itemId especificado.
    /// </summary>
    public bool HasItemWithId(string itemId)
    {
        return CurrentItem != null && CurrentItem.MatchesId(itemId);
    }

    /// <summary>
    /// Recoge un CarryableItem si las manos están vacías.
    /// </summary>
    public bool PickUp(CarryableItem item)
    {
        if (item == null || HasItem)
        {
            return false;
        }

        CurrentItem = item;
        CurrentItem.OnPickedUp(holdPoint);

        OnItemChanged?.Invoke(CurrentItem);
        OnAnyItemPickedUp?.Invoke(CurrentItem);
        return true;
    }

    /// <summary>
    /// Suelta el objeto actual en la dimensión activa en este momento.
    /// </summary>
    public bool DropCurrentItem(Vector2 facingDirection)
    {
        if (!HasItem)
        {
            return false;
        }

        CarryableItem droppedItem = CurrentItem;

        WorldType activeWorld = WorldManager.Instance != null
            ? WorldManager.Instance.CurrentWorld
            : WorldType.Real;

        if (!TryGetDropPosition(facingDirection, activeWorld, out Vector3 dropPos))
        {
            return false;
        }

        CurrentItem = null;
        droppedItem.OnDropped(dropPos, activeWorld);

        OnItemChanged?.Invoke(null);
        OnAnyItemDropped?.Invoke(droppedItem);
        return true;
    }

    /// <summary>
    /// Desvincula el objeto actual para colocarlo en un GoalPedestal.
    /// </summary>
    public CarryableItem DetachCurrentItemForGoal()
    {
        if (!HasItem)
        {
            return null;
        }

        CarryableItem item = CurrentItem;
        CurrentItem = null;
        OnItemChanged?.Invoke(null);
        return item;
    }

    /// <summary>
    /// Consume y destruye el objeto actual (por ejemplo, LlaveAstral al abrir LockedDoor).
    /// </summary>
    public void ConsumeCurrentItem()
    {
        if (!HasItem)
        {
            return;
        }

        CarryableItem item = CurrentItem;
        CurrentItem = null;
        OnItemChanged?.Invoke(null);
        Destroy(item.gameObject);
    }

    /// <summary>
    /// Devuelve el objeto cargado a su posición y mundo original (usado por ShadowPatrol).
    /// </summary>
    public void ReturnHeldItemToOrigin()
    {
        if (!HasItem)
        {
            return;
        }

        CarryableItem item = CurrentItem;
        CurrentItem = null;
        item.ResetToOrigin();
        OnItemChanged?.Invoke(null);
    }

    private bool TryGetDropPosition(Vector2 facingDirection, WorldType world, out Vector3 position)
    {
        Vector2 origin = transform.position;
        Vector2 direction = facingDirection.sqrMagnitude > 0.01f ? facingDirection.normalized : Vector2.down;
        position = transform.position;
        int walls = WorldManager.Instance != null ? WorldManager.Instance.GetWallMask(world).value : 0;

        // Comprueba todo el trayecto para no atravesar rejas finas al soltar.
        if (!Physics2D.CircleCast(origin, dropWallCheckRadius, direction, dropDistance, walls))
        {
            position += (Vector3)(direction * dropDistance);
            return true;
        }

        // Si la pared está delante, intenta dejarlo a los pies. Si tampoco cabe, consérvalo.
        return !Physics2D.OverlapCircle(origin, dropWallCheckRadius, walls);
    }
}
