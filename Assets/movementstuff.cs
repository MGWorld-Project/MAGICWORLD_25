using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class BasicMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 5f;
    public float gravity = -9.81f;

    private CharacterController controller;
    private Vector3 velocity;

    void Start()
    {
        controller = GetComponent<CharacterController>();
    }

    void Update()
    {
        // Get WASD input (Unity maps this to Horizontal = A/D, Vertical = W/S)
        float moveX = Input.GetAxis("Horizontal"); // A (-1) / D (+1)
        float moveZ = Input.GetAxis("Vertical");   // W (+1) / S (-1)

        // Local movement direction relative to player
        Vector3 move = transform.right * moveX + transform.forward * moveZ;

        // Move character
        controller.Move(move * moveSpeed * Time.deltaTime);

        // Apply gravity
        if (controller.isGrounded && velocity.y < 0)
        {
            velocity.y = -2f; // small downward force to stay grounded
        }

        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }
}
