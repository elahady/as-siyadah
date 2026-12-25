using AsSiyadah.Inti;
using UnityEngine;
using UnityEngine.UI;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Satu mesh untuk seluruh minimap Jatim: latar laut, 38 daerah terisi (segitiga dari <c>GeometriPeta</c>, warna dari
    /// <see cref="MinimapJatim.WarnaDaerah"/>), garis batas yang disederhanakan, titik bangunan dan unit pemain, bingkai pandang
    /// kamera, dan garis tepi netral. Dibangun ulang hanya saat <see cref="MinimapJatim"/> memanggil <c>SetVerticesDirty</c> (maks 4 kali
    /// per detik). Menerima klik (memblokir seleksi unit di belakangnya).
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class GrafikMinimapJatim : MaskableGraphic
    {
        public MinimapJatim Kendali;

        private static readonly Color32 Laut = new Color32(14, 26, 44, 235);
        private static readonly Color32 Batas = new Color32(10, 12, 20, 150);
        private static readonly Color32 TepiNetral = new Color32(190, 198, 210, 150);
        private static readonly Color32 BangunanPemain = new Color32(150, 205, 255, 255);
        private static readonly Color32 UnitPemain = new Color32(235, 245, 255, 255);
        private static readonly Color32 Hitam = new Color32(0, 0, 0, 200);
        private static readonly Color32 BingkaiPutih = new Color32(255, 255, 255, 235);
        private static readonly Color32 BingkaiBayang = new Color32(0, 0, 0, 120);

        protected override void Awake()
        {
            // Unity 6000.7: RequireComponent saja tidak menambahkan CanvasRenderer ke Graphic buatan sendiri (lihat GambarPeta.Awake).
            if (GetComponent<CanvasRenderer>() == null) gameObject.AddComponent<CanvasRenderer>();
            base.Awake();
        }

        private static void Titik(VertexHelper vh, float x, float y, Color32 warna) => vh.AddVert(new Vector3(x, y, 0f), warna, Vector2.zero);

        private static void Persegi(VertexHelper vh, float x0, float y0, float x1, float y1, Color32 warna)
        {
            int a = vh.currentVertCount;
            Titik(vh, x0, y0, warna);
            Titik(vh, x1, y0, warna);
            Titik(vh, x1, y1, warna);
            Titik(vh, x0, y1, warna);
            vh.AddTriangle(a, a + 1, a + 2);
            vh.AddTriangle(a, a + 2, a + 3);
        }

        private static void Garis(VertexHelper vh, Vector2 dari, Vector2 ke, float tebal, Color32 warna)
        {
            var arah = ke - dari;
            float panjang = arah.magnitude;
            if (panjang < 1e-4f) return;
            arah /= panjang;
            var s = new Vector2(-arah.y, arah.x) * (tebal * 0.5f);
            int a = vh.currentVertCount;
            Titik(vh, dari.x + s.x, dari.y + s.y, warna);
            Titik(vh, ke.x + s.x, ke.y + s.y, warna);
            Titik(vh, ke.x - s.x, ke.y - s.y, warna);
            Titik(vh, dari.x - s.x, dari.y - s.y, warna);
            vh.AddTriangle(a, a + 1, a + 2);
            vh.AddTriangle(a, a + 2, a + 3);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var k = Kendali;
            if (k == null || k.Dunia == null || k.WarnaDaerah == null) return;
            GeometriMinimapJatim.Siapkan();
            var area = rectTransform.rect;
            var r = MinimapJatim.RuangPeta(area);
            float kiri = r.xMin, atas = r.yMax, lebar = r.width, tinggi = r.height;
            float skala = lebar / MinimapJatim.Lebar;   // piksel kanvas per satuan rancang

            // Latar (seluruh area, termasuk kotak surat).
            Persegi(vh, area.xMin, area.yMin, area.xMax, area.yMax, Laut);

            // Daerah: titik sekali, segitiga menunjuk indeks global.
            var titik = GeometriMinimapJatim.Titik;
            var awalT = GeometriMinimapJatim.AwalTitik;
            int dasar = vh.currentVertCount;
            int jumlahDaerah = GeometriMinimapJatim.Kunci.Length;
            for (int d = 0; d < jumlahDaerah; d++)
            {
                var w = k.WarnaDaerah[d];
                for (int j = awalT[d]; j < awalT[d + 1]; j++)
                    Titik(vh, kiri + titik[j].x * lebar, atas - titik[j].y * tinggi, w);
            }
            var seg = GeometriMinimapJatim.Segitiga;
            for (int t = 0; t + 2 < seg.Length; t += 3)
                vh.AddTriangle(dasar + seg[t], dasar + seg[t + 1], dasar + seg[t + 2]);

            // Garis batas.
            var ruas = GeometriMinimapJatim.Ruas;
            float tebalBatas = Mathf.Max(0.6f, 0.7f * skala);
            for (int i = 0; i + 1 < ruas.Length; i += 2)
                Garis(vh, new Vector2(kiri + ruas[i].x * lebar, atas - ruas[i].y * tinggi),
                    new Vector2(kiri + ruas[i + 1].x * lebar, atas - ruas[i + 1].y * tinggi), tebalBatas, Batas);

            var d0 = k.Dunia;
            // Bangunan pemain.
            float sisiB = Mathf.Max(3f, 3f * skala);
            for (int i = 0; i < d0.DaftarBangunan.Count; i++)
            {
                var b = d0.DaftarBangunan[i];
                if (b == null || !b.Hidup || b.Tim == null || b.Tim.Id != Tim.Pemain) continue;
                var p = Posisi(b.transform.position, kiri, atas, lebar, tinggi);
                float s = sisiB * 0.5f;
                Persegi(vh, p.x - s - 0.7f, p.y - s - 0.7f, p.x + s + 0.7f, p.y + s + 0.7f, Hitam);
                Persegi(vh, p.x - s, p.y - s, p.x + s, p.y + s, BangunanPemain);
            }
            // Unit pemain.
            float sisiU = Mathf.Max(2f, 2f * skala) * 0.5f;
            for (int i = 0; i < d0.DaftarUnit.Count; i++)
            {
                var u = d0.DaftarUnit[i];
                if (u == null || !u.Hidup || u.Tim == null || u.Tim.Id != Tim.Pemain) continue;
                var p = Posisi(u.transform.position, kiri, atas, lebar, tinggi);
                Persegi(vh, p.x - sisiU, p.y - sisiU, p.x + sisiU, p.y + sisiU, UnitPemain);
            }

            // Bingkai pandang kamera.
            if (k.BingkaiAda)
            {
                for (int i = 0; i < 4; i++)
                {
                    var a = new Vector2(kiri + k.Bingkai[i].x * lebar, atas - k.Bingkai[i].y * tinggi);
                    var b = new Vector2(kiri + k.Bingkai[(i + 1) % 4].x * lebar, atas - k.Bingkai[(i + 1) % 4].y * tinggi);
                    Garis(vh, a, b, 3f, BingkaiBayang);
                }
                for (int i = 0; i < 4; i++)
                {
                    var a = new Vector2(kiri + k.Bingkai[i].x * lebar, atas - k.Bingkai[i].y * tinggi);
                    var b = new Vector2(kiri + k.Bingkai[(i + 1) % 4].x * lebar, atas - k.Bingkai[(i + 1) % 4].y * tinggi);
                    Garis(vh, a, b, 1.3f, BingkaiPutih);
                }
            }

            // Tepi netral.
            float e = 1f;
            Persegi(vh, area.xMin, area.yMax - e, area.xMax, area.yMax, TepiNetral);
            Persegi(vh, area.xMin, area.yMin, area.xMax, area.yMin + e, TepiNetral);
            Persegi(vh, area.xMin, area.yMin + e, area.xMin + e, area.yMax - e, TepiNetral);
            Persegi(vh, area.xMax - e, area.yMin + e, area.xMax, area.yMax - e, TepiNetral);
        }

        private static Vector2 Posisi(Vector3 dunia, float kiri, float atas, float lebar, float tinggi)
        {
            var n = MinimapJatim.DuniaKeNormal(dunia);
            return new Vector2(kiri + Mathf.Clamp01(n.x) * lebar, atas - Mathf.Clamp01(n.y) * tinggi);
        }
    }
}
