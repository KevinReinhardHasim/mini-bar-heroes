using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>
    /// Desain suara Mini Bar Heroes (bagian 3.1.2.5 dokumen skripsi).
    ///
    /// Terdapat dua elemen dengan pengatur volume terpisah pada layar Settings:
    ///   1. Background Music (BGM) bernuansa lo-fi fantasy dengan tempo santai.
    ///   2. Battle Effects (SFX) bernuansa fantasi retro: sabetan pedang,
    ///      desing anak panah, dan ledakan aura magis.
    ///
    /// Seluruh bunyi dibangkitkan secara prosedural agar permainan dapat
    /// langsung dijalankan tanpa aset audio eksternal. Bila berkas audio asli
    /// tersedia, letakkan pada Assets/Resources/Audio dengan nama yang sama
    /// (sword, arrow, magic, explosion, buff, hit, shot, coin, click, bgm)
    /// dan berkas tersebut otomatis dipakai.
    /// </summary>
    public static class AudioManager
    {
        const int SampleRate = 44100;
        const int VoiceCount = 10;

        static AudioSource[] _voices;
        static AudioSource   _music;
        static int           _next;
        static GameSettings  _settings = new GameSettings();
        static bool          _ready;

        static AudioClip _sword, _arrow, _magic, _explosion, _buff, _hit, _shot, _coin, _click, _bgm;
        static AudioClip _skill, _enemyDown, _heroDown, _chest, _levelUp;

        // ============================================================
        //  Penyiapan
        // ============================================================
        public static void Init(Transform parent, GameSettings settings)
        {
            _settings = settings ?? new GameSettings();
            if (_ready) { ApplySettings(); return; }

            bool madeRoot;
            GameObject root = SceneTree.Acquire(parent, "Audio", out madeRoot);
            root.transform.SetParent(parent, false);

            _voices = new AudioSource[VoiceCount];
            for (int i = 0; i < VoiceCount; i++)
            {
                bool madeVoice;
                GameObject go = SceneTree.Acquire(root.transform, "Voice" + i, out madeVoice);
                go.transform.SetParent(root.transform, false);
                AudioSource a = SceneTree.Comp<AudioSource>(go);
                a.playOnAwake = false;
                a.spatialBlend = 0f;
                _voices[i] = a;
            }

            bool madeMusic;
            GameObject musicGo = SceneTree.Acquire(root.transform, "Music", out madeMusic);
            musicGo.transform.SetParent(root.transform, false);
            _music = SceneTree.Comp<AudioSource>(musicGo);
            _music.playOnAwake = false;
            _music.loop = true;
            _music.spatialBlend = 0f;

            BuildClips();
            _ready = true;

            ApplySettings();
            if (_bgm != null)
            {
                _music.clip = _bgm;
                _music.Play();
            }
        }

        public static void ApplySettings()
        {
            if (!_ready) return;
            if (_music != null) _music.volume = BgmVolume;
        }

        static float MasterFactor { get { return _settings.generalVolume * _settings.masterVolume; } }
        static float BgmVolume    { get { return Mathf.Clamp01(MasterFactor * _settings.bgmVolume); } }
        static float SfxVolume    { get { return Mathf.Clamp01(MasterFactor * _settings.sfxVolume); } }
        static float UiVolume     { get { return Mathf.Clamp01(MasterFactor * _settings.uiVolume); } }

        // ============================================================
        //  Pemutaran
        // ============================================================
        /// <summary>Bunyi tombol antarmuka, memakai penggeser UI Sound Effects.</summary>
        static void PlayUi(AudioClip clip, float volumeScale)
        {
            if (!_ready || clip == null) return;
            float v = UiVolume * volumeScale;
            if (v <= 0.001f) return;

            AudioSource a = _voices[_next];
            _next = (_next + 1) % VoiceCount;
            a.pitch  = 1f;
            a.volume = v;
            a.clip   = clip;
            a.Play();
        }

        static void Play(AudioClip clip, float volumeScale, float pitchJitter)
        {
            if (!_ready || clip == null) return;
            float v = SfxVolume * volumeScale;
            if (v <= 0.001f) return;

            AudioSource a = _voices[_next];
            _next = (_next + 1) % VoiceCount;
            a.pitch  = 1f + Random.Range(-pitchJitter, pitchJitter);
            a.volume = v;
            a.clip   = clip;
            a.Play();
        }

        public static void PlaySword()     { Play(_sword,     0.55f, 0.10f); }
        public static void PlayArrow()     { Play(_arrow,     0.40f, 0.12f); }
        public static void PlayMagic()     { Play(_magic,     0.45f, 0.08f); }
        public static void PlayExplosion() { Play(_explosion, 0.85f, 0.05f); }
        public static void PlayBuff()      { Play(_buff,      0.55f, 0.03f); }
        public static void PlayEnemyHit()  { Play(_hit,       0.45f, 0.12f); }
        public static void PlayEnemyShot() { Play(_shot,      0.35f, 0.12f); }
        public static void PlayCoin()      { Play(_coin,      0.35f, 0.06f); }
        public static void PlayClick()     { PlayUi(_click,   0.50f); }
        public static void PlaySkill()     { Play(_skill,     0.50f, 0.04f); }
        public static void PlayEnemyDown() { Play(_enemyDown, 0.40f, 0.14f); }
        public static void PlayHeroDown()  { Play(_heroDown,  0.65f, 0.04f); }
        public static void PlayChest()     { Play(_chest,     0.60f, 0.05f); }
        public static void PlayLevelUp()   { Play(_levelUp,   0.65f, 0.02f); }

        // ============================================================
        //  Pembangkitan bunyi
        // ============================================================
        static AudioClip Build(string name, float seconds, System.Func<float, float, float> wave)
        {
            AudioClip fromDisk = Resources.Load<AudioClip>("Audio/" + name);
            if (fromDisk != null) return fromDisk;

            int n = Mathf.Max(16, Mathf.RoundToInt(seconds * SampleRate));
            float[] data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                float k = i / (float)(n - 1);
                data[i] = Mathf.Clamp(wave(t, k), -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Noise() { return Random.value * 2f - 1f; }
        static float Sine(float t, float freq) { return Mathf.Sin(2f * Mathf.PI * freq * t); }

        static void BuildClips()
        {
            // Sabetan pedang: derau logam dengan peluruhan cepat.
            _sword = Build("sword", 0.20f, delegate (float t, float k)
            {
                float env = Mathf.Exp(-14f * k);
                return (Noise() * 0.5f + Sine(t, 1800f) * 0.5f) * env;
            });

            // Desing anak panah: sapuan frekuensi turun.
            _arrow = Build("arrow", 0.22f, delegate (float t, float k)
            {
                float env = Mathf.Exp(-10f * k);
                float f = Mathf.Lerp(2400f, 700f, k);
                return (Sine(t, f) * 0.6f + Noise() * 0.25f) * env;
            });

            // Aura magis: akord lembut.
            _magic = Build("magic", 0.34f, delegate (float t, float k)
            {
                float env = Mathf.Exp(-7f * k);
                return (Sine(t, 523f) + Sine(t, 659f) * 0.7f + Sine(t, 784f) * 0.5f) * 0.30f * env;
            });

            // Ledakan bos: derau rendah dengan ekor panjang.
            _explosion = Build("explosion", 0.75f, delegate (float t, float k)
            {
                float env = Mathf.Exp(-4.5f * k);
                return (Noise() * 0.7f + Sine(t, Mathf.Lerp(120f, 45f, k)) * 0.6f) * env;
            });

            // Peningkatan: arpeggio naik.
            _buff = Build("buff", 0.45f, delegate (float t, float k)
            {
                float env = Mathf.Exp(-4f * k);
                float f = k < 0.33f ? 523f : (k < 0.66f ? 659f : 880f);
                return Sine(t, f) * 0.5f * env;
            });

            // Pukulan musuh: dentuman rendah.
            _hit = Build("hit", 0.16f, delegate (float t, float k)
            {
                float env = Mathf.Exp(-16f * k);
                return (Sine(t, Mathf.Lerp(320f, 120f, k)) * 0.8f + Noise() * 0.2f) * env;
            });

            // Tembakan musuh: bunyi pendek.
            _shot = Build("shot", 0.14f, delegate (float t, float k)
            {
                float env = Mathf.Exp(-18f * k);
                return (Sine(t, Mathf.Lerp(900f, 400f, k)) * 0.7f + Noise() * 0.2f) * env;
            });

            // Gold: denting cerah.
            _coin = Build("coin", 0.20f, delegate (float t, float k)
            {
                float env = Mathf.Exp(-9f * k);
                return (Sine(t, 1046f) * 0.6f + Sine(t, 1568f) * 0.35f) * env;
            });

            // Klik antarmuka.
            _click = Build("click", 0.06f, delegate (float t, float k)
            {
                float env = Mathf.Exp(-40f * k);
                return Sine(t, 1200f) * 0.5f * env;
            });

            // Skill dilepaskan: nada naik singkat sebagai penanda cooldown selesai.
            _skill = Build("skill", 0.26f, delegate (float t, float k)
            {
                float env = Mathf.Exp(-8f * k);
                float f = Mathf.Lerp(660f, 1320f, k);
                return Sine(t, f) * 0.45f * env;
            });

            // Musuh kalah: suara pecahan piksel pendek.
            _enemyDown = Build("enemydown", 0.18f, delegate (float t, float k)
            {
                float env = Mathf.Exp(-13f * k);
                float f = Mathf.Lerp(880f, 220f, k);
                return (Sine(t, f) * 0.5f + Noise() * 0.35f) * env;
            });

            // Pahlawan kalah: nada turun disertai efek statis.
            _heroDown = Build("herodown", 0.60f, delegate (float t, float k)
            {
                float env = Mathf.Exp(-4f * k);
                float f = Mathf.Lerp(520f, 120f, k);
                return (Sine(t, f) * 0.55f + Noise() * 0.20f) * env;
            });

            // Peti Harta diperoleh: denting koin dan tutup peti terbuka.
            _chest = Build("chest", 0.42f, delegate (float t, float k)
            {
                float env = Mathf.Exp(-5.5f * k);
                float bell = Sine(t, 1046f) * 0.35f + Sine(t, 1568f) * 0.22f;
                float lid  = k < 0.25f ? Noise() * 0.25f * (1f - k * 4f) : 0f;
                return (bell + lid) * env;
            });

            // Kenaikan Level: arpeggio naik tiga nada.
            _levelUp = Build("levelup", 0.62f, delegate (float t, float k)
            {
                float env = Mathf.Exp(-3.2f * k);
                float f = k < 0.33f ? 523f : (k < 0.66f ? 659f : 880f);
                return (Sine(t, f) * 0.45f + Sine(t, f * 2f) * 0.14f) * env;
            });

            // BGM lo-fi: arpeggio lembut 8 detik yang diulang mulus.
            _bgm = BuildBgm();
        }

        static AudioClip BuildBgm()
        {
            AudioClip fromDisk = Resources.Load<AudioClip>("Audio/bgm");
            if (fromDisk != null) return fromDisk;

            const float length = 8f;
            int n = Mathf.RoundToInt(length * SampleRate);
            float[] data = new float[n];

            // Progresi akord santai: Am - F - C - G (nuansa lo-fi fantasy).
            float[][] chords =
            {
                new[] { 220.00f, 261.63f, 329.63f },   // Am
                new[] { 174.61f, 220.00f, 261.63f },   // F
                new[] { 196.00f, 261.63f, 329.63f },   // C
                new[] { 196.00f, 246.94f, 293.66f }    // G
            };

            float noteLen = length / 16f;   // 16 not seperdelapan
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                int note = Mathf.Clamp(Mathf.FloorToInt(t / noteLen), 0, 15);
                float[] chord = chords[(note / 4) % chords.Length];
                float local = t - note * noteLen;
                float env = Mathf.Exp(-3.2f * local) * 0.5f;

                float arp = chord[note % chord.Length];
                float pad = chord[0] * 0.5f;

                float s = Sine(t, arp) * 0.35f * env
                        + Sine(t, arp * 2f) * 0.10f * env
                        + Sine(t, pad) * 0.10f;

                // Fade in / out singkat agar sambungan loop halus.
                float edge = Mathf.Min(t, length - t);
                if (edge < 0.05f) s *= Mathf.Clamp01(edge / 0.05f);

                data[i] = Mathf.Clamp(s, -1f, 1f) * 0.55f;
            }

            AudioClip clip = AudioClip.Create("bgm", n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
