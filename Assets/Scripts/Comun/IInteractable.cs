using UnityEngine;

// Interfaz común para todos los objetos interactuables con tecla E — Autor: Allan Becerra
/// <summary>
/// Contrato común para todos los objetos con los que el jugador puede interactuar con la tecla E
/// (objetos cargables, pedestales, puertas cerradas con llave, espejos, etc.).
/// </summary>
public interface IInteractable
{
    /// <summary>
    /// Transform de referencia para calcular la cercanía al jugador.
    /// </summary>
    Transform InteractionTransform { get; }

    /// <summary>
    /// Prioridad al haber varios interactuables en rango (mayor número = mayor prioridad).
    /// Ejemplo: Pedestales o Puertas (10) sobre objetos en el suelo (5).
    /// </summary>
    int InteractionPriority { get; }

    /// <summary>
    /// Indica si el jugador puede interactuar actualmente con este objeto.
    /// </summary>
    bool CanInteract(GameObject interactor);

    /// <summary>
    /// Ejecuta la acción de interacción.
    /// </summary>
    void Interact(GameObject interactor);

    /// <summary>
    /// Devuelve el texto de ayuda para el HUD (por ejemplo: "[E] Recoger Semilla de Luz").
    /// Puede devolver cadena vacía si no debe mostrarse aviso.
    /// </summary>
    string GetInteractionPrompt(GameObject interactor);
}
