using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

namespace MiniBarHeroes
{
    /// <summary>
    /// Pratinjau isi permainan di dalam Editor.
    ///
    /// Dipasang pada objek Mini Bar Heroes. Selama tidak berada di Play Mode,
    /// komponen ini menyusun kerangka permainan (kamera, arena, dan seluruh
    /// jendela menu), menampilkan jendela Pahlawan, lalu menambahkan gambar
    /// pahlawan beserta musuh atau bos sebagai objek pratinjau. Dengan begitu
    /// seluruh isi permainan terlihat di jendela Hierarchy dan langsung
    /// tergambar di Scene serta Game view tanpa menekan Play.
    ///
    /// Pratinjau hanya gambar, bukan permainan yang berjalan: tombolnya baru
    /// dapat diklik setelah Play ditekan. Tulisan kecil di tengah atas pita
    /// arena mengingatkan hal itu.
    ///
    /// Seluruh objek yang dibuat pratinjau ditandai DontSave dan dibersihkan
    /// tepat sebelum scene disimpan, sehingga berkas scene hanya berisi kerangka
    /// tetap permainan.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(GameApp))]
    public class MbhScenePreview : MonoBehaviour
    {
        /// <summary>Nama objek yang menampung gambar pratinjau karakter.</summary>
        public const string RootName = "Pratinjau";

        /// <summary>Nama dan isi tulisan penanda di tengah atas pita arena.</summary>
        public const string LabelName = "Penanda Pratinjau";
        public const string LabelText = "Pratinjau Editor - tekan Play untuk bermain";

        [Tooltip("Babak yang dipakai pratinjau di Editor.")]
        [Range(1, 3)]
        public int previewDungeon = 1;

        [Tooltip("Tahap yang dipakai pratinjau. Tahap 10 menampilkan bos.")]
        [Range(1, 10)]
        public int previewStage = 1;

        [Tooltip("Hilangkan centang bila pratinjau tidak ingin digambar di Editor.")]
        public bool showPreview = true;

#if UNITY_EDITOR
        readonly HashSet<int> _objekTetap = new HashSet<int>();

        void OnEnable()
        {
            if (Application.isPlaying)
            {
                Bersihkan();
                return;
            }

            EditorSceneManager.sceneSaving -= SebelumDisimpan;
            EditorSceneManager.sceneSaving += SebelumDisimpan;
            EditorSceneManager.sceneSaved  -= SesudahDisimpan;
            EditorSceneManager.sceneSaved  += SesudahDisimpan;
            Jadwalkan();
        }

        void OnValidate()
        {
            if (Application.isPlaying) return;
            Jadwalkan();
        }

        void OnDisable()
        {
            EditorApplication.delayCall -= Rebuild;
            EditorSceneManager.sceneSaving -= SebelumDisimpan;
            EditorSceneManager.sceneSaved  -= SesudahDisimpan;
        }

        void Jadwalkan()
        {
            EditorApplication.delayCall -= Rebuild;
            EditorApplication.delayCall += Rebuild;
        }

        // Scene disimpan tanpa objek pratinjau, lalu pratinjaunya disusun lagi.
        void SebelumDisimpan(UnityEngine.SceneManagement.Scene scene, string path) { Bersihkan(); }
        void SesudahDisimpan(UnityEngine.SceneManagement.Scene scene) { Jadwalkan(); }

        /// <summary>
        /// Menyusun ulang seluruh pratinjau. Dipanggil otomatis saat scene
        /// dibuka atau kode diperbarui, dan lewat menu Mini Bar Heroes.
        /// </summary>
        public void Rebuild()
        {
            if (this == null || Application.isPlaying) return;

            Bersihkan();
            if (!showPreview || !isActiveAndEnabled) return;

            GameApp app = GetComponent<GameApp>();
            if (app == null) return;

            // Kerangka tetap permainan; objek di sini memang boleh tersimpan.
            app.BuildSceneTreeForEditor();

            // Mulai dari sini semua objek baru hanya milik pratinjau.
            CatatObjekTetap();

            UIScreen main = app.UI != null ? app.UI.Screen(ScreenId.Loadout) : null;
            if (main != null) main.Show();

            BuildArena(app);
            BuildUnits(app);
            BuildLabel(app);

            TandaiObjekPratinjau();
        }

        /// <summary>
        /// Menghapus seluruh objek pratinjau dan menutup kembali jendela menu,
        /// sehingga scene kembali berisi kerangka tetapnya saja.
        /// </summary>
        public void Bersihkan()
        {
            Transform old = transform.Find(RootName);
            if (old != null) SceneTree.Kill(old.gameObject);

            GameApp app = GetComponent<GameApp>();
            if (app == null) return;

            BattleManager battle = app.Battle;
            if (battle != null && battle.Arena != null) ClearChildren(battle.Arena.transform);

            if (app.UI == null) return;
            if (app.UI.HudLayer != null)
            {
                Transform label = app.UI.HudLayer.Find(LabelName);
                if (label != null) SceneTree.Kill(label.gameObject);
            }

            foreach (ScreenId id in System.Enum.GetValues(typeof(ScreenId)))
            {
                UIScreen s = app.UI.Screen(id);
                if (s == null || s.RootRect == null) continue;

                s.Hide();
                s.RootRect.gameObject.SetActive(false);
                BuangObjekSementara(s.RootRect);
            }
        }

