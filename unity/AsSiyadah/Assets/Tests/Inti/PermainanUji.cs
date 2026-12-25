using System.Collections;
using AsSiyadah.Inti;
using UnityEngine;

namespace AsSiyadah.Tests
{
    /// <summary>
    /// Bantuan uji bersama (juga boleh dipakai agent lain: tambahkan "AsSiyadah.Tests.Inti" ke references asmdef uji Anda).
    /// Membangun pertempuran lewat Utama persis seperti adegan Utama.unity, dengan waktu tetap (Time.captureFramerate = 60):
    /// tiap bingkai = 1/60 detik permainan dan berjalan secepat mungkin (padanan godot --fixed-fps 60).
    /// </summary>
    public sealed class PermainanUji
    {
        public Utama Utama;
        private readonly float _captureLama;
        private readonly float _fixedLama;

        private PermainanUji()
        {
            _captureLama = Time.captureFramerate;
            _fixedLama = Time.fixedDeltaTime;
        }

        public Dunia Dunia => Utama.Dunia;
        public Peta Peta => Utama.Peta;
        public Pilihan Pilihan => Utama.Pilihan;
        public KameraRts Kamera => Utama.Kamera;

        /// <summary>
        /// Bangun dunia. <paramref name="modeUji"/> true = 20 prajurit tanpa modul (uji tahap 1); false = pertempuran penuh
        /// (balai kota, warga, dan semua modul yang ditemukan). Kamera: geser tepi dimatikan.
        /// </summary>
        public static PermainanUji Mulai(bool modeUji, ModeMedan mode = ModeMedan.Arena)
        {
            Sesi.Setel();
            Sesi.ModeUji = modeUji;
            Sesi.Mode = mode;   // Jatim: Utama membangun medan Jatim (tanpa adegan baru); Selesai()/Setel() mengembalikannya ke Arena
            var p = new PermainanUji();
            Time.captureFramerate = 60;
            var go = new GameObject("UtamaUji");
            p.Utama = go.AddComponent<Utama>();
            p.Utama.Kamera.GeserTepi = false;
            return p;
        }

        /// <summary>
        /// Medan Jatim tanpa penghuni hidup: semua daerah diredam dan modul <c>penjaga</c> dimatikan, sehingga uji yang membuat
        /// penghuni sendiri (paket kepemilikan, kontrak, dll.) tidak bercampur dengan penghuni yang terbangun otomatis di sekitar Lamongan.
        /// Aman dipanggil di arena (tidak berbuat apa-apa).
        /// </summary>
        public void TanpaPenghuni()
        {
            var penjaga = Dunia.AmbilModul<AsSiyadah.Penghuni.PenjagaDaerah>();
            if (penjaga == null) return;
            foreach (var r in new System.Collections.Generic.List<AsSiyadah.Penghuni.RekamDaerah>(penjaga.Daftar)) penjaga.Redam(r.Kunci);
            penjaga.enabled = false;
        }

        /// <summary>Hancurkan dunia dan kembalikan pengaturan waktu/sesi.</summary>
        public void Selesai()
        {
            if (Utama != null) Object.Destroy(Utama.gameObject);
            Time.captureFramerate = (int)_captureLama;
            Time.fixedDeltaTime = _fixedLama;
            Sesi.Setel();
        }

        /// <summary>Tunggu sejumlah bingkai (1 bingkai = 1/60 detik permainan bila captureFramerate = 60).</summary>
        public static IEnumerator Bingkai(int jumlah)
        {
            for (int i = 0; i < jumlah; i++) yield return null;
        }
    }
}
