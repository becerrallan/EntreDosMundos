using System.Collections;
using UnityEngine;

// Obstáculo del Nivel 1 que carga y libera pulsos tóxicos según una máquina de estados — Autor: Allan Becerra
public class EsporaCorrupta : PeligroJardinBase
{
    [Header("Espora Corrupta")]
    [SerializeField] private float tiempoCarga = 0.95f;
    [SerializeField] private float duracionNube = 0.55f;
    [SerializeField] private float radioExplosion = 1.9f;

    private EstadoEspora _estado = EstadoEspora.Reposo;
    private Coroutine _cicloActivo;
    private Vector3 _escalaBase = Vector3.one;

    public EstadoEspora EstadoActual => _estado;

    public float TiempoCarga
    {
        get => tiempoCarga;
        set => tiempoCarga = Mathf.Clamp(value, 0.3f, 5f);
    }

    public float RadioExplosion
    {
        get => radioExplosion;
        set => radioExplosion = Mathf.Clamp(value, 0.8f, 5f);
    }

    protected override void Start()
    {
        base.Start();
        _escalaBase = transform.localScale;
    }

    protected override void EvaluarComportamiento(float dt)
    {
        switch (_estado)
        {
            case EstadoEspora.Reposo:
                transform.localScale = _escalaBase * (1f + Mathf.Sin(Time.time * 2.5f) * 0.06f);
                if (EstaEnMundoActivo && DistanciaAlJugador() <= RadioDeteccion && _cicloActivo == null)
                {
                    _cicloActivo = StartCoroutine(EjecutarPulsoEsporas());
                }
                break;

            case EstadoEspora.Cargando:
                float temblor = 1f + Mathf.Sin(Time.time * 26f) * 0.14f;
                transform.localScale = _escalaBase * temblor;
                break;

            case EstadoEspora.Liberando:
                transform.localScale = Vector3.Lerp(transform.localScale, _escalaBase * 1.45f, dt * 10f);
                if (EstaEnMundoActivo && DistanciaAlJugador() <= RadioExplosion)
                {
                    AplicarImpactoJugador(Jugador);
                }
                break;

            case EstadoEspora.Enfriamiento:
                transform.localScale = Vector3.Lerp(transform.localScale, _escalaBase * 0.82f, dt * 5f);
                break;
        }
    }

    protected override Color ObtenerColorEstado()
    {
        switch (_estado)
        {
            case EstadoEspora.Cargando:
                return new Color(1f, 0.72f, 0.18f, 1f);
            case EstadoEspora.Liberando:
                return new Color(1f, 0.20f, 0.32f, 1f);
            case EstadoEspora.Enfriamiento:
                return new Color(0.45f, 0.50f, 0.58f, 1f);
            default:
                return base.ObtenerColorEstado();
        }
    }

    protected override void AplicarImpactoJugador(PlayerController jugador)
    {
        base.AplicarImpactoJugador(jugador);
        if (jugador != null)
        {
            jugador.TriggerSquashPop();
        }
    }

    protected override string ObtenerNombrePeligro() => "Espora Corrupta";

    private IEnumerator EjecutarPulsoEsporas()
    {
        _estado = EstadoEspora.Cargando;
        IniciarParpadeoAviso(Color.white, TiempoCarga);
        yield return new WaitForSeconds(TiempoCarga);

        _estado = EstadoEspora.Liberando;
        if (AuraRenderer != null)
        {
            AuraRenderer.transform.localScale = Vector3.one * (RadioExplosion * 2f);
        }
        yield return new WaitForSeconds(duracionNube);

        _estado = EstadoEspora.Enfriamiento;
        if (AuraRenderer != null)
        {
            AuraRenderer.transform.localScale = Vector3.one * (RadioDeteccion * 1.15f);
        }
        yield return new WaitForSeconds(TiempoEnfriamiento);

        _estado = EstadoEspora.Reposo;
        _cicloActivo = null;
    }
}
