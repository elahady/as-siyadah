using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using NUnit.Framework;
using UnityEngine;

namespace AsSiyadah.Tests
{
    /// <summary>Kontrak medan Jatim (P0): koordinat, pencarian daerah, <see cref="Wilayah"/>, dan reset <see cref="Sesi.Mode"/>. Murni, tanpa adegan.</summary>
    public sealed class UjiMedan
    {
        [SetUp, TearDown]
        public void Reset() => Sesi.Setel();

        [Test]
        public void KonstantaMedanSamaDenganData()
        {
            Assert.AreEqual(GeometriPeta.UkuranPeta.x, Medan.Lebar, 1e-3f);
            Assert.AreEqual(GeometriPeta.UkuranPeta.y, Medan.Tinggi, 1e-3f);
            var b = Medan.Batas;
            Assert.AreEqual(-1000f, b.xMin, 1e-3f);
            Assert.AreEqual(-551.65f, b.yMin, 1e-3f);
            Assert.AreEqual(2000f, b.width, 1e-3f);
            Assert.AreEqual(1103.3f, b.height, 1e-3f);
        }

        [Test]
        public void DariPetaDanKePetaBolakBalik()
        {
            var uji = new[]
            {
                new Vector2(0, 0), new Vector2(2000, 1103.3f), new Vector2(739, 256), new Vector2(984.3f, 229.6f),
                new Vector2(1000, 551.65f), new Vector2(123.4f, 987.6f),
            };
            foreach (var p in uji)
            {
                var w = Medan.DariPeta(p);
                Assert.AreEqual(0f, w.y, "dunia di tanah");
                var kembali = Medan.KePeta(w);
                Assert.AreEqual(p.x, kembali.x, 1e-3f);
                Assert.AreEqual(p.y, kembali.y, 1e-3f);
            }
            var tengah = Medan.DariPeta(new Vector2(1000, 551.65f));
            Assert.AreEqual(0f, tengah.x, 1e-4f);
            Assert.AreEqual(0f, tengah.z, 1e-4f);
            // Aturan arah: utara = +Z (y peta kecil), timur = +X.
            Assert.AreEqual(-1000f, Medan.DariPeta(Vector2.zero).x, 1e-4f);
            Assert.AreEqual(551.65f, Medan.DariPeta(Vector2.zero).z, 1e-4f);
            // Lamongan sesuai dokumen: balai di (-261; 295,65).
            var lam = Medan.Pusat("lamongan");
            Assert.AreEqual(-261f, lam.x, 0.5f);
            Assert.AreEqual(295.65f, lam.z, 0.5f);
            Assert.AreEqual(GeometriPeta.Pusat("lamongan").x - 1000f, lam.x, 1e-3f);
        }

        [Test]
        public void PusatSetiapDaerahBerada_DiDaerahItu()
        {
            Assert.AreEqual(38, GeometriPeta.Kunci.Count);
            foreach (var k in GeometriPeta.Kunci)
                Assert.AreEqual(k, Medan.DaerahDi(Medan.Pusat(k)), "DaerahDi(Pusat(" + k + "))");
        }

        [Test]
        public void JariSamaDenganGeometri()
        {
            foreach (var k in GeometriPeta.Kunci)
            {
                Assert.AreEqual(GeometriPeta.Jari(k), Medan.Jari(k));
                Assert.Greater(Medan.Jari(k), 5f, k);
            }
        }

        [Test]
        public void JarakKeTepiPositifDiDalamNegatifDiLuar()
        {
            foreach (var k in GeometriPeta.Kunci)
            {
                float d = Medan.JarakKeTepi(k, Medan.Pusat(k));
                Assert.Greater(d, 0f, k + ": pusat di dalam");
                // Pusat = titik terdalam, jadi jaraknya ke tepi = jari-jari (data dibulatkan 0,1).
                Assert.AreEqual(Medan.Jari(k), d, Mathf.Max(0.5f, Medan.Jari(k) * 0.03f), k + ": jarak ke tepi di pusat ~ jari-jari");
            }
            // Di luar: pusat Tuban bukan di Lamongan.
            Assert.Less(Medan.JarakKeTepi("lamongan", Medan.Pusat("tuban")), 0f);
            // Enklaf: pusat Kota Blitar ada di lubang Kab. Blitar, jadi negatif untuk kabupaten, positif untuk kota.
            Assert.Less(Medan.JarakKeTepi("blitar", Medan.Pusat("kota_blitar")), 0f);
            Assert.Greater(Medan.JarakKeTepi("kota_blitar", Medan.Pusat("kota_blitar")), 0f);
        }

