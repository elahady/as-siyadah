using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using AsSiyadah.Peradaban;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using LawanModul = AsSiyadah.Lawan.Lawan;

namespace AsSiyadah.Tests
{
    /// <summary>
    /// Logika kampanye 38 daerah Jawa Timur: data dan graf, tingkat (BFS), syarat bos, rantai penaklukan, koalisi,
    /// penyambung/validasi, simpanan lama, dan ciri khas yang dikendalikan <c>Khas.Jenis</c> (bukan nama daerah).
    /// </summary>
    public class UjiJatim
    {
        private static readonly string[] Ke38 =
        {
            "bangkalan", "banyuwangi", "blitar", "bojonegoro", "bondowoso", "gresik", "jember", "jombang", "kediri", "lamongan", "lumajang",
            "madiun", "magetan", "malang", "mojokerto", "nganjuk", "ngawi", "pacitan", "pamekasan", "pasuruan", "ponorogo", "probolinggo",
            "sampang", "sidoarjo", "situbondo", "sumenep", "trenggalek", "tuban", "tulungagung", "kota_batu", "kota_blitar", "kota_kediri",
            "kota_madiun", "kota_malang", "kota_mojokerto", "kota_pasuruan", "kota_probolinggo", "surabaya",
        };

        private string _berkas;
        private PermainanPeradaban _p;
        private readonly List<(DataKhas khas, string jenis, float nilai)> _khasAsli = new List<(DataKhas, string, float)>();

        [SetUp]
        public void Siapkan()
        {
            Sesi.Setel();
            _berkas = Path.Combine(Application.temporaryCachePath, "uji_jatim_" + Guid.NewGuid().ToString("N") + ".json");
            ProgresKampanye.Berkas = _berkas;
        }

        [TearDown]
        public void Bersihkan()
        {
            for (int i = _khasAsli.Count - 1; i >= 0; i--)
            {
                _khasAsli[i].khas.Jenis = _khasAsli[i].jenis;
                _khasAsli[i].khas.Nilai = _khasAsli[i].nilai;
            }
            _khasAsli.Clear();
            _p?.Selesai();
            _p = null;
            ProgresKampanye.Berkas = null;
            if (File.Exists(_berkas)) File.Delete(_berkas);
            Sesi.Setel();
        }

        // ------------------------------------------------------------------ data dan graf

        [Test]
        public void KatalogMemuatTepat38DaerahDenganLamonganPertama()
        {
            Assert.AreEqual(38, Data.Daerah.Jumlah);
            CollectionAssert.AreEquivalent(Ke38, new List<string>(Data.Daerah.Kunci));
            Assert.AreEqual("lamongan", Data.Daerah.Kunci[0]);
            foreach (var kv in Data.Daerah)
            {
                Assert.AreEqual(kv.Key, kv.Value.Kunci);
                Assert.IsNotNull(kv.Value.Khas, kv.Key + ": ciri khas");
                Assert.Contains(kv.Value.Khas.Jenis ?? "", new List<string>(PenyambungDaerah.JenisKhas) { "" }, kv.Key + ": jenis ciri khas dikenal");
            }
        }

        [Test]
        public void TetanggaSimetrisTanpaDiriSendiriDanSemuaDikenal()
        {
            foreach (var kv in Data.Daerah)
            {
                Assert.Greater(kv.Value.Tetangga.Count, 0, kv.Key + " punya tetangga");
                foreach (var t in kv.Value.Tetangga)
                {
                    Assert.AreNotEqual(kv.Key, t, kv.Key + " bukan tetangga dirinya");
                    Assert.IsTrue(Data.Daerah.Ada(t), kv.Key + " -> " + t + " dikenal");
                    CollectionAssert.Contains(Data.Daerah[t].Tetangga, kv.Key, t + " juga bertetangga dengan " + kv.Key);
                }
                CollectionAssert.AllItemsAreUnique(kv.Value.Tetangga, kv.Key);
            }
        }

        private static Dictionary<string, int> JarakDariLamongan(string hindari = null)
        {
            var jarak = new Dictionary<string, int> { { "lamongan", 0 } };
            var antre = new Queue<string>();
            antre.Enqueue("lamongan");
            while (antre.Count > 0)
            {
                var k = antre.Dequeue();
                foreach (var t in Data.Daerah[k].Tetangga)
                    if (t != hindari && !jarak.ContainsKey(t)) { jarak[t] = jarak[k] + 1; antre.Enqueue(t); }
            }
            return jarak;
        }

