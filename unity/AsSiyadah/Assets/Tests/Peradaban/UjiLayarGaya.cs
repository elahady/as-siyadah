using System.Collections;
using System.Collections.Generic;
using AsSiyadah.Dialog;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.TestTools;

namespace AsSiyadah.Tests
{
    /// <summary>Uji komponen gaya futuristik layar kampanye: pelukis bentuk, dialog hasil dan konfirmasi, tombol bergaya, penanda peta.</summary>
    public class UjiLayarGaya
    {
        private GameObject _akar;

        [SetUp]
        public void Siapkan() => Sesi.Setel();

        [TearDown]
        public void Bersihkan()
        {
            if (_akar != null) Object.DestroyImmediate(_akar);
            _akar = null;
            Sesi.Setel();
        }

        private RectTransform Kanvas()
        {
            _akar = new GameObject("AkarUjiGaya");
            return UiBantu.BuatKanvas(_akar.transform, out _);
        }

        // ------------------------------------------------------------------ pelukis

        [Test]
        public void SudutPotongMenghasilkanDelapanTitikDanSiku()
        {
            var r = new Rect(0, 0, 100, 50);
            Assert.AreEqual(8, PelukisUi.SudutPotong(r, 10f).Count);
            Assert.AreEqual(4, PelukisUi.SudutPotong(r, 0f).Count, "tanpa potongan: kotak biasa");
            foreach (var p in PelukisUi.SudutPotong(r, 10f)) Assert.IsTrue(r.Contains(p) || Mathf.Approximately(p.x, r.xMax) || Mathf.Approximately(p.y, r.yMax));
        }

        [Test]
        public void PitaTertutupMemakaiTigaTitikPerSimpulDanEnamSegitigaDelapanPerRuas()
        {
            var vh = new VertexHelper();
            PelukisUi.Pita(vh, new[] { new Vector2(0, 0), new Vector2(10, 0), new Vector2(10, 10), new Vector2(0, 10) }, true, 2f, Color.white, Color.clear);
            Assert.AreEqual(12, vh.currentVertCount);
            Assert.AreEqual(4 * 4 * 3, vh.currentIndexCount, "empat ruas, masing-masing empat segitiga");
            vh.Dispose();
        }

        [Test]
        public void PitaMengabaikanTitikGandaDanGarisTunggal()
        {
            var vh = new VertexHelper();
            PelukisUi.Pita(vh, new[] { new Vector2(0, 0), new Vector2(0, 0) }, false, 2f, Color.white, Color.white);
            Assert.AreEqual(0, vh.currentVertCount, "satu titik tidak membuat garis");
            PelukisUi.Pita(vh, new[] { new Vector2(0, 0), new Vector2(5, 0), new Vector2(5, 0), new Vector2(10, 0) }, false, 2f, Color.white, Color.white);
            Assert.AreEqual(9, vh.currentVertCount, "tiga simpul unik");
            vh.Dispose();
        }

        // ------------------------------------------------------------------ dialog hasil

        private static readonly (string, string)[] Statistik = { ("WAKTU", "24:18"), ("UNIT HILANG", "34 / 218"), ("DAERAH DIKUASAI", "13 / 38") };

        [Test]
        public void DialogHasilMenangMenampilkanJudulStatistikDanMenjalankanTombol()
        {
            var ui = Kanvas();
            int peta = 0, ulang = 0;
            var akar = DialogHasil.Tampilkan(ui, true, Statistik, () => peta++, () => ulang++);
            Assert.AreEqual(DialogHasil.NamaAkar, akar.name);
            Assert.AreEqual("MENANG", akar.Find("Kotak/Judul").GetComponent<Text>().text);
            StringAssert.Contains("MISI SELESAI", akar.Find("Kotak/Subjudul").GetComponent<Text>().text);
            Assert.AreEqual("24:18", akar.Find("Kotak/Tabel/Baris_0/Nilai").GetComponent<Text>().text);
            Assert.AreEqual("DAERAH DIKUASAI", akar.Find("Kotak/Tabel/Baris_2/Label").GetComponent<Text>().text);
            Assert.AreEqual("13 / 38", akar.Find("Kotak/Tabel/Baris_2/Nilai").GetComponent<Text>().text);
            akar.Find("Kotak/KembaliKePeta").GetComponent<Button>().onClick.Invoke();
            akar.Find("Kotak/MainLagi").GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(1, peta);
            Assert.AreEqual(1, ulang);
            Assert.IsTrue(akar.GetComponent<Image>().raycastTarget, "tirai menelan klik");
        }

