using System.Collections.Generic;
using AsSiyadah.Ekonomi;
using AsSiyadah.Inti;
using NUnit.Framework;
using UnityEngine;

namespace AsSiyadah.Tests
{
    /// <summary>Sebaran sumber daya medan Jatim (paket E): logika murni <see cref="SebarSumber"/>, tanpa adegan.</summary>
    public sealed class UjiSebarSumber
    {
        private static IEnumerable<string> Daerah()
        {
            foreach (var kv in Data.Daerah) yield return kv.Key;
        }

        [Test]
        public void SemuaTitikDiDaratanDaerahnyaDanJauhDariTepi()
        {
            int total = 0;
            foreach (var k in Daerah())
                foreach (var t in SebarSumber.Titik(k))
                {
                    total++;
                    Assert.AreEqual(k, t.Daerah, k);
                    Assert.IsTrue(Medan.Daratan(t.Posisi), $"{k}: {t.Bahan} di {t.Posisi} bukan daratan");
                    Assert.AreEqual(k, Medan.DaerahDi(t.Posisi), $"{k}: {t.Bahan} di {t.Posisi} di daerah lain");
                    float tepi = Medan.JarakKeTepi(k, t.Posisi);
                    Assert.GreaterOrEqual(tepi, SebarSumber.TepiMin, $"{k}: {t.Bahan} di {t.Posisi} hanya {tepi} m dari tepi");
                    Assert.AreEqual(0f, t.Posisi.y);
                    Assert.Greater(t.Isi, 0);
                    Assert.IsTrue(Data.Bahan.Length > 0);
                }
            Assert.AreEqual(total, SebarSumber.Total());
        }

        [Test]
        public void Deterministik()
        {
            foreach (var k in Daerah())
            {
                var a = SebarSumber.HitungUlang(k);
                var b = SebarSumber.HitungUlang(k);
                var c = SebarSumber.Titik(k);
                Assert.AreEqual(a.Count, b.Count, k);
                Assert.AreEqual(a.Count, c.Count, k);
                for (int i = 0; i < a.Count; i++)
                {
                    Assert.AreEqual(a[i].Posisi, b[i].Posisi, k);
                    Assert.AreEqual(a[i].Bahan, b[i].Bahan, k);
                    Assert.AreEqual(a[i].Isi, b[i].Isi, k);
                    Assert.AreEqual(a[i].Posisi, c[i].Posisi, k);
                }
            }
        }

        [Test]
        public void DalamAnggaranDanTidakBertumpuk()
        {
            Assert.LessOrEqual(SebarSumber.Total(), SebarSumber.AnggaranTotal);
            var ringkas = new System.Text.StringBuilder();
            foreach (var kk in Daerah()) ringkas.Append(kk).Append('=').Append(SebarSumber.Titik(kk).Count).Append(' ');
            Debug.Log("[uji] sumber: total " + SebarSumber.Total() + "; " + ringkas);
            foreach (var k in Daerah())
            {
                var t = SebarSumber.Titik(k);
                int batas = k == PenyambungDaerah.Awal ? SebarSumber.AnggaranLamongan : SebarSumber.AnggaranDaerah;
                Assert.LessOrEqual(t.Count, batas, k);
                Assert.GreaterOrEqual(t.Count, 2, k + ": tiap daerah punya sumber");
                for (int i = 0; i < t.Count; i++)
                    for (int j = i + 1; j < t.Count; j++)
                        Assert.GreaterOrEqual(Geo.JarakDatar(t[i].Posisi, t[j].Posisi), SebarSumber.JarakAntar - 0.01f,
                            $"{k}: sumber {i} dan {j} bertumpuk");
            }
        }

        [Test]
        public void TidakMenumpukDiMarkasPenghuni()
        {
            foreach (var k in Daerah())
            {
                if (k == PenyambungDaerah.Awal) continue;
                float jari = Medan.Jari(k);
                float jariPakai = Mathf.Min(0.85f * jari, 45f);
                var pusat = Medan.Pusat(k);
                foreach (var t in SebarSumber.Titik(k))
                {
                    float jarak = Geo.JarakDatar(t.Posisi, pusat);
                    Assert.GreaterOrEqual(jarak, 4f, $"{k}: {t.Bahan} menimpa balai");
                    // daerah yang cukup luas: di luar lingkar bangunan penghuni
                    if (jari >= 40f) Assert.GreaterOrEqual(jarak, jariPakai, $"{k}: {t.Bahan} di lingkar markas ({jarak} < {jariPakai})");
                }
            }
        }

