using System;
using System.Collections;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ScreenshotCapture : MonoBehaviour
{
    [Header("UI References")]
    public Button captureButton;
    public GameObject notificationPanel; // Panel with "Screenshot Captured" text
    public TextMeshProUGUI notificationText; // Optional: if you want to customize the message

    [Header("Settings")]
    public string folderName = "Screenshots";
    public bool openFolderAfterCapture = false; // only works in editor/desktop
    public float notificationDuration = 2f;

    void Start()
    {
        if (captureButton != null)
            captureButton.onClick.AddListener(CaptureScreenshot);

        if (notificationPanel != null)
            notificationPanel.SetActive(false);
    }

    public void CaptureScreenshot()
    {
        StartCoroutine(CaptureAndSave());
    }

    private IEnumerator CaptureAndSave()
    {
        string fileName = $"Screenshot_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.png";

#if UNITY_ANDROID || UNITY_IOS
        // Wait for end of frame to capture on mobile
        yield return new WaitForEndOfFrame();

        // Mobile: Save to gallery
        Texture2D screenshot = ScreenCapture.CaptureScreenshotAsTexture();

        if (screenshot != null)
        {
            byte[] bytes = screenshot.EncodeToPNG();

            NativeGallery.SaveImageToGallery(bytes, folderName, fileName,
                (success, path) =>
                {
                    if (success)
                        UnityEngine.Debug.Log($"✅ Screenshot saved to gallery: {path}");
                    else
                        UnityEngine.Debug.LogError("Failed to save screenshot to gallery");
                });

            Destroy(screenshot);
        }
        else
        {
            UnityEngine.Debug.LogError("Failed to capture screenshot");
        }
#else
        // PC: Save directly to Desktop using the old reliable method
        string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        string fullPath = Path.Combine(desktopPath, fileName);
        
        ScreenCapture.CaptureScreenshot(fullPath);
        
        UnityEngine.Debug.Log($"✅ Screenshot saved to: {fullPath}");
        
        // Wait a bit for the file to be written
        yield return new WaitForSeconds(0.5f);
        
        if (openFolderAfterCapture)
        {
            // Open the Desktop folder
            Application.OpenURL(desktopPath);
        }
#endif

        // Show notification
        ShowNotification("Screenshot Captured!");
    }

    private void ShowNotification(string message)
    {
        if (notificationPanel != null)
        {
            if (notificationText != null)
                notificationText.text = message;

            StartCoroutine(ShowNotificationCoroutine());
        }
    }

    private IEnumerator ShowNotificationCoroutine()
    {
        notificationPanel.SetActive(true);
        yield return new WaitForSeconds(notificationDuration);
        notificationPanel.SetActive(false);
    }
}