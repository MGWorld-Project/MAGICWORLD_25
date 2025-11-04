using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;


public class ScenePrefabLoader : MonoBehaviour
{
    [Header("Bundle and Prefab Settings")]
    [SerializeField] private string bundleName = "characterbundle";        // Name of the cached bundle
    [SerializeField] private string prefabName = "PlayerCharacter";        // Name of prefab to load
    [SerializeField] private bool loadMultiplePrefabs = false;
    [SerializeField] private List<string> prefabsToLoad = new List<string>(); // Multiple prefabs

    [Header("UI Elements (Optional)")]
    [SerializeField] private Slider progressSlider;
    [SerializeField] private TextMeshProUGUI progressText;
    [SerializeField] private TextMeshProUGUI currentTaskText;
    [SerializeField] private GameObject loadingPanel;

    [Header("Spawn Settings")]
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private float spacingBetweenPrefabs = 3f;

    [Header("Debug Settings")]
    [SerializeField] private bool showDebugInfo = false;
    [SerializeField] private bool listAllAvailablePrefabs = false;

    [Header("Fallback Settings")]
    [SerializeField] private bool continueWithoutPrefab = true;
    [SerializeField] private float minimumLoadingTime = 0.2f;

    [Header("Performance Settings")]
    [SerializeField] private bool skipDependencyLoading = true;
    [SerializeField] private bool fastLoad = true;

    // Runtime variables
    private AssetBundle targetBundle;
    private List<GameObject> instantiatedObjects = new List<GameObject>();
    private bool loadingSuccessful = false;

    private void Start()
    {
        StartCoroutine(LoadPrefabFromCache());
    }

    private IEnumerator LoadPrefabFromCache()
    {
        float startTime = Time.time;

        if (loadingPanel != null)
            loadingPanel.SetActive(true);

        // Quick bundle verification (optimized)
        if (!QuickVerifyBundleCache())
        {
            Debug.LogError($"[ScenePrefabLoader] Cannot proceed - bundle '{bundleName}' not available");
            yield return StartCoroutine(HandleLoadingFailure());
            yield break;
        }

        if (progressSlider != null) progressSlider.value = 0.2f;
        if (progressText != null) progressText.text = "Bundle ready";

        // Load prefab(s) from bundle (optimized)
        if (loadMultiplePrefabs && prefabsToLoad.Count > 0)
        {
            yield return StartCoroutine(LoadMultiplePrefabsFromBundle());
        }
        else
        {
            yield return StartCoroutine(LoadSinglePrefabFromBundle());
        }

        // Finalize loading
        yield return StartCoroutine(FinalizeLoading(startTime));
    }

