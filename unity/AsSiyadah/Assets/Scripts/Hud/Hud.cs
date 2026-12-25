using System;
using System.Collections.Generic;
using AsSiyadah.Inti;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// HUD pertempuran (padanan <c>skrip/modul/hud.gd</c>): bilah bahan yang membungkus baris, minimap, tombol "Peta" dan "Suara",
    /// info pilihan, tema tombol dan panel, serta penataan ulang label HUD milik modul lain. Dipasang oleh modul tampilan:
    /// <code>var hud = new GameObject("Hud").AddComponent&lt;Hud&gt;(); hud.Pasang(Dunia, Ui, Dunia.Kamera, this);</code>
    ///
    /// <para><b>Label modul lain yang ditata ulang (dicari menurut NAMA GameObject di bawah akar UI)</b>:
    /// <c>BarisStatus</c> (peradaban) masuk ke baris info bilah; <c>InfoBantuan</c> (Utama) masuk ke bagian bawah bilah (huruf 13);
    /// <c>BarisBahan</c> (ekonomi) disembunyikan (digantikan bilah ini); <c>Status</c> (Utama) dan <c>PeringatanNuklir</c> (peradaban)
    /// diturunkan mengikuti tinggi bilah (Status = bawah bilah + 10, PeringatanNuklir = Status + 36). Label yang belum ada dicari lagi
    /// tiap 0,12 detik, jadi urutan pembuatan tidak penting. Peringatan/Status dipaksa berjangkar atas (y) bila belum.</para>
    ///
    /// <para>Klik pada HUD tidak tembus ke seleksi unit: minimap, tombol, dan chip bahan memakai Graphic yang menerima raycast, sehingga
    /// <see cref="Pilihan"/> (yang memeriksa <c>UiBantu.PenunjukDiAtasUi</c>) mengabaikannya. Latar bilah sengaja tidak menerima klik
    /// (sama dengan Godot: MOUSE_FILTER_IGNORE). Semua waktu memakai waktu tak berskala (HUD tetap hidup saat <c>Time.timeScale = 0</c>).</para>
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class Hud : MonoBehaviour, IHud
    {
        /// <summary>Sisi minimap (satuan kanvas).</summary>
        public const float UkuranMinimap = 200f;
        /// <summary>Lapik bingkai bergaya di sekeliling minimap (label <see cref="InfoDaerah"/> naik sebesar ini).</summary>
        public const float LapikBingkaiMinimap = 10f;
        private const float JedaSegar = 0.12f;
        private const float JedaPetunjuk = 0.5f;

        private static readonly Dictionary<string, Color> _warnaBahan = new Dictionary<string, Color>
        {
            { "pangan", new Color(0.9f, 0.25f, 0.32f) }, { "kayu", new Color(0.62f, 0.42f, 0.2f) },
            { "emas", new Color(1.0f, 0.8f, 0.2f) }, { "batu", new Color(0.72f, 0.72f, 0.76f) },
            { "minyak", new Color(0.12f, 0.12f, 0.18f) }, { "uranium", new Color(0.45f, 1.0f, 0.25f) },
        };

        /// <summary>Warna baris status (bangunan khas, riset, nuklir) di bilah atas: amber terang.</summary>
        public static readonly Color WarnaStatus = new Color(1f, 0.76f, 0.29f);
        /// <summary>Warna baris petunjuk tombol di bilah atas: redup halus.</summary>
        public static readonly Color WarnaBantuan = new Color(0.52f, 0.63f, 0.71f);

        public static Color WarnaBahan(string bahan) => _warnaBahan.TryGetValue(bahan, out var c) ? c : Color.white;

        /// <summary>Dipanggil saat tombol "Peta" ditekan kedua kali (konfirmasi). Bawaan: <c>Sesi.KeKampanye</c> (waktu dilanjutkan lalu memuat peta kampanye). Diganti oleh uji.</summary>
        public Action KePeta = Sesi.KeKampanye;

        public Dunia Dunia { get; private set; }
        public RectTransform Ui { get; private set; }
        public KameraRts Kamera { get; private set; }
        public Modul Tampilan { get; private set; }
        public Pilihan Pilihan { get; private set; }

        // ----- elemen (dibaca uji dan agent lain)
        public RectTransform Bilah { get; private set; }
        public RectTransform Minimap { get; private set; }
        public Button TombolPeta { get; private set; }
        public Button TombolSuara { get; private set; }
        /// <summary>Tombol "Menu" bilah atas: membuka menu jeda (satu-satunya tombol Menu di pertempuran).</summary>
        public Button TombolMenu { get; private set; }
        public Text TeksTerpilih { get; private set; }
        /// <summary>Jarak (satuan kanvas) dari tepi atas ke dasar bilah + 10: tempat label Status.</summary>
        public float TepiBawahBilah { get; private set; }
        /// <summary>Alfa kilat putih sekarang (0 = tak tampak).</summary>
        public float AlfaKilat => _putih != null ? _putih.color.a : 0f;
        public bool KonfirmasiPeta => _yakin > 0f;
        public static bool SuaraMati => AudioListener.volume <= 0f;

        private sealed class Chip
        {
            public RectTransform Rt;
            public Text Label;
            public Text Nama;
            public Image Ikon;
            public float LebarMin;
        }

        private readonly Dictionary<string, Chip> _chip = new Dictionary<string, Chip>();
        private readonly List<Chip> _urutChip = new List<Chip>();
        private Chip _pop;
        private RectTransform _akar;
        private Text _barisStatus, _bantuan, _lama, _status, _peringatan;
        private GrafikMinimap _gambarMinimap;
        private RectTransform _bingkaiMinimap, _atasMinimap;
        private Image _pemisah;
        private Image _putih;
        private float _kilatSisa, _kilatLama = 1f;
        private float _yakin;
        private float _segar;
        private bool _tarik;
        private Vector2 _kanvasTerakhir;
        private bool _tersusun;
        private readonly List<Button> _daftarTombol = new List<Button>();
        private readonly List<Entitas> _hitungDaftar = new List<Entitas>();
        private readonly Dictionary<string, int> _hitung = new Dictionary<string, int>();
        private readonly List<string> _urutJenis = new List<string>();

        // petunjuk (tooltip)
        private RectTransform _petunjukRt;
        private Text _petunjukTeks;
        private PetunjukHud _petunjuk;
        private float _tungguPetunjuk;
        private bool _petunjukTampil;

        // ------------------------------------------------------------------ pasang

        /// <summary>
        /// Pasang HUD. <paramref name="tampilan"/> (modul tampilan) boleh null (uji). Kontrak ini tetap.
        /// </summary>
        public void Pasang(Dunia dunia, RectTransform ui, KameraRts kamera, Modul tampilan)
        {
            Dunia = dunia;
            Ui = ui;
            Kamera = kamera;
            Tampilan = tampilan;
            Pilihan = dunia.Pilihan;

            _akar = (RectTransform)transform;
            _akar.SetParent(ui, false);
            _akar.anchorMin = Vector2.zero;
            _akar.anchorMax = Vector2.one;
            _akar.pivot = Vector2.zero;
            _akar.offsetMin = Vector2.zero;
            _akar.offsetMax = Vector2.zero;

            MenuJeda.TahanTombolKecil();   // satu tombol Menu: milik bilah HUD ini
            BuatBilah();
            BuatTombol();
            BuatMinimap();
            BuatKilat();
            BuatPetunjuk();
            _akar.SetAsLastSibling();

            dunia.Pemain.Berubah += Segarkan;
            dunia.Selesai += SaatSelesai;
            Tik();
        }

        private void OnDestroy()
        {
            MenuJeda.LepasTombolKecil();
            if (Dunia != null)
            {
                if (Dunia.DaftarTim != null && Dunia.DaftarTim.Length > Tim.Pemain) Dunia.Pemain.Berubah -= Segarkan;
                Dunia.Selesai -= SaatSelesai;
            }
        }

        private void SaatSelesai(bool pemainMenang)
        {
            if (TombolPeta != null) TombolPeta.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ pembangunan elemen

        private static RectTransform Anak(string nama, Transform induk)
        {
            var go = new GameObject(nama, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(induk, false);
            return rt;
        }

        /// <summary>Jangkar kiri-atas, pivot kiri-atas: posisi (x, y) diukur ke kanan dan ke BAWAH dari pojok induk.</summary>
        private static void Taruh(RectTransform rt, float x, float y, float lebar, float tinggi)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(lebar, tinggi);
        }

        private void BuatBilah()
        {
            Bilah = Anak("Bilah", _akar);
            Bilah.anchorMin = new Vector2(0, 1);
            Bilah.anchorMax = new Vector2(1, 1);
            Bilah.pivot = new Vector2(0, 1);
            var latar = Bilah.gameObject.AddComponent<Image>();
            latar.sprite = GayaHud.Panel;
            latar.type = Image.Type.Sliced;
            latar.raycastTarget = false;   // MOUSE_FILTER_IGNORE di Godot

            foreach (var bahan in Data.Bahan)
                BuatChip(bahan, 48f, Kapital(bahan), Kapital(bahan));
            _pop = BuatChip("pop", 64f, "Penduduk / batas penduduk", "Penduduk");

            var pemisah = Anak("Pemisah", Bilah);
            _pemisah = pemisah.gameObject.AddComponent<Image>();
            _pemisah.color = GayaFuturistik.DenganAlfa(GayaFuturistik.Cyan, 0.35f);
            _pemisah.raycastTarget = false;

            TeksTerpilih = GayaFuturistik.Label(Bilah, "Terpilih", 18, GayaFuturistik.Bobot.SemiTebal, GayaFuturistik.Teks, TextAnchor.MiddleLeft);
            TeksTerpilih.horizontalOverflow = HorizontalWrapMode.Wrap;
            TeksTerpilih.raycastTarget = false;
        }

        private static string Kapital(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        private Chip BuatChip(string jenis, float lebarMin, string petunjuk, string caption)
        {
            var rt = Anak("Chip_" + jenis, Bilah);
            var area = rt.gameObject.AddComponent<Image>();   // transparan; hanya untuk menerima penunjuk (tooltip)
            area.color = new Color(0, 0, 0, 0);
            area.raycastTarget = true;
            var p = rt.gameObject.AddComponent<PetunjukHud>();
            p.Hud = this;
            p.Teks = petunjuk;

            var ikonRt = Anak("Ikon", rt);
            Taruh(ikonRt, 0, 2, 28, 28);
            var ikon = ikonRt.gameObject.AddComponent<Image>();
            ikon.raycastTarget = false;
            ikon.preserveAspect = true;
            if (jenis == "pop")
            {
                ikon.sprite = GayaFuturistik.IkonPenduduk();
                ikon.color = new Color(0.45f, 0.82f, 1f);
            }
            else ikon.sprite = GayaFuturistik.IkonBahan(jenis);

            var nama = GayaFuturistik.Label(rt, "Nama", 12, GayaFuturistik.Bobot.Sedang, GayaFuturistik.Redup);
            nama.text = caption.ToUpperInvariant();
            var label = GayaFuturistik.Label(rt, "Angka", 21, GayaFuturistik.Bobot.SemiTebal, Color.white);

            var c = new Chip { Rt = rt, Label = label, Nama = nama, Ikon = ikon, LebarMin = lebarMin };
            _chip[jenis] = c;
            _urutChip.Add(c);
            return c;
        }

        private void BuatTombol()
        {
            TombolPeta = BuatTombolHud("TombolPeta", "Peta", "Kembali ke peta kampanye. Pertempuran ini ditinggalkan dan daerahnya tidak direbut.", KlikPeta);
            TombolSuara = BuatTombolHud("TombolSuara", "", "Suara dan musik nyala atau mati (tombol M)", KlikSuara);
            TombolMenu = BuatTombolHud("TombolMenu", "Menu", "Menu jeda: lanjut, layar penuh, keluar dari game (Esc atau F10)", () => MenuJeda.Buat().Buka());
            SegarkanSuara();
        }

        private Button BuatTombolHud(string nama, string teks, string petunjuk, UnityEngine.Events.UnityAction klik)
        {
            var b = GayaFuturistik.Tombol(_akar, teks, GayaFuturistik.JenisTombol.Grafit, new Vector2(80f, 36f), klik, nama, 18);
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(1, 1);
            var p = rt.gameObject.AddComponent<PetunjukHud>();
            p.Hud = this;
            p.Teks = petunjuk;
            return b;
        }

        /// <summary>
        /// Titik sambung medan Jatim (KOSONG di P0): paket kamera/minimap membuat minimap berbentuk Jatim di sini (isi <see cref="Minimap"/>).
        /// Sampai itu ada, medan Jatim tanpa minimap (minimap arena 100 x 100 tidak berarti di sana).
        /// </summary>
        private void BuatMinimapJatim() => Minimap = MinimapJatim.Buat(_akar, this).Area;

        private void BuatMinimap()
        {
            if (Dunia.Medan)
            {
                BuatMinimapJatim();
                return;
            }
            Minimap = Anak("Minimap", _akar);
            // Pojok kanan-bawah (jarak 12 dari tepi). Pivot kiri-bawah: koordinat lokal = satuan dari pojok kiri-bawah minimap.
            Minimap.anchorMin = Minimap.anchorMax = new Vector2(1, 0);
            Minimap.pivot = new Vector2(0, 0);
            Minimap.anchoredPosition = new Vector2(-12 - UkuranMinimap, 12);
            Minimap.sizeDelta = new Vector2(UkuranMinimap, UkuranMinimap);
            _gambarMinimap = Minimap.gameObject.AddComponent<GrafikMinimap>();
            _gambarMinimap.Hud = this;
            _gambarMinimap.raycastTarget = true;
            var p = Minimap.gameObject.AddComponent<PetunjukHud>();
            p.Hud = this;
            p.Teks = "Klik atau seret: pindah kamera. Klik kanan: perintah jalan.";
            var t = Minimap.gameObject.AddComponent<PenangkapMinimap>();
            t.Hud = this;
            // Rintangan (batu dan hutan) yang bukan alas bangunan, diambil sekali (seperti Godot).
            foreach (var r in Dunia.Peta.Rintangan)
            {
                bool bangunan = false;
                foreach (var b in Dunia.DaftarBangunan)
                    if (b != null && b.Alas() == r) { bangunan = true; break; }
                if (!bangunan) _gambarMinimap.Medan.Add(r);
            }
        }

        /// <summary>
        /// Bingkai minimap bergaya (persegi sudut dipotong, penanda tepi, tombol +/-): dipasang di sekeliling <see cref="Minimap"/> apa pun isinya
        /// (arena atau Jatim) dan diselaraskan tiap segar. Area dalam netral: isi minimap digambar paket lain, bingkai hanya di tepi.
        /// </summary>
        private void SelarasBingkaiMinimap()
        {
            if (Minimap == null) return;
            const float lapik = LapikBingkaiMinimap;
            if (_bingkaiMinimap == null)
            {
                _bingkaiMinimap = Anak("BingkaiMinimap", Minimap.parent);
                GayaFuturistik.Panel(_bingkaiMinimap, GayaFuturistik.JenisPanel.Minimap, true);   // menelan klik di pinggirannya
                _atasMinimap = Anak("PenandaMinimap", Minimap.parent);
                // Penanda sudut tipis di atas isi minimap, dan tombol zoom kamera (+/-) di pojok kanan-bawah bingkai.
                GayaFuturistik.PasangSudut(_atasMinimap, GayaFuturistik.Amber, 14f, 4f);
                var plus = GayaFuturistik.Tombol(_atasMinimap, "+", GayaFuturistik.JenisTombol.Grafit, new Vector2(24f, 24f), () => { if (Kamera != null) Kamera.Zoom(-1); }, "ZoomMasuk", 17);
                var minus = GayaFuturistik.Tombol(_atasMinimap, "-", GayaFuturistik.JenisTombol.Grafit, new Vector2(24f, 24f), () => { if (Kamera != null) Kamera.Zoom(1); }, "ZoomKeluar", 17);
                PasangZoom((RectTransform)plus.transform, 0, "Dekatkan kamera (roda tetikus ke depan)");
                PasangZoom((RectTransform)minus.transform, 1, "Jauhkan kamera (roda tetikus ke belakang)");
                int idx = Minimap.GetSiblingIndex();
                _bingkaiMinimap.SetSiblingIndex(idx);
                _atasMinimap.SetSiblingIndex(Minimap.GetSiblingIndex() + 1);
            }
            foreach (var rt in new[] { _bingkaiMinimap, _atasMinimap })
            {
                rt.anchorMin = Minimap.anchorMin;
                rt.anchorMax = Minimap.anchorMax;
                rt.pivot = Minimap.pivot;
                float pad = rt == _bingkaiMinimap ? lapik : 0f;
                rt.offsetMin = Minimap.offsetMin - new Vector2(pad, pad);
                rt.offsetMax = Minimap.offsetMax + new Vector2(pad, pad);
            }
        }

        private void PasangZoom(RectTransform rt, int urut, string petunjuk)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(1, 0);
            rt.pivot = new Vector2(1, 0);
            rt.anchoredPosition = new Vector2(-5f, 5f + urut * 28f);
            var p = rt.gameObject.AddComponent<PetunjukHud>();
            p.Hud = this;
            p.Teks = petunjuk;
        }

        private void BuatKilat()
        {
            var rt = Anak("KilatPutih", _akar);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            _putih = rt.gameObject.AddComponent<Image>();
            _putih.color = new Color(1, 1, 1, 0);
            _putih.raycastTarget = false;
        }

        private void BuatPetunjuk()
        {
            _petunjukRt = Anak("Petunjuk", _akar);
            _petunjukRt.anchorMin = _petunjukRt.anchorMax = Vector2.zero;
            _petunjukRt.pivot = new Vector2(0, 1);
            var latar = _petunjukRt.gameObject.AddComponent<Image>();
            latar.sprite = GayaFuturistik.SpritePanel(GayaFuturistik.JenisPanel.Tooltip);
            latar.type = Image.Type.Sliced;
            latar.raycastTarget = false;
            _petunjukTeks = GayaFuturistik.Label(_petunjukRt, "Teks", 15, GayaFuturistik.Bobot.Sedang, GayaFuturistik.Teks);
            _petunjukRt.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ API publik

        /// <summary>Kilat putih layar penuh yang memudar selama <paramref name="lama"/> detik (ease-out kuadrat, padanan kilat_putih).</summary>
        public void KilatPutih(float lama)
        {
            if (_putih == null) return;
            _putih.color = Color.white;
            _kilatLama = Mathf.Max(lama, 0.0001f);
            _kilatSisa = lama;
        }

        /// <summary>Klik tombol "Peta": klik pertama minta konfirmasi 3 detik, klik kedua kembali ke peta kampanye.</summary>
        public void KlikPeta()
        {
            if (_yakin > 0f)
            {
                KePeta?.Invoke();
                return;
            }
            _yakin = 3.0f;
            TeksTombol(TombolPeta).text = "Yakin?";
        }

        /// <summary>Klik tombol "Suara": bisukan atau nyalakan semua suara (Godot: AudioServer.set_bus_mute(0, ...)).</summary>
        public void KlikSuara()
        {
            AudioListener.volume = SuaraMati ? 1f : 0f;
            SegarkanSuara();
        }

        /// <summary>Pindahkan kamera ke titik minimap (koordinat piksel minimap gaya Godot: asal kiri-atas).</summary>
        public void MinimapKe(Vector2 p)
        {
            if (Kamera == null) return;
            var t = MinimapDunia(p);
            var pos = Kamera.transform.position;
            Kamera.transform.position = new Vector3(t.x, pos.y, t.z);
        }

        /// <summary>Klik kanan di minimap: perintah yang sama dengan klik kanan di peta (penangan modul dulu, lalu jalan berformasi).</summary>
        public void PerintahDariMinimap(Vector3 titik)
        {
            if (Pilihan == null) return;
            Pilihan.PerintahKanan(titik);
        }

        /// <summary>
        /// Titik dunia (x, z) ke piksel minimap (asal kiri-atas; z positif = ke bawah, markas pemain di bawah).
        /// SUMBU X DICERMINKAN dibanding Godot (x_minimap = (50 - x) * 2, bukan (x + 50) * 2): Unity kidal, sehingga dengan kamera di sisi +Z
        /// menghadap -Z, kanan layar = -X dunia. Dengan cermin ini kiri-kanan minimap sama dengan kiri-kanan layar (seperti di Godot,
        /// tempat kanan layar = +X); tanpanya klik di kanan minimap menggeser kamera ke kiri layar.
        /// </summary>
        public static Vector2 MinimapTitik(float x, float z)
        {
            float f = UkuranMinimap / (Peta.Setengah * 2f);
            return new Vector2((Peta.Setengah - x) * f, (z + Peta.Setengah) * f);
        }

        /// <summary>Piksel minimap (asal kiri-atas) ke titik dunia di tanah, dijepit ke dalam peta (kebalikan <see cref="MinimapTitik"/>).</summary>
        public static Vector3 MinimapDunia(Vector2 p)
        {
            float f = Peta.Setengah * 2f / UkuranMinimap;
            return new Vector3(Mathf.Clamp(Peta.Setengah - p.x * f, -Peta.Setengah, Peta.Setengah), 0f,
                Mathf.Clamp(p.y * f - Peta.Setengah, -Peta.Setengah, Peta.Setengah));
        }

        /// <summary>Ukuran kanvas (satuan) untuk layar piksel tertentu: mode Expand 1600x900 (lihat <see cref="UiBantu"/>).</summary>
        public static Vector2 KanvasUntuk(float lebarLayar, float tinggiLayar)
        {
            float skala = Mathf.Min(lebarLayar / UiBantu.LebarAcuan, tinggiLayar / UiBantu.TinggiAcuan);
            return new Vector2(lebarLayar / skala, tinggiLayar / skala);
        }

        /// <summary>
        /// Kerucut pandang kamera di minimap: empat pojok layar yang jatuh di tanah, dalam piksel minimap (asal kiri-atas), dijepit ke minimap.
        /// Mengembalikan false (dan mengosongkan <paramref name="hasil"/>) bila ada pojok yang tidak mengenai tanah (kamera menengadah), seperti Godot.
        /// </summary>
        public bool KerucutPandang(List<Vector2> hasil)
        {
            hasil.Clear();
            if (Kamera == null || Kamera.Kamera == null) return false;
            float lebar = Kamera.Kamera.pixelWidth, tinggi = Kamera.Kamera.pixelHeight;
            // Urutan Godot: kiri-atas, kanan-atas, kanan-bawah, kiri-bawah (layar Unity berasal dari kiri-bawah).
            for (int i = 0; i < 4; i++)
            {
                var pojok = i == 0 ? new Vector2(0, tinggi) : i == 1 ? new Vector2(lebar, tinggi) : i == 2 ? new Vector2(lebar, 0) : Vector2.zero;
                var t = Kamera.TitikTanah(pojok);
                if (t == null) continue;
                var q = MinimapTitik(t.Value.x, t.Value.z);
                hasil.Add(new Vector2(Mathf.Clamp(q.x, 0f, UkuranMinimap), Mathf.Clamp(q.y, 0f, UkuranMinimap)));
            }
            if (hasil.Count != 4) { hasil.Clear(); return false; }
            return true;
        }

        internal void MinimapTekan(PointerEventData e)
        {
            if (!LokalMinimap(e.position, out var p)) return;
            if (e.button == PointerEventData.InputButton.Left)
            {
                _tarik = true;
                MinimapKe(p);
            }
            else if (e.button == PointerEventData.InputButton.Right)
            {
                PerintahDariMinimap(MinimapDunia(p));
            }
        }

        internal void MinimapLepas(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) _tarik = false;
        }

        private bool LokalMinimap(Vector2 layar, out Vector2 p)
        {
            p = default;
            if (Minimap == null) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Minimap, layar, null, out var lokal)) return false;
            p = new Vector2(lokal.x, UkuranMinimap - lokal.y);   // pivot kiri-bawah -> asal kiri-atas
            return true;
        }

        // ------------------------------------------------------------------ petunjuk (tooltip)

        internal void MasukPetunjuk(PetunjukHud p)
        {
            _petunjuk = p;
            _tungguPetunjuk = 0f;
            _petunjukTampil = false;
        }

        internal void KeluarPetunjuk(PetunjukHud p)
        {
            if (_petunjuk != p) return;
            _petunjuk = null;
            _petunjukTampil = false;
            if (_petunjukRt != null) _petunjukRt.gameObject.SetActive(false);
        }

        private void LangkahPetunjuk(float dt)
        {
            if (_petunjuk == null || string.IsNullOrEmpty(_petunjuk.Teks) || _petunjukTampil) return;
            _tungguPetunjuk += dt;
            if (_tungguPetunjuk < JedaPetunjuk) return;
            _petunjukTampil = true;
            // Ukur dulu satu baris, bungkus pada 400 satuan.
            _petunjukTeks.horizontalOverflow = HorizontalWrapMode.Overflow;
            _petunjukTeks.text = GayaFuturistik.FormatTooltip(_petunjuk.Teks);
            float lebar = Mathf.Min(_petunjukTeks.preferredWidth, 400f);
            _petunjukTeks.horizontalOverflow = HorizontalWrapMode.Wrap;
            Taruh(_petunjukTeks.rectTransform, 12, 8, lebar, 10);
            float tinggi = TinggiBungkus(_petunjukTeks, lebar);
            var ukuran = new Vector2(lebar + 24, tinggi + 16);
            _petunjukRt.sizeDelta = ukuran;
            var layar = Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_akar, layar, null, out var lokal);
            float x = Mathf.Clamp(lokal.x + 8f, 4f, Mathf.Max(4f, _akar.rect.width - ukuran.x - 4f));
            float y = lokal.y - 14f;
            if (y - ukuran.y < 4f) y = lokal.y + ukuran.y + 14f;   // tak muat di bawah penunjuk: taruh di atasnya
            _petunjukRt.anchoredPosition = new Vector2(x, y);
            _petunjukRt.SetAsLastSibling();
            _petunjukRt.gameObject.SetActive(true);
        }

        // ------------------------------------------------------------------ tiap bingkai

        private void Update()
        {
            if (Dunia == null) return;
            Langkah(Time.unscaledDeltaTime);
        }

        /// <summary>Satu langkah HUD selama <paramref name="dt"/> detik (dipanggil Update dengan waktu tak berskala; uji boleh memanggil langsung).</summary>
        public void Langkah(float dt)
        {
            if (Dunia == null) return;
            if (_yakin > 0f)
            {
                _yakin -= dt;
                if (_yakin <= 0f) TeksTombol(TombolPeta).text = "Peta";
            }
            if (_kilatSisa > 0f)
            {
                _kilatSisa -= dt;
                float p = 1f - Mathf.Clamp01(_kilatSisa / _kilatLama);
                float a = (1f - p) * (1f - p);                 // TRANS_QUAD, EASE_OUT: alfa = (1 - p)^2
                _putih.color = new Color(1, 1, 1, _kilatSisa > 0f ? a : 0f);
            }
            if (_tarik)
            {
                var tetikus = Mouse.current;
                if (tetikus != null)
                {
                    if (!tetikus.leftButton.isPressed) _tarik = false;
                    else if (LokalMinimap(tetikus.position.ReadValue(), out var p)) MinimapKe(p);
                }
            }
            LangkahPetunjuk(dt);

            _segar -= dt;
            var kanvas = UkuranKanvas();
            if (_segar <= 0f)
            {
                _segar = JedaSegar;
                Tik();
            }
            else if (kanvas != _kanvasTerakhir)
            {
                Susun(kanvas);
            }
            PosisiPesan();
        }

        private void Tik()
        {
            Pindai();
            Segarkan();
            SegarkanSuara();
            if (_gambarMinimap != null) _gambarMinimap.SetVerticesDirty();
            SelarasBingkaiMinimap();
            InfoPilihan();
            TemaiTombol();
            Susun(UkuranKanvas());
        }

        private Vector2 UkuranKanvas()
        {
            if (Ui != null)
            {
                var r = Ui.rect;
                if (r.width > 100f && r.height > 100f) return r.size;
            }
            float w = Screen.width, h = Screen.height;
            if (w <= 0f || h <= 0f) { w = UiBantu.LebarAcuan; h = UiBantu.TinggiAcuan; }
            return KanvasUntuk(w, h);
        }

        // ------------------------------------------------------------------ isi

        private void Segarkan()
        {
            if (Dunia == null || _urutChip.Count == 0) return;
            var tim = Dunia.Pemain;
            foreach (var bahan in Data.Bahan)
                _chip[bahan].Label.text = tim.Stok[bahan].ToString();
            _pop.Label.text = tim.Pop + "/" + tim.PopBatas;
            bool penuh = tim.Pop >= tim.PopBatas;
            _pop.Label.color = penuh ? new Color(1.0f, 0.6f, 0.3f) : Color.white;
        }

        private void SegarkanSuara()
        {
            if (TombolSuara != null) TeksTombol(TombolSuara).text = SuaraMati ? "Suara: mati" : "Suara: nyala";
        }

        private static Text TeksTombol(Button b) => b.GetComponentInChildren<Text>(true);

        private void InfoPilihan()
        {
            if (Pilihan == null) { TeksTerpilih.text = ""; return; }
            var daftar = Pilihan.EntitasTerpilih();
            if (daftar.Count == 0)
            {
                TeksTerpilih.text = "";
                return;
            }
            if (daftar.Count == 1 && daftar[0] is Bangunan b)
            {
                string teks = Data.Bangunan[b.Jenis].Nama + "  " + Mathf.CeilToInt(b.Hp) + "/" + Mathf.CeilToInt(b.HpMaks);
                if (!b.Selesai()) teks += "  dibangun " + (int)(b.Kemajuan * 100f) + "%";
                TeksTerpilih.text = teks;
                return;
            }
            _hitung.Clear();
            _urutJenis.Clear();
            foreach (var e in daftar)
            {
                string nama = NamaJenis(e);
                if (_hitung.TryGetValue(nama, out int n)) _hitung[nama] = n + 1;
                else { _hitung[nama] = 1; _urutJenis.Add(nama); }
            }
            var bagian = new string[_urutJenis.Count];
            for (int i = 0; i < bagian.Length; i++) bagian[i] = _hitung[_urutJenis[i]] + " " + _urutJenis[i];
            TeksTerpilih.text = "Dipilih " + daftar.Count + ": " + string.Join(", ", bagian);
        }

        private static string NamaJenis(Entitas e)
        {
            // Godot hanya memakai Data.UNIT di sini (bangunan di antara pilihan banyak akan galat); kita tampilkan nama bangunan.
            if (e is Bangunan) return Data.Bangunan[e.Jenis].Nama;
            return Data.Unit[e.Jenis].Nama;
        }

        // ------------------------------------------------------------------ label modul lain

        private Text Cari(string nama)
        {
            var t = Ui != null ? Ui.Find(nama) : null;
            return t != null ? t.GetComponent<Text>() : null;
        }

        private void Pindai()
        {
            if (_barisStatus == null)
            {
                _barisStatus = Cari("BarisStatus");
                if (_barisStatus != null)
                {
                    _barisStatus.rectTransform.SetParent(Bilah, false);
                    _barisStatus.horizontalOverflow = HorizontalWrapMode.Wrap;
                    _barisStatus.verticalOverflow = VerticalWrapMode.Overflow;
                    _barisStatus.alignment = TextAnchor.UpperLeft;
                    GayaFuturistik.GayaiLabel(_barisStatus, GayaFuturistik.Bobot.SemiTebal, WarnaStatus, 17);
                    _barisStatus.raycastTarget = false;
                }
            }
            if (_bantuan == null)
            {
                _bantuan = Cari("InfoBantuan");
                if (_bantuan != null)
                {
                    _bantuan.rectTransform.SetParent(Bilah, false);
                    _bantuan.horizontalOverflow = HorizontalWrapMode.Wrap;
                    _bantuan.verticalOverflow = VerticalWrapMode.Overflow;
                    _bantuan.alignment = TextAnchor.UpperLeft;
                    GayaFuturistik.GayaiLabel(_bantuan, GayaFuturistik.Bobot.Sedang, WarnaBantuan, 14);
                    _bantuan.raycastTarget = false;
                }
            }
            if (_lama == null)
            {
                // Baris bahan milik modul ekonomi digantikan bilah ini (visible = false).
                _lama = Cari("BarisBahan");
                if (_lama != null) _lama.enabled = false;
            }
            if (_status == null) _status = Cari("Status");
            if (_peringatan == null) _peringatan = Cari("PeringatanNuklir");
        }

        private static void PastikanJangkarAtas(RectTransform rt)
        {
            if (rt.anchorMin.y == 1f && rt.anchorMax.y == 1f && rt.pivot.y == 1f) return;
            rt.anchorMin = new Vector2(rt.anchorMin.x, 1f);
            rt.anchorMax = new Vector2(rt.anchorMax.x, 1f);
            rt.pivot = new Vector2(rt.pivot.x, 1f);
        }

        /// <summary>Pesan di tengah atas ikut turun bila bilah membungkus jadi beberapa baris (Status = bawah bilah + 10; peringatan nuklir +36).</summary>
        private void PosisiPesan()
        {
            if (!_tersusun) return;
            if (_status != null)
            {
                var rt = _status.rectTransform;
                PastikanJangkarAtas(rt);
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -TepiBawahBilah);
            }
            if (_peringatan != null)
            {
                var rt = _peringatan.rectTransform;
                PastikanJangkarAtas(rt);
                rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, -(TepiBawahBilah + 36f));
            }
        }

        // ------------------------------------------------------------------ tema

        /// <summary>Tema Godot berlaku untuk SEMUA Button di jendela; di sini: semua Button di bawah akar UI yang belum ditema.</summary>
        private void TemaiTombol()
        {
            if (Ui == null) return;
            Ui.GetComponentsInChildren(true, _daftarTombol);
            for (int i = 0; i < _daftarTombol.Count; i++) GayaHud.TerapkanTombol(_daftarTombol[i]);
        }

        // ------------------------------------------------------------------ susunan (layout)

        private static float TinggiBaris(Text t)
        {
            var s = t.GetGenerationSettings(new Vector2(100000f, 0f));
            return t.cachedTextGeneratorForLayout.GetPreferredHeight("Ag", s) / t.pixelsPerUnit;
        }

        private static float TinggiBungkus(Text t, float lebar)
        {
            var rt = t.rectTransform;
            rt.sizeDelta = new Vector2(lebar, rt.sizeDelta.y);
            float h = string.IsNullOrEmpty(t.text) ? 0f : t.preferredHeight;
            return Mathf.Max(h, TinggiBaris(t));
        }

        /// <summary>
        /// Susun ulang semua elemen untuk kanvas berukuran <paramref name="kanvas"/> (satuan). Lebar bilah = kanvas - 8 - (190 atau lebih bila
        /// tombol kanan atas lebih lebar), baris bahan membungkus bila tak muat. Publik agar uji bisa menguji ukuran kanvas lain
        /// (ultra lebar 2150x900, lebar kecil 1600x1024) tanpa mengubah resolusi layar.
        /// </summary>
        public void Susun(Vector2 kanvas)
        {
            if (Bilah == null) return;
            _kanvasTerakhir = kanvas;

            // Tombol kanan atas (tumbuh ke kiri): Menu paling kanan, lalu Suara, lalu Peta; tinggi 36; sela 6; tepi 8.
            float lebarMenu = Mathf.Max(72f, TeksTombol(TombolMenu).preferredWidth + 24f);
            float lebarSuara = Mathf.Max(100f, TeksTombol(TombolSuara).preferredWidth + 24f);
            float lebarPeta = Mathf.Max(72f, TeksTombol(TombolPeta).preferredWidth + 24f);
            bool adaPeta = TombolPeta.gameObject.activeSelf;
            AturTombol(TombolMenu, 8f, lebarMenu);
            AturTombol(TombolSuara, 8f + lebarMenu + 6f, lebarSuara);
            if (adaPeta) AturTombol(TombolPeta, 8f + lebarMenu + 6f + lebarSuara + 6f, lebarPeta);
            float jumlahTombol = lebarMenu + 6f + lebarSuara + (adaPeta ? lebarPeta + 6f : 0f);
            // Sisakan 190 di kanan; bila tombol lebih lebar dari itu, bilah mengalah supaya tidak bertumpuk.
            float sisaKanan = Mathf.Max(190f, jumlahTombol + 16f);

            float lebarBilah = Mathf.Max(200f, kanvas.x - 8f - sisaKanan);
            float isi = lebarBilah - 20f;   // margin kiri-kanan 10

            // Baris 1: bahan + penduduk, HFlow (sela datar 18, sela baris 2).
            float x = 0f, yb = 0f, tinggiBaris = 0f;
            foreach (var c in _urutChip)
            {
                float lebarLabel = Mathf.Max(c.LebarMin, c.Label.preferredWidth);
                float w = 32f + lebarLabel;
                float h = Mathf.Max(32f, TinggiBaris(c.Label) + 12f);
                if (x > 0f && x + w > isi)
                {
                    yb += tinggiBaris + 2f;
                    x = 0f;
                    tinggiBaris = 0f;
                }
                Taruh(c.Rt, 10f + x, 6f + yb, w, h);
                Taruh(c.Nama.rectTransform, 32f, 1f, lebarLabel, 13f);
                Taruh(c.Label.rectTransform, 32f, 12f, lebarLabel, h - 12f);
                Taruh(c.Ikon.rectTransform, 0f, (h - 28f) * 0.5f, 28f, 28f);
                x += w + 18f;
                tinggiBaris = Mathf.Max(tinggiBaris, h);
            }
            float tinggi1 = yb + tinggiBaris;

            // Ringkasan pilihan: sebaris dengan bahan bila muat (setelah pemisah tegak), bila tidak turun ke baris 2.
            float sisaBaris = isi - x;
            bool sebaris = yb == 0f && sisaBaris >= 240f;
            _pemisah.gameObject.SetActive(sebaris);
            float y2 = 6f + tinggi1 + 3f;
            float ht = 0f;
            if (sebaris)
            {
                Taruh(_pemisah.rectTransform, 10f + x - 8f, 10f, 1.5f, tinggi1 - 8f);
                ht = tinggi1;
                TeksTerpilih.alignment = TextAnchor.MiddleLeft;
                Taruh(TeksTerpilih.rectTransform, 10f + x + 6f, 6f, sisaBaris - 6f, tinggi1);
            }

            // Baris 2: BarisStatus (kiri) dan, bila tidak sebaris, info pilihan (kanan), melebar sama rata, sela 4.
            float lebarSatu = (_barisStatus != null && !sebaris) ? (isi - 4f) * 0.5f : isi;
            lebarSatu = Mathf.Max(120f, lebarSatu);
            float hz = 0f;
            if (_barisStatus != null)
            {
                hz = TinggiBungkus(_barisStatus, lebarSatu);
                Taruh(_barisStatus.rectTransform, 10f, y2, lebarSatu, hz);
            }
            float tinggi2 = hz;
            if (!sebaris)
            {
                TeksTerpilih.alignment = TextAnchor.MiddleLeft;
                ht = TinggiBungkus(TeksTerpilih, lebarSatu);
                Taruh(TeksTerpilih.rectTransform, 10f + (_barisStatus != null ? lebarSatu + 4f : 0f), y2, lebarSatu, ht);
                tinggi2 = Mathf.Max(hz, ht);
            }

            // Baris 3: bantuan.
            float bawahIsi = y2 + tinggi2;
            if (_bantuan != null)
            {
                float y3 = bawahIsi + 3f;
                float h3 = TinggiBungkus(_bantuan, Mathf.Max(120f, isi));
                Taruh(_bantuan.rectTransform, 10f, y3, Mathf.Max(120f, isi), h3);
                bawahIsi = y3 + h3;
            }
            float tinggiBilah = bawahIsi + 8f;

            Bilah.offsetMin = new Vector2(8f, -(8f + tinggiBilah));
            Bilah.offsetMax = new Vector2(-sisaKanan, -8f);
            TepiBawahBilah = 8f + tinggiBilah + 10f;
            _tersusun = true;
        }

        private static void AturTombol(Button b, float jarakDariKanan, float lebar)
        {
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(1, 1);
            rt.anchoredPosition = new Vector2(-jarakDariKanan, -8f);
            rt.sizeDelta = new Vector2(lebar, 36f);
        }
    }
}
