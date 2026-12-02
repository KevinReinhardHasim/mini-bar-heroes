using System;
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;

namespace MiniBarHeroes
{
    /// <summary>
    /// Menjadikan jendela permainan sebagai desktop overlay di atas taskbar
    /// Windows, persis seperti Taskbar Heroes.
    ///
    /// Tiga hal yang ditangani kelas ini:
    ///
    ///  1. Transparansi per-piksel. Jendela dibuat borderless dan memakai
    ///     komposisi DWM sehingga bagian yang tidak digambar benar-benar
    ///     tembus pandang (bukan sekadar warna kunci), termasuk tepi sprite
    ///     yang setengah transparan.
    ///
    ///  2. Click-through. Ketika kursor berada di luar pita arena dan panel
    ///     menu yang sedang terbuka, gaya WS_EX_TRANSPARENT dipasang sehingga
    ///     klik diteruskan ke aplikasi di belakang permainan. Begitu kursor
    ///     masuk kembali ke area permainan, gaya tersebut dilepas agar tombol
    ///     dapat ditekan seperti biasa.
    ///
    ///  3. Pemindahan jendela. Jendela dapat diseret memakai pita arena dan
    ///     posisinya disimpan, sehingga tidak pernah melompat balik sendiri.
    ///     Posisi hanya dikoreksi bila jendela berada di luar layar.
    /// </summary>
    public class TaskbarOverlay : MonoBehaviour
    {
        public bool Enabled = true;

        /// <summary>Diisi GameApp: tinggi pita arena dalam piksel jendela.</summary>
        public int  ArenaHeightPx = GameConfig.ArenaHeightPx;

        /// <summary>Diisi GameApp: lebar pita arena dalam piksel jendela.</summary>
        public int  ArenaWidthPx = GameConfig.ArenaWidthPx;

        /// <summary>Diisi GameApp: true bila salah satu panel menu sedang terbuka.</summary>
        public bool PanelOpen;

        /// <summary>
        /// Diisi GameApp: kotak jendela menu yang sedang terbuka, dalam piksel
        /// layar dengan titik asal di kiri bawah. Hanya kotak ini dan pita arena
        /// yang menangkap klik; sisa jendela tetap tembus ke desktop.
        /// </summary>
        public Rect PanelRectPx;

        /// <summary>
        /// Diisi GameApp: true bila kursor sedang di atas elemen yang bisa
        /// ditekan atau digulir, misalnya tombol, kotak barang, dan daftar.
        /// Bagian kosong jendela menu tidak termasuk, sebab boleh dipakai
        /// menyeret jendela.
        /// </summary>
        public bool PointerOverUI;

        /// <summary>Diisi GameApp: true bila kursor berada di atas jendela menu yang terbuka.</summary>
        public bool PointerOverPanel;

        /// <summary>
        /// Pin: true berarti jendela permainan selalu berada di atas jendela
        /// lain. Bila dimatikan, permainan tetap berjalan tetapi dapat tertutup
        /// aplikasi lain.
        /// </summary>
        public bool AlwaysOnTop = true;

        /// <summary>
        /// True bila pita arena berada di tepi ATAS jendela, yaitu ketika
        /// jendela menu terbuka ke bawah pita. Bawaannya false: pita di tepi
        /// bawah jendela dan menu terbuka ke atas.
        /// </summary>
        public bool ArenaAtTop { get; private set; }

        /// <summary>Jarak tepi atas pita arena dari tepi atas layar, dalam piksel.</summary>
        public int StripTopOnScreen
        {
            get { return ArenaAtTop ? _posY : _posY + _height - ArenaHeightPx; }
        }

        /// <summary>
        /// Jarak tepi kiri pita arena dari tepi kiri jendela, dalam piksel.
        /// Arena lebih sempit daripada jendela. Jendela digeser supaya arena
        /// berada di tepi kanannya (jendela menu terbuka ke kiri), tetapi
        /// jendela tidak pernah keluar layar; di dekat tepi kiri layar arena
        /// ikut bergeser ke kiri di dalam jendela. Di Editor arena selalu rata
        /// kanan.
        /// </summary>
        public int ArenaOffsetPx
        {
            get
            {
#if UNITY_EDITOR
                return Mathf.Max(0, Screen.width - ArenaWidthPx);
#else
                return _arenaX - _posX;
#endif
            }
        }

