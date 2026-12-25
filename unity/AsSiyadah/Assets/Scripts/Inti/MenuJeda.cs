using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Menu jeda yang ada di semua layar (peta kampanye dan pertempuran): tombol kecil "Menu" di kanan atas, tombol Esc
    /// atau F10. Isinya Lanjut, Layar penuh/Jendela, dan Keluar dari game. Pertempuran dijeda (Time.timeScale = 0) selama
    /// menu terbuka. Esc hanya membuka menu bila tidak ada pilihan unit/bangunan yang akan dibatalkan Esc itu
    /// (urutan eksekusi paling awal supaya keadaan pilihan dibaca sebelum Pilihan memprosesnya).
    /// Hidup di antara adegan (dipasang oleh <see cref="Layar.Pasang"/>); tidak dibuat di mode batch (uji, build server).
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class MenuJeda : MonoBehaviour
    {
        private static MenuJeda _instans;

        private GameObject _panel;
        private Text _teksLayar;
        private float _skalaWaktuSebelum = 1f;

        public static bool Terbuka => _instans != null && _instans._panel != null && _instans._panel.activeSelf;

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

            // Tombol kecil di kanan atas, di bawah bilah sumber daya.
            var tombolMenu = BuatTombol(akar, "TombolMenu", "Menu", new Vector2(84f, 30f), Buka);
            UiBantu.Jangkar((RectTransform)tombolMenu.transform, Vector2.one, Vector2.one, Vector2.one, new Vector2(-8f, -58f), new Vector2(84f, 30f));

            // Panel jeda: lapisan gelap penuh layar + kotak tengah.
            _panel = new GameObject("PanelJeda", typeof(RectTransform));
            var prt = (RectTransform)_panel.transform;
            prt.SetParent(akar, false);
            prt.anchorMin = Vector2.zero;
            prt.anchorMax = Vector2.one;
            prt.offsetMin = prt.offsetMax = Vector2.zero;
            var gelap = _panel.AddComponent<Image>();
            gelap.color = new Color(0f, 0f, 0f, 0.6f);   // menangkap klik supaya tidak tembus ke permainan

            var kotak = new GameObject("Kotak", typeof(RectTransform));
            var krt = (RectTransform)kotak.transform;
            krt.SetParent(prt, false);
            UiBantu.Jangkar(krt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360f, 330f));
            kotak.AddComponent<Image>().color = new Color(0.09f, 0.11f, 0.15f, 0.97f);

            var judul = UiBantu.Label(krt, "Judul", 30);
            judul.alignment = TextAnchor.MiddleCenter;
            judul.text = "Jeda";
            UiBantu.Jangkar(judul.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(320f, 44f));

            var lanjut = BuatTombol(krt, "Lanjut", "Lanjut", new Vector2(280f, 54f), Tutup);
            UiBantu.Jangkar((RectTransform)lanjut.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(280f, 54f));

            var layar = BuatTombol(krt, "Layar", "", new Vector2(280f, 54f), () => { Layar.Bolakbalik(); Invoke(nameof(SegarkanTeksLayar), 0.3f); });
            UiBantu.Jangkar((RectTransform)layar.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -154f), new Vector2(280f, 54f));
            _teksLayar = layar.GetComponentInChildren<Text>();

            var keluar = BuatTombol(krt, "Keluar", "Keluar dari game", new Vector2(280f, 54f), Keluar);
            keluar.GetComponent<Image>().color = new Color(0.55f, 0.16f, 0.14f, 1f);
            UiBantu.Jangkar((RectTransform)keluar.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -240f), new Vector2(280f, 54f));

            var petunjuk = UiBantu.Label(krt, "Petunjuk", 14);
            petunjuk.alignment = TextAnchor.MiddleCenter;
            petunjuk.color = new Color(1f, 1f, 1f, 0.55f);
            petunjuk.text = "Esc atau F10 membuka dan menutup menu ini";
            UiBantu.Jangkar(petunjuk.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(340f, 24f));

            _panel.SetActive(false);
        }

        private static Button BuatTombol(RectTransform induk, string nama, string teks, Vector2 ukuran, UnityEngine.Events.UnityAction klik)
        {
            var go = new GameObject(nama, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(induk, false);
            rt.sizeDelta = ukuran;
            var gambar = go.AddComponent<Image>();
            gambar.color = new Color(0.2f, 0.27f, 0.38f, 1f);
            var tombol = go.AddComponent<Button>();
            tombol.targetGraphic = gambar;
            tombol.onClick.AddListener(klik);
            var label = UiBantu.Label(rt, "Teks", ukuran.y > 40f ? 22 : 16);
            label.alignment = TextAnchor.MiddleCenter;
            label.text = teks;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            return tombol;
        }

        private void SegarkanTeksLayar()
        {
            if (_teksLayar != null) _teksLayar.text = Layar.Penuh ? "Ganti ke jendela" : "Ganti ke layar penuh";
        }

        private void Update()
        {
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