    private bool QuickVerifyBundleCache()
    {
        if (progressText != null)
            progressText.text = "Accessing cached bundle...";
        if (progressSlider != null)
            progressSlider.value = 0.1f;

        Debug.Log($"[ScenePrefabLoader] Accessing cached bundle: '{bundleName}'");

        // Quick cache verification - no expensive operations
        if (DownloadAssetBundles.BundleCache == null)
        {
            Debug.LogError("[ScenePrefabLoader] Bundle cache not initialized!");
            return false;
        }

        if (!DownloadAssetBundles.IsBundleCached(bundleName))
        {
            Debug.LogError($"[ScenePrefabLoader] Bundle '{bundleName}' not found in cache!");

            // Only show available bundles if debug is enabled AND we're in editor
            if (showDebugInfo && Application.isEditor)
            {
                string[] cachedNames = DownloadAssetBundles.GetCachedBundleNames();
                Debug.LogError($"[ScenePrefabLoader] Available cached bundles: {string.Join(", ", cachedNames)}");
            }
            return false;
        }

        // Get bundle reference - this should be instant since it's cached
        targetBundle = DownloadAssetBundles.GetCachedBundle(bundleName);

        if (targetBundle == null)
        {
            Debug.LogError($"[ScenePrefabLoader] Bundle '{bundleName}' reference is null!");
            return false;
        }

        // Skip expensive asset enumeration unless specifically needed for debug
        if (showDebugInfo && listAllAvailablePrefabs && Application.isEditor)
        {
            try
            {
                string[] assetNames = targetBundle.GetAllAssetNames();
                Debug.Log($"[ScenePrefabLoader] Bundle '{bundleName}' contains {assetNames.Length} assets");
                foreach (string assetName in assetNames)
                {
                    Debug.Log($"  - {assetName}");
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[ScenePrefabLoader] Could not enumerate assets: {ex.Message}");
            }
        }
        else
        {
            Debug.Log($"[ScenePrefabLoader] ✓ Bundle '{bundleName}' accessed successfully");
        }

        return true;
    }

    private IEnumerator LoadSinglePrefabFromBundle()
    {
        if (progressText != null)
            progressText.text = $"Loading: {prefabName}";
        if (progressSlider != null)
            progressSlider.value = 0.4f;

        Debug.Log($"[ScenePrefabLoader] Loading prefab: '{prefabName}'");

        // Try both with and without extension/path
        GameObject prefab = TryLoadPrefab(prefabName);

        if (prefab == null)
        {
            Debug.LogError($"[ScenePrefabLoader] ✗ Prefab '{prefabName}' not found in bundle '{bundleName}'");

            // Only show available assets in debug mode and in editor
            if (showDebugInfo && Application.isEditor)
            {
                string[] availableAssets = targetBundle.GetAllAssetNames();
                Debug.LogError($"[ScenePrefabLoader] Available assets: {string.Join(", ", availableAssets)}");
            }
            yield break;
        }

        // Instantiate immediately
        Vector3 spawnPos = spawnPoint != null ? spawnPoint.position : Vector3.zero;
        Quaternion spawnRot = spawnPoint != null ? spawnPoint.rotation : Quaternion.identity;

        GameObject instantiated = Instantiate(prefab, spawnPos, spawnRot);
        instantiatedObjects.Add(instantiated);

        Debug.Log($"[ScenePrefabLoader] ✓ Successfully instantiated: {prefab.name}");

        if (progressSlider != null)
            progressSlider.value = 0.7f;

        // Optional dependency loading (can be skipped for performance)
        if (!skipDependencyLoading)
        {
            yield return StartCoroutine(LoadDependencies(instantiated));
        }

        if (progressText != null)
            progressText.text = "Prefab ready!";
        if (progressSlider != null)
            progressSlider.value = 0.9f;

        loadingSuccessful = true;

        // Skip unnecessary delay in fast load mode
        if (!fastLoad)
        {
            yield return null;
        }
    }

    private IEnumerator LoadMultiplePrefabsFromBundle()
    {
        if (progressText != null)
            progressText.text = "Loading prefabs...";

        Debug.Log($"[ScenePrefabLoader] Loading {prefabsToLoad.Count} prefabs from bundle '{bundleName}'");

        int loadedCount = 0;
        Vector3 baseSpawnPos = spawnPoint != null ? spawnPoint.position : Vector3.zero;
        Quaternion spawnRot = spawnPoint != null ? spawnPoint.rotation : Quaternion.identity;

        for (int i = 0; i < prefabsToLoad.Count; i++)
        {
            string currentPrefabName = prefabsToLoad[i];

            if (progressText != null)
                progressText.text = $"Loading: {currentPrefabName}";

            // Try loading prefab with flexible naming
            GameObject prefab = TryLoadPrefab(currentPrefabName);

            if (prefab != null)
            {
                // Calculate spawn position
                Vector3 spawnPos = baseSpawnPos + (Vector3.right * i * spacingBetweenPrefabs);

                // Instantiate immediately
                GameObject instantiated = Instantiate(prefab, spawnPos, spawnRot);
                instantiatedObjects.Add(instantiated);

                Debug.Log($"[ScenePrefabLoader] ✓ Loaded prefab {i + 1}/{prefabsToLoad.Count}: {currentPrefabName}");

                // Optional dependency loading
                if (!skipDependencyLoading)
                {
                    yield return StartCoroutine(LoadDependencies(instantiated));
                }

                loadedCount++;
            }
            else
            {
                Debug.LogWarning($"[ScenePrefabLoader] ✗ Prefab '{currentPrefabName}' not found in bundle");
            }

            // Update progress
            float progress = 0.4f + ((float)(i + 1) / prefabsToLoad.Count) * 0.5f;
            if (progressSlider != null)
                progressSlider.value = progress;

            // Skip unnecessary yield in fast mode
            if (!fastLoad)
            {
                yield return null;
            }
        }

        Debug.Log($"[ScenePrefabLoader] Multiple prefab loading complete. Loaded: {loadedCount}/{prefabsToLoad.Count}");

        if (loadedCount > 0)
            loadingSuccessful = true;

        if (progressText != null)
            progressText.text = $"Loaded {loadedCount} prefabs";
        if (progressSlider != null)
            progressSlider.value = 0.9f;
    }

    /// <summary>
    /// Try loading prefab with flexible naming (with/without path, with/without extension)
    /// </summary>
    private GameObject TryLoadPrefab(string name)
    {
        if (targetBundle == null)
            return null;

        // Try loading as-is first
        GameObject prefab = targetBundle.LoadAsset<GameObject>(name);
        if (prefab != null)
            return prefab;

        // Try adding .prefab extension
        prefab = targetBundle.LoadAsset<GameObject>(name + ".prefab");
        if (prefab != null)
            return prefab;

        // Try searching in all assets (case-insensitive)
        string[] allAssets = targetBundle.GetAllAssetNames();
        string nameLower = name.ToLower();

        foreach (string assetPath in allAssets)
        {
            // Check if asset name contains our prefab name
            if (assetPath.ToLower().Contains(nameLower))
            {
                prefab = targetBundle.LoadAsset<GameObject>(assetPath);
                if (prefab != null)
                {
                    Debug.Log($"[ScenePrefabLoader] Found prefab at path: {assetPath}");
                    return prefab;
                }
            }
        }

        return null;
    }

    private IEnumerator LoadDependencies(GameObject instantiatedObject)
    {
        // Simplified dependency loading - only if really needed
        // This is often unnecessary if textures and materials are properly included in the bundle

        Renderer[] renderers = instantiatedObject.GetComponentsInChildren<Renderer>(true);
        int processedRenderers = 0;

        foreach (Renderer renderer in renderers)
        {
            if (renderer?.material?.mainTexture != null)
            {
                // Just access the texture - don't force load
                var texture = renderer.material.mainTexture;
            }

            processedRenderers++;

            // Only yield every few renderers to avoid excessive frame delays
            if (processedRenderers % 5 == 0)
            {
                yield return null;
            }
        }

        // UI images (if any)
        UnityEngine.UI.Image[] uiImages = instantiatedObject.GetComponentsInChildren<UnityEngine.UI.Image>(true);
        foreach (UnityEngine.UI.Image image in uiImages)
        {
            if (image?.sprite?.texture != null)
            {
                var texture = image.sprite.texture;
            }
        }
    }

    private IEnumerator HandleLoadingFailure()
    {
        Debug.LogWarning("[ScenePrefabLoader] Handling loading failure...");

        if (progressText != null)
            progressText.text = "Loading failed";
        if (progressSlider != null)
            progressSlider.value = 0f;

        if (continueWithoutPrefab)
        {
            Debug.Log("[ScenePrefabLoader] Continuing without prefab");
            if (progressText != null)
                progressText.text = "Continuing...";

            yield return new WaitForSeconds(fastLoad ? 0.5f : 1f);
            yield return StartCoroutine(FinalizeLoading(Time.time));
        }
        else
        {
            if (currentTaskText != null)
                currentTaskText.text = "Cannot proceed without required prefab";
            yield return new WaitForSeconds(float.MaxValue);
        }
    }

    private IEnumerator FinalizeLoading(float startTime)
    {
        if (progressText != null)
            progressText.text = "Complete!";
        if (progressSlider != null)
            progressSlider.value = 1.0f;

        float elapsedTime = Time.time - startTime;
        if (elapsedTime < minimumLoadingTime)
        {
            yield return new WaitForSeconds(minimumLoadingTime - elapsedTime);
        }

        if (loadingPanel != null)
            loadingPanel.SetActive(false);

        Debug.Log($"[ScenePrefabLoader] Loading completed! Success: {loadingSuccessful}, Objects: {instantiatedObjects.Count}, Time: {elapsedTime:F2}s");
    }

    #region Public Utility Methods

    /// <summary>
    /// Load a prefab by name at runtime
    /// </summary>
    public GameObject LoadPrefabByName(string name)
    {
        if (targetBundle == null)
        {
            Debug.LogError("[ScenePrefabLoader] No bundle available for loading");
            return null;
        }

        GameObject prefab = TryLoadPrefab(name);

        if (prefab != null)
        {
            Vector3 spawnPos = spawnPoint != null ? spawnPoint.position : Vector3.zero;
            Quaternion spawnRot = spawnPoint != null ? spawnPoint.rotation : Quaternion.identity;

            GameObject instantiated = Instantiate(prefab, spawnPos, spawnRot);
            instantiatedObjects.Add(instantiated);

            Debug.Log($"[ScenePrefabLoader] Runtime loaded: {name}");
            return instantiated;
        }
        else
        {
            Debug.LogError($"[ScenePrefabLoader] Prefab '{name}' not found");
            return null;
        }
    }

    /// <summary>
    /// Get all available prefab names from the bundle
    /// </summary>
    public string[] GetAvailablePrefabNames()
    {
        if (targetBundle != null)
        {
            return targetBundle.GetAllAssetNames();
        }
        return new string[0];
    }

    /// <summary>
    /// Unload all instantiated objects
    /// </summary>
    public void UnloadAllInstantiatedObjects()
    {
        foreach (GameObject obj in instantiatedObjects)
        {
            if (obj != null)
                Destroy(obj);
        }
        instantiatedObjects.Clear();
        Debug.Log("[ScenePrefabLoader] All instantiated objects unloaded");
    }

    /// <summary>
    /// Get count of instantiated objects
    /// </summary>
    public int GetInstantiatedObjectCount()
    {
        return instantiatedObjects.Count;
    }

    /// <summary>
    /// Check if a specific prefab exists in the bundle
    /// </summary>
    public bool DoesPrefabExist(string prefabName)
    {
        if (targetBundle == null)
            return false;

        GameObject prefab = TryLoadPrefab(prefabName);
        return prefab != null;
    }

    #endregion

    #region Debug Methods

    [ContextMenu("Log Available Prefabs")]
    public void LogAvailablePrefabs()
    {
        if (targetBundle != null)
        {
            string[] assets = targetBundle.GetAllAssetNames();
            Debug.Log($"[ScenePrefabLoader] Available prefabs in '{bundleName}':");
            foreach (string asset in assets)
            {
                Debug.Log($"  - {asset}");
            }
        }
        else
        {
            Debug.LogWarning("[ScenePrefabLoader] No bundle loaded");
        }
    }

    [ContextMenu("Log Cache Status")]
    public void LogCacheStatus()
    {
        if (DownloadAssetBundles.BundleCache != null)
        {
            DownloadAssetBundles.BundleCache.LogCacheStatus();
        }
        else
        {
            Debug.LogWarning("[ScenePrefabLoader] Bundle cache not available");
        }
    }

    [ContextMenu("Test Load Single Prefab")]
    public void TestLoadSinglePrefab()
    {
        if (!string.IsNullOrEmpty(prefabName))
        {
            LoadPrefabByName(prefabName);
        }
        else
        {
            Debug.LogWarning("[ScenePrefabLoader] No prefab name specified");
        }
    }

    #endregion

    private void OnDestroy()
    {
        if (instantiatedObjects.Count > 0)
        {
            Debug.Log($"[ScenePrefabLoader] Cleaning up {instantiatedObjects.Count} instantiated objects");
        }
    }
}
