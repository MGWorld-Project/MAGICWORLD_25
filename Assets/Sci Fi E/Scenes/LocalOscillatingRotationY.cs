using UnityEngine;

public class LocalOscillatingRotationY : MonoBehaviour
{
    public float rotationSpeed = 50f; // Speed of rotation
    public float minRotation = 0f; // Minimum local rotation (Y-axis)
    public float maxRotation = 30f; // Maximum local rotation (Y-axis)

    private float timeElapsed = 0f;

    void Update()
    {
        timeElapsed += Time.deltaTime * rotationSpeed;
        float angle = Mathf.Lerp(minRotation, maxRotation, Mathf.PingPong(timeElapsed, 1));
        transform.localRotation = Quaternion.Euler(0, angle, 0);
    }
}
