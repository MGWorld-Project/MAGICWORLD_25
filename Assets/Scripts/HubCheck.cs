using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class HubCheck : MonoBehaviour
{
    public Toggle tutCheck;
    public GameObject tutCheckPrefab;
    public GameObject playerHubPref;
    private int tutInt;
    private void Start()
    {
        tutInt = PlayerPrefs.GetInt("tutC",1);

        if (tutInt == 0)
        {
            tutCheckPrefab.SetActive(false);
            playerHubPref.SetActive(true);
        }
        else if (tutInt == 1)
        {
            tutCheckPrefab.SetActive(true);
            playerHubPref.SetActive(false);
        }
    }

    private void Update()
    {
        if (tutCheck.isOn)
        {
            PlayerPrefs.SetInt("tutC", 0);
            PlayerPrefs.Save();
        }
        else if (!tutCheck.isOn)
        {
            PlayerPrefs.SetInt("tutC", 1);
            PlayerPrefs.Save();
        }
    }
}
