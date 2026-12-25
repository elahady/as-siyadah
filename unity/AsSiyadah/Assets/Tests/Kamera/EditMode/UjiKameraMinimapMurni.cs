using AsSiyadah.Inti;
using AsSiyadah.Tampilan;
using NUnit.Framework;
using UnityEngine;

namespace AsSiyadah.Tests
{
    /// <summary>Logika murni paket kamera/minimap Jatim: pemetaan klik minimap dan dunia, geometri minimap, dan rumus kamera (tanpa adegan).</summary>
    public sealed class UjiKameraMinimapMurni
    {
        // ------------------------------------------------------------------ pemetaan minimap <-> dunia

        [Test]
        public void RuangPetaMenjagaRasioDanDiTengah()
        {
            var lebar = MinimapJatim.RuangPeta(new Rect(0, 0, 600, 165.5f));
            Assert.AreEqual(165.5f, lebar.height, 1e-3f, "area terlalu lebar: tinggi penuh");
            Assert.AreEqual(Medan.Lebar / Medan.Tinggi, lebar.width / lebar.height, 1e-3f);
            Assert.AreEqual(300f, lebar.center.x, 1e-2f, "di tengah");

            var tinggi = MinimapJatim.RuangPeta(new Rect(-50, -20, 100, 300));
            Assert.AreEqual(100f, tinggi.width, 1e-3f, "area terlalu tinggi: lebar penuh");
            Assert.AreEqual(Medan.Lebar / Medan.Tinggi, tinggi.width / tinggi.height, 1e-3f);
            Assert.AreEqual(130f, tinggi.center.y, 1e-2f);

            var pas = MinimapJatim.RuangPeta(new Rect(0, 0, MinimapJatim.Lebar, MinimapJatim.Tinggi));
            Assert.AreEqual(MinimapJatim.Lebar, pas.width, 1e-2f);
            Assert.AreEqual(MinimapJatim.Tinggi, pas.height, 1e-2f);
        }

        [Test]
        public void UtaraDiAtasTimurDiKanan()
        {
            var barat = MinimapJatim.DuniaKeNormal(new Vector3(-500, 0, 0));
            var timur = MinimapJatim.DuniaKeNormal(new Vector3(500, 0, 0));
            Assert.Less(barat.x, timur.x, "timur di kanan");
            var utara = MinimapJatim.DuniaKeNormal(new Vector3(0, 0, 400));
            var selatan = MinimapJatim.DuniaKeNormal(new Vector3(0, 0, -400));
            Assert.Less(utara.y, selatan.y, "utara di atas (y normal ke bawah)");
            // Pojok peta: barat laut = (0,0), tenggara = (1,1).
            var bl = MinimapJatim.DuniaKeNormal(new Vector3(-1000, 0, 551.65f));
            var ts = MinimapJatim.DuniaKeNormal(new Vector3(1000, 0, -551.65f));
            Assert.AreEqual(0f, bl.x, 1e-4f); Assert.AreEqual(0f, bl.y, 1e-4f);
            Assert.AreEqual(1f, ts.x, 1e-4f); Assert.AreEqual(1f, ts.y, 1e-4f);
        }

        [Test]
        public void DuniaKeNormalDanKembaliBolakBalikUntukSemuaPusatDaerah()
        {
            foreach (var kunci in AsSiyadah.Kampanye.GeometriPeta.Kunci)
            {
                var w = Medan.Pusat(kunci);
                var n = MinimapJatim.DuniaKeNormal(w);
                Assert.That(n.x, Is.InRange(0f, 1f), kunci);
                Assert.That(n.y, Is.InRange(0f, 1f), kunci);
                var balik = MinimapJatim.NormalKeDunia(n);
                Assert.AreEqual(w.x, balik.x, 1e-2f, kunci);
                Assert.AreEqual(w.z, balik.z, 1e-2f, kunci);
                Assert.AreEqual(0f, balik.y);
            }
        }

        [Test]
        public void NormalKeDuniaDijepitKeDalamPeta()
        {
            var jauh = MinimapJatim.NormalKeDunia(new Vector2(-3f, 9f));
            Assert.AreEqual(-1000f, jauh.x, 1e-3f);
            Assert.AreEqual(-551.65f, jauh.z, 1e-3f);
            var lain = MinimapJatim.NormalKeDunia(new Vector2(4f, -2f));
            Assert.AreEqual(1000f, lain.x, 1e-3f);
            Assert.AreEqual(551.65f, lain.z, 1e-3f);
        }

