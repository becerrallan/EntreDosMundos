using System;
using System.Collections.Generic;

// Instantánea serializable de una partida y de los mecanismos del nivel — Autor: Bryan
[Serializable]
public sealed class DatosPartida
{
    public int version;
    public string escena;
    public int vidas;
    public int puntaje;
    public float tiempoTotal;
    public float restante;
    public List<RegistroObjeto> objetos;
    public List<string> llavesUsadas;
    public List<string> pedestales;
    public List<string> piezas;
    public List<string> sueltos;
    public List<UnityEngine.Vector3> posiciones;
    public List<bool> ecos;
    public string enMano;
    public int puntosEntrada;
    public int registrosEntrada;

    public bool EsValida()
    {
        if (version != 1 || (escena != "01_Nivel_Jardin" && escena != "02_Nivel_Reloj"))
            return false;
        if (vidas < 1 || vidas > 3 || puntaje < 0 || puntosEntrada < 0 || puntosEntrada > puntaje ||
            !(tiempoTotal >= 0 && tiempoTotal < float.MaxValue) ||
            !(restante > 0 && restante <= (escena == "01_Nivel_Jardin" ? 240 : 270)))
            return false;
        if (objetos == null || llavesUsadas == null || pedestales == null || piezas == null ||
            sueltos == null || posiciones == null || ecos == null || registrosEntrada < 0 ||
            objetos.Count != registrosEntrada + piezas.Count || piezas.Count > 2 ||
            piezas.Count != pedestales.Count || posiciones.Count != sueltos.Count ||
            ecos.Count != sueltos.Count || enMano == null) return false;

        foreach (var item in objetos)
            if (item == null || string.IsNullOrEmpty(item.Id) || item.Puntos < 0) return false;
        foreach (var p in posiciones)
            if (!(Math.Abs(p.x) < 25 && Math.Abs(p.y) < 25 && Math.Abs(p.z) < 5)) return false;
        var nombres = new HashSet<string>();
        foreach (var lista in new[]{llavesUsadas, pedestales, piezas, sueltos})
            foreach (var nombre in lista)
                if (string.IsNullOrWhiteSpace(nombre) || !nombres.Add(nombre)) return false;
        return !nombres.Contains(enMano);
    }
}
