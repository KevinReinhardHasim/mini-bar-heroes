using UnityEngine;
using UnityEngine.UI;

namespace MiniBarHeroes
{
    /// <summary>
    /// Jendela Portal pada jendela menu tegak, disusun mengikuti acuan peta
    /// babak Taskbar Heroes: tab babak dan tingkat kesulitan di atas, lalu peta
    /// tegak berisi sepuluh simpul tahap yang berkelok dari bawah ke atas.
    /// Simpul tahap yang sedang dituju ditandai bendera, dan tahap bos memakai
    /// medali merah di puncak jalur.
    ///
    /// Sejak 2026-11-11 peta memakai Map 1-3 dari perancang visual. Simpul
    /// tahap diletakkan di atas jalan pada tiap peta (SpriteFactory.MapNodeUv),
    /// label "[1-1]" di samping simpul dihapus, dan tahap yang sedang dimainkan
    /// diberi cincin emas serta bendera merah bertuliskan tahapnya.
    /// </summary>
    public class PortalScreen : UIScreen
    {
        int _act = 1;

        Button[] _actTabs, _diffTabs;
        Image _mapImage;
        RectTransform _nodeLayer;

        readonly Button[]        _nodeButton = new Button[GameConfig.StagesPerDungeon];
        readonly Text[]          _nodeNumber = new Text[GameConfig.StagesPerDungeon];
        readonly RectTransform[] _nodeFlag   = new RectTransform[GameConfig.StagesPerDungeon];
        readonly RectTransform[] _flagPole   = new RectTransform[GameConfig.StagesPerDungeon];
        readonly RectTransform[] _flagCloth  = new RectTransform[GameConfig.StagesPerDungeon];
        readonly Text[]          _flagText   = new Text[GameConfig.StagesPerDungeon];
        readonly Text[]          _nodeLabel  = new Text[GameConfig.StagesPerDungeon];

        Text _storyText;

        // Tata letak, dalam satuan bidang rancangan 356 x 486.
        const float MapY = 46f, MapH = 378f;
        const float Node = 30f, BossNode = 38f;

        // Simpul yang sedang dimainkan dibesarkan sebanyak ini untuk cincin
        // emasnya; medali di dalamnya tetap seukuran simpul lain.
        const float CurrentGrow = 10f;

        // Bendera penanda tahap yang sedang dimainkan, dalam satuan bidang
        // rancangan: tiang tertancap di tepi kanan simpul, kain di ujung atasnya.
        const float PoleW = 3f, PoleH = 29f, PoleBelowCenter = 4f;
        const float ClothW = 36f, ClothH = 18f, ClothNotch = 5f;

