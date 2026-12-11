using System;

/// <summary>
/// Representa las dos dimensiones jugables de "Ecos del Umbral".
/// </summary>
public enum WorldType
{
    Real = 0,
    Echo = 1
}

/// <summary>
/// Motivo por el cual se canceló un intento de cambio de mundo.
/// </summary>
public enum ShiftBlockReason
{
    WallObstructed,
    NoShiftZone,
    Cooldown
}

/// <summary>
/// Métodos de utilidad para trabajar con WorldType de forma limpia.
/// </summary>
public static class WorldTypeExtensions
{
    /// <summary>
    /// Devuelve el mundo opuesto (Real -> Echo, Echo -> Real).
    /// </summary>
    public static WorldType GetOpposite(this WorldType world)
    {
        return world == WorldType.Real ? WorldType.Echo : WorldType.Real;
    }

    /// <summary>
    /// Devuelve el nombre legible del mundo para mostrar en la UI.
    /// </summary>
    public static string GetDisplayName(this WorldType world)
    {
        return world == WorldType.Real ? "Mundo Real" : "Mundo de los Ecos";
    }
}
