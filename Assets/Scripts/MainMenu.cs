using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    public Button continueButton;
    public string firstLevel = "World";

    void Start()
    {
        Time.timeScale = 1f;
        continueButton.interactable = SaveSystem.GetScene() == firstLevel;
    }

    public void NewGame()
    {
        SaveSystem.Delete();
        SaveSystem.ClearRun();
        SceneManager.LoadScene(firstLevel);
    }

    public void Continue()
    {
        SaveSystem.ClearRun();
        if (SaveSystem.GetScene() == firstLevel)
            SceneManager.LoadScene(firstLevel);
    }

    public void Quit()
    {
        Application.Quit();
    }
}
