using System;
using System.Collections.Generic;
using UnityEngine;

namespace DiceBingo.Prototype
{
    internal sealed class DiceBingoPixelKit : IDisposable
    {
        private readonly List<Texture2D> _textures = new();
        private readonly List<Sprite> _sprites = new();
        private readonly List<AudioClip> _clips = new();
        private readonly AudioSource _audioSource;

        public Font Font { get; }
        public bool IsKorean { get; }
        public Texture2D VortexTex { get; }
        public Texture2D CrtTex { get; }
        public Texture2D FeltPatternTex { get; }
        public Sprite WhiteSprite { get; }
        public Sprite PipSprite { get; }
        public Sprite DashedFrameSprite { get; }

        public bool SfxEnabled { get; set; } = true;

        private readonly AudioClip _clickClip;
        private readonly AudioClip _holdOnClip;
        private readonly AudioClip _holdOffClip;
        private readonly AudioClip _shakeClip;
        private readonly AudioClip _stampClip;
        private readonly AudioClip _coinClip;
        private readonly AudioClip _clearClip;
        private readonly AudioClip _failClip;
        private readonly AudioClip[] _bingoStepClips = new AudioClip[8];

        public DiceBingoPixelKit(GameObject hostObj)
        {
            string fontName = FindBestFont();
            IsKorean = fontName != null;
            Font = IsKorean
                ? Font.CreateDynamicFontFromOSFont(fontName, 24)
                : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            VortexTex = Track(BuildVortexTexture(320, 180));
            CrtTex = Track(BuildCrtTexture(360, 270));
            FeltPatternTex = Track(BuildFeltPatternTexture(128, 128));

            Texture2D whiteTex = Track(BuildSolidTexture(4, 4, Color.white));
            WhiteSprite = Track(Sprite.Create(whiteTex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f));

            Texture2D pipTex = Track(BuildPipTexture(8));
            PipSprite = Track(Sprite.Create(pipTex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 100f));

            Texture2D dashTex = Track(BuildDashedFrameTexture(24, 2));
            DashedFrameSprite = Track(Sprite.Create(dashTex, new Rect(0, 0, 24, 24), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(6, 6, 6, 6)));

            _audioSource = hostObj.AddComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            _audioSource.spatialBlend = 0f;
            _audioSource.volume = 0.52f;

            _clickClip = Track(MakeToneClip("Click", 0.042f, 620f, 840f, 0.28f, true));
            _holdOnClip = Track(MakeToneClip("HoldOn", 0.055f, 440f, 680f, 0.34f, true));
            _holdOffClip = Track(MakeToneClip("HoldOff", 0.055f, 560f, 360f, 0.30f, true));
            _shakeClip = Track(MakeNoiseTickClip("Shake", 0.038f, 0.24f));
            _stampClip = Track(MakeChordClip("Stamp", 0.12f, new[] { 330f, 495f, 660f }, 0.38f));
            _coinClip = Track(MakeTwoStepClip("Coin", 0.13f, 987.77f, 1318.5f, 0.34f));
            _clearClip = Track(MakeArpeggioClip("Clear", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.085f, 0.38f));
            _failClip = Track(MakeArpeggioClip("Fail", new[] { 349.23f, 311.13f, 277.18f, 233.08f }, 0.11f, 0.35f));

            int[] semitones = { 0, 2, 4, 7, 9, 12, 14, 16 };
            for (int i = 0; i < _bingoStepClips.Length; i++)
            {
                float freq = 440f * Mathf.Pow(2f, semitones[i] / 12f);
                _bingoStepClips[i] = Track(MakeChordClip($"Bingo_{i}", 0.14f, new[] { freq, freq * 1.5f }, 0.42f));
            }
        }

        public void PlayClick() => Play(_clickClip, 0.7f);
        public void PlayHold(bool held) => Play(held ? _holdOnClip : _holdOffClip, 0.85f);
        public void PlayShake() => Play(_shakeClip, 0.75f);
        public void PlayStamp() => Play(_stampClip, 0.9f);
        public void PlayCoin() => Play(_coinClip, 0.85f);
        public void PlayClear() => Play(_clearClip, 0.95f);
        public void PlayFail() => Play(_failClip, 0.9f);