        /// <summary>Tepi kiri pita arena di layar.</summary>
        public int ArenaX { get { return _arenaX; } }

        /// <summary>Dipanggil ketika letak arena di dalam jendela berubah.</summary>
        public event Action OnArenaShift;

        /// <summary>Tinggi layar utama dalam piksel.</summary>
        public int ScreenHeightPx
        {
            get { int w, h; GetScreenSize(out w, out h); return h; }
        }

        public bool IsDragging { get; private set; }
        public bool ClickThrough { get; private set; }

        /// <summary>
        /// Dipanggil ketika pemain selesai memindahkan jendela, dengan tepi kiri
        /// pita arena dan tepi atas jendela di layar.
        /// </summary>
        public event Action<int, int> OnWindowMoved;

        int  _width  = GameConfig.WindowWidthPx;
        int  _height = GameConfig.WindowHeightPx;
        int  _posX, _posY;
        int  _arenaX;
        bool _applied;
        bool _hasPosition;

        /// <summary>
        /// True bila tembus klik mengikuti gambar per piksel. Bila pembacaan
        /// piksel jendela tidak berhasil di suatu komputer, nilainya false dan
        /// permainan kembali memakai kotak pita arena beserta jendela menu.
        /// </summary>
        public bool PerPixel { get; private set; }

        const float AlfaMinimum = 0.25f;

        /// <summary>
        /// Diisi GameApp: ketebalan arena (0,2 sampai 1). Pita arena yang
        /// ditipiskan punya alfa lebih kecil, jadi batas alfa untuk klik di
        /// dalam pita ikut dikalikan nilai ini; klik pada gambar yang tipis
        /// tetap mengenai game dan langit tetap tembus.
        /// </summary>
        public float KetebalanArena = GameConfig.KetebalanBawaan;

        /// <summary>
        /// Apakah piksel dengan alfa terbaca <paramref name="alfa"/> menangkap
        /// klik. Di dalam pita arena batasnya ikut menipis bersama arena.
        /// </summary>
        public static bool AlfaMengenai(float alfa, bool dalamPita, float ketebalan)
        {
            float k = dalamPita ? GameConfig.RapikanKetebalan(ketebalan) : 1f;
            return alfa >= AlfaMinimum * k;
        }

        Texture2D _probe;
        float     _probeAlfa;
        int       _probeTunggu;
        bool      _probeDiperiksa;

        Vector2 _dragGrabScreen;
        int     _dragOriginX, _dragOriginY;
        float   _topmostTimer;

        // ============================================================
        //  Win32
        // ============================================================
#if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        const int GWL_STYLE   = -16;
        const int GWL_EXSTYLE = -20;

        const uint WS_POPUP   = 0x80000000;
        const uint WS_VISIBLE = 0x10000000;

        const uint WS_EX_LAYERED     = 0x00080000;
        const uint WS_EX_TRANSPARENT = 0x00000020;
        const uint WS_EX_TOPMOST     = 0x00000008;
        const uint WS_EX_APPWINDOW   = 0x00040000;

        const uint SWP_NOSIZE       = 0x0001;
        const uint SWP_NOMOVE       = 0x0002;
        const uint SWP_NOACTIVATE   = 0x0010;
        const uint SWP_SHOWWINDOW   = 0x0040;
        const uint SWP_FRAMECHANGED = 0x0020;

        const uint SPI_GETWORKAREA = 0x0030;

        static readonly IntPtr HWND_TOPMOST   = new IntPtr(-1);
        static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);

