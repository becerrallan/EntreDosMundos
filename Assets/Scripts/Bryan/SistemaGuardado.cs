using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// Conecta el guardado local con el gestor común y reconstruye los objetivos — Autor: Bryan
[DefaultExecutionOrder(200)]
public sealed class SistemaGuardado : MonoBehaviour
{
    private static string Ruta => Path.Combine(Application.persistentDataPath, "partida.json");
    private static DatosPartida pendiente;
    private static SistemaGuardado activo;
    private static string ultimoNivel;
    private static int puntosEntrada, registrosEntrada;
    private readonly List<string> llaves = new List<string>();
    private bool listo, cambios, pausado;
    private float proximoGuardado;
    private PlayerInventory mochila;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Conectar()
    {
        pendiente = null;
        activo = null;
        ultimoNivel = null;
        GameManager.HayPartidaGuardadaCallback = () => Leer() != null;
        GameManager.GuardarPartidaCallback = Guardar;
        GameManager.CargarPartidaGuardadaCallback = Continuar;
        SceneManager.sceneLoaded -= AlEntrar;
        SceneManager.sceneLoaded += AlEntrar;
    }

    private static DatosPartida Leer()
    {
        try
        {
            if (!File.Exists(Ruta)) return null;
            var datos = JsonUtility.FromJson<DatosPartida>(File.ReadAllText(Ruta));
            if (datos != null && datos.EsValida() && Application.CanStreamedLevelBeLoaded(datos.escena))
                return datos;
        }
        catch (Exception error)
        {
            Debug.LogWarning("No se pudo leer la partida: " + error.Message);
        }
        return null;
    }

    public static bool GuardarAhora()
    {
        guardadoCorrecto = false;
        Guardar();
        return guardadoCorrecto;
    }

    private static bool guardadoCorrecto;

