using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class CharacterSelectReceiver : MonoBehaviour
{
    [Header("Avatar Configuration")]
    [SerializeField] private Animator targetAnimator;
    [SerializeField] private List<Avatar> characterAvatars = new List<Avatar>();

    [Header("GameObjects to Control")]
    [SerializeField] private List<GameObject> characterGameObjects = new List<GameObject>();

    [Header("Settings")]
    [SerializeField] private bool autoFindAnimator = true;
    [SerializeField] private bool debugMode = false;


    void Awake()
    {
        //InitializeReceiver();

        // Also listen for changes if needed - you could implement an event system here
        // RefreshFromSingleton();
        targetAnimator.avatar = characterAvatars[CharacterSelectIndex.Instance.GetSelectedIndex()];
       // SetCharacterAvatar(1);
        SetActiveGameObject(CharacterSelectIndex.Instance.GetSelectedIndex());
       
    }


    void SetCharacterAvatar(int characterIndex)
    {
        if (targetAnimator == null)
        {
            Debug.LogError("No target animator assigned!");
            return;
        }

        if (characterIndex < characterAvatars.Count && characterAvatars[characterIndex] != null)
        {
            targetAnimator.avatar = characterAvatars[characterIndex];

            if (debugMode)
            {
                Debug.Log($"Avatar set to: {characterAvatars[characterIndex].name}");
            }
        }
        else
        {
            Debug.LogWarning($"No avatar found at index {characterIndex} or avatar is null");
        }
    }

    void SetActiveGameObject(int characterIndex)
    {
        
        // Activate the selected gameobject
        if (characterIndex < characterGameObjects.Count && characterGameObjects[characterIndex] != null)
        {
            characterGameObjects[characterIndex].SetActive(true);

            if (debugMode)
            {
                Debug.Log($"Activated gameobject: {characterGameObjects[characterIndex].name}");
            }
        }
        else
        {
            Debug.LogWarning($"No gameobject found at index {characterIndex} or gameobject is null");
        }
    }

    // Public methods for external control
    public void SetTargetAnimator(Animator animator)
    {
        targetAnimator = animator;
    }

}