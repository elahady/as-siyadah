using System.Collections.Generic;
using System.Text;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using AsSiyadah.Penghuni;
using NUnit.Framework;
using UnityEngine;

namespace AsSiyadah.Tests
{
    /// <summary>Tata letak penghuni (paket C): properti untuk 38 daerah x tingkat 1-7. Murni, tanpa adegan.</summary>
    public sealed class UjiTataLetak
    {
        private const float Eps = 0.01f;

        private static IEnumerable<string> Semua() => GeometriPeta.Kunci;

        private static IEnumerable<Vector3> TitikAlas(Rect r)
        {
            // sudut, titik tengah sisi, pusat (juga keliling tiap 1 m)
            int nx = Mathf.Max(1, Mathf.CeilToInt(r.width)), nz = Mathf.Max(1, Mathf.CeilToInt(r.height));
            for (int i = 0; i <= nx; i++)
            {
                float x = r.xMin + r.width * i / nx;
                yield return new Vector3(x, 0f, r.yMin);
                yield return new Vector3(x, 0f, r.yMax);
            }
            for (int k = 1; k < nz; k++)
            {
                float z = r.yMin + r.height * k / nz;
                yield return new Vector3(r.xMin, 0f, z);
                yield return new Vector3(r.xMax, 0f, z);
            }
            yield return new Vector3(r.center.x, 0f, r.center.y);
        }

        [Test]
        public void SemuaPenempatanDiDalamPoligonDenganMarginTigaMeter()
        {
            int diperiksa = 0;
            foreach (var k in Semua())
                for (int t = 1; t <= 7; t++)
                {
                    var h = TataLetak.Susun(k, t);
                    foreach (var p in h.Bangunan)
                        foreach (var titik in TitikAlas(p.Alas))
                        {
                            Assert.AreEqual(k, Medan.DaerahDi(titik), $"{k} T{t} {p.Jenis} {p.Titik}: titik alas di luar daerah");
                            Assert.GreaterOrEqual(Medan.JarakKeTepi(k, titik), TataLetak.Margin - Eps, $"{k} T{t} {p.Jenis} {p.Titik}: margin");
                            diperiksa++;
                        }
                    foreach (var p in h.Pasukan)
                    {
                        Assert.AreEqual(k, Medan.DaerahDi(p.Titik), $"{k} T{t} {p.Jenis}: pos di luar daerah");
                        Assert.GreaterOrEqual(Medan.JarakKeTepi(k, p.Titik), TataLetak.Margin - Eps, $"{k} T{t} {p.Jenis} {p.Titik}: margin pos");
                        diperiksa++;
                    }
                }
            Assert.Greater(diperiksa, 10000, "benar-benar memeriksa banyak titik");
        }

        [Test]
        public void TanpaTumpangTindih()
        {
            foreach (var k in Semua())
                for (int t = 1; t <= 7; t++)
                {
                    var h = TataLetak.Susun(k, t);
                    var b = h.Bangunan;
                    for (int i = 0; i < b.Count; i++)
                    {
                        var a = b[i].Alas;
                        for (int j = i + 1; j < b.Count; j++)
                        {
                            Assert.IsFalse(a.Overlaps(b[j].Alas), $"{k} T{t}: {b[i].Jenis} {b[i].Titik} bertumpuk {b[j].Jenis} {b[j].Titik}");
                            if (b[i].Jenis != "tembok" || b[j].Jenis != "tembok")
                                Assert.IsFalse(Geo.Tumbuh(a, 0.5f - Eps).Overlaps(Geo.Tumbuh(b[j].Alas, 0.5f - Eps)),
                                    $"{k} T{t}: celah {b[i].Jenis}/{b[j].Jenis} < 1 m");
                        }
                    }
                    var s = h.Pasukan;
                    for (int i = 0; i < s.Count; i++)
                    {
                        var pi = new Vector2(s[i].Titik.x, s[i].Titik.z);
                        foreach (var bg in b)
                            Assert.IsFalse(bg.Alas.Contains(pi), $"{k} T{t}: {s[i].Jenis} berdiri di dalam {bg.Jenis}");
                        for (int j = i + 1; j < s.Count; j++)
                            Assert.GreaterOrEqual(Vector3.Distance(s[i].Titik, s[j].Titik), TataLetak.PisahPasukan - Eps, $"{k} T{t}: pasukan berdempet");
                    }
                }
        }

