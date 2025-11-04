// AIProfile.cs
using UnityEngine;

[CreateAssetMenu(menuName = "AI/AI Profile")]
public class AIProfile : ScriptableObject
{
    public string apiURL;
    public string aiName;
    public Color displayColor = Color.white;
    public float responseDelay = 0.5f;
    public AudioClip responseSound;
}