using System;
using System.Collections.Generic;
using System.Linq;
using AsSiyadah.Inti;
using NUnit.Framework;
using UnityEngine;

namespace AsSiyadah.Tests
{
    /// <summary>Validasi isi 38 daerah Jatim (IsiDaerahJatim.Buat). Sengaja tidak memakai Data.Daerah.</summary>
    public sealed class UjiIsiDaerah
    {
        private static readonly string[] KunciSemua =
        {
            "bangkalan", "banyuwangi", "blitar", "bojonegoro", "bondowoso", "gresik", "jember", "jombang", "kediri", "lamongan",
            "lumajang", "madiun", "magetan", "malang", "mojokerto", "nganjuk", "ngawi", "pacitan", "pamekasan", "pasuruan",
            "ponorogo", "probolinggo", "sampang", "sidoarjo", "situbondo", "sumenep", "trenggalek", "tuban", "tulungagung",
            "kota_batu", "kota_blitar", "kota_kediri", "kota_madiun", "kota_malang", "kota_mojokerto", "kota_pasuruan",
            "kota_probolinggo", "surabaya",
        };

        private static readonly string[] KunciPengubah = { "latih", "pulih", "hp_bangunan", "biaya_bangunan", "biaya_minyak", "serang", "kumpul" };
        private static readonly string[] JenisBahan = { "pangan", "emas", "kayu", "batu" };
        private static readonly string[] JenisSah = { "pangan", "emas", "kayu", "batu", "pulih", "amuk", "pasukan", "perkuat", "" };
        private static readonly string[] EnamLama = { "lamongan", "tuban", "gresik", "bojonegoro", "jombang", "mojokerto" };

        private const float JarakWarnaMin = 0.15f;
        private const int BatasJenisIstimewaBaru = 2;

        private static List<DataDaerah> Semua() => IsiDaerahJatim.Buat();

        private static float Jarak(Color a, Color b)
            => Mathf.Sqrt((a.r - b.r) * (a.r - b.r) + (a.g - b.g) * (a.g - b.g) + (a.b - b.b) * (a.b - b.b));

        [Test]
        public void TigaPuluhDelapanDaerahDenganKunciYangBenar()
        {
            var daftar = Semua();
            Assert.AreEqual(38, daftar.Count);
            var kunci = daftar.Select(d => d.Kunci).ToList();
            CollectionAssert.AllItemsAreUnique(kunci);
            CollectionAssert.AreEquivalent(KunciSemua, kunci);
        }

        [Test]
        public void UrutanLamonganDuluDanMojokertoTerakhir()
        {
            var daftar = Semua();
            Assert.AreEqual("lamongan", daftar[0].Kunci);
            Assert.AreEqual("mojokerto", daftar[daftar.Count - 1].Kunci);
        }

