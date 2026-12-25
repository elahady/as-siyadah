using System;
using System.Collections.Generic;
using AsSiyadah.Inti;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AsSiyadah.Kampanye
{
    /// <summary>
    /// Menggambar peta kampanye 38 kabupaten/kota Jawa Timur dengan uGUI (satu Graphic berisi isian, garis batas, dan penanda kota kecil)
    /// dan menerima klik pada daerah. Rect Transform-nya adalah ruang peta (kiri panel); skala dan tengah ikut ukuran rect, jadi kanvas
    /// ultra lebar (Expand) tetap rapi. Pivot (0, 0): koordinat lokal dihitung dari kiri bawah. Nama daerah adalah anak Text (tidak menerima klik).
    ///
    /// Isian menurut status: milikmu (merah), bisa diserang (kuning jingga), terkunci (abu-abu kebiruan); daerah terpilih lebih terang
    /// dan bergaris putih tebal. Label: nama di dalam daerah bila muat; kota kecil (enklaf) diberi penanda titik dan namanya ditaruh di
    /// sampingnya. Label ditata serakus: yang terpilih dan yang besar dulu, yang bertumpuk dengan label lebih penting disembunyikan.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GambarPeta : MaskableGraphic, IPointerClickHandler
    {
        public static readonly Color WarnaLatar = new Color(0.1f, 0.2f, 0.32f);
        public static readonly Color WarnaKuasa = new Color(0.8f, 0.14f, 0.12f);
        public static readonly Color WarnaGaris = new Color(0.93f, 0.89f, 0.75f);
        public static readonly Color WarnaSerang = new Color(0.93f, 0.7f, 0.2f);
        public static readonly Color WarnaTerkunci = new Color(0.3f, 0.35f, 0.41f);
        private static readonly Color WarnaBatas = new Color(0.07f, 0.1f, 0.14f);
        private static readonly Color WarnaPantai = new Color(0.62f, 0.72f, 0.8f);

        /// <summary>Daerah yang disorot (garis putih tebal).</summary>
        public string DaerahPilihan = "";
        /// <summary>Dipanggil saat pemain mengklik sebuah daerah (kunci daerah).</summary>
        public Action<string> SaatKlik;

        private const float HurufMin = 9f;
        private const float HurufRujukan = 20f;

        private readonly Dictionary<string, Text> _nama = new Dictionary<string, Text>();
        private readonly Dictionary<string, Text> _sub = new Dictionary<string, Text>();
        private readonly Dictionary<string, Rect> _rectLabel = new Dictionary<string, Rect>();
        private readonly Dictionary<string, float> _lebarRujukan = new Dictionary<string, float>();

        protected override void Awake()
        {
            // Pada Unity 6000.7 CanvasRenderer tidak ikut ditambahkan otomatis untuk Graphic buatan sendiri; tanpa dia peta tidak tergambar.
            if (GetComponent<CanvasRenderer>() == null) gameObject.AddComponent<CanvasRenderer>();
            base.Awake();
            raycastTarget = true;
        }

        // ------------------------------------------------------------------ status dan nama

        /// <summary>0 = milikmu, 1 = bisa diserang, 2 = terkunci (daerah yang belum ada di Data.Daerah dianggap terkunci).</summary>
        public static int Status(string kunci)
        {
            if (Sesi.Dikuasai.Contains(kunci)) return 0;
            if (Data.Daerah.Ada(kunci) && ProgresKampanye.BisaDiserang(kunci)) return 1;
            return 2;
        }

        /// <summary>Nama tampilan: dari Data.Daerah bila ada, jika tidak dari data peta.</summary>
        public static string NamaDaerah(string kunci) =>
            Data.Daerah.CobaAmbil(kunci, out var d) && !string.IsNullOrEmpty(d.Nama) ? d.Nama : GeometriPeta.Nama(kunci);

        /// <summary>Teks pada peta: awalan "Kab. " dibuang; kota kecil bertuliskan "Kota X" supaya tidak tertukar dengan kabupatennya; Surabaya cukup "Surabaya".</summary>
        public static string NamaLabel(string kunci)
        {
            string n = NamaDaerah(kunci);
            if (n.StartsWith("Kab. ", StringComparison.Ordinal)) n = n.Substring(5);   // kabupaten cukup nama kotanya; kota kecil memakai awalan "Kota"
            if (kunci == "surabaya") return n.StartsWith("Kota ", StringComparison.Ordinal) ? n.Substring(5) : n;
            if (kunci.StartsWith("kota_", StringComparison.Ordinal) && !n.StartsWith("Kota ", StringComparison.Ordinal)) return "Kota " + n;
            return n;
        }

        private static Color WarnaIsian(string kunci, bool terpilih)
        {
            int status = Status(kunci);
            Color dasar = status == 0 ? WarnaKuasa : status == 1 ? WarnaSerang : WarnaTerkunci;
            if (Data.Daerah.CobaAmbil(kunci, out var d)) dasar = Color.Lerp(dasar, d.Warna, status == 2 ? 0.06f : 0.1f);
            if (terpilih) dasar = Color.Lerp(dasar, Color.white, 0.28f);
            return dasar;
        }

        private static bool KotaKecil(string kunci, float skala) => GeometriPeta.Jari(kunci) * skala < GeometriPeta.JariKecilPiksel;

        // ------------------------------------------------------------------ label

        /// <summary>Buat label nama dan keterangan tiap daerah (sekali).</summary>
        public void BuatLabel()
        {
            foreach (var k in GeometriPeta.Kunci)
            {
                _nama[k] = BuatTeks("Nama_" + k, NamaLabel(k));
                _sub[k] = BuatTeks("Keadaan_" + k, "");
            }
            Segarkan();
        }

        private Text BuatTeks(string nama, string isi)
        {
            var t = UiBantu.Label(rectTransform, nama, 18);
            t.text = isi;
            t.alignment = TextAnchor.MiddleCenter;
            t.rectTransform.anchorMin = Vector2.zero;
            t.rectTransform.anchorMax = Vector2.zero;
            t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            t.rectTransform.sizeDelta = new Vector2(100, 24);
            t.enabled = false;
            return t;
        }

        /// <summary>Rect label yang tampil sekarang (koordinat lokal ruang peta dari kiri atas, y ke bawah); false bila label itu disembunyikan.</summary>
        public bool CobaRectLabel(string kunci, out Rect rect) => _rectLabel.TryGetValue(kunci, out rect);

        private float LebarRujukan(Text t)
        {
            if (!_lebarRujukan.TryGetValue(t.text, out float w))
            {
                t.fontSize = (int)HurufRujukan;
                w = t.preferredWidth;
                if (w <= 1f) w = 0.55f * HurufRujukan * t.text.Length;
                _lebarRujukan[t.text] = w;
            }
            return w;
        }

        private static Vector2 KeLayar(Vector2 titikPeta, float skala, Vector2 geser) => geser + titikPeta * skala;

        private static Vector2 KeLokal(Vector2 titikPeta, float skala, Vector2 geser, Vector2 ukuran) =>
            new Vector2(geser.x + titikPeta.x * skala, ukuran.y - (geser.y + titikPeta.y * skala));

        private static bool Tabrak(List<Rect> terpakai, Rect r)
        {
            r = Rect.MinMaxRect(r.xMin - 2f, r.yMin - 1f, r.xMax + 2f, r.yMax + 1f);
            foreach (var u in terpakai) if (u.Overlaps(r)) return true;
            return false;
        }

        private static bool DalamRuang(Rect r, Vector2 ukuran) => r.xMin >= 0f && r.yMin >= 0f && r.xMax <= ukuran.x && r.yMax <= ukuran.y;

        /// <summary>Gambar ulang dan letakkan label (panggil setiap keadaan atau ukuran berubah).</summary>
        public void Segarkan()
        {
            SetVerticesDirty();
            var ukuran = rectTransform.rect.size;
            if (_nama.Count == 0 || ukuran.x <= 0f || ukuran.y <= 0f) return;
            GeometriPeta.Transformasi(ukuran, out float skala, out Vector2 geser);
            _rectLabel.Clear();
            var terpakai = new List<Rect>();
            float hurufMaks = Mathf.Clamp(skala * 38f, 11f, 30f);
            float hurufKota = Mathf.Clamp(skala * 22f, HurufMin, 13f);

            var urut = new List<string>(GeometriPeta.Kunci);
            urut.Sort((a, b) =>
            {
                int pa = a == DaerahPilihan ? 0 : KotaKecil(a, skala) ? 2 : 1;
                int pb = b == DaerahPilihan ? 0 : KotaKecil(b, skala) ? 2 : 1;
                if (pa != pb) return pa.CompareTo(pb);
                return GeometriPeta.Jari(b).CompareTo(GeometriPeta.Jari(a));
            });

            foreach (var k in urut)
            {
                var t = _nama[k];
                var sub = _sub[k];
                string teks = NamaLabel(k);
                if (t.text != teks) t.text = teks;
                bool terpilih = k == DaerahPilihan;
                sub.enabled = false;
                t.enabled = false;
                var pusat = KeLayar(GeometriPeta.Pusat(k), skala, geser);   // dari kiri atas
                float jariPx = GeometriPeta.Jari(k) * skala;
                float lebarRuang = GeometriPeta.LebarMendatar(k) * skala * 0.92f;
                float rujukan = LebarRujukan(t);
                bool kecil = KotaKecil(k, skala);

                float huruf = 0f;
                Rect rect = default;
                bool ada = false;
                if (!kecil)
                {
                    // Di dalam daerah, di titik terdalam, bila muat.
                    float h = Mathf.Min(hurufMaks + (terpilih ? 2f : 0f), HurufRujukan * lebarRuang / rujukan);
                    if (h >= HurufMin && h * 1.2f <= jariPx * 2.4f)
                    {
                        float w = rujukan * h / HurufRujukan + 4f;
                        var r = new Rect(pusat.x - w * 0.5f, pusat.y - h * 0.6f, w, h * 1.2f);
                        if (DalamRuang(r, ukuran) && (terpilih || !Tabrak(terpakai, r))) { huruf = h; rect = r; ada = true; }
                    }
                }
                if (!ada)
                {
                    // Di samping daerah: kanan, kiri, bawah, atas (kota kecil dan daerah yang terlalu sempit untuk namanya).
                    float h = terpilih ? Mathf.Max(hurufKota + 1f, 11f) : hurufKota;
                    float w = rujukan * h / HurufRujukan + 4f;
                    float jarak = (kecil ? 4.5f : Mathf.Max(jariPx, 4f)) + 2f;
                    var calon = new[]
                    {
                        new Rect(pusat.x + jarak, pusat.y - h * 0.6f, w, h * 1.2f),
                        new Rect(pusat.x - jarak - w, pusat.y - h * 0.6f, w, h * 1.2f),
                        new Rect(pusat.x - w * 0.5f, pusat.y + jarak, w, h * 1.2f),
                        new Rect(pusat.x - w * 0.5f, pusat.y - jarak - h * 1.2f, w, h * 1.2f),
                    };
                    foreach (var r in calon)
                        if (DalamRuang(r, ukuran) && !Tabrak(terpakai, r)) { huruf = h; rect = r; ada = true; break; }
                    if (!ada && terpilih) { huruf = h; rect = calon[0]; ada = true; }
                }
                if (!ada) continue;

                terpakai.Add(rect);
                _rectLabel[k] = rect;
                t.enabled = true;
                t.fontSize = Mathf.RoundToInt(huruf);
                t.fontStyle = terpilih ? FontStyle.Bold : FontStyle.Normal;
                t.rectTransform.sizeDelta = rect.size;
                t.rectTransform.anchoredPosition = new Vector2(rect.center.x, ukuran.y - rect.center.y);
                if (terpilih)
                {
                    sub.enabled = true;
                    sub.fontSize = Mathf.Max(9, Mathf.RoundToInt(huruf * 0.8f));
                    sub.rectTransform.sizeDelta = new Vector2(Mathf.Max(80f, rect.width), sub.fontSize * 1.3f);
                    sub.rectTransform.anchoredPosition = new Vector2(rect.center.x, ukuran.y - (rect.yMax + sub.fontSize * 0.7f));
                }
            }
            // Keterangan status ada di semua daerah (Text "Keadaan_"), hanya yang terpilih yang tampil.
            foreach (var k in GeometriPeta.Kunci)
            {
                int s = Status(k);
                _sub[k].text = s == 0 ? "milikmu" : s == 1 ? "serang" : "terkunci";
            }
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            if (_nama.Count > 0) Segarkan();
        }

        // ------------------------------------------------------------------ gambar

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var ukuran = rectTransform.rect.size;
            if (ukuran.x <= 0f || ukuran.y <= 0f) return;
            Kotak(vh, Vector2.zero, ukuran, WarnaLatar);
            GeometriPeta.Transformasi(ukuran, out float skala, out Vector2 geser);

            foreach (var k in GeometriPeta.Kunci)
            {
                var warna = WarnaIsian(k, k == DaerahPilihan);
                var titik = GeometriPeta.Titik[k];
                int awal = vh.currentVertCount;
                foreach (var p in titik) vh.AddVert(KeLokal(p, skala, geser, ukuran), warna, Vector2.zero);
                var tri = GeometriPeta.Segitiga[k];
                for (int i = 0; i + 2 < tri.Length; i += 3) vh.AddTriangle(awal + tri[i], awal + tri[i + 1], awal + tri[i + 2]);
            }
            foreach (var r in GeometriPeta.Ruas)
                Ruas(vh, KeLokal(r.A, skala, geser, ukuran), KeLokal(r.B, skala, geser, ukuran), r.Pantai ? WarnaPantai : WarnaBatas, r.Pantai ? 1.6f : 1.3f);

            if (GeometriPeta.Cincin.TryGetValue(DaerahPilihan ?? "", out var sorot))
                foreach (var cincin in sorot)
                    for (int i = 0; i < cincin.Length; i++)
                        Ruas(vh, KeLokal(cincin[i], skala, geser, ukuran), KeLokal(cincin[(i + 1) % cincin.Length], skala, geser, ukuran), Color.white, 3.4f);

            // Penanda titik untuk kota kecil, supaya tetap kelihatan dan bisa dibidik.
            foreach (var k in GeometriPeta.Kunci)
            {
                if (!KotaKecil(k, skala)) continue;
                var c = KeLokal(GeometriPeta.Pusat(k), skala, geser, ukuran);
                Lingkaran(vh, c, 5.6f, k == DaerahPilihan ? Color.white : WarnaBatas);
                Lingkaran(vh, c, 3.8f, WarnaIsian(k, k == DaerahPilihan));
            }
        }

        private static void Kotak(VertexHelper vh, Vector2 min, Vector2 maks, Color warna)
        {
            int i = vh.currentVertCount;
            vh.AddVert(new Vector2(min.x, min.y), warna, Vector2.zero);
            vh.AddVert(new Vector2(min.x, maks.y), warna, Vector2.zero);
            vh.AddVert(new Vector2(maks.x, maks.y), warna, Vector2.zero);
            vh.AddVert(new Vector2(maks.x, min.y), warna, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }

        /// <summary>Satu ruas garis tebal: persegi panjang yang diperpanjang separuh tebal di tiap ujung supaya sudut tertutup (warna buram, tidak menebal di sambungan).</summary>
        private static void Ruas(VertexHelper vh, Vector2 a, Vector2 b, Color warna, float tebal)
        {
            var arah = b - a;
            if (arah.sqrMagnitude < 1e-6f) return;
            arah.Normalize();
            float separuh = tebal * 0.5f;
            var n = new Vector2(-arah.y, arah.x) * separuh;
            var m = arah * separuh;
            int k = vh.currentVertCount;
            vh.AddVert(a - m + n, warna, Vector2.zero);
            vh.AddVert(a - m - n, warna, Vector2.zero);
            vh.AddVert(b + m - n, warna, Vector2.zero);
            vh.AddVert(b + m + n, warna, Vector2.zero);
            vh.AddTriangle(k, k + 1, k + 2);
            vh.AddTriangle(k, k + 2, k + 3);
        }

        private static void Lingkaran(VertexHelper vh, Vector2 pusat, float jari, Color warna)
        {
            const int Sisi = 14;
            int k = vh.currentVertCount;
            vh.AddVert(pusat, warna, Vector2.zero);
            for (int i = 0; i < Sisi; i++)
            {
                float sudut = i * Mathf.PI * 2f / Sisi;
                vh.AddVert(pusat + new Vector2(Mathf.Cos(sudut), Mathf.Sin(sudut)) * jari, warna, Vector2.zero);
            }
            for (int i = 0; i < Sisi; i++) vh.AddTriangle(k, k + 1 + i, k + 1 + (i + 1) % Sisi);
        }

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, e.position, e.pressEventCamera, out var lokal)) return;
            var ukuran = rectTransform.rect.size;
            // lokal dari kiri bawah (pivot 0,0) -> dari kiri atas.
            var nama = GeometriPeta.DaerahDi(new Vector2(lokal.x, ukuran.y - lokal.y), ukuran);
            if (nama != "") SaatKlik?.Invoke(nama);
        }
    }
}
