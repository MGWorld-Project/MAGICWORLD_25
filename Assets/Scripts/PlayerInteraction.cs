
using UnityEngine;

public class PlayerInteraction : MonoBehaviour
{
    [SerializeField] private float interactionRange = 3f;
    [SerializeField] private LayerMask npcLayer;
    [SerializeField] private AIRequestManager aiManager;

    private NPCAI currentPotentialNPC;

    void Update()
    {
        if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, interactionRange, npcLayer))
        {
            currentPotentialNPC = hit.collider.GetComponent<NPCAI>();
        }
        else
        {
            currentPotentialNPC = null;
        }

        if (Input.GetKeyDown(KeyCode.E) && currentPotentialNPC != null)
        {
           // aiManager.StartInteraction(currentPotentialNPC);
        }
    }
}