        // ============================================================
        //  Penyusunan
        // ============================================================
        protected override void BuildBody()
        {
            // Tab babak: cuplikan peta babaknya dengan nomor babak di atasnya.
            _actTabs = new Button[GameConfig.DungeonCount];
            for (int i = 0; i < GameConfig.DungeonCount; i++)
            {
                int act = i + 1;
                Button b = UIKit.IconButton(Body, "Babak " + act, SpriteFactory.ActMapTab(act),
                                            "Babak " + act,
                                            GameConfig.DungeonNames[i] + ".\n" + DungeonStory(act),
                                            delegate { _act = act; Refresh(); }, 4f);
                UIKit.TopLeft(b, i * 58f, 0f, 54f, 38f);

                Image g = UIKit.Glyph(b);
                if (g != null)
                {
                    g.preserveAspect = false;
                    g.type = Image.Type.Simple;
                }

                // Nomor babak terang bergaris tepi gelap supaya terbaca di atas
                // potongan gambar peta.
                Text num = UIKit.Label(b.transform, "Nomor", act.ToString(), UITheme.FontHeader,
                                       UITheme.Text, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Stretch(num, 0f, 0f, 0f, 0f);
                num.raycastTarget = false;

                _actTabs[i] = b;
            }

            string[] diffs = { "Mudah", "Sedang", "Sulit" };
            UiIcon[] diffIcons = { UiIcon.Mudah, UiIcon.Sedang, UiIcon.Sulit };
            string[] diffInfo =
            {
                "Tingkat paling mudah. Terbuka sejak awal.",
                "Musuh lebih kuat, hadiah lebih besar. Terbuka setelah semua tahap Mudah selesai.",
                "Tingkat paling sulit. Terbuka setelah semua tahap Sedang selesai."
            };

            Sprite[] diffSprites = new Sprite[diffIcons.Length];
            for (int i = 0; i < diffIcons.Length; i++) diffSprites[i] = SpriteFactory.Ui(diffIcons[i]);

            const float DiffSize = 34f, DiffGap = 4f;
            _diffTabs = BuildIconTabs(Body, diffs, diffSprites, diffInfo,
                                      BodyWidth - 3f * DiffSize - 2f * DiffGap, 2f,
                                      DiffSize, DiffGap, SelectDifficulty);

            // ── Peta tegak ──
            Image frame = UIKit.Card(Body, "MapFrame");
            UIKit.TopLeft(frame, 0f, MapY, BodyWidth, MapH);
            _mapFrame = frame;

            _mapImage = UIKit.NewImage(frame.transform, "Map", null, Color.white);
            UIKit.Stretch(_mapImage, 3f, 3f, 3f, 3f);
            _mapImage.type = Image.Type.Simple;
            _mapImage.raycastTarget = false;

            _nodeLayer = UIKit.NewRect(frame.transform, "Nodes");
            UIKit.Stretch(_nodeLayer, 3f, 3f, 3f, 3f);

            BuildNodes();

            _storyText = UIKit.WrapLabel(Body, "", UITheme.FontTiny, UITheme.TextDim);
            UIKit.TopLeft(_storyText, 0f, MapY + MapH + 4f, BodyWidth, 58f);

            BuildSecret();
        }

        // ============================================================
        //  Portal Rahasia: easter egg GameDev (2026-12-02)
        // ============================================================
        /// <summary>Nomor tab Portal Rahasia, sesudah tab Babak 1-3.</summary>
        const int ActRahasia = GameConfig.DungeonCount + 1;

        Image  _mapFrame;
        Button _secretTab, _fightButton;
        RectTransform _secretCard;
        Image  _secretRius;
        Text   _secretSub, _secretChip1, _secretChip2;

        void BuildSecret()
        {
            _secretTab = UIKit.IconButton(Body, "Portal Rahasia", SpriteFactory.SealStoneIcon(SealStone.GameDev),
                                          "Portal Rahasia",
                                          "Lawan " + GameConfig.MrRiusNama + ", bos rahasia Game Development.",
                                          delegate { _act = ActRahasia; Refresh(); }, 3f);
            UIKit.TopLeft(_secretTab, GameConfig.DungeonCount * 58f, 0f, 54f, 38f);

            Image card = UIKit.NewImage(Body, "RahasiaFrame", UISpriteFactory.Card(), Color.white);
            UIKit.TopLeft(card, 0f, MapY, BodyWidth, MapH);
            _secretCard = card.rectTransform;

            RectTransform inner = UIKit.NewRect(card.transform, "Isi");
            UIKit.Stretch(inner, 3f, 3f, 3f, 3f);
            SceneTree.Comp<RectMask2D>(inner);

            Image latar = UIKit.NewImage(inner, "Latar",
                                         UISpriteFactory.VerticalGradient(new Color32(0x04, 0x13, 0x0A, 0xFF),
                                                                          new Color32(0x1A, 0x6B, 0x3A, 0xFF),
                                                                          "rahasia_latar"), Color.white);
            UIKit.Stretch(latar, 0f, 0f, 0f, 0f);
            latar.raycastTarget = false;

            Image sinar = UIKit.NewImage(inner, "Sinar", UISpriteFactory.Sinar(), new Color(0.6f, 1f, 0.75f, 0.35f));
            UIKit.Place(sinar.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                        new Vector2(0f, -150f), new Vector2(360f, 360f));
            sinar.raycastTarget = false;
            SceneTree.Comp<PutarPelan>(sinar);

            Text judul = UIKit.Label(inner, "Judul", "PORTAL RAHASIA", UITheme.FontSmall,
                                     new Color(0.6f, 1f, 0.75f), TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.TopStretch(judul, 6f, 6f, 6f, 18f);

            _secretRius = UIKit.NewImage(inner, "MrRius", SpriteFactory.BossRius(), Color.white);
            UIKit.Place(_secretRius.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                        new Vector2(0f, -26f), new Vector2(200f, 228f));
            _secretRius.preserveAspect = true;
            _secretRius.raycastTarget = false;
            SceneTree.Comp<IdleBreath>(_secretRius);

            Image papan = UIKit.NewImage(inner, "Papan", UISpriteFactory.Banner(), Color.white);
            UIKit.Place(papan.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                        new Vector2(0f, -252f), new Vector2(170f, 30f));
            papan.raycastTarget = false;
            Text nama = UIKit.Label(papan.transform, "Nama", GameConfig.MrRiusNama.ToUpperInvariant(),
                                    UITheme.FontTitle, UITheme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Stretch(nama, 4f, 0f, 4f, 0f);

            _secretSub = UIKit.Label(inner, "Sub", "", UITheme.FontTiny, new Color(0.75f, 1f, 0.82f),
                                     TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.TopStretch(_secretSub, 6f, 6f, 284f, 16f);

            Image syarat = UIKit.NewImage(inner, "Syarat", UISpriteFactory.HudStrip(), Color.white);
            UIKit.TopLeft(syarat, 6f, 306f, 226f, 30f);
            Image syaratIkon = UIKit.NewImage(syarat.transform, "Ikon", SpriteFactory.SealStoneIcon(SealStone.GameDev),
                                              Color.white);
            UIKit.TopLeft(syaratIkon, 4f, 3f, 24f, 24f);
            syaratIkon.preserveAspect = true;
            syaratIkon.raycastTarget = false;
            _secretChip1 = UIKit.WrapLabel(syarat.transform, "", UITheme.FontTiny, UITheme.Text, TextAnchor.MiddleLeft);
            UIKit.Stretch(_secretChip1, 32f, 0f, 4f, 0f);

            Image hadiah = UIKit.NewImage(inner, "Hadiah", UISpriteFactory.HudStrip(), Color.white);
            UIKit.TopLeft(hadiah, 6f, 340f, 226f, 30f);
            _secretChip2 = UIKit.WrapLabel(hadiah.transform, "", UITheme.FontTiny, UITheme.Text, TextAnchor.MiddleLeft);
            UIKit.Stretch(_secretChip2, 8f, 0f, 4f, 0f);

            _fightButton = UIKit.TextButton(inner, "LAWAN", UITheme.FontHeader,
                                            delegate { App.RequestSecretStage(); }, true);
            UIKit.TopLeft(_fightButton, 238f, 306f, 106f, 64f);

            card.gameObject.SetActive(false);
        }

        /// <summary>Dipanggil sebelum jendela dibuka supaya langsung tampil di tab Portal Rahasia.</summary>
        public void PilihRahasia()
        {
            _act = ActRahasia;
        }

        /// <summary>Menampilkan atau menyembunyikan Portal Rahasia. Mengembalikan true bila tab rahasia sedang tampil.</summary>
        bool RefreshSecret()
        {
            bool punya = Profile.batuGameDev;
            _secretTab.gameObject.SetActive(punya);
            if (!punya && _act == ActRahasia) _act = 1;

            bool rahasia = _act == ActRahasia;
            _mapFrame.gameObject.SetActive(!rahasia);
            _secretCard.gameObject.SetActive(rahasia);
            for (int i = 0; i < _diffTabs.Length; i++) _diffTabs[i].gameObject.SetActive(!rahasia);
            UIKit.SetIconActive(_secretTab, rahasia);
            if (!rahasia) return false;

            for (int i = 0; i < _actTabs.Length; i++) UIKit.SetIconActive(_actTabs[i], false);

            bool kalah = Profile.mrRiusKalah;
            StatBlock st = DamageMath.MrRiusStats();
            _secretSub.text = "Bos rahasia Game Development   Nyawa " + UIKit.FormatNumber(Mathf.RoundToInt(st.MaxHp)) +
                              "   Serangan " + UIKit.FormatNumber(Mathf.RoundToInt(st.Attack));
            _secretChip1.text = "Butuh " + GameDatabase.SealNames[(int)SealStone.GameDev] +
                                "\nBatu tidak terpakai";
            _secretChip2.text = kalah ? "Hadiah didapat: Tema Hijau\ndan " + GameDatabase.NamaPenghargaan
                                      : "Hadiah menang pertama:\nTema Hijau GameDev";
            _secretRius.color = kalah ? new Color(0.55f, 0.6f, 0.58f, 1f) : Color.white;

            _fightButton.interactable = !kalah;
            UIKit.SetButtonCaption(_fightButton, kalah ? "SELESAI" : "LAWAN");

            _storyText.text = kalah
                ? GameConfig.MrRiusNama + " sudah kamu kalahkan. Terima kasih sudah menemukan rahasia pembuat game!"
                : "Portal rahasia Game Development. Batu Segel GameDev tidak terpakai saat melawan " +
                  GameConfig.MrRiusNama + ". Bila kalah, masuk lagi lewat tab ini. " +
                  GameConfig.MrRiusNama + " hanya bisa dikalahkan sekali.";
            return true;
        }

        void BuildNodes()
        {
            for (int s = 0; s < GameConfig.StagesPerDungeon; s++)
            {
                int stage = s + 1;
                bool isBoss = stage == GameConfig.BossStageIndex;
                float size = isBoss ? BossNode : Node;

                Vector2 uv = SpriteFactory.MapNodeUv(_act, s);

                Button b = UIKit.TextButton(_nodeLayer, "", UITheme.FontBody,
                                            delegate { OnStagePressed(stage); });
                UIKit.Place((RectTransform)b.transform, uv, uv, new Vector2(0.5f, 0.5f),
                            Vector2.zero, new Vector2(size, size));
                UIKit.HideCaption(b);

                // Simpul terkunci tetap tidak tembus pandang supaya terlihat di
                // atas gambar peta; medalinya sendiri sudah berwarna gelap.
                ColorBlock cb = b.colors;
                cb.disabledColor = new Color(0.85f, 0.85f, 0.85f, 1f);
                b.colors = cb;

                Text num = UIKit.Label(b.transform, stage.ToString(),
                                       isBoss ? UITheme.FontHeader : UITheme.FontBody,
                                       UITheme.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Stretch(num, 0f, 0f, 0f, 0f);
                num.raycastTarget = false;
                _nodeNumber[s] = num;

                // Label "[1-7]" di kanan simpul tidak dipakai lagi sejak peta
                // bergambar (2026-11-11): nomor tahap sudah tertulis di simpulnya.
                // Objeknya tetap dibuat agar susunan scene tidak berubah, lalu
                // disembunyikan.
                _nodeLabel[s] = UIKit.Label(_nodeLayer, "", UITheme.FontTiny, UITheme.Ink,
                                            TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.Place((RectTransform)_nodeLabel[s].transform, uv, uv, new Vector2(0f, 0.5f),
                            new Vector2(size * 0.5f + 5f, 0f), new Vector2(54f, 16f));
                _nodeLabel[s].raycastTarget = false;
                _nodeLabel[s].gameObject.SetActive(false);

                // Bendera penanda tahap yang sedang dimainkan: tiang dan kain
                // merah bertuliskan tahapnya, misalnya "1-8". Letaknya diatur
                // ulang di Refresh karena mengikuti ukuran simpulnya.
                RectTransform flag = UIKit.NewRect(_nodeLayer, "Bendera" + stage);
                UIKit.Place(flag, uv, uv, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

                Image pole = UIKit.NewSolid(flag, "Tiang", UITheme.Ink);
                pole.raycastTarget = false;

                Image cloth = UIKit.NewImage(flag, "Kain", UISpriteFactory.FlagCloth(), Color.white);
                cloth.type = Image.Type.Simple;
                cloth.raycastTarget = false;

                Text tulisan = UIKit.Label(cloth.transform, "Tulisan", "", UITheme.FontTiny,
                                           Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
                tulisan.raycastTarget = false;

                _nodeFlag[s]   = flag;
                _flagPole[s]   = pole.rectTransform;
                _flagCloth[s]  = cloth.rectTransform;
                _flagText[s]   = tulisan;
                _nodeButton[s] = b;

                LayoutFlag(s, size, false);
            }
        }

        /// <summary>
        /// Menempatkan tiang, kain, dan tulisan bendera terhadap pusat simpulnya.
        /// Bendera berkibar ke kanan; bila <paramref name="left"/>, tiangnya di
        /// tepi kiri simpul dan kainnya dicerminkan ke kiri, tulisannya tidak.
        /// Selalu diterapkan, termasuk pada objek dari scene, karena letaknya
        /// bergantung pada ukuran simpul yang sedang tampil.
        /// </summary>
        void LayoutFlag(int s, float nodeSize, bool left)
        {
            float edge = nodeSize * 0.5f;
            float side = left ? -1f : 1f;
            Center(_flagPole[s], new Vector2(0.5f, 0f),
                   new Vector2(side * (edge - 6f), -PoleBelowCenter), new Vector2(PoleW, PoleH));
            Center(_flagCloth[s], new Vector2(0f, 1f),
                   new Vector2(side * (edge - 6f + PoleW * 0.5f), PoleH - PoleBelowCenter - 1f),
                   new Vector2(ClothW, ClothH));
            _flagCloth[s].localScale = new Vector3(side, 1f, 1f);

            RectTransform t = _flagText[s].rectTransform;
            t.anchorMin = Vector2.zero;
            t.anchorMax = Vector2.one;
            t.pivot     = new Vector2(0.5f, 0.5f);
            t.offsetMin = new Vector2(1f, 0f);
            t.offsetMax = new Vector2(-ClothNotch, 0f);
            t.localScale = new Vector3(side, 1f, 1f);
        }

        /// <summary>
        /// Seberapa banyak kain bendera simpul s menutupi simpul lain atau keluar
        /// dari bidang peta bila dikibarkan ke kiri atau ke kanan. Dipakai untuk
        /// memilih sisi bendera yang tidak menutupi tahap lain.
        /// </summary>
        float FlagClash(int s, float nodeSize, bool left)
        {
            Rect field = _nodeLayer.rect;
            Vector2 me = Vector2.Scale(SpriteFactory.MapNodeUv(_act, s), field.size);

            float inner = nodeSize * 0.5f - 6f;
            float x0 = inner, x1 = inner + PoleW * 0.5f + ClothW;
            float y0 = -PoleBelowCenter, y1 = PoleH - PoleBelowCenter;
            Rect flag = left ? Rect.MinMaxRect(me.x - x1, me.y + y0, me.x - x0 + PoleW, me.y + y1)
                             : Rect.MinMaxRect(me.x + x0 - PoleW, me.y + y0, me.x + x1, me.y + y1);

            float clash = 0f;
            if (flag.xMin < 0f)          clash += 100f - flag.xMin;
            if (flag.xMax > field.width) clash += 100f + flag.xMax - field.width;
            if (flag.yMax > field.height) clash += 100f + flag.yMax - field.height;

            for (int j = 0; j < GameConfig.StagesPerDungeon; j++)
            {
                if (j == s) continue;
                float r = (j + 1 == GameConfig.BossStageIndex ? BossNode : Node) * 0.5f + 1f;
                Vector2 c = Vector2.Scale(SpriteFactory.MapNodeUv(_act, j), field.size);
                float dx = Mathf.Max(flag.xMin - c.x, 0f, c.x - flag.xMax);
                float dy = Mathf.Max(flag.yMin - c.y, 0f, c.y - flag.yMax);
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                if (dist < r) clash += r - dist;
            }
            return clash;
        }

        static void Center(RectTransform rt, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot            = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta        = size;
        }

        /// <summary>Memindahkan simpul dan benderanya ke letak jalan pada peta babak ini.</summary>
        static void PlaceOnMap(RectTransform rt, Vector2 uv, float size)
        {
            rt.anchorMin = rt.anchorMax = uv;
            rt.pivot            = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta        = new Vector2(size, size);
        }

        // ============================================================
        //  Aksi
        // ============================================================
        void SelectDifficulty(int diff)
        {
            if (diff > Profile.difficultyUnlocked)
            {
                App.Toast(diff == 1
                    ? "Tingkat Sedang terbuka setelah semua tahap Mudah selesai."
                    : "Tingkat Sulit terbuka setelah semua tahap Sedang selesai.",
                    UITheme.Bad);
                return;
            }
            Profile.selectedDifficulty = diff;
            App.SaveNow();
            Refresh();
        }

        void OnStagePressed(int stage)
        {
            Difficulty diff = (Difficulty)Profile.selectedDifficulty;

            if (!Profile.IsStageUnlocked(diff, _act, stage))
            {
                App.Toast("Tahap " + _act + "-" + stage + " masih terkunci.", UITheme.Bad);
                return;
            }
            if (TrikRahasia(_act, stage, diff))
            {
                KlikRahasia(_act, stage, diff);
                return;
            }
            App.RequestStage(_act, stage, diff);
        }

        // ── Easter egg uji alfa (2026-12-06) ──────────────────────────
        // Simpul tahap 3-3 di peta Sulit yang diklik cepat 3 kali menjatuhkan
        // Batu Segel GameDev, sekali saja. Selama batunya belum didapat, klik
        // pada simpul itu ditunda sebentar untuk menunggu klik berikutnya; bila
        // tidak ada klik lagi, tahapnya dimulai seperti biasa.
        int _klikRahasia;
        float _klikTerakhir = -10f;
        Coroutine _tundaMulai;

        bool TrikRahasia(int act, int stage, Difficulty diff)
        {
            return act == GameConfig.RahasiaBabak && stage == GameConfig.RahasiaTahap &&
                   diff == GameConfig.RahasiaKesulitan && !Profile.batuGameDev;
        }

        void KlikRahasia(int act, int stage, Difficulty diff)
        {
            float now = Time.unscaledTime;
            _klikRahasia = now - _klikTerakhir <= GameConfig.JedaKlikRahasia ? _klikRahasia + 1 : 1;
            _klikTerakhir = now;
            if (_tundaMulai != null) { App.StopCoroutine(_tundaMulai); _tundaMulai = null; }

            if (_klikRahasia >= GameConfig.KlikRahasia)
            {
                _klikRahasia = 0;
                _klikTerakhir = -10f;
                App.Battle.BeriBatuGameDev(Vector3.zero);
                return;
            }
            _tundaMulai = App.StartCoroutine(TundaMulai(act, stage, diff));
        }

        System.Collections.IEnumerator TundaMulai(int act, int stage, Difficulty diff)
        {
            yield return new WaitForSecondsRealtime(GameConfig.JedaKlikRahasia);
            _tundaMulai = null;
            _klikRahasia = 0;
            App.RequestStage(act, stage, diff);
        }

        // ============================================================
        //  Pembaruan
        // ============================================================
        public override void Refresh()
        {
            if (RefreshSecret()) return;
            _act = Mathf.Clamp(_act, 1, GameConfig.DungeonCount);

            Difficulty diff = (Difficulty)Mathf.Clamp(Profile.selectedDifficulty, 0, 2);
            ApplyIconTabState(_actTabs, _act - 1);
            ApplyIconTabState(_diffTabs, (int)diff);

            for (int i = 0; i < 3; i++)
            {
                bool unlocked = i <= Profile.difficultyUnlocked;
                Image g = UIKit.Glyph(_diffTabs[i]);
                if (g != null && !unlocked) g.color = new Color(1f, 1f, 1f, 0.25f);
            }

            _mapImage.sprite = SpriteFactory.ActMap(_act);

            SealStone seal = SealForAct(_act);
            int seals = Profile.CountSeal(seal);

            // Tahap yang sedang dimainkan: babak, nomor tahap, dan tingkat
            // kesulitannya harus sama dengan yang sedang ditampilkan.
            bool diffNow = App.Battle == null || App.Battle.Diff == diff;

            for (int s = 0; s < GameConfig.StagesPerDungeon; s++)
            {
                int stage = s + 1;
                bool cleared  = Profile.IsCleared(diff, _act, stage);
                bool unlocked = Profile.IsStageUnlocked(diff, _act, stage);
                bool isBoss   = stage == GameConfig.BossStageIndex;
                bool isNow    = diffNow && Profile.currentDungeon == _act && Profile.currentStage == stage;

                Button b = _nodeButton[s];
                b.interactable = unlocked;

                // Simpul mengikuti jalan pada peta babak ini; simpul yang sedang
                // dimainkan dibesarkan untuk cincin emasnya.
                float size = (isBoss ? BossNode : Node) + (isNow ? CurrentGrow : 0f);
                Vector2 uv = SpriteFactory.MapNodeUv(_act, s);
                PlaceOnMap((RectTransform)b.transform, uv, size);
                PlaceOnMap(_nodeFlag[s], uv, 0f);

                // 0 terbuka, 1 tuntas, 2 terkunci, 3 bos.
                int state = !unlocked ? 2 : (isBoss ? 3 : (cleared ? 1 : 0));
                Color text = state == 2 ? new Color(0.28f, 0.24f, 0.18f, 1f)
                           : state == 3 ? Color.white : UITheme.Ink;

                UIKit.SetButtonStyle(b, isNow ? UISpriteFactory.MapNodeCurrent(state)
                                              : UISpriteFactory.MapNode(state), text);
                UIKit.SetButtonTint(b, Color.white);
                _nodeNumber[s].color = text;

                _nodeFlag[s].gameObject.SetActive(isNow);
                if (isNow)
                {
                    // Bendera berkibar ke kanan, kecuali bila ke kiri lebih sedikit
                    // menutupi tahap lain atau tepi peta.
                    bool left = FlagClash(s, size, true) < FlagClash(s, size, false);
                    LayoutFlag(s, size, left);
                    _flagText[s].text = _act + "-" + stage;
                    // Bendera digambar paling akhir supaya tidak tertutup simpul lain.
                    _nodeFlag[s].SetAsLastSibling();
                }

                string info;
                if (!unlocked)   info = "Tahap masih terkunci.";
                else if (isBoss) info = "Tahap bos. Butuh 1 " +
                                        GameDatabase.SealNames[(int)seal] +
                                        ", punya " + seals + "." +
                                        (cleared ? "\nSudah selesai." : "");
                else             info = GameConfig.EnemyQuota(_act, stage, diff) + " musuh" +
                                        (cleared ? "\nSudah selesai." : "");
                if (isNow) info += "\nSedang dimainkan.";

                HoverInfo.Attach(b.gameObject, "Tahap " + _act + "-" + stage,
                                 isBoss ? UITheme.Bad : UITheme.Gold, info);
            }

            _storyText.text = DungeonStory(_act) +
                "\nPunya " + seals + " Batu Segel. Tahap ke-10 berisi bos dan butuh 1 Batu Segel.";
        }

        static SealStone SealForAct(int act)
        {
            switch (act)
            {
                case 1:  return SealStone.Fajar;
                case 2:  return SealStone.Senja;
                default: return SealStone.Purnama;
            }
        }

        static string DungeonStory(int dungeon)
        {
            switch (dungeon)
            {
                // Teks pengantar sementara untuk ketiga babak Batavia, sampai
                // bagian Storyline dokumen skripsi diperbarui.
                case 1:  return "Babak 1 - Rakyat memanggil jiwa Sultan Agung, Sultan Ageng, dan " +
                                "Kapitan Jonker untuk menembus Benteng Holandia.";
                case 2:  return "Babak 2 - Pasukan VOC merapat di Teluk Banten. Kegagalan para " +
                                "pahlawan di masa lalu kini menjadi bekal perlawanan.";
                default: return "Babak 3 - Pertempuran terakhir pecah di Pejongkoran. Tuntaskan " +
                                "perlawanan yang dulu runtuh demi tanah Batavia.";
            }
        }
    }
}
