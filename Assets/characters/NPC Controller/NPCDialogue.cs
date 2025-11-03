using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using System.Collections;
using System.Collections.Generic;
using TMPro;

[System.Serializable]
public class DialogueChoice
{
    public string choiceText;
    public Sprite buttonImage;
    [TextArea(2, 4)]
    public string[] nextDialogue;
    public UnityEvent onChoiceSelected;
}

[System.Serializable]
public class DialogueNode
{
    [TextArea(3, 6)]
    public string[] dialogueLines;
    public bool hasChoices;
    public DialogueChoice[] choices;
    public UnityEvent onDialogueComplete;
}

public class NPCDialogue : MonoBehaviour
{
    [Header("UI References")]
    public GameObject dialoguePanel;
    public TextMeshProUGUI dialogueText;
    public Button continueButton;
    public GameObject choiceButtonsParent;
    public GameObject choiceButtonPrefab;

    [Header("Dialogue Data")]
    public DialogueNode[] dialogueNodes;

    [Header("Settings")]
    public float typewriterSpeed = 0.05f;
    public bool canSkipTypewriter = true;

    // Private variables
    private int currentNodeIndex = 0;
    private int currentLineIndex = 0;
    private bool isTyping = false;
    private bool dialogueActive = false;
    private Coroutine typewriterCoroutine;
    private List<GameObject> choiceButtons = new List<GameObject>();
    private string username;

    // Events
    [Header("Events")]
    public UnityEvent onDialogueStart;
    public UnityEvent onDialogueEnd;

    // Username placeholder
    private const string USERNAME_PLACEHOLDER = "{username}";

    void Start()
    {
        username = PlayerPrefs.GetString("USERNAME", "Guest");
        InitializeDialogue();
    }

    void InitializeDialogue()
    {
        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);

        if (continueButton != null)
        {
            continueButton.onClick.AddListener(OnContinueButtonPressed);
            continueButton.gameObject.SetActive(false);
        }

