using UnityEngine;

namespace SudosPseudoScience
{
	// "Play a sound for new science": a short two-note chime, made in code so there's no sound file to ship. Played at the
	// game's interface volume, at most once every GAP seconds however much science comes in.
	public static class Chime
	{
		const int RATE = 44100;
		const float GAP = 5f;

		static AudioClip clip;
		static float last = -1000f;

		public static void Play(AudioSource source)
		{
			if (!Settings.Sound || source == null || Time.unscaledTime - last < GAP)
				return;
			last = Time.unscaledTime;
			if (clip == null)
				clip = Make();
			source.PlayOneShot(clip, Mathf.Clamp01(GameSettings.UI_VOLUME) * 0.8f);
		}

		static AudioClip Make()
		{
			float[] wave = new float[(int)(RATE * 0.7f)];
			Ring(wave, 0f, 1318.5f);    // E6
			Ring(wave, 0.11f, 1975.5f); // B6
			AudioClip c = AudioClip.Create("SudosPseudoScienceChime", wave.Length, 1, RATE, false);
			c.SetData(wave, 0);
			c.hideFlags = HideFlags.DontUnloadUnusedAsset;
			return c;
		}

		// One bell-like note: a quick start, a soft ring dying away, and a little of its higher partials for shine.
		static void Ring(float[] wave, float start, float pitch)
		{
			int from = (int)(start * RATE);
			for (int i = 0; from + i < wave.Length; i++)
			{
				float t = (float)i / RATE;
				float swell = Mathf.Min(1f, t / 0.003f) * Mathf.Exp(-t * 7f);
				float tone = Mathf.Sin(2f * Mathf.PI * pitch * t)
					+ 0.3f * Mathf.Sin(2f * Mathf.PI * pitch * 2.01f * t) * Mathf.Exp(-t * 6f)
					+ 0.12f * Mathf.Sin(2f * Mathf.PI * pitch * 3.02f * t) * Mathf.Exp(-t * 10f);
				wave[from + i] += tone * swell * 0.2f;
			}
		}
	}
}
