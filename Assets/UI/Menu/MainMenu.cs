using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [Header("Credits")]
    [SerializeField] private GameObject creditsScreenObject;

    private void OnEnable()
    {
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void ExitButton()
    {
        Debug.Log("Exit");
        Application.Quit();
    }

    public void OpenCredits()
    {
        if (creditsScreenObject == null)
        {
            var found = FindAnyObjectByType<CreditsScreen>(FindObjectsInactive.Include);
            if (found != null) creditsScreenObject = found.gameObject;
        }
        if (creditsScreenObject == null || creditsScreenObject.activeSelf) return;
        creditsScreenObject.SetActive(true);
    }

    public void OpenSettings()
    {
        SettingsSceneController.PrepareStandaloneReturn("Menu");
        SceneManager.LoadScene("Settings");
    }
}
