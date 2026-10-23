using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace MiniBarHeroes
{
    /// <summary>
    /// Pengendali Panel Penguji: pintasan Ctrl+Shift+P, efek alat yang harus
    /// diterapkan setiap frame (kecepatan, kebal, jeda singkat), dan chip
    /// MODE UJI di pita arena.
    /// </summary>
    public class PengujiKendali : MonoBehaviour
    {
        GameApp      _app;
        PanelPenguji _panel;
        float        _segarTimer;

        static GameObject _chip;

        public void Init(GameApp app, PanelPenguji panel)
        {
            _app   = app;
            _panel = panel;
        }

        /// <summary>Chip merah MODE UJI di sebelah kiri tombol Pilihan.</summary>
        public static void BuatChip(RectTransform hud)
        {
            // Gayanya sama dengan chip TAS PENUH: penanda keadaan, bukan tombol.
            Image chip = UIKit.NewImage(hud, "ChipModeUji", UISpriteFactory.HudStrip(),
                                        new Color(1f, 0.55f, 0.55f, 1f));
            UIKit.TopRight(chip, 148f, GameConfig.HudStripTopPad, 120f, GameConfig.HudStripHeight);
            chip.raycastTarget = false;

            Text t = UIKit.Label(chip.transform, "Tulisan", "MODE UJI", UITheme.HudFontSmall, UITheme.Bad,
                                 TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.Stretch(t, 4f, 0f, 4f, 0f);

            _chip = chip.gameObject;
            _chip.SetActive(Penguji.ModeUji);
        }

        void Update()
        {
            if (_app == null || _app.UI == null) return;

            if (PintasanDitekan())
            {
                if (_app.UI.IsScreenVisible(ScreenId.Penguji)) _app.HideScreen(ScreenId.Penguji);
                else                                           _app.OpenScreen(ScreenId.Penguji);
            }

            Penguji.TerapkanEfek();

            if (_chip != null && _chip.activeSelf != Penguji.ModeUji) _chip.SetActive(Penguji.ModeUji);

            // Isi panel yang berubah sendiri (Emas, tingkat, bos) disegarkan
            // beberapa kali per detik selama panel terbuka.
            _segarTimer -= Time.unscaledDeltaTime;
            if (_segarTimer <= 0f)
            {
                _segarTimer = 0.25f;
                if (_panel != null && _panel.Visible) _panel.Refresh();
            }
        }

        // Nyawa pahlawan kebal dikembalikan lagi setelah seluruh serangan frame ini.
        void LateUpdate() { Penguji.TerapkanEfek(); }

        void OnApplicationQuit() { Penguji.SaatKeluar(); }

        /// <summary>
        /// Ctrl+Shift+P, hanya saat jendela permainan sedang aktif. Tanpa syarat
        /// itu, pintasan yang sama di aplikasi lain ikut membuka panel ini.
        /// </summary>
        static bool PintasanDitekan()
        {
            if (!Application.isFocused) return false;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            Keyboard k = Keyboard.current;
            return k != null && k.pKey.wasPressedThisFrame &&
                   (k.leftCtrlKey.isPressed || k.rightCtrlKey.isPressed) &&
                   (k.leftShiftKey.isPressed || k.rightShiftKey.isPressed);
#else
            return Input.GetKeyDown(KeyCode.P) &&
                   (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) &&
                   (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
#endif
        }
    }
}
