using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Resume las recompensas por nivel sin confundirlas con las bonificaciones — Autor: Bryan
public static class ResumenEstadisticasLinq
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Conectar()
    {
        FinalSceneUI.FormateadorResumenExterno = Formatear;
    }

    public static string Formatear(IReadOnlyList<RegistroObjeto> registros)
    {
        if (registros == null || registros.Count == 0) return "Sin objetos registrados";
        var lineas = new List<string>();
        foreach (var escena in new[] { "01_Nivel_Jardin", "02_Nivel_Reloj" })
        {
            var objetos = registros.Where(r => r != null && r.Escena == escena)
                .OrderByDescending(r => r.Puntos).ThenBy(r => r.SegundoDeCaptura).ToList();
            if (objetos.Count == 0) continue;
            string nivel = escena == "01_Nivel_Jardin" ? "Jardín Olvidado" : "Observatorio Astral";
            lineas.Add($"{nivel}   ·   {objetos.Count} / 3   ·   {objetos.Sum(r => r.Puntos)} pts");
            lineas.Add(string.Join("  ·  ", objetos.GroupBy(r => r.Nombre)
                .Select(g => g.Count() > 1 ? $"{g.Key} × {g.Count()}" : g.Key)));
        }
        int extra = GameManager.Instance ? GameManager.Instance.Puntaje - registros.Sum(r => r.Puntos) : 0;
        if (extra > 0) lineas.Add($"Puertas y tiempo restante   +{extra} pts");
        return string.Join("\n", lineas);
    }
}
