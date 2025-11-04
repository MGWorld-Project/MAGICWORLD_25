// DontDestroyPlayer.cs
using UnityEngine;

public class DontDestroyPlayer : MonoBehaviour
{
	private void Awake()
	{
		DontDestroyOnLoad(gameObject); // Ensures this object persists across scene loads
	}
}
