using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class GinnesGlider : MonoBehaviour
{
    [SerializeField] GameObject Platform;
    [SerializeField] GameObject PointA;
    [SerializeField] GameObject PointB;
    [Space]
    [SerializeField] float speed = 10f;
    [SerializeField] float delay = 1.0f;
    [Header("Attaching Player")]
    [SerializeField] string playerTag = "Player";
    [SerializeField] Transform playerTransform;

    private Vector3 targetPosition;


    // Start is called before the first frame update
    void Start()
    {
        Platform.transform.position = PointA.transform.position;
        targetPosition = PointB.transform.position;
        StartCoroutine(MovePlatform());
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.tag.Equals(playerTag))
        {
            other.gameObject.transform.parent = Platform.transform;
            other.gameObject.transform.position = playerTransform.position;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject.tag.Equals(playerTag))
        {
            other.gameObject.transform.parent = null;
        }
    }


    IEnumerator MovePlatform()
    {
        while (true)
        {
            while ((targetPosition - Platform.transform.position).sqrMagnitude > 0.01f)
            {
                Platform.transform.position = Vector3.MoveTowards(Platform.transform.position, targetPosition, speed * Time.deltaTime);
                yield return null;
            }

            targetPosition = targetPosition == PointA.transform.position ? PointB.transform.position : PointA.transform.position;

            yield return new WaitForSeconds(delay);
        }

        
    }
}
