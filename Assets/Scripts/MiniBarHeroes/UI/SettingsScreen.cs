using UnityEngine;
using UnityEngine.UI;

namespace MiniBarHeroes
{
    /// <summary>
    /// Jendela Pengaturan pada jendela menu tegak: tiga tab lambang Umum,
    /// Suara, dan Lainnya, lalu daftar baris pengaturan yang masing-masing
    /// berupa kotak berisi nama di kiri dan kontrolnya di kanan.
    /// </summary>
    public class SettingsScreen : UIScreen
    {
        enum Tab { Umum, Suara, Lainnya }

        Tab _tab = Tab.Umum;
        Button[] _tabs;
        RectTransform[] _pages;

        Button _resetButton;
        Toggle _startupToggle;
        Toggle _pinToggle;
        Button[] _scaleButtons;
        Button[] _temaButtons;
        Slider _ketebalanSlider;
        Text   _ketebalanPct;
        Text   _scaleSizeLabel;
        Text   _pathLabel;
        bool   _resetArmed;

        static readonly string[] TabNames = { "Umum", "Suara", "Lainnya" };

        static readonly UiIcon[] TabIcons =
        { UiIcon.Umum, UiIcon.Suara, UiIcon.Lainnya };

        static readonly string[] TabInfo =
        {
            "Pengaturan umum game dan jendela.",
            "Volume musik dan efek suara.",
            "Tentang game, data simpanan, dan keluar."
        };

        // Tata letak, dalam satuan bidang rancangan 356 x 486.
        const float TabSize = 40f, TabGap = 8f, CardY = 50f;
        const float RowH = 44f, RowGap = 6f, Pad = 10f;

        float RowW { get { return BodyWidth - Pad * 2f; } }

        protected override void BuildBody()
        {
            float left = (BodyWidth - (TabNames.Length * TabSize + (TabNames.Length - 1) * TabGap)) * 0.5f;

            Sprite[] icons = new Sprite[TabIcons.Length];
            for (int i = 0; i < TabIcons.Length; i++) icons[i] = SpriteFactory.Ui(TabIcons[i]);

            _tabs = BuildIconTabs(Body, TabNames, icons, TabInfo, left, 0f, TabSize, TabGap,
                                  delegate (int i) { _tab = (Tab)i; Refresh(); });

            Image card = Section("PengaturanCard", 0f, CardY, BodyWidth, BodyHeight - CardY, null);

            _pages = new RectTransform[TabNames.Length];
            for (int i = 0; i < _pages.Length; i++)
            {
                _pages[i] = UIKit.NewRect(card.transform, "Page" + TabNames[i]);
                UIKit.Stretch(_pages[i], Pad, Pad, Pad, Pad);
            }

            BuildGeneral(_pages[0]);
            BuildAudio(_pages[1]);
            BuildOthers(_pages[2]);
        }

