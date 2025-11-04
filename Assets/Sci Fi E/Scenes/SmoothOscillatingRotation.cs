using UnityEngine;

public class LocalOscillatingRotation : MonoBehaviour
{
    public float rotationSpeed = 50f; // Speed of rotation
    public float minRotation = -45f; // Minimum local rotation
    public float maxRotation = 45f;  // Maximum local rotation

    private float timeElapsed = 0f;

    void Update()
    {
        timeElapsed += Time.deltaTime * rotationSpeed;
        float angle = Mathf.Lerp(minRotation, maxRotation, Mathf.PingPong(timeElapsed, 1));
        transform.localRotation = Quaternion.Euler(0, 0, angle);
    }
}
