using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AsSiyadah.Dialog
{
    /// <summary>
    /// Pembantu menggambar bentuk futuristik ke <see cref="VertexHelper"/> (dipakai peta kampanye dan dialog): kotak, poligon konveks,
    /// pita garis dengan tepi memudar (efek menyala), sudut dipotong, braket sudut, segitiga bahaya, bidik. Murni geometri; koordinat lokal Graphic.
    /// </summary>
    public static class PelukisUi
    {
        public static Color Alfa(Color c, float a) { c.a = a; return c; }

        public static void Kotak(VertexHelper vh, Rect r, Color warna)
        {
            int i = vh.currentVertCount;
            vh.AddVert(new Vector3(r.xMin, r.yMin), warna, Vector2.zero);
            vh.AddVert(new Vector3(r.xMin, r.yMax), warna, Vector2.zero);
            vh.AddVert(new Vector3(r.xMax, r.yMax), warna, Vector2.zero);
            vh.AddVert(new Vector3(r.xMax, r.yMin), warna, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }

        /// <summary>Isi poligon konveks (kipas segitiga dari titik pertama).</summary>
        public static void Isi(VertexHelper vh, IReadOnlyList<Vector2> poligon, Color warna)
        {
            if (poligon.Count < 3) return;
            int k = vh.currentVertCount;
            for (int i = 0; i < poligon.Count; i++) vh.AddVert(poligon[i], warna, Vector2.zero);
            for (int i = 1; i + 1 < poligon.Count; i++) vh.AddTriangle(k, k + i, k + i + 1);
        }

        /// <summary>Isi poligon konveks dengan warna berbeda di bagian atas dan bawah (gradasi vertikal halus).</summary>
        public static void IsiGradasi(VertexHelper vh, IReadOnlyList<Vector2> poligon, Rect batas, Color atas, Color bawah)
        {
            if (poligon.Count < 3) return;
            int k = vh.currentVertCount;
            for (int i = 0; i < poligon.Count; i++)
            {
                float t = batas.height > 0f ? Mathf.InverseLerp(batas.yMin, batas.yMax, poligon[i].y) : 0f;
                vh.AddVert(poligon[i], Color.Lerp(bawah, atas, t), Vector2.zero);
            }
            for (int i = 1; i + 1 < poligon.Count; i++) vh.AddTriangle(k, k + i, k + i + 1);
        }

        /// <summary>Segi empat bersudut dipotong (chamfer) 45 derajat; tiap sudut punya ukuran potong sendiri (0 = siku). Urutan: kiri-bawah, kiri-atas, kanan-atas, kanan-bawah.</summary>
        public static List<Vector2> SudutPotong(Rect r, float kiriBawah, float kiriAtas, float kananAtas, float kananBawah)
        {
            var p = new List<Vector2>(8);
            Tambah(p, new Vector2(r.xMin, r.yMin + kiriBawah));
            Tambah(p, new Vector2(r.xMin, r.yMax - kiriAtas));
            Tambah(p, new Vector2(r.xMin + kiriAtas, r.yMax));
            Tambah(p, new Vector2(r.xMax - kananAtas, r.yMax));
            Tambah(p, new Vector2(r.xMax, r.yMax - kananAtas));
            Tambah(p, new Vector2(r.xMax, r.yMin + kananBawah));
            Tambah(p, new Vector2(r.xMax - kananBawah, r.yMin));
            Tambah(p, new Vector2(r.xMin + kiriBawah, r.yMin));
            if (p.Count > 1 && (p[0] - p[p.Count - 1]).sqrMagnitude < 1e-4f) p.RemoveAt(p.Count - 1);   // sudut siku: titik awal = akhir
            return p;
        }

        public static List<Vector2> SudutPotong(Rect r, float potong) => SudutPotong(r, potong, potong, potong, potong);

        private static void Tambah(List<Vector2> p, Vector2 v)
        {
            if (p.Count == 0 || (p[p.Count - 1] - v).sqrMagnitude > 1e-4f) p.Add(v);
        }

        /// <summary>
        /// Garis tebal menyusuri titik-titik (tutup = lingkaran tertutup), dengan sambungan runcing (miter, dibatasi).
        /// Tiga baris titik: tepi kiri (<paramref name="tepi"/>), tengah (<paramref name="tengah"/>), tepi kanan. Tepi transparan = pendar halus.
        /// </summary>
        public static void Pita(VertexHelper vh, IReadOnlyList<Vector2> titik, bool tutup, float tebal, Color tengah, Color tepi)
        {
            var p = new List<Vector2>(titik.Count);
            for (int i = 0; i < titik.Count; i++) Tambah(p, titik[i]);
            if (tutup && p.Count > 1 && (p[0] - p[p.Count - 1]).sqrMagnitude < 1e-4f) p.RemoveAt(p.Count - 1);
            int n = p.Count;
            if (n < 2 || tebal <= 0f) return;
            float h = tebal * 0.5f;
            int awal = vh.currentVertCount;
            for (int i = 0; i < n; i++)
            {
                bool punyaSebelum = tutup || i > 0;
                bool punyaSesudah = tutup || i < n - 1;
                var sebelum = punyaSebelum ? (p[i] - p[(i - 1 + n) % n]).normalized : Vector2.zero;
                var sesudah = punyaSesudah ? (p[(i + 1) % n] - p[i]).normalized : Vector2.zero;
                if (!punyaSebelum) sebelum = sesudah;
                if (!punyaSesudah) sesudah = sebelum;
                var ns = new Vector2(-sebelum.y, sebelum.x);
                var nt = new Vector2(-sesudah.y, sesudah.x);
                var m = ns + nt;
                if (m.sqrMagnitude < 1e-6f) m = ns;
                m.Normalize();
                float guna = Vector2.Dot(m, ns);
                float skala = h / Mathf.Max(guna, 0.5f);   // batas miter: sudut tajam tidak meruncing jauh
                vh.AddVert(p[i] + m * skala, tepi, Vector2.zero);
                vh.AddVert(p[i], tengah, Vector2.zero);
                vh.AddVert(p[i] - m * skala, tepi, Vector2.zero);
            }
            int ruas = tutup ? n : n - 1;
            for (int i = 0; i < ruas; i++)
            {
                int a = awal + 3 * i, b = awal + 3 * ((i + 1) % n);
                vh.AddTriangle(a, a + 1, b + 1);
                vh.AddTriangle(a, b + 1, b);
                vh.AddTriangle(a + 1, a + 2, b + 2);
                vh.AddTriangle(a + 1, b + 2, b + 1);
            }
        }

        /// <summary>Garis tebal padat (tepi tidak memudar).</summary>
        public static void Garis(VertexHelper vh, Vector2 a, Vector2 b, float tebal, Color warna)
        {
            var arah = b - a;
            if (arah.sqrMagnitude < 1e-6f) return;
            arah.Normalize();
            var n = new Vector2(-arah.y, arah.x) * (tebal * 0.5f);
            int k = vh.currentVertCount;
            vh.AddVert(a + n, warna, Vector2.zero);
            vh.AddVert(a - n, warna, Vector2.zero);
            vh.AddVert(b - n, warna, Vector2.zero);
            vh.AddVert(b + n, warna, Vector2.zero);
            vh.AddTriangle(k, k + 1, k + 2);
            vh.AddTriangle(k, k + 2, k + 3);
        }

        public static void Lingkaran(VertexHelper vh, Vector2 pusat, float jari, Color warna, int sisi = 20)
        {
            int k = vh.currentVertCount;
            vh.AddVert(pusat, warna, Vector2.zero);
            for (int i = 0; i < sisi; i++)
            {
                float s = i * Mathf.PI * 2f / sisi;
                vh.AddVert(pusat + new Vector2(Mathf.Cos(s), Mathf.Sin(s)) * jari, warna, Vector2.zero);
            }
            for (int i = 0; i < sisi; i++) vh.AddTriangle(k, k + 1 + i, k + 1 + (i + 1) % sisi);
        }

        public static void Cincin(VertexHelper vh, Vector2 pusat, float jari, float tebal, Color warna, int sisi = 28)
        {
            var p = new Vector2[sisi];
            for (int i = 0; i < sisi; i++)
            {
                float s = i * Mathf.PI * 2f / sisi;
                p[i] = pusat + new Vector2(Mathf.Cos(s), Mathf.Sin(s)) * jari;
            }
            Pita(vh, p, true, tebal, warna, warna);
        }

        /// <summary>Braket sudut berbentuk L di empat pojok kotak (panjang kaki dan tebal garis dalam satuan lokal).</summary>
        public static void BraketSudut(VertexHelper vh, Rect r, float panjang, float tebal, Color warna)
        {
            float t = tebal * 0.5f;
            // kiri-bawah, kiri-atas, kanan-atas, kanan-bawah
            Garis(vh, new Vector2(r.xMin + t, r.yMin), new Vector2(r.xMin + t, r.yMin + panjang), tebal, warna);
            Garis(vh, new Vector2(r.xMin, r.yMin + t), new Vector2(r.xMin + panjang, r.yMin + t), tebal, warna);
            Garis(vh, new Vector2(r.xMin + t, r.yMax), new Vector2(r.xMin + t, r.yMax - panjang), tebal, warna);
            Garis(vh, new Vector2(r.xMin, r.yMax - t), new Vector2(r.xMin + panjang, r.yMax - t), tebal, warna);
            Garis(vh, new Vector2(r.xMax - t, r.yMax), new Vector2(r.xMax - t, r.yMax - panjang), tebal, warna);
            Garis(vh, new Vector2(r.xMax, r.yMax - t), new Vector2(r.xMax - panjang, r.yMax - t), tebal, warna);
            Garis(vh, new Vector2(r.xMax - t, r.yMin), new Vector2(r.xMax - t, r.yMin + panjang), tebal, warna);
            Garis(vh, new Vector2(r.xMax, r.yMin + t), new Vector2(r.xMax - panjang, r.yMin + t), tebal, warna);
        }

        /// <summary>Segitiga peringatan berisi tanda seru (ukuran = tinggi segitiga, sumbu y ke atas).</summary>
        public static void SegitigaBahaya(VertexHelper vh, Vector2 pusat, float ukuran, Color warna, Color tanda)
        {
            float t = ukuran;
            var atas = pusat + new Vector2(0f, t * 0.55f);
            var kiri = pusat + new Vector2(-t * 0.62f, -t * 0.45f);
            var kanan = pusat + new Vector2(t * 0.62f, -t * 0.45f);
            int k = vh.currentVertCount;
            vh.AddVert(atas, warna, Vector2.zero);
            vh.AddVert(kiri, warna, Vector2.zero);
            vh.AddVert(kanan, warna, Vector2.zero);
            vh.AddTriangle(k, k + 1, k + 2);
            Garis(vh, pusat + new Vector2(0f, t * 0.28f), pusat + new Vector2(0f, -t * 0.06f), Mathf.Max(1.4f, t * 0.14f), tanda);
            Lingkaran(vh, pusat + new Vector2(0f, -t * 0.25f), Mathf.Max(0.9f, t * 0.075f), tanda, 8);
        }

        /// <summary>Bidik (lingkaran dengan empat tanda silang) untuk daerah terpilih.</summary>
        public static void Bidik(VertexHelper vh, Vector2 pusat, float jari, float tebal, Color warna)
        {
            Cincin(vh, pusat, jari, tebal, warna);
            Cincin(vh, pusat, jari * 0.28f, tebal, warna, 14);
            float dalam = jari * 0.62f, luar = jari * 1.38f;
            Garis(vh, pusat + new Vector2(0f, dalam), pusat + new Vector2(0f, luar), tebal, warna);
            Garis(vh, pusat - new Vector2(0f, dalam), pusat - new Vector2(0f, luar), tebal, warna);
            Garis(vh, pusat + new Vector2(dalam, 0f), pusat + new Vector2(luar, 0f), tebal, warna);
            Garis(vh, pusat - new Vector2(dalam, 0f), pusat - new Vector2(luar, 0f), tebal, warna);
        }
    }
}
