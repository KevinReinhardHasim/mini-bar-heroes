using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace MiniBarHeroes
{
    /// <summary>
    /// Pembungkus masukan mouse dan keyboard agar kode permainan tetap sama
    /// baik project memakai Input System package maupun Input Manager lama.
    /// Project ini memakai Input System, sehingga kelas UnityEngine.Input
    /// tidak boleh dipanggil langsung.
    /// </summary>
    public static class InputCompat
    {
        /// <summary>Posisi kursor dalam piksel layar permainan (origin kiri-bawah).</summary>
        public static Vector2 MousePosition
        {
            get
            {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
                return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
                return Input.mousePosition;
#endif
            }
        }

        public static bool LeftPressedThisFrame
        {
            get
            {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
                return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
                return Input.GetMouseButtonDown(0);
#endif
            }
        }

        public static bool LeftHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
                return Mouse.current != null && Mouse.current.leftButton.isPressed;
#else
                return Input.GetMouseButton(0);
#endif
            }
        }

        /// <summary>
        /// Di build, mouse tetap dibaca walau jendela permainan tidak aktif.
        /// Bawaan Input System mematikan mouse begitu aplikasi lain dipakai,
        /// padahal overlay seperti Taskbar Heroes harus bisa langsung disentuh
        /// dan diklik tanpa diaktifkan lebih dulu.
        /// </summary>
        public static void KeepMouseWhenUnfocused()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER && !UNITY_EDITOR
            if (InputSystem.settings != null)
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#endif
        }

        public static bool EscapePressedThisFrame
        {
            get
            {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
                return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.Escape);
#endif
            }
        }
    }
}
