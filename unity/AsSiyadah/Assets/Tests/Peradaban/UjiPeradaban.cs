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
    /// Padanan uji/uji_peradaban.gd bagian modul peradaban: bonus daerah, riset, bangunan khas (landmark), lawan komputer, tombol di balai kota,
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
            var status = PermainanPeradaban.CariAnak(ui, "BarisStatus");
            var peringatan = PermainanPeradaban.CariAnak(ui, "PeringatanNuklir");
            Assert.IsNotNull(status, "GameObject BarisStatus");
            Assert.IsNotNull(peringatan, "GameObject PeringatanNuklir");
            Assert.AreSame(_p.Per.BarisStatus.rectTransform, status);
            _p.Per.SegarkanHud();
            Assert.AreEqual("Bangunan khas 0/6", status.GetComponent<Text>().text);
            Assert.AreEqual("", peringatan.GetComponent<Text>().text);
            Assert.IsFalse(status.GetComponent<Text>().raycastTarget, "label tidak menelan klik");
            Assert.IsTrue(_p.Per.Riset(_p.Saya, "irigasi"));
            Maju(_p.Per, 15.5f);
            _p.Per.SegarkanHud();
            Assert.AreEqual("Bangunan khas 0/6   Riset Irigasi Bengawan 51%", status.GetComponent<Text>().text);
        }

        // ------------------------------------------------------------------ riset

        [UnityTest, Timeout(600000)]
        public IEnumerator RisetDitolakTanpaBahanLaluSelesaiMemberiBonus()
        {
            _p = PermainanPeradaban.Mulai(LamonganGresik, "jombang");
            yield return null;
            var per = _p.Per;
            var saya = _p.Saya;
            PermainanPeradaban.Kosongkan(saya);
            Assert.IsFalse(per.Riset(saya, "irigasi"), "riset ditolak tanpa bahan");
            PermainanPeradaban.Isi(saya);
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
            // Biaya riset tidak dikali pengali bangunan; biaya bangunan khas dikali "biaya_bangunan" (Bojonegoro 0,8).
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

        // ------------------------------------------------------------------ bangunan khas (landmark), tanpa zaman

        [UnityTest]
        public IEnumerator SemuaLandmarkDapatDidirikanSatuPerTimDanMemberiBonusTanpaZaman()
        {
            _p = PermainanPeradaban.Mulai(LamonganGresik, "jombang");
            yield return null;
            var per = _p.Per;
            var saya = _p.Saya;
            var dunia = _p.Dunia;
            var pesan = new List<string>();
            dunia.Pesan += pesan.Add;
            Assert.AreEqual(6, Data.DaftarLandmark.Count);
            int jadi = 0;
            foreach (var jenis in Data.DaftarLandmark)
            {
                PermainanPeradaban.Isi(saya);
                int sebelum = saya.Stok["pangan"];
                var kaliSebelum = new Dictionary<string, float>(saya.Pengubah);
                Assert.IsFalse(per.PunyaLandmark(saya, jenis));
                Assert.IsTrue(per.BangunLandmark(saya, jenis), jenis + " dapat didirikan sejak awal (tanpa syarat zaman)");
                Assert.Less(saya.Stok["pangan"], sebelum, "biaya " + jenis + " terbayar");
                Assert.IsTrue(per.PunyaLandmark(saya, jenis));
                Assert.IsFalse(per.BangunLandmark(saya, jenis), "paling banyak satu " + jenis + " per tim");
                Assert.IsFalse(per.DirikanLandmark(saya, jenis, new Vector3(-20f, 0f, 20f)), "juga lewat titik langsung");
                Assert.IsFalse(AturanBangun.Boleh(dunia, saya, jenis));
                Assert.AreEqual("Sudah dimiliki", AturanBangun.Alasan(dunia, saya, jenis));
                var proyek = _p.ProyekBelumJadi(saya);
                Assert.IsNotNull(proyek);
                Assert.AreEqual(jenis, proyek.Jenis);
                Assert.IsNotNull(proyek.transform.Find("Badan/Tugu"), "tugu landmark tumbuh bersama bangunan");
                Assert.AreEqual(jadi, per.JumlahLandmarkJadi(saya));
                foreach (var kv in Data.Bangunan[jenis].Bonus)
                    Assert.AreEqual(kaliSebelum.TryGetValue(kv.Key, out var v0) ? v0 : 1f, saya.Kali(kv.Key), 1e-4f, "bonus " + jenis + " baru berlaku setelah rampung");
                proyek.Bangun(1f);
                jadi++;
                Assert.AreEqual(jadi, per.JumlahLandmarkJadi(saya));
                foreach (var kv in Data.Bangunan[jenis].Bonus)
                {
                    float awal = kaliSebelum.TryGetValue(kv.Key, out var v) ? v : 1f;
                    Assert.AreEqual(awal * kv.Value, saya.Kali(kv.Key), 1e-4f, "bonus landmark " + jenis + " " + kv.Key);
                }
                Assert.Contains(saya.Nama + " mendirikan " + Data.Bangunan[jenis].Nama + ".", pesan);
            }
            Assert.AreEqual(Data.DaftarLandmark.Count, per.JumlahLandmarkJadi(saya), "keenam landmark berdiri berdampingan");
        }

        [UnityTest]
        public IEnumerator LandmarkLangsungJadiMemberiBonusSekaliBahkanBilaRuntuhLaluDidirikanLagi()
        {
            _p = PermainanPeradaban.Mulai(new[] { "lamongan" }, "tuban");
            yield return null;
            var saya = _p.Saya;
            float kumpul = saya.Kali("kumpul");
            var pertama = _p.Dunia.BuatBangunan("alun_alun", saya, new Vector3(-20, 0, 20), true);   // langsung jadi
            Assert.AreEqual(kumpul * 1.15f, saya.Kali("kumpul"), 1e-4f, "bonus Alun-Alun berlaku");
            pertama.Kena(1e9f);
            yield return null;
            Assert.IsFalse(_p.Per.PunyaLandmark(saya, "alun_alun"), "yang runtuh tidak dihitung: boleh didirikan lagi");
            Assert.IsTrue(AturanBangun.Boleh(_p.Dunia, saya, "alun_alun"));
            _p.Dunia.BuatBangunan("alun_alun", saya, new Vector3(-20, 0, 20), true);
            Assert.AreEqual(kumpul * 1.15f, saya.Kali("kumpul"), 1e-4f, "bonus tidak dilipatgandakan oleh pembangunan ulang");
        }

        [UnityTest]
        public IEnumerator SemuaRisetTersediaSejakAwalTanpaSyaratZaman()
        {
            _p = PermainanPeradaban.Mulai(new[] { "lamongan" }, "tuban");
            yield return null;
            var per = _p.Per;
            var saya = _p.Saya;
            PermainanPeradaban.Isi(saya);
            foreach (var kv in Data.Riset)
                Assert.IsTrue(per.BisaRiset(saya, kv.Key), "riset " + kv.Key + " tersedia sejak awal (hanya butuh bahan dan balai kota)");
            Assert.IsTrue(per.Riset(saya, "nuklir"), "program nuklir tanpa syarat zaman 4");
            Assert.IsFalse(per.BisaNuklir(saya), "rudal tetap butuh riset selesai dan uranium");
            per.BeriTeknologi(saya, "nuklir");
            Assert.IsTrue(per.BisaNuklir(saya), "riset ada, uranium dan emas cukup: rudal siap");
            saya.Stok["uranium"] = 99;
            Assert.IsFalse(per.BisaNuklir(saya), "uranium kurang dari 100");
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
            float kumpul = lawan.Kali("kumpul");
            Assert.IsTrue(per.BangunLandmark(lawan, "alun_alun"), "lawan bisa mendirikan bangunan khas");
            yield return _p.Tunggu(61f);   // landmark 60 detik, rampung sendiri
            Assert.AreEqual(1, per.JumlahLandmarkJadi(lawan), "landmark lawan rampung");
            Assert.AreEqual(kumpul * 1.15f, lawan.Kali("kumpul"), 1e-4f, "bonusnya berlaku untuk lawan juga");
            Assert.IsTrue(per.Riset(lawan, "baja"), "lawan bisa meriset");
        }

    }
}
