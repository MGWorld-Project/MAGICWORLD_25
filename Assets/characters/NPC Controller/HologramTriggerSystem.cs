using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[System.Serializable]
public class GameObjectToggle
{
    [Header("Game Object Settings")]
    public GameObject targetObject;
    public bool startActive = false;
    public bool toggleOnActivate = true; // If false, only activates, doesn't toggle

    [Header("Events")]
    public UnityEvent OnActivate;
    public UnityEvent OnDeactivate;

    [HideInInspector]
    public bool isActive;

    public void Initialize()
    {
        if (targetObject != null)
        {
            targetObject.SetActive(startActive);
            isActive = startActive;
        }
    }

    public void Activate()
    {
        if (targetObject != null)
        {
            if (toggleOnActivate)
            {
                // Toggle between active/inactive
                bool newState = !targetObject.activeInHierarchy;
                targetObject.SetActive(newState);
                isActive = newState;

                if (newState)
                    OnActivate?.Invoke();
                else
                    OnDeactivate?.Invoke();

                Debug.Log($"{targetObject.name} {(newState ? "activated" : "deactivated")}!");
            }
            else
            {
                // Only activate if not already active
                if (!targetObject.activeInHierarchy)
                {
                    targetObject.SetActive(true);
                    isActive = true;
                    OnActivate?.Invoke();
                    Debug.Log($"{targetObject.name} activated!");
                }
            }
        }
    }

    public void Deactivate()
    {
        if (targetObject != null && targetObject.activeInHierarchy)
        {
            targetObject.SetActive(false);
            isActive = false;
            OnDeactivate?.Invoke();
            Debug.Log($"{targetObject.name} deactivated!");
        }
    }
}

public class HologramTriggerSystem : MonoBehaviour
{
    [Header("Trigger Settings")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private string promptText = "Press E to start lecture";
    [SerializeField] private KeyCode activateKey = KeyCode.E;
    [SerializeField] private KeyCode deactivateKey = KeyCode.Escape;

    [Header("UI Appearance")]
    [SerializeField] private Vector2 promptOffset = new Vector2(0, 50);
    [SerializeField] private Color backgroundColor = new Color(0, 0, 0, 0.7f);
    [SerializeField] private Color textColor = Color.white;
    [SerializeField] private int fontSize = 16;
    [SerializeField] private Font customFont; // Optional custom font

    [Header("Button Settings")]
    [SerializeField] private Vector2 buttonSize = new Vector2(120, 40);
    [SerializeField] private Vector2 buttonSpacing = new Vector2(10, 0);
    [SerializeField] private Color buttonColor = new Color(0.2f, 0.6f, 1f, 0.8f);
    [SerializeField] private Color buttonTextColor = Color.white;
    [SerializeField] private int buttonFontSize = 14;

    [Header("Game Objects to Toggle")]
    [SerializeField] private GameObjectToggle[] gameObjectToggles;

    public GameObjectToggle gameToggle;

    [Header("Global Events")]
    public UnityEvent OnPlayerEnterTrigger;
    public UnityEvent OnPlayerExitTrigger;
    public UnityEvent OnActivatePressed;
    public UnityEvent OnDeactivatePressed;

    // Auto-generated UI components
    private Canvas autoCanvas;
    private GameObject promptPanel;
    private Text promptTextComponent;
    private Button activateButton;
    private Button deactivateButton;
    private bool playerInTrigger = false;
    private bool isActivated = false; // Track current state
    private EventSystem eventSystem; // Reference to event system

    void Start()
    {
        // Initialize all game object toggles
        foreach (var toggle in gameObjectToggles)
        {
            toggle.Initialize();
        }

        // Ensure EventSystem exists
        EnsureEventSystem();

        // Create the UI automatically
        CreatePromptUI();

        // Initially hide all buttons
        HideButtons();
    }

    void Update()
    {
        // Only check for input when player is in trigger
        if (playerInTrigger)
        {
            // Check for activation key - only if not already activated
            if (Input.GetKeyDown(activateKey) && !isActivated)
            {
                OnActivateButtonPressed();
            }

            // Check for deactivation key - only if currently activated
            if (Input.GetKeyDown(deactivateKey) && isActivated)
            {
                OnDeactivateButtonPressed();
            }
        }

        // Update prompt position to follow this object
        if (promptPanel != null && playerInTrigger)
        {
            UpdatePromptPosition();
        }
    }

    private void EnsureEventSystem()
    {
        // Check if EventSystem already exists
        eventSystem = FindObjectOfType<EventSystem>();

        if (eventSystem == null)
        {
            // Create EventSystem if it doesn't exist
            GameObject eventSystemObj = new GameObject("EventSystem");
            eventSystem = eventSystemObj.AddComponent<EventSystem>();
            eventSystemObj.AddComponent<StandaloneInputModule>();
            Debug.Log("Created EventSystem for UI interaction");
        }
        else
        {
            Debug.Log("EventSystem found: " + eventSystem.name);
        }
    }

    private void CreatePromptUI()
    {
        // Create Canvas
        GameObject canvasObj = new GameObject("AutoPromptCanvas_" + gameObject.name);
        autoCanvas = canvasObj.AddComponent<Canvas>();
        autoCanvas.renderMode = RenderMode.WorldSpace;

        // Set the world camera properly
        if (Camera.main != null)
        {
            autoCanvas.worldCamera = Camera.main;
        }
        else
        {
            // Fallback to any active camera
            Camera[] cameras = FindObjectsOfType<Camera>();
            if (cameras.Length > 0)
            {
                autoCanvas.worldCamera = cameras[0];
            }
        }

        // Add Canvas Scaler
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        // Add Graphic Raycaster - CRITICAL for button interaction
        GraphicRaycaster raycaster = canvasObj.AddComponent<GraphicRaycaster>();

        // Ensure the canvas can receive events
        autoCanvas.sortingOrder = 100; // High sorting order to be on top

        // Create main Panel
        promptPanel = new GameObject("PromptPanel");
        promptPanel.transform.SetParent(canvasObj.transform, false);

        // Add Image component for background
        Image panelImage = promptPanel.AddComponent<Image>();
        panelImage.color = backgroundColor;

        // Set panel size and position (make it larger to accommodate buttons)
        RectTransform panelRect = promptPanel.GetComponent<RectTransform>();
        panelRect.sizeDelta = new Vector2(300, 120);

        // Create Text
        GameObject textObj = new GameObject("PromptText");
        textObj.transform.SetParent(promptPanel.transform, false);

        promptTextComponent = textObj.AddComponent<Text>();
        promptTextComponent.text = promptText;
        promptTextComponent.color = textColor;
        promptTextComponent.fontSize = fontSize;
        promptTextComponent.alignment = TextAnchor.MiddleCenter;

        // Set font
        if (customFont != null)
            promptTextComponent.font = customFont;
        else
            promptTextComponent.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Set text rect (position at top of panel)
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0, 0.6f);
        textRect.anchorMax = new Vector2(1, 1);
        textRect.sizeDelta = Vector2.zero;
        textRect.offsetMin = new Vector2(10, 5);
        textRect.offsetMax = new Vector2(-10, -5);

        // Create Activate Button (centered since only one will show at a time)
        CreateButton("ActivateButton", "Start Lecture", new Vector2(0, -15), OnActivateButtonPressed, out activateButton);

        // Create Deactivate Button (same position, will be hidden initially)
        CreateButton("DeactivateButton", "Stop", new Vector2(0, -15), OnDeactivateButtonPressed, out deactivateButton);

        // Initially hide the prompt
        promptPanel.SetActive(false);

        // Position the canvas
        UpdatePromptPosition();
    }

