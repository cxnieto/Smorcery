using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenu : MonoBehaviour
{
    public static bool isPaused;

    public GameObject pausePanel;
    public string menuScene = "MainMenu";

    InputActionMap playerMap;
    InputAction pauseAction;

    void Awake()
    {
        isPaused = false;
        playerMap = InputSystem.actions.FindActionMap("Player");
        pauseAction = InputSystem.actions.FindAction("Pause");
        pausePanel.SetActive(false);
    }

    void Update()
    {
        if (!pauseAction.WasPressedThisFrame())
            return;

        if (isPaused)
            Resume();
        else
            Pause();
    }

    public void Pause()
    {
        isPaused = true;
        Time.timeScale = 0f;
        playerMap.Disable();
        pauseAction.Enable();
        pausePanel.SetActive(true);
    }

    public void Resume()
    {
        isPaused = false;
        Time.timeScale = 1f;
        pausePanel.SetActive(false);
        playerMap.Enable();
    }

    public void GoToMenu()
    {
        Resume();
        SceneManager.LoadScene(menuScene);
    }

    void OnDestroy()
    {
        if (!isPaused)
            return;
        isPaused = false;
        Time.timeScale = 1f;
        playerMap.Enable();
    }
}