        [Test]
        public void SuramaduMenyambungBangkalanDanSurabayaDenganCelahLaut()
        {
            Assert.AreEqual("bangkalan", Medan.DaerahDi(Medan.SuramaduBangkalan), "ujung Bangkalan");
            Assert.AreEqual("surabaya", Medan.DaerahDi(Medan.SuramaduSurabaya), "ujung Surabaya");
            Assert.IsTrue(Medan.Daratan(Medan.SuramaduBangkalan));
            Assert.IsTrue(Medan.Daratan(Medan.SuramaduSurabaya));
            float celah = Geo.JarakDatar(Medan.SuramaduBangkalan, Medan.SuramaduSurabaya);
            Assert.AreEqual(13.4f, celah, 0.2f, "celah Suramadu ±13,4 m");
            // Antara kedua ujung ada laut: titik tengah laut, dan ada rentang laut yang tak terputus di sepanjang garis.
            var tengah = (Medan.SuramaduBangkalan + Medan.SuramaduSurabaya) * 0.5f;
            Assert.AreEqual("", Medan.DaerahDi(tengah), "tengah celah = laut");
            Assert.IsFalse(Medan.Daratan(tengah));
            int laut = 0;
            for (int i = 1; i < 20; i++)
                if (!Medan.Daratan(Vector3.Lerp(Medan.SuramaduBangkalan, Medan.SuramaduSurabaya, i / 20f))) laut++;
            Assert.GreaterOrEqual(laut, 5, "sebagian besar garis di antara ujung jembatan adalah laut");
        }

        [Test]
        public void LautDanDiLuarPetaKosong()
        {
            Assert.AreEqual("", Medan.DaerahDi(Medan.DariPeta(new Vector2(0, 0))));
            Assert.AreEqual("", Medan.DaerahDi(Medan.DariPeta(new Vector2(2000, 1103.3f))));
            Assert.AreEqual("", Medan.DaerahDi(Medan.DariPeta(new Vector2(-50, 500))), "di luar batas kiri");
            Assert.AreEqual("", Medan.DaerahDi(Medan.DariPeta(new Vector2(500, 5000))), "di luar batas bawah");
            Assert.AreEqual("", Medan.DaerahDi(new Vector3(100000f, 0f, 100000f)));
            Assert.IsFalse(Medan.Daratan(new Vector3(-1000f, 0f, 551.65f)));
            // Selat Madura: antara pantai utara Surabaya/Sidoarjo dan Bangkalan ada laut; pindai garis lurus dan harus menemukannya.
            bool ketemuLaut = false;
            var a = Medan.Pusat("bangkalan");
            var b = Medan.Pusat("surabaya");
            for (int i = 0; i <= 200 && !ketemuLaut; i++)
                ketemuLaut = !Medan.Daratan(Vector3.Lerp(a, b, i / 200f));
            Assert.IsTrue(ketemuLaut, "Selat Madura ada di antara pusat Bangkalan dan Surabaya");
        }

        [Test]
        public void DaerahDiCocokDenganPindaiPenuhTermasukEnklaf()
        {
            // Pembanding lambat: pindai semua poligon (sama dengan pencarian klik peta kampanye, tanpa lingkaran besar-klik).
            var acak = new System.Random(20261225);
            int cocok = 0, laut = 0;
            var terlihat = new HashSet<string>();
            for (int i = 0; i < 6000; i++)
            {
                var p = new Vector2((float)acak.NextDouble() * 2000f, (float)acak.NextDouble() * 1103.3f);
                string cepat = GeometriPeta.DaerahTitik(p);
                string lambat = "";
                foreach (var k in GeometriPeta.Kunci)
                    if (GeometriPeta.Kotak(k).Contains(p) && GeometriPeta.DiDalamIsian(p, GeometriPeta.Titik[k], GeometriPeta.Segitiga[k])) { lambat = k; break; }
                Assert.AreEqual(lambat, cepat, "titik " + p);
                cocok++;
                if (cepat == "") laut++; else terlihat.Add(cepat);
            }
            Assert.AreEqual(6000, cocok);
            Assert.Greater(laut, 300, "ada titik laut");
            Assert.Greater(terlihat.Count, 25, "sampel menyentuh sebagian besar daerah");
            // Enklaf secara eksplisit: titik-titik di sekitar pusat kota enklaf jatuh ke kota, titik jauh di luar jatuh ke induknya.
            foreach (var (kota, induk) in new[] { ("kota_blitar", "blitar"), ("kota_kediri", "kediri"), ("kota_madiun", "madiun"), ("kota_mojokerto", "mojokerto") })
            {
                var pusat = GeometriPeta.Pusat(kota);
                Assert.AreEqual(kota, GeometriPeta.DaerahTitik(pusat), kota);
                float jari = GeometriPeta.Jari(kota);
                Assert.AreEqual(kota, GeometriPeta.DaerahTitik(pusat + new Vector2(jari * 0.5f, 0)), kota + " dalam setengah jari-jari");
                // Kota Mojokerto dikepung tiga sisi (Kab. Mojokerto, Sidoarjo, Jombang): hanya yang jauh dari kota lain yang diuji.
                if (kota != "kota_mojokerto")
                    Assert.AreEqual(induk, GeometriPeta.DaerahTitik(pusat + new Vector2(jari * 3f + 20f, 0)), kota + ": di luar kota = induk");
            }
        }

