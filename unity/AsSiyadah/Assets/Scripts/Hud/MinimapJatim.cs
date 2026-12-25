using System;
using AsSiyadah.Inti;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Minimap medan Jatim: peta berbentuk Jawa Timur (38 poligon daerah, warna menurut pemilik), titik bangunan/unit pemain, bingkai
    /// pandang kamera, dan klik/seret untuk memindahkan kamera (klik kanan = perintah jalan). Utara di atas, timur di kanan.
    /// Dipasang oleh <c>Hud.BuatMinimapJatim()</c> lewat <see cref="Buat"/>; bingkai visual diurus agen UI, di sini hanya area
    /// (RectTransform) dan garis tepi netral. Digambar oleh satu <see cref="GrafikMinimapJatim"/> (satu mesh).
    /// <para>Laju: mesh dibangun ulang paling banyak 4 kali per detik (<see cref="JedaSegar"/>, waktu tak berskala); selama tombol kiri
    /// menyeret di minimap 15 kali per detik supaya bingkai pandang mengikuti kursor. Tanpa alokasi tiap bingkai.</para>
    /// <para>Matematika koordinat (<see cref="RuangPeta"/>, <see cref="DuniaKeNormal"/>, <see cref="NormalKeDunia"/>,
    /// <see cref="NormalKeLokal"/>, <see cref="LokalKeNormal"/>) murni dan statis, diuji EditMode.</para>
    /// </summary>
    public sealed class MinimapJatim : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        /// <summary>Ukuran area minimap (satuan kanvas): rasio sama dengan peta (2000 x 1103,3).</summary>
        public const float Lebar = 300f;
        public static readonly float Tinggi = Lebar * Medan.Tinggi / Medan.Lebar;
        public const float JedaSegar = 0.25f;
        public const float JedaSeret = 1f / 15f;

        // ------------------------------------------------------------------ matematika murni

        /// <summary>
        /// Bagian dari <paramref name="area"/> (ruang lokal RectTransform) yang ditempati peta: skala seragam, di tengah (kotak surat
        /// bila area tidak serasio peta).
        /// </summary>
        public static Rect RuangPeta(Rect area)
        {
            float skala = Mathf.Min(area.width / Medan.Lebar, area.height / Medan.Tinggi);
            float w = Medan.Lebar * skala, h = Medan.Tinggi * skala;
            return new Rect(area.center.x - w * 0.5f, area.center.y - h * 0.5f, w, h);
        }

        /// <summary>Titik dunia ke koordinat ternormalisasi peta (x ke timur 0..1, y ke SELATAN 0..1 dari tepi utara).</summary>
        public static Vector2 DuniaKeNormal(Vector3 dunia) => new Vector2((dunia.x + Medan.GeserX) / Medan.Lebar, (Medan.GeserZ - dunia.z) / Medan.Tinggi);

        /// <summary>Koordinat normal ke titik dunia di tanah (dijepit ke dalam peta).</summary>
        public static Vector3 NormalKeDunia(Vector2 normal)
        {
            float x = Mathf.Clamp01(normal.x), y = Mathf.Clamp01(normal.y);
            return new Vector3(x * Medan.Lebar - Medan.GeserX, 0f, Medan.GeserZ - y * Medan.Tinggi);
        }

        /// <summary>Koordinat normal ke ruang lokal <paramref name="area"/> (asal ruang lokal RectTransform; y lokal ke atas).</summary>
        public static Vector2 NormalKeLokal(Vector2 normal, Rect area)
        {
            var r = RuangPeta(area);
            return new Vector2(r.xMin + normal.x * r.width, r.yMax - normal.y * r.height);
        }

        /// <summary>Titik lokal di <paramref name="area"/> ke koordinat normal, dijepit 0..1 (klik di kotak surat jatuh ke tepi peta).</summary>
        public static Vector2 LokalKeNormal(Vector2 lokal, Rect area)
        {
            var r = RuangPeta(area);
            if (r.width <= 0f || r.height <= 0f) return Vector2.zero;
            return new Vector2(Mathf.Clamp01((lokal.x - r.xMin) / r.width), Mathf.Clamp01((r.yMax - lokal.y) / r.height));
        }

        // ------------------------------------------------------------------ keadaan

        public Dunia Dunia { get; private set; }
        public KameraRts Kamera { get; private set; }
        public RectTransform Area => (RectTransform)transform;
        /// <summary>Dipanggil dengan titik dunia saat klik kanan (Hud: perintah jalan seperti klik kanan di peta).</summary>
        public Action<Vector3> KlikKanan;

        /// <summary>Warna isian tiap daerah (searah <c>GeometriMinimapJatim.Kunci</c>), diisi ulang tiap pembaruan.</summary>
        public Color32[] WarnaDaerah;
        /// <summary>Empat pojok layar jatuh di tanah (normal, urut kiri-atas, kanan-atas, kanan-bawah, kiri-bawah); valid bila <see cref="BingkaiAda"/>.</summary>
        internal readonly Vector2[] Bingkai = new Vector2[4];
        /// <summary>Pojok bingkai pandang ke-<paramref name="i"/> (0..3) dalam koordinat normal peta.</summary>
        public Vector2 BingkaiNormal(int i) => Bingkai[i];
        public bool BingkaiAda;
        /// <summary>Berapa kali mesh dibangun ulang sejak dipasang (uji laju).</summary>
        public int JumlahPembaruan { get; private set; }
        /// <summary>True selama tombol kiri menyeret di minimap.</summary>
        public bool Menyeret => _tarik;

        private GrafikMinimapJatim _grafik;
        private Wilayah _wilayah;
        private Canvas _kanvas;
        private float _umur, _terakhir = -100f;
        private bool _tarik;
        private bool _kotor = true;

        /// <summary>
        /// Buat area minimap di pojok kanan bawah <paramref name="induk"/> (jarak 12 dari tepi) beserta label <see cref="InfoDaerah"/>
        /// di atasnya. Mengembalikan komponen; <c>Area</c> = RectTransform yang dipakai <c>Hud.Minimap</c>.
        /// </summary>
        public static MinimapJatim Buat(RectTransform induk, Hud hud)
        {
            var rt = (RectTransform)new GameObject("MinimapJatim", typeof(RectTransform)).transform;
            rt.SetParent(induk, false);
            rt.anchorMin = rt.anchorMax = new Vector2(1, 0);
            rt.pivot = new Vector2(0, 0);
            rt.anchoredPosition = new Vector2(-12f - Lebar, 12f);
            rt.sizeDelta = new Vector2(Lebar, Tinggi);
            var m = Pasang(rt, hud.Dunia, hud.Kamera);
            m.KlikKanan = hud.PerintahDariMinimap;
            InfoDaerah.Pasang(rt, hud.Dunia, hud.Kamera);
            return m;
        }

        /// <summary>Pasang grafik dan penangan di GameObject ber-RectTransform <paramref name="rt"/> (uji memakai ini langsung).</summary>
        public static MinimapJatim Pasang(RectTransform rt, Dunia dunia, KameraRts kamera)
        {
            var g = rt.gameObject.AddComponent<GrafikMinimapJatim>();
            g.raycastTarget = true;
            var m = rt.gameObject.AddComponent<MinimapJatim>();
            m.Dunia = dunia;
            m.Kamera = kamera;
            m._grafik = g;
            g.Kendali = m;
            GeometriMinimapJatim.Siapkan();
            m.WarnaDaerah = new Color32[GeometriMinimapJatim.Kunci.Length];
            m.Segarkan();
            return m;
        }

        private void OnDestroy()
        {
            if (_wilayah != null) _wilayah.DaerahDirebut -= SaatDirebut;
        }

        private void SaatDirebut(string kunci) => _kotor = true;

        private void PastikanWilayah()
        {
            var w = Dunia != null ? Dunia.Wilayah : null;
            if (w == _wilayah) return;
            if (_wilayah != null) _wilayah.DaerahDirebut -= SaatDirebut;
            _wilayah = w;
            if (_wilayah != null) _wilayah.DaerahDirebut += SaatDirebut;
        }

        // ------------------------------------------------------------------ tiap bingkai

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _umur += dt;
            if (_tarik)
            {
                var tetikus = Mouse.current;
                if (tetikus == null || !tetikus.leftButton.isPressed) _tarik = false;
                else if (LayarKeNormal(tetikus.position.ReadValue(), null, out var n)) KeNormal(n);
            }
            float jeda = _tarik ? JedaSeret : JedaSegar;
            if (_kotor || _umur - _terakhir >= jeda) Segarkan();
        }

        /// <summary>Hitung ulang warna daerah dan bingkai pandang, lalu minta mesh dibangun ulang. Publik agar uji dapat memaksa satu pembaruan.</summary>
        public void Segarkan()
        {
            _terakhir = _umur;
            _kotor = false;
            PastikanWilayah();
            HitungWarna();
            HitungBingkai();
            if (_grafik != null) _grafik.SetVerticesDirty();
            JumlahPembaruan++;
        }

        private static readonly Color32 Biru = new Color32(58, 120, 235, 255);
        private static readonly Color32 Abu = new Color32(92, 94, 104, 255);
        private static readonly Color32 MerahTerang = new Color32(176, 46, 42, 255);   // tingkat 1
        private static readonly Color32 MerahGelap = new Color32(96, 14, 24, 255);     // tingkat 7

        /// <summary>Warna daerah: milik pemain biru, bos yang masih disegel abu, selebihnya merah tua (makin gelap makin tinggi tingkatnya).</summary>
        internal Color32 WarnaUntuk(int i)
        {
            string k = GeometriMinimapJatim.Kunci[i];
            bool milik = _wilayah != null ? _wilayah.Milik(k) : Sesi.Dikuasai.Contains(k);
            if (milik) return Biru;
            if (_wilayah != null && _wilayah.Terkunci(k)) return Abu;
            float t = Mathf.Clamp01((GeometriMinimapJatim.Tingkat[i] - 1) / 6f);
            return Color32.Lerp(MerahTerang, MerahGelap, t);
        }

        private void HitungWarna()
        {
            for (int i = 0; i < WarnaDaerah.Length; i++) WarnaDaerah[i] = WarnaUntuk(i);
        }

        private void HitungBingkai()
        {
            BingkaiAda = false;
            var k = Kamera != null ? Kamera.Kamera : null;
            if (k == null) return;
            float w = k.pixelWidth, h = k.pixelHeight;
            for (int i = 0; i < 4; i++)
            {
                var pojok = i == 0 ? new Vector2(0, h) : i == 1 ? new Vector2(w, h) : i == 2 ? new Vector2(w, 0) : Vector2.zero;
                var t = Kamera.TitikTanah(pojok);
                if (t == null) return;
                var n = DuniaKeNormal(t.Value);
                Bingkai[i] = new Vector2(Mathf.Clamp01(n.x), Mathf.Clamp01(n.y));
            }
            BingkaiAda = true;
        }

        // ------------------------------------------------------------------ interaksi

        /// <summary>Pindahkan kamera ke titik normal peta (dijepit ke batas kamera).</summary>
        public void KeNormal(Vector2 normal)
        {
            if (Kamera == null) return;
            Kamera.KeTitik(NormalKeDunia(normal));
            _kotor = true;
        }

        /// <summary>Klik pada titik normal: kiri memindahkan kamera dan memulai seret (uji), kanan memicu <see cref="KlikKanan"/>.</summary>
        public void Klik(Vector2 normal, bool kanan)
        {
            if (kanan) KlikKanan?.Invoke(NormalKeDunia(normal));
            else
            {
                _tarik = true;
                KeNormal(normal);
            }
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (!LayarKeNormal(e.position, e.pressEventCamera, out var n)) return;
            if (e.button == PointerEventData.InputButton.Left) Klik(n, false);
            else if (e.button == PointerEventData.InputButton.Right) Klik(n, true);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) _tarik = false;
        }

        /// <summary>Hentikan seret (uji).</summary>
        public void LepasTarik() => _tarik = false;

        private bool LayarKeNormal(Vector2 layar, Camera kamera, out Vector2 normal)
        {
            normal = default;
            if (kamera == null)
            {
                if (_kanvas == null) _kanvas = GetComponentInParent<Canvas>();
                var akar = _kanvas != null ? _kanvas.rootCanvas : null;
                if (akar != null && akar.renderMode != RenderMode.ScreenSpaceOverlay) kamera = akar.worldCamera;
            }
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Area, layar, kamera, out var lokal)) return false;
            normal = LokalKeNormal(lokal, Area.rect);
            return true;
        }
    }
}
