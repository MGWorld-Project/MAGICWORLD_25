using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using TMPro;

public class DownloadAssetBundles : MonoBehaviour
{
    [Header("Version Control")]
    [SerializeField] private int assetBundleVersion = 1; // Increment this when you update bundles
    [SerializeField] private bool forceRedownload = false; // For testing

    [Header("Asset Bundle Settings")]
    [SerializeField] private string baseUrl = "https://magicworld25.s3.eu-north-1.amazonaws.com/";
    [SerializeField] private List<BundleInfo> bundlesToDownload = new List<BundleInfo>();
    [SerializeField] private bool downloadAssetBundles = true;
    [SerializeField] private bool addPlatformSuffix = false;

    [Header("UI Elements")]
    [SerializeField] private Slider slider;
    [SerializeField] private TextMeshProUGUI progressText;
    [SerializeField] private TextMeshProUGUI fileSizeText;
    [SerializeField] private TextMeshProUGUI currentTaskText;
    [SerializeField] private GameObject completionPanel;
    [SerializeField] private GameObject downloadingPanel;
    [SerializeField] private GameObject errorPanel;
    [SerializeField] private Button retryButton;
    [SerializeField] private TextMeshProUGUI errorMessageText;

    [Header("Settings")]
    [SerializeField] private float minimumLoadingTime = 2f;
    [SerializeField] private int maxRetries = 3;
    [SerializeField] private float timeoutSeconds = 120f;

    [System.Serializable]
    public class BundleInfo
    {
        public string bundleName;
        public bool isRequired = true;
        [TextArea(2, 3)]
        public string description;
    }

    public static AssetBundleCache BundleCache { get; private set; }

    private bool downloadCompleted = false;
    private bool downloadFailed = false;
    private string persistentBundlePath;
    private string versionFilePath;
    private const string VERSION_FILE_NAME = "bundle_version.txt";

    // Track if we've already checked version to avoid multiple calls
    private bool? needsVersionUpdateCache = null;
    private bool hasInternetConnection = true;
    private int successfullyProcessedBundles = 0; // NEW: Track actually successful bundles

    private void Awake()
    {
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        persistentBundlePath = Path.Combine(Application.persistentDataPath, "AssetBundles");
        versionFilePath = Path.Combine(Application.persistentDataPath, VERSION_FILE_NAME);

        if (!Directory.Exists(persistentBundlePath))
        {
            Directory.CreateDirectory(persistentBundlePath);
            Debug.Log($"[DownloadAssetBundles] Created bundle directory: {persistentBundlePath}");
        }

        if (BundleCache == null)
        {
            BundleCache = new AssetBundleCache(persistentBundlePath);
        }

        InitializeUI();
    }

    private void InitializeUI()
    {
        if (completionPanel != null)
            completionPanel.SetActive(false);

        if (errorPanel != null)
            errorPanel.SetActive(false);

        if (downloadingPanel != null)
            downloadingPanel.SetActive(true);

        if (retryButton != null)
            retryButton.onClick.AddListener(RetryDownload);
    }

    private void Start()
    {
        StartCoroutine(DownloadBundlesProcess());
    }

    private void OnDestroy()
    {
        Screen.sleepTimeout = SleepTimeout.SystemSetting;

        if (retryButton != null)
            retryButton.onClick.RemoveListener(RetryDownload);
    }

