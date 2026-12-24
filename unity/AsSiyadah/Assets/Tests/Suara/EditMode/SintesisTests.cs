using System;
using System.Collections.Generic;
using System.Diagnostics;
using NUnit.Framework;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace AsSiyadah.Suara.Tests
{
    /// <summary>
    /// Uji sintesis (padanan <c>_uji_suara</c> di <c>uji/uji_tampilan.gd</c>, diperluas): setiap klip berhingga,
    /// tidak senyap, dalam [-1,1], panjang sama dengan Godot, dan statistiknya dibandingkan dengan keluaran Godot 4.8
    /// (skrip pembuang statistik dijalankan headless pada <c>sintesis.gd</c>; angka di tabel <see cref="Rujukan"/>).
    /// CATATAN: yang diuji hanya sifat numerik. Kualitas bunyi tidak dapat didengar oleh agent.
    /// </summary>
    public class SintesisTests
    {
        private sealed class Acuan
        {
            public readonly string Nama;
            public readonly int Laju;
            public readonly int Sampel;
            public readonly bool Ulang;
            public readonly int Puncak;      // |int16| maksimum
            public readonly double Rms;      // RMS / 32768
            public readonly long Cek;        // sum(v * (i % 97 + 1))
            public readonly int[] S5000;     // 4 sampel int16 mulai indeks 5000 (null bila klip lebih pendek)

            public Acuan(string nama, int laju, int sampel, bool ulang, int puncak, double rms, long cek, int[] s5000)
            {
                Nama = nama; Laju = laju; Sampel = sampel; Ulang = ulang; Puncak = puncak; Rms = rms; Cek = cek; S5000 = s5000;
            }
        }

        /// <summary>Keluaran Godot 4.8 (tanggal 24 Desember 2026) untuk 24 efek dan 2 musik.</summary>
        private static readonly Acuan[] Rujukan =
        {
            new Acuan("pukul", 22050, 3528, false, 29009, 0.197538, -34108394L, null),
            new Acuan("tembak", 22050, 6615, false, 32000, 0.183417, 23018486L, new[] { 115, -37, -2, -4 }),
            new Acuan("meriam", 22050, 24255, false, 32000, 0.220331, 156792766L, new[] { -7089, -7156, -6623, -7324 }),
            new Acuan("kena_unit", 22050, 2646, false, 21626, 0.139650, 11770855L, null),
            new Acuan("kena_bangunan", 22050, 4851, false, 29846, 0.221889, 39794321L, null),
            new Acuan("mati_unit", 22050, 11025, false, 19120, 0.124948, -33720327L, new[] { -3741, -3597, -3324, -3071 }),
            new Acuan("runtuh", 22050, 44100, false, 32000, 0.139855, 94679740L, new[] { 3230, 2588, -2040, -597 }),
            new Acuan("ledak", 22050, 30869, false, 32000, 0.219120, -6213333L, new[] { -12629, -12454, -11247, -13255 }),
            new Acuan("bangun", 22050, 5512, false, 20243, 0.081532, 3456207L, new[] { -17, -23, -39, -10 }),
            new Acuan("tebang", 22050, 4410, false, 32000, 0.278269, -28684663L, null),
            new Acuan("tambang", 22050, 7717, false, 19779, 0.094282, 3869574L, new[] { -941, -532, -35, 467 }),
            new Acuan("petik", 22050, 3969, false, 12289, 0.082548, 9277909L, null),
            new Acuan("selesai_bangun", 22050, 28665, false, 21321, 0.110493, -9739929L, new[] { 3232, 1873, -286, -2914 }),
            new Acuan("latih", 22050, 11025, false, 14639, 0.088181, -3496100L, new[] { -1317, -1711, -1981, -2176 }),
            new Acuan("klik", 22050, 1323, false, 14116, 0.122841, -1829819L, null),
            new Acuan("pilih", 22050, 2646, false, 9549, 0.106882, -12053942L, null),
            new Acuan("perintah", 22050, 3087, false, 14641, 0.127022, 39368682L, null),
            new Acuan("peringatan", 22050, 17640, false, 11175, 0.168106, 6319063L, new[] { 4629, 3586, 2375, 1053 }),
            new Acuan("pesan", 22050, 8820, false, 13778, 0.062859, 2254139L, new[] { -496, -468, -410, -326 }),
            new Acuan("zaman", 22050, 57330, false, 25145, 0.141176, 45674146L, new[] { 3440, 4969, 7397, 10211 }),
            new Acuan("menang", 22050, 70560, false, 23543, 0.147367, -23505684L, new[] { 5232, 3030, 596, -1288 }),
            new Acuan("kalah", 22050, 66150, false, 23380, 0.133181, -103303667L, new[] { -3787, -3945, -4085, -4199 }),
            new Acuan("sirene", 22050, 44100, true, 11637, 0.230687, -44577045L, new[] { 8722, 6848, 4983, 3323 }),
            new Acuan("nuklir_ledak", 22050, 110250, false, 32000, 0.297829, 21645997L, new[] { -21007, -20519, -20744, -20053 }),
            new Acuan("musik_damai", 16000, 634880, true, 22399, 0.092279, 382521810L, new[] { 8442, 8306, 8204, 8138 }),
            new Acuan("musik_perang", 16000, 307200, true, 24000, 0.145095, 982857303L, new[] { -4177, -4502, -4649, -4641 }),
        };

        private static Dictionary<string, Gelombang> _semua;
        private static long _totalMs;

        [OneTimeSetUp]
        public void Bangkitkan()
        {
            var jam = Stopwatch.StartNew();
            _semua = Sintesis.Semua();
            long efekMs = jam.ElapsedMilliseconds;
            _semua["musik_damai"] = Sintesis.MusikDamai();
            long damaiMs = jam.ElapsedMilliseconds - efekMs;
            _semua["musik_perang"] = Sintesis.MusikPerang();
            _totalMs = jam.ElapsedMilliseconds;
            Debug.Log($"[Suara] Waktu pembangkitan (C#, Editor): 24 efek {efekMs} ms, musik damai {damaiMs} ms, " +
                      $"musik perang {_totalMs - efekMs - damaiMs} ms, total {_totalMs} ms (Godot GDScript: 5180 ms).");
        }

        [Test]
        public void DuaPuluhEmpatEfekDanDuaMusikAda()
        {
            Assert.AreEqual(24, Sintesis.NamaEfek.Length);
            Assert.AreEqual(24 + 2, _semua.Count);
            foreach (string nama in Sintesis.NamaEfek)
            {
                Assert.IsTrue(_semua.ContainsKey(nama), "efek hilang: " + nama);
            }
        }

        [Test]
        public void SemuaKlipBerhinggaTidakSenyapDanDalamRentang()
        {
            foreach (var kv in _semua)
            {
                float[] d = kv.Value.Data;
                double energi = 0;
                float puncak = 0;
                for (int i = 0; i < d.Length; i++)
                {
                    float v = d[i];
                    Assert.IsFalse(float.IsNaN(v) || float.IsInfinity(v), $"{kv.Key}[{i}] bukan bilangan berhingga");
                    Assert.LessOrEqual(Math.Abs(v), 1f, $"{kv.Key}[{i}] di luar [-1,1]");
                    energi += (double)v * v;
                    puncak = Math.Max(puncak, Math.Abs(v));
                }
                double rms = Math.Sqrt(energi / d.Length);
                Assert.Greater(rms, 0.02, $"{kv.Key} terlalu senyap (RMS {rms:F4})");
                Assert.Greater(puncak, 0.2f, $"{kv.Key} puncak terlalu rendah ({puncak:F3})");
            }
        }

        [Test]
        public void PanjangDanLajuSamaDenganGodot()
        {
            foreach (Acuan a in Rujukan)
            {
                Gelombang g = _semua[a.Nama];
                Assert.AreEqual(a.Sampel, g.JumlahSampel, a.Nama + ": jumlah sampel");
                Assert.AreEqual(a.Laju, g.Laju, a.Nama + ": laju sampel");
                Assert.AreEqual(a.Ulang, g.Ulang, a.Nama + ": berulang");
            }
        }

        [Test]
        public void PuncakEnergiDanSampelCocokDenganGodot()
        {
            var laporan = new System.Text.StringBuilder("[Suara] Selisih terhadap Godot (klip: puncak, RMS rel., cek, sampel@5000):\n");
            double selisihRmsMaks = 0;
            int selisihPuncakMaks = 0;
            int selisihSampelMaks = 0;
            long selisihCekMaks = 0;
            foreach (Acuan a in Rujukan)
            {
                float[] d = _semua[a.Nama].Data;
                int puncak = 0;
                double energi = 0;
                long cek = 0;
                for (int i = 0; i < d.Length; i++)
                {
                    int v = (int)Math.Round(d[i] * 32768.0);
                    puncak = Math.Max(puncak, Math.Abs(v));
                    energi += (double)v * v;
                    cek += (long)v * (i % 97 + 1);
                }
                double rms = Math.Sqrt(energi / d.Length) / 32768.0;
                int dPuncak = Math.Abs(puncak - a.Puncak);
                double dRms = Math.Abs(rms - a.Rms) / a.Rms;
                long dCek = Math.Abs(cek - a.Cek);
                int dSampel = 0;
                if (a.S5000 != null)
                {
                    for (int k = 0; k < 4; k++)
                    {
                        int v = (int)Math.Round(d[5000 + k] * 32768.0);
                        dSampel = Math.Max(dSampel, Math.Abs(v - a.S5000[k]));
                    }
                }
                selisihRmsMaks = Math.Max(selisihRmsMaks, dRms);
                selisihPuncakMaks = Math.Max(selisihPuncakMaks, dPuncak);
                selisihSampelMaks = Math.Max(selisihSampelMaks, dSampel);
                selisihCekMaks = Math.Max(selisihCekMaks, dCek);
                laporan.AppendLine($"  {a.Nama}: dPuncak={dPuncak} dRMS={dRms:E2} dCek={dCek} dSampel={dSampel}");
            }
            laporan.AppendLine($"  MAKS: dPuncak={selisihPuncakMaks} dRMS={selisihRmsMaks:E2} dCek={selisihCekMaks} dSampel={selisihSampelMaks}");
            Debug.Log(laporan.ToString());

            // Pada pengukuran 24 Desember 2026 semua klip identik sampel demi sampel (dCek=0; selisih RMS hanya
            // pembulatan angka cetak Godot, enam digit). Toleransi diberi sedikit longgar: sin/exp pustaka C yang
            // berbeda 1 ulp di mesin lain bisa membalik pembulatan satu-dua sampel.
            Assert.LessOrEqual(selisihPuncakMaks, 1, "puncak berbeda dari Godot");
            Assert.LessOrEqual(selisihRmsMaks, 1e-5, "energi rata-rata berbeda dari Godot");
            Assert.LessOrEqual(selisihSampelMaks, 1, "sampel berbeda dari Godot");
        }

        [Test]
        public void MusikBerulangMulusDanTidakPecah()
        {
            Gelombang damai = _semua["musik_damai"];
            Gelombang perang = _semua["musik_perang"];
            Assert.Greater(damai.Detik, 20f);
            Assert.AreEqual(39.68f, damai.Detik, 0.001f);
            Assert.AreEqual(19.2f, perang.Detik, 0.001f);
            foreach (Gelombang g in new[] { damai, perang, _semua["sirene"] })
            {
                Assert.IsTrue(g.Ulang);
                // Sambungan ujung ke awal tidak boleh melompat jauh (kurang dari 0,2 skala penuh).
                float loncatan = Math.Abs(g.Data[0] - g.Data[g.Data.Length - 1]);
                Assert.Less(loncatan, 0.2f, g.Nama + ": loncatan di sambungan putaran");
            }
            // Musik damai: tidak sunyi dan tidak pecah (sama dengan uji Godot: 3000 < puncak < 32767).
            float puncak = 0;
            foreach (float v in damai.Data) puncak = Math.Max(puncak, Math.Abs(v));
            Assert.Greater(puncak * 32768f, 3000f);
            Assert.Less(puncak * 32768f, 32767f);
        }

        [Test]
        public void TotalWaktuPembangkitanWajar()
        {
            // Godot (GDScript) 5,18 detik; C# harus jauh lebih cepat. Batas longgar supaya tidak rapuh di mesin sibuk.
            Assert.Less(_totalMs, 5000, "pembangkitan terlalu lama: " + _totalMs + " ms");
        }

        [Test]
        public void BuatKlipMenyalinDataDenganBenar()
        {
            Gelombang g = _semua["klik"];
            AudioClip klip = Sintesis.BuatKlip(g);
            try
            {
                Assert.AreEqual(g.JumlahSampel, klip.samples);
                Assert.AreEqual(1, klip.channels);
                Assert.AreEqual(g.Laju, klip.frequency);
                var balik = new float[klip.samples];
                Assert.IsTrue(klip.GetData(balik, 0));
                for (int i = 0; i < balik.Length; i++)
                {
                    Assert.AreEqual(g.Data[i], balik[i], 1e-6f);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(klip);
            }
        }

        [Test]
        public void EfekTidakDikenalMelempar()
        {
            Assert.Throws<ArgumentException>(() => Sintesis.Efek("tidak_ada"));
        }

        [Test]
        public void AcakPcgCocokDenganGodot()
        {
            var a = new AcakPcg(1);
            Assert.AreEqual(0.329559088f, a.Pecahan(), 1e-8f);
            Assert.AreEqual(0.276594847f, a.Pecahan(), 1e-8f);
            Assert.AreEqual(0.509809613f, a.Pecahan(), 1e-8f);
            Assert.AreEqual(3391941925u, a.Berikutnya());
            Assert.AreEqual(1039475129u, a.Berikutnya());
            var b = new AcakPcg(31);
            Assert.AreEqual(-0.513744116f, b.Rentang(-1f, 1f), 1e-7f);
            Assert.AreEqual(1.328678608f, b.Rentang(0.1f, 1.4f), 1e-7f);
        }

        [Test]
        public void PembangkitanDeterministik()
        {
            Gelombang a = Sintesis.Meriam();
            Gelombang b = Sintesis.Meriam();
            CollectionAssert.AreEqual(a.Data, b.Data);
        }
    }
}