        [Test]
        public void JumlahMonotonNaikMenurutTingkatDanTingkatRendahHimpunanBagian()
        {
            var ringkas = new StringBuilder();
            foreach (var k in Semua())
            {
                int sebelum = -1, bangunanSebelum = -1, pasukanSebelum = -1;
                HasilTataLetak lama = null;
                for (int t = 1; t <= 7; t++)
                {
                    var h = TataLetak.Susun(k, t);
                    Assert.GreaterOrEqual(h.JumlahEntitas, sebelum, $"{k}: total turun di T{t}");
                    Assert.GreaterOrEqual(h.Bangunan.Count, bangunanSebelum, $"{k}: bangunan turun di T{t}");
                    Assert.GreaterOrEqual(h.Pasukan.Count, pasukanSebelum, $"{k}: pasukan turun di T{t}");
                    if (lama != null)
                    {
                        foreach (var j in ResepTingkat.JenisBangunan) Assert.GreaterOrEqual(h.Hitung(j), lama.Hitung(j), $"{k}: {j} turun di T{t}");
                        foreach (var j in ResepTingkat.JenisPasukan) Assert.GreaterOrEqual(h.Hitung(j), lama.Hitung(j), $"{k}: {j} turun di T{t}");
                        foreach (var p in lama.Bangunan) Assert.IsTrue(h.Bangunan.Contains(p), $"{k} T{t}: bangunan T{t - 1} hilang");
                        foreach (var p in lama.Pasukan) Assert.IsTrue(h.Pasukan.Contains(p), $"{k} T{t}: pasukan T{t - 1} hilang");
                    }
                    sebelum = h.JumlahEntitas; bangunanSebelum = h.Bangunan.Count; pasukanSebelum = h.Pasukan.Count;
                    lama = h;
                }
                // daerah besar (markas penuh): naik tegas di tiap tingkat 1..6
                if (ResepTingkat.JariPakai(k) >= 30f)
                    for (int t = 2; t <= 6; t++)
                        Assert.Greater(TataLetak.Susun(k, t).JumlahEntitas, TataLetak.Susun(k, t - 1).JumlahEntitas, $"{k}: T{t} tidak lebih besar dari T{t - 1}");
            }
        }

        [Test]
        public void TingkatNolKosongDanBalaiSelaluSatuDiPusat()
        {
            foreach (var k in Semua())
            {
                Assert.AreEqual(0, TataLetak.Susun(k, 0).JumlahEntitas, k);
                for (int t = 1; t <= 7; t++)
                {
                    var h = TataLetak.Susun(k, t);
                    Assert.AreEqual(1, h.Hitung("balai_kota"), $"{k} T{t}");
                    var balai = h.Bangunan.Find(p => p.Jenis == "balai_kota");
                    Assert.LessOrEqual(Vector3.Distance(balai.Titik, Medan.Pusat(k)), 12f, $"{k}: balai jauh dari pusat");
                }
            }
        }

        [Test]
        public void Deterministik()
        {
            foreach (var k in new[] { "banyuwangi", "kota_mojokerto", "mojokerto", "sumenep", "kota_blitar", "madiun" })
                for (int t = 1; t <= 7; t += 2)
                {
                    var a = TataLetak.Susun(k, t, pakaiCache: false);
                    var b = TataLetak.Susun(k, t, pakaiCache: false);
                    Assert.AreEqual(a.Bangunan.Count, b.Bangunan.Count);
                    Assert.AreEqual(a.Pasukan.Count, b.Pasukan.Count);
                    for (int i = 0; i < a.Bangunan.Count; i++) { Assert.AreEqual(a.Bangunan[i].Jenis, b.Bangunan[i].Jenis); Assert.AreEqual(a.Bangunan[i].Titik, b.Bangunan[i].Titik); }
                    for (int i = 0; i < a.Pasukan.Count; i++) { Assert.AreEqual(a.Pasukan[i].Jenis, b.Pasukan[i].Jenis); Assert.AreEqual(a.Pasukan[i].Titik, b.Pasukan[i].Titik); }
                }
        }