    #region Version Control
    /// <summary>
    /// Checks if bundles need to be re-downloaded based on version - with caching
    /// </summary>
    private bool NeedsVersionUpdate()
    {
        // Return cached result if available
        if (needsVersionUpdateCache.HasValue)
        {
            return needsVersionUpdateCache.Value;
        }

        // Force redownload if enabled (for testing)
        if (forceRedownload)
        {
            Debug.Log("[DownloadAssetBundles] Force redownload enabled - clearing cache");
            needsVersionUpdateCache = true;
            return true;
        }

        // Check if this is a fresh install (no version file)
        if (!File.Exists(versionFilePath))
        {
            Debug.Log("[DownloadAssetBundles] No version file found - fresh install");
            needsVersionUpdateCache = true;
            return true;
        }

        try
        {
            // Read stored version
            string versionData = File.ReadAllText(versionFilePath);
            string[] lines = versionData.Split('\n');

            int storedBundleVersion = 0;
            string storedAppVersion = "";

            foreach (string line in lines)
            {
                if (line.StartsWith("BundleVersion:"))
                {
                    int.TryParse(line.Replace("BundleVersion:", "").Trim(), out storedBundleVersion);
                }
                else if (line.StartsWith("AppVersion:"))
                {
                    storedAppVersion = line.Replace("AppVersion:", "").Trim();
                }
            }

            // Check if bundle version changed
            if (storedBundleVersion != assetBundleVersion)
            {
                Debug.Log($"[DownloadAssetBundles] Bundle version changed: {storedBundleVersion} → {assetBundleVersion}");
                needsVersionUpdateCache = true;
                return true;
            }

            // Check if app version changed (detects updates from Play Store/App Store)
            if (storedAppVersion != Application.version)
            {
                Debug.Log($"[DownloadAssetBundles] App version changed: {storedAppVersion} → {Application.version}");
                needsVersionUpdateCache = true;
                return true;
            }

            Debug.Log($"[DownloadAssetBundles] Version up-to-date (Bundle: {assetBundleVersion}, App: {Application.version})");
            needsVersionUpdateCache = false;
            return false;
        }
        catch (Exception e)
        {
            Debug.LogError($"[DownloadAssetBundles] Error reading version file: {e.Message}");
            needsVersionUpdateCache = true;
            return true; // Re-download on error
        }
    }

    /// <summary>
    /// Saves current version info to disk
    /// </summary>
    private void SaveVersionInfo()
    {
        try
        {
            string versionData = $"BundleVersion:{assetBundleVersion}\n" +
                               $"AppVersion:{Application.version}\n" +
                               $"LastUpdate:{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}";

            File.WriteAllText(versionFilePath, versionData);
            Debug.Log($"[DownloadAssetBundles] Saved version info - Bundle: {assetBundleVersion}, App: {Application.version}");
        }
        catch (Exception e)
        {
            Debug.LogError($"[DownloadAssetBundles] Failed to save version info: {e.Message}");
        }
    }

    /// <summary>
    /// Clears cached bundles when version changes
    /// </summary>
    private IEnumerator ClearOutdatedCache()
    {
        if (currentTaskText != null)
            currentTaskText.text = "Clearing outdated cache...";

        Debug.Log("[DownloadAssetBundles] Clearing outdated asset bundle cache...");
        BundleCache.ClearAllBundles();

        yield return new WaitForSeconds(0.5f);
    }