        public void PlayBingoStep(int step)
        {
            int idx = Mathf.Clamp(step, 0, _bingoStepClips.Length - 1);
            Play(_bingoStepClips[idx], 0.95f);
        }

        private void Play(AudioClip clip, float volumeScale)
        {
            if (SfxEnabled && _audioSource != null && clip != null)
            {
                _audioSource.PlayOneShot(clip, volumeScale);
            }
        }

        public void Dispose()
        {
            foreach (Sprite s in _sprites)
            {
                if (s != null) UnityEngine.Object.Destroy(s);
            }
            foreach (Texture2D t in _textures)
            {
                if (t != null) UnityEngine.Object.Destroy(t);
            }
            foreach (AudioClip c in _clips)
            {
                if (c != null) UnityEngine.Object.Destroy(c);
            }
            if (IsKorean && Font != null)
            {
                UnityEngine.Object.Destroy(Font);
            }
        }

        private Texture2D Track(Texture2D tex)
        {
            _textures.Add(tex);
            return tex;
        }

        private Sprite Track(Sprite sprite)
        {
            _sprites.Add(sprite);
            return sprite;
        }

        private AudioClip Track(AudioClip clip)
        {
            _clips.Add(clip);
            return clip;
        }

        private static string FindBestFont()
        {
            string[] installed = Font.GetOSInstalledFontNames();
            string[] preferred =
            {
                "Galmuri11", "Galmuri9", "DungGeunMo", "둥근모꼴", "Neo둥근모", "PF스타더스트",
                "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Noto Sans KR", "NanumGothic"
            };
            foreach (string family in preferred)
            {
                string match = Array.Find(installed, n => string.Equals(n, family, StringComparison.OrdinalIgnoreCase));
                if (match != null) return match;
            }
            return null;
        }

        private static Texture2D BuildSolidTexture(int w, int h, Color color)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[w * h];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
            tex.SetPixels(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildPipTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool corner = (x == 0 || x == size - 1) && (y == 0 || y == size - 1);
                    pixels[y * size + x] = corner ? new Color32(255, 255, 255, 0) : new Color32(255, 255, 255, 255);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildDashedFrameTexture(int size, int thickness)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool onBorder = x < thickness || x >= size - thickness || y < thickness || y >= size - thickness;
                    int phase = ((x + y) / 3) % 2;
                    pixels[y * size + x] = (onBorder && phase == 0)
                        ? new Color32(255, 255, 255, 255)
                        : new Color32(255, 255, 255, 0);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        // Balatro-inspired dithered Midnight Indigo Vortex texture (Point filtered & tileable)
        private static Texture2D BuildVortexTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "Midnight Vortex",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };

            int[,] bayer =
            {
                { 0, 8, 2, 10 },
                { 12, 4, 14, 6 },
                { 3, 11, 1, 9 },
                { 15, 7, 13, 5 }
            };

