using System.Collections;
using System.Collections.Generic;
using System.IO;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace AsSiyadah.Tests
{
    /// <summary>Padanan uji/uji_peradaban.gd bagian kampanye (_uji_kampanye) ditambah simpan progres, UI peta, dan alur kampanye-pertempuran-kampanye.</summary>
    public class UjiKampanye
    {
        private string _berkas;
        private GameObject _akar;

        [SetUp]
        public void Siapkan()
        {
            Sesi.Setel();
            _berkas = Path.Combine(Application.temporaryCachePath, "uji_kampanye_" + System.Guid.NewGuid().ToString("N") + ".json");
            ProgresKampanye.Berkas = _berkas;   // jangan sentuh progres asli
        }

        [TearDown]
        public void Bersihkan()
        {
            if (_akar != null) Object.Destroy(_akar);
            foreach (var pemicu in Object.FindObjectsByType<PemicuKampanye>()) Object.Destroy(pemicu.gameObject);
            ProgresKampanye.Berkas = null;
            if (File.Exists(_berkas)) File.Delete(_berkas);
            Sesi.Setel();
            Time.captureFramerate = 0;
        }

        private PetaKampanye BangunPeta(out RectTransform ui)
        {
            _akar = new GameObject("AkarUji");
            ui = UiBantu.BuatKanvas(_akar.transform, out _);
            var peta = new PetaKampanye { KePertempuran = () => { } };
            peta.Bangun(_akar.transform, ui);
            return peta;
        }

        // ------------------------------------------------------------------ aturan

        [Test]
        public void TetanggaBisaDiserangDaerahSendiriTidakDanMojokertoTerkunci()
        {
            Sesi.Dikuasai = new List<string> { "lamongan" };
            Assert.IsTrue(ProgresKampanye.BisaDiserang("tuban"), "tetangga bisa diserang");
            Assert.IsTrue(ProgresKampanye.BisaDiserang("gresik"));
            Assert.IsFalse(ProgresKampanye.BisaDiserang("lamongan"), "daerah sendiri tidak bisa diserang");
            Assert.IsFalse(ProgresKampanye.BisaDiserang("mojokerto"), "Mojokerto terkunci di awal");
            Assert.IsFalse(ProgresKampanye.BisaDiserang("surabaya"), "belum berbatasan dengan wilayahmu");
            Sesi.Dikuasai = new List<string> { "lamongan", "tuban", "gresik", "bojonegoro" };
            Assert.IsFalse(ProgresKampanye.BisaDiserang("mojokerto"), "empat daerah belum cukup");
            // Semua daerah lain (syarat bos) dikuasai: bos terbuka.
            var semua = new List<string>(Data.Daerah["mojokerto"].Syarat);
            Sesi.Dikuasai = semua;
            Assert.IsTrue(ProgresKampanye.BisaDiserang("mojokerto"), "Mojokerto terbuka setelah semua syarat dikuasai");
            semua.Remove("tuban");
            Assert.IsFalse(ProgresKampanye.BisaDiserang("mojokerto"), "kurang satu syarat: tetap terkunci");
        }

        [Test]
        public void HarusBerbatasanDenganWilayahYangDikuasai()
        {
            // Tetangga langsung Lamongan selalu bisa diserang selama ia dikuasai (kecuali bos terkunci); daerah jauh hanya bila berbatasan.
            Sesi.Dikuasai = new List<string> { "lamongan", "tuban" };
            Assert.IsTrue(ProgresKampanye.BisaDiserang("bojonegoro"));
            foreach (var kunci in Data.Daerah.Kunci)
            {
                bool tetangga = false;
                foreach (var milik in Sesi.Dikuasai)
                    foreach (var t in Data.Daerah[milik].Tetangga) if (t == kunci) tetangga = true;
                if (Sesi.Dikuasai.Contains(kunci) || Data.Daerah[kunci].PunyaSyarat) continue;
                Assert.AreEqual(tetangga, ProgresKampanye.BisaDiserang(kunci), kunci);
            }
        }

        [Test]
        public void SemuaDaerahTetanggaBerbatasanDiPeta()
        {
            foreach (var kunci in Data.Daerah.Kunci)
                foreach (var t in Data.Daerah[kunci].Tetangga)
                {
                    int sama = 0;
                    foreach (var s in GeometriPeta.Batas[kunci]) if (System.Array.IndexOf(GeometriPeta.Batas[t], s) >= 0) sama++;
                    Assert.GreaterOrEqual(sama, 2, kunci + " dan " + t + " berbatasan di peta");
                }
        }

        [Test]
        public void EnamDaerahBisaDiklikDiRuangPeta()
        {
            var ruang = new Vector2(1600f - GeometriPeta.LebarPanel, 900f);   // kanvas 1600x900 dikurangi panel
            var kena = new HashSet<string>();
            for (int x = 0; x < (int)ruang.x; x += 10)
                for (int y = 0; y < (int)ruang.y; y += 10)
                    kena.Add(GeometriPeta.DaerahDi(new Vector2(x, y), ruang));
            Assert.AreEqual(Data.Daerah.Jumlah + 1, kena.Count, "enam daerah dan area kosong");
            foreach (var kunci in Data.Daerah.Kunci) Assert.IsTrue(kena.Contains(kunci), kunci);
            Assert.IsTrue(kena.Contains(""));
        }

        [Test]
        public void PetaTetapUtuhDiLayarUltraLebarDanLayarTinggi()
        {
            // Kanvas Expand 21:9 (3440x1440): ruang peta = 3440 - 440 lebar, skala mengikuti tinggi, peta di tengah.
            foreach (var ruang in new[] { new Vector2(3440f - 440f, 1440f), new Vector2(5120f - 440f, 1440f), new Vector2(1600f - 440f, 900f), new Vector2(1200f, 1200f) })
            {
                GeometriPeta.Transformasi(ruang, out float skala, out Vector2 geser);
                Assert.Greater(skala, 0f);
                Assert.GreaterOrEqual(geser.x, -0.001f);
                Assert.GreaterOrEqual(geser.y, -0.001f);
                Assert.LessOrEqual(GeometriPeta.UkuranPeta.x * skala + 2f * geser.x, ruang.x + 0.01f, "lebar peta muat");
                Assert.LessOrEqual(GeometriPeta.UkuranPeta.y * skala + 2f * geser.y, ruang.y + 0.01f, "tinggi peta muat");
                // Titik pusat daerah di layar tetap jatuh ke daerah yang benar.
                foreach (var kunci in Data.Daerah.Kunci)
                {
                    var layar = geser + GeometriPeta.Pusat(kunci) * skala;
                    Assert.AreEqual(kunci, GeometriPeta.DaerahDi(layar, ruang), "pusat " + kunci + " di ruang " + ruang);
                }
            }
        }

        [Test]
        public void IsianPoligonMenutupLuasPoligonTepat()
        {
            foreach (var kv in GeometriPeta.Poligon)
            {
                var poli = kv.Value;
                var tri = GeometriPeta.Segitiga[kv.Key];
                Assert.AreEqual((poli.Length - 2) * 3, tri.Length, kv.Key + ": n-2 segitiga");
                float luasPoli = 0f, luasTri = 0f;
                for (int i = 0; i < poli.Length; i++)
                {
                    var a = poli[i]; var b = poli[(i + 1) % poli.Length];
                    luasPoli += a.x * b.y - b.x * a.y;
                }
                for (int i = 0; i < tri.Length; i += 3)
                {
                    var a = poli[tri[i]]; var b = poli[tri[i + 1]]; var c = poli[tri[i + 2]];
                    luasTri += Mathf.Abs((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x));
                }
                Assert.AreEqual(Mathf.Abs(luasPoli), luasTri, Mathf.Abs(luasPoli) * 1e-3f, kv.Key + ": luas isian = luas poligon");
            }
        }

        [Test]
        public void BatasBersamaIdentikDanPoligonTetapSamaTiapDijalankan()
        {
            // Liku garis batas dihitung dari pasangan titiknya: dua daerah yang berbagi batas memakai titik yang sama.
            var tuban = GeometriPeta.BuatPoligon(GeometriPeta.Batas["tuban"]);
            var ulang = GeometriPeta.BuatPoligon(GeometriPeta.Batas["tuban"]);
            CollectionAssert.AreEqual(tuban, ulang);
            var lamongan = GeometriPeta.Poligon["lamongan"];
            int sama = 0;
            foreach (var p in GeometriPeta.Poligon["tuban"])
                foreach (var q in lamongan)
                    if ((p - q).sqrMagnitude < 1e-6f) sama++;
            Assert.GreaterOrEqual(sama, 9, "batas Tuban-Lamongan (garis b-e) berbagi 9 titik");
        }

        // ------------------------------------------------------------------ simpan dan muat

        [Test]
        public void SimpanLaluMuatMengembalikanDaerahDikuasai()
        {
            Sesi.Dikuasai = new List<string> { "lamongan", "jombang", "gresik" };
            ProgresKampanye.Simpan();
            Assert.IsTrue(File.Exists(_berkas));
            StringAssert.Contains("jombang", File.ReadAllText(_berkas));
            Sesi.Dikuasai = new List<string> { "lamongan" };
            ProgresKampanye.Muat();
            CollectionAssert.AreEqual(new[] { "lamongan", "jombang", "gresik" }, Sesi.Dikuasai);
        }

        [Test]
        public void MuatMengabaikanBerkasHilangRusakDanNamaTakDikenal()
        {
            Sesi.Dikuasai = new List<string> { "lamongan", "tuban" };
            ProgresKampanye.Muat();   // tidak ada berkas
            CollectionAssert.AreEqual(new[] { "lamongan", "tuban" }, Sesi.Dikuasai, "tanpa berkas progres dibiarkan");

            File.WriteAllText(_berkas, "bukan json {{{");
            ProgresKampanye.Muat();
            CollectionAssert.AreEqual(new[] { "lamongan", "tuban" }, Sesi.Dikuasai, "berkas rusak diabaikan");

            File.WriteAllText(_berkas, "{\"lain\": 3}");
            ProgresKampanye.Muat();
            CollectionAssert.AreEqual(new[] { "lamongan", "tuban" }, Sesi.Dikuasai, "tanpa kunci dikuasai diabaikan");

            File.WriteAllText(_berkas, "{\"dikuasai\":[\"gresik\",\"atlantis\",\"gresik\",\"lamongan\",\"jombang\"]}");
            ProgresKampanye.Muat();
            CollectionAssert.AreEqual(new[] { "lamongan", "gresik", "jombang" }, Sesi.Dikuasai, "lamongan selalu pertama, tak dikenal dan ganda dibuang");

            File.WriteAllText(_berkas, "{\"dikuasai\":[]}");
            ProgresKampanye.Muat();
            CollectionAssert.AreEqual(new[] { "lamongan" }, Sesi.Dikuasai, "daftar kosong tetap punya Lamongan");
        }

        [Test]
        public void RebutMenyimpanDanMulaiUlangMenghapusProgres()
        {
            Sesi.Dikuasai = new List<string> { "lamongan" };
            ProgresKampanye.Rebut("tuban");
            ProgresKampanye.Rebut("tuban");
            ProgresKampanye.Rebut("atlantis");
            CollectionAssert.AreEqual(new[] { "lamongan", "tuban" }, Sesi.Dikuasai);
            Sesi.Dikuasai = new List<string> { "lamongan" };
            ProgresKampanye.Muat();
            CollectionAssert.AreEqual(new[] { "lamongan", "tuban" }, Sesi.Dikuasai, "tersimpan");
            ProgresKampanye.MulaiUlang();
            CollectionAssert.AreEqual(new[] { "lamongan" }, Sesi.Dikuasai);
            Sesi.Dikuasai = new List<string> { "lamongan", "gresik" };
            ProgresKampanye.Muat();
            CollectionAssert.AreEqual(new[] { "lamongan" }, Sesi.Dikuasai, "berkas ikut dihapus ke awal");
        }

        [Test]
        public void SimpanKeLokasiTakBisaDitulisHanyaPeringatan()
        {
            ProgresKampanye.Berkas = Path.Combine(_berkas, "tidak", "bisa.json");   // folder induknya adalah berkas biasa
            File.WriteAllText(_berkas, "x");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Progres tidak bisa disimpan"));
            Assert.DoesNotThrow(ProgresKampanye.Simpan);
        }

        [Test]
        public void TeksBonusDanPersenSamaDenganGodot()
        {
            Assert.AreEqual("+25%", ProgresKampanye.Persen(1.25f));
            Assert.AreEqual("-20%", ProgresKampanye.Persen(0.8f));
            Assert.AreEqual("-15%", ProgresKampanye.Persen(0.85f));
            Assert.AreEqual("+100%", ProgresKampanye.Persen(2f));
            Assert.AreEqual("laju latih +25%", ProgresKampanye.TeksBonus(Data.Daerah["lamongan"].Bonus));
            Assert.AreEqual("biaya minyak -25%", ProgresKampanye.TeksBonus(Data.Daerah["jombang"].Bonus));
            Assert.AreEqual("darah bangunan +30%", ProgresKampanye.TeksBonus(Data.Daerah["gresik"].Bonus));
        }

        // ------------------------------------------------------------------ layar kampanye

        [UnityTest]
        public IEnumerator LayarMenyusunPetaPanelDanMemilihDaerahPertamaYangBisaDiserang()
        {
            var peta = BangunPeta(out var ui);
            yield return null;
            Assert.IsNotNull(ui.Find("PetaDaerah"));
            Assert.IsNotNull(ui.Find("PanelDaerah"));
            string awal = ProgresKampanye.DaerahTerdekat();
            Assert.AreEqual(awal, peta.DaerahPilihan, "daerah terdekat dari Lamongan yang bisa diserang");
            Assert.AreEqual(1, Data.Daerah[awal].Tingkat);
            Assert.IsTrue(ProgresKampanye.BisaDiserang(awal));
            Assert.AreEqual(Data.Daerah[awal].Nama, peta.TeksNama.text);
            Assert.AreEqual("Jawa Timur: 1 dari 38 daerah", peta.TeksJudul.text);
            peta.Pilih("tuban");
            var d = Data.Daerah["tuban"];
            var rincian = peta.TeksRincian.text;
            StringAssert.Contains("Komoditas: " + d.Komoditas, rincian);
            StringAssert.Contains("Bonus komoditas: " + ProgresKampanye.TeksBonus(d.Bonus), rincian);
            StringAssert.Contains("Kisah: " + d.Cerita, rincian);
            StringAssert.Contains("Ciri khas: " + d.Khas.Nama + ". " + d.Khas.Info, rincian);
            if (d.Bekal.Count > 0) StringAssert.Contains("Bekal bila dikuasai: ", rincian);
            StringAssert.Contains("Tingkat lawan: 1 dari 7", rincian);
            StringAssert.Contains("Bertetangga: ", rincian);
            StringAssert.Contains("Lamongan (milikmu)", rincian);
            StringAssert.Contains("Bojonegoro (serang)", rincian);
            StringAssert.Contains("Status: bisa diserang", rincian);
            Assert.IsTrue(peta.TombolSerang.interactable);
            Assert.AreEqual("tuban", peta.GambarDaerah.DaerahPilihan);
            Assert.AreEqual(Data.Daerah.Jumlah * 2, peta.GambarDaerah.GetComponentsInChildren<Text>().Length, "nama dan keterangan tiap daerah");
            Assert.IsFalse(peta.Dialog.activeSelf);
            Assert.AreEqual("serang", peta.GambarDaerah.transform.Find("Keadaan_tuban").GetComponent<Text>().text);
            Assert.AreEqual("milikmu", peta.GambarDaerah.transform.Find("Keadaan_lamongan").GetComponent<Text>().text);
            Assert.AreEqual("terkunci", peta.GambarDaerah.transform.Find("Keadaan_mojokerto").GetComponent<Text>().text);
        }

        [UnityTest]
        public IEnumerator MemilihDaerahTerkunciDanMilikSendiriMematikanTombolSerang()
        {
            var peta = BangunPeta(out _);
            yield return null;
            peta.Pilih("mojokerto");
            StringAssert.Contains("Status: terkunci. Kuasai dulu semua daerah lain di Jawa Timur.", peta.TeksRincian.text);
            Assert.IsFalse(peta.TombolSerang.interactable);
            peta.Pilih("jombang");
            StringAssert.Contains("Status: bisa diserang", peta.TeksRincian.text);
            StringAssert.Contains("Tingkat lawan: 1 dari 7", peta.TeksRincian.text);
            Assert.IsTrue(peta.TombolSerang.interactable, "Lamongan berbatasan dengan Jombang");
            peta.Pilih("lamongan");
            StringAssert.Contains("Status: sudah dikuasai", peta.TeksRincian.text);
            Assert.IsFalse(peta.TombolSerang.interactable);
            StringAssert.DoesNotContain("Bekal", peta.TeksRincian.text, "Lamongan tanpa bekal");
            peta.Pilih("gresik");
            Assert.IsTrue(peta.TombolSerang.interactable);
        }

        [UnityTest]
        public IEnumerator RincianPanjangDiareaGulirTerpotongDanTidakMenimpaTombol()
        {
            var peta = BangunPeta(out _);
            yield return null;
            Assert.IsNotNull(peta.GulirRincian, "rincian ada di area gulir");
            Assert.AreSame(peta.TeksRincian.rectTransform, peta.GulirRincian.content);
            Assert.IsNotNull(peta.GulirRincian.GetComponent<RectMask2D>(), "isi dipotong di area gulir, tidak menimpa tombol");
            Assert.IsTrue(peta.GulirRincian.vertical && !peta.GulirRincian.horizontal);
            Assert.IsNotNull(peta.TeksRincian.GetComponent<ContentSizeFitter>(), "tinggi teks mengikuti isi");
            // Daerah dengan tetangga terbanyak: rincian paling panjang; harus tetap terbaca (bisa digulir ke bawah).
            string terpadat = "lamongan";
            foreach (var kv in Data.Daerah) if (kv.Value.Tetangga.Count > Data.Daerah[terpadat].Tetangga.Count) terpadat = kv.Key;
            peta.Pilih(terpadat);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(peta.TeksRincian.rectTransform);
            float isi = peta.TeksRincian.rectTransform.rect.height;
            float jendela = ((RectTransform)peta.GulirRincian.transform).rect.height;
            Assert.Greater(isi, 0f);
            Assert.Greater(jendela, 100f, "area gulir punya tinggi");
            Assert.AreEqual(0f, peta.TeksRincian.rectTransform.anchoredPosition.y, 0.01f, "rincian baru mulai dari atas");
            if (isi > jendela)
            {
                peta.GulirRincian.verticalNormalizedPosition = 0f;
                Assert.Greater(peta.TeksRincian.rectTransform.anchoredPosition.y, 0f, "bisa digulir ke bawah");
                peta.Pilih("lamongan");
                Assert.AreEqual(0f, peta.TeksRincian.rectTransform.anchoredPosition.y, 0.01f, "pilih daerah lain: kembali ke atas");
            }
            Debug.Log("[UjiKampanye] rincian " + terpadat + ": tinggi isi " + isi + ", jendela " + jendela);
        }

        [UnityTest]
        public IEnumerator SerangMengisiDaerahLawanDanMemulaiPertempuranHanyaBilaBoleh()
        {
            _akar = new GameObject("AkarUji");
            var ui = UiBantu.BuatKanvas(_akar.transform, out _);
            int dipanggil = 0;
            var peta = new PetaKampanye { KePertempuran = () => dipanggil++ };
            peta.Bangun(_akar.transform, ui);
            yield return null;
            peta.Pilih("mojokerto");
            peta.Serang();
            Assert.AreEqual(0, dipanggil, "daerah terkunci tidak bisa diserang");
            Assert.AreEqual("tuban", Sesi.DaerahLawan, "tidak berubah");
            peta.Pilih("gresik");
            peta.TombolSerang.onClick.Invoke();
            Assert.AreEqual(1, dipanggil);
            Assert.AreEqual("gresik", Sesi.DaerahLawan);
        }

        [UnityTest]
        public IEnumerator KlikPetaMemilihDaerahDanSeluruhJatimDikuasaiMengubahJudul()
        {
            var peta = BangunPeta(out _);
            yield return null;
            peta.GambarDaerah.SaatKlik("bojonegoro");
            Assert.AreEqual("bojonegoro", peta.DaerahPilihan);
            Sesi.Dikuasai = new List<string>(Data.Daerah.Kunci);
            peta.Pilih("mojokerto");
            Assert.AreEqual("Seluruh Jawa Timur dikuasai. Babak pertama selesai.", peta.TeksJudul.text);
            Assert.IsFalse(peta.TombolSerang.interactable);
        }

        [UnityTest]
        public IEnumerator MulaiDariAwalMenanyaiLaluMenghapusProgres()
        {
            Sesi.Dikuasai = new List<string> { "lamongan", "tuban", "gresik" };
            ProgresKampanye.Simpan();
            Sesi.Dikuasai = new List<string> { "lamongan" };
            var peta = BangunPeta(out _);   // Bangun memuat progres
            yield return null;
            CollectionAssert.AreEqual(new[] { "lamongan", "tuban", "gresik" }, Sesi.Dikuasai, "progres dimuat saat layar dibuka");
            Assert.AreEqual("Jawa Timur: 3 dari 38 daerah", peta.TeksJudul.text);
            peta.TombolUlang.onClick.Invoke();
            Assert.IsTrue(peta.Dialog.activeSelf, "ada pertanyaan dulu");
            StringAssert.Contains("Hapus progres kampanye dan mulai dari Lamongan saja?", peta.Dialog.GetComponentInChildren<Text>().text);
            CollectionAssert.AreEqual(new[] { "lamongan", "tuban", "gresik" }, Sesi.Dikuasai, "belum dihapus");
            // Batal.
            peta.Dialog.transform.Find("Kotak/Batal").GetComponent<Button>().onClick.Invoke();
            Assert.IsFalse(peta.Dialog.activeSelf);
            Assert.AreEqual(3, Sesi.Dikuasai.Count);
            // Ya.
            peta.TombolUlang.onClick.Invoke();
            peta.Dialog.transform.Find("Kotak/Ya").GetComponent<Button>().onClick.Invoke();
            Assert.IsFalse(peta.Dialog.activeSelf);
            CollectionAssert.AreEqual(new[] { "lamongan" }, Sesi.Dikuasai);
            Assert.AreEqual(ProgresKampanye.DaerahTerdekat(), peta.DaerahPilihan, "daerah terdekat yang bisa diserang");
            Assert.AreEqual("Jawa Timur: 1 dari 38 daerah", peta.TeksJudul.text);
            Sesi.Dikuasai = new List<string> { "lamongan", "gresik" };
            ProgresKampanye.Muat();
            CollectionAssert.AreEqual(new[] { "lamongan" }, Sesi.Dikuasai, "tersimpan ke berkas");
        }

        [UnityTest]
        public IEnumerator PemicuKampanyeMenemukanPenyusunLewatRefleksi()
        {
            var go = new GameObject("PemicuUji");
            go.AddComponent<PemicuKampanye>();
            yield return null;
            Assert.IsNotNull(GameObject.Find("PetaDaerah"), "peta kampanye dibangun oleh penyusun yang ditemukan");
            Assert.IsNull(GameObject.Find("TombolMulai"), "penanda bawaan tidak tampil");
            Assert.IsNotNull(Object.FindAnyObjectByType<GambarPeta>());
            Object.Destroy(go);
        }

        // ------------------------------------------------------------------ alur kampanye -> pertempuran -> kampanye

        [UnityTest, Timeout(600000)]
        public IEnumerator AlurLengkapSerangMenangKembaliKePeta()
        {
            Time.captureFramerate = 60;
            yield return SceneManager.LoadSceneAsync(Sesi.AdeganKampanye);
            yield return PermainanUji.Bingkai(3);
            string sasaran = ProgresKampanye.DaerahTerdekat();   // daerah terpilih awal
            var serang = GameObject.Find("TombolSerang");
            Assert.IsNotNull(serang, "layar kampanye dari adegan Kampanye.unity");
            Assert.IsTrue(serang.GetComponent<Button>().interactable);
            serang.GetComponent<Button>().onClick.Invoke();   // daerah terdekat yang bisa diserang
            yield return null;
            yield return PermainanUji.Bingkai(10);
            Assert.IsNotNull(Utama.Saat, "adegan pertempuran terbangun");
            var dunia = Utama.Saat.Dunia;
            Assert.AreEqual(Data.Daerah[sasaran].Nama, dunia.Musuh.Nama);
            var per = dunia.AmbilModul("peradaban");
            Assert.IsNotNull(per, "modul peradaban ikut terpasang otomatis");
            Assert.IsTrue(dunia.Pemain.Teknologi.Contains("khas_lamongan"));
            Assert.IsTrue(dunia.Musuh.Teknologi.Contains("khas_" + sasaran));
            Assert.IsNotNull(PermainanPeradaban.CariAnak(Utama.Saat.UiAkar, "BarisZaman"));

            dunia.Akhiri(true);
            Assert.Contains(sasaran, Sesi.Dikuasai);
            var kembali = Utama.Saat.UiAkar.Find("TombolKembaliKePeta");
            Assert.IsNotNull(kembali);
            kembali.GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return PermainanUji.Bingkai(3);
            Assert.IsNull(Utama.Saat, "kembali ke adegan kampanye");
            var rincian = GameObject.Find("Rincian").GetComponent<Text>().text;
            Assert.IsNotNull(GameObject.Find("PetaDaerah"));
            Assert.AreEqual("milikmu", GameObject.Find("Keadaan_" + sasaran).GetComponent<Text>().text, sasaran + " kini dikuasai di peta");
            StringAssert.Contains("Status: bisa diserang", rincian, "daerah terpilih berikutnya bisa diserang");
            Assert.IsTrue(File.Exists(_berkas), "progres tersimpan di berkas uji");
        }
    }
}
