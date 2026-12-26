// Studio-style EV SFX loaded from 44.1 kHz WAV assets. No chiptune synth.
using UnityEngine;

namespace ProjectRivet
{
    public sealed class RivetAudio : MonoBehaviour
    {
        public static RivetAudio Instance { get; private set; }

        private AudioSource source;
        private AudioClip flap, launch, bounce, spring, bumper, click, gate, coin, plug, victory, fail, ui;
        private bool muted;

        public bool Muted => muted;

        public void Boot()
        {
            Instance = this;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            flap = Load("flap");
            launch = Load("launch");
            bounce = Load("bounce");
            spring = Load("spring");
            bumper = Load("bumper");
            click = Load("click");
            gate = Load("gate");
            coin = Load("coin");
            plug = Load("plug");
            victory = Load("victory");
            fail = Load("fail");
            ui = Load("ui");
            SetMuted(SaveData.Muted);
        }

        public void SetMuted(bool value)
        {
            muted = value;
            if (source != null) source.mute = value;
        }

        public void PlayFlap() => Play(flap, 0.62f);
        public void PlayLaunch() => Play(launch, 0.66f);
        public void PlayBounce() => Play(bounce, 0.58f);
        public void PlaySpring() => Play(spring, 0.7f);
        public void PlayBumper() => Play(bumper, 0.64f);
        public void PlayClick() => Play(click, 0.55f);
        public void PlayGate() => Play(gate, 0.62f);
        public void PlayCoin() => Play(coin, 0.5f);
        public void PlayPlug() => Play(plug, 0.74f);
        public void PlayVictory() => Play(victory, 0.7f);
        public void PlayFail() => Play(fail, 0.6f);
        public void PlayUi() => Play(ui, 0.42f);
        public void PlayCheckpoint() => Play(gate, 0.68f);

        private readonly System.Collections.Generic.Dictionary<AudioClip, float> lastPlayed =
            new System.Collections.Generic.Dictionary<AudioClip, float>();

        private void Play(AudioClip clip, float volume)
        {
            if (muted || clip == null || source == null) return;
            float cooldown = 0.15f;
            if (clip == fail || clip == gate || clip == plug || clip == victory) cooldown = 0.6f;
            if (lastPlayed.TryGetValue(clip, out float last) && Time.unscaledTime - last < cooldown) return;
            lastPlayed[clip] = Time.unscaledTime;
            source.loop = false;
            source.PlayOneShot(clip, volume);
        }

        public void StopAll()
        {
            if (source != null) source.Stop();
        }

        private static AudioClip Load(string name)
        {
            AudioClip clip = Resources.Load<AudioClip>("RivetAudio/" + name);
            if (clip == null) Debug.LogWarning("Project Rivet audio missing: " + name);
            return clip;
        }
    }
}
