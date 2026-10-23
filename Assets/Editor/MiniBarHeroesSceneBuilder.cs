using MiniBarHeroes;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Alat untuk menuliskan kerangka Mini Bar Heroes ke dalam scene.
///
/// Seluruh objek permainan sebelumnya hanya lahir ketika permainan dijalankan,
/// sehingga jendela Hierarchy kosong dan tidak ada yang bisa diatur langsung
/// dari Editor. Alat ini menjalankan kode penyusun yang sama, lalu menyimpan
/// hasilnya ke dalam scene sebagai objek sungguhan.
///
/// Setelah kerangka ada di dalam scene, permainan tidak lagi membuat objek
/// baru: objek yang sudah tersimpan itulah yang dipakai, lengkap dengan posisi
/// dan ukuran yang mungkin sudah diubah sendiri dari Editor.
///
/// Dua perintah tersedia pada menu Mini Bar Heroes:
///
/// - "Perbarui Kerangka Scene" menambahkan objek yang belum ada dan tidak
///   menyentuh objek yang sudah ada. Dipakai setelah ada layar atau tombol
///   baru pada kode.
/// - "Bangun Ulang Kerangka" menghapus kerangka lama lebih dulu, sehingga
///   seluruh tata letak kembali ke bawaan kode.
/// </summary>
public static class MiniBarHeroesSceneBuilder
{
    const string ScenePath = "Assets/Scenes/MiniBarHeroes.unity";

    [MenuItem("Mini Bar Heroes/Perbarui Kerangka Scene", false, 1)]
    public static void UpdateTree()
    {
        Run(false);
    }

    [MenuItem("Mini Bar Heroes/Bangun Ulang Kerangka", false, 2)]
    public static void RebuildTree()
    {
        if (!Application.isBatchMode &&
            !EditorUtility.DisplayDialog(
                "Bangun Ulang Kerangka",
                "Seluruh objek kerangka Mini Bar Heroes di dalam scene akan dihapus " +
                "lalu ditulis ulang dari kode. Perubahan tata letak yang sudah " +
                "dilakukan di Editor akan hilang.\n\nLanjutkan?",
                "Bangun ulang", "Batal"))
            return;

        Run(true);
    }

    [MenuItem("Mini Bar Heroes/Perbarui Pratinjau Editor", false, 3)]
    public static void RefreshPreview()
    {
        MbhScenePreview preview = Object.FindFirstObjectByType<MbhScenePreview>();
        if (preview == null)
        {
            Debug.LogWarning("[MBH] Komponen pratinjau belum ada. Jalankan Perbarui Kerangka Scene dulu.");
            return;
        }
        preview.Rebuild();
        Debug.Log("[MBH] Pratinjau Editor disusun ulang.");
    }

    /// <summary>Titik masuk untuk pemanggilan dari batchmode.</summary>
    public static void Build()
    {
        Run(true);
    }

    const string IconPath = "Assets/Resources/Art/logo_mbh.png";

    /// <summary>
    /// Memasang logo Mini Bar Heroes sebagai ikon aplikasi: ikon berkas .exe,
    /// tombol permainan di taskbar, dan Alt+Tab. Ikonnya disimpan di Player
    /// Settings, jadi cukup dijalankan sekali; build berikutnya ikut memakainya.
    /// </summary>
    [MenuItem("Mini Bar Heroes/Pasang Ikon Aplikasi", false, 20)]
    public static void ApplyAppIcon()
    {
        Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
        if (icon == null)
        {
            Debug.LogWarning("[MBH] Ikon tidak ditemukan di " + IconPath + ".");
            return;
        }

        PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new Texture2D[] { icon },
                                IconKind.Any);
        AssetDatabase.SaveAssets();
        Debug.Log("[MBH] Ikon aplikasi dipasang dari " + IconPath + ".");
    }

    /// <summary>Titik masuk batchmode: tulis ulang kerangka scene lalu pasang ikon aplikasi.</summary>
    public static void BuildAndIcon()
    {
        Run(true);
        ApplyAppIcon();
    }

    static void Run(bool fromScratch)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[MBH] Keluar dari Play Mode dulu sebelum menulis kerangka scene.");
            return;
        }

        if (EditorSceneManager.GetActiveScene().path != ScenePath)
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        GameBootstrap boot = Object.FindFirstObjectByType<GameBootstrap>();
        if (boot == null)
        {
            GameObject go = new GameObject("Mini Bar Heroes");
            boot = go.AddComponent<GameBootstrap>();
            Debug.Log("[MBH] Objek Mini Bar Heroes dibuat di dalam scene.");
        }

        if (fromScratch)
        {
            Transform t = boot.transform;
            for (int i = t.childCount - 1; i >= 0; i--)
                Object.DestroyImmediate(t.GetChild(i).gameObject);
        }

        GameApp app = boot.GetComponent<GameApp>();
        if (app == null) app = boot.gameObject.AddComponent<GameApp>();

        // Komponen pratinjau membuat seluruh isi permainan tergambar di Editor
        // tanpa menekan Play.
        if (boot.GetComponent<MbhScenePreview>() == null)
            boot.gameObject.AddComponent<MbhScenePreview>();

        app.BuildSceneTreeForEditor();

        int total = boot.GetComponentsInChildren<Transform>(true).Length - 1;
        Debug.Log("[MBH] Kerangka scene siap: " + total + " objek di bawah " + boot.name + ".");

        EditorSceneManager.MarkSceneDirty(boot.gameObject.scene);
        EditorSceneManager.SaveScene(boot.gameObject.scene);
        Debug.Log("[MBH] Scene disimpan: " + ScenePath);
    }
}
