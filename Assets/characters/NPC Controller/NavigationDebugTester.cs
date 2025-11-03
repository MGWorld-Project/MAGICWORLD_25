using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using UnityEngine.AI;

public class NavigationButtonSystem : MonoBehaviour
{
    [Header("NPC References")]
    public AIWaypointNavigator waypointNavigator;
    public NPCController npcController;

    [Header("UI References")]
    public GameObject navigationPanel;
    public ScrollRect scrollView;
    public Transform buttonContainer;
    public Button navigationButtonPrefab;
    public Button closeButton;
    public Button stopNavigationButton;

    [Header("Settings")]
    public bool showStopButton = true;
    public bool autoCloseOnNavigation = false;

    private List<Button> locationButtons = new List<Button>();
    private bool isPanelOpen = false;

    private void Start()
    {
        // Auto-find components if not assigned
        if (waypointNavigator == null)
            waypointNavigator = GetComponent<AIWaypointNavigator>();

        if (npcController == null)
            npcController = GetComponent<NPCController>();

        // Setup UI events
        if (closeButton != null)
            closeButton.onClick.AddListener(CloseNavigationPanel);

        if (stopNavigationButton != null)
        {
            stopNavigationButton.onClick.AddListener(StopNavigation);
            stopNavigationButton.gameObject.SetActive(showStopButton);
        }

        // Initialize the button system
        InitializeNavigationButtons();

        // Close panel by default
        if (navigationPanel != null)
            navigationPanel.SetActive(false);
    }

    private void InitializeNavigationButtons()
    {
        // Clear existing buttons
        foreach (Button button in locationButtons)
        {
            if (button != null)
                Destroy(button.gameObject);
        }
        locationButtons.Clear();

        // Check if we have a waypoint navigator
        if (waypointNavigator == null)
        {
            Debug.LogError("NavigationButtonSystem: AIWaypointNavigator not found!");
            return;
        }

        // Get all available locations
        List<string> locations = waypointNavigator.GetAllLocationNames();

        if (locations.Count == 0)
        {
            Debug.LogWarning("NavigationButtonSystem: No waypoints configured in AIWaypointNavigator!");
            return;
        }

        // Create buttons for each location
        foreach (string locationName in locations)
        {
            CreateNavigationButton(locationName);
        }

        Debug.Log($"NavigationButtonSystem: Created {locationButtons.Count} navigation buttons");
    }

    private void CreateNavigationButton(string locationName)
    {
        if (buttonContainer == null || navigationButtonPrefab == null)
        {
            Debug.LogError("NavigationButtonSystem: Button container or prefab not assigned!");
            return;
        }

        // Instantiate new button
        Button newButton = Instantiate(navigationButtonPrefab, buttonContainer);
        newButton.gameObject.SetActive(true);

        // Set button text to location name
        TMP_Text buttonText = newButton.GetComponentInChildren<TMP_Text>();
        if (buttonText != null)
        {
            buttonText.text = locationName;
        }
        else
        {
            // Fallback to legacy Text component
            Text legacyText = newButton.GetComponentInChildren<Text>();
            if (legacyText != null)
                legacyText.text = locationName;
        }

        // Add click listener
        newButton.onClick.AddListener(() => OnLocationButtonClicked(locationName));

        // Store reference
        locationButtons.Add(newButton);
    }

    private void OnLocationButtonClicked(string locationName)
    {
        Debug.Log($"NavigationButtonSystem: Navigating to {locationName}");

        // Start navigation
        if (waypointNavigator != null)
        {
            waypointNavigator.NavigateToLocation(locationName);

            // Optional: Auto-close panel when navigation starts
            if (autoCloseOnNavigation)
            {
                CloseNavigationPanel();
            }
        }
        else
        {
            Debug.LogError("NavigationButtonSystem: WaypointNavigator not available!");
        }
    }

    [ContextMenu("Toggle Navigation Panel")]
    public void ToggleNavigationPanel()
    {
        if (navigationPanel == null)
        {
            Debug.LogError("NavigationButtonSystem: Navigation panel not assigned!");
            return;
        }

        isPanelOpen = !isPanelOpen;
        navigationPanel.SetActive(isPanelOpen);

        if (isPanelOpen)
        {
            // Refresh buttons when opening panel
            RefreshNavigationButtons();
        }
    }

    [ContextMenu("Open Navigation Panel")]
    public void OpenNavigationPanel()
    {
        if (navigationPanel != null)
        {
            navigationPanel.SetActive(true);
            isPanelOpen = true;
            RefreshNavigationButtons();
        }
    }

    [ContextMenu("Close Navigation Panel")]
    public void CloseNavigationPanel()
    {
        if (navigationPanel != null)
        {
            navigationPanel.SetActive(false);
            isPanelOpen = false;
        }
    }

    [ContextMenu("Stop Navigation")]
    public void StopNavigation()
    {
        if (waypointNavigator != null)
        {
            waypointNavigator.StopNavigation();
            Debug.Log("NavigationButtonSystem: Navigation stopped");
        }

        if (npcController != null)
        {
            npcController.ResumePatrol();
        }
    }

    private void RefreshNavigationButtons()
    {
        // Update button states based on current navigation status
        if (waypointNavigator != null && locationButtons.Count > 0)
        {
            bool isNavigating = waypointNavigator.IsNavigating();

            foreach (Button button in locationButtons)
            {
                if (button != null)
                {
                    // You can add visual feedback here, like changing colors
                    // based on whether navigation is active
                    Image buttonImage = button.GetComponent<Image>();
                    if (buttonImage != null)
                    {
                        buttonImage.color = isNavigating ? Color.gray : Color.white;
                    }

                    // Disable buttons while navigating if desired
                    // button.interactable = !isNavigating;
                }
            }
        }
    }

    [ContextMenu("Refresh Waypoint Buttons")]
    public void RefreshWaypointButtons()
    {
        InitializeNavigationButtons();
    }

    // Public method to dynamically add a new waypoint at runtime
    public void AddNavigationButton(string locationName, Transform waypointTransform)
    {
        if (waypointNavigator != null)
        {
            // Add to waypoint navigator
            waypointNavigator.AddWaypoint(locationName, waypointTransform);

            // Create new button
            CreateNavigationButton(locationName);

            Debug.Log($"NavigationButtonSystem: Added new navigation button for {locationName}");
        }
    }

    // Public method to check if navigation is available
    public bool IsNavigationAvailable()
    {
        return waypointNavigator != null &&
               waypointNavigator.GetAllLocationNames().Count > 0;
    }

    // Public method to get current navigation status
    public bool IsNavigating()
    {
        return waypointNavigator != null && waypointNavigator.IsNavigating();
    }

    // Update method to handle real-time UI updates
    private void Update()
    {
        // Update stop button visibility based on navigation status
        if (stopNavigationButton != null && showStopButton)
        {
            stopNavigationButton.gameObject.SetActive(IsNavigating());
        }

        // Optional: Update button states in real-time
        if (isPanelOpen && Time.frameCount % 30 == 0) // Update every 30 frames
        {
            RefreshNavigationButtons();
        }
    }

    // Auto-cleanup
    private void OnDestroy()
    {
        // Remove all button listeners to prevent memory leaks
        foreach (Button button in locationButtons)
        {
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
            }
        }
    }
}