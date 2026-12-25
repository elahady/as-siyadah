using System.Text.RegularExpressions;
using AsSiyadah.Inti;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Tampilan panel tombol bawah-kiri (menu bangun, perintah bangunan): bingkai kaca dengan bilah judul, kartu ikon + nama + biaya,
    /// keadaan redup/terkunci (gembok) dan peringatan biaya kurang (merah), bilah progres (bangun, antrean latih), dan tooltip bergaya.
    /// Dipakai oleh <see cref="Utama"/>; datanya tetap dari <see cref="Aksi"/> (tidak ada perilaku baru). Kartu adalah anak langsung
    /// <see cref="Panel"/> (GridLayoutGroup), nama di Text anak pertama.
    /// </summary>
    internal sealed class PanelBangun
    {
        public const float LebarKartu = 108f;
        public const float TinggiKartu = 90f;
        public const float Sela = 6f;
        private const float Lapik = 12f;        // jarak isi ke tepi bingkai
        private const float TinggiJudul = 26f;
        private const float TepiLayar = 12f;
        private const float RuangMinimap = 232f;

        private static readonly Regex _persen = new Regex(@"(\d{1,3})\s*%", RegexOptions.Compiled);
        private static readonly Color _biayaNormal = new Color(0.72f, 0.84f, 0.90f);

        public RectTransform Bingkai { get; private set; }
        public RectTransform Panel { get; private set; }
        public GayaFuturistik.TooltipGaya Tooltip { get; private set; }

        private Text _judul;
        private RectTransform _judulRt;
        private GridLayoutGroup _grid;

        private sealed class Kartu
        {
            public Text Nama, Biaya, Huruf;
            public Image Ikon, Gembok, Bingkai;
            public GayaFuturistik.BilahGaya Bilah;
            public bool Khas;
            public Sprite[] Sprites;
        }

        private readonly System.Collections.Generic.Dictionary<Button, Kartu> _kartu = new System.Collections.Generic.Dictionary<Button, Kartu>();

        public static PanelBangun Pasang(RectTransform uiAkar)
        {
            var p = new PanelBangun();
            // Bingkai di belakang, lalu panel kartu (PanelTombol) di atasnya.
            var bingkai = new GameObject("BingkaiPanelTombol", typeof(RectTransform)).GetComponent<RectTransform>();
            bingkai.SetParent(uiAkar, false);
            bingkai.anchorMin = bingkai.anchorMax = Vector2.zero;
            bingkai.pivot = Vector2.zero;
            GayaFuturistik.Panel(bingkai, GayaFuturistik.JenisPanel.Kaca, true);   // menelan klik: tidak tembus ke seleksi
            p.Bingkai = bingkai;

            var judul = new GameObject("BilahJudul", typeof(RectTransform)).GetComponent<RectTransform>();
            judul.SetParent(bingkai, false);
            judul.anchorMin = judul.anchorMax = new Vector2(0, 1);
            judul.pivot = new Vector2(0, 0);   // bertengger di atas bingkai seperti tab
            GayaFuturistik.Panel(judul, GayaFuturistik.JenisPanel.BilahJudul, true);
            p._judulRt = judul;
            p._judul = GayaFuturistik.Label(judul, "Teks", 15, GayaFuturistik.Bobot.SemiTebal, new Color(0.62f, 0.86f, 0.95f), TextAnchor.MiddleLeft);
            GayaFuturistik.Penuhi(p._judul.rectTransform);
            p._judul.rectTransform.offsetMin = new Vector2(14, 0);
            p._judul.rectTransform.offsetMax = new Vector2(-10, 0);

            var panel = new GameObject("PanelTombol", typeof(RectTransform)).GetComponent<RectTransform>();
            panel.SetParent(uiAkar, false);
            panel.anchorMin = panel.anchorMax = Vector2.zero;
            panel.pivot = Vector2.zero;
            panel.anchoredPosition = new Vector2(TepiLayar + Lapik, TepiLayar + Lapik);
            var grid = panel.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(LebarKartu, TinggiKartu);
            grid.spacing = new Vector2(Sela, Sela);
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.UpperLeft;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 6;
            p.Panel = panel;
            p._grid = grid;

            p.Tooltip = GayaFuturistik.Tooltip(uiAkar, "InfoTombol", 15);
            p.Tooltip.LebarMaks = 520f;
            bingkai.gameObject.SetActive(false);
            return p;
        }

        // ------------------------------------------------------------------ kartu

        /// <summary>Buat satu kartu kosong (anak <see cref="Panel"/>); mengembalikan tombolnya dan Text nama (anak Text pertama).</summary>
        public Button BuatKartu(UnityAction klik, out Text nama)
        {
            var go = new GameObject("Kartu", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(Panel, false);
            var gambar = go.AddComponent<Image>();
            var b = go.AddComponent<Button>();
            b.targetGraphic = gambar;
            b.transition = Selectable.Transition.SpriteSwap;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            gambar.type = Image.Type.Sliced;
            gambar.color = Color.white;
            var tombol = go.AddComponent<TombolFuturistik>();
            tombol.WarnaiTeks = false;
            if (klik != null) b.onClick.AddListener(klik);

            var k = new Kartu { Bingkai = gambar };
            // Teks nama dulu (anak Text pertama), lalu biaya, lalu ikon dan penanda.
            k.Nama = GayaFuturistik.Label(rt, "Teks", 15, GayaFuturistik.Bobot.SemiTebal, GayaFuturistik.Teks, TextAnchor.MiddleCenter);
            k.Nama.resizeTextForBestFit = true;
            k.Nama.resizeTextMinSize = 10;
            k.Nama.resizeTextMaxSize = 15;
            k.Nama.horizontalOverflow = HorizontalWrapMode.Wrap;
            k.Nama.verticalOverflow = VerticalWrapMode.Truncate;
            Taruh(k.Nama.rectTransform, 3, 27, LebarKartu - 6, 20);
            k.Biaya = GayaFuturistik.Label(rt, "Biaya", 12, GayaFuturistik.Bobot.Sedang, _biayaNormal, TextAnchor.MiddleCenter);
            k.Biaya.resizeTextForBestFit = true;
            k.Biaya.resizeTextMinSize = 8;
            k.Biaya.resizeTextMaxSize = 12;
            k.Biaya.horizontalOverflow = HorizontalWrapMode.Wrap;   // biaya bangunan khas panjang: dua baris, bukan melimpah ke kartu sebelah
            k.Biaya.verticalOverflow = VerticalWrapMode.Truncate;
            Taruh(k.Biaya.rectTransform, 3, 2, LebarKartu - 6, 25);
            var ikon = new GameObject("Ikon", typeof(RectTransform)).GetComponent<RectTransform>();
            ikon.SetParent(rt, false);
            Taruh(ikon, (LebarKartu - 40) * 0.5f, 49, 40, 40);
            k.Ikon = ikon.gameObject.AddComponent<Image>();
            k.Ikon.preserveAspect = true;
            k.Ikon.raycastTarget = false;
            k.Huruf = GayaFuturistik.Label(rt, "Huruf", 26, GayaFuturistik.Bobot.Tebal, GayaFuturistik.Cyan, TextAnchor.MiddleCenter);
            Taruh(k.Huruf.rectTransform, (LebarKartu - 40) * 0.5f, 49, 40, 40);
            var gem = new GameObject("Gembok", typeof(RectTransform)).GetComponent<RectTransform>();
            gem.SetParent(rt, false);
            Taruh(gem, 6, 70, 16, 16);
            k.Gembok = gem.gameObject.AddComponent<Image>();
            k.Gembok.sprite = GayaFuturistik.IkonGembok();
            k.Gembok.color = new Color(0.8f, 0.86f, 0.9f, 0.95f);
            k.Gembok.raycastTarget = false;
            k.Bilah = GayaFuturistik.BilahProgres(rt, "Bilah", 0f);
            Taruh(k.Bilah.Akar, 8, 4, LebarKartu - 16, 12);
            k.Bilah.Akar.gameObject.SetActive(false);
            _kartu[b] = k;
            nama = k.Nama;
            PasangSprite(b, k, false);
            return b;
        }

        /// <summary>Jangkar kiri-bawah: (x, y) dari pojok kiri-bawah kartu ke atas.</summary>
        private static void Taruh(RectTransform rt, float x, float y, float lebar, float tinggi)
        {
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(lebar, tinggi);
        }

        private static void PasangSprite(Button b, Kartu k, bool khas)
        {
            k.Khas = khas;
            var s = new Sprite[4];
            for (int i = 0; i < 4; i++)
                s[i] = khas ? GayaFuturistik.SpriteKartuKhas((GayaFuturistik.Keadaan)i) : GayaFuturistik.SpriteKartu((GayaFuturistik.Keadaan)i);
            k.Sprites = s;
            b.spriteState = new SpriteState
            {
                highlightedSprite = s[(int)GayaFuturistik.Keadaan.Sorot],
                pressedSprite = s[(int)GayaFuturistik.Keadaan.Tekan],
                selectedSprite = s[(int)GayaFuturistik.Keadaan.Normal],
                disabledSprite = s[(int)GayaFuturistik.Keadaan.Mati],
            };
            k.Bingkai.sprite = s[(int)GayaFuturistik.Keadaan.Normal];
        }

        /// <summary>Isi kartu dari sebuah <see cref="Aksi"/>: nama, biaya, ikon, keadaan (aktif, terkunci, biaya kurang), progres.</summary>
        public void Isi(Button b, Aksi aksi)
        {
            if (!_kartu.TryGetValue(b, out var k)) return;
            bool khas = aksi.Kelompok != "";
            if (khas != k.Khas || k.Bingkai.sprite == null) PasangSprite(b, k, khas);

            Uraikan(aksi.Teks ?? "", out string nama, out string biaya, out float progres);
            k.Nama.text = nama;
            bool progresAda = progres >= 0f;
            bool aktif = aksi.Aktif;
            string info = aksi.Info ?? "";
            bool terkunci = !aktif && !progresAda && info != "" && !EOnlyBiaya(info);
            bool kurang = !aktif && !progresAda && !terkunci;

            k.Biaya.gameObject.SetActive(!progresAda);
            k.Biaya.text = biaya;
            k.Biaya.color = kurang ? GayaFuturistik.Merah : _biayaNormal;
            k.Bilah.Akar.gameObject.SetActive(progresAda);
            if (progresAda) k.Bilah.Nilai = progres;

            var ikon = CariIkon(aksi, nama);
            k.Ikon.sprite = ikon;
            k.Ikon.enabled = ikon != null;
            k.Huruf.gameObject.SetActive(ikon == null);
            if (ikon == null) k.Huruf.text = HurufAwal(nama);
            // Redup bila tak aktif: ikon dan nama, tetapi progres tetap terang (kartu "Dibangun" memang tak bisa diklik).
            var redup = !aktif && !progresAda;
            k.Ikon.color = redup ? new Color(1f, 1f, 1f, 0.38f) : Color.white;
            k.Huruf.color = redup ? DenganAlfa(GayaFuturistik.Redup, 0.8f) : (khas ? GayaFuturistik.Amber : GayaFuturistik.Cyan);
            k.Nama.color = redup ? GayaFuturistik.Redup : GayaFuturistik.Teks;
            k.Gembok.gameObject.SetActive(terkunci);
        }

        private static Color DenganAlfa(Color c, float a) => new Color(c.r, c.g, c.b, a);

        /// <summary>Informasi yang menandakan tombol tak aktif karena biaya kurang (bukan terkunci aturan).</summary>
        private static bool EOnlyBiaya(string info)
        {
            return info.StartsWith("Klik") || info.StartsWith("Tarik") || info.Contains("bangunan khas") || info.Contains("Biaya:") ||
                   info.StartsWith("Batalkan");
        }

        private static string HurufAwal(string nama)
        {
            string s = nama;
            if (s.StartsWith("Latih ")) s = s.Substring(6);
            s = s.TrimStart();
            return s.Length == 0 ? "" : char.ToUpperInvariant(s[0]).ToString();
        }

        /// <summary>Pecah <see cref="Aksi.Teks"/> menjadi nama, biaya, dan progres (0..1, atau -1 bila tak ada persen).</summary>
        public static void Uraikan(string teks, out string nama, out string biaya, out float progres)
        {
            progres = -1f;
            var baris = teks.Split('\n');
            nama = baris[0];
            biaya = "";
            if (baris.Length > 1)
            {
                biaya = string.Join(" ", baris, 1, baris.Length - 1);
                if (nama.EndsWith(":"))
                {
                    nama = nama + " " + biaya;
                    biaya = "";
                }
            }
            var m = _persen.Match(teks);
            if (m.Success)
            {
                if (float.TryParse(m.Groups[1].Value, out float v)) progres = Mathf.Clamp01(v / 100f);
                // "Prajurit 40%" pada baris biaya: tampil sebagai nama di bawah bilah
                if (biaya != "") { nama = nama + " " + biaya; biaya = ""; }
            }
        }

        private static Sprite CariIkon(Aksi aksi, string nama)
        {
            // Nama bangunan (Data.Bangunan[...].Nama) -> ikon bangunan.
            foreach (var kv in Data.Bangunan)
                if (kv.Value.Nama == nama) return GayaFuturistik.IkonBangunan(kv.Key);
            return null;
        }

        // ------------------------------------------------------------------ susunan

        /// <summary>
        /// Susun bingkai dan grid untuk <paramref name="jumlah"/> kartu pada kanvas selebar <paramref name="lebarKanvas"/>:
        /// kolom 6 (8 bila lebih dari 12 kartu), dibatasi agar tidak menyentuh minimap (232 satuan di kanan).
        /// </summary>
        public void Susun(int jumlah, float lebarKanvas, string judul)
        {
            if (jumlah <= 0)
            {
                Bingkai.gameObject.SetActive(false);
                Panel.sizeDelta = Vector2.zero;
                return;
            }
            float sisa = lebarKanvas - TepiLayar - RuangMinimap - 2f * Lapik;
            int kolomMaks = Mathf.Max(2, Mathf.FloorToInt((sisa + Sela) / (LebarKartu + Sela)));
            int kolom = Mathf.Min(kolomMaks, jumlah > 12 ? 8 : 6);
            kolom = Mathf.Max(1, Mathf.Min(kolom, jumlah));
            int baris = Mathf.CeilToInt(jumlah / (float)kolom);
            _grid.constraintCount = kolom;
            float lebar = kolom * LebarKartu + (kolom - 1) * Sela;
            float tinggi = baris * TinggiKartu + (baris - 1) * Sela;
            Panel.sizeDelta = new Vector2(lebar, tinggi);
            Panel.anchoredPosition = new Vector2(TepiLayar + Lapik, TepiLayar + Lapik);
            Bingkai.anchoredPosition = new Vector2(TepiLayar, TepiLayar);
            Bingkai.sizeDelta = new Vector2(lebar + 2f * Lapik, tinggi + 2f * Lapik);
            Bingkai.gameObject.SetActive(true);

            _judul.text = judul.ToUpperInvariant();
            float lebarJudul = Mathf.Min(lebar + 2f * Lapik - 30f, Mathf.Max(200f, _judul.preferredWidth + 46f));
            _judulRt.anchoredPosition = new Vector2(10, -1);
            _judulRt.sizeDelta = new Vector2(lebarJudul, TinggiJudul);
        }

        /// <summary>Tinggi bingkai + bilah judul (untuk menaruh tooltip di atasnya); 0 bila bingkai tersembunyi.</summary>
        public float TinggiTotal => Bingkai.gameObject.activeSelf ? Bingkai.sizeDelta.y + TinggiJudul : 0f;

        /// <summary>Tampilkan tooltip dengan <paramref name="teks"/> di atas bingkai (kosong = sembunyikan).</summary>
        public void TampilkanInfo(string teks)
        {
            if (string.IsNullOrEmpty(teks))
            {
                Tooltip.Akar.gameObject.SetActive(false);
                return;
            }
            Tooltip.Isikan(teks);
            float dasar = TepiLayar + (Bingkai.gameObject.activeSelf ? Bingkai.sizeDelta.y + TinggiJudul + 6f : 0f);
            Tooltip.Akar.anchoredPosition = new Vector2(TepiLayar, dasar + Tooltip.Akar.sizeDelta.y);
            Tooltip.Akar.SetAsLastSibling();
            Tooltip.Akar.gameObject.SetActive(true);
        }
    }
}
