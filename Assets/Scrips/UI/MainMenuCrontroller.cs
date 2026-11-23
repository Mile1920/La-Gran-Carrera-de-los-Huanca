
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [Header("Paneles del menú")]
    public GameObject mainPanel;
    public GameObject optionsPanel;

    public void PlayGame()
    {
        SceneManager.LoadScene("Mapa_Jugable");
    }

    public void OpenOptions()
    {
        if (mainPanel != null)
            mainPanel.SetActive(false);

        if (optionsPanel != null)
            optionsPanel.SetActive(true);
    }

    public void BackToMenu()
    {
        if (optionsPanel != null)
            optionsPanel.SetActive(false);

        if (mainPanel != null)
            mainPanel.SetActive(true);
    }

    public void QuitGame()
    {
        Debug.Log("Cerrando el juego...");
        Application.Quit();
    }
}