        [Test]
        public void TingkatHasilBfsDariLamongan_BosTujuh_LainnyaMaksEnam()
        {
            var jarak = JarakDariLamongan();
            Assert.AreEqual(38, jarak.Count, "graf terhubung");
            Assert.AreEqual(0, Data.Daerah["lamongan"].Tingkat);
            foreach (var t in Data.Daerah["lamongan"].Tetangga)
                if (t != "mojokerto") Assert.AreEqual(1, Data.Daerah[t].Tingkat, "tetangga Lamongan: " + t);
            foreach (var kv in Data.Daerah)
            {
                int harapan = kv.Key == "lamongan" ? 0 : kv.Key == "mojokerto" ? 7 : Math.Min(6, jarak[kv.Key]);
                Assert.AreEqual(harapan, kv.Value.Tingkat, kv.Key);
                if (kv.Key != "mojokerto") Assert.LessOrEqual(kv.Value.Tingkat, 6, kv.Key);
                if (kv.Key != "lamongan") Assert.GreaterOrEqual(kv.Value.Tingkat, 1, kv.Key);
            }
        }

        [Test]
        public void SyaratHanyaAdaDiBos_SemuaDaerahLainYangBisaDicapaiTanpaMelewatiBos()
        {
            var tanpaBos = JarakDariLamongan("mojokerto");
            var syarat = Data.Daerah["mojokerto"].Syarat;
            CollectionAssert.AllItemsAreUnique(syarat);
            CollectionAssert.DoesNotContain(syarat, "mojokerto");
            Assert.IsTrue(Data.Daerah["mojokerto"].PunyaSyarat);
            var harapan = new List<string>();
            foreach (var kv in Data.Daerah) if (kv.Key != "mojokerto" && tanpaBos.ContainsKey(kv.Key)) harapan.Add(kv.Key);
            CollectionAssert.AreEquivalent(harapan, syarat);
            Debug.Log("[UjiJatim] syarat bos: " + syarat.Count + " dari 37; kantong (direbut sesudah bos): " + (37 - syarat.Count));
            Assert.GreaterOrEqual(syarat.Count, 30, "hampir semua daerah lain jadi syarat bos");
            foreach (var kv in Data.Daerah)
                if (kv.Key != "mojokerto") Assert.IsFalse(kv.Value.PunyaSyarat, kv.Key + " tanpa syarat");
        }

        // ------------------------------------------------------------------ rantai penaklukan

        private static string Pilih(string strategi)
        {
            if (strategi == "terdekat") return ProgresKampanye.DaerahTerdekat();
            string hasil = null;
            foreach (var kunci in Data.Daerah.Kunci)
            {
                if (!ProgresKampanye.BisaDiserang(kunci)) continue;
                hasil = kunci;
                if (strategi == "katalog") break;
            }
            return hasil;   // "terbalik": yang terakhir di katalog
        }

        [Test]
        public void RantaiPenuh_SetiapDaerahBisaDirebutBerurutanSampaiBosDanSemua38()
        {
            foreach (var strategi in new[] { "terdekat", "katalog", "terbalik" })
            {
                Sesi.Setel();
                var syarat = Data.Daerah["mojokerto"].Syarat;
                var urut = new List<string>();
                while (Sesi.Dikuasai.Count < Data.Daerah.Jumlah)
                {
                    bool syaratLengkap = true;
                    foreach (var s in syarat) if (!Sesi.Dikuasai.Contains(s)) syaratLengkap = false;
                    Assert.AreEqual(syaratLengkap && !Sesi.Dikuasai.Contains("mojokerto"), ProgresKampanye.BisaDiserang("mojokerto"), strategi + ": bos terbuka tepat saat syarat lengkap (" + Sesi.Dikuasai.Count + " dikuasai)");
                    var calon = Pilih(strategi);
                    Assert.IsNotNull(calon, strategi + ": selalu ada yang bisa diserang (" + Sesi.Dikuasai.Count + " dikuasai)");
                    Assert.IsTrue(ProgresKampanye.BisaDiserang(calon), strategi + ": " + calon);
                    Assert.IsFalse(Sesi.Dikuasai.Contains(calon));
                    ProgresKampanye.Rebut(calon);
                    urut.Add(calon);
                    Assert.LessOrEqual(urut.Count, 37, "tidak berputar");
                }
                Assert.AreEqual(38, Sesi.Dikuasai.Count, strategi);
                Assert.AreEqual(37, urut.Count, strategi);
                int iBos = urut.IndexOf("mojokerto");
                foreach (var s in syarat)
                    if (s != "lamongan") Assert.Less(urut.IndexOf(s), iBos, strategi + ": " + s + " direbut sebelum bos");
                foreach (var kv in Data.Daerah) Assert.IsFalse(ProgresKampanye.BisaDiserang(kv.Key), "semua sudah dikuasai");
                Assert.AreEqual("lamongan", ProgresKampanye.DaerahTerdekat(), "tak ada lagi yang bisa diserang");
            }
        }

