using TMPro;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

// Menú de pausa con control de volumen y confirmación de reinicio — Autor: Allan Becerra / Bryan
/// <summary>
/// Menú de pausa activado con ESC. Congela el tiempo de juego y permite
/// reanudar, reiniciar el nivel actual o volver al menú principal.
/// </summary>
public class PauseMenuUI : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private string mainMenuSceneName = "00_MainMenu";

    public bool IsPaused { get; private set; }

    private const string VolumeKey = "Ecos.MasterVolume";
    private bool confirming;
    private bool returnToPause;
    private TMP_Text title;
    private Button resume, restart, menu, volume;
    private PlayerController player;
    private DiarioPausa diario;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RestoreVolume()
    {
        AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 1f));
    }

    private void Start()
    {
        player = FindAnyObjectByType<PlayerController>();
        Transform panel = pausePanel.transform;
        title = panel.Find("PauseTitle").GetComponent<TMP_Text>();
        resume = panel.Find("BtnReanudar").GetComponent<Button>();
        restart = panel.Find("BtnReiniciar").GetComponent<Button>();
        menu = panel.Find("BtnMenu").GetComponent<Button>();

        // Reutiliza el estilo de las dos escenas sin modificar sus eventos persistentes.
        volume = Instantiate(resume, panel);
        volume.name = "BtnVolumen";
        volume.onClick = new Button.ButtonClickedEvent();
        volume.onClick.AddListener(ChangeVolume);
        ((RectTransform)volume.transform).anchoredPosition = new Vector2(0, -68);
        ((RectTransform)menu.transform).anchoredPosition = new Vector2(0, -140);
        ((RectTransform)restart.transform).anchoredPosition = new Vector2(0, 4);
        ((RectTransform)resume.transform).anchoredPosition = new Vector2(0, 76);
        ((RectTransform)panel).sizeDelta = new Vector2(500, 430);
        title.rectTransform.sizeDelta = new Vector2(470, 106);
        title.rectTransform.anchoredPosition = new Vector2(0, 150);
        RefreshVolume();
        diario = DiarioPausa.Crear(pausePanel.transform.parent, this, ChangeVolume);
        SetPaused(false);
    }

    private void ChangeVolume()
    {
        int step = Mathf.RoundToInt(AudioListener.volume * 4);
        AudioListener.volume = (step == 0 ? 4 : step - 1) / 4f;
        PlayerPrefs.SetFloat(VolumeKey, AudioListener.volume);
        PlayerPrefs.Save();
        RefreshVolume();
    }

    private void RefreshVolume()
    {
        volume.GetComponentInChildren<TMP_Text>(true).text =
            $"VOLUMEN  {Mathf.RoundToInt(AudioListener.volume * 100)} %";
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape) ||
            (player != null && !player.ControlsEnabled) ||
            (GameManager.Instance != null && GameManager.Instance.EstaEnDerrota))
            return;

        if (confirming) ResumeGame();
        else SetPaused(!IsPaused);
    }

    public void ResumeGame()
    {
        bool back = confirming && returnToPause;
        SetConfirmation(false);
        SetPaused(back);
    }

    public void RestartLevel()
    {
        if (!confirming)
        {
            returnToPause = IsPaused;
            SetPaused(true);
            SetConfirmation(true);
            return;
        }

        SetConfirmation(false);
        SetPaused(false);
        if (GameManager.Instance != null)
        {
            GameManager.Instance.PrepararReintentoNivel();
        }
        LoadScene(SceneManager.GetActiveScene().name);
    }

    private void SetConfirmation(bool show)
    {
        confirming = show;
        if (diario) diario.Confirmar(show);
        menu.gameObject.SetActive(!show);
        volume.gameObject.SetActive(!show);
        title.text = show
            ? "<size=32>¿Reiniciar nivel?</size>\n<size=22>Perderás el progreso del nivel.</size>"
            : "PAUSA";
        title.rectTransform.anchoredPosition = new Vector2(0, show ? 96 : 150);
        ((RectTransform)resume.transform).anchoredPosition = new Vector2(0, show ? -14 : 76);
        ((RectTransform)restart.transform).anchoredPosition = new Vector2(0, show ? -90 : 4);
        resume.GetComponentInChildren<TMP_Text>(true).text = show ? "CANCELAR" : "REANUDAR";
        restart.GetComponentInChildren<TMP_Text>(true).text = show ? "SÍ, REINICIAR" : "REINICIAR NIVEL";
        if (!diario && show && resume.isActiveAndEnabled) resume.Select();
    }

    public void ReturnToMainMenu()
    {
        SetPaused(false);
        LoadScene(mainMenuSceneName);
    }

    private void SetPaused(bool paused)
    {
        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;

        if (pausePanel != null)
        {
            pausePanel.SetActive(paused && !diario);
            if (diario) diario.Mostrar(paused);
        }
    }

    private void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        if (PlayerController.CustomSceneLoader != null)
        {
            PlayerController.CustomSceneLoader.Invoke(sceneName);
        }
        else
        {
            SceneManager.LoadScene(sceneName);
        }
    }
}
