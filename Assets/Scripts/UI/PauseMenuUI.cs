using UnityEngine;
using UnityEngine.SceneManagement;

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

    private void Start()
    {
        SetPaused(false);
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
        {
            return;
        }

        VictoryUI victory = FindFirstObjectByType<VictoryUI>(FindObjectsInactive.Include);
        if (victory != null && victory.IsShowing)
        {
            return;
        }

        SetPaused(!IsPaused);
    }

    public void ResumeGame()
    {
        SetPaused(false);
    }

    public void RestartLevel()
    {
        SetPaused(false);
        string activeScene = SceneManager.GetActiveScene().name;
        LoadScene(activeScene);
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
            pausePanel.SetActive(paused);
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