        [Test]
        public void DaerahTerdekatBerurutanDariLamongan()
        {
            Sesi.Dikuasai = new List<string> { "lamongan" };
            var pertama = ProgresKampanye.DaerahTerdekat();
            Assert.AreEqual(1, Data.Daerah[pertama].Tingkat, "tetangga langsung Lamongan");
            Assert.IsTrue(ProgresKampanye.BisaDiserang(pertama));
            CollectionAssert.Contains(Data.Daerah["lamongan"].Tetangga, pertama);

            var dekat = new List<string> { "lamongan" };
            foreach (var t in Data.Daerah["lamongan"].Tetangga) if (t != "mojokerto") dekat.Add(t);
            Sesi.Dikuasai = dekat;
            var kedua = ProgresKampanye.DaerahTerdekat();
            Assert.AreEqual(2, Data.Daerah[kedua].Tingkat, "semua tetangga langsung dikuasai: berikutnya jarak 2");
            Assert.IsTrue(ProgresKampanye.BisaDiserang(kedua));
        }

        [Test]
        public void BisaDiserangUntukKunciTakDikenalSalahBukanLempar()
        {
            Assert.IsFalse(ProgresKampanye.BisaDiserang("atlantis"));
            Assert.IsFalse(ProgresKampanye.BisaDiserang(""));
            Assert.AreEqual("terkunci", ProgresKampanye.StatusSingkat("mojokerto"));
            Assert.AreEqual("milikmu", ProgresKampanye.StatusSingkat("lamongan"));
        }

        // ------------------------------------------------------------------ simpanan lama

        [Test]
        public void SimpananLamaEnamDaerahTetapSahDanKunciTakDikenalDibuang()
        {
            File.WriteAllText(_berkas, "{\"dikuasai\":[\"lamongan\",\"tuban\",\"gresik\",\"bojonegoro\",\"jombang\",\"mojokerto\",\"atlantis\"]}");
            Sesi.Dikuasai = new List<string> { "lamongan" };
            ProgresKampanye.Muat();
            CollectionAssert.AreEqual(new[] { "lamongan", "tuban", "gresik", "bojonegoro", "jombang", "mojokerto" }, Sesi.Dikuasai);
            foreach (var k in Sesi.Dikuasai) Assert.IsTrue(Data.Daerah.Ada(k));

            File.WriteAllText(_berkas, "{\"dikuasai\":[\"surabaya\",\"kota_batu\",\"atlantis\",\"tuban\"]}");
            ProgresKampanye.Muat();
            CollectionAssert.AreEqual(new[] { "lamongan", "surabaya", "kota_batu", "tuban" }, Sesi.Dikuasai, "kunci baru sah, lamongan selalu pertama");
        }

        // ------------------------------------------------------------------ koalisi dan rumus lawan

        [Test]
        public void KoalisiNaikSatuPerEmpatDaerahDanTidakMelewatiBatas()
        {
            var tabel = new[] { (0, 0), (1, 0), (4, 0), (5, 1), (8, 1), (9, 2), (13, 3), (17, 4), (21, 5), (25, 6), (30, 6), (38, 6), (1000, 6) };
            foreach (var (dikuasai, koalisi) in tabel)
                Assert.AreEqual(koalisi, LawanModul.HitungKoalisi(dikuasai), dikuasai + " daerah dikuasai");
            int sebelum = 0;
            for (int n = 0; n <= 38; n++)
            {
                int k = LawanModul.HitungKoalisi(n);
                Assert.GreaterOrEqual(k, sebelum, "tidak menurun");
                Assert.LessOrEqual(k - sebelum, 1, "naik paling banyak satu per daerah (kurva halus)");
                Assert.LessOrEqual(k, LawanModul.BatasKoalisi);
                sebelum = k;
            }
            Assert.AreEqual(6, LawanModul.BatasKoalisi);
        }