    /// <summary>
    /// Checks if device has internet connection
    /// </summary>
    private IEnumerator CheckInternetConnection()
    {
        if (currentTaskText != null)
            currentTaskText.text = "Checking internet connection...";

        using (UnityWebRequest www = UnityWebRequest.Get("https://www.google.com"))
        {
            www.timeout = 5;
            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                hasInternetConnection = true;
                Debug.Log("[DownloadAssetBundles] Internet connection available");
            }
            else
            {
                hasInternetConnection = false;
                Debug.LogError($"[DownloadAssetBundles] No internet connection: {www.error}");
            }
        }
    }
    #endregion

    private IEnumerator DownloadBundlesProcess()
    {
        float startTime = Time.time;

        yield return StartCoroutine(InitialSetup());

        // Check internet connection first
        yield return StartCoroutine(CheckInternetConnection());

        if (!hasInternetConnection)
        {
            // Check if we have cached bundles that we can use
            bool hasCachedBundles = BundleCache.GetCachedBundleCount() > 0;
            bool hasAllRequiredBundles = HasAllRequiredBundlesCached();

            if (hasAllRequiredBundles)
            {
                Debug.LogWarning("[DownloadAssetBundles] No internet but all required bundles are cached - proceeding");
                downloadCompleted = true;
                successfullyProcessedBundles = BundleCache.GetCachedBundleCount(); // Count cached bundles as successful
            }
            else if (hasCachedBundles)
            {
                Debug.LogWarning("[DownloadAssetBundles] No internet but some bundles are cached - using available content");
                downloadCompleted = true;
                successfullyProcessedBundles = BundleCache.GetCachedBundleCount(); // Count cached bundles as successful
            }
            else
            {
                Debug.LogError("[DownloadAssetBundles] No internet connection and no cached bundles available");
                ShowErrorPanel("No internet connection. Please check your connection and try again.");
                yield break;
            }
        }

        // Check if we need to update bundles - call this only once
        bool needsUpdate = NeedsVersionUpdate();

        if (needsUpdate && hasInternetConnection)
        {
            Debug.Log("[DownloadAssetBundles] Version update detected - re-downloading bundles");
            yield return StartCoroutine(ClearOutdatedCache());
        }

        if (downloadAssetBundles && bundlesToDownload.Count > 0)
        {
            Debug.Log("[DownloadAssetBundles] Starting asset bundle download and caching...");
            yield return StartCoroutine(DownloadAndCacheAllBundles());
        }
        else
        {
            Debug.Log("[DownloadAssetBundles] Asset bundle downloading disabled");
            // Only mark as completed if we actually have bundles
            if (BundleCache.GetCachedBundleCount() > 0)
            {
                downloadCompleted = true;
                successfullyProcessedBundles = BundleCache.GetCachedBundleCount();
                slider.value = 0.8f;
                if (progressText != null) progressText.text = "80%";
            }
            else
            {
                downloadFailed = true;
            }
        }

        // CRITICAL FIX: Only proceed if download completed successfully AND no required bundles failed
        // AND we actually have at least one bundle successfully processed
        if (downloadCompleted && !downloadFailed && successfullyProcessedBundles > 0)
        {
            // Save version info after successful download
            SaveVersionInfo();

            float elapsedTime = Time.time - startTime;
            if (elapsedTime < minimumLoadingTime)
            {
                if (currentTaskText != null) currentTaskText.text = "Finalizing...";
                yield return new WaitForSeconds(minimumLoadingTime - elapsedTime);
            }

            ShowCompletionPanel();
            Debug.Log($"[DownloadAssetBundles] Download completed successfully! Processed {successfullyProcessedBundles} bundles");
        }
        else if (downloadFailed || successfullyProcessedBundles == 0)
        {
            Debug.LogError($"[DownloadAssetBundles] Critical bundle download failed - processed {successfullyProcessedBundles} bundles");
            if (successfullyProcessedBundles == 0)
            {
                ShowErrorPanel("No content could be downloaded or loaded. Please check your internet connection and try again.");
            }
            else
            {
                ShowErrorPanel("Download failed. Please check your internet connection and try again.");
            }

            // Don't save version info if download failed
            yield break;
        }
    }

    private IEnumerator InitialSetup()
    {
        if (currentTaskText != null)
            currentTaskText.text = "Initializing...";

        slider.value = 0.05f;
        if (progressText != null) progressText.text = "5%";

        if (!baseUrl.EndsWith("/"))
            baseUrl += "/";

        Debug.Log($"[DownloadAssetBundles] Base URL: {baseUrl}");
        Debug.Log($"[DownloadAssetBundles] Persistent path: {persistentBundlePath}");
        Debug.Log($"[DownloadAssetBundles] Bundle Version: {assetBundleVersion}");
        Debug.Log($"[DownloadAssetBundles] App Version: {Application.version}");
        Debug.Log($"[DownloadAssetBundles] Cached bundles: {BundleCache.GetCachedBundleCount()}");

        yield return new WaitForSeconds(0.1f);
    }

    private IEnumerator DownloadAndCacheAllBundles()
    {
        int totalBundles = bundlesToDownload.Count;
        int completedBundles = 0;
        int failedRequiredBundles = 0;
        successfullyProcessedBundles = 0; // Reset counter

        // Reset download status
        downloadFailed = false;

        foreach (var bundleInfo in bundlesToDownload)
        {
            // Check if bundle version is up-to-date - use cached result
            bool needsDownload = needsVersionUpdateCache.Value || !BundleCache.IsBundleCached(bundleInfo.bundleName);

            if (!needsDownload)
            {
                Debug.Log($"[DownloadAssetBundles] Bundle '{bundleInfo.bundleName}' is up-to-date - loading from cache");

                bool loaded = BundleCache.LoadBundleFromDisk(bundleInfo.bundleName);

                if (loaded)
                {
                    completedBundles++;
                    successfullyProcessedBundles++; // Count successfully loaded from cache
                    float progress = 0.1f + ((float)completedBundles / totalBundles) * 0.7f;
                    slider.value = progress;
                    if (progressText != null) progressText.text = $"{Mathf.RoundToInt(progress * 100f)}%";
                    if (currentTaskText != null) currentTaskText.text = $"Loaded from cache: {bundleInfo.bundleName}";
                    continue;
                }
                else
                {
                    Debug.LogWarning($"[DownloadAssetBundles] Failed to load cached bundle - re-downloading");
                    needsDownload = true;
                }
            }

            // Skip download if no internet and we have cached content
            if (!hasInternetConnection && BundleCache.IsBundleCached(bundleInfo.bundleName))
            {
                Debug.LogWarning($"[DownloadAssetBundles] No internet - using cached version of {bundleInfo.bundleName}");
                completedBundles++;
                successfullyProcessedBundles++; // Count cached bundle as successful
                continue;
            }

            // If no internet and no cached content, handle required bundles
            if (!hasInternetConnection && !BundleCache.IsBundleCached(bundleInfo.bundleName))
            {
                if (bundleInfo.isRequired)
                {
                    Debug.LogError($"[DownloadAssetBundles] No internet and required bundle '{bundleInfo.bundleName}' not cached");
                    downloadFailed = true;
                    ShowErrorPanel($"Required content missing and no internet connection. Please connect to internet and restart.");
                    yield break;
                }
                else
                {
                    Debug.LogWarning($"[DownloadAssetBundles] No internet and optional bundle '{bundleInfo.bundleName}' not cached - skipping");
                    completedBundles++;
                    // Don't count as successfully processed since we don't have the bundle
                    continue;
                }
            }

            // Download bundle (only if we have internet)
            bool downloadSuccess = false;
            int attempts = 0;

            while (!downloadSuccess && attempts < maxRetries && hasInternetConnection)
            {
                attempts++;

                if (attempts > 1)
                {
                    Debug.Log($"[DownloadAssetBundles] Retry {attempts}/{maxRetries} for bundle: {bundleInfo.bundleName}");
                    if (currentTaskText != null)
                        currentTaskText.text = $"Retrying {bundleInfo.bundleName}... ({attempts}/{maxRetries})";
                    yield return new WaitForSeconds(2f);
                }

                if (currentTaskText != null)
                    currentTaskText.text = $"Downloading {bundleInfo.bundleName}... ({attempts}/{maxRetries})";

                yield return StartCoroutine(DownloadAndCacheBundle(bundleInfo, completedBundles, totalBundles, (success) => {
                    downloadSuccess = success;
                }));

                // Re-check internet connection after failure
                if (!downloadSuccess && attempts < maxRetries)
                {
                    yield return StartCoroutine(CheckInternetConnection());
                    if (!hasInternetConnection)
                    {
                        Debug.LogError("[DownloadAssetBundles] Lost internet connection during download");
                        break;
                    }
                }
            }

            if (downloadSuccess)
            {
                completedBundles++;
                successfullyProcessedBundles++; // Count successfully downloaded bundle
                Debug.Log($"[DownloadAssetBundles] ✓ Successfully cached bundle: {bundleInfo.bundleName}");
            }
            else
            {
                Debug.LogError($"[DownloadAssetBundles] ✗ Failed to download bundle: {bundleInfo.bundleName} after {attempts} attempts");

                if (bundleInfo.isRequired)
                {
                    failedRequiredBundles++;
                    Debug.LogError($"[DownloadAssetBundles] CRITICAL: Required bundle failed - cannot proceed");

                    // CRITICAL FIX: Set downloadFailed and break out immediately
                    downloadFailed = true;
                    ShowErrorPanel($"Failed to download required content: {bundleInfo.bundleName}. Please check your internet connection and restart the app.");
                    yield break; // Stop processing immediately
                }
                else
                {
                    Debug.LogWarning($"[DownloadAssetBundles] Optional bundle failed - continuing without {bundleInfo.bundleName}");
                    completedBundles++;
                    // Don't count as successfully processed since download failed
                }
            }

            // Update progress after each bundle
            float currentProgress = 0.1f + ((float)completedBundles / totalBundles) * 0.7f;
            slider.value = currentProgress;
            if (progressText != null) progressText.text = $"{Mathf.RoundToInt(currentProgress * 100f)}%";
        }

        // Only mark as completed if:
        // 1. No required bundles failed 
        // 2. Not in a failed state
        // 3. We actually processed at least one bundle successfully
        if (failedRequiredBundles == 0 && !downloadFailed && successfullyProcessedBundles > 0)
        {
            downloadCompleted = true;
            slider.value = 1f;
            if (progressText != null) progressText.text = "100%";

            Debug.Log($"[DownloadAssetBundles] All bundles processed successfully. Successfully processed: {successfullyProcessedBundles}/{totalBundles} bundles");

            if (currentTaskText != null)
                currentTaskText.text = "All bundles cached successfully!";
        }
        else
        {
            downloadFailed = true;
            Debug.LogError($"[DownloadAssetBundles] Download failed. Required failures: {failedRequiredBundles}, Successfully processed: {successfullyProcessedBundles}/{totalBundles}");
        }
    }

    private IEnumerator DownloadAndCacheBundle(BundleInfo bundleInfo, int currentIndex, int totalBundles, System.Action<bool> onComplete)
    {
        string bundleURL;
        string platformSuffix = "";

#if UNITY_ANDROID
        platformSuffix = "Android";
#elif UNITY_IOS
        platformSuffix = "iOS";
#else
        platformSuffix = "StandaloneWindows";
#endif

        if (baseUrl.Contains("pcloud.link"))
        {
            bundleURL = baseUrl.Replace("/show?", "/download?");
            if (!bundleURL.Contains("?")) bundleURL += "?";
            else if (!bundleURL.EndsWith("&")) bundleURL += "&";
            bundleURL += $"filename={bundleInfo.bundleName}-{platformSuffix}";
        }
        else
        {
            string fileKey = bundleInfo.bundleName;
            if (addPlatformSuffix)
            {
                fileKey += "-" + platformSuffix;
            }
            bundleURL = baseUrl + fileKey;
        }

        Debug.Log($"[DownloadAssetBundles] Downloading: {bundleURL}");

        using (UnityWebRequest www = UnityWebRequest.Get(bundleURL))
        {
            www.timeout = (int)timeoutSeconds;
            www.downloadHandler = new DownloadHandlerBuffer();

            var operation = www.SendWebRequest();

            while (!operation.isDone)
            {
                float bundleProgress = www.downloadProgress;
                float overallProgress = 0.1f + ((currentIndex + bundleProgress) / totalBundles) * 0.7f;

                slider.value = overallProgress;
                if (progressText != null)
                    progressText.text = $"{Mathf.RoundToInt(overallProgress * 100f)}%";
                if (fileSizeText != null)
                {
                    ulong downloadedBytes = www.downloadedBytes;
                    double totalBytesEstimate = bundleProgress > 0 ? (double)downloadedBytes / bundleProgress : 0;
                    fileSizeText.text = $"Bundle {currentIndex + 1}/{totalBundles}: {Mathf.RoundToInt(bundleProgress * 100f)}% ({FormatBytes(downloadedBytes)} / {FormatBytes(totalBytesEstimate)})";
                }

                yield return null;
            }

            if (www.result == UnityWebRequest.Result.Success)
            {
                byte[] bundleData = www.downloadHandler.data;
                string diskPath = Path.Combine(persistentBundlePath, bundleInfo.bundleName);

                bool savedSuccessfully = SaveBundleToDisk(diskPath, bundleData);

                if (savedSuccessfully)
                {
                    Debug.Log($"[DownloadAssetBundles] Saved bundle to disk: {diskPath} ({bundleData.Length} bytes)");

                    AssetBundleCreateRequest bundleRequest = AssetBundle.LoadFromFileAsync(diskPath);
                    yield return bundleRequest;

                    if (bundleRequest.assetBundle != null)
                    {
                        bool cached = BundleCache.CacheBundle(bundleInfo.bundleName, bundleRequest.assetBundle);

                        if (cached)
                        {
                            string[] assetNames = bundleRequest.assetBundle.GetAllAssetNames();
                            Debug.Log($"[DownloadAssetBundles] Cached bundle '{bundleInfo.bundleName}' with {assetNames.Length} assets");
                            onComplete?.Invoke(true);
                        }
                        else
                        {
                            Debug.LogError($"[DownloadAssetBundles] Failed to cache bundle: {bundleInfo.bundleName}");
                            if (bundleRequest.assetBundle != null)
                                bundleRequest.assetBundle.Unload(true);
                            onComplete?.Invoke(false);
                        }
                    }
                    else
                    {
                        Debug.LogError($"[DownloadAssetBundles] Failed to load bundle from disk");
                        onComplete?.Invoke(false);
                    }
                }
                else
                {
                    Debug.LogError($"[DownloadAssetBundles] Failed to save bundle to disk");
                    onComplete?.Invoke(false);
                }
            }
            else
            {
                Debug.LogError($"[DownloadAssetBundles] Download failed for {bundleInfo.bundleName}: {www.error} (Code: {www.responseCode})");
                if (www.responseCode == 404)
                {
                    Debug.LogError($"[DownloadAssetBundles] 404 - File not found: {bundleURL}");
                }
                onComplete?.Invoke(false);
            }
        }
    }

    private bool SaveBundleToDisk(string filePath, byte[] data)
    {
        try
        {
            File.WriteAllBytes(filePath, data);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[DownloadAssetBundles] Exception saving bundle: {e.Message}");
            return false;
        }
    }

    private string FormatBytes(ulong bytes)
    {
        if (bytes < 1024UL) return bytes.ToString() + " B";
        if (bytes < 1024UL * 1024UL) return (bytes / 1024f).ToString("F1") + " KB";
        if (bytes < 1024UL * 1024UL * 1024UL) return (bytes / (1024f * 1024f)).ToString("F1") + " MB";
        return (bytes / (1024f * 1024f * 1024f)).ToString("F1") + " GB";
    }

    private string FormatBytes(double bytes)
    {
        if (bytes < 0) return "0 B";
        ulong ulongBytes = (ulong)Mathf.Round((float)bytes);
        return FormatBytes(ulongBytes);
    }

    private bool HasAllRequiredBundlesCached()
    {
        if (bundlesToDownload.Count == 0) return true;

        foreach (var bundle in bundlesToDownload)
        {
            if (bundle.isRequired && !BundleCache.IsBundleCached(bundle.bundleName))
            {
                return false;
            }
        }
        return true;
    }

    #region UI Panels
    private void ShowCompletionPanel()
    {
        if (downloadingPanel != null)
            downloadingPanel.SetActive(false);

        if (errorPanel != null)
            errorPanel.SetActive(false);

        if (completionPanel != null)
        {
            completionPanel.SetActive(true);
            Debug.Log("[DownloadAssetBundles] Completion panel activated - ready to proceed");
        }
        else
        {
            Debug.LogWarning("[DownloadAssetBundles] No completion panel assigned!");
        }
    }

    private void ShowErrorPanel(string errorMessage)
    {
        if (downloadingPanel != null)
            downloadingPanel.SetActive(false);

        if (completionPanel != null)
            completionPanel.SetActive(false);

        if (errorPanel != null)
        {
            errorPanel.SetActive(true);

            if (errorMessageText != null)
                errorMessageText.text = errorMessage;

            Debug.LogError($"[DownloadAssetBundles] Error panel shown: {errorMessage}");
        }
        else
        {
            Debug.LogError("[DownloadAssetBundles] No error panel assigned - cannot show error UI!");

            if (currentTaskText != null)
                currentTaskText.text = errorMessage;
        }
    }
    #endregion

    #region Public Methods
    public void RetryDownload()
    {
        Debug.Log("[DownloadAssetBundles] Retry button pressed - restarting download");

        // Clear version cache to force re-check
        needsVersionUpdateCache = null;
        downloadFailed = false;
        downloadCompleted = false;
        hasInternetConnection = true;
        successfullyProcessedBundles = 0; // Reset success counter

        if (errorPanel != null)
            errorPanel.SetActive(false);

        if (completionPanel != null)
            completionPanel.SetActive(false);

        if (downloadingPanel != null)
            downloadingPanel.SetActive(true);

        StartCoroutine(DownloadBundlesProcess());
    }

    public void ForceUpdate()
    {
        Debug.Log("[DownloadAssetBundles] Force update triggered");
        forceRedownload = true;
        needsVersionUpdateCache = null; // Clear cache
        RetryDownload();
    }

    public static AssetBundle GetCachedBundle(string bundleName)
    {
        return BundleCache?.GetBundle(bundleName);
    }

    public static bool IsBundleCached(string bundleName)
    {
        return BundleCache?.IsBundleCached(bundleName) ?? false;
    }

    public static string[] GetCachedBundleNames()
    {
        return BundleCache?.GetCachedBundleIds() ?? new string[0];
    }

    public static int GetCachedBundleCount()
    {
        return BundleCache?.GetCachedBundleCount() ?? 0;
    }

    public bool HasRequiredBundles()
    {
        return HasAllRequiredBundlesCached();
    }

    public int GetSuccessfullyProcessedBundles()
    {
        return successfullyProcessedBundles;
    }
    #endregion
}

