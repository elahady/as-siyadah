using AsSiyadah.Tampilan;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Menu jeda yang ada di semua layar (peta kampanye dan pertempuran): tombol Esc atau F10, dan tombol kecil "Menu" di kanan atas
    /// (disembunyikan saat HUD pertempuran dipasang, karena HUD punya tombol Menu sendiri: lihat <see cref="TahanTombolKecil"/>).
    /// Gaya futuristik (<see cref="GayaFuturistik"/>): panel kaca bersudut dipotong, judul "JEDA" bergaris amber, tombol Lanjut (cyan),
    /// Layar penuh (grafit), Keluar dari game (merah); masuk dengan fade dan skala singkat (waktu tak berskala).
    /// Isinya Lanjut, Layar penuh/Jendela, dan Keluar dari game. Pertempuran dijeda (Time.timeScale = 0) selama
    /// menu terbuka. Esc hanya membuka menu bila tidak ada pilihan unit/bangunan yang akan dibatalkan Esc itu
    /// (urutan eksekusi paling awal supaya keadaan pilihan dibaca sebelum Pilihan memprosesnya).
    /// Hidup di antara adegan (dipasang oleh <see cref="Layar.Pasang"/>); tidak dibuat di mode batch (uji, build server).
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class MenuJeda : MonoBehaviour
    {
        private static MenuJeda _instans;

        private const float LamaMasuk = 0.18f;
        private const float SkalaAwal = 0.94f;
        private static int _penahanTombol;

        private GameObject _panel;
        private GameObject _tombolKecil;
        private CanvasGroup _grup;
        private RectTransform _kotak;
        private float _masuk = 1f;
        private Text _teksLayar;
        private float _skalaWaktuSebelum = 1f;

        public static bool Terbuka => _instans != null && _instans._panel != null && _instans._panel.activeSelf;

        /// <summary>true bila tombol "Menu" kecil milik menu jeda sedang tampil (tidak ditahan HUD).</summary>
        public static bool TombolKecilTampil => _instans != null && _instans._tombolKecil != null && _instans._tombolKecil.activeSelf;

        /// <summary>HUD pertempuran memanggil ini saat dipasang: tombol Menu kecil disembunyikan (satu tombol Menu saja).</summary>
        public static void TahanTombolKecil()
        {
            _penahanTombol++;
            if (_instans != null) _instans.SelaraskanTombolKecil();
        }

        /// <summary>Pasangan <see cref="TahanTombolKecil"/> saat HUD dibongkar.</summary>
        public static void LepasTombolKecil()
        {
            _penahanTombol = Mathf.Max(0, _penahanTombol - 1);
            if (_instans != null) _instans.SelaraskanTombolKecil();
        }

        private void SelaraskanTombolKecil()
        {
            if (_tombolKecil != null) _tombolKecil.SetActive(_penahanTombol == 0);
        }

        /// <summary>Buat menu jeda sekali (aman dipanggil berulang).</summary>
        public static MenuJeda Buat()
        {
            if (_instans != null) return _instans;
            var go = new GameObject("MenuJeda");
            DontDestroyOnLoad(go);
            _instans = go.AddComponent<MenuJeda>();
            _instans.Bangun();
            return _instans;
        }

        /// <summary>Keluar dari game (di Editor: hentikan mode Play).</summary>
        public static void Keluar()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void Buka()
        {
            if (Terbuka) return;
            _skalaWaktuSebelum = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            _masuk = 0f;
            TerapkanMasuk();
            _panel.SetActive(true);
            SegarkanTeksLayar();
        }

        public void Tutup()
        {
            if (!Terbuka) return;
            _panel.SetActive(false);
            Time.timeScale = _skalaWaktuSebelum;
        }

        private void Bangun()
        {
            var akar = UiBantu.BuatKanvas(transform, out var kanvas);
            kanvas.sortingOrder = 500;   // di atas HUD dan peta kampanye

            // Tombol kecil di kanan atas, di bawah bilah sumber daya (hanya di layar tanpa HUD pertempuran, mis. peta kampanye).
            var tombolMenu = GayaFuturistik.Tombol(akar, "Menu", GayaFuturistik.JenisTombol.Grafit, new Vector2(84f, 34f), Buka, "TombolMenu", 17);
            UiBantu.Jangkar((RectTransform)tombolMenu.transform, Vector2.one, Vector2.one, Vector2.one, new Vector2(-8f, -58f), new Vector2(84f, 34f));
            _tombolKecil = tombolMenu.gameObject;
            SelaraskanTombolKecil();

            // Panel jeda: lapisan gelap penuh layar + kotak kaca di tengah.
            _panel = new GameObject("PanelJeda", typeof(RectTransform));
            var prt = (RectTransform)_panel.transform;
            prt.SetParent(akar, false);
            prt.anchorMin = Vector2.zero;
            prt.anchorMax = Vector2.one;
            prt.offsetMin = prt.offsetMax = Vector2.zero;
            var gelap = _panel.AddComponent<Image>();
            gelap.color = new Color(0.01f, 0.03f, 0.07f, 0.72f);   // menangkap klik supaya tidak tembus ke permainan
            _grup = _panel.AddComponent<CanvasGroup>();

            _kotak = GayaFuturistik.BuatPanel(prt, "Kotak", new Vector2(460f, 420f), GayaFuturistik.JenisPanel.Kaca, true);
            var krt = _kotak;

            var judul = GayaFuturistik.Judul(krt, "Jeda", 48);
            UiBantu.Jangkar(judul.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(360f, 58f));

            var sub = GayaFuturistik.Label(krt, "Subjudul", 13, GayaFuturistik.Bobot.Sedang, GayaFuturistik.Redup, TextAnchor.MiddleCenter);
            sub.text = "PERMAINAN DIJEDA";
            UiBantu.Jangkar(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(360f, 20f));

            var lanjut = GayaFuturistik.Tombol(krt, "LANJUT", GayaFuturistik.JenisTombol.Utama, new Vector2(340f, 58f), Tutup, "Lanjut", 26);
            UiBantu.Jangkar((RectTransform)lanjut.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -130f), new Vector2(340f, 58f));

            var layar = GayaFuturistik.Tombol(krt, "", GayaFuturistik.JenisTombol.Grafit, new Vector2(340f, 58f), () => { Layar.Bolakbalik(); StartCoroutine(SegarkanTeksLayarNanti()); }, "Layar", 24);
            UiBantu.Jangkar((RectTransform)layar.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -206f), new Vector2(340f, 58f));
            _teksLayar = layar.GetComponentInChildren<Text>();

            var keluar = GayaFuturistik.Tombol(krt, "KELUAR DARI GAME", GayaFuturistik.JenisTombol.Bahaya, new Vector2(340f, 58f), Keluar, "Keluar", 26);
            UiBantu.Jangkar((RectTransform)keluar.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -282f), new Vector2(340f, 58f));

            var tombol = GayaFuturistik.Label(krt, "Petunjuk", 22, GayaFuturistik.Bobot.SemiTebal, new Color(0.62f, 0.78f, 0.86f), TextAnchor.MiddleCenter);
            tombol.text = "Esc / F10";
            UiBantu.Jangkar(tombol.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(340f, 28f));
            var petunjuk = GayaFuturistik.Label(krt, "PetunjukKecil", 12, GayaFuturistik.Bobot.Sedang, GayaFuturistik.Redup, TextAnchor.MiddleCenter);
            petunjuk.text = "TEKAN ESC ATAU F10 UNTUK MEMBUKA DAN MENUTUP MENU INI";
            UiBantu.Jangkar(petunjuk.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(400f, 18f));

            _panel.SetActive(false);
        }

        /// <summary>Keadaan visual masuk menurut <c>_masuk</c> (0..1): fade dan skala dari 0,94 ke 1 dengan perlambatan di akhir.</summary>
        private void TerapkanMasuk()
        {
            float t = Mathf.Clamp01(_masuk);
            float e = 1f - (1f - t) * (1f - t);
            if (_grup != null) _grup.alpha = e;
            if (_kotak != null) _kotak.localScale = Vector3.one * Mathf.Lerp(SkalaAwal, 1f, e);
        }

        // Waktu nyata: Invoke memakai waktu berskala dan tidak jalan saat menu menjeda permainan.
        private System.Collections.IEnumerator SegarkanTeksLayarNanti()
        {
            yield return new WaitForSecondsRealtime(0.3f);
            SegarkanTeksLayar();
        }

        private void SegarkanTeksLayar()
        {
            if (_teksLayar != null) _teksLayar.text = Layar.Penuh ? "GANTI KE JENDELA" : "GANTI KE LAYAR PENUH";
        }

        private void Update()
        {
            if (_masuk < 1f && Terbuka)
            {
                _masuk = Mathf.Min(1f, _masuk + Time.unscaledDeltaTime / LamaMasuk);   // Time.timeScale = 0 selama menu terbuka
                TerapkanMasuk();
            }
            var papan = Keyboard.current;
            if (papan == null) return;
            bool esc = papan.escapeKey.wasPressedThisFrame;
            bool f10 = papan.f10Key.wasPressedThisFrame;
            if (!esc && !f10) return;
            if (Terbuka) { Tutup(); return; }
            // Esc yang dipakai membatalkan pilihan unit/bangunan atau penempatan bangunan tidak ikut membuka menu.
            if (esc && !f10 && AdaYangDibatalkanEsc()) return;
            Buka();
        }

        private static bool AdaYangDibatalkanEsc()
        {
            var pilihan = FindAnyObjectByType<Pilihan>();
            if (pilihan == null) return false;
            return pilihan.BangunanTerpilih != null || pilihan.Terpilih().Count > 0;
        }
    }
}
