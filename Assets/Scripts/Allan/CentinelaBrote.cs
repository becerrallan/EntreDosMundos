using System.Collections;
using UnityEngine;

// Enemigo del Nivel 1 con máquina de estados (Patrullar, Perseguir, Atacar, Recuperar) — Autor: Allan Becerra
public class CentinelaBrote : PeligroJardinBase
{
    [Header("Centinela Brote")]
    [SerializeField] private float velocidadPatrulla = 2.1f;
    [SerializeField] private float velocidadPersecucion = 3.1f;
    [SerializeField] private float distanciaAtaque = 0.85f;
    [SerializeField] private float rangoMaximoPersecucion = 5.2f;

    private EstadoCentinela _estado = EstadoCentinela.Patrullar;
    private Vector3 _puntoA;
    private Vector3 _puntoB;
    private Vector3 _objetivoPatrulla;
    private Coroutine _corrutinaRecuperacion;

    public EstadoCentinela EstadoActual => _estado;

    public float VelocidadPatrulla
    {
        get => velocidadPatrulla;
        set => velocidadPatrulla = Mathf.Clamp(value, 0.5f, 8f);
    }

    public float VelocidadPersecucion
    {
        get => velocidadPersecucion;
        set => velocidadPersecucion = Mathf.Clamp(value, 0.8f, 10f);
    }

    public float DistanciaAtaque
    {
        get => distanciaAtaque;
        set => distanciaAtaque = Mathf.Clamp(value, 0.4f, 3f);
    }

    public void ConfigurarRuta(Vector3 inicio, Vector3 fin)
    {
        _puntoA = inicio;
        _puntoB = fin;
        _objetivoPatrulla = _puntoB;
        transform.position = _puntoA;
    }

    protected override void Start()
    {
        base.Start();
        if (_puntoA == Vector3.zero && _puntoB == Vector3.zero)
        {
            _puntoA = transform.position;
            _puntoB = transform.position + Vector3.right * 3f;
            _objetivoPatrulla = _puntoB;
        }
    }

    protected override void EvaluarComportamiento(float dt)
    {
        float distancia = DistanciaAlJugador();

        switch (_estado)
        {
            case EstadoCentinela.Patrullar:
                MoverHacia(_objetivoPatrulla, VelocidadPatrulla, dt);
                if (Vector3.Distance(transform.position, _objetivoPatrulla) <= 0.1f)
                {
                    _objetivoPatrulla = _objetivoPatrulla == _puntoA ? _puntoB : _puntoA;
                }

                if (EstaEnMundoActivo && distancia <= RadioDeteccion)
                {
                    _estado = EstadoCentinela.Perseguir;
                }
                break;

            case EstadoCentinela.Perseguir:
                if (!EstaEnMundoActivo || Jugador == null || distancia > rangoMaximoPersecucion)
                {
                    _estado = EstadoCentinela.Patrullar;
                    break;
                }

                MoverHacia(Jugador.transform.position, VelocidadPersecucion, dt);

                if (distancia <= DistanciaAtaque)
                {
                    _estado = EstadoCentinela.Atacar;
                }
                break;

            case EstadoCentinela.Atacar:
                AplicarImpactoJugador(Jugador);
                _estado = EstadoCentinela.Recuperar;
                if (_corrutinaRecuperacion == null)
                {
                    _corrutinaRecuperacion = StartCoroutine(RecuperarTrasAtaque());
                }
                break;

            case EstadoCentinela.Recuperar:
                transform.Rotate(0f, 0f, 120f * dt);
                break;
        }
    }

    protected override Color ObtenerColorEstado()
    {
        switch (_estado)
        {
            case EstadoCentinela.Perseguir:
                return new Color(1f, 0.56f, 0.16f, 1f);
            case EstadoCentinela.Atacar:
                return new Color(1f, 0.18f, 0.25f, 1f);
            case EstadoCentinela.Recuperar:
                return new Color(0.55f, 0.62f, 0.72f, 1f);
            default:
                return base.ObtenerColorEstado();
        }
    }

    protected override void AplicarImpactoJugador(PlayerController jugador)
    {
        base.AplicarImpactoJugador(jugador);
        IniciarParpadeoAviso(Color.white, 0.45f);
    }

    protected override string ObtenerNombrePeligro() => "Centinela de Brote";

    private void MoverHacia(Vector3 destino, float velocidad, float dt)
    {
        Vector3 siguiente = Vector3.MoveTowards(transform.position, destino, velocidad * dt);
        int mascaraMuros = WorldManager.Instance != null
            ? WorldManager.Instance.GetWallMask(MundoAsignado).value
            : 0;

        if (mascaraMuros == 0 || !Physics2D.OverlapCircle(siguiente, 0.3f, mascaraMuros))
        {
            transform.position = siguiente;
        }
        else if (_estado == EstadoCentinela.Patrullar)
        {
            _objetivoPatrulla = _objetivoPatrulla == _puntoA ? _puntoB : _puntoA;
        }
    }

    private IEnumerator RecuperarTrasAtaque()
    {
        yield return new WaitForSeconds(TiempoEnfriamiento);
        transform.rotation = Quaternion.identity;
        _estado = EstadoCentinela.Patrullar;
        _corrutinaRecuperacion = null;
    }
}