        [Test]
        public void FieldWajibTerisi()
        {
            foreach (var d in Semua())
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(d.Nama), d.Kunci + ": Nama kosong");
                Assert.IsFalse(string.IsNullOrWhiteSpace(d.Komoditas), d.Kunci + ": Komoditas kosong");
                Assert.IsFalse(string.IsNullOrWhiteSpace(d.Cerita), d.Kunci + ": Cerita kosong");
                Assert.IsNotNull(d.Khas, d.Kunci + ": Khas null");
                Assert.IsFalse(string.IsNullOrWhiteSpace(d.Khas.Nama), d.Kunci + ": Khas.Nama kosong");
                Assert.IsFalse(string.IsNullOrWhiteSpace(d.Khas.Info), d.Kunci + ": Khas.Info kosong");
                Assert.IsNotNull(d.Bekal, d.Kunci + ": Bekal null");
                Assert.IsNotNull(d.Bonus, d.Kunci + ": Bonus null");
            }
        }

        [Test]
        public void NamaTampilanUnik()
        {
            CollectionAssert.AllItemsAreUnique(Semua().Select(d => d.Nama).ToList());
        }

        [Test]
        public void TetanggaTingkatSyaratDibiarkanKosong()
        {
            // Diisi penyambung di Data.cs, bukan di sini.
            foreach (var d in Semua())
            {
                Assert.IsTrue(d.Tetangga == null || d.Tetangga.Count == 0, d.Kunci + ": Tetangga tidak boleh diisi di sini");
                Assert.AreEqual(0, d.Tingkat, d.Kunci + ": Tingkat tidak boleh diisi di sini");
                Assert.IsFalse(d.PunyaSyarat, d.Kunci + ": Syarat tidak boleh diisi di sini");
            }
        }

        [Test]
        public void BonusTepatSatuPengubahSahDenganNilaiWajar()
        {
            foreach (var d in Semua())
            {
                Assert.AreEqual(1, d.Bonus.Count, d.Kunci + ": Bonus harus tepat satu kunci");
                var kv = d.Bonus.First();
                Assert.Contains(kv.Key, KunciPengubah, d.Kunci + ": kunci pengubah tak dikenal " + kv.Key);
                Assert.GreaterOrEqual(kv.Value, 0.5f, d.Kunci);
                Assert.LessOrEqual(kv.Value, 2.0f, d.Kunci);
                Assert.AreNotEqual(1.0f, kv.Value, d.Kunci + ": bonus 1.0 tidak berarti apa-apa");
            }
        }

        [Test]
        public void ArahBonusSesuaiArtiPengubah()
        {
            // biaya_* harus < 1 (lebih murah); pengubah lain > 1 (lebih kuat).
            foreach (var d in Semua())
            {
                var kv = d.Bonus.First();
                if (kv.Key.StartsWith("biaya_")) Assert.Less(kv.Value, 1.0f, d.Kunci + ": biaya harus < 1");
                else Assert.Greater(kv.Value, 1.0f, d.Kunci + ": pengubah harus > 1");
            }
        }

        [Test]
        public void SemuaKunciPengubahTerpakai()
        {
            var terpakai = new HashSet<string>(Semua().Select(d => d.Bonus.First().Key));
            foreach (var k in KunciPengubah) Assert.IsTrue(terpakai.Contains(k), "pengubah tak pernah dipakai: " + k);
        }

        [Test]
        public void PengubahTersebarMerata()
        {
            // Tak ada pengubah yang dipakai lebih dari 8 daerah.
            foreach (var g in Semua().GroupBy(d => d.Bonus.First().Key))
                Assert.LessOrEqual(g.Count(), 8, "pengubah terlalu dominan: " + g.Key);
        }

        [Test]
        public void JenisKhasSahDanNilaiMasukAkal()
        {
            foreach (var d in Semua())
            {
                var k = d.Khas;
                Assert.Contains(k.Jenis, JenisSah, d.Kunci + ": jenis khas tak sah '" + k.Jenis + "'");
                if (Array.IndexOf(JenisBahan, k.Jenis) >= 0)
                {
                    Assert.Greater(k.Nilai, 0.0f, d.Kunci);
                    Assert.LessOrEqual(k.Nilai, 1.0f, d.Kunci + ": laju bahan terlalu tinggi");
                }
                else if (k.Jenis == "pulih")
                {
                    Assert.GreaterOrEqual(k.Nilai, 0.5f, d.Kunci);
                    Assert.LessOrEqual(k.Nilai, 1.5f, d.Kunci);
                }
            }
        }

        [Test]
        public void NamaKhasUnik()
        {
            CollectionAssert.AllItemsAreUnique(Semua().Select(d => d.Khas.Nama).ToList());
        }

        [Test]
        public void InfoKhasMenyebutNilaiYangSebenarnya()
        {
            // Untuk entri baru: angka di Info (koma desimal) harus sama dengan Nilai, bila ada.
            var lama = new HashSet<string>(EnamLama);
            foreach (var d in Semua())
            {
                if (lama.Contains(d.Kunci)) continue;
                var k = d.Khas;
                if (Array.IndexOf(JenisBahan, k.Jenis) < 0 && k.Jenis != "pulih") continue;
                string angka = k.Nilai.ToString("0.0#", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
                if (angka.EndsWith(",0")) angka = angka.Substring(0, angka.Length - 2);
                StringAssert.Contains(angka, k.Info, d.Kunci + ": Info tidak menyebut nilai " + angka);
            }
        }

        [Test]
        public void JenisIstimewaBaruTerbatas()
        {
            var lama = new HashSet<string>(EnamLama);
            foreach (var jenis in new[] { "amuk", "pasukan", "perkuat" })
            {
                int baru = Semua().Count(d => !lama.Contains(d.Kunci) && d.Khas.Jenis == jenis);
                Assert.LessOrEqual(baru, BatasJenisIstimewaBaru, "terlalu banyak daerah baru berjenis " + jenis);
            }
        }

        [Test]
        public void JenisKhasBervariasi()
        {
            var jenis = new HashSet<string>(Semua().Select(d => d.Khas.Jenis));
            foreach (var j in new[] { "pangan", "emas", "kayu", "batu", "pulih", "amuk", "pasukan", "perkuat" })
                Assert.IsTrue(jenis.Contains(j), "jenis tak terpakai: " + j);
        }

        [Test]
        public void WarnaUnikDanBerjarak()
        {
            var daftar = Semua();
            for (int i = 0; i < daftar.Count; i++)
                for (int j = i + 1; j < daftar.Count; j++)
                    Assert.GreaterOrEqual(Jarak(daftar[i].Warna, daftar[j].Warna), JarakWarnaMin,
                        daftar[i].Kunci + " dan " + daftar[j].Kunci + " terlalu mirip warnanya");
        }

        [Test]
        public void WarnaTerbacaDiAtasLatarBiruTua()
        {
            var latar = new Color(0.1f, 0.2f, 0.32f);
            foreach (var d in Semua())
            {
                var w = d.Warna;
                float terang = 0.3f * w.r + 0.59f * w.g + 0.11f * w.b;
                Assert.GreaterOrEqual(terang, 0.25f, d.Kunci + ": terlalu gelap");
                Assert.GreaterOrEqual(Jarak(w, latar), 0.3f, d.Kunci + ": kurang kontras terhadap latar peta");
            }
        }

        [Test]
        public void MinyakDanBekalWajar()
        {
            foreach (var d in Semua())
            {
                Assert.GreaterOrEqual(d.Minyak, 0, d.Kunci);
                Assert.LessOrEqual(d.Minyak, 2000, d.Kunci);
                int total = 0;
                foreach (var kv in d.Bekal)
                {
                    Assert.Contains(kv.Key, Data.Bahan, d.Kunci + ": bahan bekal tak sah " + kv.Key);
                    Assert.Greater(kv.Value, 0, d.Kunci + ": jumlah bekal harus > 0");
                    total += kv.Value;
                }
                Assert.LessOrEqual(total, 300, d.Kunci + ": bekal terlalu banyak");
            }
        }

        [Test]
        public void MinyakBojonegoroTertinggi()
        {
            var daftar = Semua();
            var puncak = daftar.OrderByDescending(d => d.Minyak).First();
            Assert.AreEqual("bojonegoro", puncak.Kunci);
        }

        [Test]
        public void EnamDaerahLamaIdentikDenganAslinya()
        {
            // Nilai dikunci di sini (salinan dari Data.cs di main, commit f2454b1) supaya tak ikut berubah bila penyambung diubah.
            var daftar = Semua().ToDictionary(d => d.Kunci);
            Lama(daftar, "lamongan", "Lamongan", "Lele dan bandeng", "Joko Tingkir", "latih", 1.25f, new Color(0.1f, 0.55f, 0.3f), 0, new Dictionary<string, int>(),
                "Tambak Lele", "Tambak menghasilkan pangan terus-menerus.", "pangan", 0.5f);
            Lama(daftar, "tuban", "Tuban", "Siwalan", "Ranggalawe", "pulih", 2.0f, new Color(0.15f, 0.35f, 0.75f), 600, new Dictionary<string, int> { { "pangan", 100 }, { "kayu", 50 } },
                "Amuk Ranggalawe", "Begitu bangunannya rusak parah, serangan naik 30%.", "amuk", 0.0f);
            Lama(daftar, "gresik", "Gresik", "Semen", "Nyai Ageng Pinatih", "hp_bangunan", 1.3f, new Color(0.75f, 0.65f, 0.15f), 600, new Dictionary<string, int> { { "batu", 150 }, { "emas", 50 } },
                "Bandar Dagang", "Pelabuhan dagang menghasilkan emas terus-menerus.", "emas", 1.0f);
            Lama(daftar, "bojonegoro", "Bojonegoro", "Jati", "Angling Dharma", "biaya_bangunan", 0.8f, new Color(0.5f, 0.3f, 0.12f), 2000, new Dictionary<string, int> { { "kayu", 150 }, { "minyak", 100 } },
                "Aji Angling Dharma", "Pasukan memulihkan diri perlahan.", "pulih", 1.5f);
            Lama(daftar, "jombang", "Jombang", "Tebu", "Kebo Kicak", "biaya_minyak", 0.75f, new Color(0.35f, 0.65f, 0.2f), 800, new Dictionary<string, int> { { "pangan", 200 } },
                "Seruduk Kebo Kicak", "Pasukan lebih cepat dan lebih tahan.", "perkuat", 0.0f);
            Lama(daftar, "mojokerto", "Mojokerto", "Cor kuningan", "Majapahit dan Gajah Mada", "serang", 1.2f, new Color(0.7f, 0.15f, 0.1f), 1000, new Dictionary<string, int> { { "emas", 200 } },
                "Sumpah Palapa", "Pasukan Bhayangkara datang berkala.", "pasukan", 0.0f);
        }

        private static void Lama(Dictionary<string, DataDaerah> daftar, string kunci, string nama, string komoditas, string cerita,
            string kunciBonus, float bonus, Color warna, int minyak, Dictionary<string, int> bekal,
            string namaKhas, string infoKhas, string jenis, float nilai)
        {
            var d = daftar[kunci];
            Assert.AreEqual(nama, d.Nama, kunci);
            Assert.AreEqual(komoditas, d.Komoditas, kunci);
            Assert.AreEqual(cerita, d.Cerita, kunci);
            Assert.AreEqual(1, d.Bonus.Count, kunci);
            Assert.AreEqual(bonus, d.Bonus[kunciBonus], 1e-5f, kunci);
            Assert.AreEqual(warna.r, d.Warna.r, 1e-5f, kunci);
            Assert.AreEqual(warna.g, d.Warna.g, 1e-5f, kunci);
            Assert.AreEqual(warna.b, d.Warna.b, 1e-5f, kunci);
            Assert.AreEqual(minyak, d.Minyak, kunci);
            Assert.AreEqual(bekal.Count, d.Bekal.Count, kunci);
            foreach (var kv in bekal) Assert.AreEqual(kv.Value, d.Bekal[kv.Key], kunci + " bekal " + kv.Key);
            Assert.AreEqual(namaKhas, d.Khas.Nama, kunci);
            Assert.AreEqual(infoKhas, d.Khas.Info, kunci);
            Assert.AreEqual(jenis, d.Khas.Jenis, kunci);
            Assert.AreEqual(nilai, d.Khas.Nilai, 1e-5f, kunci);
        }
    }
}
