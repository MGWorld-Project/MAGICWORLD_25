using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using System.Collections.Generic;
using System;

public class JamendoPlayer : MonoBehaviour
{
    [Header("Jamendo Settings")]
    public string clientId = "YOUR_CLIENT_ID";
    public string searchQuery = "chill";
    public int trackLimit = 10;

    private AudioSource audioSource;
    private List<JamendoTrack> tracks = new List<JamendoTrack>();
    private int currentTrackIndex = 0;
    private bool isLoadingTrack = false;
    private bool hasPlayedOnce = false;

    public Action<string, string> OnTrackChanged;

    void Start()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        StartCoroutine(FetchTracks());
    }

    void Update()
    {
        // Only check if track finished after we've played at least once
        // and we're not currently loading a new track
        if (hasPlayedOnce && !isLoadingTrack && !audioSource.isPlaying && audioSource.clip != null)
        {
            NextRandomTrack();
        }
    }

    IEnumerator FetchTracks()
    {
        string url = $"https://api.jamendo.com/v3.0/tracks/?client_id={clientId}&format=json&limit={trackLimit}&fuzzytags={searchQuery}&include=musicinfo&audioformat=mp32";

        using (UnityWebRequest www = UnityWebRequest.Get(url))
        {
            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                var json = www.downloadHandler.text;
                var data = JsonUtility.FromJson<JamendoResponse>(json);
                tracks.Clear();
                tracks.AddRange(data.results);

                if (tracks.Count > 0)
                {
                    NextRandomTrack();
                }
            }
            else
            {
                Debug.LogError("Jamendo API Error: " + www.error);
            }
        }
    }

    IEnumerator StreamAudio(JamendoTrack track)
    {
        isLoadingTrack = true;

        using (UnityWebRequest www = UnityWebRequestMultimedia.GetAudioClip(track.audio, AudioType.MPEG))
        {
            // Enable streaming to reduce memory usage and load times
            ((DownloadHandlerAudioClip)www.downloadHandler).streamAudio = true;

            yield return www.SendWebRequest();

            if (www.result == UnityWebRequest.Result.Success)
            {
                AudioClip clip = DownloadHandlerAudioClip.GetContent(www);
                audioSource.clip = clip;
                audioSource.Play();

                OnTrackChanged?.Invoke(track.name, track.artist_name);
                Debug.Log($"Now playing: {track.name} by {track.artist_name}");

                // Wait a frame for audio to actually start playing
                yield return new WaitForSeconds(0.5f);
                hasPlayedOnce = true;
                isLoadingTrack = false;
            }
            else
            {
                Debug.LogError("Audio streaming error: " + www.error);
                isLoadingTrack = false;
            }
        }
    }

    // --- Controls ---
    public void PlayMusic()
    {
        if (!audioSource.isPlaying && audioSource.clip != null)
            audioSource.Play();
    }

    public void PauseMusic()
    {
        if (audioSource.isPlaying)
            audioSource.Pause();
    }

    public void NextTrack()
    {
        if (tracks.Count == 0 || isLoadingTrack) return;
        currentTrackIndex = (currentTrackIndex + 1) % tracks.Count;
        StartCoroutine(StreamAudio(tracks[currentTrackIndex]));
    }

    public void PrevTrack()
    {
        if (tracks.Count == 0 || isLoadingTrack) return;
        currentTrackIndex = (currentTrackIndex - 1 + tracks.Count) % tracks.Count;
        StartCoroutine(StreamAudio(tracks[currentTrackIndex]));
    }

    public void NextRandomTrack()
    {
        if (tracks.Count == 0 || isLoadingTrack) return;
        currentTrackIndex = UnityEngine.Random.Range(0, tracks.Count);
        StartCoroutine(StreamAudio(tracks[currentTrackIndex]));
    }
}

[System.Serializable]
public class JamendoResponse
{
    public JamendoTrack[] results;
}

[System.Serializable]
public class JamendoTrack
{
    public string id;
    public string name;
    public string artist_name;
    public string audio;
}