using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Photon.Realtime;
using Photon.Pun;
using UnityEngine.UI;

public class PhotonLobbyManager : MonoBehaviourPunCallbacks
{
    private const string PersistentRoomName = "First Scene"; // Persistent scene name
    private const byte DefaultMaxPlayers = 10;               // Max players for the persistent room

    public PhotonRoomItem rItemPrefab; // Room item prefab
    public Transform contentObject;   // Parent for room items

    private List<RoomInfo> cachedRoomList = new List<RoomInfo>();
    private List<PhotonRoomItem> roomitemList = new List<PhotonRoomItem>();

    void Start()
    {
        if (!PhotonNetwork.IsConnected)
        {
            PhotonNetwork.ConnectUsingSettings();
        }

        //_lobbyPanel.SetActive(true);

        PhotonNetwork.NickName = "Guest " + Random.Range(1000, 9999);

        OnJoinedLobby();
        Debug.Log("Connected to region: " + PhotonNetwork.CloudRegion);
        RefreshRoomList();
    }

    public override void OnConnectedToMaster()
    {
        PhotonNetwork.JoinLobby();
        Debug.Log("Connected to Master.");
    }

    public override void OnJoinedLobby()
    {
        Debug.Log("Joined Lobby.");

        PhotonNetwork.JoinOrCreateRoom(PersistentRoomName, new RoomOptions
        {
            MaxPlayers = DefaultMaxPlayers,
            IsOpen = true,
            IsVisible = true
        }, TypedLobby.Default);
    }

    public override void OnRoomListUpdate(List<RoomInfo> roomList)
    {
        // Update cached room list
        cachedRoomList = roomList;

        // Refresh room list UI
        UpdateRoomList(cachedRoomList);
    }

    void UpdateRoomList(List<RoomInfo> list)
    {
        // Clear existing room items
        foreach (PhotonRoomItem item in roomitemList)
        {
            Destroy(item.gameObject);
        }
        roomitemList.Clear();

        // Create new room items
        foreach (RoomInfo room in list)
        {
            if (!room.RemovedFromList) // Exclude closed/deleted rooms
            {
                PhotonRoomItem _roomITM = Instantiate(rItemPrefab, contentObject);
                _roomITM.SetRoomDetails(room.Name, room.PlayerCount, room.MaxPlayers);
                roomitemList.Add(_roomITM);
            }
        }

        Debug.Log("Room list updated.");
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        Debug.LogError($"Room creation failed: {message}");
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        Debug.LogError($"Failed to join room: {message}");
    }

    public void JoinRoomAndStartGame(string roomName)
    {
        PhotonNetwork.JoinRoom(roomName);
    }

    public override void OnJoinedRoom()
    {
        Debug.Log($"Joined Room: {PhotonNetwork.CurrentRoom.Name}");
       // _lobbyPanel.SetActive(false);
       // _roomName.text = PhotonNetwork.CurrentRoom.Name;

        // Transition to the game scene after successfully joining the room
        PhotonNetwork.LoadLevel("HUB");

        if (PhotonNetwork.IsMasterClient)
        {
            Debug.Log("You are the Master Client!");
        }
    }

    public void RefreshRoomList()
    {
        UpdateRoomList(cachedRoomList);
    }

    public void OnClickLeaveRoom()
    {
        PhotonNetwork.LeaveRoom();
    }

    public override void OnLeftRoom()
    {
       // _lobbyPanel.SetActive(true);
    }
}
