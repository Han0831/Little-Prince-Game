using System.Collections;
using TMPro;
using UnityEngine;

namespace LittlePrince.Level01
{
    public class Level01Music : MonoBehaviour
    {
        public AudioClip[] tracks;
        public AudioSource first, second;
        public Level01Session session;
        public TextMeshProUGUI credits;
        public float volume = .16f;
        public float fadeDuration = 4f;
        float Level => volume*LittlePrince.UI.GameSettings.BgmVolume;

        IEnumerator Start()
        {
            AudioListener.volume=Mathf.Clamp01(PlayerPrefs.GetFloat("littlePrince.volume",1f));
            var current=first;var next=second;
            int index=0;
            current.clip=tracks[index];current.volume=0;current.Play();
            for(float elapsed=0;elapsed<fadeDuration;elapsed+=Time.unscaledDeltaTime)
            {
                current.volume=Level*Mathf.Clamp01(elapsed/fadeDuration);
                yield return null;
            }
            current.volume=Level;
            while(true)
            {
                while(AudioListener.pause || (current.isPlaying && current.time<current.clip.length-fadeDuration)){current.volume=Level;yield return null;}
                index=(index+1)%tracks.Length;
                next.clip=tracks[index];next.volume=0;next.Play();
                for(float elapsed=0;elapsed<fadeDuration;elapsed+=Time.unscaledDeltaTime)
                {
                    float blend=Mathf.Clamp01(elapsed/fadeDuration)*Mathf.PI*.5f;
                    current.volume=Level*Mathf.Cos(blend);next.volume=Level*Mathf.Sin(blend);
                    yield return null;
                }
                current.Stop();current.volume=0;next.volume=Level;
                var previous=current;current=next;next=previous;
            }
        }
        void Update()
        {
            if(credits.gameObject.activeSelf!=session.Ending)credits.gameObject.SetActive(session.Ending);
        }
        void OnDisable()
        {
            StopAllCoroutines();
            first.Stop();second.Stop();
        }
    }
}
