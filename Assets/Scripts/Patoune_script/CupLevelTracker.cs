using System;
using UnityEngine;

// One tracker per level/scene. No changes to Player or PauseMenu required.
[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public class CupLevelTracker : MonoBehaviour
{
    public const int CupCount = 3;
    private readonly bool[] collected = new bool[CupCount];
    private AudioSource audioSource;

    public event Action<int> CupCollected;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.loop = false;
        audioSource.spatialBlend = 0f;
    }

    public bool IsCollected(int cupNumber)
    {
        return cupNumber >= 1 && cupNumber <= CupCount && collected[cupNumber - 1];
    }

    public bool TryCollect(int cupNumber)
    {
        if (cupNumber < 1 || cupNumber > CupCount || collected[cupNumber - 1])
            return false;

        collected[cupNumber - 1] = true;
        CupCollected?.Invoke(cupNumber);
        return true;
    }

    public void PlayPickupSound(AudioClip clip, float volume)
    {
        if (clip == null) return;
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        audioSource.PlayOneShot(clip, Mathf.Clamp01(volume));
    }
}
