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
        readonly Text[]          _nodeLabel  = new Text[GameConfig.StagesPerDungeon];

        Text _storyText;

        // Tata letak, dalam satuan bidang rancangan 356 x 486.
        const float MapY = 46f, MapH = 378f;
        const float Node = 30f, BossNode = 38f;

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
                Button b = UIKit.IconButton(Body, "Babak " + act, SpriteFactory.ActMap(act),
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

                Text num = UIKit.Label(b.transform, "Nomor", act.ToString(), UITheme.FontHeader,
                                       UITheme.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Stretch(num, 0f, 0f, 0f, 0f);
                num.raycastTarget = false;

                _actTabs[i] = b;
            }

            string[] diffs = { "Mudah", "Sedang", "Sulit" };
            UiIcon[] diffIcons = { UiIcon.Mudah, UiIcon.Sedang, UiIcon.Sulit };
            string[] diffInfo =
            {
                "Tingkat kesulitan pertama. Terbuka sejak awal.",
                "Musuh lebih kuat dan hadiahnya lebih besar. Terbuka setelah seluruh tahap tuntas pada Mudah.",
                "Tingkat kesulitan tertinggi. Terbuka setelah seluruh tahap tuntas pada Sedang."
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

            _mapImage = UIKit.NewImage(frame.transform, "Map", null, Color.white);
            UIKit.Stretch(_mapImage, 3f, 3f, 3f, 3f);
            _mapImage.type = Image.Type.Simple;
            _mapImage.raycastTarget = false;

            _nodeLayer = UIKit.NewRect(frame.transform, "Nodes");
            UIKit.Stretch(_nodeLayer, 3f, 3f, 3f, 3f);

            BuildNodes();

            _storyText = UIKit.WrapLabel(Body, "", UITheme.FontTiny, UITheme.TextDim);
            UIKit.TopLeft(_storyText, 0f, MapY + MapH + 4f, BodyWidth, 58f);
        }

        void BuildNodes()
        {
            for (int s = 0; s < GameConfig.StagesPerDungeon; s++)
            {
                int stage = s + 1;
                bool isBoss = stage == GameConfig.BossStageIndex;
                float size = isBoss ? BossNode : Node;

                Vector2 uv = SpriteFactory.MapNodeUv(s);

                Button b = UIKit.TextButton(_nodeLayer, "", UITheme.FontBody,
                                            delegate { OnStagePressed(stage); });
                UIKit.Place((RectTransform)b.transform, uv, uv, new Vector2(0.5f, 0.5f),
                            Vector2.zero, new Vector2(size, size));
                UIKit.HideCaption(b);

                Text num = UIKit.Label(b.transform, stage.ToString(),
                                       isBoss ? UITheme.FontHeader : UITheme.FontBody,
                                       UITheme.Ink, TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.Stretch(num, 0f, 0f, 0f, 0f);
                num.raycastTarget = false;
                _nodeNumber[s] = num;

                // Label "[1-7]" di kanan simpul, seperti pada acuan.
                _nodeLabel[s] = UIKit.Label(_nodeLayer, "", UITheme.FontTiny, UITheme.Ink,
                                            TextAnchor.MiddleLeft, FontStyle.Bold);
                UIKit.Place((RectTransform)_nodeLabel[s].transform, uv, uv, new Vector2(0f, 0.5f),
                            new Vector2(size * 0.5f + 5f, 0f), new Vector2(54f, 16f));
                _nodeLabel[s].raycastTarget = false;

                // Bendera penanda tahap yang sedang dituju: tiang dan kain merah.
                RectTransform flag = UIKit.NewRect(_nodeLayer, "Bendera" + stage);
                UIKit.Place(flag, uv, uv, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

                Image pole = UIKit.NewSolid(flag, "Tiang", UITheme.Ink);
                UIKit.Place((RectTransform)pole.transform,
                            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0f),
                            new Vector2(-2f, size * 0.5f), new Vector2(3f, 20f));
                pole.raycastTarget = false;

                Image cloth = UIKit.NewSolid(flag, "Kain", UITheme.Bad);
                UIKit.Place((RectTransform)cloth.transform,
                            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 1f),
                            new Vector2(-1f, size * 0.5f + 20f), new Vector2(14f, 9f));
                cloth.raycastTarget = false;

                _nodeFlag[s]   = flag;
                _nodeButton[s] = b;
            }
        }

        // ============================================================
        //  Aksi
        // ============================================================
        void SelectDifficulty(int diff)
        {
            if (diff > Profile.difficultyUnlocked)
            {
                App.Toast(diff == 1
                    ? "Tingkat Sedang terbuka setelah seluruh tahap tuntas pada Mudah."
                    : "Tingkat Sulit terbuka setelah seluruh tahap tuntas pada Sedang.",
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
            App.RequestStage(_act, stage, diff);
        }

        // ============================================================
        //  Pembaruan
        // ============================================================
        public override void Refresh()
        {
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

            for (int s = 0; s < GameConfig.StagesPerDungeon; s++)
            {
                int stage = s + 1;
                bool cleared  = Profile.IsCleared(diff, _act, stage);
                bool unlocked = Profile.IsStageUnlocked(diff, _act, stage);
                bool isBoss   = stage == GameConfig.BossStageIndex;
                bool isNow    = Profile.currentDungeon == _act && Profile.currentStage == stage;

                Button b = _nodeButton[s];
                b.interactable = unlocked;

                // 0 terbuka, 1 tuntas, 2 terkunci, 3 bos.
                int state = !unlocked ? 2 : (isBoss ? 3 : (cleared ? 1 : 0));
                Color text = state == 2 ? new Color(0.28f, 0.24f, 0.18f, 1f)
                           : state == 3 ? Color.white : UITheme.Ink;

                UIKit.SetButtonStyle(b, UISpriteFactory.MapNode(state), text);
                UIKit.SetButtonTint(b, Color.white);
                _nodeNumber[s].color = text;

                _nodeLabel[s].text  = "[" + _act + "-" + stage + "]";
                _nodeLabel[s].color = unlocked ? UITheme.Ink : new Color(0.16f, 0.13f, 0.09f, 0.45f);

                _nodeFlag[s].gameObject.SetActive(isNow);

                string info;
                if (!unlocked)   info = "Tahap masih terkunci.";
                else if (isBoss) info = "Tahap bos. Memerlukan satu " +
                                        GameDatabase.SealNames[(int)seal] +
                                        ", dimiliki " + seals + "." +
                                        (cleared ? "\nSudah dituntaskan." : "");
                else             info = GameConfig.EnemyQuota(_act, stage, diff) + " musuh" +
                                        (cleared ? "\nSudah dituntaskan." : "");

                HoverInfo.Attach(b.gameObject, "Tahap " + _act + "-" + stage,
                                 isBoss ? UITheme.Bad : UITheme.Gold, info);
            }

            _storyText.text = DungeonStory(_act) +
                "\nBatu Segel dimiliki " + seals + ". Tahap ke-10 berisi bos dan memerlukan satu Batu Segel.";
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