        [Test]
        public void KlikMinimapKeDuniaSesuaiDaerah()
        {
            // Klik tepat di titik minimap suatu daerah harus menuju titik dunia yang sama dengan pusat daerah itu, di berbagai bentuk area dan pivot.
            var area = new Rect(0, 0, MinimapJatim.Lebar, MinimapJatim.Tinggi);
            var areaGeser = new Rect(-12 - MinimapJatim.Lebar, -3, MinimapJatim.Lebar, MinimapJatim.Tinggi);   // pivot bukan kiri-bawah
            var areaKotakSurat = new Rect(0, 0, 400, 400);
            foreach (var a in new[] { area, areaGeser, areaKotakSurat })
                foreach (string kunci in new[] { "lamongan", "banyuwangi", "sumenep", "kota_mojokerto", "mojokerto" })
                {
                    var w = Medan.Pusat(kunci);
                    var lokal = MinimapJatim.NormalKeLokal(MinimapJatim.DuniaKeNormal(w), a);
                    Assert.IsTrue(a.Contains(lokal), kunci + " di dalam area");
                    var dunia = MinimapJatim.NormalKeDunia(MinimapJatim.LokalKeNormal(lokal, a));
                    Assert.AreEqual(w.x, dunia.x, 0.05f, kunci);
                    Assert.AreEqual(w.z, dunia.z, 0.05f, kunci);
                    Assert.AreEqual(kunci, Medan.DaerahDi(dunia), "daerah di titik hasil klik = " + kunci);
                }
        }

        [Test]
        public void KlikDiKotakSuratJatuhKeTepiPeta()
        {
            var a = new Rect(0, 0, 400, 400);
            var r = MinimapJatim.RuangPeta(a);
            var n = MinimapJatim.LokalKeNormal(new Vector2(200, 5), a);   // di bawah peta (kotak surat bawah)
            Assert.AreEqual(1f, n.y, 1e-4f);
            Assert.That(n.x, Is.InRange(0f, 1f));
            var n2 = MinimapJatim.LokalKeNormal(new Vector2(-30, 200), a);
            Assert.AreEqual(0f, n2.x, 1e-4f);
            Assert.Greater(r.height, 0f);
        }

        // ------------------------------------------------------------------ geometri minimap

        [Test]
        public void GeometriMinimapMuatDiMeshUguiDanSahih()
        {
            GeometriMinimapJatim.Siapkan();
            int n = GeometriMinimapJatim.Kunci.Length;
            Assert.AreEqual(38, n);
            Assert.AreEqual(n + 1, GeometriMinimapJatim.AwalTitik.Length);
            int titik = GeometriMinimapJatim.Titik.Length;
            int ruas = GeometriMinimapJatim.Ruas.Length / 2;
            Assert.Greater(titik, 1000);
            Assert.Greater(ruas, 500);
            // Satu mesh uGUI: batas 65.535 titik. Daerah (titik) + garis (4 per ruas) + dinamis (bangunan 8, unit 4, bingkai 32, tepi 20, latar 4).
            int perkiraan = titik + ruas * 4 + 200 * 8 + 600 * 4 + 64;
            TestContext.Out.WriteLine($"titik isian {titik}, segitiga {GeometriMinimapJatim.Segitiga.Length / 3}, ruas garis {ruas}, perkiraan titik mesh {perkiraan}");
            Assert.Less(perkiraan, 60000, "muat dalam satu mesh uGUI");
            foreach (var p in GeometriMinimapJatim.Titik)
            {
                Assert.That(p.x, Is.InRange(-0.001f, 1.001f));
                Assert.That(p.y, Is.InRange(-0.001f, 1.001f));
            }
            foreach (int i in GeometriMinimapJatim.Segitiga) Assert.That(i, Is.InRange(0, titik - 1));
            for (int d = 0; d < n; d++)
            {
                Assert.Greater(GeometriMinimapJatim.AwalTitik[d + 1], GeometriMinimapJatim.AwalTitik[d], GeometriMinimapJatim.Kunci[d]);
                Assert.That(GeometriMinimapJatim.Tingkat[d], Is.InRange(1, 7));
                // Segitiga daerah d hanya memakai titik daerah d.
                for (int t = GeometriMinimapJatim.AwalSegitiga[d]; t < GeometriMinimapJatim.AwalSegitiga[d + 1]; t++)
                    Assert.That(GeometriMinimapJatim.Segitiga[t], Is.InRange(GeometriMinimapJatim.AwalTitik[d], GeometriMinimapJatim.AwalTitik[d + 1] - 1));
            }
            Assert.AreEqual(n, GeometriMinimapJatim.Indeks(GeometriMinimapJatim.Kunci[n - 1]) + 1);
            Assert.AreEqual(-1, GeometriMinimapJatim.Indeks("tidak_ada"));
            Assert.AreEqual(7, GeometriMinimapJatim.Tingkat[GeometriMinimapJatim.Indeks("mojokerto")]);
        }

