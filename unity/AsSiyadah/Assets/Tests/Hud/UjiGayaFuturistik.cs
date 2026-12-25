using System;
using AsSiyadah.Inti;
using AsSiyadah.Tampilan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace AsSiyadah.Tests
{
    /// <summary>Fondasi gaya futuristik: sprite prosedural, huruf Rajdhani, ikon dari referensi, tombol empat keadaan, bilah progres.</summary>
    public class UjiGayaFuturistik
    {
        private GameObject _akar;

        [TearDown]
        public void Bersihkan()
        {
            if (_akar != null) UnityEngine.Object.DestroyImmediate(_akar);
            _akar = null;
        }

        private RectTransform Induk()
        {
            _akar = new GameObject("UjiGaya", typeof(RectTransform), typeof(Canvas));
            return (RectTransform)_akar.transform;
        }

        [Test]
        public void PaletSesuaiPapanGaya()
        {
            Assert.AreEqual("0A1128", ColorUtility.ToHtmlStringRGB(GayaFuturistik.Navy));
            Assert.AreEqual("141A26", ColorUtility.ToHtmlStringRGB(GayaFuturistik.Grafit));
            Assert.AreEqual("223042", ColorUtility.ToHtmlStringRGB(GayaFuturistik.Slate));
            Assert.AreEqual("00E5FF", ColorUtility.ToHtmlStringRGB(GayaFuturistik.Cyan));
            Assert.AreEqual("FF9F00", ColorUtility.ToHtmlStringRGB(GayaFuturistik.Amber));
            Assert.AreEqual("FF2B44", ColorUtility.ToHtmlStringRGB(GayaFuturistik.Merah));
        }

        [Test]
        public void SemuaSpriteBingkaiTerbuatBeririsanDanDiCache()
        {
            foreach (GayaFuturistik.JenisTombol j in Enum.GetValues(typeof(GayaFuturistik.JenisTombol)))
                foreach (GayaFuturistik.Keadaan k in Enum.GetValues(typeof(GayaFuturistik.Keadaan)))
                {
                    var s = GayaFuturistik.SpriteTombol(j, k);
                    Assert.IsNotNull(s, j + "/" + k);
                    Assert.Greater(s.border.x, 0f, "9-irisan " + j + "/" + k);
                    Assert.Greater(s.texture.width, s.border.x * 2f);
                    Assert.AreSame(s, GayaFuturistik.SpriteTombol(j, k), "cache satu kali");
                }
            foreach (GayaFuturistik.JenisPanel p in Enum.GetValues(typeof(GayaFuturistik.JenisPanel)))
            {
                var s = GayaFuturistik.SpritePanel(p);
                Assert.IsNotNull(s, p.ToString());
                Assert.Greater(s.border.x, 0f);
            }
            foreach (GayaFuturistik.Keadaan k in Enum.GetValues(typeof(GayaFuturistik.Keadaan)))
            {
                Assert.IsNotNull(GayaFuturistik.SpriteKartu(k));
                Assert.IsNotNull(GayaFuturistik.SpriteKartuKhas(k));
            }
            Assert.IsNotNull(GayaFuturistik.SpriteLandasBilah());
            Assert.IsNotNull(GayaFuturistik.SpriteIsiBilah(GayaFuturistik.WarnaBilah.Amber));
            Assert.IsNotNull(GayaFuturistik.SpriteSerong());
            Assert.IsNotNull(GayaFuturistik.SpriteSudut());
            Assert.IsNotNull(GayaFuturistik.SpriteCahaya(GayaFuturistik.Cyan));
            Assert.IsNotNull(GayaFuturistik.IkonPenduduk());
            Assert.IsNotNull(GayaFuturistik.IkonGembok());
            Assert.IsNotNull(GayaFuturistik.IkonBalaiKota());
        }

        [Test]
        public void SudutDipotongTransparanDanTepiBerwarna()
        {
            var s = GayaFuturistik.SpriteTombol(GayaFuturistik.JenisTombol.Utama, GayaFuturistik.Keadaan.Normal);
            var t = s.texture;
            Assert.AreEqual(0f, t.GetPixel(0, 0).a, 0.01f, "pojok dipotong: transparan");
            Assert.AreEqual(0f, t.GetPixel(t.width - 1, t.height - 1).a, 0.01f);
            // Pusat sisi atas/bawah di tepi: garis tepi cyan opak.
            var tepi = t.GetPixel(t.width / 2, 1);
            Assert.Greater(tepi.a, 0.5f, "garis tepi tampak");
            Assert.Greater(tepi.b, tepi.r, "tepi kebiruan (cyan)");
        }

        [Test]
        public void HurufRajdhaniEmpatBobotTermuat()
        {
            Assert.IsTrue(GayaFuturistik.HurufTermuat(), "Rajdhani Regular/Medium/SemiBold/Bold ada di Resources");
            foreach (GayaFuturistik.Bobot b in Enum.GetValues(typeof(GayaFuturistik.Bobot)))
            {
                var f = GayaFuturistik.Huruf(b);
                Assert.IsNotNull(f);
                StringAssert.Contains("Rajdhani", f.name);
            }
            StringAssert.Contains("Rajdhani", UiBantu.FontBawaan.name, "huruf bawaan UI game = Rajdhani");
        }

        [Test]
        public void IkonBahanDanBangunanDariReferensiTermuat()
        {
            Assert.IsTrue(GayaFuturistik.IkonTermuat());
            foreach (var b in Data.Bahan) Assert.IsNotNull(GayaFuturistik.IkonBahan(b), b);
            foreach (var j in new[] { "rumah", "barak", "bengkel", "menara", "tembok", "balai_kota", "alun_alun", "reaktor" })
                Assert.IsNotNull(GayaFuturistik.IkonBangunan(j), j);
            Assert.IsNull(GayaFuturistik.IkonBangunan("tidak_ada"));
        }

        [Test]
        public void TombolPunyaEmpatKeadaan()
        {
            var induk = Induk();
            Button utama = null;
            int klik = 0;
            foreach (GayaFuturistik.JenisTombol j in Enum.GetValues(typeof(GayaFuturistik.JenisTombol)))
            {
                var b = GayaFuturistik.Tombol(induk, "COBA", j, new Vector2(280, 54), () => klik++);
                if (j == GayaFuturistik.JenisTombol.Utama) utama = b;
                Assert.AreEqual(Selectable.Transition.SpriteSwap, b.transition);
                var st = b.spriteState;
                Assert.IsNotNull(b.GetComponent<Image>().sprite);
                Assert.AreSame(GayaFuturistik.SpriteTombol(j, GayaFuturistik.Keadaan.Sorot), st.highlightedSprite);
                Assert.AreSame(GayaFuturistik.SpriteTombol(j, GayaFuturistik.Keadaan.Tekan), st.pressedSprite);
                Assert.AreSame(GayaFuturistik.SpriteTombol(j, GayaFuturistik.Keadaan.Mati), st.disabledSprite);
                Assert.AreNotSame(st.highlightedSprite, st.pressedSprite);
                Assert.AreNotSame(b.GetComponent<Image>().sprite, st.disabledSprite);
                Assert.AreEqual("COBA", b.GetComponentInChildren<Text>().text);
                StringAssert.Contains("Rajdhani", b.GetComponentInChildren<Text>().font.name);
            }
            utama.onClick.Invoke();
            Assert.AreEqual(1, klik);
            var k = utama.GetComponent<TombolFuturistik>();
            Assert.AreEqual(GayaFuturistik.Keadaan.Normal, k.Saat);
            utama.interactable = false;
            Assert.AreEqual(GayaFuturistik.Keadaan.Mati, k.Saat);
            Assert.AreEqual(GayaFuturistik.Redup, TombolFuturistik.WarnaTeksUntuk(GayaFuturistik.JenisTombol.Utama, GayaFuturistik.Keadaan.Mati));
        }

        [Test]
        public void TerapkanTombolBerulangAmanDanTidakMenggandakan()
        {
            var induk = Induk();
            var go = new GameObject("B", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(induk, false);
            var b = go.GetComponent<Button>();
            GayaFuturistik.TerapkanTombol(b, GayaFuturistik.JenisTombol.Bahaya);
            GayaFuturistik.TerapkanTombol(b, GayaFuturistik.JenisTombol.Utama);
            Assert.AreEqual(1, go.GetComponents<TombolFuturistik>().Length);
            Assert.AreEqual(GayaFuturistik.JenisTombol.Bahaya, go.GetComponent<TombolFuturistik>().Jenis);
        }

        [Test]
        public void PanelJudulPembatasDanTooltipTerbangun()
        {
            var induk = Induk();
            var panel = GayaFuturistik.BuatPanel(induk, "P", new Vector2(300, 200));
            var im = panel.GetComponent<Image>();
            Assert.AreEqual(Image.Type.Sliced, im.type);
            Assert.AreSame(GayaFuturistik.SpritePanel(GayaFuturistik.JenisPanel.Kaca), im.sprite);
            var judul = GayaFuturistik.Judul(panel, "Jeda");
            Assert.AreEqual("JEDA", judul.text);
            Assert.IsNotNull(judul.transform.Find("GarisJudul"), "garis amber di bawah judul");
            Assert.IsNotNull(GayaFuturistik.Pembatas(panel));
            Assert.AreEqual(4, GayaFuturistik.PasangSudut(panel, GayaFuturistik.Amber).childCount);
            var tip = GayaFuturistik.Tooltip(induk);
            var ukuran = tip.Isikan("Judul\nIsi tooltip yang agak panjang sedikit.");
            Assert.Greater(ukuran.x, 24f);
            Assert.Greater(ukuran.y, 16f);
            StringAssert.Contains("<b>", tip.Isi.text);
        }

        [Test]
        public void BilahProgresMengisiSesuaiNilai()
        {
            var induk = Induk();
            var bilah = GayaFuturistik.BilahProgres(induk, "BP", 0.25f, GayaFuturistik.WarnaBilah.Cyan, "25%");
            Assert.AreEqual(0.25f, bilah.Isi.anchorMax.x, 0.0001f);
            bilah.Nilai = 1.7f;
            Assert.AreEqual(1f, bilah.Nilai);
            bilah.Nilai = 0f;
            Assert.IsFalse(bilah.Isi.gameObject.activeSelf, "kosong: isi disembunyikan");
            Assert.AreEqual("25%", bilah.Teks.text);
        }
    }
}
