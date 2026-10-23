using UnityEngine;
using UnityEngine.UI;

namespace MiniBarHeroes
{
    /// <summary>
    /// Jendela Jeda (Gambar 3.52), muncul ketika pemain menekan Esc. Pertarungan
    /// dihentikan sementara dan pemain dapat melanjutkan, mengulang tahap,
    /// kembali ke Portal, atau keluar dari permainan. Disusun untuk jendela
    /// menu tegak yang sama dengan menu lain.
    /// </summary>
    public class PauseScreen : UIScreen
    {
        Text _stageInfo, _statsInfo;

        protected override void BuildBody()
        {
            Image card = Section("PauseCard", 0f, 0f, BodyWidth, BodyHeight, null);

            _stageInfo = UIKit.WrapLabel(card.transform, "", UITheme.FontHeader, UITheme.Gold,
                                         TextAnchor.UpperCenter);
            _stageInfo.fontStyle = FontStyle.Bold;
            UIKit.TopStretch(_stageInfo, 12f, 12f, 16f, 44f);

            _statsInfo = UIKit.WrapLabel(card.transform, "", UITheme.FontSmall, UITheme.TextDim,
                                         TextAnchor.UpperCenter);
            UIKit.TopStretch(_statsInfo, 12f, 12f, 66f, 60f);

            float y = 150f;
            AddButton(card, "LANJUTKAN", ref y, delegate { App.CloseScreen(); }, true);
            AddButton(card, "ULANGI TAHAP", ref y, delegate { App.RestartCurrentStage(); }, false);
            AddButton(card, "KEMBALI KE PORTAL", ref y, delegate { App.OpenScreen(ScreenId.Portal); }, false);
            AddButton(card, "KELUAR", ref y, delegate { App.QuitGame(); }, false);
        }

        void AddButton(Image card, string caption, ref float y,
                       UnityEngine.Events.UnityAction act, bool primary)
        {
            Button b = UIKit.TextButton(card.transform, caption, UITheme.FontBody, act, primary);
            UIKit.TopStretch(b, 40f, 40f, y, 40f);
            y += 50f;
        }

        public override void Refresh()
        {
            BattleManager b = App.Battle;
            string stage = b != null ? b.Dungeon + "-" + b.Stage : "-";
            string diff  = b != null ? UIManager.DifficultyName(b.Diff) : "-";

            _stageInfo.text = "PERMAINAN DIJEDA\nTahap " + stage + "   " + diff;
            _statsInfo.text =
                "Emas  " + UIKit.FormatNumber(Profile.gold) + "\n" +
                "Total musuh dikalahkan  " + UIKit.FormatNumber(Profile.totalKills) + "\n" +
                "Total Emas diperoleh  " + UIKit.FormatNumber(Profile.totalGoldEarned);
        }
    }

    /// <summary>
    /// Jendela Gugur (Gambar 3.53): ringkasan sesi dalam bentuk daftar baris dan
    /// hitung mundur singkat sebelum tahap diulang secara otomatis. Tidak ada
    /// sumber daya yang hilang.
    /// </summary>
    public class DeathScreen : UIScreen
    {
        public const float RestartDelay = 6f;

        readonly Text[] _rowValue = new Text[5];
        Text  _countdown;
        float _timer;

        static readonly string[] RowNames =
        {
            "Tahap tercapai", "Musuh dikalahkan", "Emas diperoleh",
            "Pengalaman diperoleh", "Peti Harta didapat"
        };

