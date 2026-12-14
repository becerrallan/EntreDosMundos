using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

// Controla el avance de los pedestales y la finalización del nivel — Autor: Allan Becerra
/// <summary>
/// Administra el progreso de todos los GoalPedestal de un nivel y dispara
/// la finalización (florecer el árbol + abrir portal en Nivel 1, o restaurar el reloj + victoria en Nivel 2).
/// </summary>
public class LevelGoalManager : MonoBehaviour
{
    public static LevelGoalManager Instance { get; private set; }

    public static event Action<int, int> OnProgressChanged;
    public static event Action<LevelGoalManager> OnLevelGoalCompleted;

    [Header("Identidad del Nivel")]
    [SerializeField] private string levelTitle = "El Jardín Olvidado";
    [SerializeField] private string objectiveLabel = "Semillas de Luz";
    [SerializeField] private bool isFinalLevel = false;

    [Header("Pedestales del Nivel")]
    [Tooltip("Si se deja vacío, detectará automáticamente todos los GoalPedestal de la escena.")]
    [SerializeField] private List<GoalPedestal> pedestals = new List<GoalPedestal>();

    [Header("Eventos al Completar")]
    [SerializeField] private UnityEvent onGoalCompleted;

    public string LevelTitle => levelTitle;
    public string ObjectiveLabel => objectiveLabel;
    public bool IsFinalLevel => isFinalLevel;
    public int TotalCount => pedestals.Count;
    public IReadOnlyList<GoalPedestal> Pedestals => pedestals;
    public int FilledCount { get; private set; }
    public bool IsCompleted { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (pedestals == null || pedestals.Count == 0)
        {
            pedestals = new List<GoalPedestal>(FindObjectsByType<GoalPedestal>(FindObjectsSortMode.None));
        }
    }

    private void OnEnable()
    {
        GoalPedestal.OnAnyPedestalFilled += HandlePedestalFilled;
    }

    private void OnDisable()
    {
        GoalPedestal.OnAnyPedestalFilled -= HandlePedestalFilled;
    }

    private void Start()
    {
        RecalculateProgress(notifyCompletion: false);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void HandlePedestalFilled(GoalPedestal pedestal)
    {
        if (pedestal == null)
        {
            return;
        }

        if (!pedestals.Contains(pedestal))
        {
            pedestals.Add(pedestal);
        }

        RecalculateProgress(notifyCompletion: true);
    }

    private void RecalculateProgress(bool notifyCompletion)
    {
        int count = 0;
        for (int i = 0; i < pedestals.Count; i++)
        {
            if (pedestals[i] != null && pedestals[i].IsFilled)
            {
                count++;
            }
        }

        FilledCount = count;
        OnProgressChanged?.Invoke(FilledCount, TotalCount);

        if (notifyCompletion && !IsCompleted && TotalCount > 0 && FilledCount >= TotalCount)
        {
            IsCompleted = true;
            onGoalCompleted?.Invoke();
            OnLevelGoalCompleted?.Invoke(this);
        }
    }
}