    private void CreateButton(string name, string buttonText, Vector2 localPosition, UnityEngine.Events.UnityAction onClick, out Button button)
    {
        // Create button GameObject
        GameObject buttonObj = new GameObject(name);
        buttonObj.transform.SetParent(promptPanel.transform, false);

        // Add Button component
        button = buttonObj.AddComponent<Button>();

        // Add Image component for button background
        Image buttonImage = buttonObj.AddComponent<Image>();
        buttonImage.color = buttonColor;

        // Set button rect transform
        RectTransform buttonRect = buttonObj.GetComponent<RectTransform>();
        buttonRect.sizeDelta = buttonSize;
        buttonRect.anchoredPosition = localPosition;

        // Create button text
        GameObject buttonTextObj = new GameObject("Text");
        buttonTextObj.transform.SetParent(buttonObj.transform, false);

        Text buttonTextComponent = buttonTextObj.AddComponent<Text>();
        buttonTextComponent.text = buttonText;
        buttonTextComponent.color = buttonTextColor;
        buttonTextComponent.fontSize = buttonFontSize;
        buttonTextComponent.alignment = TextAnchor.MiddleCenter;

        // Set font
        if (customFont != null)
            buttonTextComponent.font = customFont;
        else
            buttonTextComponent.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Set button text rect
        RectTransform buttonTextRect = buttonTextObj.GetComponent<RectTransform>();
        buttonTextRect.anchorMin = Vector2.zero;
        buttonTextRect.anchorMax = Vector2.one;
        buttonTextRect.sizeDelta = Vector2.zero;
        buttonTextRect.offsetMin = Vector2.zero;
        buttonTextRect.offsetMax = Vector2.zero;

        // Add button listener with better event handling
        button.onClick.AddListener(() => {
            Debug.Log($"Button {name} clicked!");
            onClick.Invoke();
        });
    }

    private void OnActivateButtonPressed()
    {
        Debug.Log("OnActivateButtonPressed called - Current state: " + isActivated);

        if (!isActivated) // Only activate if not already activated
        {
            ActivateGameObjects();
            OnActivatePressed?.Invoke();
            isActivated = true;

            // Switch button visibility: hide activate, show deactivate
            if (activateButton != null)
                activateButton.gameObject.SetActive(false);
            if (deactivateButton != null)
                deactivateButton.gameObject.SetActive(true);

            Debug.Log("Activated - New State: " + isActivated);
        }
        else
        {
            Debug.Log("Already activated, ignoring button press");
        }
    }