        [Test]
        public void JadwalLandmarkLawanMemakaiAmbangLamaDanMembukaTahapBerurutan()
        {
            // Kurva kesulitan sama dengan versi empat zaman: 240 - 15 T, 600 - 40 T, 960 - 60 T.
            for (int t = 0; t <= 7; t++)
            {
                Assert.AreEqual(240.0 - 15.0 * t, LawanModul.AmbangLandmark(1, t), 1e-9);
                Assert.AreEqual(600.0 - 40.0 * t, LawanModul.AmbangLandmark(2, t), 1e-9);
                Assert.AreEqual(960.0 - 60.0 * t, LawanModul.AmbangLandmark(3, t), 1e-9);
                Assert.IsTrue(double.IsPositiveInfinity(LawanModul.AmbangLandmark(4, t)), "tidak ada landmark ke-4 dalam jadwal");
                Assert.AreEqual(0, LawanModul.TahapWaktu(0.0, t), "mulai dari tahap 0");
                Assert.AreEqual(0, LawanModul.TahapWaktu(LawanModul.AmbangLandmark(1, t) - 0.01, t));
                Assert.AreEqual(1, LawanModul.TahapWaktu(LawanModul.AmbangLandmark(1, t), t));
                Assert.AreEqual(2, LawanModul.TahapWaktu(LawanModul.AmbangLandmark(2, t), t));
                Assert.AreEqual(3, LawanModul.TahapWaktu(LawanModul.AmbangLandmark(3, t), t));
                Assert.AreEqual(3, LawanModul.TahapWaktu(100000.0, t), "tahap paling tinggi 3");
            }
            // Prioritas: ekonomi, militer, lalu reaktor; semuanya landmark yang ada.
            CollectionAssert.AreEqual(new[] { "alun_alun", "pabrik_baja", "reaktor" }, LawanModul.JadwalLandmark);
            foreach (var jenis in LawanModul.JadwalLandmark) Assert.IsTrue(Data.Bangunan[jenis].Landmark);
            // Riset berat menunggu tahapnya (kurva lama: riset zaman 2 dari tahap 1, zaman 3 dari tahap 2, nuklir dari tahap 3).
            Assert.AreEqual(0, LawanModul.TahapRiset("irigasi"));
            Assert.AreEqual(0, LawanModul.TahapRiset("latihan"));
            foreach (var r in new[] { "baja", "beton", "medis" }) Assert.AreEqual(1, LawanModul.TahapRiset(r));
            foreach (var r in new[] { "kilang", "prefab" }) Assert.AreEqual(2, LawanModul.TahapRiset(r));
            Assert.AreEqual(3, LawanModul.TahapRiset("nuklir"));
            foreach (var kunci in Data.Riset.Kunci) Assert.GreaterOrEqual(LawanModul.TahapRiset(kunci), 0);
        }
        [Test]
        public void RumusLawanTakPernahNegatifAtauNolSampaiTingkat7DanKoalisi6()
        {
            for (int t = 0; t <= 7; t++)
            {
                for (int ke = 1; ke <= 3; ke++)
                    Assert.Greater(LawanModul.AmbangLandmark(ke, t), 0.0, "ambang landmark " + ke + " tingkat " + t);
                Assert.Less(LawanModul.AmbangLandmark(1, t), LawanModul.AmbangLandmark(2, t), "landmark 1 sebelum landmark 2");
                Assert.Less(LawanModul.AmbangLandmark(2, t), LawanModul.AmbangLandmark(3, t), "landmark 2 sebelum landmark 3");
                for (int k = 0; k <= LawanModul.BatasKoalisi; k++)
                {
                    Assert.GreaterOrEqual(LawanModul.SeranganPertama(t, k), LawanModul.SeranganMin, "serangan pertama t" + t + " k" + k);
                    Assert.GreaterOrEqual(LawanModul.SelangGelombangUntuk(t, k), LawanModul.SelangGelombangMin, "selang t" + t + " k" + k);
                    Assert.Less(LawanModul.SelangGelombangUntuk(t, k), 200.0);
                    int ukuran = LawanModul.UkuranGelombangUntuk(t, 0, k);
                    Assert.GreaterOrEqual(ukuran, 3);
                    Assert.LessOrEqual(ukuran, LawanModul.BatasGelombang);
                    Assert.LessOrEqual(Math.Min(LawanModul.BatasBonusPasokan, 0.3 * t + 0.4 * k), LawanModul.BatasBonusPasokan);
                }
            }
            // Kesulitan tidak menurun bila tingkat naik (koalisi tetap).
            for (int t = 1; t <= 7; t++)
                Assert.LessOrEqual(LawanModul.SelangGelombangUntuk(t, 2), LawanModul.SelangGelombangUntuk(t - 1, 2));
        }

        [Test]
        public void DaftarSekutuMendahulukanTetanggaSasaranLaluWilayahPemain()
        {
            foreach (var sasaran in new[] { "tuban", "surabaya", "banyuwangi", "mojokerto" })
            {
                var dikuasai = DaerahUji.Rantai(9, kecuali: sasaran);
                var sekutu = LawanModul.DaftarSekutu(sasaran, dikuasai);
                CollectionAssert.AllItemsAreUnique(sekutu);
                bool lewatTetanggaSasaran = false;
                foreach (var k in sekutu)
                {
                    Assert.AreNotEqual(sasaran, k);
                    CollectionAssert.DoesNotContain(dikuasai, k, "sekutu bukan daerah pemain");
                    bool tetanggaSasaran = Data.Daerah[sasaran].Tetangga.Contains(k);
                    bool tetanggaPemain = false;
                    foreach (var m in dikuasai) if (Data.Daerah[m].Tetangga.Contains(k)) tetanggaPemain = true;
                    Assert.IsTrue(tetanggaSasaran || tetanggaPemain, sasaran + ": " + k + " bertetangga dengan sasaran atau wilayah pemain");
                    if (!tetanggaSasaran) lewatTetanggaSasaran = true;
                    else Assert.IsFalse(lewatTetanggaSasaran, sasaran + ": tetangga sasaran didahulukan");
                }
            }
        }

