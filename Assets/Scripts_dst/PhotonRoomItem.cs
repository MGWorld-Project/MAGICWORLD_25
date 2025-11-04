using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Photon.Realtime;
using Photon.Pun;
using UnityEngine.SceneManagement;

public class PhotonRoomItem : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _roomName;
    [SerializeField] private TextMeshProUGUI _playerCountText;
    private PhotonLobbyManager _manager;

    private void Start()
    {
        _manager = FindFirstObjectByType<PhotonLobbyManager>();
    }

    public void SetRoomDetails(string roomName, int playerCount, int maxPlayers)
    {
        _roomName.text = roomName;
        _playerCountText.text = $"{playerCount}/{maxPlayers}";
    }

    public void OnClickItem()
    {
        _manager.JoinRoomAndStartGame(_roomName.text);
    }
}