        [Test]
        public void DialogHasilKalahBerwarnaMerahDanTanpaTirai()
        {
            var ui = Kanvas();
            var akar = DialogHasil.Tampilkan(ui, DialogHasil.Tema.Kalah, "KALAH", "MISI GAGAL", Statistik,
                new[] { new TombolDialog("Ulangi", "Coba lagi", () => { }, true) }, false);
            var judul = akar.Find("Kotak/Judul").GetComponent<Text>();
            Assert.AreEqual("KALAH", judul.text);
            Assert.Greater(judul.color.r, 0.9f);
            Assert.Less(judul.color.g, 0.3f, "judul merah");
            Assert.IsFalse(akar.GetComponent<Image>().raycastTarget, "tanpa tirai klik lolos ke bawah");
            Assert.IsNotNull(akar.Find("Kotak/Ulangi"));
            Assert.AreEqual("[ COBA LAGI ]", akar.Find("Kotak/Ulangi/Teks").GetComponent<Text>().text);
        }

        [Test]
        public void DialogHasilTanpaBarisDanTombolTetapDibangun()
        {
            var ui = Kanvas();
            var akar = DialogHasil.Tampilkan(ui, DialogHasil.Tema.Menang, "MENANG", "", new (string, string)[0], new TombolDialog[0]);
            Assert.IsNotNull(akar.Find("Kotak/Judul"));
        }

        // ------------------------------------------------------------------ konfirmasi

        [Test]
        public void KonfirmasiYaDanBatalMenutupLaluMenjalankanAksi()
        {
            var ui = Kanvas();
            int ya = 0, batal = 0;
            var d = DialogKonfirmasi.Buat(ui, "DialogUji", "SERANG", "Serang daerah ini?", "Serang", "Batal", () => ya++, () => batal++, false);
            Assert.IsTrue(d.Akar.activeSelf);
            Assert.AreEqual("Serang daerah ini?", d.Tanya.text);
            d.Batal.onClick.Invoke();
            Assert.IsFalse(d.Akar.activeSelf);
            Assert.AreEqual(1, batal);
            Assert.AreEqual(0, ya);
            d.Akar.SetActive(true);
            d.Ya.onClick.Invoke();
            Assert.IsFalse(d.Akar.activeSelf);
            Assert.AreEqual(1, ya);
        }

        // ------------------------------------------------------------------ tombol bergaya

        [UnityTest]
        public IEnumerator TombolBergayaMengikutiInteractableDanMeneruskanKlik()
        {
            var ui = Kanvas();
            int klik = 0;
            var b = GayaLayar.Tombol(ui, "TombolUji", "SERANG", 24, GayaLayar.Ragam.Utama);
            b.onClick.AddListener(() => klik++);
            yield return null;
            var bingkai = b.GetComponent<BingkaiSudut>();
            var isiAktif = bingkai.Isi;
            b.interactable = false;
            yield return null;
            yield return null;
            Assert.AreNotEqual(isiAktif, bingkai.Isi, "tombol mati berubah rupa");
            Assert.AreEqual(0f, bingkai.Pendar, "tombol mati tidak berpendar");
            b.interactable = true;
            yield return null;
            Assert.AreEqual(isiAktif, bingkai.Isi);
            b.onClick.Invoke();
            Assert.AreEqual(1, klik);
        }

        // ------------------------------------------------------------------ peta: penanda dan layar