[System.Serializable]
public class AssetBundleCache
{
    private Dictionary<string, AssetBundle> cachedBundles = new Dictionary<string, AssetBundle>();
    private string persistentPath;

    public AssetBundleCache(string persistentPath)
    {
        this.persistentPath = persistentPath;
        Debug.Log($"[BundleCache] Initialized with path: {persistentPath}");
    }

    public bool CacheBundle(string bundleName, AssetBundle bundle)
    {
        if (bundle == null || string.IsNullOrEmpty(bundleName))
        {
            Debug.LogError($"[BundleCache] Cannot cache null bundle or empty name: {bundleName}");
            return false;
        }

        if (cachedBundles.ContainsKey(bundleName))
        {
            Debug.LogWarning($"[BundleCache] Replacing existing cached bundle: {bundleName}");
            if (cachedBundles[bundleName] != null)
                cachedBundles[bundleName].Unload(false);
        }

        cachedBundles[bundleName] = bundle;
        Debug.Log($"[BundleCache] Successfully cached bundle in memory: {bundleName}");
        return true;
    }

    public bool LoadBundleFromDisk(string bundleName)
    {
        string filePath = Path.Combine(persistentPath, bundleName);

        if (!File.Exists(filePath))
        {
            Debug.LogWarning($"[BundleCache] Bundle file not found on disk: {filePath}");
            return false;
        }

        AssetBundle bundle = AssetBundle.LoadFromFile(filePath);

        if (bundle != null)
        {
            cachedBundles[bundleName] = bundle;
            Debug.Log($"[BundleCache] Loaded bundle from disk: {bundleName}");
            return true;
        }
        else
        {
            Debug.LogError($"[BundleCache] Failed to load bundle from file: {filePath}");
            return false;
        }
    }

