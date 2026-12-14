using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HUD en partida: muestra la dimensión activa, el progreso de objetivos,
/// el objeto cargado en la mano, el aviso contextual [E] y mensajes de alerta.
/// </summary>
public class GameHUD : MonoBehaviour
{
    [Header("Indicador de Mundo (Sol / Luna)")]
    [SerializeField] private TMP_Text worldNameText;
    [SerializeField] private Image worldBadgeImage;
    [SerializeField] private Image worldIconImage;
    [SerializeField] private Sprite sunIconSprite;
    [SerializeField] private Sprite moonIconSprite;
    [SerializeField] private Image screenBorderTint;
    [SerializeField] private Color realBadgeColor = new Color(0.85f, 0.56f, 0.22f, 0.92f);
    [SerializeField] private Color echoBadgeColor = new Color(0.22f, 0.72f, 0.95f, 0.92f);
    [SerializeField] private Color realBorderTint = new Color(1f, 0.78f, 0.42f, 0.06f);
    [SerializeField] private Color echoBorderTint = new Color(0.28f, 0.75f, 1f, 0.14f);

    [Header("Indicador Permanente de NoShiftZone")]
    [SerializeField] private GameObject noShiftIndicator;

    [Header("Objetivo y Nivel")]
    [SerializeField] private TMP_Text levelTitleText;
    [SerializeField] private TMP_Text objectiveProgressText;

    [Header("Inventario de 1 Objeto")]
    [SerializeField] private TMP_Text heldItemText;
    [SerializeField] private Image heldItemIcon;

    [Header("Prompt de Interacción")]
    [SerializeField] private GameObject promptContainer;
    [SerializeField] private TMP_Text promptText;

    [Header("Mensajes de Alerta")]
    [SerializeField] private GameObject alertContainer;
    [SerializeField] private TMP_Text alertText;
    [SerializeField] private float alertDuration = 2.1f;

    private PlayerController _player;
    private PlayerInventory _inventory;
    private float _alertTimer;

    private void Awake()
    {
        if (alertContainer != null)
        {
            alertContainer.SetActive(false);
        }

        if (promptContainer != null)
        {
            promptContainer.SetActive(false);
        }

        if (noShiftIndicator != null)
        {
            noShiftIndicator.SetActive(false);
        }
    }

    private void OnEnable()
    {
        WorldManager.OnWorldChanged += HandleWorldChanged;
        WorldManager.OnShiftBlocked += HandleShiftBlocked;
        LevelGoalManager.OnProgressChanged += HandleProgressChanged;
        LevelGoalManager.OnLevelGoalCompleted += HandleLevelGoalCompleted;
        ShadowPatrol.OnPlayerCaughtByShadow += HandleCaughtByShadow;
        LockedDoor.OnAnyLockedDoorOpened += HandleDoorOpened;
    }

    private void OnDisable()
    {
        WorldManager.OnWorldChanged -= HandleWorldChanged;
        WorldManager.OnShiftBlocked -= HandleShiftBlocked;
        LevelGoalManager.OnProgressChanged -= HandleProgressChanged;
        LevelGoalManager.OnLevelGoalCompleted -= HandleLevelGoalCompleted;
        ShadowPatrol.OnPlayerCaughtByShadow -= HandleCaughtByShadow;
        LockedDoor.OnAnyLockedDoorOpened -= HandleDoorOpened;

        if (_inventory != null)
        {
            _inventory.OnItemChanged -= HandleHeldItemChanged;
        }
    }

    private void Start()
    {
        _player = FindFirstObjectByType<PlayerController>();
        if (_player != null)
        {
            _inventory = _player.Inventory;
            if (_inventory != null)
            {
                _inventory.OnItemChanged += HandleHeldItemChanged;
                HandleHeldItemChanged(_inventory.CurrentItem);
            }
        }

        if (WorldManager.Instance != null)
        {
            HandleWorldChanged(WorldManager.Instance.CurrentWorld);
        }

        if (LevelGoalManager.Instance != null)
        {
            if (levelTitleText != null)
            {
                levelTitleText.text = LevelGoalManager.Instance.LevelTitle;
            }

            HandleProgressChanged(LevelGoalManager.Instance.FilledCount, LevelGoalManager.Instance.TotalCount);
        }
    }

    private void Update()
    {
        UpdateInteractionPrompt();
        UpdateNoShiftIndicator();

        if (_alertTimer > 0f)
        {
            _alertTimer -= Time.unscaledDeltaTime;
            if (_alertTimer <= 0f && alertContainer != null)
            {
                alertContainer.SetActive(false);
            }
        }
    }

    private void UpdateNoShiftIndicator()
    {
        if (noShiftIndicator == null || WorldManager.Instance == null)
        {
            return;
        }

        bool blocked = WorldManager.Instance.IsShiftBlocked;
        if (noShiftIndicator.activeSelf != blocked)
        {
            noShiftIndicator.SetActive(blocked);
        }
    }

    private void UpdateInteractionPrompt()
    {
        if (promptText == null)
        {
            return;
        }

        string prompt = _player != null && Time.timeScale > 0f ? _player.CurrentPrompt : string.Empty;
        bool hasPrompt = !string.IsNullOrEmpty(prompt);

        if (promptContainer != null)
        {
            promptContainer.SetActive(hasPrompt);
        }

        if (hasPrompt)
        {
            promptText.text = prompt;
        }
    }

