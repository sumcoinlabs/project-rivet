// Self-contained procedural SFX. No external audio files.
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
            source.spatialBlend = 0f;
            flap = Build("flap", Flap);
            launch = Build("launch", Launch);
            bounce = Build("bounce", Bounce);
            spring = Build("spring", Spring);
            bumper = Build("bumper", Bumper);
            click = Build("click", Click);
            gate = Build("gate", Gate);
            coin = Build("coin", Coin);
            plug = Build("plug", Plug);
            victory = Build("victory", Victory);
            fail = Build("fail", Fail);
            ui = Build("ui", Ui);
            SetMuted(SaveData.Muted);
        }

        public void SetMuted(bool value)
        {
            muted = value;
            if (source != null) source.mute = value;
        }

        public void PlayFlap() => Play(flap, 0.55f);
        public void PlayLaunch() => Play(launch, 0.62f);
        public void PlayBounce() => Play(bounce, 0.5f);
        public void PlaySpring() => Play(spring, 0.7f);
        public void PlayBumper() => Play(bumper, 0.62f);
        public void PlayClick() => Play(click, 0.55f);
        public void PlayGate() => Play(gate, 0.6f);
        public void PlayCoin() => Play(coin, 0.58f);
        public void PlayPlug() => Play(plug, 0.7f);
        public void PlayVictory() => Play(victory, 0.72f);
        public void PlayFail() => Play(fail, 0.6f);
        public void PlayUi() => Play(ui, 0.4f);

        private void Play(AudioClip clip, float volume)
        {
            if (muted || clip == null || source == null) return;
            source.PlayOneShot(clip, volume);
        }

        private static AudioClip Build(string name, System.Func<float, float, float> wave)
        {
            const int hz = 22050;
            float duration = name == "victory" ? 1.15f : name == "launch" ? 0.38f : 0.28f;
            if (name == "fail") duration = 0.42f;
            if (name == "plug") duration = 0.55f;
            int samples = Mathf.CeilToInt(hz * duration);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)hz;
                float env = Mathf.Clamp01(1f - t / duration);
                data[i] = Mathf.Clamp(wave(t, duration) * env, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, hz, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float Flap(float t, float d)
        {
            float whoosh = (Mathf.PerlinNoise(t * 38f, 0.2f) * 2f - 1f) * 0.35f;
            float hydraulic = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(180f, 90f, t / d) * t) * 0.45f;
            return whoosh + hydraulic;
        }

        private static float Launch(float t, float d)
        {
            float whir = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(140f, 420f, t / d) * t) * 0.5f;
            float grit = (Mathf.PerlinNoise(t * 50f, 1.7f) * 2f - 1f) * 0.18f;
            return whir + grit;
        }

        private static float Bounce(float t, float d)
        {
            return Mathf.Sin(2f * Mathf.PI * 140f * t) * Mathf.Exp(-t * 14f) * 0.8f;
        }

        private static float Spring(float t, float d)
        {
            float f = Mathf.Lerp(220f, 640f, t / d);
            return Mathf.Sin(2f * Mathf.PI * f * t) * 0.62f;
        }

        private static float Bumper(float t, float d)
        {
            return Mathf.Sin(2f * Mathf.PI * 880f * t) * Mathf.Exp(-t * 10f) * 0.55f
                   + Mathf.Sin(2f * Mathf.PI * 1320f * t) * 0.2f;
        }

        private static float Click(float t, float d)
        {
            return Mathf.Sin(2f * Mathf.PI * 980f * t) * Mathf.Exp(-t * 28f) * 0.7f;
        }

        private static float Gate(float t, float d)
        {
            float a = Mathf.Sin(2f * Mathf.PI * 523f * t);
            float b = Mathf.Sin(2f * Mathf.PI * 784f * t);
            return (a + b) * 0.28f;
        }

        private static float Coin(float t, float d)
        {
            float f = t < 0.08f ? 988f : 1318f;
            return Mathf.Sin(2f * Mathf.PI * f * t) * 0.5f;
        }

        private static float Plug(float t, float d)
        {
            float zap = (Mathf.PerlinNoise(t * 70f, 3.1f) * 2f - 1f) * 0.25f;
            float hum = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(90f, 240f, t / d) * t) * 0.45f;
            return zap + hum;
        }

        private static float Victory(float t, float d)
        {
            float[] notes = { 523f, 659f, 784f, 1046f };
            int i = Mathf.Clamp(Mathf.FloorToInt(t / 0.22f), 0, notes.Length - 1);
            return Mathf.Sin(2f * Mathf.PI * notes[i] * t) * 0.42f;
        }

        private static float Fail(float t, float d)
        {
            return Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(180f, 70f, t / d) * t) * 0.55f;
        }

        private static float Ui(float t, float d)
        {
            return Mathf.Sin(2f * Mathf.PI * 660f * t) * Mathf.Exp(-t * 18f) * 0.4f;
        }
    }
}
