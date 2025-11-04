using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class ReferralManager : MonoBehaviour
{
    public GameObject PopUpNotification;

    public TextMeshProUGUI referralNotification;
    public int selectIndex = 0;

    private void Start()
    {
        StartCoroutine(PlayfabManager.Instance.CheckForReferralNotification());
    }

    public void ShowNotification(string message)
    {
         PopUpNotification.SetActive(true);
        referralNotification.text = message;
        // Optionally, add animations or timing to hide the notification after a while.
    }

    private void Update() {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            CloseNotification();
        }
    }

    public void CloseNotification()
    {
        PopUpNotification.SetActive(false);
        this.gameObject.SetActive(false);
    }
}
