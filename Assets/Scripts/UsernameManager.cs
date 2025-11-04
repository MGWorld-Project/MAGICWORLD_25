using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class UsernameManager : MonoBehaviour
{
	public TextMeshProUGUI usernameText;

	private void Start()
	{
		usernameText.text = PlayerPrefs.GetString("USERNAME");
	}

}
