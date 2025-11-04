using UnityEngine;
using TMPro;

public class LeaderboardEntry : MonoBehaviour
{
    public TextMeshProUGUI positionText; // Text for the player's position
    public TextMeshProUGUI usernameText; // Text for the player's username
    public TextMeshProUGUI scoreText; // Text for the player's score

    public void SetData(int position, string username, int score)
    {
        positionText.text = position.ToString();
        usernameText.text = username;
        scoreText.text = score.ToString();
    }
}