        // ============================================================
        //  Halaman
        // ============================================================
        void BuildGeneral(RectTransform page)
        {
            float y = 0f;

            Image startup = Row(page, "Jalankan saat Windows menyala", ref y, RowW - 60f);
            _startupToggle = UIKit.CheckBox(startup.transform, Profile.settings.launchAtStartup,
                delegate (bool on)
                {
                    Profile.settings.launchAtStartup = on;
                    string message;
                    bool ok = StartupRegistry.SetLaunchAtStartup(on, out message);
                    App.Toast(message, ok ? UITheme.Good : UITheme.Bad);
                    App.SaveNow();
                });
            UIKit.Place((RectTransform)_startupToggle.transform,
                        new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                        new Vector2(-14f, 0f), new Vector2(22f, 22f));

            // Skala tampilan: tiga tombol berdampingan, yang terpilih berwarna merah.
            const float SegW = 50f, SegH = 28f, SegGap = 4f;
            Image scaleRow = Row(page, "Ukuran Tampilan", ref y, RowW - 170f);
            _scaleButtons = new Button[GameConfig.DisplayScaleNames.Length];
            for (int i = 0; i < _scaleButtons.Length; i++)
            {
                int index = i;
                Button b = UIKit.TextButton(scaleRow.transform, GameConfig.DisplayScaleNames[i],
                                            UITheme.FontSmall,
                                            delegate { App.SetDisplayScale(index); Refresh(); });
                float right = 10f + (_scaleButtons.Length - 1 - i) * (SegW + SegGap);
                UIKit.Place((RectTransform)b.transform,
                            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                            new Vector2(-right, 0f), new Vector2(SegW, SegH));
                _scaleButtons[i] = b;
            }

            _scaleSizeLabel = UIKit.Label(page, "UkuranSkala", "", UITheme.FontTiny, UITheme.TextFaint);
            UIKit.TopLeft(_scaleSizeLabel, 2f, y - RowGap + 4f, RowW - 4f, 18f);
            y += 18f;

            // Pin: selalu di atas jendela lain.
            Image pinRow = Row(page, "Selalu di atas jendela lain", ref y, RowW - 60f);
            _pinToggle = UIKit.CheckBox(pinRow.transform, Profile.settings.alwaysOnTop,
                delegate (bool on) { App.SetAlwaysOnTop(on); });
            UIKit.Place((RectTransform)_pinToggle.transform,
                        new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                        new Vector2(-14f, 0f), new Vector2(22f, 22f));

            // Tema panel menu (2026-12-02): Klasik, atau Hijau GameDev setelah
            // Mr Rius dikalahkan. Baris ini disisipkan sebelum keterangan, jadi
            // keterangannya ikut turun satu baris.
            float yLama = y + 6f;
            Image temaRow = Row(page, "Tema tampilan", ref y, RowW - 170f);
            _temaButtons = new Button[GameConfig.NamaTema.Length];
            for (int i = 0; i < _temaButtons.Length; i++)
            {
                int index = i;
                Button b = UIKit.TextButton(temaRow.transform, GameConfig.NamaTema[i].ToUpperInvariant(),
                                            UITheme.FontSmall, delegate { App.GantiTema(index); Refresh(); });
                float right = 10f + (_temaButtons.Length - 1 - i) * 80f;
                UIKit.Place((RectTransform)b.transform,
                            new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                            new Vector2(-right, 0f), new Vector2(76f, 28f));
                _temaButtons[i] = b;
            }

            // Ketebalan game (2026-12-02): menipiskan arena saja, 20% sampai
            // 100%. Baris ini juga disisipkan sebelum keterangan, jadi
            // keterangan yang tersimpan di scene ikut turun satu baris lagi.
            float yTema = y + 6f;
            _ketebalanSlider = SliderRow(page, "Ketebalan game", Profile.settings.ketebalanArena, ref y,
                                         delegate (float v) { App.AturKetebalan(v); }, out _ketebalanPct);
            _ketebalanSlider.minValue = GameConfig.KetebalanMinimum;
            _ketebalanSlider.maxValue = 1f;
            _ketebalanSlider.SetValueWithoutNotify(GameConfig.RapikanKetebalan(Profile.settings.ketebalanArena));
            HoverInfo.Attach(_ketebalanSlider.transform.parent.gameObject, "Ketebalan game", UITheme.Gold,
                             "Geser ke kiri agar arena makin tipis sehingga layar di belakangnya terlihat. " +
                             "Jendela menu tetap pekat dan langit selalu tembus. Paling tipis 20%.");

            y += 6f;
            Text note = UIKit.WrapLabel(page,
                 "Geser game dengan menyeret arena di bagian bawah, dan posisinya akan diingat. " +
                 "Area di luar arena dan menu bisa diklik tembus, jadi aplikasi lain tetap bisa dipakai.",
                 UITheme.FontSmall, UITheme.TextDim);
            UIKit.MoveTopLeft(note, new Rect(2f, yLama, RowW - 4f, 110f), 2f, yTema, RowW - 4f, 110f);
            UIKit.MoveTopLeft(note, new Rect(2f, yTema, RowW - 4f, 110f), 2f, y, RowW - 4f, 110f);
            y += 116f;
        }

