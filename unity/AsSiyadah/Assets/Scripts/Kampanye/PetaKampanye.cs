using System;
using System.Collections.Generic;
using AsSiyadah.Inti;
using UnityEngine;
using UnityEngine.UI;

namespace AsSiyadah.Kampanye
{
    /// <summary>
    /// Layar kampanye (padanan kampanye.gd bagian tampilan): peta Jawa Timur digambar sendiri, panel rincian daerah di kanan,
    /// tombol Serang dan "Mulai dari awal". Dipasang oleh <see cref="PemicuKampanye"/> lewat <see cref="IPenyusunKampanye"/>
    /// (ditemukan refleksi). Kanvas 1600x900 mode Expand: peta mengisi sisa lebar di kiri panel, sehingga layar ultra lebar tetap rapi.
    /// Memulai pertempuran lewat <see cref="Sesi.KePertempuran"/>.
    /// </summary>
    public sealed class PetaKampanye : IPenyusunKampanye
    {
        public string DaerahPilihan { get; private set; } = "";
        public GambarPeta GambarDaerah { get; private set; }
        public Text TeksJudul { get; private set; }
        public Text TeksNama { get; private set; }
        public Text TeksRincian { get; private set; }
        /// <summary>Area gulir yang membungkus <see cref="TeksRincian"/>.</summary>
        public ScrollRect GulirRincian { get; private set; }
        public Button TombolSerang { get; private set; }
        public Button TombolUlang { get; private set; }
        /// <summary>Kotak tanya "Mulai dari awal" (aktif hanya saat ditanyakan).</summary>
        public GameObject Dialog { get; private set; }

        /// <summary>Pindah ke pertempuran; uji menggantinya supaya tidak memuat adegan.</summary>
        public Action KePertempuran = Sesi.KePertempuran;

        public void Bangun(Transform akar, RectTransform ui)
        {
            ProgresKampanye.Muat();
            BuatPeta(ui);
            BuatPanel(ui);
            BuatDialog(ui);
            Pilih(ProgresKampanye.DaerahTerdekat());
        }

        /// <summary>Pilih sebuah daerah: tampilkan rincian dan sorot di peta.</summary>
        public void Pilih(string nama)
        {
            DaerahPilihan = nama;
            var d = Data.Daerah[nama];
            TeksNama.text = d.Nama;
            var baris = new List<string>
            {
                "Komoditas: " + d.Komoditas,
                "Bonus komoditas: " + ProgresKampanye.TeksBonus(d.Bonus),
                "Kisah: " + d.Cerita,
                "Ciri khas: " + d.Khas.Nama + ". " + d.Khas.Info,
            };
            if (d.Bekal.Count > 0)
            {
                var bekal = new List<string>();
                foreach (var kv in d.Bekal) bekal.Add(kv.Value + " " + kv.Key);
                baris.Add("Bekal bila dikuasai: " + string.Join(", ", bekal));
            }
            if (!Sesi.Dikuasai.Contains(nama)) baris.Add("Tingkat lawan: " + d.Tingkat + " dari " + PenyambungDaerah.TingkatBos);
            var tetangga = new List<string>();
            foreach (var t in d.Tetangga) tetangga.Add(Data.Daerah[t].Nama + " (" + ProgresKampanye.StatusSingkat(t) + ")");
            baris.Add("Bertetangga: " + string.Join(", ", tetangga));
            if (Sesi.Dikuasai.Contains(nama)) baris.Add("Status: sudah dikuasai");
            else if (ProgresKampanye.BisaDiserang(nama)) baris.Add("Status: bisa diserang");
            else if (d.PunyaSyarat) baris.Add("Status: terkunci. " + ProgresKampanye.PesanKunciBos);
            else baris.Add("Status: terkunci. Belum berbatasan dengan wilayahmu.");
            TeksRincian.text = string.Join("\n", baris);   // rincian panjang digulir (mouse atau seret), lihat BuatRincianGulir
            TeksRincian.rectTransform.anchoredPosition = Vector2.zero;   // kembali ke atas
            TombolSerang.interactable = ProgresKampanye.BisaDiserang(nama);
            TeksJudul.text = "Jawa Timur: " + Sesi.Dikuasai.Count + " dari " + Data.Daerah.Jumlah + " daerah";
            if (Sesi.Dikuasai.Count == Data.Daerah.Jumlah) TeksJudul.text = "Seluruh Jawa Timur dikuasai. Babak pertama selesai.";
            GambarDaerah.DaerahPilihan = nama;
            GambarDaerah.Segarkan();
        }