        /// <summary>Menghapus objek bertanda DontSave di bawah sebuah cabang.</summary>
        static void BuangObjekSementara(Transform root)
        {
            List<GameObject> buang = new List<GameObject>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t != root && t.gameObject.hideFlags == HideFlags.DontSave) buang.Add(t.gameObject);

            for (int i = buang.Count - 1; i >= 0; i--) SceneTree.Kill(buang[i]);
        }

        void CatatObjekTetap()
        {
            _objekTetap.Clear();
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                _objekTetap.Add(t.GetInstanceID());
        }

        void TandaiObjekPratinjau()
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                if (!_objekTetap.Contains(t.GetInstanceID()))
                    t.gameObject.hideFlags = HideFlags.DontSave;
        }

        void BuildArena(GameApp app)
        {
            BattleManager battle = app.Battle;
            if (battle == null || battle.Arena == null) return;

            int d = Mathf.Clamp(previewDungeon, 1, GameConfig.DungeonCount);
            battle.ApplyGroundLine(d);
            battle.Arena.Build(d, battle.HalfWidth, battle.TopY, battle.BottomY);
        }

        void BuildUnits(GameApp app)
        {
            BattleManager battle = app.Battle;
            if (battle == null) return;

            GameObject root = new GameObject(RootName);
            root.transform.SetParent(transform, false);

            for (int pos = 0; pos < GameConfig.HeroCount; pos++)
            {
                int heroIndex = app.Profile != null ? app.Profile.HeroAtPosition(pos) : pos;
                HeroClass k = (HeroClass)Mathf.Clamp(heroIndex, 0, GameConfig.HeroCount - 1);

                AddSprite(root.transform, "Pahlawan " + GameDatabase.Hero(k).Name,
                          SpriteFactory.Hero(k), battle.AnchorFor(pos),
                          GameConfig.HeroWorldHeight, 20, false);
            }

            int dungeon = Mathf.Clamp(previewDungeon, 1, GameConfig.DungeonCount);

            if (previewStage >= GameConfig.BossStageIndex)
            {
                AddSprite(root.transform, "Bos " + GameConfig.BossNames[dungeon - 1],
                          SpriteFactory.Boss(dungeon), battle.HalfWidth * 0.30f,
                          GameConfig.BossWorldHeight, 18, true);
            }
            else
            {
                for (int i = 0; i < 3; i++)
                {
                    EnemyClass cls = i == 2 ? EnemyClass.Ranged : EnemyClass.Melee;
                    AddSprite(root.transform, "Musuh " + (i + 1),
                              SpriteFactory.Enemy(cls, i % 2, dungeon),
                              battle.HalfWidth * (0.25f + 0.20f * i),
                              GameConfig.EnemyWorldHeight, 20, true);
                }
            }
        }

        /// <summary>
        /// Tulisan penanda pratinjau. Ikut ditandai DontSave, sehingga tidak
        /// pernah tersimpan ke scene dan tidak ikut ke build.
        /// </summary>
        static void BuildLabel(GameApp app)
        {
            if (app.UI == null || app.UI.HudLayer == null) return;

            Text t = UIKit.Label(app.UI.HudLayer, LabelName, LabelText, UITheme.FontSmall,
                                 UITheme.TextDim, TextAnchor.MiddleCenter, FontStyle.Italic);
            UIKit.Place((RectTransform)t.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                        new Vector2(0.5f, 1f), new Vector2(0f, -GameConfig.HudStripTopPad),
                        new Vector2(420f, 22f));
            t.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.8f);
        }

        /// <summary>
        /// Gambar karakter untuk pratinjau. Seluruh sprite karakter memakai
        /// pivot bawah-tengah, sehingga cukup diletakkan pada y = 0 agar
        /// berdiri tepat di garis pijak.
        /// </summary>
        static void AddSprite(Transform parent, string name, Sprite sprite, float x,
                              float targetHeight, int order, bool flipX)
        {
            if (sprite == null) return;

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, 0f, 0f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.flipX = flipX;

            float h = sprite.bounds.size.y > 0.0001f ? sprite.bounds.size.y : 1f;
            float scale = targetHeight / h;
            go.transform.localScale = new Vector3(scale, scale, 1f);
        }

        static void ClearChildren(Transform t)
        {
            if (t == null) return;
            for (int i = t.childCount - 1; i >= 0; i--) SceneTree.Kill(t.GetChild(i).gameObject);
        }
#endif
    }
}
