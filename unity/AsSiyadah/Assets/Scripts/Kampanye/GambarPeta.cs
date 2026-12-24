using System;
using System.Collections.Generic;
using AsSiyadah.Inti;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AsSiyadah.Kampanye
{
    /// <summary>
    /// Menggambar peta kampanye dengan uGUI (satu Graphic berisi isian poligon dan garis tepi) dan menerima klik pada daerah.
    /// Rect Transform-nya adalah ruang peta (kiri panel); skala dan tengah ikut ukuran rect, jadi kanvas ultra lebar (Expand) tetap rapi.
    /// Pivot (0, 0): koordinat lokal dihitung dari kiri bawah. Nama daerah adalah anak Text (tidak menerima klik).
    /// </summary>
    public sealed class GambarPeta : MaskableGraphic, IPointerClickHandler
    {
        public static readonly Color WarnaLatar = new Color(0.1f, 0.2f, 0.32f);
        public static readonly Color WarnaKuasa = new Color(0.8f, 0.14f, 0.12f);
        public static readonly Color WarnaGaris = new Color(0.93f, 0.89f, 0.75f);

        /// <summary>Daerah yang disorot (garis putih tebal).</summary>
        public string DaerahPilihan = "";
        /// <summary>Dipanggil saat pemain mengklik sebuah daerah (nama daerah).</summary>
        public Action<string> SaatKlik;

        private readonly Dictionary<string, Text> _nama = new Dictionary<string, Text>();
        private readonly Dictionary<string, Text> _sub = new Dictionary<string, Text>();

        protected override void Awake()
        {
            base.Awake();
            raycastTarget = true;
        }

        /// <summary>Buat label nama dan keterangan tiap daerah (sekali).</summary>
        public void BuatLabel()
        {
            foreach (var kv in GeometriPeta.Batas)
            {
                _nama[kv.Key] = BuatTeks("Nama_" + kv.Key, Data.Daerah[kv.Key].Nama);
                _sub[kv.Key] = BuatTeks("Keadaan_" + kv.Key, "");
            }
            Segarkan();
        }

        private Text BuatTeks(string nama, string isi)
        {
            var t = UiBantu.Label(rectTransform, nama, 24);
            t.text = isi;
            t.alignment = TextAnchor.MiddleCenter;
            t.rectTransform.anchorMin = Vector2.zero;
            t.rectTransform.anchorMax = Vector2.zero;
            t.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            t.rectTransform.sizeDelta = new Vector2(400, 60);
            return t;
        }

        /// <summary>Gambar ulang dan letakkan label (panggil setiap keadaan atau ukuran berubah).</summary>
        public void Segarkan()
        {
            SetVerticesDirty();
            var ukuran = rectTransform.rect.size;
            GeometriPeta.Transformasi(ukuran, out float skala, out Vector2 geser);
            foreach (var kv in _nama)
            {
                var pusat = GeometriPeta.Pusat(kv.Key);
                var sub = _sub[kv.Key];
                int hurufNama = Mathf.Max(8, Mathf.RoundToInt(30f * skala));
                int hurufSub = Mathf.Max(6, Mathf.RoundToInt(18f * skala));
                kv.Value.fontSize = hurufNama;
                sub.fontSize = hurufSub;
                kv.Value.rectTransform.sizeDelta = new Vector2(360f * skala + 40f, hurufNama * 1.5f);
                sub.rectTransform.sizeDelta = new Vector2(360f * skala + 40f, hurufSub * 1.5f);
                kv.Value.rectTransform.anchoredPosition = KeLokal(pusat + new Vector2(0, -2f), skala, geser, ukuran);
                sub.rectTransform.anchoredPosition = KeLokal(pusat + new Vector2(0, 24f), skala, geser, ukuran);
                sub.text = Sesi.Dikuasai.Contains(kv.Key) ? "milikmu" : (ProgresKampanye.BisaDiserang(kv.Key) ? "serang" : "terkunci");
            }
        }

        private static Vector2 KeLokal(Vector2 titikPeta, float skala, Vector2 geser, Vector2 ukuran) =>
            new Vector2(geser.x + titikPeta.x * skala, ukuran.y - (geser.y + titikPeta.y * skala));

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            if (_nama.Count > 0) Segarkan();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var ukuran = rectTransform.rect.size;
            if (ukuran.x <= 0f || ukuran.y <= 0f) return;
            Kotak(vh, Vector2.zero, ukuran, WarnaLatar);
            GeometriPeta.Transformasi(ukuran, out float skala, out Vector2 geser);

            foreach (var kv in GeometriPeta.Poligon)
            {
                var d = Data.Daerah[kv.Key];
                Color warna = Color.Lerp(d.Warna, new Color(0.35f, 0.35f, 0.35f), 0.75f);   // terkunci
                if (Sesi.Dikuasai.Contains(kv.Key)) warna = WarnaKuasa;
                else if (ProgresKampanye.BisaDiserang(kv.Key)) warna = d.Warna;

                int awal = vh.currentVertCount;
                foreach (var p in kv.Value) vh.AddVert(KeLokal(p, skala, geser, ukuran), warna, Vector2.zero);
                var tri = GeometriPeta.Segitiga[kv.Key];
                for (int i = 0; i + 2 < tri.Length; i += 3) vh.AddTriangle(awal + tri[i], awal + tri[i + 1], awal + tri[i + 2]);
            }
            foreach (var kv in GeometriPeta.Poligon)
                Garis(vh, kv.Value, WarnaGaris, 3f * skala, skala, geser, ukuran);
            if (GeometriPeta.Poligon.TryGetValue(DaerahPilihan ?? "", out var sorot))
                Garis(vh, sorot, Color.white, 7f * skala, skala, geser, ukuran);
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

        /// <summary>Garis tertutup tebal: satu persegi panjang tiap ruas ditambah titik bulat kecil agar sambungan tidak bercelah.</summary>
        private static void Garis(VertexHelper vh, Vector2[] poli, Color warna, float tebal, float skala, Vector2 geser, Vector2 ukuran)
        {
            float separuh = tebal * 0.5f;
            for (int i = 0; i < poli.Length; i++)
            {
                var a = KeLokal(poli[i], skala, geser, ukuran);
                var b = KeLokal(poli[(i + 1) % poli.Length], skala, geser, ukuran);
                var arah = b - a;
                if (arah.sqrMagnitude < 1e-6f) continue;
                arah.Normalize();
                var n = new Vector2(-arah.y, arah.x) * separuh;
                var m = arah * separuh;   // perpanjang sedikit di tiap ujung supaya sudut tertutup
                int k = vh.currentVertCount;
                vh.AddVert(a - m + n, warna, Vector2.zero);
                vh.AddVert(a - m - n, warna, Vector2.zero);
                vh.AddVert(b + m - n, warna, Vector2.zero);
                vh.AddVert(b + m + n, warna, Vector2.zero);
                vh.AddTriangle(k, k + 1, k + 2);
                vh.AddTriangle(k, k + 2, k + 3);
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
