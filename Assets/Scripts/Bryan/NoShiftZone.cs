// Restricción de cambio dimensional — Autor: Bryan
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Zona con aura roja (Nivel 2) donde el jugador tiene prohibido cambiar de dimensión.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class NoShiftZone : MonoBehaviour
{
    [Header("Visuales de Aura Roja")]
    [SerializeField] private SpriteRenderer auraRenderer;
    [SerializeField] private Light2D auraLight;
    [SerializeField] private Color auraColor = new Color(1f, 0.16f, 0.22f, 0.28f);
    [SerializeField] private float pulseSpeed = 3.2f;
    [SerializeField] private float pulseAlphaRange = 0.08f;

    private bool _playerInside;

    private void Awake()
    {
        Collider2D col = GetComponent<Collider2D>();
        col.isTrigger = true;

        if (auraRenderer == null)
        {
            auraRenderer = GetComponent<SpriteRenderer>();
        }

        if (auraLight != null)
        {
            auraLight.color = new Color(1f, 0.18f, 0.22f, 1f);
        }
    }

    private void Update()
    {
        if (auraRenderer != null)
        {
            float pulse = Mathf.Sin(Time.time * pulseSpeed) * pulseAlphaRange;
            Color c = auraColor;
            c.a = Mathf.Clamp(auraColor.a + pulse, 0.08f, 0.6f);
            auraRenderer.color = c;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
        {
            return;
        }

        _playerInside = true;
        if (WorldManager.Instance != null)
        {
            WorldManager.Instance.AddShiftBlock(this);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player"))
        {
            return;
        }

        ReleaseBlock();
    }

    private void OnDisable()
    {
        ReleaseBlock();
    }

    private void ReleaseBlock()
    {
        if (_playerInside && WorldManager.Instance != null)
        {
            WorldManager.Instance.RemoveShiftBlock(this);
        }

        _playerInside = false;
    }
}