        protected override void BuildBody()
        {
            Image card = Section("DeathCard", 0f, 0f, BodyWidth, BodyHeight, null);

            Text head = UIKit.Label(card.transform, "SELURUH PAHLAWAN GUGUR", 20, UITheme.Bad,
                                    TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.TopStretch(head, 10f, 10f, 14f, 28f);

            for (int i = 0; i < RowNames.Length; i++)
            {
                Image row = UIKit.Slot(card.transform, "Row" + i);
                UIKit.TopStretch(row, 14f, 14f, 52f + i * 36f, 30f);

                Text name = UIKit.Label(row.transform, RowNames[i], UITheme.FontSmall, UITheme.TextDim);
                UIKit.Stretch(name, 10f, 0f, 150f, 0f);

                _rowValue[i] = UIKit.Label(row.transform, "", UITheme.FontSmall, UITheme.Text,
                                           TextAnchor.MiddleRight, FontStyle.Bold);
                UIKit.Stretch(_rowValue[i], 150f, 0f, 10f, 0f);
            }

            Text note = UIKit.WrapLabel(card.transform,
                "Emas, Pengalaman, perlengkapan, dan Batu Magis tetap tersimpan.",
                UITheme.FontTiny, UITheme.TextFaint, TextAnchor.UpperCenter);
            UIKit.TopStretch(note, 14f, 14f, 238f, 34f);

            _countdown = UIKit.Label(card.transform, "", UITheme.FontHeader, UITheme.Gold,
                                     TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.TopStretch(_countdown, 10f, 10f, 276f, 24f);

            Button now = UIKit.TextButton(card.transform, "ULANGI SEKARANG", UITheme.FontBody,
                                          delegate { App.RestartCurrentStage(); }, true);
            UIKit.TopStretch(now, 30f, 30f, 330f, 38f);

            Button portal = UIKit.TextButton(card.transform, "KEMBALI KE PORTAL", UITheme.FontBody,
                                             delegate { App.OpenScreen(ScreenId.Portal); });
            UIKit.TopStretch(portal, 30f, 30f, 376f, 38f);
        }

        public override void Show()
        {
            _timer = RestartDelay;
            base.Show();
        }

        public override void Refresh()
        {
            BattleManager b = App.Battle;
            if (b == null) return;

            _rowValue[0].text = b.Dungeon + "-" + b.Stage + "  " + UIManager.DifficultyName(b.Diff);
            _rowValue[1].text = b.IsBossStage
                ? b.KillsThisStage.ToString()
                : b.KillsThisStage + " / " + b.QuotaTotal;
            _rowValue[2].text = UIKit.FormatNumber(b.GoldThisStage);
            _rowValue[3].text = UIKit.FormatNumber(b.ExpThisStage);
            _rowValue[4].text = b.ChestsThisStage.ToString();
        }

        public void Tick(float dt)
        {
            if (!Visible) return;
            _timer -= dt;
            _countdown.text = "Mengulang tahap dalam " + Mathf.Max(0, Mathf.CeilToInt(_timer)) + " detik";
            if (_timer <= 0f) App.RestartCurrentStage();
        }
    }

    /// <summary>
    /// Jendela Hadiah Saat Ditinggal (Gambar 3.7 dan state HADIAH SAAT
    /// DITINGGAL pada Gambar 3.8). Muncul sekali saat permainan dibuka bila
    /// permainan sempat ditutup lebih dari satu menit, sementara pertarungan
    /// tetap berjalan di belakangnya. Hadiahnya mengikuti Persamaan 3.1:
    /// Rmaks x min(t, 8 jam) / 8 jam, yaitu paling banyak 8.000 Emas dan
    /// 10.000 Pengalaman untuk setiap pahlawan.
    /// </summary>
    public class OfflineRewardScreen : UIScreen
    {
        Text  _duration, _percent, _gold, _exp;
        Image _bar;

        protected override float WindowHeight { get { return 410f; } }
        protected override float BottomMargin { get { return 14f; } }
        protected override float BannerWidth  { get { return 300f; } }

        protected override void BuildBody()
        {
            float w = BodyWidth;

            Image card = UIKit.Card(Body, "AwayCard");
            UIKit.TopLeft(card, 0f, 0f, w, 140f);

            Text hello = UIKit.Label(card.transform, "Sapa", "Selamat datang kembali!", UITheme.FontHeader,
                                     UITheme.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.TopStretch(hello, 10f, 10f, 10f, 22f);

            Text away = UIKit.Label(card.transform, "Keterangan", "Permainan ditinggalkan selama",
                                    UITheme.FontSmall, UITheme.TextDim, TextAnchor.MiddleCenter);
            UIKit.TopStretch(away, 10f, 10f, 38f, 18f);

            _duration = UIKit.Label(card.transform, "Lama", "", 26, UITheme.Text,
                                    TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.TopStretch(_duration, 10f, 10f, 58f, 32f);

            Text cap = UIKit.Label(card.transform, "Batas", "Batas hadiah: " +
                                   Mathf.RoundToInt(GameConfig.OfflineCapHours) + " jam",
                                   UITheme.FontTiny, UITheme.TextDim);
            UIKit.TopLeft(cap, 14f, 96f, 200f, 14f);

            _percent = UIKit.Label(card.transform, "Persen", "", UITheme.FontTiny, UITheme.TextDim,
                                   TextAnchor.MiddleRight);
            UIKit.TopRight(_percent, 14f, 96f, 80f, 14f);

            RectTransform track = UIKit.NewRect(card.transform, "Bilah");
            UIKit.TopStretch(track, 14f, 14f, 114f, 12f);
            _bar = UIKit.ProgressBar(track, UITheme.Gold);

            _gold = RewardRow("BarisEmas", 150f, SpriteFactory.CoinIcon(),
                              "Emas", null);
            _exp  = RewardRow("BarisPengalaman", 204f, SpriteFactory.ExpIcon(),
                              "Pengalaman", "untuk setiap pahlawan");

            Text foot = UIKit.WrapLabel(Body,
                "Hadiah dihitung dari lama permainan ditutup dan berhenti bertambah setelah " +
                Mathf.RoundToInt(GameConfig.OfflineCapHours) + " jam (paling banyak " +
                UIKit.FormatNumber(GameConfig.OfflineMaxGold) + " Emas dan " +
                UIKit.FormatNumber(GameConfig.OfflineMaxExp) + " Pengalaman). Peti Harta tidak ikut terkumpul.",
                UITheme.FontTiny, UITheme.TextFaint, TextAnchor.UpperCenter);
            UIKit.TopLeft(foot, 4f, 258f, w - 8f, 48f);

            Button take = UIKit.TextButton(Body, "AMBIL HADIAH", UITheme.FontBody,
                                           delegate { App.CloseScreen(); }, true);
            UIKit.TopLeft(take, 30f, 308f, w - 60f, 42f);
        }

        Text RewardRow(string name, float y, Sprite icon, string label, string sub)
        {
            Image row = UIKit.Slot(Body, name);
            UIKit.TopLeft(row, 0f, y, BodyWidth, 46f);

            Image ico = UIKit.NewImage(row.transform, "Ikon", icon, Color.white);
            UIKit.TopLeft(ico, 10f, 8f, 30f, 30f);
            ico.preserveAspect = true;
            ico.raycastTarget  = false;

            Text nameText = UIKit.Label(row.transform, "Nama", label, UITheme.FontBody, UITheme.TextDim);
            UIKit.TopLeft(nameText, 50f, sub == null ? 13f : 5f, 180f, 20f);

            if (sub != null)
            {
                Text subText = UIKit.Label(row.transform, "Keterangan", sub, UITheme.FontTiny, UITheme.TextFaint);
                UIKit.TopLeft(subText, 50f, 25f, 180f, 16f);
            }

            Text value = UIKit.Label(row.transform, "Nilai", "", 20, UITheme.Good,
                                     TextAnchor.MiddleRight, FontStyle.Bold);
            UIKit.TopRight(value, 12f, 10f, 140f, 26f);
            return value;
        }

        public override void Refresh()
        {
            OfflineReward r = App.PendingOfflineReward;
            float cap = GameConfig.OfflineCapHours * 3600f;
            float ratio = Mathf.Clamp01(r.Seconds / cap);

            _duration.text = SaveSystem.FormatDuration(r.Seconds);
            _percent.text  = Mathf.RoundToInt(ratio * 100f) + "%";
            _bar.fillAmount = ratio;
            _gold.text = "+" + UIKit.FormatNumber(r.Gold);
            _exp.text  = "+" + UIKit.FormatNumber(r.Exp);
        }

        /// <summary>
        /// Jendela ini bisa tertutup lewat AMBIL HADIAH, tombol X, Esc, atau
        /// karena jendela lain dibuka. Apa pun caranya, hadiahnya diambil.
        /// </summary>
        public override void Hide()
        {
            bool tadi = Visible;
            base.Hide();
            if (tadi) App.ClaimOfflineReward();
        }
    }
}
