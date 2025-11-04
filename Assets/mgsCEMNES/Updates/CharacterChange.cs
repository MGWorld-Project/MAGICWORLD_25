// ObjectVisibilityController.cs
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class ObjectVisibilityController : MonoBehaviour
{
	[Header("Object References")]
	public List<GameObject> targetObjects = new List<GameObject>();

	[Header("Save/Load Configuration")]
	public ObjectVisibilitySaveData saveData;

	private int currentIndex = 0;

	private void Start()
	{
        UnityEngine.SceneManagement.Scene currentScene = SceneManager.GetActiveScene();
        if (currentScene.name == "character select")
		{
			PlayerPrefs.SetInt("CharacterSelect", 1);
		}

		InitializeVisibility();
		LoadSavedState();

    }

	void InitializeVisibility()
	{
		if (saveData != null)
		{
			currentIndex = saveData.currentVisibleIndex;
			SetVisibility(currentIndex);
		}
		else
		{
			SetVisibility(0);
		}
	}

	public void CycleVisibility()
	{
		currentIndex = (currentIndex + 1) % targetObjects.Count;
		SetVisibility(currentIndex);
		SaveCurrentState();

    }

	void SetVisibility(int index)
	{
		for (int i = 0; i < targetObjects.Count; i++)
		{
			if (targetObjects[i] != null)
			{
				targetObjects[i].SetActive(i == index);
			}
		}
	}

    public void SaveCurrentState()
    {
        if (saveData != null)
        {
            saveData.currentVisibleIndex = currentIndex;
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(saveData);
            UnityEditor.AssetDatabase.SaveAssets();
            UnityEditor.AssetDatabase.Refresh(); // Ensure the asset database is updated
#endif
        }
    }


    public void LoadSavedState()
	{
		if (saveData != null)
		{
			currentIndex = saveData.currentVisibleIndex;
			SetVisibility(currentIndex);
		}
	}
}