        /// <summary>Serang daerah terpilih bila boleh: simpan lawan di Sesi lalu mulai pertempuran.</summary>
        public void Serang()
        {
            if (!ProgresKampanye.BisaDiserang(DaerahPilihan)) return;
            Sesi.DaerahLawan = DaerahPilihan;
            KePertempuran();
        }

        /// <summary>Hapus progres lalu pilih daerah terdekat dari Lamongan yang bisa diserang (padanan ConfirmationDialog diterima).</summary>
        public void MulaiUlang()
        {
            ProgresKampanye.MulaiUlang();
            Pilih(ProgresKampanye.DaerahTerdekat());
        }

        // ------------------------------------------------------------------ penyusunan UI

        private void BuatPeta(RectTransform ui)
        {
            var go = new GameObject("PetaDaerah", typeof(RectTransform));
            go.transform.SetParent(ui, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = Vector2.zero;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = new Vector2(-GeometriPeta.LebarPanel, 0f);
            GambarDaerah = go.AddComponent<GambarPeta>();
            GambarDaerah.SaatKlik = Pilih;
            GambarDaerah.BuatLabel();
        }

        private void BuatPanel(RectTransform ui)
        {
            var panel = new GameObject("PanelDaerah", typeof(RectTransform));
            panel.transform.SetParent(ui, false);
            var rt = (RectTransform)panel.transform;
            rt.anchorMin = new Vector2(1, 0);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(1, 0.5f);
            rt.sizeDelta = new Vector2(GeometriPeta.LebarPanel, 0f);
            rt.anchoredPosition = Vector2.zero;
            var latar = panel.AddComponent<Image>();
            latar.color = new Color(0.13f, 0.15f, 0.19f, 0.98f);

            TeksJudul = Teks(rt, "Judul", 20, new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -84), new Vector2(-24, -24));
            TeksNama = Teks(rt, "NamaDaerah", 34, new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -144), new Vector2(-24, -92));
            BuatRincianGulir(rt);

            TombolSerang = Tombol(rt, "TombolSerang", "Serang", 28, new Vector2(24, 88), new Vector2(-24, 152));
            TombolSerang.onClick.AddListener(Serang);
            TombolUlang = Tombol(rt, "TombolUlang", "Mulai dari awal", 20, new Vector2(24, 24), new Vector2(-24, 72));
            TombolUlang.onClick.AddListener(() => Dialog.SetActive(true));
        }

