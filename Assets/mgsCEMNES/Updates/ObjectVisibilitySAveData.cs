// ObjectVisibilitySaveData.cs
using UnityEngine;

[CreateAssetMenu(fileName = "ObjectVisibilitySaveData", menuName = "Save Data/Object Visibility Data")]
public class ObjectVisibilitySaveData : ScriptableObject
{
	public int currentVisibleIndex = 0;
}