        void BuildAudio(RectTransform page)
        {
            float y = 0f;
            GameSettings s = Profile.settings;

            SliderRow(page, "Volume Utama", s.masterVolume, ref y, delegate (float v)
            {
                Profile.settings.masterVolume = v;
                App.ApplySettings();
            });

            SliderRow(page, "Musik Latar", s.bgmVolume, ref y, delegate (float v)
            {
                Profile.settings.bgmVolume = v;
                App.ApplySettings();
            });

            SliderRow(page, "Suara Pertarungan", s.sfxVolume, ref y, delegate (float v)
            {
                Profile.settings.sfxVolume = v;
                App.ApplySettings();
                AudioManager.PlaySword();
            });

            SliderRow(page, "Suara Tombol dan Menu", s.uiVolume, ref y, delegate (float v)
            {
                Profile.settings.uiVolume = v;
                App.ApplySettings();
            });

            SliderRow(page, "Volume Umum", s.generalVolume, ref y, delegate (float v)
            {
                Profile.settings.generalVolume = v;
                App.ApplySettings();
            });
        }

        void BuildOthers(RectTransform page)
        {
            float y = 0f;
            float labelW = RowW - 120f;

            Image aboutRow = Row(page, "Tentang game ini", ref y, labelW);
            SmallButton(aboutRow, "TENTANG", delegate { App.OpenScreen(ScreenId.About); });

            Image resetRow = Row(page, "Hapus semua data simpanan", ref y, labelW);
            _resetButton = SmallButton(resetRow, "HAPUS DATA", delegate { ResetSave(); });

            Image quitRow = Row(page, "Keluar dari game", ref y, labelW);
            SmallButton(quitRow, "KELUAR", delegate { App.QuitGame(); });

            // Baris Panduan ditambahkan 2026-11-06 tepat di atas keterangan berkas
            // simpanan, jadi keterangan itu ikut turun satu baris.
            float yAwal = y + 6f;
            Image guideRow = Row(page, "Panduan bermain", ref y, labelW);
            SmallButton(guideRow, "BUKA", delegate { App.OpenScreen(ScreenId.Panduan); });

            // Baris Di Balik Desain ditambahkan 2026-12-02, juga tepat di atas
            // keterangan berkas simpanan.
            float yLama = y + 6f;
            Image desainRow = Row(page, "Kisah di balik desain", ref y, labelW);
            SmallButton(desainRow, "BUKA", delegate { App.OpenScreen(ScreenId.DiBalikDesain); });

            y += 6f;
            _pathLabel = UIKit.WrapLabel(page, "", UITheme.FontTiny, UITheme.TextFaint);
            UIKit.MoveTopLeft(_pathLabel, new Rect(2f, yAwal, RowW - 4f, 48f), 2f, yLama, RowW - 4f, 48f);
            UIKit.MoveTopLeft(_pathLabel, new Rect(2f, yLama, RowW - 4f, 48f), 2f, y, RowW - 4f, 48f);
        }

        // ============================================================
        //  Pembangun baris
        // ============================================================
        /// <summary>Satu baris pengaturan: kotak dengan nama di kiri.</summary>
        Image Row(RectTransform page, string label, ref float y, float labelW)
        {
            Image box = UIKit.Slot(page, "Row_" + label);
            UIKit.TopLeft(box, 0f, y, RowW, RowH);

            Text t = UIKit.Label(box.transform, label, UITheme.FontSmall, UITheme.Text);
            UIKit.TopLeft(t, 12f, 0f, labelW, RowH);

            y += RowH + RowGap;
            return box;
        }

        const float SliderW = 110f;

        Slider SliderRow(RectTransform page, string label, float value, ref float y,
                         UnityEngine.Events.UnityAction<float> onChange)
        {
            Text pct;
            return SliderRow(page, label, value, ref y, onChange, out pct);
        }

