using UnityEngine;
using UnityEngine.UI;

public class AmazonAffiliateAds : MonoBehaviour
{
    // Reference to the Button UI element
    public Button adButton;
    // Amazon product link (affiliate link)
    public string amazonAffiliateLink = "https://amzn.to/3QiL5QY"; // nk

    // Optionally, an image to show the product
    public Image productImage; // Reference to a UI Image component
    public string productImageUrl = "https://m.media-amazon.com/images/I/41YtJJOr9WL.SX300_SY300_QL70_FMwebp.jpg"; // 

    void Start()
    {
        // Ensure the button and image are assigned
        if (adButton != null)
        {
            adButton.onClick.AddListener(OnAdButtonClick); // 
        }

        if (productImage != null && !string.IsNullOrEmpty(productImageUrl))
        {
            StartCoroutine(LoadProductImage(productImageUrl)); // 
        }
    }

    // 
    void OnAdButtonClick()
    {
        // 
        Application.OpenURL(amazonAffiliateLink);
    }

    // 
    System.Collections.IEnumerator LoadProductImage(string imageUrl)
    {
        using (WWW www = new WWW(imageUrl))
        {
            yield return www;

            if (www.error == null)
            {
                Texture2D texture = www.texture;
                Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                productImage.sprite = sprite; // Set the image to the loaded product image
            }
            else
            {
                Debug.LogError("Failed to load image: " + www.error);
            }
        }
    }
}