using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class VibeSoundManager : MonoBehaviour
{
    [Header("Audio Settings")]
    public AudioSource audioSource;         // Reference to the AudioSource component
    public AudioClip[] audioClips;          // List of audio clips to play
    internal int currentClipIndex = 0;       // Tracks the current song index

    void Start()
    {
        // Ensure the audio source is assigned
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        // Stop any playing audio on start
        if (audioSource != null)
            audioSource.Stop();
    }

    // This method is called when another collider enters this GameObject's trigger collider
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") && !audioSource.isPlaying)
        {
            // When the player enters the trigger, start playing the current song
           // PlayMusic();
        }
    }

    /// <summary>
    /// Plays the current audio clip from the list.
    /// </summary>
    public void PlayMusic()
    {
        if (audioSource != null && audioClips != null && audioClips.Length > 0)
        {
            audioSource.clip = audioClips[currentClipIndex];
            audioSource.Play();
        }
    }

    /// <summary>
    /// Stops any playing music.
    /// </summary>
    public void StopMusic()
    {
        if (audioSource != null)
            audioSource.Stop();
    }

    /// <summary>
    /// Changes the current music to the specified AudioClip and plays it.
    /// </summary>
    /// <param name="newClip">The AudioClip to change to.</param>
    public void ChangeMusic(AudioClip newClip)
    {
        if (audioSource != null && newClip != null)
        {
            
            audioSource.Stop();
            audioSource.clip = newClip;
            audioSource.Play();
        }
    }

    /// <summary>
    /// Button method to change to the next song in the list.
    /// </summary>
    public void NextSong()
    {
        if (audioClips != null && audioClips.Length > 0 && audioSource != null)
        {
            currentClipIndex = (currentClipIndex + 1) % audioClips.Length;
            audioSource.Stop();
            audioSource.clip = audioClips[currentClipIndex];
            audioSource.Play();
        }
    }
}