        Slider SliderRow(RectTransform page, string label, float value, ref float y,
                         UnityEngine.Events.UnityAction<float> onChange, out Text pctLabel)
        {
            Image box = Row(page, label, ref y, RowW * 0.45f);

            Text pct = UIKit.Label(box.transform, Mathf.RoundToInt(value * 100f).ToString(),
                                   UITheme.FontSmall, UITheme.Gold, TextAnchor.MiddleRight,
                                   FontStyle.Bold);
            UIKit.TopRight(pct, 10f, 0f, 40f, RowH);

            Slider sl = UIKit.HSlider(box.transform, value, delegate (float v)
            {
                pct.text = Mathf.RoundToInt(v * 100f).ToString();
                if (onChange != null) onChange(v);
            });
            RectTransform slRect = UIKit.Place((RectTransform)sl.transform,
                        new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                        new Vector2(-54f, 0f), new Vector2(SliderW, 12f));
            // Slider di scene yang masih selebar susunan lama ikut diperkecil,
            // supaya label terpanjang tidak tertutup.
            if (Mathf.Abs(slRect.sizeDelta.x - RowW * 0.36f) < 0.5f)
                slRect.sizeDelta = new Vector2(SliderW, 12f);

            pctLabel = pct;
            return sl;
        }

        Button SmallButton(Image row, string caption, UnityEngine.Events.UnityAction act)
        {
            Button b = UIKit.TextButton(row.transform, caption, UITheme.FontSmall, act);
            UIKit.Place((RectTransform)b.transform,
                        new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                        new Vector2(-10f, 0f), new Vector2(96f, 28f));
            return b;
        }

        void Note(RectTransform page, ref float y, string text)
        {
            Text t = UIKit.WrapLabel(page, text, UITheme.FontSmall, UITheme.TextDim);
            UIKit.TopLeft(t, 2f, y, RowW - 4f, 110f);
            y += 116f;
        }

        // ============================================================
        //  Aksi
        // ============================================================
        void ResetSave()
        {
            if (!_resetArmed)
            {
                _resetArmed = true;
                UIKit.SetButtonCaption(_resetButton, "YAKIN?");
                UIKit.SetButtonStyle(_resetButton, UISpriteFactory.ButtonActive(), UITheme.Bad);
                App.Toast("Semua kemajuan akan hilang. Tekan sekali lagi untuk memastikan.",
                          UITheme.Bad);
                return;
            }
            _resetArmed = false;
            App.ResetProgress();
        }

        public override void Refresh()
        {
            ApplyIconTabState(_tabs, (int)_tab);
            for (int i = 0; i < _pages.Length; i++)
                _pages[i].gameObject.SetActive(i == (int)_tab);

            GameSettings s = Profile.settings;
            if (_startupToggle != null) _startupToggle.SetIsOnWithoutNotify(s.launchAtStartup);
            if (_pinToggle != null) _pinToggle.SetIsOnWithoutNotify(s.alwaysOnTop);
            if (_ketebalanSlider != null)
            {
                float k = GameConfig.RapikanKetebalan(s.ketebalanArena);
                _ketebalanSlider.SetValueWithoutNotify(k);
                if (_ketebalanPct != null) _ketebalanPct.text = Mathf.RoundToInt(k * 100f).ToString();
            }

            int scale = GameConfig.ClampDisplayScale(s.displayScale);
            if (_scaleButtons != null)
                for (int i = 0; i < _scaleButtons.Length; i++)
                    UIKit.SetTabActive(_scaleButtons[i], i == scale);
            if (_scaleSizeLabel != null)
            {
                int dipakai = App.ActiveScaleIndex;
                _scaleSizeLabel.text = "Ukuran arena: " +
                                       GameConfig.ArenaWidthForScale(scale) + " x " +
                                       GameConfig.ArenaHeightForScale(scale) + " piksel" +
                                       (dipakai < scale && !Application.isEditor
                                           ? " (layar terlalu pendek, dipakai " + GameConfig.DisplayScaleNames[dipakai] + ")"
                                           : "");
            }

            if (_temaButtons != null)
            {
                for (int i = 0; i < _temaButtons.Length; i++)
                {
                    bool terkunci = i == GameConfig.TemaHijau && !Profile.mrRiusKalah;
                    UIKit.SetTabActive(_temaButtons[i], i == UITheme.Tema);
                    if (terkunci)
                    {
                        Text cap = UIKit.Caption(_temaButtons[i]);
                        if (cap != null) cap.color = UITheme.TextFaint;
                    }
                    HoverInfo.Attach(_temaButtons[i].gameObject, "Tema " + GameConfig.NamaTema[i], UITheme.Gold,
                                     terkunci ? "Masih terkunci. Temukan rahasia pembuat game untuk membukanya."
                                              : i == GameConfig.TemaHijau
                                                  ? "Seluruh panel menu berwarna hijau GameDev."
                                                  : "Warna panel menu bawaan.");
                }
            }

            if (!_resetArmed && _resetButton != null)
            {
                UIKit.SetButtonCaption(_resetButton, "HAPUS DATA");
                UIKit.SetButtonStyle(_resetButton, UISpriteFactory.Button(), UITheme.Text);
            }

            if (_pathLabel != null)
                _pathLabel.text = "Berkas simpanan: " + SaveSystem.SavePath;
        }
    }