        private GambarPeta BuatGambar(Vector2 ruang, string pilihan)
        {
            var ui = Kanvas();
            var go = new GameObject("PetaUji", typeof(RectTransform));
            go.transform.SetParent(ui, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.sizeDelta = ruang;
            var gambar = go.AddComponent<GambarPeta>();
            gambar.DaerahPilihan = pilihan;
            gambar.BuatLabel();
            return gambar;
        }

        [UnityTest]
        public IEnumerator PetaMemasangPenandaBahayaBidikDanMarkas()
        {
            Sesi.Dikuasai = new List<string> { "lamongan" };
            var gambar = BuatGambar(new Vector2(1160f, 720f), "");
            yield return null;
            gambar.Segarkan();
            Assert.AreEqual("markas", gambar.JenisPenandaDi("lamongan"), "Lamongan: pin markas awal");
            int bahaya = 0;
            foreach (var k in GeometriPeta.Kunci) if (gambar.JenisPenandaDi(k) == "bahaya") bahaya++;
            Assert.Greater(bahaya, 0, "daerah yang bisa diserang atau bos bertanda bahaya");
            Assert.AreEqual("", gambar.JenisPenandaDi("sumenep"), "daerah terkunci biasa tanpa penanda");

            gambar.DaerahPilihan = "lamongan";
            gambar.Segarkan();
            Assert.AreEqual("bidik", gambar.JenisPenandaDi("lamongan"), "daerah terpilih dibidik");
        }

        [UnityTest]
        public IEnumerator SorotanKursorMengubahGambarTanpaMenggeserLabel()
        {
            var gambar = BuatGambar(new Vector2(1160f, 720f), "tuban");
            yield return null;
            Assert.IsTrue(gambar.CobaRectLabel("tuban", out var sebelum));
            gambar.DaerahSorot = "gresik";
            Assert.AreEqual("gresik", gambar.DaerahSorot);
            Assert.IsTrue(gambar.CobaRectLabel("tuban", out var sesudah));
            Assert.AreEqual(sebelum, sesudah);
            gambar.DaerahSorot = null;
            Assert.AreEqual("", gambar.DaerahSorot);
        }

        [UnityTest]
        public IEnumerator LayarKampanyePunyaLatarBilahJudulLegendaDanKartu()
        {
            Sesi.Dikuasai = new List<string> { "lamongan" };
            var ui = Kanvas();
            var berkas = System.IO.Path.Combine(Application.temporaryCachePath, "uji_gaya_" + System.Guid.NewGuid().ToString("N") + ".json");
            ProgresKampanye.Berkas = berkas;
            try
            {
                var peta = new PetaKampanye { KePertempuran = () => { } };
                peta.Bangun(_akar.transform, ui);
                yield return null;
                Assert.IsNotNull(ui.Find("Latar").GetComponent<LatarKampanye>());
                Assert.IsNotNull(ui.Find("BilahJudul/Kampanye"));
                Assert.AreEqual("KAMPANYE", ui.Find("BilahJudul/Kampanye").GetComponent<Text>().text);
                Assert.AreEqual("TEATER JAWA TIMUR // BABAK PERTAMA", peta.TeksSubjudul.text);
                Assert.IsNotNull(ui.Find("Legenda/Teks_MILIKMU"));
                Assert.IsNotNull(ui.Find("Legenda/Teks_BISA DISERANG"));
                Assert.IsNotNull(ui.Find("Legenda/Teks_TERKUNCI"));
                Assert.AreEqual("INTELIJEN DAERAH", ui.Find("PanelDaerah/Kepala").GetComponent<Text>().text);

                peta.Pilih("tuban");
                Assert.AreEqual("01", peta.TeksTingkatLencana.text);
                Assert.AreEqual("ANCAMAN: RENDAH", peta.TeksAncaman.text);
                Assert.AreEqual("SERANG DAERAH", peta.TombolSerang.GetComponentInChildren<Text>().text);
                peta.Pilih("mojokerto");
                Assert.AreEqual("ANCAMAN: EKSTREM", peta.TeksAncaman.text);
                Assert.IsTrue(peta.TeksKeterangan.gameObject.activeSelf);
                Assert.AreEqual("TERKUNCI", peta.TombolSerang.GetComponentInChildren<Text>().text);
                peta.Pilih("lamongan");
                Assert.AreEqual("ANCAMAN: TIDAK ADA", peta.TeksAncaman.text);
                Assert.IsFalse(peta.TeksKeterangan.gameObject.activeSelf, "tanpa alasan terkunci");
                Assert.AreEqual("DAERAH DIKUASAI", peta.TombolSerang.GetComponentInChildren<Text>().text);
            }
            finally
            {
                ProgresKampanye.Berkas = null;
                if (System.IO.File.Exists(berkas)) System.IO.File.Delete(berkas);
            }
        }
    }
}
