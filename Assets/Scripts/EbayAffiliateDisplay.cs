using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

public class EbayAffiliateDisplay : MonoBehaviour
{
    public string appId = "APP-ID"; 
    public string searchQuery = "Unity Asset";
    public Transform contentParent;  
    public GameObject textPrefab;

    private string ebayAPIUrl = "https://svcs.ebay.com/services/search/FindingService/v1";

    void Start()
    {
        StartCoroutine(FetchEbayListings());
    }

    private IEnumerator FetchEbayListings()
    {
        string requestUrl = $"{ebayAPIUrl}?OPERATION-NAME=findItemsByKeywords" +
                            $"&SERVICE-VERSION=1.0.0" +
                            $"&SECURITY-APPNAME={appId}" +
                            $"&RESPONSE-DATA-FORMAT=JSON" +
                            $"&keywords={searchQuery}";

        using (UnityWebRequest request = UnityWebRequest.Get(requestUrl))
        {
            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Error fetching eBay listings: " + request.error);
            }
            else
            {
                ParseEbayResponse(request.downloadHandler.text);
            }
        }
    }

    private void ParseEbayResponse(string json)
    {
        var jsonData = JObject.Parse(json);
        var items = jsonData["findItemsByKeywordsResponse"]?[0]?["searchResult"]?[0]?["item"];

        if (items == null)
        {
            Debug.Log("No items found.");
            return;
        }

        foreach (var item in items)
        {
            string title = item["title"]?.ToString();

            if (!string.IsNullOrEmpty(title))
            {
                GameObject textObject = Instantiate(textPrefab, contentParent);
                textObject.GetComponent<Text>().text = title;
            }
        }
    }
}