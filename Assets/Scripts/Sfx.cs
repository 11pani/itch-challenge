using UnityEngine;

// Little chiptune sounds made in code (no audio files needed).
public class Sfx : MonoBehaviour
{
    AudioSource src;
    AudioClip press, feed, play, sleep, creepy, stat, hatch, reveal, jingle, tick;
    const int Rate = 22050;

    void Awake()
    {
        src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false;
        press = Tone(new[] { 880f }, 0.05f, 0.25f);
        feed = Tone(new[] { 660f, 880f, 990f }, 0.07f, 0.25f);
        play = Tone(new[] { 523f, 659f, 784f, 1046f }, 0.06f, 0.25f);
        sleep = Tone(new[] { 523f, 440f, 349f }, 0.14f, 0.2f);
        creepy = Tone(new[] { 110f, 104f, 98f }, 0.22f, 0.3f, wobble: true);
        stat = Noise(0.35f, 0.18f);
        hatch = Tone(new[] { 392f, 523f, 659f, 784f, 1046f }, 0.07f, 0.25f);
        reveal = Tone(new[] { 196f, 185f, 175f, 165f }, 0.18f, 0.3f, wobble: true);
        jingle = Tone(new[] { 784f, 659f, 523f, 659f, 784f, 1046f }, 0.09f, 0.22f);
        tick = Tone(new[] { 1760f }, 0.02f, 0.12f);
    }

    public void Press() => src.PlayOneShot(press);
    public void Feed() => src.PlayOneShot(feed);
    public void Play() => src.PlayOneShot(play);
    public void Sleep() => src.PlayOneShot(sleep);
    public void Creepy() => src.PlayOneShot(creepy);
    public void Static() => src.PlayOneShot(stat);
    public void Hatch() => src.PlayOneShot(hatch);
    public void Reveal() => src.PlayOneShot(reveal);
    public void Jingle() => src.PlayOneShot(jingle);
    public void Tick() => src.PlayOneShot(tick);

    // jelly "boing" when you tap the egg: a soft sliding blip, 3 pitches picked at random
    AudioClip[] boing;
    public void Boing()
    {
        if (boing == null) boing = new[] { Slide(520f, 300f, 0.16f, 0.32f), Slide(600f, 340f, 0.15f, 0.3f), Slide(460f, 260f, 0.17f, 0.32f) };
        src.PlayOneShot(boing[Random.Range(0, boing.Length)]);
    }

    static AudioClip Slide(float from, float to, float len, float vol)
    {
        int count = Mathf.CeilToInt(len * Rate);
        float[] data = new float[count];
        float phase = 0;
        for (int i = 0; i < count; i++)
        {
            float k = i / (float)count;
            float f = Mathf.Lerp(from, to, Mathf.Sqrt(k)) * (1f + 0.06f * Mathf.Sin(k * 60f));   // wobbly like jelly
            phase += f / Rate;
            float tri = 1f - 4f * Mathf.Abs(Mathf.Repeat(phase, 1f) - 0.5f);                    // soft triangle wave
            float env = Mathf.Min(1f, i / (Rate * 0.005f)) * (1f - k) * (1f - k);
            data[i] = tri * vol * env;
        }
        var clip = AudioClip.Create("boing", count, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip Tone(float[] notes, float noteLen, float vol, bool wobble = false)
    {
        int per = Mathf.CeilToInt(noteLen * Rate);
        float[] data = new float[per * notes.Length];
        for (int n = 0; n < notes.Length; n++)
            for (int i = 0; i < per; i++)
            {
                float t = i / (float)Rate;
                float f = notes[n] * (wobble ? 1f + 0.04f * Mathf.Sin(t * 40f) : 1f);
                float sq = Mathf.Sin(2 * Mathf.PI * f * t) > 0 ? 1f : -1f;
                float env = 1f - i / (float)per;
                data[n * per + i] = sq * vol * env * 0.6f;
            }
        var clip = AudioClip.Create("tone", data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip Noise(float len, float vol)
    {
        int count = Mathf.CeilToInt(len * Rate);
        float[] data = new float[count];
        var rng = new System.Random(7);
        for (int i = 0; i < count; i++) data[i] = ((float)rng.NextDouble() * 2 - 1) * vol * (1f - i / (float)count);
        var clip = AudioClip.Create("noise", count, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
