using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

public class PhotonConnectToServer : MonoBehaviourPunCallbacks
{
    public Button startServer;
    [SerializeField] private TextMeshProUGUI _connectText;

    private void Start()
    {
       // StartCoroutine(DelayAds());
        
    }
    IEnumerator DelayAds()
    {
        yield return new WaitForSeconds(4.0f);
      
    }
    public void OnclickConnect()
    {
        PhotonNetwork.NickName = "Player";
        _connectText.text = "_connecting";
      
        PhotonNetwork.AutomaticallySyncScene = true;
        PhotonNetwork.ConnectUsingSettings();

    }

    public override void OnConnectedToMaster()
    {
        SceneManager.LoadScene("Login");
    }
}