    private static void Escribir(DatosPartida datos)
    {
        try
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            string temporal = Ruta + ".tmp";
            File.WriteAllText(temporal, JsonUtility.ToJson(datos, true));
            if (File.Exists(Ruta)) File.Replace(temporal, Ruta, null);
            else File.Move(temporal, Ruta);
            guardadoCorrecto = true;
        }
        catch (Exception error)
        {
            Debug.LogWarning("No se pudo guardar la partida: " + error.Message);
        }
    }

    private static void Continuar()
    {
        if (pendiente != null || !GameManager.Instance) return;
        pendiente = Leer();
        if (pendiente == null) return;
        Time.timeScale = 1;
        if (PlayerController.CustomSceneLoader != null)
            PlayerController.CustomSceneLoader.Invoke(pendiente.escena);
        else SceneManager.LoadScene(pendiente.escena);
    }

    private static void AlEntrar(Scene escena, LoadSceneMode modo)
    {
        if (modo != LoadSceneMode.Single) return;
        activo = null;
        if (escena.name != "01_Nivel_Jardin" && escena.name != "02_Nivel_Reloj")
        {
            ultimoNivel = null;
            pendiente = null;
            return;
        }
        activo = new GameObject("Guardado de partida").AddComponent<SistemaGuardado>();
    }

    private void Start()
    {
        var g = GameManager.Instance;
        mochila = FindAnyObjectByType<PlayerInventory>();
        var datos = pendiente;
        pendiente = null;
        if (datos != null && datos.escena == g.EscenaActual)
        {
            puntosEntrada = datos.puntosEntrada;
            registrosEntrada = datos.registrosEntrada;
            Restaurar(datos);
        }
        else if (ultimoNivel == g.EscenaActual)
        {
            // Un reintento no puede volver a sumar las mismas piezas.
            var anteriores = g.CopiarObjetosRecolectados();
            if (anteriores.Count > registrosEntrada)
                anteriores.RemoveRange(registrosEntrada, anteriores.Count - registrosEntrada);
            g.RestaurarEstadoPartida(g.EscenaActual, g.Vidas, puntosEntrada, g.TiempoTotalJugado, anteriores);
        }
        else
        {
            puntosEntrada = g.Puntaje;
            registrosEntrada = g.ObjetosRecolectados.Count;
        }
        ultimoNivel = g.EscenaActual;
        LockedDoor.OnAnyLockedDoorOpened += Abrir;
        GoalPedestal.OnAnyPedestalFilled += Colocar;
        GameManager.OnVidasCambiadas += Vida;
        mochila.OnItemChanged += Objeto;
        listo = true;
        cambios = datos == null;
        proximoGuardado = Time.unscaledTime + 10;
    }

    private void Abrir(string llave) { llaves.Add(llave); cambios = true; }
    private void Colocar(GoalPedestal pedestal) => cambios = true;
    private void Vida(int vidas, int maximo) => cambios = true;
    private void Objeto(CarryableItem item) => cambios = true;

    private void OnDestroy()
    {
        LockedDoor.OnAnyLockedDoorOpened -= Abrir;
        GoalPedestal.OnAnyPedestalFilled -= Colocar;
        GameManager.OnVidasCambiadas -= Vida;
        if (mochila) mochila.OnItemChanged -= Objeto;
        if (activo == this) activo = null;
    }

    private void LateUpdate()
    {
        bool pausa = Time.timeScale == 0;
        if (cambios || (pausa && !pausado) || (!pausa && Time.unscaledTime >= proximoGuardado))
        {
            cambios = false;
            proximoGuardado = Time.unscaledTime + 10;
            Guardar();
        }
        pausado = pausa;
    }

    private void OnApplicationQuit() => Guardar();

    private static void Guardar()
    {
        if (!activo || !activo.listo || !GameManager.Instance) return;
        var g = GameManager.Instance;
        if (g.EstaEnDerrota || g.TiempoRestante <= 0 || !LevelGoalManager.Instance) return;
        var datos = new DatosPartida {
            version = 1, escena = g.EscenaActual, vidas = g.Vidas, puntaje = g.Puntaje,
            tiempoTotal = g.TiempoTotalJugado, restante = g.TiempoRestante,
            objetos = g.CopiarObjetosRecolectados(), llavesUsadas = activo.llaves,
            puntosEntrada = puntosEntrada, registrosEntrada = registrosEntrada,
            enMano = activo.mochila.HasItem ? activo.mochila.CurrentItem.name : "",
            pedestales = new List<string>(), piezas = new List<string>(),
            sueltos = new List<string>(), posiciones = new List<Vector3>(), ecos = new List<bool>()
        };
        if (LevelGoalManager.Instance.IsCompleted)
        {
            // El portal del jardín da paso al segundo nivel. Una victoria cierra la partida.
            if (g.EscenaActual == "02_Nivel_Reloj")
            {
                datos.escena = "03_Final";
                Escribir(datos);
                return;
            }
            datos.escena = "02_Nivel_Reloj";
            datos.restante = 270;
            datos.puntosEntrada = g.Puntaje;
            datos.registrosEntrada = datos.objetos.Count;
            datos.enMano = "";
            datos.llavesUsadas = new List<string>();
        }
        else
        {
            foreach (var pedestal in LevelGoalManager.Instance.Pedestals)
            {
                if (!pedestal.IsFilled) continue;
                var pieza = pedestal.GetComponentInChildren<CarryableItem>();
                if (!pieza) return;
                datos.pedestales.Add(pedestal.name);
                datos.piezas.Add(pieza.name);
            }
            foreach (var item in FindObjectsByType<CarryableItem>())
            {
                if (item.IsCarried || item.IsLockedInGoal || activo.llaves.Contains(item.DisplayName)) continue;
                datos.sueltos.Add(item.name);
                datos.posiciones.Add(item.transform.position);
                datos.ecos.Add(item.WorldObj.BelongsToWorld == WorldType.Echo);
            }
        }
        if (datos.EsValida()) Escribir(datos);
    }

    private void Restaurar(DatosPartida datos)
    {
        var g = GameManager.Instance;
        var items = new Dictionary<string, CarryableItem>();
        foreach (var item in FindObjectsByType<CarryableItem>()) items[item.name] = item;
        foreach (string nombre in datos.llavesUsadas)
        {
            foreach (var item in items.Values)
                if (item && item.DisplayName == nombre) mochila.PickUp(item);
            foreach (var puerta in FindObjectsByType<LockedDoor>())
                if (puerta.CanInteract(mochila.gameObject)) puerta.Interact(mochila.gameObject);
            llaves.Add(nombre);
        }
        for (int i = 0; i < datos.piezas.Count; i++)
        {
            foreach (var pedestal in LevelGoalManager.Instance.Pedestals)
                if (pedestal.name == datos.pedestales[i] && items.TryGetValue(datos.piezas[i], out var pieza))
                {
                    mochila.PickUp(pieza);
                    pedestal.Interact(mochila.gameObject);
                }
        }
        for (int i = 0; i < datos.sueltos.Count; i++)
            if (items.TryGetValue(datos.sueltos[i], out var item))
                item.OnDropped(datos.posiciones[i], datos.ecos[i] ? WorldType.Echo : WorldType.Real);
        if (items.TryGetValue(datos.enMano, out var carga)) mochila.PickUp(carga);
        // Las interacciones anteriores emiten eventos de puntos. Reponer el total exacto una vez.
        g.RestaurarEstadoPartida(datos.escena, datos.vidas, datos.puntaje, datos.tiempoTotal, datos.objetos);
        g.TiempoRestante = datos.restante;
    }
}
