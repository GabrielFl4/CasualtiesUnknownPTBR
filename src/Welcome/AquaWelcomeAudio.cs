using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CasualtiesUnknownPTBR.Core;

namespace CasualtiesUnknownPTBR.Welcome
{
    // O som de saída continua tocando depois que a janela fecha.
    internal sealed class AquaWelcomeAudio : MonoBehaviour
    {
        private static readonly HashSet<string> Warnings =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private AudioSource? _source;
        private AudioClip? _openClip;
        private AudioClip? _closeClip;
        private bool _playedOpen;
        private bool _playedClose;

        public static AquaWelcomeAudio Create(Transform parent)
        {
            var host = new GameObject("Aqua Welcome Audio", typeof(AudioSource));
            host.transform.SetParent(parent, worldPositionStays: false);
            AquaWelcomeAudio audio = host.AddComponent<AquaWelcomeAudio>();
            audio._source = host.GetComponent<AudioSource>();
            audio._source.playOnAwake = false;
            audio._source.loop = false;
            audio._source.spatialBlend = 0f;
            audio._source.ignoreListenerPause = true;
            return audio;
        }

        public void Load()
        {
            _openClip = LoadClip(WelcomeContent.OpenAudioAsset, "open");
            _closeClip = LoadClip(WelcomeContent.CloseAudioAsset, "close");
            Plugin.Log?.LogInfo("[PTBR][Welcome] Audio open loaded=" + (_openClip != null));
            Plugin.Log?.LogInfo("[PTBR][Welcome] Audio close loaded=" + (_closeClip != null));
        }

        public void PlayOpen()
        {
            if (_playedOpen)
            {
                return;
            }
            _playedOpen = true;
            Play(_openClip, WelcomeMetrics.OpenSoundVolume);
        }

        public void PlayClose()
        {
            if (_playedClose)
            {
                return;
            }
            _playedClose = true;
            _source?.Stop();
            Play(_closeClip, WelcomeMetrics.CloseSoundVolume);
            StartCoroutine(ReleaseAfterClose());
        }

        private IEnumerator ReleaseAfterClose()
        {
            // Espero um quadro antes de consultar isPlaying pra dar tempo de o som começar.
            yield return null;
            while (_source != null && _source.isPlaying) yield return null;
            Destroy(gameObject);
        }

        private static AudioClip? LoadClip(string fileName, string role)
        {
            AudioClip? clip = null;
            try
            {
                var samples = MenuResources.Samples(fileName);
                clip = AudioClip.Create("Aqua Welcome " + role, samples.Length, 1, MenuResources.SampleRate, false);
                if (clip == null || !clip.SetData(samples, 0))
                    throw new InvalidOperationException("O Unity recusou o áudio do menu.");
                return clip;
            }
            catch (Exception exception)
            {
                if (clip != null) Destroy(clip);
                WarnOnce(role, "Audio " + role + " failed: " + exception.Message);
                return null;
            }
        }

        private void Play(AudioClip? clip, float volume)
        {
            if (clip != null && _source != null)
            {
                _source.PlayOneShot(clip, volume);
            }
        }

        private static void WarnOnce(string role, string message)
        {
            if (Warnings.Add(role))
            {
                Plugin.Log?.LogWarning("[PTBR][Welcome] " + message);
            }
        }

        private void OnDestroy()
        {
            if (_source != null)
            {
                _source.Stop();
            }
            if (_openClip != null)
            {
                Destroy(_openClip);
            }
            if (_closeClip != null)
            {
                Destroy(_closeClip);
            }
            _openClip = null;
            _closeClip = null;
        }
    }
}