        [Test]
        public void DalamAnggaranEntitasDanLaporanJumlah()
        {
            var laporan = new StringBuilder("[UjiTataLetak] jumlah entitas per tingkat (bangunan+pasukan), daerah penuh vs kota kecil:\n");
            foreach (var k in new[] { "banyuwangi", "sumenep", "kota_mojokerto", "kota_blitar" })
            {
                laporan.Append("  ").Append(k).Append(" (skala ").Append(ResepTingkat.Skala(k).ToString("0.00")).Append("): ");
                for (int t = 1; t <= 7; t++)
                {
                    var h = TataLetak.Susun(k, t);
                    laporan.Append("T").Append(t).Append("=").Append(h.Bangunan.Count).Append("+").Append(h.Pasukan.Count).Append(" ");
                }
                laporan.Append('\n');
            }
            int jumlahTingkat = 0, unitSemua = 0, totalBangunan = 0;
            var perTingkat = new int[8];
            var unitPerTingkat = new int[8];
            var banyakPerTingkat = new int[8];
            int unitTerbesar4 = 0;
            var unitDaerah = new List<int>();
            foreach (var k in Semua())
            {
                for (int t = 1; t <= 7; t++)
                {
                    var h = TataLetak.Susun(k, t);
                    Assert.LessOrEqual(h.JumlahEntitas, TataLetak.BatasEntitas, $"{k} T{t}");
                }
                if (!Data.Daerah.CobaAmbil(k, out var d) || d.Tingkat <= 0) continue;
                var di = TataLetak.Susun(k, d.Tingkat);
                perTingkat[d.Tingkat] += di.JumlahEntitas;
                unitPerTingkat[d.Tingkat] += di.Pasukan.Count;
                banyakPerTingkat[d.Tingkat]++;
                unitDaerah.Add(di.Pasukan.Count);
                unitSemua += di.Pasukan.Count;
                totalBangunan += di.Bangunan.Count;
                jumlahTingkat++;
            }
            unitDaerah.Sort();
            for (int i = 0; i < 4; i++) unitTerbesar4 += unitDaerah[unitDaerah.Count - 1 - i];
            laporan.Append("  menurut tingkat data (rata-rata entitas / unit per daerah): ");
            for (int t = 1; t <= 7; t++)
                if (banyakPerTingkat[t] > 0)
                    laporan.Append("T").Append(t).Append("(n=").Append(banyakPerTingkat[t]).Append(")=")
                        .Append((perTingkat[t] / (float)banyakPerTingkat[t]).ToString("0")).Append("/")
                        .Append((unitPerTingkat[t] / (float)banyakPerTingkat[t]).ToString("0")).Append(" ");
            laporan.Append("\n  seluruh 37 daerah sekaligus: ").Append(unitSemua).Append(" unit + ").Append(totalBangunan)
                .Append(" bangunan; empat daerah terbesar aktif bersamaan: ").Append(unitTerbesar4).Append(" unit\n");
            Debug.Log(laporan.ToString());
            Assert.AreEqual(37, jumlahTingkat);
            Assert.LessOrEqual(unitTerbesar4, 200, "anggaran ±200 unit AI aktif (empat daerah terbesar)");
            // tingkat 7 (bos) tetap dalam anggaran bersama tiga daerah tingkat 6/5 terbesar
            Assert.LessOrEqual(TataLetak.Susun("mojokerto", 7).Pasukan.Count + 3 * TataLetak.Susun("sumenep", 6).Pasukan.Count, 200);
        }

