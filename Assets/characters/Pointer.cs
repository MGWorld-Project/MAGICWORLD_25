using UnityEngine;

public class Pointer : MonoBehaviour
{
    [Header("Pointer Settings")]
    [Tooltip("How far the object moves up and down (in meters)")]
    public float amplitude = 0.5f;
    [Tooltip("How fast the object oscillates (higher is faster)")]
    public float speed = 2f;
    [Tooltip("Vertical offset from the initial position (in meters)")]
    public float yOffset = 1f;

    private Vector3 initialPosition;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // Store the initial position of the GameObject
        initialPosition = transform.position;
    }

    // Update is called once per frame
    void Update()
    {
        // Calculate the new Y position using a sine wave
        float newY = initialPosition.y + yOffset + Mathf.Sin(Time.time * speed) * amplitude;

        // Update position, keeping X and Z unchanged
        transform.position = new Vector3(initialPosition.x, newY, initialPosition.z);
    }
}