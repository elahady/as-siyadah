using System.Collections;
using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Tampilan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace AsSiyadah.Tests
{
    /// <summary>
    /// Padanan bagian HUD uji_tampilan.gd (HUD memenuhi layar, bilah muat, minimap di dalam layar, tombol peta ada, panel tombol
    /// menyisakan tempat minimap, klik minimap memindahkan kamera) ditambah perilaku hud.gd lain: tombol Peta dua klik, tombol
    /// Suara, bilah bahan dan penduduk, info pilihan, penataan label modul lain menurut NAMA, kilat putih, klik tidak tembus,
    /// dan tata letak pada ukuran kanvas ultra lebar dan lebar kecil.
    /// </summary>
    public class UjiHud
    {
        private PermainanUji _p;
        private Hud _hud;
        private Text _barisBahan, _barisStatus, _peringatan;
        private float _volumeAwal;

        [SetUp]
        public void Siapkan() => _volumeAwal = AudioListener.volume;

        [TearDown]
        public void Bersihkan()
        {
            AudioListener.volume = _volumeAwal;
            _p?.Selesai();
            _p = null;
        }

        /// <summary>
        /// Pertempuran penuh + HUD, lalu beberapa bingkai. Label modul lain (BarisBahan, BarisStatus, PeringatanNuklir) adalah label
        /// ASLI yang dibuat modul ekonomi dan peradaban saat Utama memasang semua modul; uji tidak boleh menambah label kembar
        /// bernama sama karena Hud mencari label menurut nama dan mengambil yang pertama.
        /// </summary>
        private IEnumerator Mulai()
        {
            _p = PermainanUji.Mulai(false);
            var ui = _p.Utama.UiAkar;
            _barisBahan = AmbilLabel(ui, "BarisBahan");
            _barisStatus = AmbilLabel(ui, "BarisStatus");
            _peringatan = AmbilLabel(ui, "PeringatanNuklir");
            _hud = HudModul(_p);
            yield return PermainanUji.Bingkai(3);
            _hud.Langkah(0.2f);
        }

        /// <summary>HUD yang dipasang modul tampilan asli saat Utama memasang semua modul (satu-satunya HUD di pertempuran).</summary>
        private static Hud HudModul(PermainanUji p)
        {
            Hud hud = null;
            foreach (var m in p.Utama.ModulTerpasang)
                if (m is ModulTampilan tampilan) hud = tampilan.Hud as Hud;
            Assert.IsNotNull(hud, "modul tampilan memasang HUD");
            return hud;
        }

        /// <summary>Label modul lain menurut nama, di mana pun ia berada di bawah kanvas (HUD memindahkan sebagian ke bilahnya).</summary>
        private static Text AmbilLabel(RectTransform ui, string nama)
        {
            Text hasil = null;
            int jumlah = 0;
            foreach (var t in ui.GetComponentsInChildren<Text>(true))
                if (t.gameObject.name == nama) { jumlah++; hasil = t; }
            Assert.AreEqual(1, jumlah, $"tepat satu label bernama {nama} (milik modul asli)");
            return hasil;
        }

        private Rect DalamHud(RectTransform r)
        {
            var akar = (RectTransform)_hud.transform;
            var sudut = new Vector3[4];
            r.GetWorldCorners(sudut);
            var a = akar.InverseTransformPoint(sudut[0]);
            var b = akar.InverseTransformPoint(sudut[2]);
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        private static bool MenelanKlik(Vector2 layar)
        {
            var es = EventSystem.current;
            var data = new PointerEventData(es) { position = layar };
            var hasil = new List<RaycastResult>();
            es.RaycastAll(data, hasil);
            return hasil.Count > 0;
        }

        private static Vector2 Tengah(RectTransform r)
        {
            var sudut = new Vector3[4];
            r.GetWorldCorners(sudut);
            return (sudut[0] + sudut[2]) * 0.5f;
        }

        private Text Angka(string chip) => _hud.Bilah.Find("Chip_" + chip + "/Angka").GetComponent<Text>();

        // ------------------------------------------------------------------ padanan uji_tampilan.gd

        [UnityTest]
        public IEnumerator HudMemenuhiLayarBilahMinimapDanTombol()
        {
            yield return Mulai();
            var akar = (RectTransform)_hud.transform;
            Assert.Greater(akar.rect.width, 100f, "HUD memenuhi layar");
            var bilah = DalamHud(_hud.Bilah);
            Assert.Greater(bilah.width, 300f, "bilah bahan cukup lebar");
            Assert.LessOrEqual(bilah.xMax, akar.rect.width + 0.01f, "bilah bahan muat di lebar layar");
            var mini = DalamHud(_hud.Minimap);
            Assert.IsTrue(mini.xMin >= 0f && mini.xMax <= akar.rect.width && mini.yMin >= 0f && mini.yMax <= akar.rect.height, "minimap di dalam layar");
            Assert.AreEqual(Hud.UkuranMinimap, mini.width, 0.01f);
            Assert.AreEqual(akar.rect.width - 12f, mini.xMax, 0.01f, "minimap 12 dari tepi kanan");
            Assert.AreEqual(12f, mini.yMin, 0.01f, "minimap 12 dari tepi bawah");
            Assert.IsNotNull(_hud.TombolPeta);
            Assert.IsTrue(_hud.TombolPeta.gameObject.activeInHierarchy, "tombol kembali ke peta ada");
            Assert.AreEqual("Peta", _hud.TombolPeta.GetComponentInChildren<Text>().text);
            // Panel tombol bawah (Utama) menyisakan tempat untuk minimap di kanan bawah.
            var panel = DalamHud(_p.Utama.PanelTombol);
            Assert.LessOrEqual(panel.xMax, mini.xMin, "panel tombol tidak menumpuk minimap");
        }

        [UnityTest]
        public IEnumerator KlikMinimapMemindahkanKamera()
        {
            yield return Mulai();
            // Godot: klik (30, 30) di pojok kiri-atas minimap -> kamera x < -30, z < -30. Di Unity sumbu x minimap dicerminkan
            // (kanan layar = -X dunia), jadi pojok kiri-atas = x > +30.
            _hud.MinimapKe(new Vector2(30, 30));
            var p = _p.Kamera.transform.position;
            Assert.Greater(p.x, 30f, "minimap memindahkan kamera (x, dicerminkan)");
            Assert.Less(p.z, -30f, "minimap memindahkan kamera (z)");
            _hud.MinimapKe(new Vector2(100, 100));
            p = _p.Kamera.transform.position;
            Assert.AreEqual(0f, p.x, 0.001f);
            Assert.AreEqual(0f, p.z, 0.001f);
            _hud.MinimapKe(new Vector2(-500, 900));   // di luar minimap: dijepit ke tepi peta
            p = _p.Kamera.transform.position;
            Assert.AreEqual(50f, p.x, 0.001f);
            Assert.AreEqual(50f, p.z, 0.001f);
        }

        // ------------------------------------------------------------------ peta mini

        [UnityTest]
        public IEnumerator MinimapPemetaanKoordinatSamaDenganGodot()
        {
            yield return Mulai();
            // Godot: titik = ((x + 50) * 2, (z + 50) * 2); markas pemain (z = 36) di bawah, lawan (z = -38) di atas.
            // Unity: x dicerminkan ((50 - x) * 2) karena kanan layar = -X dunia.
            Assert.AreEqual(new Vector2(80, 100), Hud.MinimapTitik(10, 0));
            Assert.AreEqual(new Vector2(100, 172), Hud.MinimapTitik(0, 36));
            Assert.AreEqual(new Vector2(100, 24), Hud.MinimapTitik(0, -38));
            var d = Hud.MinimapDunia(new Vector2(100, 172));
            Assert.AreEqual(0f, d.x, 0.001f);
            Assert.AreEqual(36f, d.z, 0.001f);
            Assert.AreEqual(new Vector3(50f, 0f, -50f), Hud.MinimapDunia(new Vector2(-5, -5)));
            Assert.AreEqual(10f, Hud.MinimapDunia(new Vector2(80, 100)).x, 0.001f);
        }

        [UnityTest]
        public IEnumerator MinimapMenggambarDanKerucutPandangDiDalam()
        {
            yield return Mulai();
            Canvas.ForceUpdateCanvases();
            var gambar = _hud.Minimap.GetComponent<Graphic>();
            var mesh = gambar.canvasRenderer.GetMesh();
            Assert.IsNotNull(mesh);
            int awal = mesh.vertexCount;
            Assert.Greater(awal, 100, "minimap punya tanah, medan, bangunan, unit");
            // Satu unit lagi = dua lingkaran lagi.
            _p.Dunia.BuatUnit("prajurit", _p.Dunia.Pemain, new Vector3(5, 0, 20));
            gambar.SetVerticesDirty();
            Canvas.ForceUpdateCanvases();
            Assert.Greater(gambar.canvasRenderer.GetMesh().vertexCount, awal, "unit baru tergambar");

            var sudut = new List<Vector2>();
            Assert.IsTrue(_hud.KerucutPandang(sudut), "kamera awal melihat tanah di keempat pojok");
            Assert.AreEqual(4, sudut.Count);
            foreach (var s in sudut)
                Assert.IsTrue(s.x >= 0f && s.x <= 200f && s.y >= 0f && s.y <= 200f, "pojok di dalam minimap: " + s);
            // Kamera di z = 30 menghadap -Z: pojok atas (jauh) lebih ke atas minimap (z kecil) dibanding pojok bawah.
            Assert.Less(sudut[0].y, sudut[3].y);
            Assert.Less(sudut[0].x, sudut[1].x);
        }

        [UnityTest]
        public IEnumerator KlikKananMinimapMemerintahkanJalanAtauModul()
        {
            yield return Mulai();
            var warga = new List<Unit>();
            foreach (var u in _p.Dunia.DaftarUnit) if (u.Tim == _p.Dunia.Pemain) warga.Add(u);
            Assert.GreaterOrEqual(warga.Count, 3);
            // Tanpa pilihan: tidak terjadi apa-apa, penangan tidak dipanggil.
            int dipanggil = 0;
            _p.Dunia.PenanganPerintah.Add((t, titik) => { dipanggil++; return true; });
            _hud.PerintahDariMinimap(Hud.MinimapDunia(new Vector2(100, 120)));
            Assert.AreEqual(0, dipanggil);

            // Dengan pilihan: penangan modul menang, unit tidak berjalan.
            foreach (var u in warga) u.Terpilih = true;
            _hud.PerintahDariMinimap(Hud.MinimapDunia(new Vector2(100, 120)));
            Assert.AreEqual(1, dipanggil);
            foreach (var u in warga) Assert.IsFalse(u.Berjalan);

            // Tanpa penangan: unit berjalan berformasi ke titik itu.
            _p.Dunia.PenanganPerintah.Clear();
            _hud.PerintahDariMinimap(Hud.MinimapDunia(new Vector2(100, 60)));   // dunia (0, -20)
            yield return PermainanUji.Bingkai(10);
            foreach (var u in warga) Assert.IsTrue(u.Berjalan, "unit berjalan setelah klik kanan minimap");
            Assert.Less(warga[0].Tujuan().z, 0f);
        }

        // ------------------------------------------------------------------ tombol

        [UnityTest]
        public IEnumerator TombolPetaButuhDuaKlik()
        {
            yield return Mulai();
            int kePeta = 0;
            _hud.KePeta = () => kePeta++;
            var teks = _hud.TombolPeta.GetComponentInChildren<Text>();
            _hud.KlikPeta();
            Assert.AreEqual("Yakin?", teks.text);
            Assert.AreEqual(0, kePeta, "klik pertama belum meninggalkan pertempuran");
            _hud.Langkah(1.0f);
            Assert.AreEqual("Yakin?", teks.text, "masih menunggu konfirmasi");
            _hud.Langkah(2.1f);
            Assert.AreEqual("Peta", teks.text, "konfirmasi kedaluwarsa setelah 3 detik");
            _hud.KlikPeta();
            _hud.KlikPeta();
            Assert.AreEqual(1, kePeta, "dua klik berturutan kembali ke peta");
        }

        [UnityTest]
        public IEnumerator TombolPetaHilangSaatPertempuranSelesai()
        {
            yield return Mulai();
            Assert.IsTrue(_hud.TombolPeta.gameObject.activeSelf);
            _p.Dunia.Akhiri(true);
            Assert.IsFalse(_hud.TombolPeta.gameObject.activeSelf);
            Assert.IsTrue(_hud.TombolSuara.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator TombolSuaraBolakBalik()
        {
            yield return Mulai();
            AudioListener.volume = 1f;
            _hud.Langkah(0.2f);
            var teks = _hud.TombolSuara.GetComponentInChildren<Text>();
            Assert.AreEqual("Suara: nyala", teks.text);
            _hud.KlikSuara();
            Assert.IsTrue(Hud.SuaraMati);
            Assert.AreEqual("Suara: mati", teks.text);
            _hud.KlikSuara();
            Assert.IsFalse(Hud.SuaraMati);
            Assert.AreEqual("Suara: nyala", teks.text);
        }

        [UnityTest]
        public IEnumerator TombolDiUtamaIkutTemaHud()
        {
            yield return Mulai();
            _p.Dunia.PenyediaAksi.Add((terpilih, hasil) => hasil.Add(new Aksi("Uji", () => { })));
            _p.Utama.SegarkanPanel();
            Assert.Greater(_p.Utama.PanelTombol.childCount, 0);
            _hud.Langkah(0.2f);
            var b = _p.Utama.PanelTombol.GetChild(0).GetComponent<Button>();
            Assert.AreEqual(Selectable.Transition.SpriteSwap, b.transition, "tombol modul lain memakai tema HUD");
            Assert.AreEqual(Color.white, b.GetComponent<Image>().color);
            Assert.IsNotNull(b.GetComponent<Image>().sprite);
            Assert.AreEqual(15, b.GetComponentInChildren<Text>().fontSize);
        }

        // ------------------------------------------------------------------ isi bilah

        [UnityTest]
        public IEnumerator BilahBahanDanPenduduk()
        {
            yield return Mulai();
            var tim = _p.Dunia.Pemain;
            Assert.AreEqual(tim.Stok["pangan"].ToString(), Angka("pangan").text);
            tim.Stok["kayu"] = 1234;
            tim.Stok["uranium"] = 7;
            tim.PancarkanBerubah();
            Assert.AreEqual("1234", Angka("kayu").text);
            Assert.AreEqual("7", Angka("uranium").text);
            Assert.AreEqual(tim.Pop + "/" + tim.PopBatas, Angka("pop").text);
            Assert.AreEqual(Color.white, Angka("pop").color, "penduduk belum penuh");
            tim.PopBatas = tim.Pop;
            tim.PancarkanBerubah();
            Assert.AreEqual(new Color(1.0f, 0.6f, 0.3f), Angka("pop").color, "penduduk penuh = oranye");
        }

        [UnityTest]
        public IEnumerator InfoPilihanUnitDanBangunan()
        {
            yield return Mulai();
            Assert.AreEqual("", _hud.TeksTerpilih.text);
            var warga = new List<Unit>();
            foreach (var u in _p.Dunia.DaftarUnit) if (u.Tim == _p.Dunia.Pemain) warga.Add(u);
            for (int i = 0; i < 3; i++) warga[i].Terpilih = true;
            var prajurit = _p.Dunia.BuatUnit("prajurit", _p.Dunia.Pemain, new Vector3(0, 0, 20));
            prajurit.Terpilih = true;
            _hud.Langkah(0.2f);
            Assert.AreEqual("Dipilih 4: 3 Warga, 1 Prajurit", _hud.TeksTerpilih.text);

            _p.Pilihan.LepasSemua();
            Bangunan balai = null;
            foreach (var b in _p.Dunia.DaftarBangunan) if (b.Tim == _p.Dunia.Pemain) balai = b;
            _p.Pilihan.BangunanTerpilih = balai;
            balai.Terpilih = true;
            _hud.Langkah(0.2f);
            Assert.AreEqual("Balai Kota  1500/1500", _hud.TeksTerpilih.text);
            balai.Hp = 1234.2f;
            balai.Kemajuan = 0.456f;
            _hud.Langkah(0.2f);
            Assert.AreEqual("Balai Kota  1235/1500  dibangun 45%", _hud.TeksTerpilih.text);
            _p.Pilihan.LepasSemua();
            _hud.Langkah(0.2f);
            Assert.AreEqual("", _hud.TeksTerpilih.text);
        }

        // ------------------------------------------------------------------ label modul lain (menurut nama)

        [UnityTest]
        public IEnumerator LabelModulLainDitataUlangMenurutNama()
        {
            yield return Mulai();
            Assert.IsFalse(_barisBahan.enabled, "BarisBahan milik ekonomi disembunyikan");
            Assert.AreEqual(_hud.Bilah, _barisStatus.rectTransform.parent, "BarisStatus masuk bilah");
            Assert.AreEqual(_hud.Bilah, _p.Utama.Info.rectTransform.parent, "InfoBantuan masuk bilah");
            Assert.AreEqual(14, _p.Utama.Info.fontSize, "petunjuk tombol: huruf 14 redup (gaya futuristik)");
            Assert.AreEqual(Hud.WarnaStatus, _barisStatus.color);
            // Status dan PeringatanNuklir turun mengikuti tinggi bilah.
            float bawah = _hud.TepiBawahBilah;
            Assert.AreEqual(-bawah, _p.Utama.Status.rectTransform.anchoredPosition.y, 0.01f);
            Assert.AreEqual(-(bawah + 36f), _peringatan.rectTransform.anchoredPosition.y, 0.01f);
            // Bilah (bahan + status + info + bantuan) lebih tinggi daripada baris bahan saja.
            Assert.Greater(DalamHud(_hud.Bilah).height, 50f);
            // Baris status dan info pilihan, dan bantuan: tersusun ke bawah tanpa bertumpuk.
            float yStatus = _barisStatus.rectTransform.anchoredPosition.y;
            float yBantuan = _p.Utama.Info.rectTransform.anchoredPosition.y;
            Assert.Less(yBantuan, yStatus - _barisStatus.rectTransform.sizeDelta.y + 0.01f, "bantuan di bawah baris status");
        }

        [UnityTest]
        public IEnumerator GrafikHudSelaluPunyaCanvasRenderer()
        {
            // Unity 6000.7: RequireComponent tidak cukup untuk Graphic buatan sendiri; GrafikIkon dan GrafikMinimap menambahkannya di Awake.
            yield return Mulai();
            int jumlah = 0;
            foreach (var g in _hud.GetComponentsInChildren<MaskableGraphic>(true))
            {
                string nama = g.GetType().Name;
                if (nama != "GrafikIkon" && nama != "GrafikMinimap") continue;
                jumlah++;
                Assert.IsNotNull(g.GetComponent<CanvasRenderer>(), nama + " di " + g.name + " punya CanvasRenderer");
            }
            foreach (var g in _p.Utama.UiAkar.GetComponentsInChildren<MaskableGraphic>(true))
            {
                string nama = g.GetType().Name;
                if (nama != "GrafikIkon" && nama != "GrafikMinimap") continue;
                jumlah++;
                Assert.IsNotNull(g.GetComponent<CanvasRenderer>(), nama + " di " + g.name + " punya CanvasRenderer");
            }
            Assert.Greater(jumlah, 0, "ikon bahan atau minimap ditemukan");

            // Komponen yang ditambahkan polos ke GameObject baru juga langsung punya CanvasRenderer (Awake yang menjamin).
            foreach (var nama in new[] { "GrafikIkon", "GrafikMinimap" })
            {
                var tipe = typeof(Hud).Assembly.GetType("AsSiyadah.Tampilan." + nama);
                Assert.IsNotNull(tipe, nama + " ada");
                var go = new GameObject("Uji" + nama, typeof(RectTransform));
                try
                {
                    go.AddComponent(tipe);
                    Assert.IsNotNull(go.GetComponent<CanvasRenderer>(), nama + ": CanvasRenderer ditambahkan sendiri");
                }
                finally { Object.Destroy(go); }
            }
        }

        [UnityTest]
        public IEnumerator LabelYangBaruAdaBelakanganIkutDitata()
        {
            _p = PermainanUji.Mulai(false);
            var go = new GameObject("Hud");
            _hud = go.AddComponent<Hud>();
            _hud.Pasang(_p.Dunia, _p.Utama.UiAkar, _p.Kamera, null);   // belum ada BarisStatus/BarisBahan/PeringatanNuklir
            yield return PermainanUji.Bingkai(2);
            _barisStatus = UiBantu.Label(_p.Utama.UiAkar, "BarisStatus");
            _barisStatus.text = "Bangunan khas 2/6";
            _hud.Langkah(0.2f);
            Assert.AreEqual(_hud.Bilah, _barisStatus.rectTransform.parent);
        }

        // ------------------------------------------------------------------ kilat putih

        [UnityTest]
        public IEnumerator KilatPutihMemudarEaseOutKuadrat()
        {
            yield return Mulai();
            Assert.AreEqual(0f, _hud.AlfaKilat);
            _hud.KilatPutih(1.0f);
            Assert.AreEqual(1f, _hud.AlfaKilat, 0.0001f);
            _hud.Langkah(0.5f);
            Assert.AreEqual(0.25f, _hud.AlfaKilat, 0.0001f, "(1 - 0,5)^2");
            _hud.Langkah(0.6f);
            Assert.AreEqual(0f, _hud.AlfaKilat, 0.0001f);
        }

        // ------------------------------------------------------------------ klik tidak tembus

        [UnityTest]
        public IEnumerator KlikPadaHudTidakTembusKeSeleksi()
        {
            yield return Mulai();
            Canvas.ForceUpdateCanvases();
            Assert.IsTrue(MenelanKlik(Tengah(_hud.Minimap)), "minimap menelan klik");
            Assert.IsTrue(MenelanKlik(Tengah((RectTransform)_hud.TombolPeta.transform)), "tombol Peta menelan klik");
            Assert.IsTrue(MenelanKlik(Tengah((RectTransform)_hud.TombolSuara.transform)), "tombol Suara menelan klik");
            Assert.IsTrue(MenelanKlik(Tengah((RectTransform)_hud.Bilah.Find("Chip_kayu"))), "chip bahan menelan klik");
            // Latar bilah dan tengah layar meneruskan klik (seperti Godot: MOUSE_FILTER_IGNORE).
            var bilah = _hud.Bilah;
            var sudut = new Vector3[4];
            bilah.GetWorldCorners(sudut);
            var kananBilah = new Vector2(sudut[2].x - 30f, sudut[2].y - 5f);
            Assert.IsFalse(MenelanKlik(kananBilah), "latar bilah tidak menelan klik");
            Assert.IsFalse(MenelanKlik(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f)), "tengah layar bebas");
        }

        // ------------------------------------------------------------------ tata letak pada ukuran kanvas lain

        private void CekTataLetak(Vector2 kanvas, string nama)
        {
            _hud.Susun(kanvas);
            float kiriBilah = _hud.Bilah.offsetMin.x;
            float kananBilah = kanvas.x + _hud.Bilah.offsetMax.x;
            Assert.AreEqual(8f, kiriBilah, 0.01f, nama);
            Assert.Greater(kananBilah - kiriBilah, 300f, nama + ": bilah cukup lebar");
            Assert.LessOrEqual(kananBilah, kanvas.x, nama + ": bilah tidak keluar layar");
            // Tombol kanan atas tidak menumpuk bilah.
            float kiriTombol = float.MaxValue;
            foreach (var b in new[] { _hud.TombolPeta, _hud.TombolSuara })
            {
                var rt = (RectTransform)b.transform;
                float kiri = kanvas.x + rt.anchoredPosition.x - rt.sizeDelta.x;
                kiriTombol = Mathf.Min(kiriTombol, kiri);
                Assert.GreaterOrEqual(kiri, 0f, nama + ": tombol di dalam layar");
            }
            Assert.LessOrEqual(kananBilah, kiriTombol + 0.01f, nama + ": bilah tidak menumpuk tombol");
            // Minimap (kanan bawah) dan panel tombol bawah tidak bertumpuk, dan bilah tidak menyentuh minimap.
            float kiriMinimap = kanvas.x - 12f - Hud.UkuranMinimap;
            Assert.GreaterOrEqual(kiriMinimap, 0f, nama);
            float tepiPanel = kanvas.x - 232f;   // Utama: offsetMax.x = -232
            Assert.LessOrEqual(tepiPanel, kiriMinimap, nama + ": panel tombol tidak menumpuk minimap");
            float tinggiBilah = _hud.TepiBawahBilah - 10f - 8f;
            Assert.Less(8f + tinggiBilah, kanvas.y - Hud.UkuranMinimap - 12f, nama + ": bilah tidak menyentuh minimap");
            // Semua chip di dalam bilah.
            float lebarBilah = kananBilah - kiriBilah;
            foreach (Transform anak in _hud.Bilah)
            {
                if (!anak.name.StartsWith("Chip_")) continue;
                var rt = (RectTransform)anak;
                Assert.GreaterOrEqual(rt.anchoredPosition.x, 10f - 0.01f, nama);
                Assert.LessOrEqual(rt.anchoredPosition.x + rt.sizeDelta.x, lebarBilah - 10f + 0.01f, nama + ": chip tidak terpotong");
            }
        }

        [UnityTest]
        public IEnumerator TataLetakUltraLebarDanLebarKecil()
        {
            yield return Mulai();
            // 1600x900 (acuan), 3440x1440 (ultra lebar: skala 1,6 -> kanvas 2150x900), 1000x640 (kecil: skala 0,625 -> kanvas 1600x1024).
            Assert.AreEqual(new Vector2(1600, 900), Hud.KanvasUntuk(1600, 900));
            var ultra = Hud.KanvasUntuk(3440, 1440);
            Assert.AreEqual(2150f, ultra.x, 0.01f);
            Assert.AreEqual(900f, ultra.y, 0.01f);
            var kecil = Hud.KanvasUntuk(1000, 640);
            Assert.AreEqual(1600f, kecil.x, 0.01f);
            Assert.AreEqual(1024f, kecil.y, 0.01f);
            CekTataLetak(new Vector2(1600, 900), "1600x900");
            CekTataLetak(ultra, "3440x1440");
            CekTataLetak(kecil, "1000x640");
        }

        [UnityTest]
        public IEnumerator BarisBahanMembungkusBilaBilahSempit()
        {
            yield return Mulai();
            _hud.Susun(new Vector2(1600, 900));
            float tinggiLebar = _hud.TepiBawahBilah;
            var chipPangan = (RectTransform)_hud.Bilah.Find("Chip_pangan");
            var chipPop = (RectTransform)_hud.Bilah.Find("Chip_pop");
            Assert.AreEqual(chipPangan.anchoredPosition.y, chipPop.anchoredPosition.y, 0.01f, "lebar: satu baris");
            _hud.Susun(new Vector2(420, 900));   // bilah 222 lebar (isi 202): tujuh chip tak muat satu baris
            Assert.Less(chipPop.anchoredPosition.y, chipPangan.anchoredPosition.y - 5f, "sempit: baris membungkus ke bawah");
            Assert.Greater(_hud.TepiBawahBilah, tinggiLebar + 20f, "bilah bertambah tinggi");
            float lebarBilah = Mathf.Max(200f, 420f + _hud.Bilah.offsetMax.x - 8f);   // tiga tombol kanan atas (Peta, Suara, Menu) menyisakan lebih dari 190
            foreach (Transform anak in _hud.Bilah)
            {
                if (!anak.name.StartsWith("Chip_")) continue;
                var rt = (RectTransform)anak;
                Assert.LessOrEqual(rt.anchoredPosition.x + rt.sizeDelta.x, lebarBilah - 10f + 0.01f, anak.name + " tidak terpotong");
            }
        }

        [UnityTest]
        public IEnumerator AngkaBesarMelebarkanChipTanpaMenumpuk()
        {
            yield return Mulai();
            var tim = _p.Dunia.Pemain;
            tim.Stok["emas"] = 999999999;
            tim.PancarkanBerubah();
            _hud.Susun(new Vector2(1600, 900));
            var emas = (RectTransform)_hud.Bilah.Find("Chip_emas");
            var batu = (RectTransform)_hud.Bilah.Find("Chip_batu");
            Assert.Greater(emas.sizeDelta.x, 24f + 48f, "chip melebar mengikuti angka");
            Assert.GreaterOrEqual(batu.anchoredPosition.x, emas.anchoredPosition.x + emas.sizeDelta.x + 16f - 0.01f, "chip tetangga bergeser, tidak bertumpuk");
        }

        // ------------------------------------------------------------------ pasang tanpa modul lain

        [UnityTest]
        public IEnumerator PasangTanpaLabelModulLainTidakError()
        {
            _p = PermainanUji.Mulai(true);   // 20 prajurit, tanpa modul, tanpa bangunan
            var go = new GameObject("Hud");
            _hud = go.AddComponent<Hud>();
            _hud.Pasang(_p.Dunia, _p.Utama.UiAkar, _p.Kamera, null);
            yield return PermainanUji.Bingkai(5);
            _hud.Langkah(0.2f);
            Assert.AreEqual("", _hud.TeksTerpilih.text);
            Assert.AreEqual(_hud.Bilah, _p.Utama.Info.rectTransform.parent);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