        [Test]
        public void DaerahDiCukupCepatUntukDipanggilSering()
        {
            var w = Medan.Pusat("malang");
            Medan.DaerahDi(w);   // pemanasan: bangun grid
            var sw = System.Diagnostics.Stopwatch.StartNew();
            int dalam = 0;
            for (int i = 0; i < 200000; i++)
            {
                var p = new Vector3(-1000f + (i % 2000), 0f, -551f + (i * 7 % 1103));
                if (Medan.DaerahDi(p).Length > 0) dalam++;
            }
            sw.Stop();
            Debug.Log("[uji] 200.000 panggilan DaerahDi: " + sw.ElapsedMilliseconds + " ms (" + dalam + " di daratan)");
            Assert.Less(sw.ElapsedMilliseconds, 3000, "200 ribu panggilan DaerahDi");
        }

        // ------------------------------------------------------------------ Wilayah

        [Test]
        public void WilayahAwalHanyaLamongan()
        {
            var w = new Wilayah();
            Assert.AreEqual(1, w.Jumlah);
            Assert.IsTrue(w.Milik("lamongan"));
            Assert.IsFalse(w.Milik("tuban"));
            Assert.IsFalse(w.Milik(""));
            Assert.IsFalse(w.Milik(null));
            CollectionAssert.AreEqual(new[] { "lamongan" }, new List<string>(w.Dikuasai));
        }

        [Test]
        public void WilayahRebutSekaliMemancarkanEventDanMencatatDiSesi()
        {
            var w = new Wilayah();
            var diterima = new List<string>();
            w.DaerahDirebut += diterima.Add;
            Assert.IsTrue(w.Rebut("tuban"));
            Assert.IsFalse(w.Rebut("tuban"), "sekali saja");
            Assert.IsFalse(w.Rebut("lamongan"), "sudah milik");
            Assert.IsFalse(w.Rebut("tidak_ada"), "kunci tak dikenal");
            Assert.IsFalse(w.Rebut(null));
            Assert.AreEqual(2, w.Jumlah);
            Assert.IsTrue(w.Milik("tuban"));
            CollectionAssert.AreEqual(new[] { "tuban" }, diterima);
            CollectionAssert.AreEqual(new[] { "lamongan", "tuban" }, new List<string>(w.Dikuasai));
            CollectionAssert.Contains(Sesi.Dikuasai, "tuban");
            Assert.AreEqual(1, Sesi.Dikuasai.FindAll(k => k == "tuban").Count);
        }

        [Test]
        public void WilayahSegelBosSampaiSyaratTerpenuhi()
        {
            var w = new Wilayah();
            var syarat = Data.Daerah["mojokerto"].Syarat;
            Assert.AreEqual(36, syarat.Count, "bos terkunci sampai 36 daerah (bukan 37; Kota Mojokerto sesudah bos)");
            CollectionAssert.DoesNotContain(syarat, "kota_mojokerto");
            Assert.IsTrue(w.Terkunci("mojokerto"));
            Assert.IsFalse(w.Terkunci("tuban"), "daerah biasa tidak pernah terkunci");
            Assert.IsFalse(w.Terkunci("tidak_ada"));
            w.KemajuanSegel(out int terpenuhi, out int total);
            Assert.AreEqual(1, terpenuhi, "Lamongan sendiri termasuk 36 syarat");
            Assert.AreEqual(36, total);
            CollectionAssert.Contains(syarat, "lamongan");
            for (int i = 0; i < syarat.Count - 1; i++) w.Rebut(syarat[i]);
            Assert.IsTrue(w.Terkunci("mojokerto"), "35 dari 36 belum cukup");
            w.Rebut(syarat[syarat.Count - 1]);
            Assert.IsFalse(w.Terkunci("mojokerto"), "36 dari 36 membuka segel");
            w.KemajuanSegel(out terpenuhi, out total);
            Assert.AreEqual(36, terpenuhi);
            Assert.AreEqual(36, w.Jumlah);
        }

        [Test]
        public void WilayahDapatDirebutSampaiTigaPuluhDelapanDenganDeterministik()
        {
            var w = new Wilayah();
            foreach (var k in GeometriPeta.Kunci) w.Rebut(k);
            Assert.AreEqual(Wilayah.Total, w.Jumlah);
            Assert.AreEqual(38, w.Dikuasai.Count);
            var lain = new Wilayah();
            foreach (var k in GeometriPeta.Kunci) lain.Rebut(k);
            CollectionAssert.AreEqual(new List<string>(w.Dikuasai), new List<string>(lain.Dikuasai), "urutan sama untuk masukan sama");
        }

        // ------------------------------------------------------------------ Sesi

        [Test]
        public void SesiModeBawaanArenaDanDikembalikanOlehSetel()
        {
            Assert.AreEqual(ModeMedan.Arena, Sesi.Mode, "bawaan");
            Sesi.Mode = ModeMedan.Jatim;
            Sesi.Setel();
            Assert.AreEqual(ModeMedan.Arena, Sesi.Mode, "Setel() mengembalikan ke Arena");
        }
    }
}
