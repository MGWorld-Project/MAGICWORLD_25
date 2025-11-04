using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class CopyText : MonoBehaviour
{
	public TMP_InputField inputField; // Assign in Inspector
	public Button copyButton; // Assign in Inspector

	private void Start()
	{
		// Add listener to copy button
		copyButton.onClick.AddListener(CopyTextToClipboard);
	}


	public void CopyTextToClipboard()
	{
		// Get text from input field
		string textToCopy = inputField.text;

		// Copy text to clipboard
		GUIUtility.systemCopyBuffer = textToCopy;

		// Optional: Debug message to confirm copy
		Debug.Log("Copied text to clipboard: " + textToCopy);
	}


}

