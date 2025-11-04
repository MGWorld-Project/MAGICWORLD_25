using System;
using System.Collections;
using System.Collections.Generic;
using PlayFab;
using PlayFab.ClientModels;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class WalletManager : MonoBehaviour
{
    public TMP_InputField walletAddressInput;
    public TextMeshProUGUI tokenStatus;

    // public ClaimTokenHandler claimTokenHandler;

    public GameObject[] uiButtons;

    public bool toggleButton = true;

    // Start is called before the first frame update
    void Start()
    {
        //     claimTokenHandler = GameObject.FindObjectOfType<ClaimTokenHandler>();
        StartCoroutine(GetWalletAddress(1f));

    }

    IEnumerator GetWalletAddress(float v)
    {
        yield return new WaitForSeconds(v);
        getWalletAddress();

    }

    public void getWalletAddress()
    {
        PlayFabClientAPI.GetUserData(new GetUserDataRequest(),
            result =>
            {


                if (result.Data != null && result.Data.ContainsKey("WalletAddress"))
                {
                    string walletAddress = result.Data["WalletAddress"].Value;
                    PlayerPrefs.SetString("WALLET_ADDRESS", walletAddress);
                    Debug.Log("Wallet Address Retrieved: " + walletAddress);

                    walletAddressInput.text = walletAddress;
                   


                }
                else
                {
                    tokenStatus.text = "Please Enter Wallet Address";

                }
            },
            error =>
            {

                Debug.LogError("Error retrieving wallet address: " + error.GenerateErrorReport());
            }
        );
    }

    // Update is called once per frame
    public void SubmitWalletAddress()
    {
        Debug.Log("Submitted wallet address");

        if (walletAddressInput.text != "")
        {
            SaveWalletAddress(walletAddressInput.text);
        }

    }

    public void SaveWalletAddress(string walletAddress)
    {
        var request = new UpdateUserDataRequest
        {
            Data = new Dictionary<string, string>
        {
            { "WalletAddress", walletAddress }
        }
        };

        PlayFabClientAPI.UpdateUserData(request,
            result =>
            {
                Debug.Log("Wallet address saved successfully!");
                PlayerPrefs.SetString("WALLET_ADDRESS", walletAddress);


            },
            error => { Debug.LogError("Failed to save wallet address: " + error.GenerateErrorReport()); }
        );

    }


}