    /// <summary>
    /// Jendela Tentang (Gambar 3.51): logo Universitas Tarumanagara dan logo
    /// Game Development FTI UNTAR berdampingan di atas, lalu judul, keterangan,
    /// dan nama penulis, dosen pembimbing, serta perancang visual.
    ///
    /// Kedua logo dibaca dari folder Assets/Resources/Art. Nama berkas yang
    /// dikenali tercantum pada UntarNames dan GameDevNames, termasuk nama
    /// berkas yang sudah ditaruh pemilik permainan. Berkasnya boleh diimpor
    /// sebagai Sprite (tunggal maupun ganda) atau sebagai Texture biasa.
    /// </summary>
    public class AboutScreen : UIScreen
    {
        static readonly string[] UntarNames =
        { "logo_untar_fti", "logo_untar", "logo-untar-1", "logo-untar", "logo_untar_1" };

        static readonly string[] GameDevNames =
        { "logo_gamedev", "GameDev_FTI_UNTAR_Logo", "logo-gamedev", "gamedev_fti_untar_logo" };

        /// <summary>
        /// Logo utama "Mini Bar Heroes: War of Batavia" dari tim visual; bila
        /// belum ada, dipakai logo MBH yang sama dengan ikon aplikasi.
        /// </summary>
        static readonly string[] GameLogoNames = { "logo_utama", "logo_mbh" };

