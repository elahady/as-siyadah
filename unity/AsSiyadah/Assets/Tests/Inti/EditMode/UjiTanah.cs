using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using NUnit.Framework;
using UnityEngine;

namespace AsSiyadah.Tests
{
    /// <summary>Bentuk tanah medan Jatim (paket A): mesh daratan per daerah, laut, dan Jembatan Suramadu. Murni, tanpa adegan.</summary>
    public sealed class UjiTanah
    {
        [Test]
        public void MeshDaratanAdaUntukSemua38DaerahMenghadapAtasDanDiDalamDaerahnya()
        {
            Assert.AreEqual(38, GeometriPeta.Kunci.Count);
            long segitiga = 0;
            foreach (var k in GeometriPeta.Kunci)
            {
                var m = PembangunTanah.MeshDaerah(k);
                Assert.IsNotNull(m, k);
                var v = m.vertices;
                var t = m.triangles;
                Assert.Greater(t.Length, 0, k);
                Assert.AreEqual(v.Length, m.colors.Length, "warna per titik: " + k);
                for (int i = 0; i < t.Length; i += 3)
                {
                    var a = v[t[i]]; var b = v[t[i + 1]]; var c = v[t[i + 2]];
                    var normal = Vector3.Cross(b - a, c - a);
                    Assert.Greater(normal.y, -1e-4f, "segitiga " + k + " #" + i / 3 + " menghadap bawah");
                    Assert.AreEqual(0f, a.y, 1e-6f);
                }
                segitiga += t.Length / 3;
                // Pusat daerah (titik terdalam) ada di dalam mesh daerahnya sendiri.
                var pusat = Medan.Pusat(k);
                Assert.AreEqual(k, Medan.DaerahDi(pusat), "DaerahDi(Pusat) " + k);
                Assert.IsTrue(DiAtasMesh(m, pusat), "pusat " + k + " tertutup mesh daerahnya");
            }
            Assert.Greater(segitiga, 3000, "ukuran mesh daratan wajar");
        }

        private static bool DiAtasMesh(Mesh m, Vector3 p)
        {
            var v = m.vertices;
            var t = m.triangles;
            var q = new Vector2(p.x, p.z);
            for (int i = 0; i < t.Length; i += 3)
            {
                var a = new Vector2(v[t[i]].x, v[t[i]].z); var b = new Vector2(v[t[i + 1]].x, v[t[i + 1]].z); var c = new Vector2(v[t[i + 2]].x, v[t[i + 2]].z);
                float d1 = Silang(a, b, q), d2 = Silang(b, c, q), d3 = Silang(c, a, q);
                bool neg = d1 < -1e-3f || d2 < -1e-3f || d3 < -1e-3f, pos = d1 > 1e-3f || d2 > 1e-3f || d3 > 1e-3f;
                if (!(neg && pos)) return true;
            }
            return false;
        }

        private static float Silang(Vector2 a, Vector2 b, Vector2 p) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);

        [Test]
        public void MeshDibagiAntarPanggilanDanTitikDuniaDalamBatasMedan()
        {
            Assert.AreSame(PembangunTanah.MeshDaerah("lamongan"), PembangunTanah.MeshDaerah("lamongan"));
            var batas = Geo.Tumbuh(Medan.Batas, 0.01f);
            foreach (var k in GeometriPeta.Kunci)
                foreach (var v in PembangunTanah.MeshDaerah(k).vertices)
                    Assert.IsTrue(batas.Contains(new Vector2(v.x, v.z)), k);
        }

        [Test]
        public void LautDiBawahDaratanDanMeliputiSeluruhPeta()
        {
            var laut = PembangunTanah.MeshLaut();
            Assert.Less(laut.bounds.max.y, 0f);
            Assert.AreEqual(PembangunTanah.YLaut, laut.bounds.center.y, 1e-4f);
            var b = Medan.Batas;
            Assert.IsTrue(laut.bounds.Contains(new Vector3(b.xMin, PembangunTanah.YLaut, b.yMin)));
            Assert.IsTrue(laut.bounds.Contains(new Vector3(b.xMax, PembangunTanah.YLaut, b.yMax)));
        }

        [Test]
        public void JembatanSuramaduMenyambungKeduaPantaiDanMenjorokKeDaratan()
        {
            PembangunTanah.GeometriJembatan(out var pusat, out var putar, out float panjang);
            var a = Medan.SuramaduBangkalan;
            var b = Medan.SuramaduSurabaya;
            float celah = Geo.JarakDatar(a, b);
            Assert.AreEqual(13.4f, celah, 0.3f, "celah selat");
            Assert.AreEqual(celah + 2f * PembangunTanah.TumpangJembatan, panjang, 1e-3f);
            Assert.Less(Geo.JarakDatar(pusat, (a + b) * 0.5f), 1e-3f);
            var arah = putar * Vector3.forward;
            // Ujung dek menjorok TumpangJembatan ke dalam tiap daratan: ujung barat laut di Bangkalan, ujung tenggara di Surabaya.
            var ujungBangkalan = pusat - arah * (panjang * 0.5f) + arah * (PembangunTanah.TumpangJembatan + 1f);
            var ujungSurabaya = pusat + arah * (panjang * 0.5f) - arah * (PembangunTanah.TumpangJembatan + 1f);
            Assert.AreEqual("bangkalan", Medan.DaerahDi(a - arah * 1f), "pantai Bangkalan");
            Assert.Less(Geo.JarakDatar(ujungBangkalan, a), 1.1f);
            Assert.Less(Geo.JarakDatar(ujungSurabaya, b), 1.1f);
            Assert.AreEqual("bangkalan", Medan.DaerahDi(a), "ujung A di Bangkalan");
            Assert.AreEqual("surabaya", Medan.DaerahDi(b), "ujung B di Surabaya");
            // Dek menutupi celah laut: titik tengah selat bukan daratan, tetapi ada di dalam kotak jembatan.
            Assert.IsFalse(Medan.Daratan((a + b) * 0.5f), "tengah selat laut");
            var mesh = PembangunTanah.MeshJembatan();
            Assert.IsTrue(mesh.bounds.Contains(new Vector3(pusat.x, 0f - 0.3f, pusat.z)), "kotak pembatas memuat tengah dek");
            var normalAtas = false;
            var n = mesh.normals;
            foreach (var nn in n) if (nn.y > 0.99f) normalAtas = true;
            Assert.IsTrue(normalAtas, "dek punya sisi atas");
        }

        [Test]
        public void SemuaSegitigaJembatanBerhadapanDenganNormalnya()
        {
            var m = PembangunTanah.MeshJembatan();
            var v = m.vertices; var n = m.normals; var t = m.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                var normal = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).normalized;
                Assert.Greater(Vector3.Dot(normal, n[t[i]]), 0.99f, "segitiga jembatan #" + i / 3 + " terbalik");
            }
        }
    }
}
