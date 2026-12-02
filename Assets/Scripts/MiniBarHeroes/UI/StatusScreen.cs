using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MiniBarHeroes
{
    /// <summary>
    /// Jendela Status pada jendela menu tegak: kartu potret, sembilan baris
    /// status total yang memisahkan nilai dasar dari tambahan barang, lalu dua
    /// kotak kemampuan otomatis. Efek dan jeda kemampuan muncul saat kotaknya
    /// di-hover.
    /// </summary>
    public class StatusScreen : UIScreen
    {
        int _heroIndex;
        Button[] _heroTabs;

        Image _portrait, _expBar;
        Text  _heroName, _heroLevel, _expText, _roleText;

        readonly Text[] _statValue = new Text[9];
        readonly Text[] _statBonus = new Text[9];

        readonly Image[] _skillBox  = new Image[2];
        readonly Image[] _skillIcon = new Image[2];
        readonly Text[]  _skillName = new Text[2];

        static readonly StatType[] StatOrder =
        {
            StatType.MaxHp, StatType.BonusAttack, StatType.Armor, StatType.AttackSpeed,
            StatType.CritChance, StatType.CritDamage, StatType.CooldownRed,
            StatType.MoveSpeed, StatType.Dodge
        };

        static readonly string[] StatNames =
        {
            "Nyawa", "Serangan", "Pertahanan", "Kecepatan Serang",
            "Peluang Kritis", "Kekuatan Kritis", "Pengurang Waktu Tunggu",
            "Kecepatan Gerak", "Peluang Menghindar"
        };

        // Tata letak, dalam satuan bidang rancangan 356 x 486.
        const float CardY  = 40f,  CardH  = 140f;
        const float StatY  = 186f, StatH  = 186f, RowH = 18f;
        const float SkillY = 378f, SkillH = 104f, SkillBox = 60f;

        protected override void BuildBody()
        {
            // Tab pahlawan memakai potret kelasnya masing-masing.
            _heroTabs = new Button[GameConfig.HeroCount];
            for (int i = 0; i < GameConfig.HeroCount; i++)
            {
                int idx = i;
                HeroClass k = (HeroClass)TabToHero(i);
                HeroDef def = GameDatabase.Hero(k);

                Button b = UIKit.IconButton(Body, def.ClassName, SpriteFactory.Portrait(k),
                                            def.Name, def.ClassName + ". " + def.Description,
                                            delegate { _heroIndex = TabToHero(idx); Refresh(); }, 4f);
                UIKit.TopLeft(b, i * 38f, 0f, 34f, 34f);
                _heroTabs[i] = b;
            }

            BuildHeroCard();
            BuildStatCard();
            BuildSkillCard();
        }

        static int TabToHero(int t)
        {
            switch (t)
            {
                case 0:  return (int)HeroClass.Tanker;
                case 1:  return (int)HeroClass.Warrior;
                default: return (int)HeroClass.Thrower;
            }
        }

        static int HeroToTab(int heroIndex)
        {
            switch ((HeroClass)heroIndex)
            {
                case HeroClass.Tanker:  return 0;
                case HeroClass.Warrior: return 1;
                default:                 return 2;
            }
        }

        void BuildHeroCard()
        {
            float w = BodyWidth;

            Image card = UIKit.Card(Body, "HeroCard");
            UIKit.TopLeft(card, 0f, CardY, w, CardH);

            Image frame = UIKit.Slot(card.transform, "PortraitFrame");
            UIKit.TopLeft(frame, 10f, 11f, 80f, 96f);
            _portrait = UIKit.NewImage(frame.transform, "Portrait", null, Color.white);
            UIKit.Stretch(_portrait, 6f, 6f, 6f, 6f);
            _portrait.preserveAspect = true;
            _portrait.raycastTarget = false;

            _heroName = UIKit.Label(card.transform, "", UITheme.FontHeader, UITheme.Text,
                                    TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.TopLeft(_heroName, 100f, 10f, w - 110f, 22f);

            _heroLevel = UIKit.Label(card.transform, "", UITheme.FontSmall, UITheme.Gold,
                                     TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.TopLeft(_heroLevel, 100f, 33f, w - 110f, 17f);

            Image track = UIKit.NewImage(card.transform, "ExpTrack", UISpriteFactory.BarTrack(), Color.white);
            UIKit.TopLeft(track, 100f, 54f, w - 114f, 8f);
            _expBar = UIKit.ProgressBar(track.transform, UITheme.BarExp);

            _expText = UIKit.Label(card.transform, "", UITheme.FontTiny, UITheme.TextFaint);
            UIKit.TopLeft(_expText, 100f, 65f, w - 110f, 15f);

            // Tiga baris keterangan peran muat utuh sampai tepi bawah kartu.
            _roleText = UIKit.WrapLabel(card.transform, "", UITheme.FontTiny, UITheme.TextDim);
            UIKit.TopLeft(_roleText, 100f, 82f, w - 110f, 56f);
        }

        void BuildStatCard()
        {
            Image card = Section("StatCard", 0f, StatY, BodyWidth, StatH, "STATUS TOTAL");

            for (int i = 0; i < StatOrder.Length; i++)
            {
                float y = 24f + i * RowH;

                Text name = UIKit.Label(card.transform, StatNames[i], UITheme.FontSmall, UITheme.Text);
                UIKit.TopLeft(name, 10f, y, 170f, 18f);

                _statValue[i] = UIKit.Label(card.transform, "", UITheme.FontSmall, UITheme.Text,
                                            TextAnchor.MiddleRight, FontStyle.Bold);
                UIKit.TopRight(_statValue[i], 56f, y, 80f, 18f);

                _statBonus[i] = UIKit.Label(card.transform, "", UITheme.FontSmall, UITheme.Good,
                                            TextAnchor.MiddleRight);
                UIKit.TopRight(_statBonus[i], 10f, y, 46f, 18f);
            }
        }

        /// <summary>
        /// Dua kotak kemampuan beserta namanya. Efek dan jeda tidak dicetak di
        /// layar, melainkan muncul sebagai tooltip ketika kotaknya di-hover.
        /// </summary>
        void BuildSkillCard()
        {
            float w = BodyWidth;
            Image card = Section("SkillCard", 0f, SkillY, w, SkillH, "KEMAMPUAN OTOMATIS");

            // Tiap kemampuan menempati separuh lebar kartu, sehingga nama yang
            // panjang seperti SERANGAN BERUNTUN tidak bertabrakan.
            float half = w * 0.5f;
            float nameW = half - 8f;

            for (int i = 0; i < 2; i++)
            {
                float center = half * 0.5f + i * half;
                float x = center - SkillBox * 0.5f;

                Image box = UIKit.Slot(card.transform, "Kemampuan" + i);
                UIKit.TopLeft(box, x, 24f, SkillBox, SkillBox);
                _skillBox[i] = box;

                _skillIcon[i] = UIKit.NewImage(box.transform, "Icon", null, Color.white);
                UIKit.Stretch(_skillIcon[i], 8f, 8f, 8f, 8f);
                _skillIcon[i].preserveAspect = true;
                _skillIcon[i].raycastTarget = false;

                _skillName[i] = UIKit.Label(card.transform, "", UITheme.FontTiny, UITheme.Gold,
                                            TextAnchor.MiddleCenter, FontStyle.Bold);
                UIKit.TopLeft(_skillName[i], center - nameW * 0.5f, 86f, nameW, 18f);
            }
        }

        public override void Refresh()
        {
            ApplyIconTabState(_heroTabs, HeroToTab(_heroIndex));

            HeroSave hs = Profile.heroes[_heroIndex];
            HeroDef def = GameDatabase.Hero(hs.Klass);
            StatBlock total = Profile.ComputeStats(_heroIndex);
            StatBlock bare  = Profile.ComputeBaseStats(_heroIndex);

            _portrait.sprite = SpriteFactory.Hero(hs.Klass);
            _heroName.text   = def.Name;
            _heroLevel.text  = def.ClassName + "   Tingkat " + hs.Level + " / " + GameConfig.MaxHeroLevel;
            _roleText.text   = def.Description;

            float cum  = GameConfig.CumulativeExp(hs.Level);
            float need = GameConfig.ExpToNextLevel(hs.Level);
            _expBar.fillAmount = need <= 0f ? 1f : Mathf.Clamp01((hs.exp - cum) / need);
            _expText.text = hs.Level >= GameConfig.MaxHeroLevel
                ? "Tingkat tertinggi"
                : UIKit.FormatNumber((long)(hs.exp - cum)) + " / " + UIKit.FormatNumber((long)need) + " Pengalaman";

            for (int i = 0; i < StatOrder.Length; i++)
            {
                StatType t = StatOrder[i];
                float v = total.Get(t);
                float d = v - bare.Get(t);

                bool percent  = GameDatabase.IsPercentStat(t);
                bool cdr      = t == StatType.CooldownRed;
                bool decimals = t == StatType.AttackSpeed || t == StatType.MoveSpeed;

                _statValue[i].text = percent
                    ? (cdr ? "-" : "") + UIKit.FormatDecimal(v) + "%"
                    : (decimals ? UIKit.FormatDecimal(v) : UIKit.FormatNumber(GameConfig.RoundDisplay(v)));

                if (Mathf.Abs(d) < 0.05f)
                {
                    _statBonus[i].text  = "+0";
                    _statBonus[i].color = UITheme.TextFaint;
                }
                else
                {
                    _statBonus[i].text = percent
                        ? (cdr ? "-" : "+") + UIKit.FormatDecimal(d) + "%"
                        : "+" + (decimals ? UIKit.FormatDecimal(d)
                                          : UIKit.FormatNumber(GameConfig.RoundDisplay(d)));
                    _statBonus[i].color = UITheme.Good;
                }
            }

            List<SkillDef> skills = GameDatabase.SkillsOf(hs.Klass);
            skills.Sort(delegate (SkillDef a, SkillDef b) { return a.Cooldown.CompareTo(b.Cooldown); });

            for (int i = 0; i < _skillBox.Length; i++)
            {
                bool has = i < skills.Count;
                _skillBox[i].gameObject.SetActive(has);
                _skillName[i].gameObject.SetActive(has);
                if (!has) continue;

                SkillDef sk = skills[i];
                float cd = total.EffectiveCooldown(sk.Cooldown);

                _skillIcon[i].sprite = SpriteFactory.SkillIcon(sk);
                _skillName[i].text   = sk.Name.ToUpperInvariant();

                // Efek dan jeda hanya muncul saat kotaknya di-hover.
                HoverInfo.Attach(_skillBox[i].gameObject, sk.Name.ToUpperInvariant(), UITheme.Gold,
                                 sk.Effect + "\n\nWaktu tunggu dasar " +
                                 UIKit.FormatDecimal(sk.Cooldown) + " detik" +
                                 (Mathf.Abs(cd - sk.Cooldown) > 0.05f
                                    ? "\nWaktu tunggu sekarang " + UIKit.FormatDecimal(cd) + " detik" : "") +
                                 "\n\nDipakai otomatis begitu waktu tunggu habis.");
            }
        }
    }
}
