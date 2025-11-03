using UnityEngine;

public class MoveTransform : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveDistance = 5f; // Distance to move forward
    [SerializeField] private float moveSpeed = 2f;   // Speed of the movement
    [SerializeField] private float moveDuration = 2f; // Duration for the movement (alternative method)

    private Vector3 originalPosition; // Store the initial position
    private bool isMovingForward = false;
    private bool isMovingBack = false;

    private void Start()
    {
        // Record the original position when the script starts
        originalPosition = transform.position;
    }

    // Method to move the Transform forward
    public void MoveForward()
    {
        if (!isMovingForward && !isMovingBack)
        {
            isMovingForward = true;
            Vector3 targetPosition = originalPosition + transform.forward * moveDistance;
            StartCoroutine(MoveToPosition(targetPosition));
        }
    }

    // Method to move the Transform back to the original position
    public void MoveBackToOriginal()
    {
        if (!isMovingBack && !isMovingForward)
        {
            isMovingBack = true;
            StartCoroutine(MoveToPosition(originalPosition));
        }
    }

    private System.Collections.IEnumerator MoveToPosition(Vector3 targetPosition)
    {
        float elapsedTime = 0f;
        Vector3 startPosition = transform.position;

        while (elapsedTime < moveDuration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / moveDuration;
            transform.position = Vector3.Lerp(startPosition, targetPosition, t);
            yield return null;
        }

        // Ensure the final position is exact
        transform.position = targetPosition;

        // Reset movement flags
        if (targetPosition == originalPosition)
        {
            isMovingBack = false;
        }
        else
        {
            isMovingForward = false;
        }
    }

    // Alternative method using MoveTowards with speed (uncomment to use)
    /*
    private System.Collections.IEnumerator MoveToPositionWithSpeed(Vector3 targetPosition)
    {
        while (Vector3.Distance(transform.position, targetPosition) > 0.01f)
        {
            transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);
            yield return null;
        }

        // Ensure the final position is exact
        transform.position = targetPosition;

        // Reset movement flags
        if (targetPosition == originalPosition)
        {
            isMovingBack = false;
        }
        else
        {
            isMovingForward = false;
        }
    }
    */
}