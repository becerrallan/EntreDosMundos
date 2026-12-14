// Métodos de extensión para consultar el mundo opuesto y su nombre legible — Autor: Allan Becerra
public static class WorldTypeExtensions
{
    public static WorldType GetOpposite(this WorldType world)
    {
        return world == WorldType.Real ? WorldType.Echo : WorldType.Real;
    }

    public static string GetDisplayName(this WorldType world)
    {
        return world == WorldType.Real ? "Mundo Real" : "Mundo de los Ecos";
    }
}
