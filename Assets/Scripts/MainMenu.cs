using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    public Button continueButton;
    public string firstLevel = "Level01_Pantry";

    void Start()
    {
        Time.timeScale = 1f;
        continueButton.interactable = SaveSystem.HasSave();
    }

    public void NewGame()
    {
        SaveSystem.Delete();
        SceneManager.LoadScene(firstLevel);
    }

    public void Continue()
    {
        if (SaveSystem.HasSave())
            SceneManager.LoadScene(SaveSystem.GetScene());
    }

    public void Quit()
    {
        Application.Quit();
    }
}
