using System.Collections.Generic;
using AsSiyadah.Inti;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Kuas gambar untuk Graphic uGUI. Memakai koordinat gaya Godot: asal KIRI ATAS, y ke bawah (satuan kanvas);
    /// diubah ke koordinat lokal uGUI (asal kiri bawah) di sini, supaya angka dari hud.gd (draw_rect, draw_circle,
    /// draw_colored_polygon, draw_polyline) bisa disalin apa adanya.
    /// </summary>
    internal readonly struct Kuas
    {
        private readonly VertexHelper _vh;
        private readonly float _tinggi;

        public Kuas(VertexHelper vh, float tinggi)
        {
            _vh = vh;
            _tinggi = tinggi;
        }

        private int Titik(float x, float y, Color warna)
        {
            _vh.AddVert(new Vector3(x, _tinggi - y, 0f), warna, Vector2.zero);
            return _vh.currentVertCount - 1;
        }

        /// <summary>draw_rect(Rect2(x, y, w, h), warna) terisi.</summary>
        public void Persegi(float x, float y, float w, float h, Color warna)
        {
            int a = Titik(x, y, warna);
            Titik(x + w, y, warna);
            Titik(x + w, y + h, warna);
            Titik(x, y + h, warna);
            _vh.AddTriangle(a, a + 1, a + 2);
            _vh.AddTriangle(a, a + 2, a + 3);
        }

        /// <summary>draw_rect(..., false, lebar): bingkai dengan garis berpusat di tepi.</summary>
        public void Bingkai(float x, float y, float w, float h, float lebar, Color warna)
        {
            float t = lebar * 0.5f;
            Persegi(x - t, y - t, w + lebar, lebar, warna);                 // atas
            Persegi(x - t, y + h - t, w + lebar, lebar, warna);             // bawah
            Persegi(x - t, y + t, lebar, h - lebar, warna);                 // kiri
            Persegi(x + w - t, y + t, lebar, h - lebar, warna);             // kanan
        }

        /// <summary>draw_circle(pusat, jari, warna): kipas segitiga.</summary>
        public void Lingkaran(Vector2 pusat, float jari, Color warna)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt(jari * 3f), 8, 28);
            int c = Titik(pusat.x, pusat.y, warna);
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.PI * 2f * i / n;
                Titik(pusat.x + Mathf.Cos(a) * jari, pusat.y + Mathf.Sin(a) * jari, warna);
            }
            for (int i = 0; i < n; i++)
                _vh.AddTriangle(c, c + 1 + i, c + 1 + (i + 1) % n);
        }

        /// <summary>draw_colored_polygon untuk poligon cembung (semua poligon HUD cembung): kipas dari titik pertama.</summary>
        public void Poligon(Vector2[] titik, Color warna)
        {
            int a = Titik(titik[0].x, titik[0].y, warna);
            for (int i = 1; i < titik.Length; i++) Titik(titik[i].x, titik[i].y, warna);
            for (int i = 1; i < titik.Length - 1; i++) _vh.AddTriangle(a, a + i, a + i + 1);
        }

        /// <summary>Satu ruas garis bertebal <paramref name="lebar"/>.</summary>
        public void Garis(Vector2 dari, Vector2 ke, float lebar, Color warna)
        {
            var arah = ke - dari;
            if (arah.sqrMagnitude < 1e-6f) return;
            arah.Normalize();
            var samping = new Vector2(-arah.y, arah.x) * (lebar * 0.5f);
            var ujung = arah * (lebar * 0.5f);   // perpanjang sedikit agar sambungan tidak bercelah
            int a = Titik(dari.x - ujung.x + samping.x, dari.y - ujung.y + samping.y, warna);
            Titik(ke.x + ujung.x + samping.x, ke.y + ujung.y + samping.y, warna);
            Titik(ke.x + ujung.x - samping.x, ke.y + ujung.y - samping.y, warna);
            Titik(dari.x - ujung.x - samping.x, dari.y - ujung.y - samping.y, warna);
            _vh.AddTriangle(a, a + 1, a + 2);
            _vh.AddTriangle(a, a + 2, a + 3);
        }

        public static Color Terangkan(Color c, float jumlah) => new Color(
            Mathf.Lerp(c.r, 1f, jumlah), Mathf.Lerp(c.g, 1f, jumlah), Mathf.Lerp(c.b, 1f, jumlah), c.a);
    }

    /// <summary>Ikon kecil bahan 20x20, digambar dari bentuk dasar (padanan kelas Ikon di hud.gd). Tidak menerima klik.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class GrafikIkon : MaskableGraphic
    {
        public string Jenis = "";

        protected override void Awake()
        {
            // Unity 6000.7: RequireComponent saja tidak menambahkan CanvasRenderer ke Graphic buatan sendiri (lihat GambarPeta.Awake); tanpa dia tidak tergambar.
            if (GetComponent<CanvasRenderer>() == null) gameObject.AddComponent<CanvasRenderer>();
            base.Awake();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var k = new Kuas(vh, rectTransform.rect.height);
            var c = new Vector2(10, 10);
            switch (Jenis)
            {
                case "pangan":
                    k.Lingkaran(c + new Vector2(0, 1), 7, new Color(0.9f, 0.2f, 0.28f));
                    k.Lingkaran(c + new Vector2(-2, -1), 2, new Color(1, 0.7f, 0.7f, 0.8f));
                    k.Poligon(new[] { new Vector2(10, 4), new Vector2(15, 1), new Vector2(13, 6) }, new Color(0.3f, 0.75f, 0.3f));
                    break;
                case "kayu":
                    k.Persegi(2, 6, 16, 9, new Color(0.55f, 0.36f, 0.18f));
                    k.Persegi(2, 6, 16, 2, new Color(0.7f, 0.5f, 0.26f));
                    k.Lingkaran(new Vector2(3, 10.5f), 4.5f, new Color(0.82f, 0.62f, 0.34f));
                    k.Lingkaran(new Vector2(3, 10.5f), 2, new Color(0.6f, 0.42f, 0.2f));
                    break;
                case "emas":
                    k.Lingkaran(c, 8, new Color(0.75f, 0.55f, 0.1f));
                    k.Lingkaran(c, 6.5f, new Color(1.0f, 0.82f, 0.25f));
                    k.Lingkaran(c, 3.5f, new Color(0.9f, 0.7f, 0.15f));
                    break;
                case "batu":
                    k.Poligon(new[] { new Vector2(2, 14), new Vector2(4, 6), new Vector2(9, 3), new Vector2(15, 5), new Vector2(18, 13), new Vector2(12, 16) }, new Color(0.62f, 0.62f, 0.66f));
                    k.Poligon(new[] { new Vector2(4, 6), new Vector2(9, 3), new Vector2(15, 5), new Vector2(10, 9) }, new Color(0.8f, 0.8f, 0.84f));
                    break;
                case "minyak":
                    k.Lingkaran(new Vector2(10, 12), 6, new Color(0.1f, 0.1f, 0.16f));
                    k.Poligon(new[] { new Vector2(10, 2), new Vector2(5, 11), new Vector2(15, 11) }, new Color(0.1f, 0.1f, 0.16f));
                    k.Lingkaran(new Vector2(8, 12), 1.8f, new Color(0.6f, 0.65f, 0.8f, 0.8f));
                    break;
                case "uranium":
                    var p = new Vector2[6];
                    for (int i = 0; i < 6; i++)
                        p[i] = c + new Vector2(Mathf.Sin(Mathf.PI * 2f * i / 6f), Mathf.Cos(Mathf.PI * 2f * i / 6f)) * 8f;
                    k.Poligon(p, new Color(0.3f, 0.85f, 0.2f));
                    k.Lingkaran(c, 3.5f, new Color(0.08f, 0.2f, 0.06f));
                    k.Lingkaran(c, 1.6f, new Color(0.7f, 1.0f, 0.4f));
                    break;
                case "pop":
                    k.Lingkaran(new Vector2(10, 5.5f), 3.6f, new Color(0.95f, 0.8f, 0.65f));
                    k.Poligon(new[] { new Vector2(3, 18), new Vector2(4, 11), new Vector2(8, 9.5f), new Vector2(12, 9.5f), new Vector2(16, 11), new Vector2(17, 18) }, new Color(0.55f, 0.72f, 0.95f));
                    break;
            }
        }

        public void Atur(string jenis)
        {
            Jenis = jenis;
            SetVerticesDirty();
        }
    }

    /// <summary>
    /// Peta mini (padanan kelas Minimap di hud.gd): tanah, rintangan, sumber, bangunan, unit, dan kerucut pandang kamera.
    /// Digambar ulang lewat <c>SetVerticesDirty</c> oleh <see cref="Hud"/> (tiap 0,12 detik). Menerima klik (memblokir seleksi di belakangnya).
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class GrafikMinimap : MaskableGraphic
    {
        public Hud Hud;
        public readonly List<Rect> Medan = new List<Rect>();
        private readonly List<Vector2> _sudut = new List<Vector2>(4);

        protected override void Awake()
        {
            // Unity 6000.7: RequireComponent saja tidak menambahkan CanvasRenderer ke Graphic buatan sendiri (lihat GambarPeta.Awake); tanpa dia tidak tergambar.
            if (GetComponent<CanvasRenderer>() == null) gameObject.AddComponent<CanvasRenderer>();
            base.Awake();
        }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var d = Hud != null ? Hud.Dunia : null;
            if (d == null) return;
            float ukuran = Hud.UkuranMinimap;
            var k = new Kuas(vh, rectTransform.rect.height);

            k.Persegi(0, 0, ukuran, ukuran, new Color(0.27f, 0.4f, 0.2f));
            foreach (float tengah in new[] { 36.0f, -38.0f })
                k.Lingkaran(Hud.MinimapTitik(0, tengah), 14, new Color(0.42f, 0.36f, 0.24f));
            for (int i = 0; i < Medan.Count; i++)
            {
                var r = Medan[i];
                var a = Hud.MinimapTitik(r.xMin, r.yMin);          // Rect.y = sumbu Z dunia
                var b = Hud.MinimapTitik(r.xMax, r.yMax);          // (x dicerminkan: a.x > b.x)
                if (r.width < 1.5f)
                    k.Lingkaran((a + b) * 0.5f, 1.6f, new Color(0.12f, 0.3f, 0.14f));
                else
                    k.Persegi(Mathf.Min(a.x, b.x), a.y, Mathf.Abs(b.x - a.x), b.y - a.y, new Color(0.52f, 0.5f, 0.48f));
            }
            foreach (var s in d.DaftarSumber)
            {
                if (s == null) continue;
                var warna = Kuas.Terangkan(Hud.WarnaBahan(s.Bahan), 0.15f);
                var p = Hud.MinimapTitik(s.transform.position.x, s.transform.position.z);
                k.Persegi(p.x - 1.5f, p.y - 1.5f, 3, 3, warna);
            }
            foreach (var b in d.DaftarBangunan)
            {
                if (b == null) continue;
                var warna = Kuas.Terangkan(b.WarnaPakai, 0.2f);
                float sisi = Mathf.Max(4.0f, b.Ukuran * 2.0f * 0.8f);
                var p = Hud.MinimapTitik(b.transform.position.x, b.transform.position.z) - Vector2.one * (sisi * 0.5f);
                k.Persegi(p.x, p.y, sisi, sisi, warna);
                k.Bingkai(p.x, p.y, sisi, sisi, 1.0f, new Color(0, 0, 0, 0.7f));
            }
            foreach (var u in d.DaftarUnit)
            {
                if (u == null) continue;
                bool pahlawan = Data.Unit.CobaAmbil(u.Jenis, out var du) && du.Pahlawan;
                var p = Hud.MinimapTitik(u.transform.position.x, u.transform.position.z);
                var warna = Kuas.Terangkan(u.WarnaPakai, 0.35f);
                k.Lingkaran(p, pahlawan ? 3.2f : 2.0f, pahlawan ? Color.white : new Color(0, 0, 0, 0.6f));
                k.Lingkaran(p, pahlawan ? 2.4f : 1.4f, warna);
            }

            // Kerucut pandang kamera: empat pojok layar jatuh di tanah; digambar hanya bila keempatnya kena tanah.
            var sudut = _sudut;
            if (Hud.KerucutPandang(sudut))
            {
                for (int i = 0; i < 4; i++) k.Garis(sudut[i], sudut[(i + 1) % 4], 1.5f, new Color(1, 1, 1, 0.9f));
            }
            k.Bingkai(0, 0, ukuran, ukuran, 2.0f, new Color(0.9f, 0.9f, 0.95f, 0.7f));
        }
    }

    /// <summary>Menerima tekan tetikus pada minimap (kiri: pindah kamera dan seret; kanan: perintah jalan).</summary>
    internal sealed class PenangkapMinimap : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public Hud Hud;
        public void OnPointerDown(PointerEventData e) => Hud.MinimapTekan(e);
        public void OnPointerUp(PointerEventData e) => Hud.MinimapLepas(e);
    }

    /// <summary>Teks petunjuk (tooltip) yang muncul 0,5 detik setelah penunjuk diam di atas elemen ini (padanan tooltip_text Godot).</summary>
    internal sealed class PetunjukHud : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Hud Hud;
        public string Teks = "";
        public void OnPointerEnter(PointerEventData e) => Hud.MasukPetunjuk(this);
        public void OnPointerExit(PointerEventData e) => Hud.KeluarPetunjuk(this);
        private void OnDisable() { if (Hud != null) Hud.KeluarPetunjuk(this); }
    }

    /// <summary>Warna teks tombol menurut keadaan (tema Godot: normal, hover putih, mati kelabu). Juga penanda bahwa tombol sudah ditema.</summary>
    internal sealed class TemaTombol : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private Button _tombol;
        private Text _teks;
        private bool _atas;

        public void OnPointerEnter(PointerEventData e) => _atas = true;
        public void OnPointerExit(PointerEventData e) => _atas = false;
        private void OnDisable() => _atas = false;

        private void LateUpdate()
        {
            if (_tombol == null) _tombol = GetComponent<Button>();
            if (_teks == null) _teks = GetComponentInChildren<Text>(true);
            if (_tombol == null || _teks == null) return;
            _teks.color = !_tombol.interactable ? GayaHud.TeksMati : _atas ? Color.white : GayaHud.TeksNormal;
        }
    }

    /// <summary>Tema tombol dan panel (padanan Theme di hud.gd): gaya kotak bulat dibuat sebagai sprite 9-irisan, sekali, lalu dipakai ulang.</summary>
    internal static class GayaHud
    {
        public static readonly Color TeksNormal = new Color(0.94f, 0.96f, 0.98f);
        public static readonly Color TeksMati = new Color(0.5f, 0.52f, 0.55f);
        private const int Skala = 4;   // texel per satuan kanvas (tajam sampai skala kanvas 2x lebih)

        private static readonly Dictionary<string, Sprite> _simpan = new Dictionary<string, Sprite>();

        public static Sprite Panel => Ambil("panel", 8f, 1f, new Color(0.05f, 0.07f, 0.09f, 0.8f), new Color(1, 1, 1, 0.14f));
        public static Sprite Normal => Ambil("normal", 6f, 1f, new Color(0.1f, 0.14f, 0.17f, 0.9f), new Color(0.5f, 0.62f, 0.68f, 0.7f));
        public static Sprite Hover => Ambil("hover", 6f, 1f, new Color(0.16f, 0.23f, 0.27f, 0.95f), new Color(0.5f, 0.62f, 0.68f, 0.7f));
        public static Sprite Tekan => Ambil("pressed", 6f, 1f, new Color(0.2f, 0.32f, 0.26f, 0.95f), new Color(0.5f, 0.62f, 0.68f, 0.7f));
        public static Sprite Mati => Ambil("disabled", 6f, 1f, new Color(0.08f, 0.08f, 0.09f, 0.7f), new Color(0.5f, 0.62f, 0.68f, 0.2f));

        private static Sprite Ambil(string kunci, float jari, float garis, Color isi, Color tepi)
        {
            if (_simpan.TryGetValue(kunci, out var ada) && ada != null) return ada;
            var s = Buat(jari, garis, isi, tepi);
            _simpan[kunci] = s;
            return s;
        }

        /// <summary>Kotak bulat berbingkai (jari-jari dan garis dalam satuan kanvas) sebagai Sprite 9-irisan.</summary>
        private static Sprite Buat(float jari, float garis, Color isi, Color tepi)
        {
            int sudut = Mathf.CeilToInt(jari * Skala);
            int ukuran = sudut * 2 + 4;
            float r = jari * Skala, g = garis * Skala, setengah = ukuran * 0.5f;
            var tekstur = new Texture2D(ukuran, ukuran, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
                name = "TemaHud",
            };
            var piksel = new Color[ukuran * ukuran];
            for (int y = 0; y < ukuran; y++)
            {
                for (int x = 0; x < ukuran; x++)
                {
                    // Jarak bertanda ke kotak bulat (negatif = di dalam).
                    float qx = Mathf.Abs(x + 0.5f - setengah) - (setengah - r);
                    float qy = Mathf.Abs(y + 0.5f - setengah) - (setengah - r);
                    float luar = Mathf.Sqrt(Mathf.Max(qx, 0) * Mathf.Max(qx, 0) + Mathf.Max(qy, 0) * Mathf.Max(qy, 0))
                        + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
                    float liputanLuar = Mathf.Clamp01(0.5f - luar);
                    float liputanDalam = Mathf.Clamp01(0.5f - (luar + g));
                    var rgb = Color.Lerp(tepi, isi, liputanDalam);
                    float alfa = liputanLuar * Mathf.Lerp(tepi.a, isi.a, liputanDalam);
                    piksel[y * ukuran + x] = new Color(rgb.r, rgb.g, rgb.b, alfa);
                }
            }
            tekstur.SetPixels(piksel);
            tekstur.Apply(false, true);
            return Sprite.Create(tekstur, new Rect(0, 0, ukuran, ukuran), new Vector2(0.5f, 0.5f), 100f * Skala, 0,
                SpriteMeshType.FullRect, new Vector4(sudut, sudut, sudut, sudut));
        }

        /// <summary>Terapkan tema tombol Godot (gaya, ukuran huruf 15, warna teks) ke satu Button uGUI. Aman dipanggil berulang.</summary>
        public static void TerapkanTombol(Button b)
        {
            if (b == null || b.GetComponent<TemaTombol>() != null) return;
            var gambar = b.targetGraphic as Image;
            if (gambar == null) gambar = b.GetComponent<Image>();
            if (gambar == null) return;
            gambar.sprite = Normal;
            gambar.type = Image.Type.Sliced;
            gambar.color = Color.white;
            b.targetGraphic = gambar;
            b.transition = Selectable.Transition.SpriteSwap;
            b.spriteState = new SpriteState
            {
                highlightedSprite = Hover,
                pressedSprite = Tekan,
                selectedSprite = Normal,
                disabledSprite = Mati,
            };
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            foreach (var t in b.GetComponentsInChildren<Text>(true))
            {
                t.fontSize = 15;
                t.color = TeksNormal;
            }
            b.gameObject.AddComponent<TemaTombol>();
        }
    }
}