    public void OnDeactivateButtonPressed()
    {
        Debug.Log("OnDeactivateButtonPressed called - Current state: " + isActivated);

        if (isActivated) // Only deactivate if currently activated
        {
            DeactivateGameObjects();
            OnDeactivatePressed?.Invoke();
            isActivated = false;

            // Switch button visibility: hide deactivate, show activate
            if (deactivateButton != null)
                deactivateButton.gameObject.SetActive(false);
            if (activateButton != null)
                activateButton.gameObject.SetActive(true);

            Debug.Log("Deactivated - New State: " + isActivated);
        }
        else
        {
            Debug.Log("Already deactivated, ignoring button press");
        }
    }

    private void UpdatePromptPosition()
    {
        if (autoCanvas != null)
        {
            // Position canvas relative to this object
            Vector3 worldPos = transform.position + new Vector3(promptOffset.x, promptOffset.y, 0);
            autoCanvas.transform.position = worldPos;

            // Make canvas face the camera
            if (Camera.main != null)
            {
                autoCanvas.transform.LookAt(Camera.main.transform);
                autoCanvas.transform.Rotate(0, 180, 0); // Flip to face player
            }

            // Set appropriate scale for world space
            autoCanvas.transform.localScale = Vector3.one * 0.01f;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(playerTag))
        {
            playerInTrigger = true;
            ShowPrompt();
            ShowButtons();
            OnPlayerEnterTrigger?.Invoke();
            Debug.Log("Player entered trigger zone");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag(playerTag))
        {
            playerInTrigger = false;
            HidePrompt();
            HideButtons();
            // Reset state when leaving trigger
            isActivated = false;
            OnPlayerExitTrigger?.Invoke();
            Debug.Log("Player exited trigger zone - State reset");
        }
    }

    private void ShowPrompt()
    {
        if (promptPanel != null)
        {
            promptPanel.SetActive(true);
            // Update the prompt text with current key
            if (promptTextComponent != null)
            {
                promptTextComponent.text = $"Press {activateKey} to start lecture or use buttons below";
            }
        }
    }

    private void HidePrompt()
    {
        if (promptPanel != null)
        {
            promptPanel.SetActive(false);
        }
    }

    private void ShowButtons()
    {
        // Show appropriate button based on current state
        if (!isActivated)
        {
            // Show activate button when not activated
            if (activateButton != null)
                activateButton.gameObject.SetActive(true);
            if (deactivateButton != null)
                deactivateButton.gameObject.SetActive(false);
        }
        else
        {
            // Show deactivate button when activated
            if (activateButton != null)
                activateButton.gameObject.SetActive(false);
            if (deactivateButton != null)
                deactivateButton.gameObject.SetActive(true);
        }
    }

    private void HideButtons()
    {
        if (activateButton != null)
            activateButton.gameObject.SetActive(false);
        if (deactivateButton != null)
            deactivateButton.gameObject.SetActive(false);
    }

    public void ActivateGameObjects()
    {
        foreach (var toggle in gameObjectToggles)
        {
            toggle.Activate();
        }
    }

    public void DeactivateGameObjects()
    {
        foreach (var toggle in gameObjectToggles)
        {
            toggle.Deactivate();
        }
    }

    // Public methods for external control
    public void SetPromptText(string newText)
    {
        promptText = newText;
        if (promptTextComponent != null)
            promptTextComponent.text = newText;
    }

    public void ActivateByIndex(int index)
    {
        if (index >= 0 && index < gameObjectToggles.Length)
        {
            gameObjectToggles[index].Activate();
        }
    }

    public void DeactivateByIndex(int index)
    {
        if (index >= 0 && index < gameObjectToggles.Length)
        {
            gameObjectToggles[index].Deactivate();
        }
    }

    public bool IsPlayerInTrigger()
    {
        return playerInTrigger;
    }

    // Public methods to control button visibility externally
    public void SetButtonsActive(bool active)
    {
        if (active)
            ShowButtons();
        else
            HideButtons();
    }

    // Reset button state to show activate button (useful for external control)
    public void ResetButtonState()
    {
        isActivated = false;
        if (activateButton != null)
            activateButton.gameObject.SetActive(true);
        if (deactivateButton != null)
            deactivateButton.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        // Clean up auto-generated UI when object is destroyed
        if (autoCanvas != null)
        {
            DestroyImmediate(autoCanvas.gameObject);
        }
    }

    // Debug method to check EventSystem status
    void OnGUI()
    {
        if (playerInTrigger && Application.isEditor)
        {
            GUILayout.BeginArea(new Rect(10, 10, 300, 100));
            GUILayout.Label("EventSystem Active: " + (eventSystem != null && eventSystem.enabled));
            GUILayout.Label("Current State: " + (isActivated ? "Activated" : "Deactivated"));
            if (GUILayout.Button("Force Reset EventSystem"))
            {
                if (eventSystem != null)
                {
                    eventSystem.enabled = false;
                    eventSystem.enabled = true;
                    Debug.Log("EventSystem reset");
                }
            }
            GUILayout.EndArea();
        }
    }
}