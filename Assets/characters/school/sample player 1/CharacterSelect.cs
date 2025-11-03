using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class CharacterSelect : MonoBehaviour
{
    [Header("Character Selection")]
    [SerializeField] private List<GameObject> characterModels = new List<GameObject>();
    [SerializeField] private int currentSelectedIndex = 0;

    [Header("Character Locking")]
    [SerializeField] private List<bool> characterLocked = new List<bool>();
    [SerializeField] private TextMeshProUGUI lockStatusText;
    [SerializeField] private string lockedMessage = "Character Locked - Default Selected";
    [SerializeField] private float messageDisplayDuration = 2f;

    [Header("UI Controls")]
    [SerializeField] private Button nextButton;
    [SerializeField] private Button previousButton;

    [Header("Transition Settings")]
    [SerializeField] private float transitionDuration = 0.5f;
    [SerializeField] private AnimationCurve transitionCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    [SerializeField] private Vector3 hiddenPosition = new Vector3(0, -2, 0);
    [SerializeField] private Vector3 visiblePosition = Vector3.zero;

    private bool isTransitioning = false;
    private List<Vector3> originalPositions = new List<Vector3>();
    private Coroutine messageCoroutine;

    void Start()
    {
        InitializeCharacterSelection();
        SetupButtons();
        StoreOriginalPositions();
        ShowInitialCharacter();
    }

    void InitializeCharacterSelection()
    {
        if (characterModels.Count == 0)
        {
            Debug.LogError("No character models assigned to CharacterSelect!");
            return;
        }

        // Ensure locked list matches character count
        while (characterLocked.Count < characterModels.Count)
        {
            characterLocked.Add(false);
        }

        // Remove excess entries
        if (characterLocked.Count > characterModels.Count)
        {
            characterLocked.RemoveRange(characterModels.Count, characterLocked.Count - characterModels.Count);
        }

        // Clamp the current index to valid range
        currentSelectedIndex = Mathf.Clamp(currentSelectedIndex, 0, characterModels.Count - 1);

        // Hide lock message text initially
        if (lockStatusText != null)
        {
            lockStatusText.gameObject.SetActive(false);
        }
    }

    void StoreOriginalPositions()
    {
        originalPositions.Clear();
        foreach (GameObject character in characterModels)
        {
            if (character != null)
            {
                originalPositions.Add(character.transform.localPosition);
            }
        }
    }

    void SetupButtons()
    {
        if (nextButton != null)
        {
            nextButton.onClick.AddListener(SelectNextCharacter);
        }

        if (previousButton != null)
        {
            previousButton.onClick.AddListener(SelectPreviousCharacter);
        }
    }

    void ShowInitialCharacter()
    {
        for (int i = 0; i < characterModels.Count; i++)
        {
            if (characterModels[i] != null)
            {
                if (i == currentSelectedIndex)
                {
                    characterModels[i].SetActive(true);
                    characterModels[i].transform.localPosition = originalPositions[i] + visiblePosition;
                }
                else
                {
                    characterModels[i].SetActive(false);
                    characterModels[i].transform.localPosition = originalPositions[i] + hiddenPosition;
                }
            }
        }

        NotifyReceiver();

        // Show lock message if the initial character is locked
        if (IsCharacterLocked(currentSelectedIndex))
        {
            ShowLockMessage();
        }
    }

    public void SelectNextCharacter()
    {
        if (isTransitioning || characterModels.Count <= 1) return;

        int nextIndex = (currentSelectedIndex + 1) % characterModels.Count;
        StartCoroutine(TransitionToCharacter(nextIndex, true));
    }

    public void SelectPreviousCharacter()
    {
        if (isTransitioning || characterModels.Count <= 1) return;

        int previousIndex = (currentSelectedIndex - 1 + characterModels.Count) % characterModels.Count;
        StartCoroutine(TransitionToCharacter(previousIndex, false));
    }

    public void SelectCharacterByIndex(int index)
    {
        if (isTransitioning || index < 0 || index >= characterModels.Count || index == currentSelectedIndex) return;

        bool slideNext = index > currentSelectedIndex || (currentSelectedIndex == characterModels.Count - 1 && index == 0);
        StartCoroutine(TransitionToCharacter(index, slideNext));
    }

    // Helper method to find next unlocked character
    int GetNextUnlockedCharacter(int fromIndex)
    {
        int originalIndex = fromIndex;
        int checkIndex = (fromIndex + 1) % characterModels.Count;

        // Loop through all characters to find next unlocked one
        while (checkIndex != originalIndex)
        {
            if (!IsCharacterLocked(checkIndex))
            {
                return checkIndex;
            }
            checkIndex = (checkIndex + 1) % characterModels.Count;
        }

        // If we've looped back to original, no unlocked character found
        return fromIndex;
    }

    // Helper method to find previous unlocked character
    int GetPreviousUnlockedCharacter(int fromIndex)
    {
        int originalIndex = fromIndex;
        int checkIndex = (fromIndex - 1 + characterModels.Count) % characterModels.Count;

        // Loop through all characters to find previous unlocked one
        while (checkIndex != originalIndex)
        {
            if (!IsCharacterLocked(checkIndex))
            {
                return checkIndex;
            }
            checkIndex = (checkIndex - 1 + characterModels.Count) % characterModels.Count;
        }

        // If we've looped back to original, no unlocked character found
        return fromIndex;
    }

    IEnumerator TransitionToCharacter(int targetIndex, bool slideNext)
    {
        if (characterModels[currentSelectedIndex] == null || characterModels[targetIndex] == null) yield break;

        isTransitioning = true;

        // Disable buttons during transition
        SetButtonsInteractable(false);

        GameObject currentCharacter = characterModels[currentSelectedIndex];
        GameObject targetCharacter = characterModels[targetIndex];

        // Prepare target character
        targetCharacter.SetActive(true);
        Vector3 targetStartPos = originalPositions[targetIndex] + (slideNext ? new Vector3(2, 0, 0) : new Vector3(-2, 0, 0));
        targetCharacter.transform.localPosition = targetStartPos;

        // Animate transition
        float elapsed = 0f;
        Vector3 currentStartPos = currentCharacter.transform.localPosition;
        Vector3 currentEndPos = originalPositions[currentSelectedIndex] + (slideNext ? new Vector3(-2, 0, 0) : new Vector3(2, 0, 0));
        Vector3 targetEndPos = originalPositions[targetIndex] + visiblePosition;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / transitionDuration;
            float curveValue = transitionCurve.Evaluate(progress);

            // Move current character out
            currentCharacter.transform.localPosition = Vector3.Lerp(currentStartPos, currentEndPos, curveValue);

            // Move target character in
            targetCharacter.transform.localPosition = Vector3.Lerp(targetStartPos, targetEndPos, curveValue);

            yield return null;
        }

        // Finalize positions
        currentCharacter.transform.localPosition = originalPositions[currentSelectedIndex] + hiddenPosition;
        currentCharacter.SetActive(false);

        targetCharacter.transform.localPosition = targetEndPos;

        // Update current index
        currentSelectedIndex = targetIndex;

        // Show lock message if the character is locked
        if (IsCharacterLocked(currentSelectedIndex))
        {
            ShowLockMessage();
        }

        // Notify receiver
        NotifyReceiver();

        // Re-enable buttons
        SetButtonsInteractable(true);
        isTransitioning = false;
    }

    void SetButtonsInteractable(bool interactable)
    {
        if (nextButton != null) nextButton.interactable = interactable;
        if (previousButton != null) previousButton.interactable = interactable;
    }

    void NotifyReceiver()
    {
        // Determine what index to pass to singleton
        // If current character is locked, pass 0 (default), otherwise pass actual index
        int indexToPass = IsCharacterLocked(currentSelectedIndex) ? 0 : currentSelectedIndex;

        // Store the index in the singleton
        CharacterSelectIndex.Instance.SetSelectedIndex(indexToPass);

        Debug.Log($"Current visual index: {currentSelectedIndex}, Index passed to singleton: {indexToPass}");
    }

    // Public getters
    public int GetCurrentSelectedIndex() => currentSelectedIndex;
    public GameObject GetCurrentSelectedCharacter() =>
        (currentSelectedIndex >= 0 && currentSelectedIndex < characterModels.Count)
        ? characterModels[currentSelectedIndex] : null;

    public int GetCharacterCount() => characterModels.Count;

    // Character locking methods
    public bool IsCharacterLocked(int index)
    {
        if (index < 0 || index >= characterLocked.Count) return false;
        return characterLocked[index];
    }

    public void SetCharacterLocked(int index, bool locked)
    {
        if (index < 0 || index >= characterLocked.Count) return;
        characterLocked[index] = locked;

        // If we just locked/unlocked the currently selected character, update the message and singleton
        if (currentSelectedIndex == index)
        {
            if (locked)
            {
                ShowLockMessage();
            }
            NotifyReceiver(); // Update singleton with new status
        }
    }

    public void UnlockAllCharacters()
    {
        for (int i = 0; i < characterLocked.Count; i++)
        {
            characterLocked[i] = false;
        }
    }

    void SelectCharacterSafely(int index)
    {
        if (index == currentSelectedIndex) return;

        if (IsCharacterLocked(index))
        {
            Debug.LogWarning($"Attempted to select locked character {index}. Selecting index 0 instead.");
            index = 0;
        }

        bool slideDirection = index > currentSelectedIndex || (currentSelectedIndex == characterModels.Count - 1 && index == 0);
        StartCoroutine(TransitionToCharacter(index, slideDirection));
    }

    void ShowLockMessage()
    {
        if (lockStatusText == null)
        {
            Debug.LogWarning("Lock status text is not assigned! Cannot show lock message.");
            return;
        }

        // Stop any existing message coroutine
        if (messageCoroutine != null)
        {
            StopCoroutine(messageCoroutine);
        }

        messageCoroutine = StartCoroutine(DisplayLockMessage());
    }

    IEnumerator DisplayLockMessage()
    {
        // Force show the message immediately
        lockStatusText.text = lockedMessage;
        lockStatusText.gameObject.SetActive(true);

        Debug.Log($"Showing lock message: {lockedMessage}"); // Debug to confirm it's being called

        yield return new WaitForSeconds(messageDisplayDuration);

        lockStatusText.gameObject.SetActive(false);
        messageCoroutine = null;
    }

    // Editor helpers
    void OnValidate()
    {
        if (characterModels.Count > 0)
        {
            currentSelectedIndex = Mathf.Clamp(currentSelectedIndex, 0, characterModels.Count - 1);

            // Ensure locked list matches character count
            while (characterLocked.Count < characterModels.Count)
            {
                characterLocked.Add(false);
            }

            // Remove excess entries
            if (characterLocked.Count > characterModels.Count)
            {
                characterLocked.RemoveRange(characterModels.Count, characterLocked.Count - characterModels.Count);
            }
        }
    }

#if UNITY_EDITOR
    void OnDrawGizmosSelected()
    {
        if (characterModels.Count > 0 && currentSelectedIndex < characterModels.Count)
        {
            Gizmos.color = Color.green;
            if (characterModels[currentSelectedIndex] != null)
            {
                Gizmos.DrawWireSphere(characterModels[currentSelectedIndex].transform.position, 0.5f);
            }

            // Draw red spheres for locked characters
            for (int i = 0; i < characterModels.Count; i++)
            {
                if (characterModels[i] != null && IsCharacterLocked(i))
                {
                    Gizmos.color = Color.red;
                    Gizmos.DrawWireCube(characterModels[i].transform.position, Vector3.one * 0.3f);
                }
            }
        }
    }
#endif
}