        // ------------------------------------------------------------------ penyambung dan validasi

        private static DataDaerah D(string kunci, string jenis = "", float nilai = 0f) => new DataDaerah
        {
            Kunci = kunci, Nama = kunci, Komoditas = "", Cerita = "", Bonus = new Dictionary<string, float>(), Warna = Color.white,
            Minyak = 0, Bekal = new Dictionary<string, int>(), Khas = new DataKhas { Nama = "", Info = "", Jenis = jenis, Nilai = nilai },
        };

        private static Dictionary<string, string[]> G(params (string, string[])[] isi)
        {
            var d = new Dictionary<string, string[]>();
            foreach (var (k, v) in isi) d[k] = v;
            return d;
        }

        [Test]
        public void PenyambungMenghitungTetanggaSimetrisTingkatSyaratDanUrutan()
        {
            // a - lamongan - ... : rantai lamongan, a, b, mojokerto, c (c kantong: hanya lewat bos). Daftar sengaja tidak simetris dan tidak berurutan.
            var isi = new List<DataDaerah> { D("b"), D("a"), D("c"), D("mojokerto"), D("lamongan") };
            var graf = G(("lamongan", new[] { "a" }), ("a", new[] { "b" }), ("b", new[] { "mojokerto" }), ("mojokerto", new[] { "c" }), ("c", new string[0]));
            var kat = PenyambungDaerah.Sambung(isi, graf);
            CollectionAssert.AreEqual(new[] { "lamongan", "b", "a", "c", "mojokerto" }, new List<string>(kat.Kunci), "awal dulu, sisanya menurut urutan isi");
            CollectionAssert.AreEquivalent(new[] { "lamongan", "b" }, kat["a"].Tetangga, "simetris");
            Assert.AreEqual(0, kat["lamongan"].Tingkat);
            Assert.AreEqual(1, kat["a"].Tingkat);
            Assert.AreEqual(2, kat["b"].Tingkat);
            Assert.AreEqual(7, kat["mojokerto"].Tingkat, "bos selalu 7");
            Assert.AreEqual(4, kat["c"].Tingkat, "jarak lewat bos tetap dihitung");
            CollectionAssert.AreEquivalent(new[] { "lamongan", "a", "b" }, kat["mojokerto"].Syarat, "kantong c tidak jadi syarat");
            Assert.IsFalse(kat["a"].PunyaSyarat);
        }

        [Test]
        public void PenyambungMenjepitTingkatDiEnamDanMenimpaIsianLama()
        {
            var isi = new List<DataDaerah> { D("lamongan"), D("mojokerto") };
            var graf = G(("lamongan", new[] { "mojokerto", "n1" }), ("mojokerto", new string[0]));
            var nama = new List<string> { "n1" };
            for (int i = 2; i <= 8; i++)
            {
                nama.Add("n" + i);
                graf["n" + (i - 1)] = new[] { "n" + i };
            }
            graf["n8"] = new string[0];
            graf["n1"] = new[] { "n2" };
            foreach (var n in nama) isi.Add(D(n));
            isi[0].Tingkat = 99;
            isi[0].Syarat = new[] { "n1" };
            isi[0].Tetangga = new[] { "n8" };
            var kat = PenyambungDaerah.Sambung(isi, graf);
            Assert.AreEqual(0, kat["lamongan"].Tingkat, "Tingkat dari entri ditimpa");
            Assert.AreEqual(0, kat["lamongan"].Syarat.Count, "Syarat dari entri ditimpa");
            CollectionAssert.DoesNotContain(kat["lamongan"].Tetangga, "n8", "Tetangga dari entri ditimpa");
            Assert.AreEqual(5, kat["n5"].Tingkat);
            Assert.AreEqual(6, kat["n6"].Tingkat);
            Assert.AreEqual(6, kat["n7"].Tingkat, "dijepit");
            Assert.AreEqual(6, kat["n8"].Tingkat, "dijepit");
        }

        private static void HarusMelempar(Action a, string bagianPesan)
        {
            var e = Assert.Throws<InvalidOperationException>(() => a());
            StringAssert.Contains(bagianPesan, e.Message);
        }

