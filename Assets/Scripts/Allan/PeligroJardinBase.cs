using System.Collections;
using UnityEngine;

// Clase base abstracta para los peligros dimensionales del Nivel 1 — Autor: Allan Becerra
public abstract class PeligroJardinBase : MonoBehaviour
{
    [Header("Configuración del Peligro")]
    [SerializeField] private WorldType mundoAsignado = WorldType.Real;
    [SerializeField] private int danio = 1;
    [SerializeField] private float radioDeteccion = 3.2f;
    [SerializeField] private float tiempoEnfriamiento = 1.6f;

    [Header("Visual")]
    [SerializeField] private SpriteRenderer cuerpoRenderer;
    [SerializeField] private SpriteRenderer auraRenderer;

    private PlayerController _jugador;
    private Coroutine _corrutinaParpadeo;

    public WorldType MundoAsignado
    {
        get => mundoAsignado;
        set => mundoAsignado = value;
    }

    public int Danio
    {
        get => danio;
        set => danio = Mathf.Clamp(value, 1, 3);
    }

    public float RadioDeteccion
    {
        get => radioDeteccion;
        set => radioDeteccion = Mathf.Clamp(value, 0.5f, 12f);
    }

    public float TiempoEnfriamiento
    {
        get => tiempoEnfriamiento;
        set => tiempoEnfriamiento = Mathf.Clamp(value, 0.25f, 10f);
    }

    protected PlayerController Jugador => _jugador;
    protected SpriteRenderer CuerpoRenderer => cuerpoRenderer;
    protected SpriteRenderer AuraRenderer => auraRenderer;

    protected bool EstaEnMundoActivo =>
        WorldManager.Instance == null || WorldManager.Instance.CurrentWorld == mundoAsignado;

    public void ConfigurarVisuales(SpriteRenderer cuerpo, SpriteRenderer aura, WorldType mundo)
    {
        cuerpoRenderer = cuerpo;
        auraRenderer = aura;
        MundoAsignado = mundo;
        ActualizarOpacidadDimensional();
    }

    protected virtual void Start()
    {
        _jugador = FindFirstObjectByType<PlayerController>();
        ActualizarOpacidadDimensional();
    }

    protected virtual void OnEnable()
    {
        WorldManager.OnWorldChanged += ManejarCambioMundo;
    }

    protected virtual void OnDisable()
    {
        WorldManager.OnWorldChanged -= ManejarCambioMundo;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || (GameManager.Instance != null && GameManager.Instance.EstaEnDerrota))
        {
            return;
        }

        if (_jugador == null)
        {
            _jugador = FindFirstObjectByType<PlayerController>();
        }

        EvaluarComportamiento(Time.deltaTime);
        ActualizarOpacidadDimensional();
    }

    protected abstract void EvaluarComportamiento(float dt);

    protected virtual Color ObtenerColorEstado()
    {
        return mundoAsignado == WorldType.Real
            ? new Color(0.95f, 0.42f, 0.28f, 1f)
            : new Color(0.58f, 0.35f, 1f, 1f);
    }

    protected virtual void AplicarImpactoJugador(PlayerController jugador)
    {
        if (jugador == null || !EstaEnMundoActivo)
        {
            return;
        }

        if (GameManager.Instance != null && GameManager.Instance.AplicarDanio(Danio, name))
        {
            GameHUD hud = FindFirstObjectByType<GameHUD>();
            if (hud != null)
            {
                hud.ShowAlert($"¡Recibiste daño de {ObtenerNombrePeligro()}! (-{Danio} vida)");
            }
        }
    }

    protected virtual string ObtenerNombrePeligro() => name;

    protected float DistanciaAlJugador()
    {
        if (_jugador == null)
        {
            return float.MaxValue;
        }

        return Vector2.Distance(transform.position, _jugador.transform.position);
    }

    protected void IniciarParpadeoAviso(Color colorDestello, float duracion)
    {
        if (_corrutinaParpadeo != null)
        {
            StopCoroutine(_corrutinaParpadeo);
        }

        _corrutinaParpadeo = StartCoroutine(ParpadearAviso(colorDestello, duracion));
    }

    protected IEnumerator ParpadearAviso(Color colorDestello, float duracion)
    {
        float transcurrido = 0f;
        const float paso = 0.08f;
        bool alternar = false;

        while (transcurrido < duracion)
        {
            alternar = !alternar;
            if (cuerpoRenderer != null)
            {
                Color c = alternar ? colorDestello : ObtenerColorEstado();
                c.a = EstaEnMundoActivo ? 1f : 0.22f;
                cuerpoRenderer.color = c;
            }

            yield return new WaitForSeconds(paso);
            transcurrido += paso;
        }

        _corrutinaParpadeo = null;
        ActualizarOpacidadDimensional();
    }

    private void ManejarCambioMundo(WorldType nuevoMundo)
    {
        ActualizarOpacidadDimensional();
    }

    private void ActualizarOpacidadDimensional()
    {
        float alpha = EstaEnMundoActivo ? 1f : 0.22f;
        Color baseColor = ObtenerColorEstado();

        if (cuerpoRenderer != null && _corrutinaParpadeo == null)
        {
            cuerpoRenderer.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
        }

        if (auraRenderer != null)
        {
            auraRenderer.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha * 0.32f);
        }
    }
}
