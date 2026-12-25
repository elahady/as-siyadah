using System;
using System.Collections.Generic;
using AsSiyadah.Dialog;
using AsSiyadah.Inti;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AsSiyadah.Kampanye
{
    /// <summary>
    /// Menggambar peta kampanye 38 kabupaten/kota Jawa Timur dengan uGUI (satu Graphic berisi isian, garis tepi menyala, dan penanda)
    /// dan menerima klik pada daerah. Rect Transform-nya adalah ruang peta (kiri panel); skala dan tengah ikut ukuran rect, jadi kanvas
    /// ultra lebar (Expand) tetap rapi. Pivot (0, 0): koordinat lokal dihitung dari kiri bawah. Nama daerah adalah anak Text (tidak menerima klik).
    /// Latar (grid, bingkai) digambar <see cref="LatarKampanye"/>; Graphic ini transparan di luar daerah.
    ///
    /// Gaya hologram: milikmu biru bertepi cyan menyala, bisa diserang amber bertepi amber menyala, terkunci abu-abu pudar tanpa pendar.
    /// Daerah terpilih lebih terang dan bergaris putih tebal; daerah di bawah kursor sedikit lebih terang. Penanda: segitiga bahaya di daerah
    /// yang bisa diserang (merah untuk bos), bidik di daerah terpilih, pin markas di Lamongan; kota kecil (enklaf) diberi titik dan namanya
    /// ditaruh di sampingnya. Label ditata serakus: yang terpilih dan yang besar dulu, yang bertumpuk dengan label lebih penting disembunyikan.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GambarPeta : MaskableGraphic, IPointerClickHandler
    {
        public static readonly Color WarnaKuasa = new Color(0.05f, 0.36f, 0.6f);
        public static readonly Color WarnaSerang = new Color(0.5f, 0.3f, 0.03f);
        public static readonly Color WarnaTerkunci = new Color(0.16f, 0.21f, 0.28f);
        public static readonly Color TepiKuasa = new Color(0.2f, 0.86f, 1f);
        public static readonly Color TepiSerang = new Color(1f, 0.66f, 0.1f);
        public static readonly Color TepiTerkunci = new Color(0.4f, 0.48f, 0.58f);
        public static readonly Color WarnaBos = new Color(1f, 0.26f, 0.3f);
        private static readonly Color TeksTerkunci = new Color(0.72f, 0.79f, 0.86f);

        /// <summary>Daerah yang disorot (garis putih tebal).</summary>
        public string DaerahPilihan = "";
        /// <summary>Daerah di bawah kursor (sedikit lebih terang); diperbarui sendiri saat mouse bergerak.</summary>
        public string DaerahSorot
        {
            get => _sorot;
            set { if (_sorot != value) { _sorot = value ?? ""; SetVerticesDirty(); } }
        }
        /// <summary>Dipanggil saat pemain mengklik sebuah daerah (kunci daerah).</summary>
        public Action<string> SaatKlik;

        private const float HurufMin = 9f;
        private const float HurufRujukan = 20f;

        private enum JenisPenanda { Bidik, Bahaya, Markas, Titik }

        private struct Penanda
        {
            public string Kunci;
            public JenisPenanda Jenis;
            public Vector2 Pos;   // dari kiri atas ruang peta
            public float Ukuran;
        }

        private readonly Dictionary<string, Text> _nama = new Dictionary<string, Text>();
        private readonly Dictionary<string, Text> _sub = new Dictionary<string, Text>();
        private readonly Dictionary<string, Rect> _rectLabel = new Dictionary<string, Rect>();
        private readonly Dictionary<string, float> _lebarRujukan = new Dictionary<string, float>();
        private readonly List<Penanda> _penanda = new List<Penanda>();
        private string _sorot = "";
        private Vector2 _posTetikusTerakhir = new Vector2(float.NaN, float.NaN);

        protected override void Awake()
        {
            // Pada Unity 6000.7 CanvasRenderer tidak ikut ditambahkan otomatis untuk Graphic buatan sendiri; tanpa dia peta tidak tergambar.
            if (GetComponent<CanvasRenderer>() == null) gameObject.AddComponent<CanvasRenderer>();
            base.Awake();
            raycastTarget = true;
        }

        private void Update()
        {
            var tetikus = Mouse.current;
            if (tetikus == null) return;
            var pos = tetikus.position.ReadValue();
            if (pos == _posTetikusTerakhir) return;   // hanya saat mouse bergerak (nilai yang diatur kode tidak ditimpa)
            _posTetikusTerakhir = pos;
            var kanvas = GetComponentInParent<Canvas>();
            Camera kamera = kanvas != null && kanvas.renderMode != RenderMode.ScreenSpaceOverlay ? kanvas.worldCamera : null;
            string baru = "";
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, pos, kamera, out var lokal))
            {
                var ukuran = rectTransform.rect.size;
                if (lokal.x >= 0f && lokal.y >= 0f && lokal.x <= ukuran.x && lokal.y <= ukuran.y)
                    baru = GeometriPeta.DaerahDi(new Vector2(lokal.x, ukuran.y - lokal.y), ukuran);
            }
            DaerahSorot = baru;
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

        private static Color Isian(int status) => status == 0 ? WarnaKuasa : status == 1 ? WarnaSerang : WarnaTerkunci;
        private static Color Tepi(int status) => status == 0 ? TepiKuasa : status == 1 ? TepiSerang : TepiTerkunci;

        private static Color WarnaIsian(string kunci, bool terpilih, bool sorot)
        {
            int status = Status(kunci);
            var dasar = Isian(status);
            dasar.a = status == 2 ? 0.92f : 0.82f;
            if (terpilih) dasar = Color.Lerp(dasar, Tepi(status), 0.34f);
            else if (sorot) dasar = Color.Lerp(dasar, Tepi(status), 0.18f);
            return dasar;
        }

        private static bool KotaKecil(string kunci, float skala) => GeometriPeta.Jari(kunci) * skala < GeometriPeta.JariKecilPiksel;

        // ------------------------------------------------------------------ label

        /// <summary>Buat label nama dan keterangan tiap daerah (sekali).</summary>
        public void BuatLabel()
        {
            foreach (var k in GeometriPeta.Kunci)
            {
                _nama[k] = BuatTeks("Nama_" + k, NamaLabel(k).ToUpperInvariant(), true);
                _sub[k] = BuatTeks("Keadaan_" + k, "", false);
            }
            Segarkan();
        }

        private Text BuatTeks(string nama, string isi, bool tebal)
        {
            var t = UiBantu.Label(rectTransform, nama, 18);
            t.text = isi;
            t.alignment = TextAnchor.MiddleCenter;
            if (tebal) t.fontStyle = FontStyle.Bold;
            t.rectTransform.anchorMin = Vector2.zero;
            t.rectTransform.anchorMax = Vector2.zero;
            t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            t.rectTransform.sizeDelta = new Vector2(100, 24);
            var garis = t.GetComponent<Outline>();
            if (garis != null) garis.effectColor = new Color(0.02f, 0.04f, 0.09f, 0.9f);
            t.enabled = false;
            return t;
        }

        /// <summary>Rect label yang tampil sekarang (koordinat lokal ruang peta dari kiri atas, y ke bawah); false bila label itu disembunyikan.</summary>
        public bool CobaRectLabel(string kunci, out Rect rect) => _rectLabel.TryGetValue(kunci, out rect);

        /// <summary>Jenis penanda yang tampil di sebuah daerah ("" bila tak ada): "bidik", "bahaya", "markas", "titik". Untuk uji.</summary>
        public string JenisPenandaDi(string kunci)
        {
            foreach (var p in _penanda) if (p.Kunci == kunci) return p.Jenis.ToString().ToLowerInvariant();
            return "";
        }

        private float LebarRujukan(Text t)
        {
            if (!_lebarRujukan.TryGetValue(t.text, out float w))
            {
                t.fontSize = (int)HurufRujukan;
                w = t.preferredWidth;
                if (w <= 1f) w = 0.6f * HurufRujukan * t.text.Length;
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
            _penanda.Clear();
            var terpakai = new List<Rect>();
            float hurufMaks = Mathf.Clamp(skala * 36f, 11f, 28f);
            float hurufKota = Mathf.Clamp(skala * 21f, HurufMin, 13f);
            float ukuranTanda = Mathf.Clamp(skala * 30f, 12f, 24f);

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
                string teks = NamaLabel(k).ToUpperInvariant();
                if (t.text != teks) t.text = teks;
                bool terpilih = k == DaerahPilihan;
                int status = Status(k);
                t.color = status == 2 ? TeksTerkunci : Color.white;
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
                bool didalam = false;
                if (!kecil)
                {
                    // Di dalam daerah, di titik terdalam, bila muat.
                    float h = Mathf.Min(hurufMaks + (terpilih ? 2f : 0f), HurufRujukan * lebarRuang / rujukan);
                    if (h >= HurufMin && h * 1.2f <= jariPx * 2.4f)
                    {
                        float w = rujukan * h / HurufRujukan + 4f;
                        var r = new Rect(pusat.x - w * 0.5f, pusat.y - h * 0.6f, w, h * 1.2f);
                        if (DalamRuang(r, ukuran) && (terpilih || !Tabrak(terpakai, r))) { huruf = h; rect = r; ada = true; didalam = true; }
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
                // Penanda: di atas label bila label di dalam daerah dan ruangnya cukup; di pusat bila label di luar daerah.
                if (!kecil)
                {
                    bool bos = Data.Daerah.CobaAmbil(k, out var dd) && dd.PunyaSyarat;
                    JenisPenanda? jenis = terpilih ? JenisPenanda.Bidik
                        : (status == 1 || (bos && status == 2)) ? JenisPenanda.Bahaya
                        : (k == PenyambungDaerah.Awal && status == 0) ? JenisPenanda.Markas
                        : (JenisPenanda?)null;
                    if (jenis.HasValue)
                    {
                        float besar = ukuranTanda * (jenis == JenisPenanda.Bidik ? 1.05f : 0.9f);
                        if (ada && didalam)
                        {
                            float butuh = huruf * 0.6f + besar * 1.45f;
                            if (jariPx >= butuh) _penanda.Add(new Penanda { Kunci = k, Jenis = jenis.Value, Pos = new Vector2(pusat.x, rect.yMin - besar * 0.8f), Ukuran = besar });
                        }
                        else if (jariPx >= besar * 0.9f)
                            _penanda.Add(new Penanda { Kunci = k, Jenis = jenis.Value, Pos = pusat, Ukuran = besar });
                    }
                }
                if (!ada) continue;

                terpakai.Add(rect);
                _rectLabel[k] = rect;
                t.enabled = true;
                t.fontSize = Mathf.RoundToInt(huruf);
                t.rectTransform.sizeDelta = rect.size;
                t.rectTransform.anchoredPosition = new Vector2(rect.center.x, ukuran.y - rect.center.y);
                if (terpilih)
                {
                    sub.enabled = true;
                    sub.color = Tepi(status);
                    sub.fontSize = Mathf.Max(9, Mathf.RoundToInt(huruf * 0.7f));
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
            GeometriPeta.Transformasi(ukuran, out float skala, out Vector2 geser);

            // Urutan gambar: terkunci, bisa diserang, milikmu (yang menyala di atas), lalu sorotan; yang terpilih paling akhir.
            var urut = new List<string>(GeometriPeta.Kunci);
            urut.Sort((a, b) =>
            {
                int ra = a == DaerahPilihan ? 4 : a == _sorot ? 3 : 2 - Status(a);
                int rb = b == DaerahPilihan ? 4 : b == _sorot ? 3 : 2 - Status(b);
                // status: 2 (terkunci) lebih dulu = peringkat 0; 0 (milik) = peringkat 2
                return ra.CompareTo(rb);
            });

            foreach (var k in urut)
            {
                var warna = WarnaIsian(k, k == DaerahPilihan, k == _sorot);
                var titik = GeometriPeta.Titik[k];
                int awal = vh.currentVertCount;
                foreach (var p in titik) vh.AddVert(KeLokal(p, skala, geser, ukuran), warna, Vector2.zero);
                var tri = GeometriPeta.Segitiga[k];
                for (int i = 0; i + 2 < tri.Length; i += 3) vh.AddTriangle(awal + tri[i], awal + tri[i + 1], awal + tri[i + 2]);
            }

            var lokal = new List<Vector2>();
            foreach (var k in urut)
            {
                int status = Status(k);
                bool terpilih = k == DaerahPilihan, sorot = k == _sorot;
                var tepi = Tepi(status);
                float jariPx = GeometriPeta.Jari(k) * skala;
                float pendar = Mathf.Clamp(jariPx * 0.8f, 4f, 12f);
                foreach (var cincin in GeometriPeta.Cincin[k])
                {
                    lokal.Clear();
                    foreach (var p in cincin) lokal.Add(KeLokal(p, skala, geser, ukuran));
                    if (status < 2 || terpilih)
                        PelukisUi.Pita(vh, lokal, true, pendar * (terpilih ? 1.5f : 1f), PelukisUi.Alfa(terpilih ? Color.Lerp(tepi, Color.white, 0.5f) : tepi, terpilih ? 0.55f : 0.32f), PelukisUi.Alfa(tepi, 0f));
                    var inti = terpilih ? Color.white : sorot ? Color.Lerp(tepi, Color.white, 0.45f) : status == 2 ? PelukisUi.Alfa(tepi, 0.75f) : tepi;
                    PelukisUi.Pita(vh, lokal, true, terpilih ? 3.4f : sorot ? 2.6f : status == 2 ? 1.4f : 2f, inti, inti);
                }
            }

            // Kota kecil (enklaf): titik supaya tetap kelihatan dan bisa dibidik.
            foreach (var k in GeometriPeta.Kunci)
            {
                if (!KotaKecil(k, skala)) continue;
                int status = Status(k);
                var c = KeLokal(GeometriPeta.Pusat(k), skala, geser, ukuran);
                bool terpilih = k == DaerahPilihan;
                PelukisUi.Lingkaran(vh, c, 6.2f, terpilih ? Color.white : new Color(0.03f, 0.05f, 0.1f, 1f));
                PelukisUi.Lingkaran(vh, c, 4.3f, Color.Lerp(Isian(status), Tepi(status), 0.55f));
                if (terpilih) PelukisUi.Cincin(vh, c, 10f, 1.6f, PelukisUi.Alfa(Color.white, 0.9f));
            }

            // Penanda: bidik, segitiga bahaya, pin markas.
            foreach (var p in _penanda)
            {
                var c = new Vector2(p.Pos.x, ukuran.y - p.Pos.y);
                int status = Status(p.Kunci);
                switch (p.Jenis)
                {
                    case JenisPenanda.Bidik:
                        PelukisUi.Bidik(vh, c, p.Ukuran * 0.5f, 1.7f, status == 0 ? TepiKuasa : status == 1 ? new Color(1f, 0.82f, 0.4f) : Color.white);
                        break;
                    case JenisPenanda.Bahaya:
                        bool bos = Data.Daerah.CobaAmbil(p.Kunci, out var d) && d.PunyaSyarat;
                        var segi = bos ? WarnaBos : TepiSerang;
                        PelukisUi.SegitigaBahaya(vh, c, p.Ukuran * 1.15f, PelukisUi.Alfa(segi, status == 2 ? 0.55f : 1f), new Color(0.06f, 0.05f, 0.04f, 1f));
                        break;
                    case JenisPenanda.Markas:
                        PelukisUi.Cincin(vh, c, p.Ukuran * 0.42f, 1.8f, TepiKuasa);
                        PelukisUi.Lingkaran(vh, c, p.Ukuran * 0.18f, TepiKuasa, 10);
                        break;
                }
            }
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