        [Test]
        public void PenyambungMelemparInvalidOperationDenganPesanJelas()
        {
            var dasar = G(("lamongan", new[] { "mojokerto" }), ("mojokerto", new[] { "lamongan" }));
            Func<List<DataDaerah>> isi = () => new List<DataDaerah> { D("lamongan"), D("mojokerto") };
            Assert.DoesNotThrow(() => PenyambungDaerah.Sambung(isi(), dasar));

            HarusMelempar(() => PenyambungDaerah.Sambung(isi(), G(("lamongan", new[] { "atlantis" }), ("mojokerto", new[] { "lamongan" }))), "atlantis");
            HarusMelempar(() => PenyambungDaerah.Sambung(isi(), G(("lamongan", new[] { "mojokerto" }), ("mojokerto", new string[0]), ("hantu", new string[0]))), "hantu");
            HarusMelempar(() => PenyambungDaerah.Sambung(isi(), G(("lamongan", new[] { "mojokerto" }))), "mojokerto");
            HarusMelempar(() => PenyambungDaerah.Sambung(isi(), G(("lamongan", new[] { "lamongan", "mojokerto" }), ("mojokerto", new string[0]))), "dirinya");
            HarusMelempar(() => PenyambungDaerah.Sambung(new List<DataDaerah> { D("lamongan"), D("mojokerto"), D("lamongan") }, dasar), "ganda");
            HarusMelempar(() => PenyambungDaerah.Sambung(new List<DataDaerah> { D("lamongan"), D("x") }, G(("lamongan", new[] { "x" }), ("x", new string[0]))), "bos");
            HarusMelempar(() => PenyambungDaerah.Sambung(new List<DataDaerah> { D("x"), D("mojokerto") }, G(("x", new[] { "mojokerto" }), ("mojokerto", new string[0]))), "awal");
            HarusMelempar(() => PenyambungDaerah.Sambung(new List<DataDaerah>(), dasar), "kosong");
        }

        [Test]
        public void PenyambungMenolakGrafTakTerhubungDanMenyebutDaerahTakTerjangkau()
        {
            var isi = new List<DataDaerah> { D("lamongan"), D("mojokerto"), D("pulau1"), D("pulau2") };
            var graf = G(("lamongan", new[] { "mojokerto" }), ("mojokerto", new string[0]), ("pulau1", new[] { "pulau2" }), ("pulau2", new string[0]));
            var e = Assert.Throws<InvalidOperationException>(() => PenyambungDaerah.Sambung(isi, graf));
            StringAssert.Contains("tidak terhubung", e.Message);
            StringAssert.Contains("pulau1", e.Message);
            StringAssert.Contains("pulau2", e.Message);
        }

        [Test]
        public void PenyambungMenolakCiriKhasTakSah()
        {
            var graf = G(("lamongan", new[] { "mojokerto" }), ("mojokerto", new string[0]));
            HarusMelempar(() => PenyambungDaerah.Sambung(new List<DataDaerah> { D("lamongan", "sihir", 1f), D("mojokerto") }, graf), "sihir");
            HarusMelempar(() => PenyambungDaerah.Sambung(new List<DataDaerah> { D("lamongan", "pangan", 0f), D("mojokerto") }, graf), "Nilai");
            HarusMelempar(() => PenyambungDaerah.Sambung(new List<DataDaerah> { D("lamongan", "pulih", -1f), D("mojokerto") }, graf), "Nilai");
            var tanpaKhas = D("lamongan");
            tanpaKhas.Khas = null;
            HarusMelempar(() => PenyambungDaerah.Sambung(new List<DataDaerah> { tanpaKhas, D("mojokerto") }, graf), "ciri khas");
            foreach (var jenis in PenyambungDaerah.JenisKhas)
                Assert.DoesNotThrow(() => PenyambungDaerah.Sambung(new List<DataDaerah> { D("lamongan", jenis, 1f), D("mojokerto") }, G(("lamongan", new[] { "mojokerto" }), ("mojokerto", new string[0]))), jenis);
        }

        // ------------------------------------------------------------------ ciri khas menurut Jenis

        private const string X1 = "kota_batu", X2 = "kota_blitar", X3 = "kota_kediri";

        private void AturKhas(string daerah, string jenis, float nilai)
        {
            var k = Data.Daerah[daerah].Khas;
            _khasAsli.Add((k, k.Jenis, k.Nilai));
            k.Jenis = jenis;
            k.Nilai = nilai;
        }

        private static void Maju(ModulPeradaban per, float detik)
        {
            int n = Mathf.RoundToInt(detik * 60f);
            for (int i = 0; i < n; i++) per.Langkah(1f / 60f);
        }

