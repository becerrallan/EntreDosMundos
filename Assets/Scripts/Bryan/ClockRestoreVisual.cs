// Restauración visual del reloj — Autor: Bryan
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Efecto visual del Reloj Astral gigante del Nivel 2 ("El Observatorio Astral").
/// Al colocar las 3 piezas (Engranaje, CristalLunar, PenduloEstelar), el reloj cobra vida,
/// gira sus manecillas y dispara la señal para mostrar la pantalla de Victoria Final.
/// </summary>
public class ClockRestoreVisual : MonoBehaviour
{
    /// <summary>
    /// Se dispara tras la animación inicial de restauración del reloj para que VictoryUI muestre la victoria.
    /// </summary>
    public static event Action OnClockRestoredVictoryReady;

    [Header("Partes del Reloj")]
    [SerializeField] private SpriteRenderer clockFaceRenderer;
    [SerializeField] private Transform minuteHand;
    [SerializeField] private Transform hourHand;
    [SerializeField] private Transform outerGearRing;
    [SerializeField] private Light2D clockLight;

    [Header("Colores y Velocidades")]
    [SerializeField] private Color dormantColor = new Color(0.55f, 0.5f, 0.45f, 1f);
    [SerializeField] private Color restoredColor = new Color(1f, 0.85f, 0.35f, 1f);
    [SerializeField] private float minuteHandSpeed = -95f;
    [SerializeField] private float hourHandSpeed = -24f;
    [SerializeField] private float gearRingSpeed = 30f;
    [SerializeField] private float victoryDelaySeconds = 1.3f;

    [Header("Evento Opcional en Inspector")]
    [SerializeField] private UnityEvent onClockRestored;

    private bool _isRestored;
    private float _progress;

    private void Start()
    {
        var archive = new GameObject("Archivo de las estrellas");
        archive.AddComponent<StarArchive>().Build(transform);
    }

    private void OnEnable()
    {
        LevelGoalManager.OnProgressChanged += HandleProgressChanged;
        LevelGoalManager.OnLevelGoalCompleted += HandleGoalCompleted;
    }

    private void OnDisable()
    {
        LevelGoalManager.OnProgressChanged -= HandleProgressChanged;
        LevelGoalManager.OnLevelGoalCompleted -= HandleGoalCompleted;
    }

    private void Update()
    {
        if (clockFaceRenderer != null)
        {
            Color target = Color.Lerp(dormantColor, restoredColor, _progress);
            target.a = clockFaceRenderer.color.a;
            clockFaceRenderer.color = Color.Lerp(clockFaceRenderer.color, target, Time.deltaTime * 3f);
        }

        if (clockLight != null)
        {
            float targetIntensity = Mathf.Lerp(0.45f, 2.8f, _progress);
            clockLight.intensity = Mathf.Lerp(clockLight.intensity, targetIntensity, Time.deltaTime * 3f);
        }

        if (_isRestored)
        {
            if (minuteHand != null)
            {
                minuteHand.Rotate(0f, 0f, minuteHandSpeed * Time.deltaTime);
            }

            if (hourHand != null)
            {
                hourHand.Rotate(0f, 0f, hourHandSpeed * Time.deltaTime);
            }

            if (outerGearRing != null)
            {
                outerGearRing.Rotate(0f, 0f, gearRingSpeed * Time.deltaTime);
            }
        }
    }

    private void HandleProgressChanged(int filled, int total)
    {
        _progress = total > 0 ? Mathf.Clamp01((float)filled / total) : 0f;
    }

    private void HandleGoalCompleted(LevelGoalManager manager)
    {
        _isRestored = true;
        _progress = 1f;

        if (manager != null && manager.IsFinalLevel)
        {
            StartCoroutine(ShowVictoryAfterDelay());
        }
    }

    private IEnumerator ShowVictoryAfterDelay()
    {
        PlayerController player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            player.SetControlsEnabled(false);
        }

        if (WorldManager.Instance != null)
        {
            WorldManager.Instance.SetInputEnabled(false);
        }

        yield return new WaitForSeconds(victoryDelaySeconds);

        onClockRestored?.Invoke();
        OnClockRestoredVictoryReady?.Invoke();
    }
}