        [Test]
        public void JenisMengikutiKekhasanDaerah()
        {
            foreach (var k in Daerah())
            {
                if (k == PenyambungDaerah.Awal) continue;
                var d = Data.Daerah[k];
                var t = SebarSumber.Titik(k);
                var jumlah = new Dictionary<string, int>();
                int minyak = 0;
                foreach (var s in t)
                {
                    jumlah.TryGetValue(s.Bahan, out int n);
                    jumlah[s.Bahan] = n + 1;
                    if (s.Bahan == "minyak") minyak += s.Isi;
                }
                if (d.Minyak > 0)
                {
                    Assert.GreaterOrEqual(jumlah.TryGetValue("minyak", out int sumur) ? sumur : 0, 1, k + ": sumur minyak");
                    Assert.LessOrEqual(Mathf.Abs(minyak - d.Minyak), 3, k + ": cadangan minyak dibagi rata ke sumur");
                }
                else Assert.IsFalse(jumlah.ContainsKey("minyak"), k + ": tanpa minyak");
                if (d.Tingkat >= 4 && t.Count >= 6) Assert.IsTrue(jumlah.ContainsKey("uranium"), k + ": uranium tingkat " + d.Tingkat);
                else if (d.Tingkat < 4) Assert.IsFalse(jumlah.ContainsKey("uranium"), k + ": tingkat rendah tanpa uranium");
                string khas = SebarSumber.BahanKhas(d);
                if (khas.Length > 0 && t.Count >= 6)
                {
                    jumlah.TryGetValue(khas, out int n);
                    foreach (var b in new[] { "pangan", "kayu", "batu", "emas" })
                        if (b != khas) { jumlah.TryGetValue(b, out int lain); Assert.GreaterOrEqual(n, lain, $"{k}: {khas} (khas) paling banyak, bukan {b}"); }
                }
                // bahan dasar hadir pada daerah yang cukup besar
                if (t.Count >= 6)
                    foreach (var b in new[] { "pangan", "kayu", "batu" })
                        Assert.IsTrue(jumlah.ContainsKey(b), $"{k}: bahan dasar {b}");
            }
        }

        [Test]
        public void BahanKhasMembacaDataKhasDanKomoditas()
        {
            Assert.AreEqual("pangan", SebarSumber.BahanKhas(Data.Daerah["lamongan"]));    // Khas pangan
            Assert.AreEqual("emas", SebarSumber.BahanKhas(Data.Daerah["gresik"]));        // Khas emas
            Assert.AreEqual("kayu", SebarSumber.BahanKhas(Data.Daerah["bojonegoro"]));    // komoditas jati (khas "pulih")
            Assert.AreEqual("pangan", SebarSumber.BahanKhas(Data.Daerah["jombang"]));     // komoditas tebu (khas "perkuat")
        }

        [Test]
        public void LamonganPunyaSumberLengkapDekatBalaiUntukMulai()
        {
            var pusat = Medan.Pusat("lamongan");
            var jumlah = new Dictionary<string, int>();
            var isi = new Dictionary<string, int>();
            float terdekat = float.MaxValue;
            foreach (var t in SebarSumber.Titik("lamongan"))
            {
                float jarak = Geo.JarakDatar(t.Posisi, pusat);
                terdekat = Mathf.Min(terdekat, jarak);
                if (jarak > 60f) continue;
                jumlah.TryGetValue(t.Bahan, out int n); jumlah[t.Bahan] = n + 1;
                isi.TryGetValue(t.Bahan, out int s); isi[t.Bahan] = s + t.Isi;
            }
            var rincian = new System.Text.StringBuilder();
            foreach (var kv in isi) rincian.Append(kv.Key).Append('=').Append(kv.Value).Append('/').Append(jumlah[kv.Key]).Append(' ');
            Debug.Log("[uji] Lamongan dalam 60 m: " + rincian);
            Assert.GreaterOrEqual(terdekat, 8f, "tidak menimpa balai kota (alas 6 x 6)");
            foreach (var b in new[] { "pangan", "kayu", "emas", "batu", "uranium" })
                Assert.IsTrue(jumlah.ContainsKey(b), "dalam 60 m ada " + b);
            // cukup untuk membangun barak dan melatih ±20 prajurit sampai merebut tetangga pertama
            Assert.GreaterOrEqual(isi["pangan"], 1400, "isi pangan: " + rincian);
            Assert.GreaterOrEqual(isi["kayu"], 1400, "isi kayu: " + rincian);
            Assert.GreaterOrEqual(isi["emas"], 1500, "isi emas: " + rincian);
            Assert.GreaterOrEqual(isi["batu"], 1200, "isi batu: " + rincian);
            Assert.GreaterOrEqual(jumlah["pangan"], 5);
            Assert.GreaterOrEqual(jumlah["kayu"], 5);
            // gugus awal sangat dekat: tiap bahan dasar ada dalam 20 m
            foreach (var b in new[] { "pangan", "kayu", "emas", "batu" })
            {
                bool dekat = false;
                foreach (var t in SebarSumber.Titik("lamongan"))
                    if (t.Bahan == b && Geo.JarakDatar(t.Posisi, pusat) <= 20f) dekat = true;
                Assert.IsTrue(dekat, "gugus awal " + b + " dalam 20 m dari balai");
            }
            Assert.AreEqual(0, Data.Daerah["lamongan"].Minyak);
            foreach (var t in SebarSumber.Titik("lamongan")) Assert.AreNotEqual("minyak", t.Bahan);
        }

        [Test]
        public void JarakKeKotakNolDiDalamDanMengukurDiLuar()
        {
            var t = SebarSumber.Titik("tuban");
            Assert.AreEqual(0f, SebarSumber.JarakKe("tuban", t[0].Posisi), 1e-3f);
            var kotak = SebarSumber.Kotak("tuban");
            var luar = new Vector3(kotak.xMax + 30f, 0f, (kotak.yMin + kotak.yMax) * 0.5f);
            Assert.AreEqual(30f, SebarSumber.JarakKe("tuban", luar), 1e-2f);
            Assert.AreEqual(0, SebarSumber.Titik("tidak_ada").Count);
        }

        [Test]
        public void AktifkanTanpaPemeliharaTidakMelempar()
        {
            Assert.IsNull(PemeliharaSumber.Saat);
            Assert.DoesNotThrow(() => SebarSumber.Aktifkan("lamongan"));
            Assert.DoesNotThrow(() => SebarSumber.Redam("lamongan"));
        }
    }
}
