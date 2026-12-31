using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class SoundEffectManager : MonoBehaviour
{
    private static SoundEffectManager instance;

    private static AudioSource audioSource;
    private static AudioSource voiceAudioSource;
    private static SoundEffectLibrary soundEffectLibrary;
    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            AudioSource[] audioSources = GetComponents<AudioSource>();
            audioSource = audioSources[0];
            voiceAudioSource = audioSources[1];  
            soundEffectLibrary = GetComponent<SoundEffectLibrary>();
            //DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public static void Play(string name)
    {
        AudioClip audioClip = soundEffectLibrary.GetRandomClip(name);
        if (audioClip != null)
        {
            audioSource.volume = LittlePrince.UI.GameSettings.SfxVolume;
            audioSource.PlayOneShot(audioClip);
        }
    }

    public static void PlayVoice(AudioClip audioClip, float pitch = 1.0f)
{
    if (voiceAudioSource == null)
        return;

    if (audioClip == null)
        return;

    voiceAudioSource.pitch = pitch;
    voiceAudioSource.volume = LittlePrince.UI.GameSettings.SfxVolume;
    voiceAudioSource.PlayOneShot(audioClip);
}
    public static void PlaySound(AudioClip audioClip, float pitch = 1f)
{
    if (audioSource == null)
        return;

    if (audioClip == null)
        return;

    audioSource.pitch = pitch;
    audioSource.volume = LittlePrince.UI.GameSettings.SfxVolume;
    audioSource.PlayOneShot(audioClip);
}
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    private static void SetVolume(float volume)
    {
         audioSource.volume = volume;
    voiceAudioSource.volume = volume;
    }
}
