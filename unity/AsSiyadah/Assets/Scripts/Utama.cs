using System.Collections;
using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Tampilan;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AsSiyadah
{
    /// <summary>
    /// Menyusun satu pertempuran: peta, tim, pasukan awal, lalu modul-modul (padanan utama.gd).
    /// Dipasang pada satu GameObject di adegan Utama.unity (pemicu bootstrap); semua isi dunia dibangun dari kode di Awake.
    /// Uji: <c>Sesi.ModeUji = true</c> sebelum membuat komponen ini = 20 prajurit tanpa modul (uji tahap 1).
    /// </summary>
    public sealed class Utama : MonoBehaviour
    {
        public static readonly Color WarnaPemain = new Color(0.75f, 0.12f, 0.12f);
        /// <summary>Warna tim bersama penghuni AI di medan Jatim (tiap daerah dapat <c>WarnaTampil</c> sendiri).</summary>
        public static readonly Color WarnaPenghuni = new Color(0.2f, 0.35f, 0.75f);

        /// <summary>Pertempuran yang sedang berjalan (null di luar adegan Utama).</summary>
        public static Utama Saat { get; private set; }

        public Peta Peta { get; private set; }
        public KameraRts Kamera { get; private set; }
        public Pilihan Pilihan { get; private set; }
        public Dunia Dunia { get; private set; }
        public Canvas Kanvas { get; private set; }
        public RectTransform UiAkar { get; private set; }
        /// <summary>Modul yang terpasang menurut nama ("ekonomi", ...).</summary>
        public IReadOnlyList<Modul> ModulTerpasang => _modul;
        /// <summary>Label bantuan kiri atas (bernama "InfoBantuan", ditata ulang oleh HUD).</summary>
        public Text Info { get; private set; }
        /// <summary>Label status tengah atas ("Status"): pesan singkat dari Dunia.Pesan, hilang sesudah 3 detik.</summary>
        public Text Status { get; private set; }
        /// <summary>Panel tombol bawah (GridLayout, tombol dari Dunia.PenyediaAksi).</summary>
        public RectTransform PanelTombol { get; private set; }

        /// <summary>
        /// Penanda adegan Jatim.unity (diatur PembuatAdegan): adegan itu memulai medan Jatim, memuatnya bertahap dengan layar muat
        /// (bake NavMesh di utas latar). Utama yang dibuat lewat kode (uji) tidak punya penanda ini dan membangun Jatim sinkron
        /// begitu <c>Sesi.Mode == Jatim</c>, jadi uji tidak perlu menunggu.
        /// </summary>
        [SerializeField] private bool _adeganJatim;

        /// <summary>true selama medan Jatim sedang dimuat bertahap (layar muat tampil, dunia belum berisi).</summary>
        public bool Memuat { get; private set; }

        private LayarMuat _layarMuat;
        private readonly List<Modul> _modul = new List<Modul>();
        private readonly List<Button> _tombol = new List<Button>();
        private readonly List<Text> _teksTombol = new List<Text>();
        private readonly List<Aksi> _aksi = new List<Aksi>();
        private readonly List<Entitas> _terpilih = new List<Entitas>();
        private float _waktuSegar;
        private float _waktuInfo;
        private float _fps;
        private float _sembunyiStatus = float.PositiveInfinity;
        private string _teksStatus = "";
        private PanelBangun _bangun;

        private void Awake()
        {
            Saat = this;
            if (_adeganJatim) Sesi.Mode = ModeMedan.Jatim;
            Bangun();
        }

        private void OnDestroy()
        {
            if (Saat == this) Saat = null;
        }

        private void Bangun()
        {
            Time.fixedDeltaTime = 1f / 60f;
            Layar.Pasang();
            BuatCahaya();

            bool jatim = Sesi.Mode == ModeMedan.Jatim;
            Peta = Peta.Buat(transform, Sesi.Mode);

            Kamera = new GameObject("KameraRts").AddComponent<KameraRts>();
            Kamera.transform.SetParent(transform, false);
            Kamera.BatasGeser = Peta.BatasKamera;
            if (jatim)
            {
                // Awal di balai kota Lamongan (atau daerah yang dipilih di peta kampanye), layar-atas = utara.
                string fokus = Sesi.FokusJatim;
                Sesi.FokusJatim = "";
                bool sorot = !string.IsNullOrEmpty(fokus) && Data.Daerah.Ada(fokus);
                Kamera.transform.position = Medan.Pusat(sorot ? fokus : PenyambungDaerah.Awal);
                Kamera.Yaw = 180f;
                Kamera.Jarak = sorot ? 120f : 40f;
            }
            else Kamera.transform.position = new Vector3(0f, 0f, Sesi.ModeUji ? 14f : 30f);

            Dunia = new GameObject("Dunia").AddComponent<Dunia>();
            Dunia.transform.SetParent(transform, false);
            Dunia.Peta = Peta;
            Dunia.Medan = jatim;
            if (jatim)
            {
                // Semua penghuni AI satu tim bersama (Tim.Musuh); asal daerahnya di Entitas.Daerah.
                Dunia.DaftarTim = new[]
                {
                    new Tim(Tim.Pemain, "Lamongan", WarnaPemain),
                    new Tim(Tim.Musuh, "Penghuni Jawa Timur", WarnaPenghuni),
                };
            }
            else
            {
                var lawan = Data.Daerah[Sesi.DaerahLawan];
                Dunia.DaftarTim = new[]
                {
                    new Tim(Tim.Pemain, "Lamongan", WarnaPemain),
                    new Tim(Tim.Musuh, lawan.Nama, lawan.Warna),
                };
            }

            UiAkar = UiBantu.BuatKanvas(transform, out var kanvas);
            Kanvas = kanvas;
            Dunia.UiAkar = UiAkar;
            Dunia.Kamera = Kamera;

            Pilihan = new GameObject("Pilihan").AddComponent<Pilihan>();
            Pilihan.transform.SetParent(transform, false);
            Pilihan.Kamera = Kamera;
            Pilihan.Peta = Peta;
            Pilihan.Dunia = Dunia;
            Pilihan.PasangUi(UiAkar);
            Dunia.Pilihan = Pilihan;

            BuatHud();

            if (jatim && _adeganJatim && !Sesi.ModeUji)
            {
                StartCoroutine(BangunJatimBertahap());
                return;
            }
            if (jatim) Peta.PanggangAwalSinkron();   // NavMesh Jatim siap sebelum ada unit atau bangunan

            if (Sesi.ModeUji)
            {
                // Uji tahap 1: 20 unit, tanpa modul (pada Jatim: di sekitar Lamongan).
                var asal = jatim ? Medan.Pusat(PenyambungDaerah.Awal) : Vector3.zero;
                for (int i = 0; i < 20; i++)
                    Dunia.BuatUnit("prajurit", Dunia.Pemain, asal + new Vector3((i % 5) * 1.6f - 3.2f, 0f, 10f + Mathf.Floor(i / 5f) * 1.6f));
                return;
            }
            if (jatim) BangunJatim();
            else Mulai();
        }

        /// <summary>
        /// Memuat medan Jatim bertahap (adegan Jatim.unity): layar muat, bake NavMesh asinkron dengan kemajuan, baru isi dunia
        /// (<see cref="BangunJatim"/>). <see cref="Peta.Siap"/> sudah true saat <see cref="BangunJatim"/> berjalan.
        /// </summary>
        private IEnumerator BangunJatimBertahap()
        {
            Memuat = true;
            _layarMuat = LayarMuat.Buat(transform);
            _layarMuat.Atur(0f, "Membentuk daratan");
            yield return null;
            yield return Peta.PanggangAwal(p => _layarMuat.Atur(0.05f + p * 0.85f, "Memanggang jalur jalan"));
            _layarMuat.Atur(0.92f, "Menata permukiman");
            yield return null;
            BangunJatim();
            _layarMuat.Atur(1f, "Siap");
            yield return null;
            _layarMuat.Tutup();
            _layarMuat = null;
            Memuat = false;
        }

        /// <summary>
        /// Awal permainan di medan Jatim: kepemilikan wilayah, satu balai kota + 5 warga pemain di Lamongan, lalu semua
        /// modul KECUALI <c>lawan</c> (AI penghuni hanya bertahan). Dipanggil saat <see cref="Peta.Siap"/> sudah true (NavMesh Jatim
        /// sudah dipanggang: bertahap di Jatim.unity, sinkron di uji). Penghuni 37 daerah lain = paket C: rintangan bangunan mereka
        /// sebaiknya didaftarkan lewat <c>Peta.TambahRintangan</c> di dalam <c>Peta.MulaiBatch/AkhiriBatch</c> di sini; satu pembaruan
        /// NavMesh inkremental (puluhan ms) menampung semuanya.
        /// </summary>
        private void BangunJatim()
        {
            Sesi.Dikuasai = new List<string> { PenyambungDaerah.Awal };
            Dunia.Wilayah = new Wilayah();
            var balai = Medan.Pusat(PenyambungDaerah.Awal);
            Dunia.BuatBangunan("balai_kota", Dunia.Pemain, balai, daerah: "");
            Peta.PanggangSekarang();   // rintangan balai masuk navmesh
            for (int i = 0; i < 5; i++)
                Dunia.BuatUnit("warga", Dunia.Pemain, balai + new Vector3(i * 1.6f - 3.2f, 0f, -6f));
            _modul.AddRange(PenemuModul.PasangSemua(Dunia, UiAkar, transform, SaringJatim));
        }

        /// <summary>Modul yang dipasang di medan Jatim: semua kecuali <c>lawan</c> (AI bertahan saja).</summary>
        public static bool SaringJatim(PenemuModul.Temuan t) => t.Nama != "lawan";

        private void Mulai()
        {
            // Godot menunggu navmesh siap lewat beberapa bingkai fisika; di Unity navmesh dipanggang sinkron di Awake Peta.
            Dunia.BuatBangunan("balai_kota", Dunia.Pemain, new Vector3(0, 0, 36));
            Dunia.BuatBangunan("balai_kota", Dunia.Musuh, new Vector3(0, 0, -38));
            Peta.PanggangSekarang();   // padanan menunggu dua bingkai fisika (rintangan bangunan masuk navmesh)
            for (int i = 0; i < 5; i++)
            {
                Dunia.BuatUnit("warga", Dunia.Pemain, new Vector3(i * 1.6f - 3.2f, 0, 30));
                Dunia.BuatUnit("warga", Dunia.Musuh, new Vector3(i * 1.6f - 3.2f, 0, -32));
            }
            _modul.AddRange(PenemuModul.PasangSemua(Dunia, UiAkar, transform));
        }

        private void BuatCahaya()
        {
            var go = new GameObject("Matahari");
            go.transform.SetParent(transform, false);
            // Arah sinar Godot rotation_degrees (-55, -40, 0) = (0,369, -0,819, -0,440).
            go.transform.rotation = Quaternion.LookRotation(new Vector3(0.369f, -0.819f, -0.440f));
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.shadows = LightShadows.Soft;
            l.intensity = 1f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.6f, 0.65f, 0.75f) * 0.6f;
        }

        // ------------------------------------------------------------------ HUD dasar

        private void BuatHud()
        {
            Info = UiBantu.Label(UiAkar, "InfoBantuan");
            UiBantu.Jangkar(Info.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -40), new Vector2(1400, 30));
            Status = UiBantu.Label(UiAkar, "Status", 24);
            Status.alignment = TextAnchor.UpperCenter;
            UiBantu.Jangkar(Status.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -90), new Vector2(1000, 40));

            // Panel tombol bawah-kiri (menu bangun dan perintah): bingkai, judul, kartu ikon, tooltip; lihat PanelBangun.
            _bangun = PanelBangun.Pasang(UiAkar);
            PanelTombol = _bangun.Panel;

            Dunia.Pesan += TampilkanPesan;
        }

        private void TampilkanPesan(string teks)
        {
            _teksStatus = teks;
            Status.text = teks;
            _sembunyiStatus = Time.unscaledTime + 3f;
        }

        private void Update()
        {
            if (Status != null && Time.unscaledTime >= _sembunyiStatus)
            {
                if (Status.text == _teksStatus) Status.text = "";
                _sembunyiStatus = float.PositiveInfinity;
            }
            float dt = Time.unscaledDeltaTime;
            if (dt > 0f) _fps = _fps <= 0f ? 1f / dt : Mathf.Lerp(_fps, 1f / dt, 0.1f);
            _waktuInfo -= dt;
            if (_waktuInfo <= 0f)
            {
                _waktuInfo = 0.25f;
                Info.text = "Klik / seret: pilih  |  Klik kanan: perintah  |  Esc: batal  |  WASD: geser  |  Q/E: putar  |  Roda: zoom  |  F11: layar penuh  |  FPS: " +
                    Mathf.RoundToInt(_fps);
            }
            _waktuSegar -= Time.unscaledDeltaTime;
            if (_waktuSegar <= 0f)
            {
                _waktuSegar = 0.25f;
                SegarkanPanel();
            }
        }

        /// <summary>Tombol dibuat ulang hanya bila jumlahnya berubah, supaya klik tidak hilang.</summary>
        public void SegarkanPanel()
        {
            _aksi.Clear();
            _terpilih.Clear();
            foreach (var u in Pilihan.Terpilih()) _terpilih.Add(u);
            if (Pilihan.BangunanTerpilih != null && Pilihan.BangunanTerpilih.Hidup) _terpilih.Add(Pilihan.BangunanTerpilih);
            var penyedia = Dunia.PenyediaAksi;
            for (int i = 0; i < penyedia.Count; i++) penyedia[i](_terpilih, _aksi);

            while (_tombol.Count > _aksi.Count)
            {
                int akhir = _tombol.Count - 1;
                Destroy(_tombol[akhir].gameObject);
                _tombol.RemoveAt(akhir);
                _teksTombol.RemoveAt(akhir);
            }
            for (int i = 0; i < _aksi.Count; i++)
            {
                if (i >= _tombol.Count) _tombol.Add(BuatTombol(i));
                _tombol[i].interactable = _aksi[i].Aktif;
                _bangun.Isi(_tombol[i], _aksi[i]);
            }
            _bangun.Susun(_aksi.Count, LebarKanvas(), JudulPanel());
        }

        private float LebarKanvas()
        {
            if (UiAkar != null && UiAkar.rect.width > 100f) return UiAkar.rect.width;
            float w = Screen.width, h = Screen.height;
            if (w <= 0f || h <= 0f) return UiBantu.LebarAcuan;
            return w / Mathf.Min(w / UiBantu.LebarAcuan, h / UiBantu.TinggiAcuan);
        }

        /// <summary>Judul bilah panel tombol menurut isi pilihan: warga = menu bangun, bangunan = perintah bangunan.</summary>
        private string JudulPanel()
        {
            bool adaWarga = false;
            Bangunan bangunan = null;
            foreach (var e in _terpilih)
            {
                if (e is Bangunan b) bangunan = b;
                else if (e.Jenis == "warga") adaWarga = true;
            }
            if (adaWarga) return "Menu bangun // perintah";
            if (bangunan != null && Data.Bangunan.CobaAmbil(bangunan.Jenis, out var d)) return d.Nama + " // perintah";
            return "Perintah";
        }

        private Button BuatTombol(int indeks)
        {
            var b = _bangun.BuatKartu(() =>
            {
                if (indeks < _aksi.Count && _aksi[indeks].Panggil != null) _aksi[indeks].Panggil();
            }, out var nama);
            var info = b.gameObject.AddComponent<InfoTombol>();
            info.Utama = this;
            info.Indeks = indeks;
            _teksTombol.Add(nama);
            return b;
        }

        internal string InfoAksi(int indeks) => indeks < _aksi.Count ? _aksi[indeks].Info : "";
        internal void TampilkanInfoTombol(string teks) { if (_bangun != null) _bangun.TampilkanInfo(teks ?? ""); }

        private sealed class InfoTombol : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
        {
            public Utama Utama;
            public int Indeks;
            public void OnPointerEnter(PointerEventData e) => Utama.TampilkanInfoTombol(Utama.InfoAksi(Indeks));
            public void OnPointerExit(PointerEventData e) => Utama.TampilkanInfoTombol("");
        }
    }
}
