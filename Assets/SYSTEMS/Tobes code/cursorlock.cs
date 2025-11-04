
using UnityEngine;

public class AlwaysShowCursor : MonoBehaviour
{
	private void Start()
	{
		Cursor.visible = true;
		Cursor.lockState = CursorLockMode.None;
	}
}
