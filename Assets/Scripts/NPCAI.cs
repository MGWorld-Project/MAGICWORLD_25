// NPCAI.cs
using UnityEngine;

public class NPCAI : MonoBehaviour
{
    public string apiURL; // Set this in the inspector for each NPC
    [TextArea] public string contextPrompt; // Optional: Add NPC-specific context
}