using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using AsSiyadah.Tampilan;
using NUnit.Framework;
using UnityEngine;

namespace AsSiyadah.Tests.MedanTampilanUji
{
    /// <summary>Uji EditMode logika murni tampilan medan Jatim (paket G): jarak pantai, pita garis batas, LOD, ukuran penanda.</summary>
    public sealed class UjiTampilanMedanMurni
    {
        // ------------------------------------------------------------------ jarak pantai

        [Test]
        public void JarakPantaiSintetisBertandaDanEksak()
        {
            // 8 x 3 sel 2 m: kolom 0-3 darat, 4-7 laut.
            int w = 8, h = 3;
            var darat = new bool[w * h];
            for (int z = 0; z < h; z++) for (int x = 0; x < 4; x++) darat[z * w + x] = true;
            var d = JarakPantai.Hitung(w, h, darat, new Vector2(2f, 2f));
            Assert.AreEqual(1f, d[1 * w + 4], 1e-3f, "sel laut di pantai = setengah sel");
            Assert.AreEqual(-1f, d[1 * w + 3], 1e-3f, "sel darat di pantai = -setengah sel");
            Assert.AreEqual(1f + 2f * 3, d[1 * w + 7], 1e-3f, "tiga sel ke dalam laut");
            Assert.AreEqual(-(1f + 2f * 3), d[1 * w + 0], 1e-3f, "tiga sel ke dalam darat");
        }

        [Test]
        public void JarakPantaiMenghitungDiagonalEuclid()
        {
            // Satu sel darat di (0,0) pada kisi 5 x 5 sel 1 m: sel laut (3,4) berjarak 5 sel dari pusat -> 5 - 0,5.
            int w = 5, h = 5;
            var darat = new bool[w * h];
            darat[0] = true;
            var d = JarakPantai.Hitung(w, h, darat, Vector2.one);
            Assert.AreEqual(4.5f, d[4 * w + 3], 1e-3f);
            Assert.AreEqual(1.5f, d[2 * w + 0], 1e-3f, "dua sel lurus: 2 - 0,5");
        }

        [Test]
        public void JarakPantaiPetaNyataSesuaiMaskDaratan()
        {
            Assert.Less(JarakPantai.Di(Medan.Pusat("lamongan")), -5f, "pusat Lamongan jauh di dalam darat");
            Assert.Greater(JarakPantai.Di(new Vector3(0f, 0f, 540f)), 50f, "laut utara jauh dari pantai");
            var acak = new System.Random(5);
            int salah = 0, total = 0;
            for (int i = 0; i < 600; i++)
            {
                var p = new Vector3((float)(acak.NextDouble() * 2000 - 1000), 0f, (float)(acak.NextDouble() * 1103 - 551));
                float d = JarakPantai.Di(p);
                if (Mathf.Abs(d) < 6f) continue;   // dekat pantai: toleransi satu sel
                total++;
                if ((d < 0f) != Medan.Daratan(p)) salah++;
            }
            Assert.Greater(total, 300);
            Assert.AreEqual(0, salah, "tanda jarak = daratan di luar 6 m dari pantai");
        }

        [Test]
        public void TitikPantaiAsliBerjarakHampirNol()
        {
            int diperiksa = 0;
            foreach (var r in GeometriPeta.Ruas)
            {
                if (!r.Pantai || diperiksa >= 40) continue;
                var tengah = Medan.DariPeta((r.A + r.B) * 0.5f);
                Assert.Less(Mathf.Abs(JarakPantai.Di(tengah)), 6f);
                diperiksa++;
            }
            Assert.Greater(diperiksa, 10);
        }

        // ------------------------------------------------------------------ pita garis batas

        [Test]
        public void PitaMenjorokKeDalamSemuaDaerah()
        {
            foreach (var k in GeometriPeta.Kunci)
            {
                var m = PembangunGaris.Bangun(k);
                Assert.Greater(m.vertexCount, 0, k);
                Assert.AreEqual(0, m.vertexCount % 2, k + ": dua simpul per titik");
                var v = m.vertices;
                var n = m.normals;
                int dalam = 0, luar = 0, sampel = 0;
                int langkah = Mathf.Max(1, v.Length / 2 / 40);
                for (int i = 0; i < v.Length; i += 2 * langkah)
                {
                    var arah = new Vector3(n[i].x, 0f, n[i].z).normalized;
                    var a = v[i] + arah * 0.4f;
                    var b = v[i] - arah * 0.4f;
                    sampel++;
                    if (Medan.DaerahDi(a) == k) dalam++;
                    if (Medan.DaerahDi(b) == k) luar++;
                }
                Assert.GreaterOrEqual(dalam, sampel * 0.85f, k + ": normal harus menunjuk ke dalam daerah (" + dalam + "/" + sampel + ")");
                Assert.LessOrEqual(luar, sampel * 0.25f, k + ": sisi sebaliknya harus di luar (" + luar + "/" + sampel + ")");
            }
        }