    private void HandleWorldChanged(WorldType world)
    {
        bool isReal = world == WorldType.Real;

        if (worldNameText != null)
        {
            worldNameText.text = isReal ? "MUNDO REAL" : "MUNDO DE LOS ECOS";
        }

        if (worldBadgeImage != null)
        {
            worldBadgeImage.color = isReal ? realBadgeColor : echoBadgeColor;
        }

        if (worldIconImage != null)
        {
            Sprite targetSprite = isReal ? sunIconSprite : moonIconSprite;
            if (targetSprite != null)
            {
                worldIconImage.sprite = targetSprite;
            }

            worldIconImage.color = isReal
                ? new Color(1f, 0.92f, 0.45f, 1f)
                : new Color(0.75f, 0.94f, 1f, 1f);
        }

        if (screenBorderTint != null)
        {
            Color tint = isReal ? realBorderTint : echoBorderTint;
            if (LevelGoalManager.Instance && LevelGoalManager.Instance.IsFinalLevel)
                tint.a *= 0.18f;
            screenBorderTint.color = tint;
        }
    }

    private void HandleShiftBlocked(ShiftBlockReason reason)
    {
        if (reason == ShiftBlockReason.WallObstructed)
        {
            ShowAlert("¡Cambio bloqueado! Hay una pared en el otro mundo.");
        }
        else if (reason == ShiftBlockReason.NoShiftZone)
        {
            ShowAlert("¡Zona de Interferencia! No puedes cambiar de mundo aquí.");
        }
    }

    private void HandleCaughtByShadow()
    {
        ShowAlert("¡El Centinela te detectó! Regresaste al punto seguro.");
    }

    private void HandleDoorOpened(string keyName)
    {
        ShowAlert($"Puerta abierta con {keyName}.");
    }

    private Image[] goalIcons;

    private void UpdateGoalIcons(LevelGoalManager goals)
    {
        if (goals == null || goals.TotalCount == 0) return;
        if (goalIcons == null)
        {
            var items = FindObjectsByType<CarryableItem>(FindObjectsSortMode.None);
            goalIcons = new Image[goals.TotalCount];
            for (int i = 0; i < goalIcons.Length; i++)
            {
                var slot = goals.Pedestals[i];
                if (slot == null) continue;
                var item = System.Array.Find(items, it => it.MatchesId(slot.RequiredItemId));
                if (item == null || item.IconSprite == null) continue;

                var icon = new GameObject("Meta " + slot.RequiredDisplayName, typeof(Image)).GetComponent<Image>();
                var rect = icon.rectTransform;
                rect.SetParent(objectiveProgressText.transform.parent, false);
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
                rect.anchoredPosition = new Vector2((i - (goalIcons.Length - 1) * 0.5f) * 54, -25);
                rect.sizeDelta = new Vector2(42, 42);
                icon.sprite = item.IconSprite;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                goalIcons[i] = icon;
            }
        }

        for (int i = 0; i < goalIcons.Length; i++)
        {
            if (goalIcons[i] == null) continue;
            bool filled = goals.Pedestals[i].IsFilled;
            goalIcons[i].color = filled ? Color.white : new Color(0.55f, 0.59f, 0.72f, 0.65f);
            goalIcons[i].transform.localScale = Vector3.one * (filled ? 1.1f : 0.85f);
        }
    }

    private void HandleProgressChanged(int filled, int total)
    {
        if (objectiveProgressText == null)
        {
            return;
        }

        UpdateGoalIcons(LevelGoalManager.Instance);
        string label = LevelGoalManager.Instance != null
            ? LevelGoalManager.Instance.ObjectiveLabel
            : "Objetivos";

        objectiveProgressText.text = $"{label}: {filled} / {total}";
    }

    private void HandleLevelGoalCompleted(LevelGoalManager manager)
    {
        if (manager != null && !manager.IsFinalLevel)
        {
            ShowAlert("¡El Gran Árbol ha florecido! Cruza el portal al Nivel 2.");
            if (objectiveProgressText != null)
            {
                objectiveProgressText.text = "¡Portal al Observatorio abierto!";
            }
        }
        else
        {
            ShowAlert("¡El Reloj Astral ha sido restaurado!");
        }
    }

    private void HandleHeldItemChanged(CarryableItem item)
    {
        if (heldItemText != null)
        {
            heldItemText.text = item != null ? $"En mano: {item.DisplayName}" : "En mano: Vacío";
        }

        if (heldItemIcon != null)
        {
            if (item != null && item.IconSprite != null)
            {
                heldItemIcon.enabled = true;
                heldItemIcon.sprite = item.IconSprite;
                SpriteRenderer sr = item.GetComponentInChildren<SpriteRenderer>();
                heldItemIcon.color = sr != null ? new Color(sr.color.r, sr.color.g, sr.color.b, 1f) : Color.white;
            }
            else
            {
                heldItemIcon.enabled = false;
            }
        }
    }

    public void ShowAlert(string message)
    {
        if (alertText == null)
        {
            return;
        }

        alertText.text = message;
        _alertTimer = alertDuration;

        if (alertContainer != null)
        {
            alertContainer.SetActive(true);
        }
    }
}
