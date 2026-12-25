using System.Collections;
using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AsSiyadah.Tests
{
    /// <summary>
    /// Uji geometri dan tampilan peta 38 kabupaten/kota Jawa Timur (data dari alat/peta-jatim): poligon sah tanpa tumpang tindih,
    /// tetangga benar-benar berbatasan di peta, graf tetangga, klik di empat ukuran ruang (termasuk kota enklaf), dan label tidak bertumpuk.
    /// Hanya bergantung pada GeometriPeta, DataPetaJatim, dan TetanggaJatim (bukan Data.Daerah).
    /// </summary>
    public class UjiPetaJatim
    {
        private static readonly Vector2[] RuangUji =
        {
            new Vector2(1600f - 440f, 900f),     // kanvas 1600x900 dikurangi panel
            new Vector2(3440f / 1.6f - 440f, 900f),   // 3440x1440: kanvas Expand = 2150x900
            new Vector2(1000f / 0.625f - 440f, 1024f),   // jendela 1000x640: skala 0,625 jadi kanvas 1600x1024
            new Vector2(5120f / 1.6f - 440f, 900f),   // 5120x1440 (32:9)
            new Vector2(3440f - 440f, 1440f),    // anggap kanvas tanpa penskalaan
            new Vector2(560f, 640f),             // jendela sangat kecil tanpa penskalaan
        };

        private static readonly string[] Kunci38 =
        {
            "bangkalan", "banyuwangi", "blitar", "bojonegoro", "bondowoso", "gresik", "jember", "jombang", "kediri", "lamongan", "lumajang",
            "madiun", "magetan", "malang", "mojokerto", "nganjuk", "ngawi", "pacitan", "pamekasan", "pasuruan", "ponorogo", "probolinggo",
            "sampang", "sidoarjo", "situbondo", "sumenep", "trenggalek", "tuban", "tulungagung", "kota_batu", "kota_blitar", "kota_kediri",
            "kota_madiun", "kota_malang", "kota_mojokerto", "kota_pasuruan", "kota_probolinggo", "surabaya",
        };

        // ------------------------------------------------------------------ bantuan (dipakai juga oleh UjiKampanye)

        private static long IdTitik(Vector2 p) => Mathf.RoundToInt(p.x * 10f) * 65536L + Mathf.RoundToInt(p.y * 10f);

        private static long KunciRuas(Vector2 a, Vector2 b)
        {
            long ia = IdTitik(a), ib = IdTitik(b);
            return ia < ib ? (ia << 32) | ib : (ib << 32) | ia;
        }

        private static Dictionary<long, float> PanjangRuas(string daerah)
        {
            var d = new Dictionary<long, float>();
            foreach (var cincin in GeometriPeta.Cincin[daerah])
                for (int i = 0; i < cincin.Length; i++)
                {
                    var a = cincin[i]; var b = cincin[(i + 1) % cincin.Length];
                    d[KunciRuas(a, b)] = (b - a).magnitude;
                }
            return d;
        }

        /// <summary>Panjang garis batas yang persis dimiliki bersama dua daerah (koordinat peta); 0 bila tidak berbatasan.</summary>
        public static float PanjangBatas(string a, string b)
        {
            var ra = PanjangRuas(a);
            var rb = PanjangRuas(b);
            float jumlah = 0f;
            foreach (var kv in ra) if (rb.ContainsKey(kv.Key)) jumlah += kv.Value;
            return jumlah;
        }

        private static float LuasCincin(Vector2[] c)
        {
            float luas = 0f;
            for (int i = 0; i < c.Length; i++)
            {
                var a = c[i]; var b = c[(i + 1) % c.Length];
                luas += a.x * b.y - b.x * a.y;
            }
            return Mathf.Abs(luas) * 0.5f;
        }

        /// <summary>Luas cincin luar dikurangi luas lubang-lubangnya.</summary>
        public static float LuasBerlubang(Vector2[][] cincin)
        {
            float luas = LuasCincin(cincin[0]);
            for (int i = 1; i < cincin.Length; i++) luas -= LuasCincin(cincin[i]);
            return luas;
        }

        private static float Silang(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);

        private static bool RuasBersilang(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            float d1 = Silang(a, b, c), d2 = Silang(a, b, d), d3 = Silang(c, d, a), d4 = Silang(c, d, b);
            return ((d1 > 0f) != (d2 > 0f)) && ((d3 > 0f) != (d4 > 0f)) && d1 != 0f && d2 != 0f && d3 != 0f && d4 != 0f;
        }

        // ------------------------------------------------------------------ bentuk

        [Test]
        public void TigaPuluhDelapanDaerahDenganKunciPersisDanNamaUnik()
        {
            CollectionAssert.AreEquivalent(Kunci38, new List<string>(GeometriPeta.Kunci));
            Assert.AreEqual(38, DataPetaJatim.Daerah.Count);
            var nama = new HashSet<string>();
            foreach (var k in GeometriPeta.Kunci)
            {
                Assert.IsFalse(string.IsNullOrEmpty(GeometriPeta.Nama(k)), k);
                Assert.IsTrue(nama.Add(GeometriPeta.Nama(k)), "nama kembar: " + GeometriPeta.Nama(k));
            }
        }

        [Test]
        public void PoligonSahTanpaPotongSendiriLuasPositifDanAnggaranTitik()
        {
            int total = 0;
            foreach (var k in GeometriPeta.Kunci)
            {
                var cincin = GeometriPeta.Cincin[k];
                Assert.Greater(LuasBerlubang(cincin), 50f, k + ": luas positif");
                foreach (var c in cincin)
                {
                    Assert.GreaterOrEqual(c.Length, 3, k);
                    total += c.Length;
                    for (int i = 0; i < c.Length; i++)
                        for (int j = i + 2; j < c.Length; j++)
                        {
                            if (i == 0 && j == c.Length - 1) continue;   // ruas bertetangga lewat titik penutup
                            Assert.IsFalse(RuasBersilang(c[i], c[(i + 1) % c.Length], c[j], c[(j + 1) % c.Length]), k + ": ruas " + i + " dan " + j + " berpotongan");
                        }
                }
                var tri = GeometriPeta.Segitiga[k];
                Assert.AreEqual(0, tri.Length % 3, k);
                foreach (var idx in tri) Assert.That(idx, Is.InRange(0, GeometriPeta.Titik[k].Length - 1), k);
            }
            Assert.LessOrEqual(total, 3600, "anggaran titik total");
            Assert.LessOrEqual(total / 38f, 95f, "rata-rata titik per daerah");
        }

        [Test]
        public void TidakAdaTumpangTindihDanBatasBersamaHanyaAntarTetangga()
        {
            // Pusat tiap segitiga sebuah daerah tidak boleh berada di dalam isian daerah lain.
            foreach (var a in GeometriPeta.Kunci)
            {
                var ta = GeometriPeta.Titik[a];
                var sa = GeometriPeta.Segitiga[a];
                for (int i = 0; i < sa.Length; i += 3)
                {
                    var pusat = (ta[sa[i]] + ta[sa[i + 1]] + ta[sa[i + 2]]) / 3f;
                    foreach (var b in GeometriPeta.Kunci)
                    {
                        if (a == b || !GeometriPeta.Kotak(b).Contains(pusat)) continue;
                        Assert.IsFalse(GeometriPeta.DiDalamIsian(pusat, GeometriPeta.Titik[b], GeometriPeta.Segitiga[b]), a + " tumpang tindih dengan " + b);
                    }
                }
            }
            // Tiap ruas dimiliki paling banyak dua daerah, dan dua daerah yang berbagi ruas harus tetangga resmi.
            var pemilik = new Dictionary<long, List<string>>();
            foreach (var k in GeometriPeta.Kunci)
                foreach (var kunciRuas in PanjangRuas(k).Keys)
                {
                    if (!pemilik.TryGetValue(kunciRuas, out var daftar)) pemilik[kunciRuas] = daftar = new List<string>();
                    daftar.Add(k);
                }
            foreach (var kv in pemilik)
            {
                Assert.LessOrEqual(kv.Value.Count, 2, "satu ruas dimiliki lebih dari dua daerah");
                if (kv.Value.Count == 2) CollectionAssert.Contains(TetanggaJatim.Untuk(kv.Value[0]), kv.Value[1], kv.Value[0] + " berbagi ruas dengan " + kv.Value[1]);
            }
        }

        [Test]
        public void BentukMiripJawaTimurDanPulauMaduraTetapAda()
        {
            float rasio = GeometriPeta.UkuranPeta.y / GeometriPeta.UkuranPeta.x;
            Assert.That(rasio, Is.InRange(0.5f, 0.6f), "rasio tinggi/lebar Jawa Timur");
            // Barat ke timur: Pacitan paling barat, Banyuwangi paling timur di daratan Jawa; Madura di utara Jawa.
            float xPacitan = GeometriPeta.Kotak("pacitan").xMin;
            float xBanyuwangi = GeometriPeta.Kotak("banyuwangi").xMax;
            foreach (var k in GeometriPeta.Kunci)
            {
                Assert.GreaterOrEqual(GeometriPeta.Kotak(k).xMin, xPacitan - 0.01f, k);
                if (k != "sumenep") Assert.LessOrEqual(GeometriPeta.Kotak(k).xMax, xBanyuwangi + 0.01f, k);
            }
            Assert.Less(GeometriPeta.Pusat("bangkalan").y, GeometriPeta.Pusat("surabaya").y, "Bangkalan di utara Surabaya");
            Assert.Greater(GeometriPeta.Pusat("sumenep").x, GeometriPeta.Pusat("pamekasan").x, "Sumenep di ujung timur Madura");
            Assert.Greater(GeometriPeta.Pusat("sumenep").x, 0.5f * GeometriPeta.UkuranPeta.x, "daratan Sumenep ada (Pulau Madura)");
            Assert.Greater(GeometriPeta.Pusat("malang").y, GeometriPeta.Pusat("tuban").y, "Tuban di pantai utara");
            // Pulau-pulau terpencil dibuang: tidak ada daerah yang meluas melewati Madura ke timur lebih dari lebar peta.
            foreach (var k in GeometriPeta.Kunci) Assert.LessOrEqual(GeometriPeta.Kotak(k).xMax, GeometriPeta.UkuranPeta.x + 0.01f, k);
        }

        [Test]
        public void PusatLabelDiDalamDaerahDanJariMasukAkal()
        {
            foreach (var k in GeometriPeta.Kunci)
            {
                var pusat = GeometriPeta.Pusat(k);
                Assert.IsTrue(GeometriPeta.DiDalamIsian(pusat, GeometriPeta.Titik[k], GeometriPeta.Segitiga[k]), k + ": pusat di dalam isian sendiri");
                Assert.Greater(GeometriPeta.Jari(k), 4f, k);
                Assert.Greater(GeometriPeta.LebarMendatar(k), GeometriPeta.Jari(k) * 1.5f, k);
                // Titik pusat tidak berada di dalam lubang (enklaf).
                var cincin = GeometriPeta.Cincin[k];
                for (int i = 1; i < cincin.Length; i++) Assert.IsFalse(GeometriPeta.DiDalam(pusat, cincin[i]), k + ": pusat tidak di lubang");
            }
        }

        // ------------------------------------------------------------------ tetangga

        [Test]
        public void GrafTetanggaSimetrisTerhubungTanpaDaerahSepi()
        {
            Assert.AreEqual(38, TetanggaJatim.Daftar.Count);
            foreach (var k in Kunci38)
            {
                var t = TetanggaJatim.Untuk(k);
                Assert.Greater(t.Length, 0, k + " tanpa tetangga");
                CollectionAssert.AllItemsAreUnique(t, k);
                foreach (var b in t)
                {
                    Assert.AreNotEqual(k, b);
                    CollectionAssert.Contains(TetanggaJatim.Untuk(b), k, k + "-" + b + " tidak simetris");
                }
            }
            var lihat = new HashSet<string> { "lamongan" };
            var antre = new Queue<string>(lihat);
            while (antre.Count > 0)
                foreach (var t in TetanggaJatim.Untuk(antre.Dequeue()))
                    if (lihat.Add(t)) antre.Enqueue(t);
            Assert.AreEqual(38, lihat.Count, "graf terhubung");
        }

        [Test]
        public void TiapTetanggaBenarBenarBerbatasanDiPetaKecualiSuramadu()
        {
            foreach (var kv in TetanggaJatim.Daftar)
                foreach (var b in kv.Value)
                {
                    float panjang = PanjangBatas(kv.Key, b);
                    bool suramadu = (kv.Key == "bangkalan" && b == "surabaya") || (kv.Key == "surabaya" && b == "bangkalan");
                    if (suramadu) Assert.AreEqual(0f, panjang, 0.001f, "Madura dan Surabaya dipisah Selat Madura, dihubungkan Suramadu");
                    else Assert.Greater(panjang, 4f, kv.Key + "-" + b + " berbatasan di peta (>4 satuan)");
                }
            // Sebaliknya: pasangan yang berbagi garis batas harus terdaftar.
            foreach (var a in GeometriPeta.Kunci)
                foreach (var b in GeometriPeta.Kunci)
                    if (string.CompareOrdinal(a, b) < 0 && PanjangBatas(a, b) > 0f)
                        CollectionAssert.Contains(TetanggaJatim.Untuk(a), b, a + " dan " + b + " berbagi batas tetapi tidak terdaftar");
        }

        [Test]
        public void KotaEnklafDikelilingiIndukDanKotaMojokertoTidakMenyentuhSidoarjo()
        {
            CollectionAssert.AreEquivalent(new[] { "mojokerto" }, TetanggaJatim.Untuk("kota_mojokerto"));
            CollectionAssert.AreEquivalent(new[] { "blitar" }, TetanggaJatim.Untuk("kota_blitar"));
            CollectionAssert.AreEquivalent(new[] { "kediri" }, TetanggaJatim.Untuk("kota_kediri"));
            CollectionAssert.AreEquivalent(new[] { "malang" }, TetanggaJatim.Untuk("kota_malang"));
            CollectionAssert.AreEquivalent(new[] { "madiun", "magetan" }, TetanggaJatim.Untuk("kota_madiun"));
            CollectionAssert.DoesNotContain(TetanggaJatim.Untuk("sidoarjo"), "kota_mojokerto");
            // Induk punya lubang bagi enklafnya.
            foreach (var induk in new[] { "mojokerto", "blitar", "kediri", "malang" })
                Assert.GreaterOrEqual(GeometriPeta.Cincin[induk].Length, 2, induk + " berlubang untuk kota enklaf");
        }

        // ------------------------------------------------------------------ klik

        [Test]
        public void TiapDaerahBisaDiklikDiTitikDalamnyaPadaEmpatUkuranRuangDanLebih()
        {
            foreach (var ruang in RuangUji)
            {
                GeometriPeta.Transformasi(ruang, out float skala, out Vector2 geser);
                foreach (var k in GeometriPeta.Kunci)
                {
                    var layar = geser + GeometriPeta.Pusat(k) * skala;
                    Assert.AreEqual(k, GeometriPeta.DaerahDi(layar, ruang), "klik pusat " + k + " di ruang " + ruang);
                }
            }
        }

        [Test]
        public void KlikDiLuarPetaMengembalikanKosongDanKlikSudutRuangAman()
        {
            foreach (var ruang in RuangUji)
            {
                Assert.AreEqual("", GeometriPeta.DaerahDi(new Vector2(1f, 1f), ruang), "pojok kiri atas laut");
                Assert.AreEqual("", GeometriPeta.DaerahDi(new Vector2(ruang.x - 1f, ruang.y - 1f), ruang), "pojok kanan bawah laut");
                Assert.AreEqual("", GeometriPeta.DaerahDi(new Vector2(-50f, -50f), ruang));
            }
        }

        [Test]
        public void KlikDiDalamLubangEnklafMengembalikanKotaBukanInduk()
        {
            var ruang = RuangUji[1];
            GeometriPeta.Transformasi(ruang, out float skala, out Vector2 geser);
            int diperiksa = 0;
            foreach (var induk in GeometriPeta.Kunci)
            {
                var cincin = GeometriPeta.Cincin[induk];
                for (int i = 1; i < cincin.Length; i++)
                {
                    var pusat = Vector2.zero;
                    foreach (var p in cincin[i]) pusat += p;
                    pusat /= cincin[i].Length;
                    string kena = GeometriPeta.DaerahDi(geser + pusat * skala, ruang);
                    Assert.AreNotEqual(induk, kena, "klik di lubang " + induk + " tidak boleh mengembalikan induknya");
                    Assert.IsTrue(kena.StartsWith("kota_"), "enklaf di " + induk + " adalah kota, bukan '" + kena + "'");
                    diperiksa++;
                }
            }
            Assert.AreEqual(4, diperiksa, "empat enklaf: Kota Blitar, Kota Kediri, Kota Malang, Kota Mojokerto (Kota Madiun menyentuh Magetan, jadi bukan lubang)");
        }

        [Test]
        public void PetaTidakKeluarRuangDanBerpusatDiTengah()
        {
            foreach (var ruang in RuangUji)
            {
                GeometriPeta.Transformasi(ruang, out float skala, out Vector2 geser);
                float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
                foreach (var k in GeometriPeta.Kunci)
                    foreach (var p in GeometriPeta.Titik[k])
                    {
                        var s = geser + p * skala;
                        x0 = Mathf.Min(x0, s.x); y0 = Mathf.Min(y0, s.y); x1 = Mathf.Max(x1, s.x); y1 = Mathf.Max(y1, s.y);
                    }
                Assert.GreaterOrEqual(x0, 0f, "kiri " + ruang);
                Assert.GreaterOrEqual(y0, 0f, "atas " + ruang);
                Assert.LessOrEqual(x1, ruang.x, "kanan " + ruang);
                Assert.LessOrEqual(y1, ruang.y, "bawah " + ruang);
                Assert.AreEqual(ruang.x - x1, x0, 0.01f * ruang.x + 2f, "tengah mendatar " + ruang);
                Assert.AreEqual(ruang.y - y1, y0, 0.01f * ruang.y + 2f, "tengah tegak " + ruang);
            }
        }

        // ------------------------------------------------------------------ tampilan (label)

        private GameObject _akar;

        [TearDown]
        public void Bersihkan()
        {
            if (_akar != null) Object.DestroyImmediate(_akar);
            _akar = null;
        }

        private GambarPeta BuatGambar(Vector2 ruang, string pilihan)
        {
            _akar = new GameObject("AkarUjiPeta");
            var ui = UiBantu.BuatKanvas(_akar.transform, out _);
            var go = new GameObject("PetaUji", typeof(RectTransform));
            go.transform.SetParent(ui, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.sizeDelta = ruang;
            var gambar = go.AddComponent<GambarPeta>();
            gambar.DaerahPilihan = pilihan;
            gambar.BuatLabel();
            return gambar;
        }

        [UnityTest]
        public IEnumerator LabelTidakBertumpukDanTetapDiDalamRuangDiSemuaUkuran()
        {
            Sesi.Setel();
            foreach (var ruang in RuangUji)
                foreach (var pilihan in new[] { "", "kota_malang", "sumenep", "lamongan" })
                {
                    var gambar = BuatGambar(ruang, pilihan);
                    gambar.Segarkan();
                    yield return null;
                    var tampil = new List<KeyValuePair<string, Rect>>();
                    foreach (var k in GeometriPeta.Kunci)
                        if (gambar.CobaRectLabel(k, out var r)) tampil.Add(new KeyValuePair<string, Rect>(k, r));
                    for (int i = 0; i < tampil.Count; i++)
                    {
                        Assert.GreaterOrEqual(tampil[i].Value.xMin, -0.01f, tampil[i].Key);
                        Assert.GreaterOrEqual(tampil[i].Value.yMin, -0.01f, tampil[i].Key);
                        if (pilihan != tampil[i].Key) Assert.LessOrEqual(tampil[i].Value.xMax, ruang.x + 0.01f, tampil[i].Key + " di ruang " + ruang);
                        for (int j = i + 1; j < tampil.Count; j++)
                            Assert.IsFalse(tampil[i].Value.Overlaps(tampil[j].Value),
                                "label " + tampil[i].Key + " dan " + tampil[j].Key + " bertumpuk di ruang " + ruang + " pilihan '" + pilihan + "'");
                    }
                    if (pilihan != "") Assert.IsTrue(gambar.CobaRectLabel(pilihan, out _), "label daerah terpilih selalu tampil: " + pilihan);
                    if (ruang.x >= 1100f) Assert.GreaterOrEqual(tampil.Count, 30, "sebagian besar label terbaca di ruang " + ruang);
                    Object.DestroyImmediate(_akar);
                    _akar = null;
                }
        }

        [UnityTest]
        public IEnumerator SemuaDaerahPunyaLabelNamaDanKeteranganStatus()
        {
            Sesi.Setel();
            var gambar = BuatGambar(RuangUji[0], "");
            yield return null;
            var teks = gambar.GetComponentsInChildren<UnityEngine.UI.Text>(true);
            Assert.AreEqual(76, teks.Length, "nama dan keadaan 38 daerah");
            Assert.AreEqual("KOTA BLITAR", gambar.transform.Find("Nama_kota_blitar").GetComponent<UnityEngine.UI.Text>().text);
            Assert.AreEqual("SURABAYA", gambar.transform.Find("Nama_surabaya").GetComponent<UnityEngine.UI.Text>().text);
            Assert.AreEqual("BANGKALAN", gambar.transform.Find("Nama_bangkalan").GetComponent<UnityEngine.UI.Text>().text);
        }
    }
}
