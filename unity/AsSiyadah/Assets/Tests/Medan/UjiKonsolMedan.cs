using System.Collections;
using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Penghuni;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TempurModul = AsSiyadah.Tempur.Tempur;

namespace AsSiyadah.Tests.MedanUji
{
    /// <summary>
    /// Konsol bersih saat medan Jatim berjalan nyata (paket F): memuat adegan Jatim.unity, lalu 4 menit permainan dengan pasukan
    /// berjalan lintas peta, kamera menyapu (peta penuh, zoom), daerah dibangunkan/ditidurkan, daerah direbut, dan pasukan menyerang balai.
    /// Semua log Error/Exception/Assert menggagalkan uji; peringatan dicatat dan dicetak ("[konsol] peringatan ..."), tidak boleh ada
    /// kecuali yang tercantum di <see cref="PeringatanDiizinkan"/>.
    /// </summary>
    public sealed class UjiKonsolMedan
    {
        /// <summary>Potongan teks peringatan yang diketahui tak berbahaya (kosong = tidak ada peringatan yang diizinkan).</summary>
        private static readonly string[] PeringatanDiizinkan = new string[0];

        private readonly List<string> _galat = new List<string>();
        private readonly List<string> _peringatan = new List<string>();

        private void Tangkap(string pesan, string jejak, LogType jenis)
        {
            switch (jenis)
            {
                case LogType.Error:
                case LogType.Exception:
                case LogType.Assert:
                    _galat.Add(jenis + ": " + pesan + "\n" + jejak);
                    break;
                case LogType.Warning:
                    _peringatan.Add(pesan);
                    break;
            }
        }

        [TearDown]
        public void Bersihkan()
        {
            Application.logMessageReceived -= Tangkap;
            if (Utama.Saat != null) Object.Destroy(Utama.Saat.gameObject);
            foreach (var akar in SceneManager.GetActiveScene().GetRootGameObjects()) Object.Destroy(akar);
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
            Sesi.Setel();
        }

        [UnityTest, Timeout(1200000)]
        public IEnumerator AdeganJatimBerjalanEmpatMenitTanpaGalatDanPeringatan()
        {
            Sesi.Setel();
            Time.captureFramerate = 60;
            // Awal sesudah penangkap terpasang, supaya log pemuatan adegan ikut terpantau (LogAssert dimatikan agar galat tidak menghentikan uji di tengah).
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += Tangkap;
            yield return SceneManager.LoadSceneAsync("Jatim");
            yield return null;
            var utama = Utama.Saat;
            Assert.IsNotNull(utama);
            int tunggu = 0;
            while (utama.Memuat && tunggu++ < 6000) yield return null;
            Assert.IsFalse(utama.Memuat);
            yield return PermainanUji.Bingkai(10);
            var d = utama.Dunia;
            var tempur = d.AmbilModul<TempurModul>();
            var penjaga = d.AmbilModul<PenjagaDaerah>();

            // 1. pasukan besar berjalan lintas peta (Lamongan -> Banyuwangi) sementara kamera mengikuti
            var pasukan = new List<Unit>();
            for (int i = 0; i < 30; i++) pasukan.Add(d.BuatUnit(i < 24 ? "prajurit" : "tank", d.Pemain, Medan.Pusat("lamongan") + new Vector3(-20f + (i % 10) * 2f, 0f, -40f - (i / 10) * 2f)));
            yield return PermainanUji.Bingkai(10);
            tempur.SerangJalan(pasukan, Medan.Pusat("tuban"));
            for (int menit = 0; menit < 4; menit++)
            {
                for (int detik = 0; detik < 60; detik++)
                {
                    if (detik == 5) d.Kamera.PetaPenuh();
                    if (detik == 15) { d.Kamera.KeTitik(Medan.Pusat("tuban")); d.Kamera.Jarak = 60f; }
                    if (detik == 25) d.Kamera.KeTitik(Medan.Pusat("malang"));
                    if (detik == 35) { d.Kamera.KeTitik(Medan.Pusat("lamongan")); d.Kamera.Jarak = 40f; }
                    if (detik == 45 && menit == 1) d.Wilayah.Rebut("sidoarjo");   // direbut tanpa pertempuran: selimut, minimap, penjaga
                    if (detik == 50 && menit == 2) foreach (var r in new List<RekamDaerah>(penjaga.Daftar)) penjaga.Redam(r.Kunci);
                    yield return PermainanUji.Bingkai(60);
                }
            }
            Assert.IsFalse(d.Berakhir);
            int menjauh = 0;
            foreach (var u in pasukan) if (Entitas.Sah(u) && Geo.JarakDatar(u.Posisi, Medan.Pusat("lamongan")) > 60f) menjauh++;
            Assert.Greater(menjauh, 0, "pasukan benar-benar berjalan (uji tidak kosong)");
            Debug.Log("[konsol] pasukan di luar 60 m dari Lamongan: " + menjauh + "/" + pasukan.Count + ", daerah aktif " + penjaga.JumlahAktif + ", Tuban milik pemain: " + d.Wilayah.Milik("tuban"));

            LogAssert.ignoreFailingMessages = false;
            Application.logMessageReceived -= Tangkap;
            foreach (var p in _peringatan) Debug.Log("[konsol] peringatan: " + p);
            Debug.Log("[konsol] " + _galat.Count + " galat, " + _peringatan.Count + " peringatan selama 4 menit permainan");
            Assert.IsEmpty(_galat, string.Join("\n---\n", _galat));
            var tak = _peringatan.FindAll(w => !System.Array.Exists(PeringatanDiizinkan, izin => w.Contains(izin)));
            Assert.IsEmpty(tak, "peringatan tak terduga:\n" + string.Join("\n", tak));
        }
    }
}
