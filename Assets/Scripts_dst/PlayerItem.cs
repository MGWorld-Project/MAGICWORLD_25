using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using TMPro;
using UnityEngine.UI;
using System;

public class PlayerItem : MonoBehaviourPunCallbacks
{
    [SerializeField] private TextMeshProUGUI playerName;

    Image backgroundImage;
    public Color hihghlightColor;
    public GameObject leftArrowButoon;
    public GameObject rightArrowButoon;

    ExitGames.Client.Photon.Hashtable playerProperties = new ExitGames.Client.Photon.Hashtable();
    public Image playerAvatar;
    public Sprite[] avatar;

    Player player;

    private void Start()
    {
        backgroundImage = GetComponent<Image>();
        leftArrowButoon.SetActive(false);
        rightArrowButoon.SetActive(false);
    }
    public void SetPlayerInfo(Player _player)
    {
        playerName.text = _player.NickName;
        player = _player;
        UpdatePlayerItem(player);
    }

    public void ApplyLocalChanges()
    {
        if (backgroundImage != null)
        {
            backgroundImage.color = hihghlightColor;
        }
       
        leftArrowButoon.SetActive(true);
        rightArrowButoon.SetActive(true);
    }

    public void OnClickLeftArrow()
    {
        if ((int)playerProperties["playerAvatar"] == 0)
        {
            playerProperties["playerAvatar"] = avatar.Length -1;

        }
        else
        {
            playerProperties["playerAvatar"] = (int)playerProperties["playerAvatar"] - 1;
        }
        PhotonNetwork.SetPlayerCustomProperties(playerProperties);
    }

    public void OnClickRightArrow()
    {
        if ((int)playerProperties["playerAvatar"] == avatar.Length - 1)
        {
            playerProperties["playerAvatar"] = 0;

        }
        else
        {
            playerProperties["playerAvatar"] = (int)playerProperties["playerAvatar"] + 1;
        }

        PhotonNetwork.SetPlayerCustomProperties(playerProperties);
    }

    public override void OnPlayerPropertiesUpdate(Player targetPlayer, ExitGames.Client.Photon.Hashtable changedProps)
    {
        if(player == targetPlayer)
        {
            UpdatePlayerItem(targetPlayer);
        }
    }

    private void UpdatePlayerItem(Player targetPlayer)
    {
        if (targetPlayer.CustomProperties.ContainsKey("playerAvatar"))
        {
            playerAvatar.sprite = avatar[(int)targetPlayer.CustomProperties["playerAvatar"]];
            playerProperties["playerAvatar"] = (int)targetPlayer.CustomProperties["playerAvatar"];
        }
        else
        {
            playerProperties["playerAvatar"] = 0;
        }
    }
}
