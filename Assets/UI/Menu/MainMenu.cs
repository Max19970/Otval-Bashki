using UnityEngine;

public class MainMenu : MonoBehaviour
{
    [Header("Credits")]
    [SerializeField] private GameObject creditsScreenObject;

    public void ExitButton()
    {
        Debug.Log("Exit");
        Application.Quit();
    }

    public void OpenCredits()
    {
        if (creditsScreenObject == null || creditsScreenObject.activeSelf) return;
        creditsScreenObject.SetActive(true);
    }
}
