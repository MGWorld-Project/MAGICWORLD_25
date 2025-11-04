using UnityEngine;

public class AIChangeTransform : MonoBehaviour
{
    public GameObject targetObject; // Assign the GameObject to modify
    public KeyCode activationKey = KeyCode.T;
    public Vector3 newPosition;
    public Vector3 newRotation;
    public Vector3 newScale = Vector3.one;

    private bool isChanged = false;
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private Vector3 originalScale;

    void Start()
    {
        if (targetObject == null)
        {
            Debug.LogError("Target Object is not assigned!");
            return;
        }

       // originalPosition = targetObject.transform.position;
        originalRotation = targetObject.transform.rotation;
        originalScale = targetObject.transform.localScale;
    }

    void Update()
    {

    }

   public void ToggleTransform()
    {
        if (isChanged)
        {
           // targetObject.transform.position = originalPosition;
            targetObject.transform.rotation = originalRotation;
            targetObject.transform.localScale = originalScale;
        }
        else
        {
            //targetObject.transform.position = newPosition;
            targetObject.transform.rotation = Quaternion.Euler(newRotation);
            targetObject.transform.localScale = newScale;
        }

        isChanged = !isChanged;
    }
}
