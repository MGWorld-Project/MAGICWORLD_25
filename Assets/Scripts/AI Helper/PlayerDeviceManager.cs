using UnityEngine;
using UnityEngine.InputSystem;
using Cinemachine;

namespace StarterAssets
{
    public class PlayerDeviceManager : MonoBehaviour
    {
        [SerializeField] private ThirdPersonController thirdPersonController;
        [SerializeField] private GameObject deviceObject;
        [SerializeField] private CinemachineVirtualCamera deviceCamera;
        [SerializeField] private CinemachineVirtualCamera playerCamera;
        [SerializeField] private int deviceCameraPriority = 15;
        [SerializeField] private int playerCameraPriority = 10;
        [SerializeField] private InputActionReference toggleDeviceAction; // Reference to Input Action for key press

        private bool isDeviceActive = false;
        private int originalPlayerCameraPriority;
        private int originalDeviceCameraPriority;

        private void Awake()
        {
            // Ensure required components are assigned
            if (thirdPersonController == null)
            {
                thirdPersonController = GetComponent<ThirdPersonController>();
            }

            if (deviceObject == null)
            {
                Debug.LogError("Device Object not assigned in PlayerDeviceManager");
            }

            if (deviceCamera == null || playerCamera == null)
            {
                Debug.LogError("Cinemachine cameras not assigned in PlayerDeviceManager");
            }

            if (toggleDeviceAction == null)
            {
                Debug.LogError("Toggle Device Input Action not assigned in PlayerDeviceManager");
            }

            // Store original camera priorities
            originalPlayerCameraPriority = playerCamera.Priority;
            originalDeviceCameraPriority = deviceCamera.Priority;
            deviceObject.SetActive(false);
        }

        private void OnEnable()
        {
            // Subscribe to the input action
            if (toggleDeviceAction != null)
            {
                toggleDeviceAction.action.Enable();
                toggleDeviceAction.action.performed += OnToggleDeviceInput;
            }
        }

        private void OnDisable()
        {
            // Unsubscribe from the input action
            if (toggleDeviceAction != null)
            {
                toggleDeviceAction.action.performed -= OnToggleDeviceInput;
                toggleDeviceAction.action.Disable();
            }
        }

        private void OnToggleDeviceInput(InputAction.CallbackContext context)
        {
            // Toggle device when the assigned key is pressed
            ToggleDevice();
        }

        public void ToggleDevice()
        {
            isDeviceActive = !isDeviceActive;

            if (isDeviceActive)
            {
                // Activate device mode
                deviceObject.SetActive(true);
                thirdPersonController.enabled = false;

                // Switch camera priority
                deviceCamera.Priority = deviceCameraPriority;
                playerCamera.Priority = playerCameraPriority;

                // Show and unlock cursor
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;

                Debug.Log("Device activated, player controls disabled");
            }
            else
            {
                // Deactivate device mode
                deviceObject.SetActive(false);
                thirdPersonController.enabled = true;

                // Restore camera priorities
                deviceCamera.Priority = originalDeviceCameraPriority;
                playerCamera.Priority = originalPlayerCameraPriority;

                // Hide and lock cursor
                Cursor.visible = false;
                Cursor.lockState = CursorLockMode.Locked;

                Debug.Log("Device deactivated, player controls enabled");
            }
        }

        // Optional: Getter to check device state
        public bool IsDeviceActive()
        {
            return isDeviceActive;
        }
    }
}