using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;
using UnityEngine.UI;

public class SceneLoader : MonoBehaviour
{
	[Tooltip("Enter the name of the scene to load")]
	public string sceneName;

	public Button ProceedBTN;

	[Tooltip("Delay (in seconds) before loading the scene")]
	public float delay = 1.6f;
    private void Start()
    {
        ProceedBTN.GetComponent<Button>().enabled = true;
    }
    public void StartSceneLoad()
	{
		if (string.IsNullOrEmpty(sceneName))
		{
			Debug.LogError("Scene name is not set. Please assign a valid scene name in the Inspector.");
			return;
		}

		if (!Application.CanStreamedLevelBeLoaded(sceneName))
		{
			Debug.LogError($"Scene '{sceneName}' cannot be loaded. Ensure it is added to the build settings.");
			return;
		}
		ProceedBTN.GetComponent<Button>().enabled = false;
		StartCoroutine(LoadSceneWithDelay());
	}

	private IEnumerator LoadSceneWithDelay()
	{
		yield return new WaitForSeconds(delay);

		// Trigger garbage collection and unload unused assets
		System.GC.Collect();
		Resources.UnloadUnusedAssets();

		// Load scene asynchronously
		AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
		asyncLoad.allowSceneActivation = true;

		// Optional: Add a loading screen or progress indicator here

		while (!asyncLoad.isDone)
		{
			yield return null; // Wait until the scene is fully loaded
		}
	}
}