        [Test]
        public void KotaKecilMuatMarkasMiniDenganBalaiDanPenjaga()
        {
            foreach (var k in new[] { "kota_mojokerto", "kota_blitar", "kota_madiun", "kota_pasuruan", "kota_kediri", "kota_probolinggo", "kota_malang", "kota_batu" })
            {
                var h = TataLetak.Susun(k, 4);
                Assert.AreEqual(1, h.Hitung("balai_kota"), k);
                Assert.Greater(h.Pasukan.Count, 0, k + ": tanpa penjaga");
                Assert.Less(ResepTingkat.Skala(k), 1f, k);
            }
            Assert.AreEqual(1f, ResepTingkat.Skala("banyuwangi"), 1e-4f);
        }

        [Test]
        public void BosPunyaGajahMadaDanDelapanMenara()
        {
            var h = TataLetak.Susun("mojokerto", 7);
            Assert.AreEqual(1, h.Hitung("gajah_mada"));
            Assert.AreEqual(8, h.Hitung("menara"));
            Assert.AreEqual(0, TataLetak.Susun("mojokerto", 6).Hitung("gajah_mada"));
            Assert.AreEqual(0, TataLetak.Susun("tuban", 7).Hitung("gajah_mada"));
        }

        [Test]
        public void MenaraTerluarMenghadapLamonganDanTembokBergerbang()
        {
            var h = TataLetak.Susun("banyuwangi", 6);
            var ke = (Medan.Pusat("lamongan") - h.Pusat); ke.y = 0f; ke.Normalize();
            var menara = h.Bangunan.FindAll(p => p.Jenis == "menara");
            Assert.AreEqual(ResepTingkat.Ambil("banyuwangi", 6).Menara, menara.Count, "6 menara + 1 dari ciri khas amuk");
            float dot = 0f;
            foreach (var m in menara) { var d = m.Titik - h.Pusat; d.y = 0f; if (d.sqrMagnitude > 1f) dot += Vector3.Dot(d.normalized, ke); }
            Assert.Greater(dot, 0f, "menara condong menghadap Lamongan");
            Assert.Greater(h.Hitung("tembok"), 0);
        }

        [Test]
        public void ResepMengikutiRumusDanCiriKhas()
        {
            // daerah besar tanpa ciri khas yang menambah: Sumenep T6 (batu)=+1 rumah; rumus dasar T6: rumah 4, barak 3, bengkel 2, menara 6, tembok 20
            Assume.That(ResepTingkat.Skala("sumenep"), Is.EqualTo(1f).Within(1e-4f), "rumus mentah hanya berlaku pada daerah berskala penuh");
            var r = ResepTingkat.Ambil("sumenep", 6);
            Assert.AreEqual(5, r.Rumah);
            Assert.AreEqual(3, r.Barak);
            Assert.AreEqual(2, r.Bengkel);
            Assert.AreEqual(6, r.Menara);
            Assert.AreEqual(20, r.Tembok);
            Assert.AreEqual(22, r.Prajurit);
            Assert.AreEqual(10, r.Penembak);
            Assert.AreEqual(2, r.Tank);
            Assert.AreEqual(1, r.Meriam);
            Assert.AreEqual(0, r.GajahMada);
            // tingkat 1: tanpa tembok dan tanpa bengkel
            Assume.That(ResepTingkat.Skala("banyuwangi"), Is.EqualTo(1f).Within(1e-4f));
            var a = ResepTingkat.Ambil("banyuwangi", 1);
            Assert.AreEqual(0, a.Tembok);
            Assert.AreEqual(0, a.Bengkel);
            Assert.AreEqual(2, a.Menara, "amuk menambah satu menara: 1 + 1");
        }

        [Test]
        public void RintanganAwalMencakupBangunan37Daerah()
        {
            var awal = PenjagaDaerah.RintanganAwal();
            int harapan = 0;
            foreach (var kv in Data.Daerah)
                if (kv.Value.Tingkat > 0) harapan += TataLetak.Susun(kv.Key, kv.Value.Tingkat).Bangunan.Count;
            Assert.AreEqual(harapan, awal.Count);
            Assert.Greater(awal.Count, 200);
        }
    }
}
