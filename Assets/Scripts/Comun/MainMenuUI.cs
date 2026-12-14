using UnityEngine;
using UnityEngine.SceneManagement;

// Controlador del menú principal con inicio, continuar, niveles y salida — Autor: Allan Becerra
/// <summary>
/// Controlador del Menú Principal (00_MainMenu).
/// Permite iniciar partida, seleccionar nivel, ver controles y salir.
/// </summary>
public class MainMenuUI : MonoBehaviour
{
    [Header("Escenas")]
    [SerializeField] private string level1SceneName = "01_Nivel_Jardin";
    [SerializeField] private string level2SceneName = "02_Nivel_Reloj";

    [Header("Paneles")]
    [SerializeField] private GameObject mainButtonsPanel;
    [SerializeField] private GameObject levelSelectPanel;
    [SerializeField] private GameObject controlsPanel;

    private AstralMenu archive;

    private void Start()
    {
        Time.timeScale = 1f;
        archive = gameObject.AddComponent<AstralMenu>();
        if (!archive.Build(this))
        {
            Destroy(archive);
            archive = null;
        }
        ShowMainPanel();
    }

    public void PlayFromStart()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.IniciarNuevaPartida();
        }
        LoadScene(level1SceneName);
    }

    public void ContinueSavedGame()
    {
        if (GameManager.CargarPartidaGuardadaCallback != null)
        {
            GameManager.CargarPartidaGuardadaCallback.Invoke();
            return;
        }

        PlayFromStart();
    }

    public void LoadLevel1()
    {
        LoadScene(level1SceneName);
    }

    public void LoadLevel2()
    {
        LoadScene(level2SceneName);
    }

    public void ShowMainPanel()
    {
        SetPanelStates(main: true, levelSelect: false, controls: false);
    }

    public void ShowLevelSelectPanel()
    {
        SetPanelStates(main: false, levelSelect: true, controls: false);
    }

    public void ShowControlsPanel()
    {
        SetPanelStates(main: false, levelSelect: false, controls: true);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void SetPanelStates(bool main, bool levelSelect, bool controls)
    {
        if (archive)
        {
            archive.Show(main ? 0 : levelSelect ? 1 : 2);
            return;
        }
        if (mainButtonsPanel != null) mainButtonsPanel.SetActive(main);
        if (levelSelectPanel != null) levelSelectPanel.SetActive(levelSelect);
        if (controlsPanel != null) controlsPanel.SetActive(controls);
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
