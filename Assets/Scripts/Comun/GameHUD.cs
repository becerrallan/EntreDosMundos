using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// HUD común en partida: muestra mundo activo, objetivos, vidas, puntaje, tiempo y derrota — Autor: Allan Becerra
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
    private TMP_Text _vidasText;
    private TMP_Text _puntajeText;
    private TMP_Text _tiempoText;
    private GameObject _panelDerrota;
    private TMP_Text _motivoDerrotaText;
    private TMP_Text _puntajeDerrotaText;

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
        GameManager.OnVidasCambiadas += ManejarVidasCambiadas;
        GameManager.OnPuntajeCambiado += ManejarPuntajeCambiado;
        GameManager.OnTiempoCambiado += ManejarTiempoCambiado;
        GameManager.OnDerrota += ManejarDerrota;
    }

    private void OnDisable()
    {
        WorldManager.OnWorldChanged -= HandleWorldChanged;
        WorldManager.OnShiftBlocked -= HandleShiftBlocked;
        LevelGoalManager.OnProgressChanged -= HandleProgressChanged;
        LevelGoalManager.OnLevelGoalCompleted -= HandleLevelGoalCompleted;
        ShadowPatrol.OnPlayerCaughtByShadow -= HandleCaughtByShadow;
        LockedDoor.OnAnyLockedDoorOpened -= HandleDoorOpened;
        GameManager.OnVidasCambiadas -= ManejarVidasCambiadas;
        GameManager.OnPuntajeCambiado -= ManejarPuntajeCambiado;
        GameManager.OnTiempoCambiado -= ManejarTiempoCambiado;
        GameManager.OnDerrota -= ManejarDerrota;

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

        ConstruirPanelEstadoGlobal();
        ConstruirPanelDerrota();

        if (GameManager.Instance != null)
        {
            ManejarVidasCambiadas(GameManager.Instance.Vidas, GameManager.Instance.VidasMaximas);
            ManejarPuntajeCambiado(GameManager.Instance.Puntaje);
            ManejarTiempoCambiado(GameManager.Instance.TiempoRestante);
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

    private void ConstruirPanelEstadoGlobal()
    {
        if (_vidasText != null)
        {
            return;
        }

        Transform raiz = transform;
        Image plantillaFondo = heldItemText != null ? heldItemText.transform.parent.GetComponent<Image>() : null;
        TMP_FontAsset fuente = heldItemText != null ? heldItemText.font : null;

        GameObject panelObj = new GameObject("EstadoGlobalBox", typeof(RectTransform), typeof(Image));
        panelObj.transform.SetParent(raiz, false);

        RectTransform rect = panelObj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(-195f, -152f);
        rect.sizeDelta = new Vector2(330f, 108f);

        Image fondo = panelObj.GetComponent<Image>();
        if (plantillaFondo != null)
        {
            fondo.sprite = plantillaFondo.sprite;
            fondo.type = plantillaFondo.type;
        }
        fondo.color = new Color(0.07f, 0.09f, 0.16f, 0.88f);
        fondo.raycastTarget = false;

        _vidasText = CrearTextoHUD(panelObj.transform, "VidasText", fuente, 21f, new Color(1f, 0.48f, 0.54f), new Vector2(0f, 32f));
        _puntajeText = CrearTextoHUD(panelObj.transform, "PuntajeText", fuente, 20f, new Color(1f, 0.90f, 0.48f), new Vector2(0f, 0f));
        _tiempoText = CrearTextoHUD(panelObj.transform, "TiempoText", fuente, 20f, new Color(0.75f, 0.94f, 1f), new Vector2(0f, -32f));
    }

    private void ConstruirPanelDerrota()
    {
        if (_panelDerrota != null)
        {
            return;
        }

        TMP_FontAsset fuente = heldItemText != null ? heldItemText.font : null;
        Image plantillaFondo = heldItemText != null ? heldItemText.transform.parent.GetComponent<Image>() : null;

        _panelDerrota = new GameObject("PanelDerrota", typeof(RectTransform), typeof(Image));
        _panelDerrota.transform.SetParent(transform, false);

        RectTransform fondoRect = _panelDerrota.GetComponent<RectTransform>();
        fondoRect.anchorMin = Vector2.zero;
        fondoRect.anchorMax = Vector2.one;
        fondoRect.offsetMin = Vector2.zero;
        fondoRect.offsetMax = Vector2.zero;
        _panelDerrota.GetComponent<Image>().color = new Color(0.03f, 0.02f, 0.06f, 0.84f);

        GameObject tarjeta = new GameObject("TarjetaDerrota", typeof(RectTransform), typeof(Image));
        tarjeta.transform.SetParent(_panelDerrota.transform, false);
        RectTransform tarjetaRect = tarjeta.GetComponent<RectTransform>();
        tarjetaRect.anchorMin = tarjetaRect.anchorMax = new Vector2(0.5f, 0.5f);
        tarjetaRect.sizeDelta = new Vector2(540f, 390f);
        Image tarjetaImg = tarjeta.GetComponent<Image>();
        if (plantillaFondo != null)
        {
            tarjetaImg.sprite = plantillaFondo.sprite;
            tarjetaImg.type = plantillaFondo.type;
        }
        tarjetaImg.color = new Color(0.11f, 0.07f, 0.14f, 0.96f);

        TMP_Text titulo = CrearTextoHUD(tarjeta.transform, "TituloDerrota", fuente, 42f, new Color(1f, 0.36f, 0.42f), new Vector2(0f, 130f));
        titulo.text = "DERROTA";

        _motivoDerrotaText = CrearTextoHUD(tarjeta.transform, "MotivoDerrota", fuente, 24f, Color.white, new Vector2(0f, 62f));
        _motivoDerrotaText.rectTransform.sizeDelta = new Vector2(480f, 44f);

        _puntajeDerrotaText = CrearTextoHUD(tarjeta.transform, "PuntajeDerrota", fuente, 22f, new Color(1f, 0.9f, 0.52f), new Vector2(0f, 16f));

        CrearBotonDerrota(tarjeta.transform, "BtnReintentar", "REINTENTAR NIVEL", new Vector2(0f, -58f), new Color(0.84f, 0.32f, 0.28f, 1f), fuente, ReintentarNivel);
        CrearBotonDerrota(tarjeta.transform, "BtnMenuDerrota", "MENÚ PRINCIPAL", new Vector2(0f, -132f), new Color(0.22f, 0.28f, 0.44f, 1f), fuente, VolverAlMenuDesdeDerrota);

        _panelDerrota.SetActive(false);
    }

    private static TMP_Text CrearTextoHUD(Transform parent, string nombre, TMP_FontAsset fuente, float tamano, Color color, Vector2 posicion)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = posicion;
        rect.sizeDelta = new Vector2(300f, 34f);

        TMP_Text texto = obj.GetComponent<TextMeshProUGUI>();
        if (fuente != null) texto.font = fuente;
        texto.fontSize = tamano;
        texto.fontStyle = FontStyles.Bold;
        texto.color = color;
        texto.alignment = TextAlignmentOptions.Center;
        texto.raycastTarget = false;
        return texto;
    }

    private static void CrearBotonDerrota(Transform parent, string nombre, string etiqueta, Vector2 posicion, Color colorFondo, TMP_FontAsset fuente, UnityEngine.Events.UnityAction accion)
    {
        GameObject obj = new GameObject(nombre, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = posicion;
        rect.sizeDelta = new Vector2(340f, 54f);

        Image img = obj.GetComponent<Image>();
        img.color = colorFondo;

        Button btn = obj.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(accion);

        TMP_Text txt = CrearTextoHUD(obj.transform, "Texto", fuente, 22f, Color.white, Vector2.zero);
        txt.text = etiqueta;
    }

    private void ManejarVidasCambiadas(int vidasActuales, int vidasMaximas)
    {
        if (_vidasText == null)
        {
            return;
        }

        string iconos = string.Empty;
        for (int i = 0; i < vidasMaximas; i++)
        {
            iconos += i < vidasActuales ? " ♥" : " ·";
        }

        _vidasText.text = $"VIDAS:{iconos}";
        _vidasText.color = vidasActuales <= 1
            ? new Color(1f, 0.25f, 0.30f)
            : new Color(1f, 0.52f, 0.58f);
    }

    private void ManejarPuntajeCambiado(int nuevoPuntaje)
    {
        if (_puntajeText == null)
        {
            return;
        }

        _puntajeText.text = $"PUNTAJE: {nuevoPuntaje:0000}";
    }

    private void ManejarTiempoCambiado(float segundosRestantes)
    {
        if (_tiempoText == null)
        {
            return;
        }

        int total = Mathf.CeilToInt(Mathf.Max(0f, segundosRestantes));
        int minutos = total / 60;
        int segundos = total % 60;
        _tiempoText.text = $"TIEMPO: {minutos:00}:{segundos:00}";
        _tiempoText.color = total <= 30
            ? new Color(1f, 0.32f, 0.28f)
            : new Color(0.75f, 0.94f, 1f);
    }

    private void ManejarDerrota(string motivo)
    {
        if (_panelDerrota == null)
        {
            ConstruirPanelDerrota();
        }

        if (_motivoDerrotaText != null)
        {
            _motivoDerrotaText.text = motivo;
        }

        if (_puntajeDerrotaText != null && GameManager.Instance != null)
        {
            _puntajeDerrotaText.text = $"Puntaje acumulado: {GameManager.Instance.Puntaje}";
        }

        if (_panelDerrota != null)
        {
            _panelDerrota.transform.SetAsLastSibling();
            _panelDerrota.SetActive(true);
        }
    }

    private void ReintentarNivel()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.PrepararReintentoNivel();
        }

        string escena = SceneManager.GetActiveScene().name;
        if (PlayerController.CustomSceneLoader != null)
        {
            PlayerController.CustomSceneLoader.Invoke(escena);
        }
        else
        {
            SceneManager.LoadScene(escena);
        }
    }

    private void VolverAlMenuDesdeDerrota()
    {
        Time.timeScale = 1f;
        if (PlayerController.CustomSceneLoader != null)
        {
            PlayerController.CustomSceneLoader.Invoke("00_MainMenu");
        }
        else
        {
            SceneManager.LoadScene("00_MainMenu");
        }
    }
}
