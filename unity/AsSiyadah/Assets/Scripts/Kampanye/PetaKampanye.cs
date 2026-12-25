using System;
using System.Collections.Generic;
using AsSiyadah.Dialog;
using AsSiyadah.Inti;
using UnityEngine;
using UnityEngine.UI;

namespace AsSiyadah.Kampanye
{
    /// <summary>
    /// Layar kampanye (padanan kampanye.gd bagian tampilan) bergaya futuristik: latar navy bergrid, bilah judul "KAMPANYE" dengan
    /// penghitung daerah, legenda warna, peta Jawa Timur yang menyala menurut status, dan kartu "INTELIJEN DAERAH" di kanan
    /// (nama, lencana tingkat, ancaman, status, tetangga, rincian bergulir, tombol SERANG). Dipasang oleh <see cref="PemicuKampanye"/> lewat
    /// <see cref="IPenyusunKampanye"/> (ditemukan refleksi). Kanvas 1600x900 mode Expand: peta mengisi sisa lebar di kiri kartu, sehingga layar
    /// ultra lebar tetap rapi. Memulai pertempuran lewat <see cref="Sesi.KePertempuran"/>. Logika kampanye tidak berubah.
    /// </summary>
    public sealed class PetaKampanye : IPenyusunKampanye
    {
        private const float TinggiAtas = 170f;   // bilah judul + legenda di atas peta

        public string DaerahPilihan { get; private set; } = "";
        public GambarPeta GambarDaerah { get; private set; }
        /// <summary>Penghitung di bilah judul: "DAERAH DIKUASAI: N / 38".</summary>
        public Text TeksJudul { get; private set; }
        /// <summary>Subjudul bilah judul (teater; berubah saat seluruh Jawa Timur dikuasai).</summary>
        public Text TeksSubjudul { get; private set; }
        public Text TeksNama { get; private set; }
        /// <summary>Isi lencana tingkat (angka).</summary>
        public Text TeksTingkatLencana { get; private set; }
        /// <summary>"ANCAMAN: RENDAH/SEDANG/TINGGI/EKSTREM" atau "ANCAMAN: TIDAK ADA" bila sudah dikuasai.</summary>
        public Text TeksAncaman { get; private set; }
        /// <summary>"Tingkat lawan: N dari 7" (daerah yang belum dikuasai) atau "Daerah sudah dikuasai".</summary>
        public Text TeksTingkat { get; private set; }
        /// <summary>"BISA DISERANG", "SUDAH DIKUASAI", atau "TERKUNCI".</summary>
        public Text TeksStatus { get; private set; }
        /// <summary>Alasan terkunci (kosong bila tidak terkunci; objeknya nonaktif).</summary>
        public Text TeksKeterangan { get; private set; }
        /// <summary>Daftar tetangga "Nama (status), ...".</summary>
        public Text TeksTetangga { get; private set; }
        /// <summary>Rincian panjang: komoditas, bonus, kisah, ciri khas, bekal.</summary>
        public Text TeksRincian { get; private set; }
        /// <summary>Area gulir yang membungkus status, tetangga, dan <see cref="TeksRincian"/>.</summary>
        public ScrollRect GulirRincian { get; private set; }
        public Button TombolSerang { get; private set; }
        /// <summary>Pintasan ke peta permainan Jatim (selalu aktif).</summary>
        public Button TombolJatim { get; private set; }
        public Button TombolUlang { get; private set; }
        /// <summary>Kotak tanya "Mulai dari awal" (aktif hanya saat ditanyakan).</summary>
        public GameObject Dialog { get; private set; }

        private Text _teksTombolSerang;
        private Image _lencana;

        /// <summary>Pindah ke pertempuran; uji menggantinya supaya tidak memuat adegan.</summary>
        public Action KePertempuran = Sesi.KePertempuran;
        /// <summary>Pintasan ke peta permainan Jatim (argumen = daerah terpilih, disorot kamera). Diganti oleh uji.</summary>
        public Action<string> KeJatim = Sesi.KeJatim;

