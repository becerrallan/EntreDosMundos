using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Gestor global persistente de vidas, puntaje, tiempo, objetos y eventos de partida — Autor: Allan Becerra
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public static event Action<int, int> OnVidasCambiadas;
    public static event Action<int> OnPuntajeCambiado;
    public static event Action<float> OnTiempoCambiado;
    public static event Action<string> OnDerrota;
    public static event Action<RegistroObjeto> OnObjetoRegistrado;

    public static Func<bool> HayPartidaGuardadaCallback { get; set; }
    public static Action CargarPartidaGuardadaCallback { get; set; }
    public static Action GuardarPartidaCallback { get; set; }

    [Header("Estado Global")]
    [SerializeField] private int vidasMaximas = 3;
    [SerializeField] private int vidas = 3;
    [SerializeField] private int puntaje = 0;
    [SerializeField] private float tiempoLimiteNivel1 = 240f;
    [SerializeField] private float tiempoLimiteNivel2 = 270f;
    [SerializeField] private float duracionInvulnerabilidad = 1.25f;

    [Header("Registro de Progreso")]
    [SerializeField] private List<RegistroObjeto> objetosRecolectados = new List<RegistroObjeto>();

    private float _tiempoLimiteActual = 240f;
    private float _tiempoRestante = 240f;
    private float _tiempoTotalJugado;
    private float _ultimoAvisoTiempo = -1f;
    private bool _temporizadorActivo;
    private bool _nivelCompletado;
    private bool _estaEnDerrota;
    private bool _esInvulnerable;
    private string _escenaActual = "00_MainMenu";
    private Coroutine _corrutinaInvulnerabilidad;

    public int VidasMaximas
    {
        get => vidasMaximas;
        set
        {
            vidasMaximas = Mathf.Max(1, value);
            if (vidas > vidasMaximas)
            {
                Vidas = vidasMaximas;
            }
        }
    }

    public int Vidas
    {
        get => vidas;
        set
        {
            int validado = Mathf.Clamp(value, 0, vidasMaximas);
            if (vidas == validado)
            {
                return;
            }

            vidas = validado;
            OnVidasCambiadas?.Invoke(vidas, vidasMaximas);

            if (vidas <= 0 && !_estaEnDerrota)
            {
                DispararDerrota("Te quedaste sin vidas.");
            }
        }
    }

    public int Puntaje
    {
        get => puntaje;
        set
        {
            int validado = Mathf.Max(0, value);
            if (puntaje == validado)
            {
                return;
            }

            puntaje = validado;
            OnPuntajeCambiado?.Invoke(puntaje);
        }
    }

    public float TiempoLimiteActual
    {
        get => _tiempoLimiteActual;
        set => _tiempoLimiteActual = Mathf.Clamp(value, 30f, 900f);
    }

    public float TiempoRestante
    {
        get => _tiempoRestante;
        set
        {
            float validado = Mathf.Max(0f, value);
            _tiempoRestante = validado;
            OnTiempoCambiado?.Invoke(_tiempoRestante);
        }
    }

    public float TiempoTotalJugado
    {
        get => _tiempoTotalJugado;
        private set => _tiempoTotalJugado = Mathf.Max(0f, value);
    }

    public bool EstaEnDerrota => _estaEnDerrota;
    public bool EsInvulnerable => _esInvulnerable;
    public bool TemporizadorActivo => _temporizadorActivo;
    public string EscenaActual => _escenaActual;
    public IReadOnlyList<RegistroObjeto> ObjetosRecolectados => objetosRecolectados;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AsegurarInstancia()
    {
        if (Instance != null)
        {
            return;
        }

        GameObject go = new GameObject("GameManager");
        go.AddComponent<GameManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        vidas = Mathf.Clamp(vidas, 1, vidasMaximas);
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += ManejarEscenaCargada;
        GoalPedestal.OnAnyPedestalFilled += ManejarPedestalCompletado;
        LockedDoor.OnAnyLockedDoorOpened += ManejarPuertaAbierta;
        LevelGoalManager.OnLevelGoalCompleted += ManejarNivelCompletado;
        ShadowPatrol.OnPlayerCaughtByShadow += ManejarAtrapadoPorCentinela;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= ManejarEscenaCargada;
        GoalPedestal.OnAnyPedestalFilled -= ManejarPedestalCompletado;
        LockedDoor.OnAnyLockedDoorOpened -= ManejarPuertaAbierta;
        LevelGoalManager.OnLevelGoalCompleted -= ManejarNivelCompletado;
        ShadowPatrol.OnPlayerCaughtByShadow -= ManejarAtrapadoPorCentinela;
    }

    private void Update()
    {
        if (!_temporizadorActivo || _estaEnDerrota || _nivelCompletado || Time.timeScale <= 0f)
        {
            return;
        }

        float dt = Time.deltaTime;
        TiempoTotalJugado += dt;
        _tiempoRestante = Mathf.Max(0f, _tiempoRestante - dt);

        if (Mathf.Abs(_tiempoRestante - _ultimoAvisoTiempo) >= 0.2f || _tiempoRestante <= 0f)
        {
            _ultimoAvisoTiempo = _tiempoRestante;
            OnTiempoCambiado?.Invoke(_tiempoRestante);
        }

        if (_tiempoRestante <= 0f)
        {
            DispararDerrota("Se agotó el tiempo del nivel.");
        }
    }

    public void IniciarNuevaPartida()
    {
        Time.timeScale = 1f;
        _estaEnDerrota = false;
        _nivelCompletado = false;
        _esInvulnerable = false;
        objetosRecolectados.Clear();
        TiempoTotalJugado = 0f;
        vidas = vidasMaximas;
        puntaje = 0;

        NotificarTodo();
    }

    public void ConfigurarNivel(string nombreEscena, float limiteSegundos)
    {
        _escenaActual = string.IsNullOrWhiteSpace(nombreEscena)
            ? SceneManager.GetActiveScene().name
            : nombreEscena;
        TiempoLimiteActual = limiteSegundos;
        _tiempoRestante = _tiempoLimiteActual;
        _ultimoAvisoTiempo = _tiempoRestante;
        _estaEnDerrota = false;
        _nivelCompletado = false;
        _temporizadorActivo = true;
        _esInvulnerable = false;

        if (vidas <= 0)
        {
            vidas = vidasMaximas;
        }

        NotificarTodo();
    }

    public void PrepararReintentoNivel()
    {
        Time.timeScale = 1f;
        _estaEnDerrota = false;
        _nivelCompletado = false;
        _esInvulnerable = false;
        vidas = vidasMaximas;
        _tiempoRestante = _tiempoLimiteActual;
        _ultimoAvisoTiempo = _tiempoRestante;

        NotificarTodo();
    }

    public bool AplicarDanio(int cantidad, string origen = "Peligro")
    {
        if (cantidad <= 0 || _estaEnDerrota || _nivelCompletado || _esInvulnerable)
        {
            return false;
        }

        Vidas = vidas - cantidad;

        if (CameraFollowAndShake.Instance != null)
        {
            CameraFollowAndShake.Instance.TriggerShake(0.24f, 0.25f);
        }

        if (!_estaEnDerrota)
        {
            IniciarInvulnerabilidad();
        }

        return true;
    }

    public void SumarPuntaje(int cantidad)
    {
        if (cantidad <= 0 || _estaEnDerrota)
        {
            return;
        }

        Puntaje = puntaje + cantidad;
    }

    public void RegistrarObjeto(string id, string nombre, int puntos)
    {
        RegistroObjeto registro = new RegistroObjeto(
            id,
            nombre,
            SceneManager.GetActiveScene().name,
            puntos,
            _tiempoTotalJugado);

        objetosRecolectados.Add(registro);
        SumarPuntaje(puntos);
        OnObjetoRegistrado?.Invoke(registro);
    }

    public void RestaurarEstadoPartida(
        string escenaGuardada,
        int vidasGuardadas,
        int puntajeGuardado,
        float tiempoTotalGuardado,
        List<RegistroObjeto> objetosGuardados)
    {
        _escenaActual = string.IsNullOrWhiteSpace(escenaGuardada) ? "01_Nivel_Jardin" : escenaGuardada;
        vidas = Mathf.Clamp(vidasGuardadas, 1, vidasMaximas);
        puntaje = Mathf.Max(0, puntajeGuardado);
        TiempoTotalJugado = Mathf.Max(0f, tiempoTotalGuardado);
        objetosRecolectados.Clear();

        if (objetosGuardados != null)
        {
            objetosRecolectados.AddRange(objetosGuardados);
        }

        _estaEnDerrota = false;
        _nivelCompletado = false;
        NotificarTodo();
    }

    public List<RegistroObjeto> CopiarObjetosRecolectados()
    {
        return new List<RegistroObjeto>(objetosRecolectados);
    }

    public void NotificarTodo()
    {
        OnVidasCambiadas?.Invoke(vidas, vidasMaximas);
        OnPuntajeCambiado?.Invoke(puntaje);
        OnTiempoCambiado?.Invoke(_tiempoRestante);
    }

    private void ManejarEscenaCargada(Scene scene, LoadSceneMode mode)
    {
        _escenaActual = scene.name;

        if (scene.name == "01_Nivel_Jardin")
        {
            ConfigurarNivel(scene.name, tiempoLimiteNivel1);
            GuardarPartidaCallback?.Invoke();
        }
        else if (scene.name == "02_Nivel_Reloj")
        {
            ConfigurarNivel(scene.name, tiempoLimiteNivel2);
            GuardarPartidaCallback?.Invoke();
        }
        else
        {
            _temporizadorActivo = false;
            _estaEnDerrota = false;
            _esInvulnerable = false;
            Time.timeScale = 1f;
            NotificarTodo();
        }
    }

    private void ManejarPedestalCompletado(GoalPedestal pedestal)
    {
        if (pedestal == null)
        {
            return;
        }

        RegistrarObjeto(pedestal.RequiredItemId, pedestal.RequiredDisplayName, 250);
    }

    private void ManejarPuertaAbierta(string nombreLlave)
    {
        SumarPuntaje(100);
    }

    private void ManejarNivelCompletado(LevelGoalManager manager)
    {
        _nivelCompletado = true;
        _temporizadorActivo = false;

        int bonusTiempo = Mathf.RoundToInt(_tiempoRestante) * 5;
        if (bonusTiempo > 0)
        {
            SumarPuntaje(bonusTiempo);
        }

        GuardarPartidaCallback?.Invoke();
    }

    private void ManejarAtrapadoPorCentinela()
    {
        AplicarDanio(1, "Centinela de Sombra");
    }

    private void DispararDerrota(string motivo)
    {
        _estaEnDerrota = true;
        _temporizadorActivo = false;

        PlayerController jugador = FindFirstObjectByType<PlayerController>();
        if (jugador != null)
        {
            jugador.SetControlsEnabled(false);
        }

        if (WorldManager.Instance != null)
        {
            WorldManager.Instance.SetInputEnabled(false);
        }

        Time.timeScale = 0f;
        OnDerrota?.Invoke(motivo);
    }

    private void IniciarInvulnerabilidad()
    {
        if (_corrutinaInvulnerabilidad != null)
        {
            StopCoroutine(_corrutinaInvulnerabilidad);
        }

        _corrutinaInvulnerabilidad = StartCoroutine(InvulnerabilidadTemporal());
    }

    private IEnumerator InvulnerabilidadTemporal()
    {
        _esInvulnerable = true;

        PlayerController jugador = FindFirstObjectByType<PlayerController>();
        SpriteRenderer rendererJugador = jugador != null ? jugador.GetComponentInChildren<SpriteRenderer>() : null;

        float transcurrido = 0f;
        const float intervalo = 0.1f;

        while (transcurrido < duracionInvulnerabilidad)
        {
            if (rendererJugador != null)
            {
                Color c = rendererJugador.color;
                c.a = c.a > 0.6f ? 0.35f : 1f;
                rendererJugador.color = c;
            }

            yield return new WaitForSeconds(intervalo);
            transcurrido += intervalo;
        }

        if (rendererJugador != null)
        {
            Color c = rendererJugador.color;
            c.a = 1f;
            rendererJugador.color = c;
        }

        _esInvulnerable = false;
        _corrutinaInvulnerabilidad = null;
    }
}