            Color c0 = new Color32(10, 13, 32, 255);
            Color c1 = new Color32(15, 19, 46, 255);
            Color c2 = new Color32(22, 29, 68, 255);
            Color c3 = new Color32(33, 38, 92, 255);
            Color cRose = new Color32(42, 20, 56, 255);

            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float ny = (y / (float)h) * Mathf.PI * 2f;
                for (int x = 0; x < w; x++)
                {
                    float nx = (x / (float)w) * Mathf.PI * 2f;
                    float wave1 = Mathf.Sin(nx * 2f + Mathf.Cos(ny * 2f) * 1.4f);
                    float wave2 = Mathf.Cos(ny * 3f - Mathf.Sin(nx * 2f) * 1.2f);
                    float swirl = (wave1 + wave2) * 0.25f + 0.5f;
                    float threshold = bayer[x & 3, y & 3] / 16f;
                    float q = swirl + (threshold - 0.5f) * 0.22f;

                    Color col;
                    if (q < 0.30f) col = c0;
                    else if (q < 0.54f) col = c1;
                    else if (q < 0.76f) col = c2;
                    else col = ((x + y) % 7 == 0) ? cRose : c3;

                    pixels[y * w + x] = col;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildCrtTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "CRT Scanlines",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                bool scanline = (y % 3) == 0;
                float vy = (y / (float)(h - 1)) * 2f - 1f;
                for (int x = 0; x < w; x++)
                {
                    float vx = (x / (float)(w - 1)) * 2f - 1f;
                    float dist = Mathf.Sqrt(vx * vx * 0.85f + vy * vy * 0.85f);
                    float vig = Mathf.Clamp01((dist - 0.62f) * 0.95f);
                    float alpha = (scanline ? 0.17f : 0.0f) + vig * 0.38f;
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 255f), 0, 210);
                    pixels[y * w + x] = new Color32(4, 5, 15, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildFeltPatternTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "Indigo Felt",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat
            };
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool speck = ((x * 7 + y * 13) % 11) == 0;
                    bool check = ((x + y) & 1) == 0;
                    Color32 col = speck
                        ? new Color32(34, 46, 112, 255)
                        : check
                            ? new Color32(23, 31, 78, 255)
                            : new Color32(20, 27, 70, 255);
                    pixels[y * w + x] = col;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        // ---------- PROCEDURAL RETRO AUDIO CLIPS ----------
        private static AudioClip MakeToneClip(string name, float duration, float freqStart, float freqEnd, float amp, bool square)
        {
            const int rate = 44100;
            int samples = Mathf.Max(64, Mathf.RoundToInt(rate * duration));
            var data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float freq = Mathf.Lerp(freqStart, freqEnd, t);
                phase += freq / rate;
                float env = (1f - t) * (1f - t);
                float wave = square
                    ? (Mathf.Sin(phase * Mathf.PI * 2f) >= 0f ? 0.7f : -0.7f)
                    : Mathf.Sin(phase * Mathf.PI * 2f);
                data[i] = wave * env * amp;
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeNoiseTickClip(string name, float duration, float amp)
        {
            const int rate = 44100;
            int samples = Mathf.Max(64, Mathf.RoundToInt(rate * duration));
            var data = new float[samples];
            uint seed = 2463534242u;
            float held = 0f;
            for (int i = 0; i < samples; i++)
            {
                if ((i % 14) == 0)
                {
                    seed ^= seed << 13;
                    seed ^= seed >> 17;
                    seed ^= seed << 5;
                    held = ((seed & 1023u) / 511.5f) - 1f;
                }
                float t = i / (float)samples;
                data[i] = held * (1f - t) * amp;
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeChordClip(string name, float duration, float[] freqs, float amp)
        {
            const int rate = 44100;
            int samples = Mathf.Max(64, Mathf.RoundToInt(rate * duration));
            var data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float time = i / (float)rate;
                float env = Mathf.Sin(Mathf.Min(1f, t * 14f) * Mathf.PI * 0.5f) * (1f - t);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    float s = Mathf.Sin(time * freqs[f] * Mathf.PI * 2f);
                    // Quantize wave slightly for 8-bit CRT warmth
                    sum += Mathf.Round(s * 5f) / 5f;
                }
                data[i] = (sum / freqs.Length) * env * amp;
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeTwoStepClip(string name, float duration, float f1, float f2, float amp)
        {
            const int rate = 44100;
            int samples = Mathf.Max(64, Mathf.RoundToInt(rate * duration));
            var data = new float[samples];
            int split = samples / 3;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)samples;
                float freq = i < split ? f1 : f2;
                float time = i / (float)rate;
                float env = (1f - t);
                float s = Mathf.Sin(time * freq * Mathf.PI * 2f);
                data[i] = (Mathf.Round(s * 4f) / 4f) * env * amp;
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeArpeggioClip(string name, float[] notes, float noteDur, float amp)
        {
            const int rate = 44100;
            int perNote = Mathf.Max(64, Mathf.RoundToInt(rate * noteDur));
            int total = perNote * notes.Length;
            var data = new float[total];
            for (int n = 0; n < notes.Length; n++)
            {
                float freq = notes[n];
                for (int i = 0; i < perNote; i++)
                {
                    float localT = i / (float)perNote;
                    float time = i / (float)rate;
                    float env = (1f - localT * 0.78f);
                    float s = Mathf.Sin(time * freq * Mathf.PI * 2f);
                    data[n * perNote + i] = (Mathf.Round(s * 4f) / 4f) * env * amp;
                }
            }
            AudioClip clip = AudioClip.Create(name, total, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