        if (choiceButtonsParent != null)
            choiceButtonsParent.SetActive(false);
    }

    public void StartDialogue(int nodeIndex = 0)
    {
        if (dialogueNodes == null || dialogueNodes.Length == 0)
        {
            Debug.LogWarning("No dialogue nodes assigned to NPCDialogue!");
            return;
        }

        currentNodeIndex = Mathf.Clamp(nodeIndex, 0, dialogueNodes.Length - 1);
        currentLineIndex = 0;
        dialogueActive = true;

        if (dialoguePanel != null)
            dialoguePanel.SetActive(true);

        onDialogueStart.Invoke();

        DisplayCurrentLine();
    }

    public void EndDialogue()
    {
        dialogueActive = false;

        if (typewriterCoroutine != null)
        {
            StopCoroutine(typewriterCoroutine);
            typewriterCoroutine = null;
        }

        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);

        ClearChoiceButtons();
        onDialogueEnd.Invoke();
    }

    void DisplayCurrentLine()
    {
        if (!dialogueActive || currentNodeIndex >= dialogueNodes.Length)
        {
            EndDialogue();
            return;
        }

        DialogueNode currentNode = dialogueNodes[currentNodeIndex];

        if (currentLineIndex >= currentNode.dialogueLines.Length)
        {
            // Finished all lines in current node
            if (currentNode.hasChoices && currentNode.choices != null && currentNode.choices.Length > 0)
            {
                // Show choices if they exist
                ShowChoices(currentNode.choices);
            }
            else if (currentNodeIndex + 1 < dialogueNodes.Length)
            {
                // Move to next node if available
                currentNode.onDialogueComplete.Invoke();
                currentNodeIndex++;
                currentLineIndex = 0;
                if (continueButton != null)
                    continueButton.gameObject.SetActive(true); // Show Next button for next node
                DisplayCurrentLine();
            }
            else
            {
                // No more nodes, end dialogue
                currentNode.onDialogueComplete.Invoke();
                EndDialogue();
            }
            return;
        }

        string lineText = currentNode.dialogueLines[currentLineIndex].Replace(USERNAME_PLACEHOLDER, username);

        if (typewriterCoroutine != null)
            StopCoroutine(typewriterCoroutine);

        typewriterCoroutine = StartCoroutine(TypewriterEffect(lineText));
    }

    IEnumerator TypewriterEffect(string text)
    {
        isTyping = true;
        dialogueText.text = "";

        if (continueButton != null)
            continueButton.gameObject.SetActive(false);

        foreach (char c in text)
        {
            dialogueText.text += c;
            yield return new WaitForSeconds(typewriterSpeed);
        }

        isTyping = false;

        // Show continue button after typing is complete
        if (continueButton != null)
            continueButton.gameObject.SetActive(true);
    }

    void OnContinueButtonPressed()
    {
        if (isTyping && canSkipTypewriter)
        {
            // Skip typewriter effect
            if (typewriterCoroutine != null)
                StopCoroutine(typewriterCoroutine);

            DialogueNode currentNode = dialogueNodes[currentNodeIndex];
            string lineText = currentNode.dialogueLines[currentLineIndex].Replace(USERNAME_PLACEHOLDER, username);
            dialogueText.text = lineText;
            isTyping = false;

            if (continueButton != null)
                continueButton.gameObject.SetActive(true);
        }
        else if (!isTyping)
        {
            // Move to next line or node
            currentLineIndex++;
            DisplayCurrentLine();
        }
    }

    void ShowChoices(DialogueChoice[] choices)
    {
        if (continueButton != null)
            continueButton.gameObject.SetActive(false);

        if (choiceButtonsParent != null)
            choiceButtonsParent.SetActive(true);

        ClearChoiceButtons();

        for (int i = 0; i < choices.Length; i++)
        {
            GameObject choiceButton = Instantiate(choiceButtonPrefab, choiceButtonsParent.transform);
            choiceButtons.Add(choiceButton);

            Button buttonComponent = choiceButton.GetComponent<Button>();
            TextMeshProUGUI buttonText = choiceButton.GetComponentInChildren<TextMeshProUGUI>();
            Image buttonImage = choiceButton.GetComponent<Image>();

            if (buttonText != null)
                buttonText.text = choices[i].choiceText;

            if (buttonImage != null && choices[i].buttonImage != null)
                buttonImage.sprite = choices[i].buttonImage;

            // Capture the choice index for the lambda
            int choiceIndex = i;
            buttonComponent.onClick.AddListener(() => OnChoiceSelected(choiceIndex));
        }
    }

    void OnChoiceSelected(int choiceIndex)
    {
        DialogueNode currentNode = dialogueNodes[currentNodeIndex];

        if (choiceIndex < 0 || choiceIndex >= currentNode.choices.Length)
            return;

        DialogueChoice selectedChoice = currentNode.choices[choiceIndex];

        // Invoke choice event
        selectedChoice.onChoiceSelected.Invoke();

        ClearChoiceButtons();

        if (choiceButtonsParent != null)
            choiceButtonsParent.SetActive(false);

        // Handle next dialogue
        if (selectedChoice.nextDialogue != null && selectedChoice.nextDialogue.Length > 0)
        {
            // Create temporary dialogue node for the choice's next dialogue
            DialogueNode tempNode = new DialogueNode();
            tempNode.dialogueLines = selectedChoice.nextDialogue;
            tempNode.hasChoices = false;

            // Replace username in choice dialogue
            for (int i = 0; i < tempNode.dialogueLines.Length; i++)
            {
                tempNode.dialogueLines[i] = tempNode.dialogueLines[i].Replace(USERNAME_PLACEHOLDER, username);
            }

            // Display choice dialogue
            StartCoroutine(DisplayChoiceDialogue(tempNode.dialogueLines));
        }
        else if (currentNodeIndex + 1 < dialogueNodes.Length)
        {
            // Move to next node if available
            currentNode.onDialogueComplete.Invoke();
            currentNodeIndex++;
            currentLineIndex = 0;
            if (continueButton != null)
                continueButton.gameObject.SetActive(true);
            DisplayCurrentLine();
        }
        else
        {
            // No next dialogue or nodes, end dialogue
            currentNode.onDialogueComplete.Invoke();
            EndDialogue();
        }
    }

    IEnumerator DisplayChoiceDialogue(string[] dialogueLines)
    {
        for (int i = 0; i < dialogueLines.Length; i++)
        {
            if (typewriterCoroutine != null)
                StopCoroutine(typewriterCoroutine);

            typewriterCoroutine = StartCoroutine(TypewriterEffect(dialogueLines[i]));

            // Wait for typing to complete
            yield return new WaitUntil(() => !isTyping);

            // Wait for player input to continue
            bool waitingForInput = true;

            System.Action continueAction = () => { waitingForInput = false; };

            if (continueButton != null)
            {
                continueButton.onClick.RemoveAllListeners();
                continueButton.onClick.AddListener(() => continueAction());
            }

            yield return new WaitUntil(() => !waitingForInput);
        }

        // Restore original continue button functionality
        if (continueButton != null)
        {
            continueButton.onClick.RemoveAllListeners();
            continueButton.onClick.AddListener(OnContinueButtonPressed);
        }

        // Check if there are more nodes to continue to
        if (currentNodeIndex + 1 < dialogueNodes.Length)
        {
            currentNodeIndex++;
            currentLineIndex = 0;
            if (continueButton != null)
                continueButton.gameObject.SetActive(true);
            DisplayCurrentLine();
        }
        else
        {
            // No more nodes, end dialogue
            DialogueNode currentNode = dialogueNodes[currentNodeIndex];
            currentNode.onDialogueComplete.Invoke();
            EndDialogue();
        }
    }

    void ClearChoiceButtons()
    {
        foreach (GameObject button in choiceButtons)
        {
            if (button != null)
                DestroyImmediate(button);
        }
        choiceButtons.Clear();
    }

    void Update()
    {
        // Allow pressing Space or Enter to continue dialogue
        if (dialogueActive && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
        {
            if (choiceButtonsParent != null && choiceButtonsParent.activeSelf)
                return; // Don't allow keyboard input when choices are shown

            OnContinueButtonPressed();
        }
    }

    // Public methods for external control
    public void SetDialogueNode(int nodeIndex)
    {
        if (nodeIndex >= 0 && nodeIndex < dialogueNodes.Length)
        {
            currentNodeIndex = nodeIndex;
        }
    }

    public void AddDialogueNode(DialogueNode newNode)
    {
        List<DialogueNode> nodeList = new List<DialogueNode>(dialogueNodes);
        nodeList.Add(newNode);
        dialogueNodes = nodeList.ToArray();
    }

    public bool IsDialogueActive()
    {
        return dialogueActive;
    }

    public void SetTypewriterSpeed(float speed)
    {
        typewriterSpeed = Mathf.Max(0.01f, speed);
    }

    // Set username programmatically (e.g., from a settings menu)
    public void SetUsername(string newUsername)
    {
        username = string.IsNullOrEmpty(newUsername) ? "Guest" : newUsername;
        PlayerPrefs.SetString("USERNAME", username);
        PlayerPrefs.Save();
    }
}