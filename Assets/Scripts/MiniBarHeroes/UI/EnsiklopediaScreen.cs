using UnityEngine;
using UnityEngine.UI;

namespace MiniBarHeroes
{
    /// <summary>
    /// Jendela Ensiklopedia (2026-12-02), jendela samping kiri yang dibuka dari
    /// lambang buku pada baris menu jendela Pahlawan. Empat tab:
    ///
    /// - Batu Magis: kompendium 6 jenis x 5 kelangkaan. Ubin berwarna berarti
    ///   pernah didapat, angkanya jumlah yang dimiliki sekarang. Ubin "?" belum
    ///   pernah didapat, tetapi nama dan efeknya tetap terlihat.
    /// - Pahlawan: gambar berdiri pahlawan; klik dua kali untuk membaca kisahnya.
    /// - Babak: peta, kisah babak, dan tokoh yang muncul di babak itu.
    /// - Tokoh: seluruh musuh dan bos, termasuk Mr Rius setelah Batu Segel
    ///   GameDev ditemukan.
    ///
    /// Seluruh kisah dibaca dari Resources/Kisah/kisah.json (KisahDatabase).
    /// </summary>
    public class EnsiklopediaScreen : UIScreen
    {
        public enum Tab { BatuMagis = 0, Pahlawan = 1, Babak = 2, Tokoh = 3 }

        Tab _tab = Tab.BatuMagis;
        Button[] _tabs;
        Text _tabCaption;
        RectTransform[] _pages;

        static readonly string[] TabNames = { "Batu Magis", "Pahlawan", "Babak", "Tokoh" };
        static readonly UiIcon[] TabIcons = { UiIcon.Permata, UiIcon.Pahlawan, UiIcon.Portal, UiIcon.Senjata };
        static readonly string[] TabInfo =
        {
            "Koleksi seluruh Batu Magis: yang sudah dan belum pernah didapat.",
            "Gambar dan kisah ketiga pahlawan. Klik dua kali gambarnya untuk membaca kisahnya.",
            "Peta, kisah, dan tokoh setiap babak.",
            "Seluruh musuh dan bos beserta kisahnya."
        };

        const float PageY = 48f;
        float PageH { get { return BodyHeight - PageY; } }

        // ── Batu Magis ──
        const float GemTile = 42f, GemGap = 10f, GemNameW = 92f, GemRowH = 46f, GemRowsY = 66f;
        readonly Image[,] _gemFrame = new Image[6, 5];
        readonly Image[,] _gemIcon  = new Image[6, 5];
        readonly Text[,]  _gemCount = new Text[6, 5];
        readonly Text[,]  _gemMark  = new Text[6, 5];
        Text  _gemTotal;
        Image _gemBar;
        Image _gemDetailIcon;
        Text  _gemDetailName, _gemDetailEffect, _gemDetailOwned, _gemDetailSource;
        int _gemSelG, _gemSelR = 2;

        // ── Pahlawan ──
        readonly Button[] _heroButtons = new Button[GameConfig.HeroCount];
        readonly Text[]   _heroNames   = new Text[GameConfig.HeroCount];
        HeroClass _hero = HeroClass.Tanker;
        Text  _heroTitle, _heroClass;
        Image _heroImage;
        RectTransform _story, _hint;
        Text  _storyTitle, _storyText;
        ScrollRect _storyScroll;

        // ── Babak ──
        readonly Button[] _actButtons = new Button[GameConfig.DungeonCount];
        int _act = 1;
        Text  _actName, _actHeader, _actStory;
        ScrollRect _actScroll;
        Image _actMap;
        readonly Image[] _actMini = new Image[3];
        readonly Text[]  _actMiniName = new Text[3];

        // ── Tokoh ──
        static readonly string[] TokohIds =
        {
            "musuh_dekat_1", "musuh_jauh_1", "bos_1",
            "musuh_dekat_2", "musuh_jauh_2", "bos_2",
            "musuh_dekat_3", "musuh_jauh_3", "bos_3",
            KisahDatabase.TokohMrRius
        };
        readonly Image[] _tokohFrame = new Image[10];
        readonly Image[] _tokohIcon  = new Image[10];
        readonly Text[]  _tokohLock  = new Text[10];
        int _tokoh = 2;
        Image _tokohDetailIcon;
        Text  _tokohDetailName, _tokohDetailRole, _tokohDetailStory;
        ScrollRect _tokohScroll;

