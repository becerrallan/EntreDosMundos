using UnityEngine;

// Control común de actividad y radio de detección — Autor: Bryan
public abstract class EntidadObservatorioBase : MonoBehaviour
{
    private PlayerController jugador;
    private float alcance = 4f;
    public float Alcance
    {
        get => alcance;
        set => alcance = !float.IsNaN(value) ? Mathf.Clamp(value, .4f, 7f) : 4f;
    }

    protected bool Activa => Time.timeScale > 0 && GameManager.Instance &&
        !GameManager.Instance.EstaEnDerrota && LevelGoalManager.Instance &&
        !LevelGoalManager.Instance.IsCompleted && WorldManager.Instance;

    protected void Update()
    {
        if (!Activa) return;
        if (!jugador) jugador = FindAnyObjectByType<PlayerController>();
        if (jugador) Actuar(jugador);
    }

    protected abstract void Actuar(PlayerController jugador);
}