        private int Hitung(Tim t, string jenis)
        {
            int n = 0;
            foreach (var u in _p.Dunia.DaftarUnit) if (u.Tim == t && u.Jenis == jenis) n++;
            return n;
        }

        [UnityTest]
        public IEnumerator JenisBahanMenambahLajuPerDetikSesuaiNilai()
        {
            _p = PermainanPeradaban.Mulai(new[] { "lamongan" }, "tuban");
            yield return null;
            var per = _p.Per;
            var saya = _p.Saya;
            AturKhas(X1, "kayu", 1.5f);
            AturKhas(X2, "batu", 0.75f);
            AturKhas(X3, "emas", 0.5f);
            int kayu0 = saya.Stok["kayu"], batu0 = saya.Stok["batu"], emas0 = saya.Stok["emas"];
            Maju(per, 20f);
            int dKayu = saya.Stok["kayu"] - kayu0, dBatu = saya.Stok["batu"] - batu0, dEmas = saya.Stok["emas"] - emas0;
            foreach (var x in new[] { X1, X2, X3 }) per.BeriTeknologi(saya, "khas_" + x);
            kayu0 = saya.Stok["kayu"]; batu0 = saya.Stok["batu"]; emas0 = saya.Stok["emas"];
            Maju(per, 20f);
            Assert.AreEqual(dKayu + 30, saya.Stok["kayu"] - kayu0, 1, "kayu 1,5 per detik");
            Assert.AreEqual(dBatu + 15, saya.Stok["batu"] - batu0, 1, "batu 0,75 per detik");
            Assert.AreEqual(dEmas + 10, saya.Stok["emas"] - emas0, 1, "emas 0,5 per detik");
        }

        [UnityTest]
        public IEnumerator JenisBahanDariBanyakDaerahDijumlahkanSampaiBatas()
        {
            _p = PermainanPeradaban.Mulai(new[] { "lamongan" }, "tuban");
            yield return null;
            var per = _p.Per;
            var saya = _p.Saya;
            AturKhas(X1, "kayu", 1.5f);
            AturKhas(X2, "kayu", 1.0f);
            per.BeriTeknologi(saya, "khas_" + X1);
            per.BeriTeknologi(saya, "khas_" + X2);
            Assert.AreEqual(2.5f, per.JumlahNilaiKhas(saya, "kayu"), 1e-5f);
            int k0 = saya.Stok["kayu"];
            Maju(per, 10f);
            Assert.AreEqual(25, saya.Stok["kayu"] - k0, 1, "1,5 + 1,0 dijumlahkan");
            AturKhas(X3, "kayu", 4f);
            per.BeriTeknologi(saya, "khas_" + X3);
            k0 = saya.Stok["kayu"];
            Maju(per, 10f);
            Assert.AreEqual(ModulPeradaban.BatasLajuKhas * 10f, saya.Stok["kayu"] - k0, 1, "dibatasi " + ModulPeradaban.BatasLajuKhas + " per detik");
        }

        [UnityTest]
        public IEnumerator JenisKosongDanTeknologiTakDikenalTidakMengubahApaPun()
        {
            _p = PermainanPeradaban.Mulai(new[] { "lamongan" }, "tuban");
            yield return null;
            var per = _p.Per;
            var saya = _p.Saya;
            AturKhas(X1, "", 0f);
            int kayu0 = saya.Stok["kayu"];
            Assert.DoesNotThrow(() => per.BeriTeknologi(saya, "khas_" + X1));
            Assert.DoesNotThrow(() => per.BeriTeknologi(saya, "khas_atlantis"));
            Maju(per, 10f);
            Assert.AreEqual(kayu0, saya.Stok["kayu"], "tanpa jenis: hanya teks");
            Assert.IsTrue(saya.Teknologi.Contains("khas_" + X1));
        }

        [UnityTest]
        public IEnumerator JenisPulihMemulihkanUnitTimDanDijumlahkanDenganBatas()
        {
            _p = PermainanPeradaban.Mulai(new[] { "lamongan" }, "tuban");
            yield return null;
            var per = _p.Per;
            var lawan = _p.Lawan;
            AturKhas(X1, "pulih", 1.5f);
            AturKhas(X2, "pulih", 3f);
            var u = _p.Dunia.BuatUnit("prajurit", lawan, new Vector3(-40f, 0f, -10f));
            var kawan = _p.Dunia.BuatUnit("prajurit", _p.Saya, new Vector3(40f, 0f, 30f));
            u.Hp = 10f;
            kawan.Hp = 10f;
            per.BeriTeknologi(lawan, "khas_" + X1);
            Maju(per, 10f);
            Assert.AreEqual(25f, u.Hp, 0.3f, "1,5 hp per detik");
            Assert.AreEqual(10f, kawan.Hp, 0.01f, "tim lain tidak ikut pulih");
            per.BeriTeknologi(lawan, "khas_" + X2);
            Assert.AreEqual(4.5f, per.JumlahNilaiKhas(lawan, "pulih"), 1e-5f);
            u.Hp = 10f;
            Maju(per, 5f);
            Assert.AreEqual(10f + ModulPeradaban.BatasPulihKhas * 5f, u.Hp, 0.3f, "1,5 + 3 dibatasi " + ModulPeradaban.BatasPulihKhas + " per detik");
        }