        [Test]
        public void PitaEnklafMenjorokKeKabupatenInduk()
        {
            // Kota Blitar adalah lubang di Kab. Blitar: cincin lubang harus menjorok ke luar lubang (ke dalam kabupaten).
            var rings = GeometriPeta.Cincin["blitar"];
            Assert.Greater(rings.Length, 1, "Kab. Blitar punya lubang enklaf");
            var m = PembangunGaris.Bangun("blitar");
            Assert.Greater(m.vertexCount, 0);
            // Titik di pusat Kota Blitar bukan Kab. Blitar; pita tidak boleh menutupi pusat kota pada lebar dekat.
            Assert.AreNotEqual("blitar", Medan.DaerahDi(Medan.Pusat("kota_blitar")));
        }

        [Test]
        public void PitaDaerahTakDikenalKosong()
        {
            var m = PembangunGaris.Bangun("tidak_ada");
            Assert.AreEqual(0, m.vertexCount);
        }

        [Test]
        public void PitaDeterministikDanBersama()
        {
            var a = PembangunGaris.MeshGaris("tuban");
            var b = PembangunGaris.MeshGaris("tuban");
            Assert.AreSame(a, b);
            var c = PembangunGaris.Bangun("tuban");
            Assert.AreEqual(a.vertexCount, c.vertexCount);
            Assert.AreEqual(a.vertices[10], c.vertices[10]);
        }

        // ------------------------------------------------------------------ LOD dan penanda

        [Test]
        public void RincianJauhPunyaHisteresis()
        {
            float u = TingkatRincian.JarakUnit;
            Assert.IsFalse(TingkatRincian.Jauh(u - 1f, true, false));
            Assert.IsTrue(TingkatRincian.Jauh(u + 1f, true, false));
            // sudah jauh: tetap jauh sampai di bawah ambang x (1 - histeresis)
            Assert.IsTrue(TingkatRincian.Jauh(u - 1f, true, true));
            Assert.IsFalse(TingkatRincian.Jauh(u * (1f - TingkatRincian.Histeresis) - 1f, true, true));
            Assert.Greater(TingkatRincian.JarakBangunan, TingkatRincian.JarakUnit, "bangunan bertahan lebih jauh daripada unit");
        }

        [Test]
        public void RincianKuadratSamaDenganAkar()
        {
            foreach (bool unit in new[] { true, false })
                foreach (bool jauh in new[] { true, false })
                    for (float d = 10f; d < 1500f; d += 13f)
                        Assert.AreEqual(TingkatRincian.Jauh(d, unit, jauh), TingkatRincian.JauhKuadrat(d * d, unit, jauh), "d=" + d);
        }

        [Test]
        public void UkuranPenandaNolDiDekatDanMembesarMengikutiJarak()
        {
            Assert.AreEqual(0f, PenandaDaerah.Ukuran(100f));
            Assert.AreEqual(0f, PenandaDaerah.Ukuran(PenandaDaerah.MulaiTampak));
            float a = PenandaDaerah.Ukuran(500f), b = PenandaDaerah.Ukuran(1500f);
            Assert.Greater(a, 0f);
            Assert.Greater(b, a);
            Assert.AreEqual(1500f * PenandaDaerah.SkalaLayar, b, 1e-3f, "penuh: ukuran sebanding jarak (piksel layar tetap)");
        }

        [Test]
        public void MeshTitikJauhBerdiriDiTanah()
        {
            var m = PenandaUnitJauh.BuatMesh();
            Assert.AreEqual(0f, m.bounds.min.y, 1e-3f);
            Assert.AreEqual(8, m.triangles.Length / 3);
            Object.DestroyImmediate(m);
        }
    }
}
