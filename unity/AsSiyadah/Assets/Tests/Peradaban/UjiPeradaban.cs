using System.Collections;
using System.Collections.Generic;
using System.IO;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using AsSiyadah.Kontrak;
using AsSiyadah.Peradaban;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace AsSiyadah.Tests
{
    /// <summary>
    /// Padanan uji/uji_peradaban.gd bagian modul peradaban: bonus daerah, riset, naik zaman (landmark), lawan komputer, tombol di balai kota,
    /// nuklir, Roziq, ciri khas daerah, menang merebut daerah. Modul selain peradaban dimatikan (seperti Godot); markas dan tempur bisa null
    /// (jalur cadangan) atau tiruan yang mengimplementasikan IMarkas dan ITempur.
    /// Waktu: tunggu dengan jumlah langkah fisika tetap (1/60 detik); uji yang hanya menguji fungsi waktu memajukannya lewat Langkah().
    /// </summary>
    public partial class UjiPeradaban
    {
        private static readonly string[] LamonganGresik = { "lamongan", "gresik" };
        private PermainanPeradaban _p;
        private string _berkas;

        [SetUp]
        public void Siapkan()
        {
            _berkas = Path.Combine(Application.temporaryCachePath, "uji_peradaban_" + System.Guid.NewGuid().ToString("N") + ".json");
            ProgresKampanye.Berkas = _berkas;   // jangan sentuh progres asli
        }

        [TearDown]
        public void Bersihkan()
        {
            _p?.Selesai();
            _p = null;
            ProgresKampanye.Berkas = null;
            if (File.Exists(_berkas)) File.Delete(_berkas);
        }

        private static void Maju(ModulPeradaban per, float detik)
        {
            int n = Mathf.RoundToInt(detik * 60f);
            for (int i = 0; i < n; i++) per.Langkah(1f / 60f);
        }

        private Unit CariUnit(Tim t, string jenis)
        {
            foreach (var u in _p.Dunia.DaftarUnit)
                if (u.Tim == t && u.Jenis == jenis) return u;
            return null;
        }

        // ------------------------------------------------------------------ bonus daerah, bekal, pahlawan

        [UnityTest]
        public IEnumerator DaerahDikuasaiMemberiBonusTeknologiBekalDanPahlawan()
        {
            _p = PermainanPeradaban.Mulai(LamonganGresik, "jombang");
            yield return null;
            var per = _p.Per;
            Assert.IsNotNull(per, "modul peradaban termuat");
            Assert.AreEqual("peradaban", per.NamaModul);
            Assert.IsInstanceOf<IPeradaban>(per, "bisa diambil sebagai IPeradaban");
            var saya = _p.Saya;

            Assert.AreEqual(1.25f, saya.Kali("latih"), 1e-5f, "bonus Lamongan");
            Assert.AreEqual(1.3f, saya.Kali("hp_bangunan"), 1e-5f, "bonus Gresik");
            Assert.IsTrue(saya.Teknologi.Contains("khas_gresik") && saya.Teknologi.Contains("khas_lamongan"), "teknologi daerah dikuasai jadi milik pemain");
            Assert.GreaterOrEqual(saya.Stok["batu"], 150, "bekal dari Gresik (batu " + saya.Stok["batu"] + ")");
            Assert.AreEqual(150, saya.Stok["emas"], "bekal Gresik 50 emas di atas 100 awal");
        }

        [UnityTest]
        public IEnumerator LawanPunyaCiriKhasDanPahlawanRoziqHadir()
        {
            _p = PermainanPeradaban.Mulai(LamonganGresik, "jombang");
            yield return null;
            var per = _p.Per;
            var saya = _p.Saya;
            var lawan = _p.Lawan;
            Assert.IsTrue(lawan.Teknologi.Contains("khas_jombang"), "lawan punya ciri khas Jombang");
            Assert.AreEqual(0.75f, lawan.Kali("biaya_minyak"), 1e-5f, "komoditas Jombang");
            var warga = CariUnit(lawan, "warga");
            Assert.Greater(warga.LajuMaks, Data.Unit["warga"].Laju, "Seruduk Kebo Kicak: lebih cepat");
            Assert.Greater(warga.HpMaks, Data.Unit["warga"].Hp, "Seruduk Kebo Kicak: lebih tahan");
            var baru = _p.Dunia.BuatUnit("warga", lawan, new Vector3(0, 0, -30));
            Assert.AreEqual(Data.Unit["warga"].Hp * 1.15f, baru.HpMaks, 1e-3f, "unit baru lawan juga diperkuat");
            Assert.IsTrue(per.Pahlawan != null && per.Pahlawan.Jenis == "roziq" && per.Pahlawan.Tim == saya, "Roziq hadir sebagai pahlawan");
            Assert.IsNotNull(per.PapanNamaPahlawan, "papan nama Roziq");
            Assert.AreSame(_p.Dunia.transform, per.PapanNamaPahlawan.transform.parent, "papan nama bukan anak unit (tampilan membuang anak bermesh)");
            Assert.AreEqual("Roziq", per.PapanNamaPahlawan.GetComponent<TextMesh>().text);
            Assert.IsNull(per.Pahlawan.transform.Find("NamaPahlawan"));
            var balai = _p.BalaiKota(saya);
            Assert.AreEqual(1500f * 1.3f, balai.HpMaks, 0.01f, "bonus darah bangunan mengenai balai kota awal");
            Assert.AreEqual(balai.HpMaks, balai.Hp, 0.01f);
        }

        [UnityTest]
        public IEnumerator LabelHudBernamaTepatDanIsinya()
        {
            _p = PermainanPeradaban.Mulai(LamonganGresik, "tuban");
            yield return null;
            var ui = _p.Utama.UiAkar;
            var zaman = PermainanPeradaban.CariAnak(ui, "BarisZaman");
            var peringatan = PermainanPeradaban.CariAnak(ui, "PeringatanNuklir");
            Assert.IsNotNull(zaman, "GameObject BarisZaman");
            Assert.IsNotNull(peringatan, "GameObject PeringatanNuklir");
            Assert.AreSame(_p.Per.BarisZaman.rectTransform, zaman);
            _p.Per.SegarkanHud();
            Assert.AreEqual("Zaman Rintisan (1/4)", zaman.GetComponent<Text>().text);
            Assert.AreEqual("", peringatan.GetComponent<Text>().text);
            Assert.IsFalse(zaman.GetComponent<Text>().raycastTarget, "label tidak menelan klik");
            Assert.IsTrue(_p.Per.Riset(_p.Saya, "irigasi"));
            Maju(_p.Per, 15.5f);
            _p.Per.SegarkanHud();
            Assert.AreEqual("Zaman Rintisan (1/4)   Riset Irigasi Bengawan 51%", zaman.GetComponent<Text>().text);
        }

        // ------------------------------------------------------------------ riset

        [UnityTest, Timeout(600000)]
        public IEnumerator RisetDitolakTanpaBahanDanZamanLaluSelesaiMemberiBonus()
        {
            _p = PermainanPeradaban.Mulai(LamonganGresik, "jombang");
            yield return null;
            var per = _p.Per;
            var saya = _p.Saya;
            PermainanPeradaban.Kosongkan(saya);
            Assert.IsFalse(per.Riset(saya, "irigasi"), "riset ditolak tanpa bahan");
            PermainanPeradaban.Isi(saya);
            Assert.IsFalse(per.Riset(saya, "nuklir"), "riset nuklir ditolak di zaman 1");
            Assert.IsTrue(per.Riset(saya, "irigasi"), "riset irigasi dimulai");
            Assert.AreEqual("irigasi", per.SedangMeriset(saya));
            Assert.AreEqual(4900, saya.Stok["pangan"], "biaya irigasi terbayar (100 pangan)");
            Assert.IsFalse(per.Riset(saya, "latihan"), "hanya satu riset sekaligus");
            yield return _p.Tunggu(31f);   // 30 detik riset, lewat bingkai sungguhan
            Assert.IsTrue(saya.Teknologi.Contains("irigasi"), "irigasi selesai");
            Assert.AreEqual(1.15f, saya.Kali("kumpul"), 1e-5f, "bonusnya berlaku");
            Assert.AreEqual("", per.SedangMeriset(saya));
            Assert.IsFalse(per.Riset(saya, "irigasi"), "riset yang sudah dimiliki ditolak");
        }

        [UnityTest]
        public IEnumerator RisetTertundaTanpaBalaiKotaDanBiayaMemakaiPengali()
        {
            _p = PermainanPeradaban.Mulai(new[] { "lamongan" }, "tuban");
            yield return null;
            var per = _p.Per;
            var saya = _p.Saya;
            PermainanPeradaban.Isi(saya);
            // Biaya riset tidak dikali pengali bangunan; biaya landmark dikali "biaya_bangunan" (Bojonegoro 0,8).
            saya.GabungPengubah(new Dictionary<string, float> { { "biaya_bangunan", 0.8f }, { "biaya_minyak", 0.75f } });
            Assert.AreEqual(100, per.BiayaRiset(saya, "irigasi")["pangan"]);
            Assert.AreEqual(Mathf.RoundToInt(400 * 0.8f), per.BiayaBangun(saya, "alun_alun")["pangan"]);
            Assert.AreEqual(Mathf.RoundToInt(200 * 0.75f), per.BiayaRiset(saya, "nuklir")["minyak"], "pengali biaya minyak berlaku pada bahan minyak saja");
            Assert.AreEqual(500, per.BiayaRiset(saya, "nuklir")["emas"]);
            Assert.IsTrue(per.Riset(saya, "irigasi"));
            // Balai kota hilang: waktu riset tidak berjalan.
            var balai = _p.BalaiKota(saya);
            balai.Kena(1e9f);
            yield return null;
            Assert.IsFalse(per.BisaRiset(saya, "latihan"));
            Maju(per, 60f);
            Assert.IsFalse(saya.Teknologi.Contains("irigasi"), "tanpa balai kota atau landmark, riset tertunda");
        }

        // ------------------------------------------------------------------ naik zaman

        [UnityTest]
        public IEnumerator NaikZamanSampaiEmpatLewatLandmark()
        {
            _p = PermainanPeradaban.Mulai(LamonganGresik, "jombang");
            yield return null;
            var per = _p.Per;
            var saya = _p.Saya;
            var dunia = _p.Dunia;
            var pesan = new List<string>();
            dunia.Pesan += pesan.Add;
            foreach (int zaman in new[] { 2, 3, 4 })
            {
                PermainanPeradaban.Isi(saya);
                int sebelum = saya.Stok["pangan"];
                var pilihan = per.PilihanLandmark(saya);
                Assert.AreEqual(2, pilihan.Count, "dua pilihan landmark menuju zaman " + zaman);
                foreach (var j in pilihan) Assert.AreEqual(zaman, Data.Bangunan[j].NaikKe);
                var kaliSebelum = new Dictionary<string, float>(saya.Pengubah);
                Assert.IsTrue(per.NaikZaman(saya), "landmark zaman " + zaman + " mulai dibangun");
                Assert.Less(saya.Stok["pangan"], sebelum, "biaya landmark terbayar");
                Assert.IsTrue(per.LandmarkDibangun(saya));
                Assert.IsFalse(per.NaikZaman(saya), "tidak bisa dua landmark sekaligus");
                var proyek = _p.ProyekBelumJadi(saya);
                Assert.IsNotNull(proyek);
                Assert.IsNotNull(proyek.transform.Find("Badan/Tugu"), "tugu landmark tumbuh bersama bangunan");
                Assert.AreEqual(zaman - 1, saya.Zaman, "zaman belum naik sebelum rampung");
                proyek.Bangun(1f);
                Assert.AreEqual(zaman, saya.Zaman, "naik ke zaman " + zaman);
                Assert.IsFalse(per.LandmarkDibangun(saya));
                foreach (var kv in Data.Bangunan[proyek.Jenis].Bonus)
                {
                    float awal = kaliSebelum.TryGetValue(kv.Key, out var v) ? v : 1f;
                    Assert.AreEqual(awal * kv.Value, saya.Kali(kv.Key), 1e-4f, "bonus landmark " + kv.Key);
                }
                Assert.Contains(saya.Nama + " memasuki " + Data.Zaman[zaman - 1] + ".", pesan);
            }
            Assert.IsFalse(per.NaikZaman(saya), "tidak ada zaman 5");
        }

        [UnityTest]
        public IEnumerator LandmarkKeduaUntukZamanSamaTidakMemberiApaApa()
        {
            _p = PermainanPeradaban.Mulai(new[] { "lamongan" }, "tuban");
            yield return null;
            var per = _p.Per;
            var saya = _p.Saya;
            PermainanPeradaban.Isi(saya);
            Assert.IsTrue(per.NaikZaman(saya));
            var pertama = _p.ProyekBelumJadi(saya);
            string lain = per.PilihanLandmark(saya).Find(j => j != pertama.Jenis);
            pertama.Bangun(1f);
            Assert.AreEqual(2, saya.Zaman);
            float latih = saya.Kali("latih"), kumpul = saya.Kali("kumpul");
            _p.Dunia.BuatBangunan(lain, saya, new Vector3(-20, 0, 20), true);   // landmark kedua langsung jadi
            Assert.AreEqual(2, saya.Zaman, "zaman tidak naik lagi");
            Assert.AreEqual(latih, saya.Kali("latih"));
            Assert.AreEqual(kumpul, saya.Kali("kumpul"));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator LawanKomputerMemakaiFungsiYangSamaTanpaModulMarkas()
        {
            _p = PermainanPeradaban.Mulai(LamonganGresik, "jombang");
            yield return null;
            Assume.That(_p.Dunia.AmbilModul("markas"), Is.Null, "jalur cadangan hanya berlaku tanpa modul markas");
            var per = _p.Per;
            var lawan = _p.Lawan;
            PermainanPeradaban.Isi(lawan);
            Assert.IsTrue(per.NaikZaman(lawan), "lawan bisa naik zaman");
            yield return _p.Tunggu(61f);   // landmark 60 detik, rampung sendiri
            Assert.AreEqual(2, lawan.Zaman, "landmark lawan rampung (zaman " + lawan.Zaman + ")");
            Assert.IsTrue(per.Riset(lawan, "baja"), "lawan bisa meriset");
        }

    }
}
