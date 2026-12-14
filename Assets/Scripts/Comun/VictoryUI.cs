using UnityEngine;
using UnityEngine.SceneManagement;

// Controlador de cierre al restaurar el Reloj Astral: transiciona a la escena final 03_Final — Autor: Allan Becerra
public class VictoryUI : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private GameObject victoryPanel;
    [SerializeField] private string finalSceneName = "03_Final";
    [SerializeField] private string level1SceneName = "01_Nivel_Jardin";
    [SerializeField] private string mainMenuSceneName = "00_MainMenu";

    public bool IsShowing { get; private set; }

    private void Awake()
    {
        if (victoryPanel != null)
        {
            victoryPanel.SetActive(false);
        }
    }

    private void OnEnable()
    {
        ClockRestoreVisual.OnClockRestoredVictoryReady += ShowVictory;
    }

    private void OnDisable()
    {
        ClockRestoreVisual.OnClockRestoredVictoryReady -= ShowVictory;
    }

    public void ShowVictory()
    {
        IsShowing = true;
        if (!string.IsNullOrEmpty(finalSceneName))
        {
            LoadScene(finalSceneName);
            return;
        }

        if (victoryPanel != null)
        {
            victoryPanel.SetActive(true);
        }
    }

    public void PlayAgainFromStart()
    {
        Time.timeScale = 1f;
        LoadScene(level1SceneName);
    }

    public void ReplayCurrentLevel()
    {
        Time.timeScale = 1f;
        LoadScene(SceneManager.GetActiveScene().name);
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        LoadScene(mainMenuSceneName);
    }

    private void LoadScene(string sceneName)
    {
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
