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
                "Emas, Pengalaman, perlengkapan, dan permata tetap tersimpan.",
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
}
