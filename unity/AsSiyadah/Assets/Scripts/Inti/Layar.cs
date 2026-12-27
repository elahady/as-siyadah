using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Layar penuh bawaan (ProjectSettings: Fullscreen Window; dan Layar.Pasang() menegaskannya saat dijalankan).
    /// F11 atau Alt+Enter bolak-balik ke jendela biasa (padanan layar.gd). Tampilan mengikuti lebar layar:
    /// UI memakai CanvasScaler mode Expand (lihat UiBantu), kamera menjaga tinggi pandang tetap, jadi layar ultra lebar
    /// melihat peta lebih luas di kiri-kanan dan HUD berjangkar tepi tidak terpotong.
    /// Hidup di antara adegan (DontDestroyOnLoad); dipasang oleh Utama dan PemicuKampanye.
    /// </summary>
    public sealed class Layar : MonoBehaviour
    {
        private static Layar _instans;

        /// <summary>Pasang pemantau tombol sekali (aman dipanggil berulang). Di Editor, layar penuh tidak dipaksakan.</summary>
        public static void Pasang()
        {
            if (_instans != null) return;
            var go = new GameObject("Layar");
            DontDestroyOnLoad(go);
            _instans = go.AddComponent<Layar>();
            if (!Application.isBatchMode) MenuJeda.Buat();   // tombol Menu, Esc/F10: Lanjut, Layar penuh, Keluar
#if !UNITY_EDITOR
            if (!Application.isBatchMode)
            {
                // Unity menyimpan resolusi terakhir di registri; nilai kecil yang tersisa (mis. dari uji dengan -screen-width)
                // membuat game dirender kecil lalu diregangkan ke layar: kabur dan ada bar hitam di monitor ultra lebar.
                // Karena itu resolusi asli monitor ditegaskan setiap start, kecuali pemain memberi -screen-width sendiri.
                bool resolusiManual = Array.Exists(Environment.GetCommandLineArgs(),
                    a => string.Equals(a, "-screen-width", StringComparison.OrdinalIgnoreCase));
                if (resolusiManual) Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
                else
                {
                    var layar = Display.main;
                    Screen.SetResolution(layar.systemWidth, layar.systemHeight, FullScreenMode.FullScreenWindow);
                }
            }
#endif
        }

        public static bool Penuh => Screen.fullScreenMode != FullScreenMode.Windowed;

        /// <summary>Bolak-balik layar penuh dan jendela.</summary>
        public static void Bolakbalik()
        {
            if (Penuh)
            {
                Screen.fullScreenMode = FullScreenMode.Windowed;
            }
            else
            {
                var r = Screen.currentResolution;
                Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow);
            }
        }

        /// <summary>Game tetap berjalan saat jendela lain aktif; VSync mencegah gambar robek dan tersendat.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AturBingkai()
        {
            if (Application.isBatchMode) return;   // benchmark dan uji tidak dibatasi
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 1;
        }

        private void Update()
        {
            var k = Keyboard.current;
            if (k == null) return;
            bool alt = k.leftAltKey.isPressed || k.rightAltKey.isPressed;
            bool enter = k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame;
            if (k.f11Key.wasPressedThisFrame || (alt && enter))
                Bolakbalik();
        }
    }
}
