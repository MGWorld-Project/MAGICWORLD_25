using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
namespace StarterAssets
{
    public class StarterAssetsInputs : MonoBehaviour
    {
        [Header("Character Input Values")]
        public Vector2 move;
        public Vector2 look;
        public bool jump;
        public bool sprint;

        [Header("Movement Settings")]
        public bool analogMovement;

        [Header("Mouse Cursor Settings")]
        public bool cursorLocked = true;
        public bool cursorInputForLook = true;

        // Reference to the controller to check if input should be processed
        private ThirdPersonController _controller;

        private void Start()
        {
            // Get reference to the controller
            _controller = GetComponent<ThirdPersonController>();
            if (_controller == null)
            {
                Debug.LogError("StarterAssetsInputs: No ThirdPersonController found on this GameObject!");
            }
        }

#if ENABLE_INPUT_SYSTEM
        public void OnMove(InputValue value)
        {
            // Only process input if movement and input are enabled
            if (_controller != null && _controller.IsMovementEnabled() && _controller.IsInputEnabled())
            {
                MoveInput(value.Get<Vector2>());
            }
            else
            {
                MoveInput(Vector2.zero);
            }
        }

        public void OnLook(InputValue value)
        {
            if (cursorInputForLook)
            {
                // Only process look input if input is enabled
                if (_controller != null && _controller.IsInputEnabled())
                {
                    LookInput(value.Get<Vector2>());
                }
                else
                {
                    LookInput(Vector2.zero);
                }
            }
        }

        public void OnJump(InputValue value)
        {
            // Only process jump input if movement and input are enabled
            if (_controller != null && _controller.IsMovementEnabled() && _controller.IsInputEnabled())
            {
                JumpInput(value.isPressed);
            }
            else
            {
                JumpInput(false);
            }
        }

        public void OnSprint(InputValue value)
        {
            // Only process sprint input if movement and input are enabled
            if (_controller != null && _controller.IsMovementEnabled() && _controller.IsInputEnabled())
            {
                SprintInput(value.isPressed);
            }
            else
            {
                SprintInput(false);
            }
        }
#endif

        public void MoveInput(Vector2 newMoveDirection)
        {
            move = newMoveDirection;
        }

        public void LookInput(Vector2 newLookDirection)
        {
            look = newLookDirection;
        }

        public void JumpInput(bool newJumpState)
        {
            jump = newJumpState;
        }

        public void SprintInput(bool newSprintState)
        {
            sprint = newSprintState;
        }

        // Method to force clear all inputs (called by controller when movement is disabled)
        public void ClearAllInputs()
        {
            move = Vector2.zero;
            look = Vector2.zero;
            jump = false;
            sprint = false;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            SetCursorState(cursorLocked);
        }

        private void SetCursorState(bool newState)
        {
            Cursor.lockState = newState ? CursorLockMode.Locked : CursorLockMode.None;
        }
    }
}