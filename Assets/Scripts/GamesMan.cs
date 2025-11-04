using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using TMPro;

public class GamesMana : MonoBehaviour
{
    public int screenWidth = 800;
    public int screenHeight = 600;
    public int fps = 60;

    private int inGameCurrency = 0;
    private bool adsEnabled = true;
    private bool adDisplayed = false;

    [Header("Ad Config")]
    public string adImageUrl = "https://s.alicdn.com/@sc04/kf/H2fc686baf5b84b9087dbdf1f677c7ac2K.jpg_720x720q50.jpg";
    public string adHeadline = "Luxury Bags Sale!";
    public string adDescription = "Get up to 50% off on our latest collection of luxury bags.";
    public string adCallToAction = "Shop Now";
    public string adUrl = "https://shorturl.at/TDm9B";

    [Header("UI Elements")]
    public Canvas canvas;
    public GameObject adPanelPrefab;

    private void Start()
    {
        Application.targetFrameRate = fps;
        StartCoroutine(GameLoop());
    }

    private void LogEvent(string eventMessage)
    {
        Debug.Log("Logging event: " + eventMessage);
    }

    private void DisplayAds()
    {
        if (adsEnabled && !adDisplayed)
        {
            Debug.Log("Displaying ad...");
            LogEvent("Ad displayed");
            adDisplayed = true;

            // Instantiate ad panel
            GameObject adPanel = Instantiate(adPanelPrefab, canvas.transform);

            // Set UI content
            Image adImage = adPanel.transform.Find("AdImage").GetComponent<Image>();
            StartCoroutine(LoadImage(adImage, adImageUrl));

            Text adHeadlineText = adPanel.transform.Find("AdHeadline").GetComponent<Text>();
            adHeadlineText.text = adHeadline;

            Text adDescriptionText = adPanel.transform.Find("AdDescription").GetComponent<Text>();
            adDescriptionText.text = adDescription;

            Button adCallToActionButton = adPanel.transform.Find("AdButton").GetComponent<Button>();
            adCallToActionButton.GetComponentInChildren<TextMeshProUGUI>().text = adCallToAction;
            adCallToActionButton.onClick.AddListener(OnAdCallToActionPressed);
        }
    }

    private IEnumerator LoadImage(Image image, string url)
    {
        UnityWebRequest request = UnityWebRequestTexture.GetTexture(url);
        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            Texture2D texture = ((DownloadHandlerTexture)request.downloadHandler).texture;
            image.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.zero);
        }
        else
        {
            Debug.LogWarning("Failed to load ad image: " + request.error);
        }
    }

    private void ManageAdPreferences()
    {
        adsEnabled = !adsEnabled;
        Debug.Log("Ads enabled: " + adsEnabled);
        if (!adsEnabled)
        {
            adDisplayed = false;
        }
    }

    private void EarnCurrency(int amount)
    {
        inGameCurrency += amount;
        
    }

    private void DrawUI()
    {
        // Placeholder for UI updates
    }

    private void OnAdCallToActionPressed()
    {
        Application.OpenURL(adUrl);
    }

    private IEnumerator GameLoop()
    {
        while (true)
        {
            // Randomly display ads
            if (Random.value < 0.1f && adsEnabled)
            {
                DisplayAds();
            }

            // Simulate earning currency
            if (Random.value < 0.05f)
            {
                EarnCurrency(Random.Range(1, 101));
            }

            // Draw the user interface
            DrawUI();

            yield return new WaitForSeconds(1.0f / fps);
        }
    }
}