        public void Bangun(Transform akar, RectTransform ui)
        {
            ProgresKampanye.Muat();
            BuatLatar(ui);
            BuatPeta(ui);
            BuatBilahJudul(ui);
            BuatLegenda(ui);
            BuatKartu(ui);
            BuatDialog(ui);
            Pilih(ProgresKampanye.DaerahTerdekat());
        }

        /// <summary>Pilih sebuah daerah: tampilkan rincian dan sorot di peta.</summary>
        public void Pilih(string nama)
        {
            DaerahPilihan = nama;
            var d = Data.Daerah[nama];
            bool milik = Sesi.Dikuasai.Contains(nama);
            bool bisa = ProgresKampanye.BisaDiserang(nama);
            TeksNama.text = d.Nama;

            // Lencana, ancaman, tingkat.
            TeksTingkatLencana.text = d.Tingkat.ToString("00");
            if (milik)
            {
                TeksAncaman.text = "ANCAMAN: TIDAK ADA";
                TeksAncaman.color = GayaLayar.Cyan;
                TeksTingkat.text = "Daerah sudah dikuasai";
            }
            else
            {
                string tingkat = d.Tingkat >= PenyambungDaerah.TingkatBos ? "EKSTREM" : d.Tingkat >= 5 ? "TINGGI" : d.Tingkat >= 3 ? "SEDANG" : "RENDAH";
                TeksAncaman.text = "ANCAMAN: " + tingkat;
                TeksAncaman.color = d.Tingkat >= 5 ? GayaLayar.Merah : d.Tingkat >= 3 ? GayaLayar.Amber : GayaLayar.Hex(0x4DFFA0);
                TeksTingkat.text = "Tingkat lawan: " + d.Tingkat + " dari " + PenyambungDaerah.TingkatBos;
            }

            // Status.
            if (milik)
            {
                TeksStatus.text = "SUDAH DIKUASAI";
                TeksStatus.color = GayaLayar.Cyan;
                TeksKeterangan.text = "";
            }
            else if (bisa)
            {
                TeksStatus.text = "BISA DISERANG";
                TeksStatus.color = GayaLayar.Amber;
                TeksKeterangan.text = "";
            }
            else
            {
                TeksStatus.text = "TERKUNCI";
                TeksStatus.color = GayaLayar.TeksRedup;
                TeksKeterangan.text = d.PunyaSyarat ? ProgresKampanye.PesanKunciBos : "Belum berbatasan dengan wilayahmu.";
            }
            TeksKeterangan.gameObject.SetActive(TeksKeterangan.text.Length > 0);

            var tetangga = new List<string>();
            foreach (var t in d.Tetangga) tetangga.Add(Data.Daerah[t].Nama + " (" + ProgresKampanye.StatusSingkat(t) + ")");
            TeksTetangga.text = string.Join(", ", tetangga);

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
            TeksRincian.text = string.Join("\n", baris);   // rincian panjang digulir (mouse atau seret), lihat BuatGulir
            GulirRincian.content.anchoredPosition = Vector2.zero;   // kembali ke atas

            TombolSerang.interactable = bisa;
            _teksTombolSerang.text = milik ? "DAERAH DIKUASAI" : bisa ? "SERANG DAERAH" : "TERKUNCI";
            _lencana.color = milik ? GayaLayar.Cyan : bisa ? GayaLayar.Amber : GayaLayar.TeksRedup;

            TeksJudul.text = "DAERAH DIKUASAI: " + Sesi.Dikuasai.Count + " / " + Data.Daerah.Jumlah;
            TeksSubjudul.text = Sesi.Dikuasai.Count == Data.Daerah.Jumlah
                ? "SELURUH JAWA TIMUR DIKUASAI. BABAK PERTAMA SELESAI."
                : "TEATER JAWA TIMUR // BABAK PERTAMA";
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

        /// <summary>Pintasan: buka peta permainan Jatim (Jatim.unity) dengan kamera di daerah terpilih. Tidak mengubah progres kampanye.</summary>
        public void BukaPetaJatim() => KeJatim(DaerahPilihan);

        /// <summary>Hapus progres lalu pilih daerah terdekat dari Lamongan yang bisa diserang (padanan ConfirmationDialog diterima).</summary>
        public void MulaiUlang()
        {
            ProgresKampanye.MulaiUlang();
            Pilih(ProgresKampanye.DaerahTerdekat());
        }

        // ------------------------------------------------------------------ penyusunan UI

        private static void BuatLatar(RectTransform ui)
        {
            var rt = GayaLayar.Anak(ui, "Latar");
            GayaLayar.Meregang(rt);
            rt.gameObject.AddComponent<LatarKampanye>();
        }

        private void BuatPeta(RectTransform ui)
        {
            var go = new GameObject("PetaDaerah", typeof(RectTransform));
            go.transform.SetParent(ui, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = Vector2.zero;
            rt.offsetMin = new Vector2(0f, 12f);
            rt.offsetMax = new Vector2(-GeometriPeta.LebarPanel, -TinggiAtas);
            GambarDaerah = go.AddComponent<GambarPeta>();
            GambarDaerah.SaatKlik = Pilih;
            GambarDaerah.BuatLabel();
        }

        private void BuatBilahJudul(RectTransform ui)
        {
            var bilah = GayaLayar.Anak(ui, "BilahJudul");
            bilah.anchorMin = new Vector2(0, 1);
            bilah.anchorMax = new Vector2(1, 1);
            bilah.pivot = new Vector2(0, 1);
            bilah.offsetMin = new Vector2(32f, -28f - 84f);
            bilah.offsetMax = new Vector2(-GeometriPeta.LebarPanel + 8f, -28f);
            var b = bilah.gameObject.AddComponent<BingkaiSudut>();
            b.Isi = PelukisUi.Alfa(GayaLayar.Hex(0x0C1830), 0.9f);
            b.IsiBawah = PelukisUi.Alfa(GayaLayar.Hex(0x081022), 0.92f);
            b.Tepi = PelukisUi.Alfa(GayaLayar.Cyan, 0.4f);
            b.TebalTepi = 1.5f;
            b.Pendar = 6f;
            b.AlfaPendar = 0.2f;
            b.Potong = 0f;
            b.BatangKiri = 6f;
            b.WarnaBatangKiri = GayaLayar.Cyan;
            b.Braket = GayaLayar.Cyan;
            b.BraketPanjang = 20f;
            b.BraketTebal = 2.5f;
            b.BraketJarak = 0f;
            b.AksenAtasLebar = 0f;
            b.Segarkan();

            var judul = GayaLayar.Teks(bilah, "Kampanye", 40, Color.white, TextAnchor.UpperLeft, true);
            judul.text = "KAMPANYE";
            judul.horizontalOverflow = HorizontalWrapMode.Overflow;
            Atur(judul.rectTransform, 30f, 6f, 300f, 48f);

            TeksSubjudul = GayaLayar.Teks(bilah, "Subjudul", 16, GayaLayar.TeksRedup, TextAnchor.UpperLeft);
            TeksSubjudul.horizontalOverflow = HorizontalWrapMode.Overflow;
            Atur(TeksSubjudul.rectTransform, 32f, 54f, 640f, 24f);

            TeksJudul = GayaLayar.Teks(bilah, "Penghitung", 20, GayaLayar.TeksUtama, TextAnchor.UpperRight, true);
            TeksJudul.horizontalOverflow = HorizontalWrapMode.Overflow;
            var r = TeksJudul.rectTransform;
            r.anchorMin = new Vector2(1, 1); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(1, 1);
            r.anchoredPosition = new Vector2(-24f, -50f);
            r.sizeDelta = new Vector2(380f, 28f);
        }

        private void BuatLegenda(RectTransform ui)
        {
            var kotak = GayaLayar.Anak(ui, "Legenda");
            kotak.anchorMin = kotak.anchorMax = kotak.pivot = new Vector2(0, 1);
            kotak.anchoredPosition = new Vector2(32f, -28f - 84f - 12f);
            kotak.sizeDelta = new Vector2(520f, 36f);
            var b = kotak.gameObject.AddComponent<BingkaiSudut>();
            b.Isi = PelukisUi.Alfa(GayaLayar.Hex(0x0C1830), 0.75f);
            b.IsiBawah = b.Isi;
            b.Tepi = PelukisUi.Alfa(GayaLayar.Slate, 1f);
            b.TebalTepi = 1.5f;
            b.Pendar = 0f;
            b.Potong = 0f;
            b.BraketPanjang = 0f;
            b.Segarkan();
            float x = 16f;
            x = Entri(kotak, x, GambarPeta.TepiKuasa, "MILIKMU", 112f);
            x = Entri(kotak, x, GambarPeta.TepiSerang, "BISA DISERANG", 170f);
            Entri(kotak, x, GambarPeta.TepiTerkunci, "TERKUNCI", 120f);
        }

        private static float Entri(RectTransform kotak, float x, Color warna, string teks, float lebar)
        {
            var sw = GayaLayar.Anak(kotak, "Warna_" + teks);
            sw.anchorMin = sw.anchorMax = sw.pivot = new Vector2(0, 0.5f);
            sw.anchoredPosition = new Vector2(x, 0f);
            sw.sizeDelta = new Vector2(14f, 14f);
            var img = sw.gameObject.AddComponent<Image>();
            img.color = warna;
            img.raycastTarget = false;
            var t = GayaLayar.Teks(kotak, "Teks_" + teks, 15, warna, TextAnchor.MiddleLeft, true);
            t.text = teks;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var r = t.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 0.5f);
            r.anchoredPosition = new Vector2(x + 22f, 0f);
            r.sizeDelta = new Vector2(lebar - 22f, 24f);
            return x + lebar;
        }

        /// <summary>Kartu INTELIJEN DAERAH di kanan: kepala tetap (nama, lencana), isi bergulir, dua tombol di bawah.</summary>
        private void BuatKartu(RectTransform ui)
        {
            var kartu = GayaLayar.Anak(ui, "PanelDaerah");
            kartu.anchorMin = new Vector2(1, 0);
            kartu.anchorMax = new Vector2(1, 1);
            kartu.pivot = new Vector2(1, 0.5f);
            kartu.offsetMin = new Vector2(-GeometriPeta.LebarPanel + 24f, 28f);
            kartu.offsetMax = new Vector2(-28f, -28f);
            var bingkai = kartu.gameObject.AddComponent<BingkaiSudut>();
            GayaLayar.GayaKartu(bingkai);
            bingkai.raycastTarget = true;   // kartu menelan klik supaya tidak tembus ke peta

            var kepala = GayaLayar.Teks(kartu, "Kepala", 22, GayaLayar.Cyan, TextAnchor.UpperLeft, true);
            kepala.text = "INTELIJEN DAERAH";
            Atas(kepala.rectTransform, 22f, 20f, 22f, 28f);

            TeksNama = GayaLayar.Teks(kartu, "NamaDaerah", 32, Color.white, TextAnchor.UpperLeft, true);
            TeksNama.horizontalOverflow = HorizontalWrapMode.Wrap;
            Atas(TeksNama.rectTransform, 22f, 50f, 22f, 44f);

            GayaLayar.Pembatas(kartu, "Pembatas1", 22f, 22f, 100f);

            // Lencana tingkat + ancaman.
            var lencana = GayaLayar.Anak(kartu, "Lencana");
            lencana.anchorMin = lencana.anchorMax = lencana.pivot = new Vector2(0, 1);
            lencana.anchoredPosition = new Vector2(22f, -114f);
            lencana.sizeDelta = new Vector2(64f, 74f);
            var bl = lencana.gameObject.AddComponent<BingkaiSudut>();
            bl.Isi = PelukisUi.Alfa(GayaLayar.Hex(0x16243A), 1f);
            bl.IsiBawah = PelukisUi.Alfa(GayaLayar.Hex(0x0C1626), 1f);
            bl.Tepi = GayaLayar.Hex(0x6F8CAB);
            bl.TebalTepi = 2f;
            bl.Pendar = 4f;
            bl.AlfaPendar = 0.25f;
            bl.Potong = 8f;
            bl.PotongSudutBesar = 18f;
            bl.BraketPanjang = 0f;
            bl.Segarkan();
            var warnaStatus = GayaLayar.Anak(lencana, "GarisStatus");   // garis tipis berwarna status di bawah lencana
            warnaStatus.anchorMin = new Vector2(0, 0); warnaStatus.anchorMax = new Vector2(1, 0);
            warnaStatus.pivot = new Vector2(0.5f, 0);
            warnaStatus.offsetMin = new Vector2(14f, 8f); warnaStatus.offsetMax = new Vector2(-14f, 11f);
            _lencana = warnaStatus.gameObject.AddComponent<Image>();
            _lencana.raycastTarget = false;
            var lt = GayaLayar.Teks(lencana, "Label", 11, GayaLayar.TeksRedup, TextAnchor.UpperCenter, true);
            lt.text = "TINGKAT";
            lt.horizontalOverflow = HorizontalWrapMode.Overflow;
            Atas(lt.rectTransform, 0f, 8f, 0f, 14f);
            TeksTingkatLencana = GayaLayar.Teks(lencana, "Angka", 32, Color.white, TextAnchor.MiddleCenter, true);
            TeksTingkatLencana.horizontalOverflow = HorizontalWrapMode.Overflow;
            Atas(TeksTingkatLencana.rectTransform, 0f, 22f, 0f, 40f);

            TeksAncaman = GayaLayar.Teks(kartu, "Ancaman", 20, GayaLayar.Amber, TextAnchor.UpperLeft, true);
            Atas(TeksAncaman.rectTransform, 100f, 122f, 22f, 28f);
            TeksTingkat = GayaLayar.Teks(kartu, "Tingkat", 17, GayaLayar.TeksUtama, TextAnchor.UpperLeft);
            Atas(TeksTingkat.rectTransform, 100f, 152f, 22f, 26f);

            GayaLayar.Pembatas(kartu, "Pembatas2", 22f, 22f, 200f);

            BuatGulir(kartu);

            TombolSerang = GayaLayar.Tombol(kartu, "TombolSerang", "SERANG DAERAH", 26, GayaLayar.Ragam.Utama);
            var rs = (RectTransform)TombolSerang.transform;
            rs.anchorMin = new Vector2(0, 0); rs.anchorMax = new Vector2(1, 0); rs.pivot = new Vector2(0.5f, 0);
            rs.offsetMin = new Vector2(22f, 74f); rs.offsetMax = new Vector2(-22f, 142f);
            _teksTombolSerang = TombolSerang.GetComponentInChildren<Text>();
            TombolSerang.onClick.AddListener(Serang);

            TombolJatim = GayaLayar.Tombol(kartu, "TombolJatim", "BUKA DI PETA JATIM", 17, GayaLayar.Ragam.Netral);
            var rj = (RectTransform)TombolJatim.transform;
            rj.anchorMin = new Vector2(0, 0); rj.anchorMax = new Vector2(1, 0); rj.pivot = new Vector2(0.5f, 0);
            rj.offsetMin = new Vector2(22f, 152f); rj.offsetMax = new Vector2(-22f, 204f);
            TombolJatim.onClick.AddListener(BukaPetaJatim);

            TombolUlang = GayaLayar.Tombol(kartu, "TombolUlang", "MULAI DARI AWAL", 16, GayaLayar.Ragam.Netral);
            var ru = (RectTransform)TombolUlang.transform;
            ru.anchorMin = new Vector2(0, 0); ru.anchorMax = new Vector2(1, 0); ru.pivot = new Vector2(0.5f, 0);
            ru.offsetMin = new Vector2(22f, 24f); ru.offsetMax = new Vector2(-22f, 62f);
            TombolUlang.onClick.AddListener(() => Dialog.SetActive(true));
        }

        /// <summary>
        /// Isi kartu di area bergulir: tumpukan teks (status, tetangga, rincian) yang tingginya mengikuti isi (VerticalLayoutGroup + ContentSizeFitter),
        /// dipotong RectMask2D, digulir roda mouse atau seret. Teks yang panjang tidak menimpa tombol di bawahnya.
        /// </summary>
        private void BuatGulir(RectTransform kartu)
        {
            var go = GayaLayar.Anak(kartu, "GulirRincian");
            GayaLayar.Meregang(go, 22f, 154f, 22f, 212f);
            var alas = go.gameObject.AddComponent<Image>();   // hampir bening, supaya area ini menerima roda mouse
            alas.color = new Color(0f, 0f, 0f, 0.01f);
            go.gameObject.AddComponent<RectMask2D>();

            var isi = GayaLayar.Anak(go, "Isi");
            isi.anchorMin = new Vector2(0, 1);
            isi.anchorMax = new Vector2(1, 1);
            isi.pivot = new Vector2(0.5f, 1);
            isi.anchoredPosition = Vector2.zero;
            isi.sizeDelta = Vector2.zero;
            var tumpuk = isi.gameObject.AddComponent<VerticalLayoutGroup>();
            tumpuk.childControlWidth = true;
            tumpuk.childControlHeight = true;
            tumpuk.childForceExpandWidth = true;
            tumpuk.childForceExpandHeight = false;
            tumpuk.spacing = 3f;
            tumpuk.padding = new RectOffset(0, 6, 0, 4);
            var pas = isi.gameObject.AddComponent<ContentSizeFitter>();
            pas.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            pas.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Judulan(isi, "STATUS", 0f);
            TeksStatus = GayaLayar.Teks(isi, "Status", 22, GayaLayar.Amber, TextAnchor.UpperLeft, true);
            TeksKeterangan = GayaLayar.Teks(isi, "Keterangan", 16, GayaLayar.TeksRedup, TextAnchor.UpperLeft);
            Judulan(isi, "BERTETANGGA", 8f);
            TeksTetangga = GayaLayar.Teks(isi, "Tetangga", 17, GayaLayar.TeksUtama, TextAnchor.UpperLeft);
            Judulan(isi, "RINCIAN", 8f);
            TeksRincian = GayaLayar.Teks(isi, "Rincian", 17, GayaLayar.Hex(0xC9D8E2), TextAnchor.UpperLeft);

            GulirRincian = go.gameObject.AddComponent<ScrollRect>();
            GulirRincian.viewport = go;
            GulirRincian.content = isi;
            GulirRincian.horizontal = false;
            GulirRincian.vertical = true;
            GulirRincian.movementType = ScrollRect.MovementType.Clamped;
            GulirRincian.scrollSensitivity = 40f;
        }

        private static void Judulan(RectTransform isi, string teks, float jarakAtas)
        {
            var t = GayaLayar.Teks(isi, "Judul_" + teks, 14, GayaLayar.TeksRedup, TextAnchor.LowerLeft, true);
            t.text = teks;
            var le = t.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 16f + jarakAtas;
            le.preferredHeight = 16f + jarakAtas;
        }

        private void BuatDialog(RectTransform ui)
        {
            var hasil = DialogKonfirmasi.Buat(ui, "DialogUlang", "MULAI DARI AWAL", "Hapus progres kampanye dan mulai dari Lamongan saja?",
                "Ya, mulai ulang", "Batal", MulaiUlang, null, true);
            Dialog = hasil.Akar;
            Dialog.SetActive(false);
        }

        /// <summary>Letakkan di dalam induk dari kiri atas: jarak kiri, atas, kanan, dan tinggi tetap (lebar meregang).</summary>
        private static void Atas(RectTransform rt, float kiri, float atas, float kanan, float tinggi)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = new Vector2(kiri, -atas - tinggi);
            rt.offsetMax = new Vector2(-kanan, -atas);
        }

        /// <summary>Letakkan di kiri atas dengan lebar dan tinggi tetap.</summary>
        private static void Atur(RectTransform rt, float x, float yDariAtas, float lebar, float tinggi)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -yDariAtas);
            rt.sizeDelta = new Vector2(lebar, tinggi);
        }
    }
}