        // ============================================================
        //  Penyusunan
        // ============================================================
        protected override void BuildBody()
        {
            Sprite[] icons = new Sprite[TabIcons.Length];
            for (int i = 0; i < icons.Length; i++) icons[i] = SpriteFactory.Ui(TabIcons[i]);
            _tabs = BuildIconTabs(Body, TabNames, icons, TabInfo, 0f, 0f, 40f, 6f,
                                  delegate (int i) { BukaTab((Tab)i); });

            _tabCaption = UIKit.Label(Body, "NamaTab", "", UITheme.FontBody, UITheme.Gold,
                                      TextAnchor.MiddleRight, FontStyle.Bold);
            UIKit.TopRight(_tabCaption, 0f, 0f, 160f, 40f);

            _pages = new RectTransform[TabNames.Length];
            for (int i = 0; i < _pages.Length; i++)
            {
                _pages[i] = UIKit.NewRect(Body, "Halaman" + i);
                UIKit.TopLeft(_pages[i], 0f, PageY, BodyWidth, PageH);
            }

            BuildGems(_pages[0]);
            BuildHeroes(_pages[1]);
            BuildActs(_pages[2]);
            BuildTokoh(_pages[3]);
        }

        // ── Batu Magis ──────────────────────────────────────────────
        void BuildGems(RectTransform page)
        {
            float w = BodyWidth;

            Image prog = UIKit.Card(page, "KartuKoleksi");
            UIKit.TopLeft(prog, 0f, 0f, w, 44f);
            Text title = UIKit.Label(prog.transform, "Judul", "KOLEKSI BATU MAGIS", UITheme.FontSmall,
                                     UITheme.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.TopLeft(title, 10f, 3f, 220f, 20f);
            _gemTotal = UIKit.Label(prog.transform, "Jumlah", "", UITheme.FontSmall, UITheme.Text,
                                    TextAnchor.MiddleRight, FontStyle.Bold);
            UIKit.TopRight(_gemTotal, 10f, 3f, 120f, 20f);
            RectTransform track = UIKit.NewRect(prog.transform, "Bilah");
            UIKit.TopStretch(track, 10f, 10f, 26f, 10f);
            _gemBar = UIKit.ProgressBar(track, UITheme.Good);

            for (int r = 0; r < 5; r++)
            {
                Text head = UIKit.Label(page, "Kelangkaan" + r, GameDatabase.RarityNames[r], UITheme.FontTiny,
                                        GameDatabase.RarityColors[r], TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.TopLeft(head, GemNameW + r * (GemTile + GemGap) - 5f, 50f, GemTile + 10f, 14f);
            }

            for (int g = 0; g < 6; g++)
            {
                float y = GemRowsY + g * GemRowH;
                Text name = UIKit.Label(page, "NamaBatu" + g, GameDatabase.GemNames[g], UITheme.FontSmall,
                                        GameDatabase.GemColors[g], TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.TopLeft(name, 0f, y + 3f, GemNameW, 18f);
                Text eff = UIKit.WrapLabel(page, GameDatabase.GemEffectText((GemType)g), UITheme.FontTiny,
                                           UITheme.TextDim, TextAnchor.UpperLeft);
                UIKit.TopLeft(eff, 0f, y + 21f, GemNameW - 2f, 26f);

                for (int r = 0; r < 5; r++)
                {
                    int gg = g, rr = r;
                    Image frame = UIKit.Slot(page, "Ubin" + g + "_" + r);
                    UIKit.TopLeft(frame, GemNameW + r * (GemTile + GemGap), y + 2f, GemTile, GemTile);

                    Image icon = UIKit.NewImage(frame.transform, "Ikon",
                                                SpriteFactory.GemTile((GemType)g, (Rarity)r), Color.white);
                    UIKit.Stretch(icon, 2f, 2f, 2f, 2f);
                    icon.preserveAspect = true;
                    icon.raycastTarget = false;

                    Text mark = UIKit.Label(frame.transform, "Tanya", "?", UITheme.FontHeader, UITheme.TextFaint,
                                            TextAnchor.MiddleCenter, FontStyle.Bold);
                    UIKit.Stretch(mark, 0f, 0f, 0f, 0f);

                    Text count = UIKit.Label(frame.transform, "Jumlah", "", UITheme.FontTiny, Color.white,
                                             TextAnchor.LowerRight, FontStyle.Bold);
                    UIKit.Stretch(count, 2f, 1f, 3f, 1f);

                    Button b = SceneTree.Comp<Button>(frame);
                    b.targetGraphic = frame;
                    b.onClick.RemoveAllListeners();
                    b.onClick.AddListener(delegate { AudioManager.PlayClick(); PilihBatu(gg, rr); });

                    _gemFrame[g, r] = frame;
                    _gemIcon[g, r]  = icon;
                    _gemCount[g, r] = count;
                    _gemMark[g, r]  = mark;
                }
            }

            float dy = GemRowsY + 6f * GemRowH + 6f;
            Image detail = UIKit.Card(page, "RincianBatu");
            UIKit.TopLeft(detail, 0f, dy, w, PageH - dy);

            Image box = UIKit.Slot(detail.transform, "Kotak");
            UIKit.TopLeft(box, 10f, 10f, 62f, 62f);
            _gemDetailIcon = UIKit.NewImage(box.transform, "Ikon", null, Color.white);
            UIKit.Stretch(_gemDetailIcon, 2f, 2f, 2f, 2f);
            _gemDetailIcon.preserveAspect = true;
            _gemDetailIcon.raycastTarget = false;

            _gemDetailName = UIKit.Label(detail.transform, "Nama", "", UITheme.FontBody, UITheme.Text,
                                         TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.TopLeft(_gemDetailName, 82f, 6f, w - 92f, 20f);
            _gemDetailEffect = UIKit.Label(detail.transform, "Efek", "", UITheme.FontSmall, UITheme.Good,
                                           TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.TopLeft(_gemDetailEffect, 82f, 26f, w - 92f, 18f);
            _gemDetailOwned = UIKit.Label(detail.transform, "Dimiliki", "", UITheme.FontTiny, UITheme.Text);
            UIKit.TopLeft(_gemDetailOwned, 82f, 44f, w - 92f, 16f);
            _gemDetailSource = UIKit.WrapLabel(detail.transform, "", UITheme.FontTiny, UITheme.TextDim);
            UIKit.TopLeft(_gemDetailSource, 82f, 60f, w - 92f, 30f);
        }

        void PilihBatu(int g, int r)
        {
            _gemSelG = g;
            _gemSelR = r;
            RefreshGems();
        }

        void RefreshGems()
        {
            int found = Profile.JumlahGemDitemukan();
            _gemTotal.text = found + " / " + PlayerProfile.TotalJenisGem;
            _gemBar.fillAmount = found / (float)PlayerProfile.TotalJenisGem;

            for (int g = 0; g < 6; g++)
            {
                for (int r = 0; r < 5; r++)
                {
                    bool pernah = Profile.GemDitemukan((GemType)g, (Rarity)r);
                    int punya = Profile.HitungGem((GemType)g, (Rarity)r);
                    bool pilih = g == _gemSelG && r == _gemSelR;

                    _gemFrame[g, r].sprite = pilih ? UISpriteFactory.ButtonActive() : UISpriteFactory.Slot();
                    _gemFrame[g, r].type = Image.Type.Sliced;
                    _gemIcon[g, r].color = !pernah ? new Color(0f, 0f, 0f, 0.55f)
                                         : punya > 0 ? Color.white : new Color(1f, 1f, 1f, 0.45f);
                    _gemMark[g, r].gameObject.SetActive(!pernah);
                    _gemCount[g, r].text = punya > 0 ? punya.ToString() : "";

                    string info = GameDatabase.FormatStat(GameDatabase.GemStat((GemType)g),
                                                          GameDatabase.GemValue((GemType)g, (Rarity)r));
                    HoverInfo.Attach(_gemFrame[g, r].gameObject,
                                     GameDatabase.RarityNames[r] + " " + GameDatabase.GemNames[g],
                                     GameDatabase.RarityColors[r],
                                     info + "\n" + (pernah ? "Dimiliki sekarang: " + punya : "Belum pernah didapat."));
                }
            }

            GemType sg = (GemType)_gemSelG;
            Rarity  sr = (Rarity)_gemSelR;
            bool sPernah = Profile.GemDitemukan(sg, sr);
            int  sPunya  = Profile.HitungGem(sg, sr);

            _gemDetailIcon.sprite = SpriteFactory.GemTile(sg, sr);
            _gemDetailIcon.color  = sPernah ? Color.white : new Color(0f, 0f, 0f, 0.55f);
            _gemDetailName.text   = GameDatabase.GemNames[_gemSelG] + "  " + GameDatabase.RarityNames[_gemSelR];
            _gemDetailName.color  = GameDatabase.RarityColors[_gemSelR];
            _gemDetailEffect.text = GameDatabase.FormatStat(GameDatabase.GemStat(sg), GameDatabase.GemValue(sg, sr));
            _gemDetailOwned.text  = !sPernah ? "Belum pernah didapat"
                                  : sPunya > 0 ? "Dimiliki sekarang: " + sPunya
                                  : "Pernah didapat, sekarang tidak punya";
            _gemDetailOwned.color = sPernah ? UITheme.Text : UITheme.TextFaint;
            _gemDetailSource.text = _gemSelR == 0
                ? "Didapat dari Peti Harta."
                : "Didapat dari Peti Harta, atau hasil Penggabungan Batu Magis " +
                  GameDatabase.RarityNames[_gemSelR - 1] + " di Kubus.";
        }

        // ── Pahlawan ────────────────────────────────────────────────
        void BuildHeroes(RectTransform page)
        {
            float w = BodyWidth;
            float bw = (w - 12f) / 3f;
            for (int i = 0; i < GameConfig.HeroCount; i++)
            {
                HeroClass k = (HeroClass)i;
                Button b = UIKit.TextButton(page, "", UITheme.FontTiny, delegate { PilihPahlawan(k); });
                UIKit.TopLeft(b, i * (bw + 6f), 0f, bw, 40f);
                UIKit.HideCaption(b);

                Image face = UIKit.NewImage(b.transform, "Potret", SpriteFactory.Portrait(k), Color.white);
                UIKit.TopLeft(face, 4f, 4f, 32f, 32f);
                face.preserveAspect = true;
                face.raycastTarget = false;

                Text nm = UIKit.WrapLabel(b.transform, GameDatabase.Hero(k).Name, UITheme.FontTiny, UITheme.TextDim,
                                          TextAnchor.MiddleLeft);
                nm.fontStyle = FontStyle.Bold;
                UIKit.TopLeft(nm, 40f, 2f, bw - 44f, 36f);

                _heroButtons[i] = b;
                _heroNames[i] = nm;
            }

            Image stage = UIKit.Card(page, "Panggung");
            UIKit.TopLeft(stage, 0f, 46f, w, PageH - 46f);

            _heroTitle = UIKit.Label(stage.transform, "Judul", "", 24, Color.white,
                                     TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.TopStretch(_heroTitle, 10f, 10f, 8f, 30f);
            _heroClass = UIKit.Label(stage.transform, "Kelas", "", UITheme.FontSmall, UITheme.Gold,
                                     TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.TopStretch(_heroClass, 10f, 10f, 38f, 18f);

            _heroImage = UIKit.NewImage(stage.transform, "GambarBerdiri", null, Color.white);
            UIKit.Stretch(_heroImage, 20f, 42f, 20f, 60f);
            _heroImage.preserveAspect = true;
            _heroImage.raycastTarget = true;
            SceneTree.Comp<IdleBreath>(_heroImage);
            KlikGanda klik = SceneTree.Comp<KlikGanda>(_heroImage);
            klik.SekaliKlik = delegate { AudioManager.PlayClick(); };
            klik.DuaKali    = delegate { BukaKisah(); };
            HoverInfo.Attach(_heroImage.gameObject, "Kisah Pahlawan", UITheme.Gold,
                             "Klik dua kali gambar pahlawan untuk membaca kisahnya.");

            Image hintBox = UIKit.NewImage(stage.transform, "Petunjuk", UISpriteFactory.HudStrip(), Color.white);
            UIKit.Stretch(hintBox, 12f, 8f, 12f, PageH - 46f - 38f);
            hintBox.raycastTarget = false;
            _hint = hintBox.rectTransform;
            Image hintIcon = UIKit.NewImage(hintBox.transform, "Ikon", SpriteFactory.Ui(UiIcon.Buku), Color.white);
            UIKit.TopLeft(hintIcon, 8f, 4f, 22f, 22f);
            hintIcon.preserveAspect = true;
            hintIcon.raycastTarget = false;
            Text hint = UIKit.Label(hintBox.transform, "Tulisan", "Klik 2x gambar pahlawan untuk membaca kisahnya",
                                    UITheme.FontTiny, UITheme.Text, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Stretch(hint, 36f, 0f, 6f, 0f);

            // Kartu kisah: muncul dari bawah setelah gambar diklik dua kali.
            Image story = UIKit.NewImage(stage.transform, "KartuKisah", UISpriteFactory.Card(), Color.white);
            UIKit.Stretch(story, 8f, 8f, 8f, 150f);
            _story = story.rectTransform;

            _storyTitle = UIKit.Label(story.transform, "Judul", "", UITheme.FontBody, UITheme.Gold,
                                      TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.TopStretch(_storyTitle, 10f, 10f, 6f, 22f);
            _storyText = ScrollText(story.transform, "Gulir", out _storyScroll);
            UIKit.Stretch((RectTransform)_storyScroll.transform, 10f, 44f, 10f, 32f);

            Button tutup = UIKit.TextButton(story.transform, "TUTUP KISAH", UITheme.FontSmall, TutupKisah, true);
            UIKit.Place((RectTransform)tutup.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                        new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(150f, 30f));
            story.gameObject.SetActive(false);
        }

        /// <summary>Membuka tab Pahlawan pada pahlawan tertentu, misalnya dari tombol KISAH di jendela Pahlawan.</summary>
        public void PilihPahlawan(HeroClass k)
        {
            _hero = k;
            _tab = Tab.Pahlawan;
            TutupKisah();
            if (Visible) Refresh();
        }

        void BukaKisah()
        {
            AudioManager.PlayClick();
            HeroDef def = GameDatabase.Hero(_hero);
            _storyTitle.text = "KISAH " + def.Name.ToUpperInvariant();
            IsiTeks(_storyText, _storyScroll, KisahDatabase.Pahlawan(_hero));
            _story.gameObject.SetActive(true);
            _story.SetAsLastSibling();
            if (_hint != null) _hint.gameObject.SetActive(false);
        }

        void TutupKisah()
        {
            if (_story != null) _story.gameObject.SetActive(false);
            if (_hint != null) _hint.gameObject.SetActive(true);
        }

        void RefreshHeroes()
        {
            for (int i = 0; i < GameConfig.HeroCount; i++)
            {
                bool on = (HeroClass)i == _hero;
                UIKit.SetTabActive(_heroButtons[i], on);
                _heroNames[i].color = on ? UITheme.Gold : UITheme.TextDim;
            }
            HeroDef def = GameDatabase.Hero(_hero);
            _heroTitle.text  = "-" + def.Name + "-";
            _heroClass.text  = def.ClassName;
            _heroImage.sprite = SpriteFactory.FullRender(_hero);
        }

        // ── Babak ───────────────────────────────────────────────────
        void BuildActs(RectTransform page)
        {
            float w = BodyWidth;
            for (int i = 0; i < GameConfig.DungeonCount; i++)
            {
                int act = i + 1;
                Button b = UIKit.IconButton(page, "Babak " + act, SpriteFactory.ActMapTab(act), "Babak " + act,
                                            GameConfig.DungeonNames[i], delegate { _act = act; Refresh(); }, 4f);
                UIKit.TopLeft(b, i * 58f, 0f, 54f, 38f);
                Image g = UIKit.Glyph(b);
                if (g != null) { g.preserveAspect = false; g.type = Image.Type.Simple; }
                Text num = UIKit.Label(b.transform, "Nomor", act.ToString(), UITheme.FontHeader, UITheme.Text,
                                       TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Stretch(num, 0f, 0f, 0f, 0f);
                num.raycastTarget = false;
                _actButtons[i] = b;
            }

            _actName = UIKit.WrapLabel(page, "", UITheme.FontSmall, UITheme.Gold, TextAnchor.MiddleRight);
            _actName.fontStyle = FontStyle.Bold;
            UIKit.TopRight(_actName, 0f, 0f, w - 3f * 58f - 4f, 38f);

            Image mapCard = UIKit.Card(page, "KartuPeta");
            UIKit.TopLeft(mapCard, 0f, 44f, w, 160f);
            RectTransform mask = UIKit.NewRect(mapCard.transform, "Bingkai");
            UIKit.Stretch(mask, 3f, 3f, 3f, 3f);
            SceneTree.Comp<RectMask2D>(mask);
            _actMap = UIKit.NewImage(mask, "Peta", null, Color.white);
            _actMap.type = Image.Type.Simple;
            _actMap.raycastTarget = false;
            // Peta tegak (700 x 744) dipotong pada bagian tengah atasnya.
            float mapW = w - 6f, mapH = mapW * 744f / 700f;
            UIKit.Place(_actMap.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                        new Vector2(0f, mapH * 0.22f), new Vector2(mapW, mapH));

            Image storyCard = UIKit.Card(page, "KartuKisahBabak");
            UIKit.TopLeft(storyCard, 0f, 210f, w, 122f);
            _actHeader = UIKit.Label(storyCard.transform, "Judul", "", UITheme.FontTiny, UITheme.Gold,
                                     TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.TopStretch(_actHeader, 10f, 10f, 4f, 16f);
            _actStory = ScrollText(storyCard.transform, "Gulir", out _actScroll);
            UIKit.Stretch((RectTransform)_actScroll.transform, 8f, 8f, 8f, 22f);

            Image miniCard = UIKit.Card(page, "KartuTokohBabak");
            UIKit.TopLeft(miniCard, 0f, 338f, w, PageH - 338f);
            Text miniHead = UIKit.Label(miniCard.transform, "Judul", "TOKOH DI BABAK INI", UITheme.FontTiny,
                                        UITheme.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.TopStretch(miniHead, 10f, 10f, 4f, 16f);
            float mw = (w - 20f - 16f) / 3f;
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                Image frame = UIKit.Slot(miniCard.transform, "Tokoh" + i);
                UIKit.TopLeft(frame, 10f + i * (mw + 8f), 22f, mw, 52f);
                Image icon = UIKit.NewImage(frame.transform, "Ikon", null, Color.white);
                UIKit.Stretch(icon, 3f, 3f, 3f, 3f);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                Button b = SceneTree.Comp<Button>(frame);
                b.targetGraphic = frame;
                b.onClick.RemoveAllListeners();
                b.onClick.AddListener(delegate
                {
                    AudioManager.PlayClick();
                    _tokoh = (_act - 1) * 3 + index;
                    BukaTab(Tab.Tokoh);
                });
                Text nm = UIKit.Label(miniCard.transform, "NamaTokoh" + i, "", UITheme.FontTiny, UITheme.TextDim,
                                      TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.TopLeft(nm, 10f + i * (mw + 8f), 75f, mw, 16f);
                // Nama bos yang panjang (mis. Jan Pieterszoon Coen) mengecil agar tetap satu baris di kotaknya.
                nm.horizontalOverflow    = HorizontalWrapMode.Wrap;
                nm.verticalOverflow      = VerticalWrapMode.Truncate;
                nm.resizeTextForBestFit  = true;
                nm.resizeTextMinSize     = 8;
                nm.resizeTextMaxSize     = UITheme.FontTiny;
                _actMini[i] = icon;
                _actMiniName[i] = nm;
            }
        }

        void RefreshActs()
        {
            for (int i = 0; i < _actButtons.Length; i++) UIKit.SetIconActive(_actButtons[i], i == _act - 1);
            string nama = GameConfig.DungeonNames[_act - 1];
            _actName.text   = "Babak " + _act + "\n" + nama;
            _actMap.sprite  = SpriteFactory.ActMap(_act);
            _actHeader.text = "KISAH BABAK " + _act + "  -  " + nama.ToUpperInvariant();
            IsiTeks(_actStory, _actScroll, KisahDatabase.Babak(_act));

            for (int i = 0; i < 3; i++)
            {
                int id = (_act - 1) * 3 + i;
                _actMini[i].sprite = TokohSprite(id);
                _actMiniName[i].text = TokohNama(id);
            }
        }

        // ── Tokoh ───────────────────────────────────────────────────
        void BuildTokoh(RectTransform page)
        {
            float w = BodyWidth;
            const float LabelW = 62f, RowH = 62f;
            float tw = (w - LabelW - 12f) / 3f;

            for (int row = 0; row < 4; row++)
            {
                bool rahasia = row == 3;
                Text lbl = UIKit.WrapLabel(page, rahasia ? "Rahasia" : "Babak " + (row + 1), UITheme.FontTiny,
                                           rahasia ? UITheme.Good : UITheme.Gold, TextAnchor.MiddleLeft);
                lbl.fontStyle = FontStyle.Bold;
                UIKit.TopLeft(lbl, 0f, row * RowH, LabelW - 4f, RowH - 6f);

                int cols = rahasia ? 1 : 3;
                for (int c = 0; c < cols; c++)
                {
                    int id = rahasia ? 9 : row * 3 + c;
                    Image frame = UIKit.Slot(page, "Tokoh" + id);
                    UIKit.TopLeft(frame, LabelW + c * (tw + 6f), row * RowH, tw, RowH - 6f);
                    Image icon = UIKit.NewImage(frame.transform, "Ikon", TokohSprite(id), Color.white);
                    UIKit.Stretch(icon, 3f, 3f, 3f, 3f);
                    icon.preserveAspect = true;
                    icon.raycastTarget = false;
                    Text kunci = UIKit.Label(frame.transform, "Kunci", "???", UITheme.FontSmall, UITheme.TextFaint,
                                             TextAnchor.LowerCenter, FontStyle.Bold);
                    UIKit.Stretch(kunci, 0f, 2f, 0f, 0f);

                    Button b = SceneTree.Comp<Button>(frame);
                    b.targetGraphic = frame;
                    b.onClick.RemoveAllListeners();
                    b.onClick.AddListener(delegate { AudioManager.PlayClick(); _tokoh = id; RefreshTokoh(); });

                    _tokohFrame[id] = frame;
                    _tokohIcon[id]  = icon;
                    _tokohLock[id]  = kunci;
                }
            }

            float dy = 4f * RowH + 2f;
            Image detail = UIKit.Card(page, "RincianTokoh");
            UIKit.TopLeft(detail, 0f, dy, w, PageH - dy);
            Image box = UIKit.Slot(detail.transform, "Kotak");
            UIKit.TopLeft(box, 8f, 8f, 92f, PageH - dy - 16f);
            _tokohDetailIcon = UIKit.NewImage(box.transform, "Ikon", null, Color.white);
            UIKit.Stretch(_tokohDetailIcon, 4f, 4f, 4f, 4f);
            _tokohDetailIcon.preserveAspect = true;
            _tokohDetailIcon.raycastTarget = false;

            _tokohDetailName = UIKit.Label(detail.transform, "Nama", "", UITheme.FontBody, UITheme.Text,
                                           TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.TopLeft(_tokohDetailName, 108f, 6f, w - 116f, 20f);
            _tokohDetailRole = UIKit.WrapLabel(detail.transform, "", UITheme.FontTiny, UITheme.Gold);
            UIKit.TopLeft(_tokohDetailRole, 108f, 26f, w - 116f, 28f);
            _tokohDetailStory = ScrollText(detail.transform, "Gulir", out _tokohScroll);
            UIKit.Stretch((RectTransform)_tokohScroll.transform, 108f, 8f, 8f, 56f);
        }

        bool MrRiusTerbuka { get { return Profile.batuGameDev; } }

        Sprite TokohSprite(int id)
        {
            if (id == 9) return SpriteFactory.BossRius();
            int babak = id / 3 + 1;
            switch (id % 3)
            {
                case 0:  return SpriteFactory.Enemy(EnemyClass.Melee, 0, babak);
                case 1:  return SpriteFactory.Enemy(EnemyClass.Ranged, 0, babak);
                default: return SpriteFactory.Boss(babak);
            }
        }

        string TokohNama(int id)
        {
            if (id == 9) return KisahDatabase.NamaTokoh(TokohIds[id], GameConfig.MrRiusNama);
            switch (id % 3)
            {
                case 0:  return KisahDatabase.NamaTokoh(TokohIds[id], "Musuh Jarak Dekat");
                case 1:  return KisahDatabase.NamaTokoh(TokohIds[id], "Musuh Jarak Jauh");
                default: return KisahDatabase.NamaTokoh(TokohIds[id], GameConfig.BossNames[id / 3]);
            }
        }

        string TokohPeran(int id)
        {
            if (id == 9) return "Bos rahasia Portal GameDev";
            int babak = id / 3 + 1;
            string tempat = "Babak " + babak + " - " + GameConfig.DungeonNames[babak - 1];
            switch (id % 3)
            {
                case 0:  return "Musuh biasa, menyerang dari dekat. " + tempat;
                case 1:  return "Musuh biasa, menyerang dari jauh. " + tempat;
                default: return "Bos tahap " + babak + "-10. " + tempat;
            }
        }

        void RefreshTokoh()
        {
            bool buka = MrRiusTerbuka;

            for (int id = 0; id < _tokohFrame.Length; id++)
            {
                if (_tokohFrame[id] == null) continue;
                bool kunci = id == 9 && !buka;
                _tokohFrame[id].sprite = id == _tokoh ? UISpriteFactory.ButtonActive() : UISpriteFactory.Slot();
                _tokohFrame[id].type = Image.Type.Sliced;
                _tokohIcon[id].color = kunci ? new Color(0f, 0f, 0f, 0.6f) : Color.white;
                _tokohLock[id].gameObject.SetActive(kunci);
                HoverInfo.Attach(_tokohFrame[id].gameObject, kunci ? "???" : TokohNama(id),
                                 id == 9 ? UITheme.Good : UITheme.Gold,
                                 kunci ? "Tokoh ini masih tersembunyi." : TokohPeran(id));
            }

            // Mr Rius yang belum terbuka tampil sebagai siluet tanpa nama dan kisah.
            bool tersembunyi = _tokoh == 9 && !buka;
            _tokohDetailIcon.sprite = TokohSprite(_tokoh);
            _tokohDetailIcon.color  = tersembunyi ? new Color(0f, 0f, 0f, 0.6f) : Color.white;
            _tokohDetailName.text   = tersembunyi ? "???" : TokohNama(_tokoh);
            _tokohDetailRole.text   = tersembunyi ? "Temukan rahasia pembuat game untuk membuka tokoh ini."
                                                  : TokohPeran(_tokoh);
            if (tersembunyi)
            {
                _tokohDetailStory.text      = "Tokoh ini masih tersembunyi.";
                _tokohDetailStory.fontStyle = FontStyle.Italic;
                _tokohDetailStory.color     = UITheme.TextFaint;
            }
            else IsiTeks(_tokohDetailStory, _tokohScroll, KisahDatabase.Tokoh(TokohIds[_tokoh]));
        }

        // ============================================================
        //  Pembantu
        // ============================================================
        /// <summary>Kotak teks bergulir untuk kisah yang panjang.</summary>
        static Text ScrollText(Transform parent, string name, out ScrollRect sr)
        {
            RectTransform content;
            sr = UIKit.VerticalList(parent, out content, 0f, 6);
            Text t = UIKit.Label(content, "Teks", "", UITheme.FontSmall, UITheme.Text, TextAnchor.UpperLeft);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow   = VerticalWrapMode.Overflow;
            return t;
        }

        static void IsiTeks(Text t, ScrollRect sr, string kisah)
        {
            bool kosong = KisahDatabase.Kosong(kisah);
            t.text      = KisahDatabase.Tampil(kisah);
            t.fontStyle = kosong ? FontStyle.Italic : FontStyle.Normal;
            t.color     = kosong ? UITheme.TextFaint : UITheme.Text;
            if (sr != null) sr.verticalNormalizedPosition = 1f;
        }

        public void BukaTab(Tab t)
        {
            _tab = t;
            if (t != Tab.Pahlawan) TutupKisah();
            Refresh();
        }

        public override void Refresh()
        {
            ApplyIconTabState(_tabs, (int)_tab);
            for (int i = 0; i < _pages.Length; i++) _pages[i].gameObject.SetActive(i == (int)_tab);
            _tabCaption.text = TabNames[(int)_tab];

            switch (_tab)
            {
                case Tab.BatuMagis: RefreshGems();   break;
                case Tab.Pahlawan:  RefreshHeroes(); break;
                case Tab.Babak:     RefreshActs();   break;
                default:            RefreshTokoh();  break;
            }
        }

        public override void Hide()
        {
            TutupKisah();
            base.Hide();
        }
    }
}