        /// <summary>
        /// Rincian daerah di area bergulir: tinggi teks ikut isinya (ContentSizeFitter), dipotong RectMask2D, digulir roda mouse atau seret.
        /// Teks yang panjang (kisah, ciri khas, banyak tetangga) tidak menimpa tombol di bawahnya.
        /// </summary>
        private void BuatRincianGulir(RectTransform panel)
        {
            var go = new GameObject("GulirRincian", typeof(RectTransform));
            go.transform.SetParent(panel, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(24, 168);
            rt.offsetMax = new Vector2(-24, -156);
            var alas = go.AddComponent<Image>();   // hampir bening, supaya area ini menerima roda mouse
            alas.color = new Color(0f, 0f, 0f, 0.01f);
            go.AddComponent<RectMask2D>();

            TeksRincian = Teks(rt, "Rincian", 18, new Vector2(0, 1), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            var isi = TeksRincian.rectTransform;
            isi.anchoredPosition = Vector2.zero;
            isi.sizeDelta = new Vector2(0f, 0f);
            var pas = TeksRincian.gameObject.AddComponent<ContentSizeFitter>();
            pas.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            pas.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            GulirRincian = go.AddComponent<ScrollRect>();
            GulirRincian.viewport = rt;
            GulirRincian.content = isi;
            GulirRincian.horizontal = false;
            GulirRincian.vertical = true;
            GulirRincian.movementType = ScrollRect.MovementType.Clamped;
            GulirRincian.scrollSensitivity = 40f;
        }

        private void BuatDialog(RectTransform ui)
        {
            Dialog = new GameObject("DialogUlang", typeof(RectTransform));
            Dialog.transform.SetParent(ui, false);
            var rt = (RectTransform)Dialog.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var tirai = Dialog.AddComponent<Image>();
            tirai.color = new Color(0f, 0f, 0f, 0.6f);
            tirai.raycastTarget = true;   // menelan klik ke bawahnya selama dialog tampil

            var kotak = new GameObject("Kotak", typeof(RectTransform));
            kotak.transform.SetParent(rt, false);
            var krt = (RectTransform)kotak.transform;
            UiBantu.Jangkar(krt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620, 220));
            kotak.AddComponent<Image>().color = new Color(0.16f, 0.18f, 0.23f, 1f);

            var tanya = Teks(krt, "Tanya", 22, new Vector2(0, 0), new Vector2(1, 1), new Vector2(28, 90), new Vector2(-28, -28));
            tanya.text = "Hapus progres kampanye dan mulai dari Lamongan saja?";
            tanya.alignment = TextAnchor.MiddleCenter;
            var ya = Tombol(krt, "Ya", "Ya, mulai ulang", 20, new Vector2(28, 24), new Vector2(-322, 76));
            var batal = Tombol(krt, "Batal", "Batal", 20, new Vector2(322, 24), new Vector2(-28, 76));
            ya.onClick.AddListener(() => { Dialog.SetActive(false); MulaiUlang(); });
            batal.onClick.AddListener(() => Dialog.SetActive(false));
            Dialog.SetActive(false);
        }

        private static Text Teks(RectTransform induk, string nama, int huruf, Vector2 jangkarMin, Vector2 jangkarMaks, Vector2 offsetMin, Vector2 offsetMaks)
        {
            var t = UiBantu.Label(induk, nama, huruf);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.alignment = TextAnchor.UpperLeft;
            var rt = t.rectTransform;
            rt.anchorMin = jangkarMin;
            rt.anchorMax = jangkarMaks;
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMaks;
            return t;
        }

        private static Button Tombol(RectTransform induk, string nama, string teks, int huruf, Vector2 offsetMin, Vector2 offsetMaks)
        {
            var go = new GameObject(nama, typeof(RectTransform));
            go.transform.SetParent(induk, false);
            var rt = (RectTransform)go.transform;
            // Terjangkar ke bawah, melebar mengikuti induk (offset dari pojok kiri bawah dan kanan atas tombol).
            rt.anchorMin = new Vector2(0, 0);
            rt.anchorMax = new Vector2(1, 0);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = offsetMin;
            rt.offsetMax = new Vector2(offsetMaks.x, offsetMaks.y);
            var gambar = go.AddComponent<Image>();
            gambar.color = new Color(0.18f, 0.3f, 0.22f, 0.95f);
            var b = go.AddComponent<Button>();
            b.targetGraphic = gambar;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            var warna = b.colors;
            warna.highlightedColor = new Color(0.8f, 0.95f, 0.85f);
            warna.pressedColor = new Color(0.6f, 0.75f, 0.65f);
            warna.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            b.colors = warna;
            var t = UiBantu.Label(rt, "Teks", huruf);
            t.text = teks;
            t.alignment = TextAnchor.MiddleCenter;
            t.rectTransform.anchorMin = Vector2.zero;
            t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = Vector2.zero;
            t.rectTransform.offsetMax = Vector2.zero;
            return b;
        }
    }
}
