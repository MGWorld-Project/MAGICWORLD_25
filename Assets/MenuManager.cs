using UnityEngine;
using UnityEngine.InputSystem;

public class MenuManager : MonoBehaviour
{
    [Header("Menu Settings")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private bool startWithMenuClosed = true;

    [Header("Input Settings")]
    [SerializeField] private InputActionReference menuToggleInput;

    [Header("Cursor Settings")]
    [SerializeField] private CursorLockMode cursorLockModeWhenMenuOpen = CursorLockMode.None;
    [SerializeField] private CursorLockMode cursorLockModeWhenMenuClosed = CursorLockMode.Locked;

    private bool isMenuOpen = false;

    void Start()
    {
        // Initialize menu state
        if (startWithMenuClosed)
        {
            CloseMenu();
        }
        else
        {
            OpenMenu();
        }

        // Enable the input action
        if (menuToggleInput != null)
        {
            menuToggleInput.action.Enable();
            menuToggleInput.action.performed += OnMenuToggle;
        }
        else
        {
            Debug.LogWarning("[MenuManager] Menu toggle input action is not assigned!");
        }
    }

    void OnDestroy()
    {
        // Clean up input action event
        if (menuToggleInput != null)
        {
            menuToggleInput.action.performed -= OnMenuToggle;
            menuToggleInput.action.Disable();
        }
    }

    private void OnMenuToggle(InputAction.CallbackContext context)
    {
        // Toggle menu when I key is pressed
        if (context.performed)
        {
            ToggleMenu();
        }
    }

    public void ToggleMenu()
    {
        if (isMenuOpen)
        {
            CloseMenu();
        }
        else
        {
            OpenMenu();
        }
    }

    public void OpenMenu()
    {
        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(true);
            isMenuOpen = true;

            // Show and unlock cursor
            Cursor.visible = true;
            Cursor.lockState = cursorLockModeWhenMenuOpen;

            // Pause the game (optional)
            Time.timeScale = 0f;

            Debug.Log("[MenuManager] Menu opened");
        }
        else
        {
            Debug.LogError("[MenuManager] Main menu panel is not assigned!");
        }
    }

    public void CloseMenu()
    {
        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(false);
            isMenuOpen = false;

            // Hide and lock cursor
            Cursor.visible = false;
            Cursor.lockState = cursorLockModeWhenMenuClosed;

            // Resume the game (optional)
            Time.timeScale = 1f;

            Debug.Log("[MenuManager] Menu closed");
        }
        else
        {
            Debug.LogError("[MenuManager] Main menu panel is not assigned!");
        }
    }

    // Public properties for other scripts to check menu state
    public bool IsMenuOpen => isMenuOpen;

    // Public methods that can be called from UI buttons
    public void OnResumeButtonClicked()
    {
        CloseMenu();
    }

    public void OnQuitButtonClicked()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
    }

    public void OnRestartButtonClicked()
    {
        Time.timeScale = 1f; // Ensure time scale is reset
        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex
        );
    }

    // Optional: Handle ESC key as well (common for menus)
    void Update()
    {
        // Fallback for ESC key if you want it as alternative
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (isMenuOpen)
            {
                CloseMenu();
            }
        }
    }
}