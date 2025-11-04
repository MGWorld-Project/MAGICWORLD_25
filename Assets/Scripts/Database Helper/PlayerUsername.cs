using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerUsername : MonoBehaviour
{
    public TextMeshProUGUI greetings;
    private string username;

    // Start is called before the first frame update
    void Start()
    {
        username = PlayerPrefs.GetString(PlayerPrefsKey.USERNAME.ToString(), "Guest");
        greetings.text = $" Welcome <b>{username}</b>, always a pleasure to see you";

    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
