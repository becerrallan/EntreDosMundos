using System;
using UnityEngine;

/// <summary>
/// Centinela oscuro del Nivel 2 que patrulla entre waypoints solo en su mundo asignado (Mundo Ecos).
/// Si toca al jugador mientras está en esa misma dimensión, lo devuelve al respawnPoint
/// y regresa el objeto que cargaba a su posición y mundo originales.
/// </summary>
[RequireComponent(typeof(WorldObject))]
[RequireComponent(typeof(Collider2D))]
// Máquina de estados y persecución sobre la ruta original — Autor: Bryan
public class ShadowPatrol : EntidadObservatorioBase
{
    public static event Action OnPlayerCaughtByShadow;

    [Header("Ruta de Patrulla")]
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private float moveSpeed = 3.2f;
    [SerializeField] private float waitTimeAtWaypoint = 0.25f;
    [SerializeField] private bool loopPatrol = true;

    [Header("Castigo al Atrapar")]
    [SerializeField] private Transform respawnPoint;
    [SerializeField] private bool forceRealWorldOnRespawn = true;
    [SerializeField] private float catchCooldown = 0.75f;

    private WorldObject _worldObject;
    private int _currentWaypointIndex;
    private int _direction = 1;
    private float _waitTimer;
    private float _lastCatchTime = -5f;

    private void Awake()
    {
        _worldObject = GetComponent<WorldObject>();
        Collider2D col = GetComponent<Collider2D>();
        col.isTrigger = true;
    }

    public EstadoSombraAstral Estado { get; private set; }
    private float hasta;
    private Vector3 escala;

    private void Start() => escala = transform.localScale;

    protected override void Actuar(PlayerController jugador)
    {
        if (waypoints == null || waypoints.Length < 2) return;
        Vector2 pos = jugador.transform.position;
        bool visible = _worldObject.IsInActiveWorld && !GameManager.Instance.EsInvulnerable &&
            Vector2.Distance(pos, transform.position) < Alcance &&
            !Physics2D.Linecast(transform.position, pos, WorldManager.Instance.GetWallMask(WorldType.Echo));

        switch (Estado)
        {
            case EstadoSombraAstral.Patrullar:
                if (!visible) { Patrullar(); break; }
                Estado = EstadoSombraAstral.Alerta;
                hasta = Time.time + .55f;
                break;
            case EstadoSombraAstral.Alerta:
                transform.localScale = escala * (1f + .14f * Mathf.Abs(Mathf.Sin(Time.time * 14)));
                if (!visible || Time.time >= hasta)
                {
                    transform.localScale = escala;
                    Estado = visible ? EstadoSombraAstral.Perseguir : EstadoSombraAstral.Patrullar;
                }
                break;
            case EstadoSombraAstral.Perseguir:
                if (!visible) { Enfriar(); break; }
                Vector3 a = waypoints[0].position;
                Vector3 tramo = waypoints[1].position - a;
                float t = Vector3.Dot(jugador.transform.position - a, tramo) / Mathf.Max(.001f, tramo.sqrMagnitude);
                transform.position = Vector3.MoveTowards(transform.position, a + tramo * Mathf.Clamp01(t), moveSpeed * 1.25f * Time.deltaTime);
                break;
            case EstadoSombraAstral.Enfriamiento:
                if (Time.time >= hasta) Estado = EstadoSombraAstral.Patrullar;
                break;
        }
    }

    private void Enfriar()
    {
        transform.localScale = escala;
        Estado = EstadoSombraAstral.Enfriamiento;
        hasta = Time.time + catchCooldown;
    }

    private void Patrullar()
    {
        if (Time.timeScale <= 0f || waypoints == null || waypoints.Length < 2)
        {
            return;
        }

        Transform target = waypoints[_currentWaypointIndex];
        if (target == null)
        {
            AdvanceWaypoint();
            return;
        }

        if (_waitTimer > 0f)
        {
            _waitTimer -= Time.deltaTime;
            return;
        }

        transform.position = Vector3.MoveTowards(transform.position, target.position, moveSpeed * Time.deltaTime);

        if ((transform.position - target.position).sqrMagnitude <= 0.0025f)
        {
            _waitTimer = waitTimeAtWaypoint;
            AdvanceWaypoint();
        }
    }

    private void AdvanceWaypoint()
    {
        if (loopPatrol)
        {
            _currentWaypointIndex = (_currentWaypointIndex + 1) % waypoints.Length;
            return;
        }

        _currentWaypointIndex += _direction;
        if (_currentWaypointIndex >= waypoints.Length)
        {
            _currentWaypointIndex = waypoints.Length - 2;
            _direction = -1;
        }
        else if (_currentWaypointIndex < 0)
        {
            _currentWaypointIndex = 1;
            _direction = 1;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryCatchPlayer(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryCatchPlayer(other);
    }

    private void TryCatchPlayer(Collider2D other)
    {
        if (!Activa || GameManager.Instance.EsInvulnerable || !other.CompareTag("Player"))
        {
            return;
        }

        if (Time.time - _lastCatchTime < catchCooldown)
        {
            return;
        }

        // Solo atrapa al jugador si el jugador está en el mismo mundo que el centinela.
        if (_worldObject != null && !_worldObject.IsInActiveWorld)
        {
            return;
        }

        _lastCatchTime = Time.time;
        Enfriar();

        PlayerInventory inventory = other.GetComponent<PlayerInventory>();
        if (inventory != null)
        {
            inventory.ReturnHeldItemToOrigin();
        }

        PlayerController player = other.GetComponent<PlayerController>();
        if (player != null && respawnPoint != null)
        {
            player.TeleportTo(respawnPoint.position);
        }
        else if (respawnPoint != null)
        {
            other.transform.position = respawnPoint.position;
        }

        if (forceRealWorldOnRespawn && WorldManager.Instance != null)
        {
            WorldManager.Instance.ForceSetWorld(WorldType.Real, immediate: false);
        }

        OnPlayerCaughtByShadow?.Invoke();
    }

    private void OnDrawGizmosSelected()
    {
        if (waypoints == null || waypoints.Length < 2)
        {
            return;
        }

        Gizmos.color = new Color(0.95f, 0.2f, 0.9f, 0.85f);
        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null)
            {
                continue;
            }

            Gizmos.DrawWireSphere(waypoints[i].position, 0.2f);
            int nextIndex = i + 1;
            if (nextIndex < waypoints.Length && waypoints[nextIndex] != null)
            {
                Gizmos.DrawLine(waypoints[i].position, waypoints[nextIndex].position);
            }
            else if (loopPatrol && waypoints[0] != null)
            {
                Gizmos.DrawLine(waypoints[i].position, waypoints[0].position);
            }
        }
    }
}
