using UnityEngine;

public class Ppaint : MonoBehaviour
{
    public GameObject[] objectsToActivate; // Assign 3 objects in the Inspector
    private int currentIndex = 0;
    private float nextActivationTime = 0f;
    public float interval = 5f; // Time between activations

    private void Update()
    {
        if (objectsToActivate.Length == 0) return; // Prevent errors if no objects are assigned

        if (Time.time >= nextActivationTime)
        {
            ActivateNextObject();
            nextActivationTime = Time.time + interval; // Set next activation time
        }
    }

    private void ActivateNextObject()
    {
        if (currentIndex < objectsToActivate.Length)
        {
            objectsToActivate[currentIndex].SetActive(true);
            Debug.Log($"{objectsToActivate[currentIndex].name} activated!");

            currentIndex++; // Move to the next object
        }
    }
}