    public AssetBundle GetBundle(string bundleName)
    {
        if (cachedBundles.TryGetValue(bundleName, out AssetBundle bundle))
        {
            if (bundle != null)
            {
                return bundle;
            }
            else
            {
                Debug.LogWarning($"[BundleCache] Cached bundle '{bundleName}' is null - attempting to reload from disk");
                cachedBundles.Remove(bundleName);

                if (LoadBundleFromDisk(bundleName))
                {
                    return cachedBundles[bundleName];
                }
            }
        }

        return null;
    }

    public bool IsBundleCached(string bundleName)
    {
        string filePath = Path.Combine(persistentPath, bundleName);
        return File.Exists(filePath);
    }

    public void RemoveBundle(string bundleName)
    {
        if (cachedBundles.TryGetValue(bundleName, out AssetBundle bundle))
        {
            if (bundle != null)
            {
                bundle.Unload(true);
            }
            cachedBundles.Remove(bundleName);
        }

        string filePath = Path.Combine(persistentPath, bundleName);
        if (File.Exists(filePath))
        {
            try
            {
                File.Delete(filePath);
                Debug.Log($"[BundleCache] Deleted bundle from disk: {bundleName}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[BundleCache] Failed to delete bundle file: {e.Message}");
            }
        }

        Debug.Log($"[BundleCache] Removed bundle: {bundleName}");
    }