        // ------------------------------------------------------------------ rumus kamera

        [Test]
        public void SudutNaikMenurutJarak()
        {
            Assert.AreEqual(KameraRts.Sudut, KameraRts.SudutUntukJarak(12f), 1e-4f);
            Assert.AreEqual(KameraRts.Sudut, KameraRts.SudutUntukJarak(60f), 1e-4f);
            Assert.AreEqual(KameraRts.SudutJauh, KameraRts.SudutUntukJarak(1000f), 1e-4f);
            Assert.AreEqual(KameraRts.SudutJauh, KameraRts.SudutUntukJarak(1500f), 1e-4f);
            float sebelum = 0f;
            for (float j = 12f; j <= 1500f; j *= 1.05f)
            {
                float s = KameraRts.SudutUntukJarak(j);
                Assert.GreaterOrEqual(s, sebelum - 1e-4f, "tak menurun pada jarak " + j);
                sebelum = s;
            }
        }

        [Test]
        public void NearDanFarMemuatTanahTanpaMenyiaPresisi()
        {
            for (float j = KameraRts.JarakMin; j <= KameraRts.JarakMaksJatim; j *= 1.07f)
            {
                float sudut = KameraRts.SudutUntukJarak(j) * Mathf.Deg2Rad;
                float tinggi = j * Mathf.Sin(sudut);
                // Sinar teratas layar (FOV vertikal 50): turun (sudut - 25) dari mendatar; tanah terjauh = tinggi / sin(itu).
                float atas = Mathf.Max(sudut - 25f * Mathf.Deg2Rad, 5f * Mathf.Deg2Rad);
                float terjauh = tinggi / Mathf.Sin(atas);
                float far = KameraRts.FarUntukJarak(j), near = KameraRts.NearUntukJarak(j);
                Assert.Greater(far, terjauh * 1.05f, "far melewati tanah terjauh pada jarak " + j);
                // Tanah terdekat (sinar bawah layar) harus lebih jauh dari near.
                float bawah = Mathf.Min(sudut + 25f * Mathf.Deg2Rad, 90f * Mathf.Deg2Rad);
                Assert.Greater(tinggi / Mathf.Sin(bawah), near * 1.5f, "near di depan tanah terdekat pada jarak " + j);
                Assert.Less(far / near, 2100f, "rasio far/near terjaga pada jarak " + j);
            }
            Assert.AreEqual(0.3f, KameraRts.NearUntukJarak(40f), 1e-4f);
            Assert.AreEqual(3f, KameraRts.NearUntukJarak(1500f), 1e-4f);
        }

        [Test]
        public void BatasEfektifArenaTidakBerubahJatimMenyempitSaatJauh()
        {
            var batas = new Rect(-50, -50, 100, 100);
            Assert.AreEqual(batas, KameraRts.BatasEfektif(batas, 60f, false), "arena apa adanya");
            Assert.AreEqual(batas, KameraRts.BatasEfektif(batas, 1500f, false));

            var peta = Medan.Batas;
            peta = new Rect(peta.x - 60f, peta.y - 60f, peta.width + 120f, peta.height + 120f);
            Assert.AreEqual(peta, KameraRts.BatasEfektif(peta, 40f, true), "dekat: seluruh batas");
            Assert.AreEqual(peta, KameraRts.BatasEfektif(peta, 300f, true));
            var jauh = KameraRts.BatasEfektif(peta, 1500f, true);
            Assert.AreEqual(peta.width * 0.35f, jauh.width, 1e-2f);
            Assert.AreEqual(peta.height * 0.35f, jauh.height, 1e-2f);
            Assert.AreEqual(peta.center.x, jauh.center.x, 1e-2f);
            Assert.AreEqual(peta.center.y, jauh.center.y, 1e-2f);
            var tengah = KameraRts.BatasEfektif(peta, 900f, true);
            Assert.Less(tengah.width, peta.width);
            Assert.Greater(tengah.width, jauh.width);
        }

        [Test]
        public void JarakPetaPenuhMemuatSeluruhPetaDiLayarLebar()
        {
            foreach (float rasio in new[] { 16f / 9f, 21f / 9f, 3440f / 1440f })
            {
                float j = KameraRts.JarakPetaPenuh(rasio);
                Assert.LessOrEqual(j, KameraRts.JarakMaksJatim);
                float tan = Mathf.Tan(25f * Mathf.Deg2Rad);
                Assert.GreaterOrEqual(2f * j * tan * rasio, Medan.Lebar, "lebar peta muat pada rasio " + rasio);
                Assert.GreaterOrEqual(2f * j * tan, Medan.Tinggi, "tinggi peta muat pada rasio " + rasio);
            }
        }
    }
}