        [UnityTest]
        public IEnumerator JenisAmukMenguatkanSeranganSekaliWalauBanyakDaerah()
        {
            _p = PermainanPeradaban.Mulai(new[] { "lamongan" }, "tuban");
            yield return null;
            var per = _p.Per;
            var saya = _p.Saya;
            AturKhas(X1, "amuk", 0f);
            AturKhas(X2, "amuk", 0f);
            per.BeriTeknologi(saya, "khas_" + X1);
            float awal = saya.Kali("serang");
            per.Langkah(1f / 60f);
            Assert.AreEqual(awal, saya.Kali("serang"), 1e-5f, "bangunan utuh: belum menguat");
            var balai = _p.BalaiKota(saya);
            balai.Hp = balai.HpMaks * 0.49f;
            per.Langkah(1f / 60f);
            Assert.AreEqual(awal * 1.3f, saya.Kali("serang"), 1e-5f, "serangan naik 30%");
            per.BeriTeknologi(saya, "khas_" + X2);
            Maju(per, 1f);
            Assert.AreEqual(awal * 1.3f, saya.Kali("serang"), 1e-5f, "daerah amuk kedua tidak menumpuk");
        }

        [UnityTest]
        public IEnumerator JenisPasukanMendatangkanDuaPrajuritTangguhTiap90DetikTanpaMenumpuk()
        {
            _p = PermainanPeradaban.Mulai(new[] { "lamongan" }, "tuban");
            yield return null;
            var per = _p.Per;
            var saya = _p.Saya;
            AturKhas(X1, "pasukan", 0f);
            AturKhas(X2, "pasukan", 0f);
            per.BeriTeknologi(saya, "khas_" + X1);
            per.BeriTeknologi(saya, "khas_" + X2);
            int awal = Hitung(saya, "prajurit");
            Maju(per, 89f);
            Assert.AreEqual(awal, Hitung(saya, "prajurit"), "belum 90 detik");
            Maju(per, 2f);
            Assert.AreEqual(awal + 2, Hitung(saya, "prajurit"), "dua prajurit, bukan empat, walau dua daerah memilikinya");
            foreach (var u in _p.Dunia.DaftarUnit)
                if (u.Tim == saya && u.Jenis == "prajurit") Assert.AreEqual(Data.Unit["prajurit"].Hp * 1.4f, u.HpMaks, 0.01f);
            Maju(per, 90f);
            Assert.AreEqual(awal + 4, Hitung(saya, "prajurit"), "datang lagi tiap 90 detik");
        }

        [UnityTest]
        public IEnumerator JenisPerkuatMemperkuatUnitLamaDanBaruSekaliSaja()
        {
            _p = PermainanPeradaban.Mulai(new[] { "lamongan" }, "tuban");
            yield return null;
            var per = _p.Per;
            var saya = _p.Saya;
            AturKhas(X1, "perkuat", 0f);
            AturKhas(X2, "perkuat", 0f);
            var lama = _p.Dunia.BuatUnit("warga", saya, new Vector3(-30f, 0f, 30f));
            float hp0 = lama.HpMaks, laju0 = lama.LajuMaks;
            per.BeriTeknologi(saya, "khas_" + X1);
            Assert.AreEqual(hp0 * 1.15f, lama.HpMaks, 1e-3f, "unit yang sudah ada ikut diperkuat");
            Assert.AreEqual(laju0 * 1.2f, lama.LajuMaks, 1e-3f);
            per.BeriTeknologi(saya, "khas_" + X2);
            Assert.AreEqual(hp0 * 1.15f, lama.HpMaks, 1e-3f, "daerah perkuat kedua tidak menumpuk");
            var baru = _p.Dunia.BuatUnit("warga", saya, new Vector3(-28f, 0f, 30f));
            Assert.AreEqual(Data.Unit["warga"].Hp * 1.15f, baru.HpMaks, 1e-3f, "unit baru diperkuat sekali");
            Assert.AreEqual(Data.Unit["warga"].Laju * 1.2f, baru.LajuMaks, 1e-3f);
        }
    }
}
