using System;
using System.Collections.Generic;
using Otval.Cutscenes;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// In-game pause menu: Escape toggles the panel, the buttons resume the game,
/// open the settings screen as an additive overlay (preserving session state),
/// leave to the main menu, or quit.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject panel;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button menuButton;
    [SerializeField] private Button quitButton;
    [SerializeField] private PlayerControlLock playerControlLock;

    public static bool IsPaused { get; private set; }

    private CanvasGroup panelCanvasGroup;
    private IDisposable controlLockToken;
    private bool isPaused;
    private bool isSettingsOpen;
    private bool waitingToArmButtons;
    private int armButtonsAtFrame;
    private int ignoreEscapeFrame = -1;
    private readonly List<Canvas> hiddenOverlayCanvases = new List<Canvas>();

    private void Awake()
    {
        if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
        if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
        if (menuButton != null) menuButton.onClick.AddListener(GoToMenu);
        if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
        if (playerControlLock == null) playerControlLock = FindAnyObjectByType<PlayerControlLock>();

        if (panel != null)
        {
            panelCanvasGroup = panel.GetComponent<CanvasGroup>();
            if (panelCanvasGroup == null)
            {
                panelCanvasGroup = panel.AddComponent<CanvasGroup>();
            }
            panel.SetActive(false);
        }
    }

    private void OnDisable()
    {
        RestoreHiddenOverlayCanvases();

        if (isPaused)
        {
            isPaused = false;
            IsPaused = false;
            isSettingsOpen = false;
            waitingToArmButtons = false;
            controlLockToken?.Dispose();
            controlLockToken = null;
            Time.timeScale = 1f;
        }
    }

    private void Update()
    {
        if (waitingToArmButtons && panelCanvasGroup != null)
        {
            bool pointerHeld = Mouse.current != null && Mouse.current.leftButton.isPressed;
            if (Time.frameCount >= armButtonsAtFrame && !pointerHeld)
            {
                panelCanvasGroup.interactable = true;
                waitingToArmButtons = false;
            }
        }

        if (isSettingsOpen || SettingsSceneController.IsOverlayLoading)
        {
            return;
        }

        if (Time.frameCount == ignoreEscapeFrame)
        {
            return;
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (isPaused) Resume();
            else Pause();
        }
    }

    public void Pause()
    {
        if (isPaused) return;
        isPaused = true;
        IsPaused = true;

        Time.timeScale = 0f;

        if (playerControlLock != null)
        {
            controlLockToken = playerControlLock.Acquire();
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        ShowPausePanelGuarded();
    }

    public void Resume()
    {
        if (!isPaused) return;
        isPaused = false;
        IsPaused = false;
        isSettingsOpen = false;
        waitingToArmButtons = false;

        RestoreHiddenOverlayCanvases();

        if (panel != null) panel.SetActive(false);
        Time.timeScale = 1f;

        if (controlLockToken != null)
        {
            controlLockToken.Dispose();
            controlLockToken = null;
        }

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void OpenSettings()
    {
        if (!isPaused || isSettingsOpen) return;
        isSettingsOpen = true;
        waitingToArmButtons = false;

        if (panel != null) panel.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);

        HideCompetingOverlayCanvases();
        SettingsSceneController.OpenAsOverlay(OnSettingsOverlayClosed);
    }

    public void GoToMenu()
    {
        isPaused = false;
        IsPaused = false;
        isSettingsOpen = false;
        waitingToArmButtons = false;

        RestoreHiddenOverlayCanvases();

        if (controlLockToken != null)
        {
            controlLockToken.Dispose();
            controlLockToken = null;
        }

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene("Menu");
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    private void OnSettingsOverlayClosed(bool resumeGame)
    {
        isSettingsOpen = false;
        ignoreEscapeFrame = Time.frameCount;
        RestoreHiddenOverlayCanvases();

        if (resumeGame)
        {
            Resume();
            return;
        }

        if (isPaused)
        {
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            ShowPausePanelGuarded();
        }
    }

    private void ShowPausePanelGuarded()
    {
        if (panel == null) return;
        panel.SetActive(true);
        if (panelCanvasGroup == null)
        {
            panelCanvasGroup = panel.GetComponent<CanvasGroup>();
            if (panelCanvasGroup == null) panelCanvasGroup = panel.AddComponent<CanvasGroup>();
        }
        // Prevent same-frame or cursor-unlock clicks from firing a button immediately on pause.
        panelCanvasGroup.blocksRaycasts = true;
        panelCanvasGroup.interactable = false;
        waitingToArmButtons = true;
        armButtonsAtFrame = Time.frameCount + 1;
    }

    private void HideCompetingOverlayCanvases()
    {
        RestoreHiddenOverlayCanvases();
        Scene hostScene = gameObject.scene;
        Canvas myCanvas = GetComponent<Canvas>();

        foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (canvas == null || canvas == myCanvas || !canvas.enabled) continue;
            if (canvas.gameObject.scene != hostScene) continue;
            if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;

            canvas.enabled = false;
            hiddenOverlayCanvases.Add(canvas);
        }
    }

    private void RestoreHiddenOverlayCanvases()
    {
        for (int i = 0; i < hiddenOverlayCanvases.Count; i++)
        {
            if (hiddenOverlayCanvases[i] != null)
            {
                hiddenOverlayCanvases[i].enabled = true;
            }
        }
        hiddenOverlayCanvases.Clear();
    }
}