        [StructLayout(LayoutKind.Sequential)]
        struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        struct MARGINS { public int Left, Right, Top, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        struct POINT { public int X, Y; }

        [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr hWnd, ref POINT p);

        [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
        [DllImport("user32.dll")] static extern uint   GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll")] static extern int    SetWindowLong(IntPtr hWnd, int nIndex, uint dwNewLong);
        [DllImport("user32.dll")] static extern bool   SetWindowPos(IntPtr hWnd, IntPtr after,
                                                                    int X, int Y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] static extern bool   SystemParametersInfo(uint action, uint param, ref RECT pv, uint w);
        [DllImport("user32.dll")] static extern int    GetSystemMetrics(int index);
        [DllImport("dwmapi.dll")] static extern int    DwmExtendFrameIntoClientArea(IntPtr hWnd, ref MARGINS m);

        delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc cb, IntPtr lParam);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
        [DllImport("user32.dll")] static extern bool IsWindow(IntPtr hWnd);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder name, int max);
        [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();

        static IntPtr _hwnd, _found;
        static uint   _pid;

        /// <summary>
        /// Jendela utama permainan. Dicari lewat proses permainan sendiri,
        /// bukan jendela yang sedang aktif: jendela overlay sering tidak aktif
        /// karena pemain sedang bekerja di aplikasi lain, dan setelah ukurannya
        /// diganti jendela itu belum tentu aktif kembali.
        /// </summary>
        IntPtr Handle
        {
            get
            {
                if (_hwnd != IntPtr.Zero && IsWindow(_hwnd)) return _hwnd;

                _pid   = GetCurrentProcessId();
                _found = IntPtr.Zero;
                EnumWindows(CheckWindow, IntPtr.Zero);

                _hwnd = _found != IntPtr.Zero ? _found : GetActiveWindow();
                return _hwnd;
            }
        }

        [AOT.MonoPInvokeCallback(typeof(EnumWindowsProc))]
        static bool CheckWindow(IntPtr hWnd, IntPtr lParam)
        {
            uint pid;
            GetWindowThreadProcessId(hWnd, out pid);
            if (pid != _pid) return true;

            System.Text.StringBuilder name = new System.Text.StringBuilder(64);
            GetClassName(hWnd, name, name.Capacity);
            if (name.ToString() != "UnityWndClass") return true;

            _found = hWnd;
            return false;
        }
#endif

        // ============================================================
        //  Siklus
        // ============================================================
        void OnEnable()
        {
#if !UNITY_EDITOR && UNITY_STANDALONE_WIN
            StartCoroutine(BacaPiksel());
#endif
        }

        void OnDisable()
        {
            if (_probe != null) { Destroy(_probe); _probe = null; }
            PerPixel = false;
            _probeDiperiksa = false;
        }

#if !UNITY_EDITOR && UNITY_STANDALONE_WIN
        /// <summary>
        /// Membaca satu piksel jendela tepat di bawah kursor setiap dua frame,
        /// sesudah seluruh gambar selesai digambar. Nilai alfanya dipakai untuk
        /// menentukan apakah klik ditangkap permainan atau diteruskan ke
        /// aplikasi di belakangnya, sehingga langit yang kosong benar-benar
        /// tembus sementara benteng, karakter, HUD, dan jendela menu tidak.
        /// </summary>
        IEnumerator BacaPiksel()
        {
            WaitForEndOfFrame akhirFrame = new WaitForEndOfFrame();
            while (true)
            {
                yield return akhirFrame;
                if (!Enabled) continue;

                if (_probe == null) _probe = new Texture2D(1, 1, TextureFormat.RGBA32, false);

                // Sekali di awal: memastikan pembacaan piksel memang bekerja,
                // dengan membaca pita lantai yang pasti tidak tembus pandang.
                if (!_probeDiperiksa)
                {
                    if (Screen.width < 8 || Screen.height < 8) continue;
                    // Titik uji berada di lantai arena, yang letaknya di dalam
                    // jendela bisa bergeser sejak jendela selebar layar.
                    float alfaLantai = BacaAlfa(ArenaOffsetPx + ArenaWidthPx * 0.5f,
                                                ArenaAtTop ? Screen.height - 6f : 6f);
                    _probeDiperiksa = true;
                    // Lantai yang ditipiskan ikut tipis, jadi batasnya dikalikan ketebalan.
                    PerPixel = alfaLantai >= 0.9f * GameConfig.RapikanKetebalan(KetebalanArena);
                    if (!PerPixel)
                        Debug.LogWarning("[MBH] Pembacaan piksel jendela tidak bekerja (alfa lantai " +
                                         alfaLantai.ToString("0.00") + "). Tembus klik memakai cara kotak.");
                    else
                        Debug.Log("[MBH] Tembus klik mengikuti gambar per piksel (alfa lantai " +
                                  alfaLantai.ToString("0.00") + ", ketebalan arena " +
                                  GameConfig.RapikanKetebalan(KetebalanArena).ToString("0.00") + ").");
                    PeriksaLangit();
                    continue;
                }

                if (!PerPixel) yield break;

                _probeTunggu++;
                if (_probeTunggu < 2) continue;
                _probeTunggu = 0;

                Vector2 k = CursorInWindow();
                _probeAlfa = (k.x < 0f || k.y < 0f || k.x >= Screen.width || k.y >= Screen.height)
                           ? 0f : BacaAlfa(k.x, k.y);
            }
        }

        float BacaAlfa(float x, float y)
        {
            return BacaWarna(x, y).a;
        }

        /// <summary>Warna satu piksel jendela; alfa -1 bila gagal dibaca.</summary>
        Color BacaWarna(float x, float y)
        {
            try
            {
                _probe.ReadPixels(new Rect(Mathf.Floor(x), Mathf.Floor(y), 1, 1), 0, 0, false);
                _probe.Apply(false);
                return _probe.GetPixel(0, 0);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[MBH] Piksel jendela gagal dibaca: " + e.Message);
                return new Color(0f, 0f, 0f, -1f);
            }
        }

        /// <summary>
        /// Sekali saat mulai: membaca delapan titik di baris teratas pita arena,
        /// yang umumnya langit. Piksel beralfa nol harus juga hitam, sebab warna
        /// sisanya ditambahkan Windows ke aplikasi di belakang permainan sehingga
        /// langit tampak berwarna.
        /// </summary>
        void PeriksaLangit()
        {
            float y = ArenaAtTop ? Screen.height - 2f : ArenaHeightPx - 2f;
            int kosong = 0;
            float sisa = 0f;
            for (int i = 0; i < 8; i++)
            {
                float x = ArenaOffsetPx + 4f + i * (ArenaWidthPx - 8f) / 7f;
                Color c = BacaWarna(x, y);
                if (c.a < 0f || c.a > 0.02f) continue;
                kosong++;
                sisa = Mathf.Max(sisa, Mathf.Max(c.r, Mathf.Max(c.g, c.b)));
            }

            string pesan = "[MBH] Langit arena: " + kosong + " dari 8 titik kosong, warna sisa terbesar " +
                           sisa.ToString("0.00") + ".";
            if (sisa > 0.02f) Debug.LogWarning(pesan + " Langit akan tampak berwarna di atas desktop.");
            else              Debug.Log(pesan);
        }
#endif

        void Update()
        {
            if (!Enabled) return;

            UpdateDrag();
            UpdateClickThrough();

            // Jendela dijaga tetap di lapisan teratas, tetapi TANPA memindahkan
            // atau mengubah ukurannya, sehingga posisi hasil seretan pemain aman.
            _topmostTimer -= Time.unscaledDeltaTime;
            if (_topmostTimer <= 0f)
            {
                _topmostTimer = 3f;
                KeepTopmost();
            }
        }

        // ============================================================
        //  Penyiapan jendela
        // ============================================================
        public void Apply(int width, int height)
        {
            _width  = Mathf.Max(320, width);
            _height = Mathf.Max(120, height);

#if !UNITY_EDITOR && UNITY_STANDALONE_WIN
            try
            {
                IntPtr hwnd = Handle;
                if (hwnd == IntPtr.Zero)
                {
                    Debug.LogWarning("[TaskbarOverlay] Jendela permainan tidak ditemukan.");
                    return;
                }

                SetWindowLong(hwnd, GWL_STYLE, WS_POPUP | WS_VISIBLE);

                // WS_EX_APPWINDOW membuat permainan punya tombol sendiri di
                // taskbar Windows, sehingga bisa ditutup seperti aplikasi biasa
                // dan ikut muncul pada Alt+Tab. Tanda tembus klik yang sedang
                // berlaku ikut dipasang kembali, sebab baris ini menulis ulang
                // seluruh gaya jendela.
                uint gaya = WS_EX_LAYERED | WS_EX_APPWINDOW;
                if (AlwaysOnTop) gaya |= WS_EX_TOPMOST;
                if (ClickThrough) gaya |= WS_EX_TRANSPARENT;
                SetWindowLong(hwnd, GWL_EXSTYLE, gaya);

                // Transparansi per-piksel melalui komposisi DWM.
                MARGINS m = new MARGINS { Left = -1, Right = -1, Top = -1, Bottom = -1 };
                DwmExtendFrameIntoClientArea(hwnd, ref m);

                _applied = true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[TaskbarOverlay] Gagal menerapkan gaya jendela: " + e.Message);
            }
#else
            _applied = true;
#endif
        }

        /// <summary>
        /// Menempatkan jendela pada posisi tersimpan (tepi kiri arena dan tepi
        /// atas jendela), atau di pojok kanan bawah.
        /// </summary>
        public void PlaceWindow(int savedArenaX, int savedY, bool hasSaved)
        {
            int ax, wy;
            GetDefaultPosition(out ax, out wy);

            if (hasSaved)
            {
                ax = savedArenaX;
                wy = savedY;
            }
            ClampToScreen(ref ax, ref wy);

            SetStrip(ax, wy);
            _hasPosition = true;
            MoveWindowTo(_posX, _posY, true);
        }

        /// <summary>
        /// Menetapkan tepi kiri arena dan tepi atas jendela, lalu menurunkan
        /// tepi kiri jendela darinya.
        /// </summary>
        void SetStrip(int arenaX, int windowY)
        {
            int screenW, screenH;
            GetScreenSize(out screenW, out screenH);

            int lama = _arenaX - _posX;
            _arenaX = arenaX;
            _posX   = WindowXForArena(arenaX, _width, ArenaWidthPx, screenW);
            _posY   = windowY;
            if (_arenaX - _posX != lama && OnArenaShift != null) OnArenaShift();
        }

        /// <summary>
        /// Tepi kiri jendela untuk arena yang tepi kirinya di arenaX: arena rata
        /// kanan di dalam jendela, kecuali jendela akan keluar layar.
        /// </summary>
        public static int WindowXForArena(int arenaX, int windowW, int arenaW, int screenW)
        {
            return Mathf.Clamp(arenaX - (windowW - arenaW), 0, Mathf.Max(0, screenW - windowW));
        }

        /// <summary>
        /// Posisi baru (tepi kiri arena dan tepi atas jendela) setelah jendela
        /// diganti ke tinggi newH dengan pita arena newArenaW x newArenaH,
        /// sehingga pita tetap menempel ke tepi layar terdekat: di separuh kanan
        /// layar ujung kanannya tidak bergeser, di separuh kiri ujung kirinya;
        /// di separuh bawah sisi bawahnya tidak bergeser, di separuh atas sisi
        /// atasnya.
        /// </summary>
        public void PositionAfterResize(int newH, int newArenaW, int newArenaH, out int x, out int y)
        {
            if (!_hasPosition)
            {
                int oldH = _height, oldA = ArenaWidthPx;
                _height = newH; ArenaWidthPx = newArenaW;
                GetDefaultPosition(out x, out y);
                _height = oldH; ArenaWidthPx = oldA;
                return;
            }

            int screenW, screenH;
            GetScreenSize(out screenW, out screenH);

            // Rumusnya ditulis untuk jendela yang pitanya di tepi bawah, jadi
            // saat pita berada di atas, posisinya diubah dulu ke bentuk itu.
            int semu = ArenaAtTop ? _posY - (_height - ArenaHeightPx) : _posY;
            KeepNearestEdge(_arenaX, semu, ArenaWidthPx, _height, ArenaHeightPx,
                            newArenaW, newH, newArenaH, screenW, screenH, out x, out y);
            if (ArenaAtTop) y += newH - newArenaH;
        }

        /// <summary>
        /// Menempatkan jendela memakai posisi tersimpan yang dicatat untuk
        /// ukuran lain: tepi kiri arena savedArenaX selebar savedArenaW, tepi
        /// atas jendela savedY setinggi savedH. Pita tetap menempel ke tepi layar
        /// terdekat.
        /// </summary>
        public void PlaceSavedFromOtherSize(int savedArenaX, int savedY, int savedArenaW, int savedH,
                                            int savedArenaH)
        {
            int screenW, screenH, x, y;
            GetScreenSize(out screenW, out screenH);
            KeepNearestEdge(savedArenaX, savedY, savedArenaW, savedH, savedArenaH,
                            ArenaWidthPx, _height, ArenaHeightPx, screenW, screenH, out x, out y);
            PlaceAt(x, y);
        }

        /// <summary>
        /// Rumus penempatan saat ukuran berubah. Pita arena lama tepi kirinya
        /// di x dan lebarnya w, di dalam jendela setinggi h yang tepi atasnya di
        /// y, dengan pita setinggi arenaH di bagian bawahnya. Hasilnya tepi kiri
        /// pita baru (selebar newW) dan tepi atas jendela baru.
        /// </summary>
        public static void KeepNearestEdge(int x, int y, int w, int h, int arenaH,
                                           int newW, int newH, int newArenaH,
                                           int screenW, int screenH, out int nx, out int ny)
        {
            int stripLeft   = x;
            int stripRight  = x + w;
            int stripBottom = y + h;
            int stripTop    = stripBottom - arenaH;

            nx = (stripLeft + stripRight) / 2 >= screenW / 2 ? stripRight - newW : stripLeft;
            ny = (stripTop + stripBottom) / 2 >= screenH / 2
               ? stripBottom - newH
               : stripTop - (newH - newArenaH);
        }

        /// <summary>Lebar layar utama dalam piksel.</summary>
        public static int ScreenWidthPx()
        {
            int w, h;
            GetScreenSize(out w, out h);
            return w;
        }

        /// <summary>Tinggi area kerja layar utama (layar dikurangi taskbar), dalam piksel.</summary>
        public static int WorkAreaHeightPx()
        {
#if !UNITY_EDITOR && UNITY_STANDALONE_WIN
            RECT work = new RECT();
            if (SystemParametersInfo(SPI_GETWORKAREA, 0, ref work, 0) && work.Bottom > work.Top)
                return work.Bottom - work.Top;
            return GetSystemMetrics(1);
#else
            return 1040;
#endif
        }

        static void GetScreenSize(out int w, out int h)
        {
            w = 1920;
            h = 1080;
#if !UNITY_EDITOR && UNITY_STANDALONE_WIN
            w = GetSystemMetrics(0);
            h = GetSystemMetrics(1);
#endif
        }

        /// <summary>
        /// Memindahkan jendela sehingga tepi kiri arena di x dan tepi atas
        /// jendela di y, dengan ukuran yang berlaku, lalu melaporkannya agar
        /// posisi baru ikut tersimpan.
        /// </summary>
        public void PlaceAt(int x, int y)
        {
            ClampToScreen(ref x, ref y);

            SetStrip(x, y);
            _hasPosition = true;
            MoveWindowTo(_posX, _posY, true);

            if (OnWindowMoved != null) OnWindowMoved(_arenaX, _posY);
        }

        void GetDefaultPosition(out int x, out int y)
        {
            int screenW = 1920, workBottom = 1040;
#if !UNITY_EDITOR && UNITY_STANDALONE_WIN
            RECT work = new RECT();
            if (SystemParametersInfo(SPI_GETWORKAREA, 0, ref work, 0))
            {
                screenW    = work.Right;
                workBottom = work.Bottom;
            }
            else
            {
                screenW    = GetSystemMetrics(0);
                workBottom = GetSystemMetrics(1);
            }
#endif
            // Arena di sudut kanan bawah area kerja, tepat di atas taskbar.
            x = screenW - ArenaWidthPx - GameConfig.DefaultMarginRightPx;
            y = workBottom - _height;
        }

        /// <summary>
        /// Menjaga pita arena tetap berada seluruhnya di dalam layar. Ruang
        /// kosong jendela di atas atau di bawah pita boleh berada di luar layar,
        /// sebab tidak tergambar dan tembus klik.
        /// </summary>
        void ClampToScreen(ref int x, ref int y)
        {
#if !UNITY_EDITOR && UNITY_STANDALONE_WIN
            int screenW, screenH;
            GetScreenSize(out screenW, out screenH);
            ClampStrip(ref x, ref y, ArenaWidthPx, _height, ArenaHeightPx, ArenaAtTop, screenW, screenH);
#endif
        }

        /// <summary>
        /// Rumus batas layar. Pita arena selebar w yang tepi kirinya di x, di
        /// dalam jendela setinggi h dengan pita setinggi arenaH di tepi bawahnya
        /// (atau di tepi atas bila arenaAtTop), dijepit sehingga seluruh pita
        /// tetap berada di dalam layar.
        /// </summary>
        public static void ClampStrip(ref int x, ref int y, int w, int h, int arenaH,
                                      bool arenaAtTop, int screenW, int screenH)
        {
            x = Mathf.Clamp(x, 0, Mathf.Max(0, screenW - w));

            int atas  = arenaAtTop ? 0 : arenaH - h;
            int bawah = arenaAtTop ? screenH - arenaH : screenH - h;
            y = Mathf.Clamp(y, Mathf.Min(atas, bawah), Mathf.Max(atas, bawah));
        }

        void MoveWindowTo(int x, int y, bool resize)
        {
#if !UNITY_EDITOR && UNITY_STANDALONE_WIN
            try
            {
                IntPtr hwnd = Handle;
                if (hwnd == IntPtr.Zero) return;

                uint flags = SWP_SHOWWINDOW | SWP_NOACTIVATE;
                if (!resize) flags |= SWP_NOSIZE;
                else flags |= SWP_FRAMECHANGED;

                SetWindowPos(hwnd, HWND_TOPMOST, x, y, _width, _height, flags);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[TaskbarOverlay] Gagal memindahkan jendela: " + e.Message);
            }
#endif
        }

        void KeepTopmost()
        {
#if !UNITY_EDITOR && UNITY_STANDALONE_WIN
            try
            {
                IntPtr hwnd = Handle;
                if (hwnd != IntPtr.Zero)
                    SetWindowPos(hwnd, AlwaysOnTop ? HWND_TOPMOST : HWND_NOTOPMOST, 0, 0, 0, 0,
                                 SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            }
            catch { }
#endif
        }

        /// <summary>
        /// Memindahkan pita arena ke tepi atas jendela, atau kembali ke tepi
        /// bawahnya, tanpa menggeser letak pita di layar. Ruang kosong jendela
        /// ikut berpindah sisi sehingga jendela menu punya tempat.
        /// </summary>
        public void SetArenaAtTop(bool atTop)
        {
            if (atTop == ArenaAtTop) return;

            int pitaAtas = StripTopOnScreen;
            ArenaAtTop = atTop;
            PlaceAt(_arenaX, atTop ? pitaAtas : pitaAtas - (_height - ArenaHeightPx));
        }

        /// <summary>Menetapkan sisi pita tanpa memindahkan jendela, dipakai saat permainan dibuka.</summary>
        public void InitArenaAtTop(bool atTop)
        {
            ArenaAtTop = atTop;
        }

        /// <summary>Apakah titik (titik asal kiri-bawah seperti Unity) berada di pita arena.</summary>
        bool DalamPita(Vector2 p)
        {
            bool baris = ArenaAtTop ? p.y >= Screen.height - ArenaHeightPx : p.y <= ArenaHeightPx;
            float kiri = ArenaOffsetPx;
            return baris && p.x >= kiri && p.x <= kiri + ArenaWidthPx;
        }

        /// <summary>
        /// Menyalakan atau mematikan pin. Perubahannya langsung terlihat:
        /// jendela naik ke lapisan teratas, atau turun sehingga aplikasi lain
        /// dapat menutupinya.
        /// </summary>
        public void SetAlwaysOnTop(bool on)
        {
            AlwaysOnTop = on;
            _topmostTimer = 3f;
            KeepTopmost();
        }

        // ============================================================
        //  Click-through
        // ============================================================

        /// <summary>
        /// Posisi kursor di dalam jendela, dengan titik asal kiri-bawah seperti
        /// Unity. Di build dibaca langsung dari Windows: selama jendela tembus
        /// klik, Unity tidak lagi menerima gerakan tetikus sehingga posisinya
        /// membeku, dan jendela tidak pernah bisa diklik lagi.
        /// </summary>
        Vector2 CursorInWindow()
        {
#if !UNITY_EDITOR && UNITY_STANDALONE_WIN
            POINT pt;
            if (GetCursorPos(out pt))
            {
                IntPtr hwnd = Handle;
                if (hwnd != IntPtr.Zero && ScreenToClient(hwnd, ref pt))
                    return new Vector2(pt.X, Screen.height - pt.Y);
            }
#endif
            return InputCompat.MousePosition;
        }

        /// <summary>Apakah kursor berada di dalam area permainan yang aktif.</summary>
        public bool PointerInsideGameArea()
        {
            Vector2 p = CursorInWindow();
            if (p.x < 0f || p.y < 0f || p.x > Screen.width || p.y > Screen.height) return false;

            // Mode per piksel: cukup lihat apakah ada gambar di bawah kursor.
            // Cara ini sekaligus mencakup jendela menu, HUD, dan karakter.
            if (PerPixel) return AlfaMengenai(_probeAlfa, DalamPita(p), KetebalanArena);

            // Jendela menu terbuka: hanya kotak jendela itu sendiri yang
            // menangkap klik, sehingga desktop di sampingnya tetap dapat dipakai.
            if (PanelOpen && PanelRectPx.Contains(p)) return true;

            // Panel tertutup: hanya pita arena yang interaktif.
            return DalamPita(p);
        }

        void UpdateClickThrough()
        {
            // Selama barang diseret, klik tetap ditangkap walau kursor lewat di
            // atas bagian jendela yang tembus pandang, supaya lepasnya tombol
            // mouse tidak diteruskan ke aplikasi di belakang.
            bool interactive = IsDragging || ItemDrag.Current != null || PointerInsideGameArea();
            SetClickThrough(!interactive);
        }

        void SetClickThrough(bool through)
        {
            ClickThrough = through;

#if !UNITY_EDITOR && UNITY_STANDALONE_WIN
            try
            {
                IntPtr hwnd = Handle;
                if (hwnd == IntPtr.Zero) return;

                // Dibandingkan dengan gaya jendela yang sebenarnya, bukan dengan
                // keadaan terakhir yang dicatat: Apply dan perubahan ukuran
                // menulis ulang gaya jendela sehingga tanda tembus klik bisa
                // hilang tanpa sepengetahuan kelas ini.
                uint ex = GetWindowLong(hwnd, GWL_EXSTYLE);
                if (((ex & WS_EX_TRANSPARENT) != 0) == through) return;

                if (through) ex |= WS_EX_TRANSPARENT;
                else         ex &= ~WS_EX_TRANSPARENT;
                SetWindowLong(hwnd, GWL_EXSTYLE, ex);
            }
            catch { }
#endif
        }

        // ============================================================
        //  Seret jendela
        // ============================================================
        void UpdateDrag()
        {
            if (IsDragging)
            {
                if (!LeftButtonHeld())
                {
                    IsDragging = false;
                    if (OnWindowMoved != null) OnWindowMoved(_arenaX, _posY);
                    return;
                }

                // Yang diseret adalah arenanya; letak jendela mengikuti.
                Vector2 now = ScreenCursor();
                int nx = _dragOriginX + Mathf.RoundToInt(now.x - _dragGrabScreen.x);
                int ny = _dragOriginY + Mathf.RoundToInt(now.y - _dragGrabScreen.y);
                ClampToScreen(ref nx, ref ny);

                if (nx != _arenaX || ny != _posY)
                {
                    SetStrip(nx, ny);
                    MoveWindowTo(_posX, _posY, false);
                }
                return;
            }

            if (!InputCompat.LeftPressedThisFrame) return;
            if (PointerOverUI) return;                    // tombol antarmuka tetap berfungsi
            if (!PointerInsideGameArea()) return;

            // Seret dimulai dari pita arena atau dari bagian kosong jendela
            // menu, seperti Taskbar Heroes.
            if (!DalamPita(CursorInWindow()) && !PointerOverPanel) return;

            IsDragging      = true;
            _dragGrabScreen = ScreenCursor();
            _dragOriginX    = _arenaX;
            _dragOriginY    = _posY;
        }

        /// <summary>
        /// Apakah tombol kiri mouse masih ditekan. Di build dibaca langsung
        /// dari Windows, supaya lepasnya tombol tidak pernah terlewat dan
        /// jendela tidak terus menempel pada kursor.
        /// </summary>
        bool LeftButtonHeld()
        {
#if !UNITY_EDITOR && UNITY_STANDALONE_WIN
            // Tombol mouse yang ditukar (untuk kidal) dibaca dari tombol fisik kanan.
            int key = GetSystemMetrics(23) != 0 ? 0x02 : 0x01;
            return (GetAsyncKeyState(key) & 0x8000) != 0;
#else
            return InputCompat.LeftHeld;
#endif
        }

        /// <summary>Posisi kursor di dalam jendela, titik asal kiri-bawah seperti Unity.</summary>
        public Vector2 CursorPx { get { return CursorInWindow(); } }

        /// <summary>Posisi kursor pada koordinat layar Windows (origin kiri-atas).</summary>
        Vector2 ScreenCursor()
        {
#if !UNITY_EDITOR && UNITY_STANDALONE_WIN
            POINT pt;
            if (GetCursorPos(out pt)) return new Vector2(pt.X, pt.Y);
#endif
            Vector2 local = InputCompat.MousePosition;
            // Unity memakai origin kiri-bawah, Windows memakai kiri-atas.
            return new Vector2(_posX + local.x, _posY + (Screen.height - local.y));
        }

        public int WindowX { get { return _posX; } }
        public int WindowY { get { return _posY; } }
        public bool HasPosition { get { return _hasPosition; } }

        /// <summary>True bila gaya jendela overlay (tembus pandang, selalu di atas) berhasil dipasang.</summary>
        public bool Applied { get { return _applied; } }
    }
}