    public void ClearAllBundles()
    {
        foreach (var kvp in cachedBundles)
        {
            if (kvp.Value != null)
            {
                kvp.Value.Unload(true);
            }
        }
        cachedBundles.Clear();

        if (Directory.Exists(persistentPath))
        {
            try
            {
                string[] files = Directory.GetFiles(persistentPath);
                foreach (string file in files)
                {
                    File.Delete(file);
                }
                Debug.Log($"[BundleCache] Cleared all bundles from disk ({files.Length} files)");
            }
            catch (Exception e)
            {
                Debug.LogError($"[BundleCache] Failed to clear bundle directory: {e.Message}");
            }
        }

        Debug.Log("[BundleCache] Cleared all cached bundles");
    }

    public int GetCachedBundleCount()
    {
        if (Directory.Exists(persistentPath))
        {
            return Directory.GetFiles(persistentPath).Length;
        }
        return 0;
    }

    public string[] GetCachedBundleIds()
    {
        if (Directory.Exists(persistentPath))
        {
            string[] files = Directory.GetFiles(persistentPath);
            List<string> bundleNames = new List<string>();

            foreach (string file in files)
            {
                bundleNames.Add(Path.GetFileName(file));
            }

            return bundleNames.ToArray();
        }
        return new string[0];
    }

    public void LogCacheStatus()
    {
        Debug.Log($"[BundleCache] ========== CACHE STATUS ==========");
        Debug.Log($"[BundleCache] Persistent path: {persistentPath}");
        Debug.Log($"[BundleCache] Total cached bundles on disk: {GetCachedBundleCount()}");
        Debug.Log($"[BundleCache] Total loaded in memory: {cachedBundles.Count}");

        foreach (var kvp in cachedBundles)
        {
            if (kvp.Value != null)
            {
                string[] assets = kvp.Value.GetAllAssetNames();
                Debug.Log($"[BundleCache] '{kvp.Key}': {assets.Length} assets (in memory)");
            }
            else
            {
                Debug.Log($"[BundleCache] '{kvp.Key}': NULL BUNDLE");
            }
        }
        Debug.Log($"[BundleCache] ========== END CACHE STATUS ==========");
    }
}