        protected override void BuildBody()
        {
            float w  = BodyWidth;
            float lw = (w - 12f) * 0.5f;     // lebar kotak logo pada susunan lama

            // Logo FTI UNTAR melebar, jadi kotaknya lebih lebar daripada kotak
            // logo Game Development yang berbentuk persegi.
            const float GameDevW = 95f, LogoGap = 10f;
            float untarW = w - GameDevW - LogoGap;

            LogoBox("LogoUntar",   UntarNames,   "LOGO\nFTI UNTAR",                   0f,                new Rect(0f, 0f, lw, 140f),        untarW);
            LogoBox("LogoGameDev", GameDevNames, "LOGO\nGAME DEVELOPMENT\nFTI UNTAR", untarW + LogoGap, new Rect(lw + 12f, 0f, lw, 140f), GameDevW);

            // Logo permainan di kiri judul. Bila berkasnya belum ada, judul
            // kembali memakai seluruh lebar baris.
            Sprite gameLogo = LoadLogo(GameLogoNames);
            float tx = gameLogo != null ? 106f : 0f;

            Image logo = UIKit.NewImage(Body, "LogoPermainan", gameLogo, Color.white);
            UIKit.MoveTopLeft(logo, new Rect(0f, 150f, 96f, 64f), 0f, 110f, 96f, 64f);
            logo.preserveAspect = true;
            logo.raycastTarget  = false;
            logo.gameObject.SetActive(gameLogo != null);

            Text title = UIKit.Label(Body, GameConfig.GameTitle, 22, UITheme.Gold,
                                     TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.MoveTopLeft(title, new Rect(tx, 150f, w - tx, 28f), tx, 110f, w - tx, 28f);

            Text sub = UIKit.WrapLabel(Body,
                "Game RPG 2D yang berjalan sendiri di atas taskbar Windows",
                gameLogo != null ? UITheme.FontTiny : UITheme.FontSmall, UITheme.TextDim);
            UIKit.MoveTopLeft(sub, new Rect(tx, 180f, w - tx, 36f), tx, 140f, w - tx, 36f);

            Text body = UIKit.WrapLabel(Body,
                "Versi " + GameConfig.GameVersion + "\n\n" +
                "Dibuat oleh\n" + GameConfig.Author + "\n\n" +
                "Dosen Pembimbing\n" + GameConfig.Advisor1 + "\n" + GameConfig.Advisor2 + "\n\n" +
                "Perancang Visual\n" + GameConfig.ArtBy + "\n\n" +
                GameConfig.Institution,
                UITheme.FontSmall, UITheme.Text);
            UIKit.MoveTopLeft(body, new Rect(0f, 218f, w, 230f), 0f, 178f, w, 270f);

            Button back = UIKit.TextButton(Body, "KEMBALI", UITheme.FontBody,
                                           delegate { App.OpenScreen(ScreenId.Settings); }, true);
            UIKit.TopLeft(back, 0f, 452f, 150f, 32f);
        }

        void LogoBox(string name, string[] resourceNames, string placeholder, float x, Rect old, float width)
        {
            Image box = UIKit.Slot(Body, name);
            UIKit.MoveTopLeft(box, old, x, 0f, width, 100f);

            // Alas terang supaya tulisan abu-abu pada logo UNTAR tetap terbaca
            // di atas jendela yang gelap.
            Image plate = UIKit.NewSolid(box.transform, "Alas", new Color(0.97f, 0.96f, 0.93f, 1f));
            UIKit.Stretch(plate, 6f, 6f, 6f, 6f);
            plate.raycastTarget = false;

            Image img = UIKit.NewImage(plate.transform, "Logo", null, Color.white);
            UIKit.Stretch(img, 6f, 6f, 6f, 6f);
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.raycastTarget = false;

            Text t = UIKit.WrapLabel(box.transform, placeholder, UITheme.FontSmall, UITheme.TextFaint,
                                     TextAnchor.MiddleCenter);
            UIKit.Stretch(t, 6f, 6f, 6f, 6f);

            // Kedua objek selalu ada di dalam scene; yang ditampilkan dipilih
            // saat berjalan, sehingga logo yang baru ditaruh langsung terlihat.
            Sprite logo = LoadLogo(resourceNames);
            img.sprite = logo;
            plate.gameObject.SetActive(logo != null);
            t.gameObject.SetActive(logo == null);
        }

        /// <summary>
        /// Memuat logo pertama yang ditemukan dari folder Resources/Art.
        ///
        /// Tekstur utuhnya yang dibaca, bukan Sprite hasil potongan: pada
        /// pengaturan Sprite ganda, Unity hanya mengembalikan potongan pertama
        /// sehingga tulisan di bawah lambang ikut hilang.
        /// </summary>
        static Sprite LoadLogo(string[] resourceNames)
        {
            for (int i = 0; i < resourceNames.Length; i++)
            {
                Texture2D tex = Resources.Load<Texture2D>("Art/" + resourceNames[i]);
                if (tex != null)
                    return Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height),
                                         new Vector2(0.5f, 0.5f), 100f);

                Sprite s = Resources.Load<Sprite>("Art/" + resourceNames[i]);
                if (s != null) return s;
            }
            return null;
        }
    }
}
