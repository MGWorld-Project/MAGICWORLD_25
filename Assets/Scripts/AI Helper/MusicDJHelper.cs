using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MusicDJHelper : MonoBehaviour
{
    [Header("References")]
    public GameObject djUIPanel;      // assign in inspector
    public Button playPauseButton;
    public Button nextButton;
    public Button prevButton;
    public TextMeshProUGUI trackInfoText;        // UI Text to show "Song - Artist"
    public JamendoPlayer jamendoPlayer;

    private bool isPlayerNearby = false;
    private bool isPlaying = true;

    void Start()
    {
        djUIPanel.SetActive(false);

        playPauseButton.onClick.AddListener(TogglePlayPause);
        nextButton.onClick.AddListener(() => jamendoPlayer.NextTrack());
        prevButton.onClick.AddListener(() => jamendoPlayer.PrevTrack());

        // Subscribe to track change updates
        jamendoPlayer.OnTrackChanged += UpdateTrackInfo;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNearby = true;
            djUIPanel.SetActive(true);
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNearby = false;
            djUIPanel.SetActive(false);
        }
    }

    void TogglePlayPause()
    {
        if (isPlaying)
        {
            jamendoPlayer.PauseMusic();
        }
        else
        {
            jamendoPlayer.PlayMusic();
        }
        isPlaying = !isPlaying;
    }

    void UpdateTrackInfo(string title, string artist)
    {
        if (trackInfoText != null)
            trackInfoText.text = $"{title} - {artist}";
    }
}
