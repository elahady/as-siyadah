using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AsSiyadah.Dialog
{
    /// <summary>
    /// Bingkai panel futuristik satu Graphic: isi gelap (gradasi tipis), sudut dipotong, garis tepi dengan pendar, braket sudut, aksen atas dan samping.
    /// Dipakai kartu, bilah judul, tombol, dan dialog; semua parameter berupa bidang publik lalu panggil <see cref="Segarkan"/>.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BingkaiSudut : MaskableGraphic
    {
        public Color Isi = new Color(0.04f, 0.07f, 0.13f, 0.92f);
        public Color IsiBawah = new Color(0.03f, 0.05f, 0.10f, 0.96f);
        public Color Tepi = new Color(0.18f, 0.84f, 0.91f, 1f);
        public float TebalTepi = 2f;
        /// <summary>Lebar pendar di luar dan di dalam garis tepi (0 = tanpa pendar).</summary>
        public float Pendar = 7f;
        public float AlfaPendar = 0.35f;
        public float Potong = 12f;
        /// <summary>Potong tambahan khusus sudut kiri-atas dan kanan-bawah (gaya papan referensi); 0 = sama dengan <see cref="Potong"/>.</summary>
        public float PotongSudutBesar;
        public Color Braket = new Color(0.18f, 0.84f, 0.91f, 0.9f);
        public float BraketPanjang;
        public float BraketTebal = 2f;
        /// <summary>Jarak braket ke garis tepi (ke dalam).</summary>
        public float BraketJarak = 6f;
        /// <summary>Garis aksen tebal di tengah sisi atas (0 = tidak ada); lebarnya pecahan dari lebar panel.</summary>
        public Color AksenAtas = new Color(1f, 0.62f, 0f, 1f);
        public float AksenAtasLebar;
        public float AksenAtasTebal = 4f;
        /// <summary>Batang aksen di tepi kiri dan kanan (warna, panjang pecahan tinggi; 0 = tidak ada).</summary>
        public Color AksenSamping = new Color(1f, 0.62f, 0f, 1f);
        public float AksenSampingPanjang;
        /// <summary>Batang tebal penuh di tepi kiri (bilah judul), tebal lokal; 0 = tidak ada.</summary>
        public float BatangKiri;
        public Color WarnaBatangKiri = new Color(0.18f, 0.84f, 0.91f, 1f);
        /// <summary>Garis-garis sirkuit tipis di kiri dan kanan bagian atas (gaya dialog hasil).</summary>
        public bool Sirkuit;
        public float TinggiSirkuit = 90f;

        protected override void Awake()
        {
            if (GetComponent<CanvasRenderer>() == null) gameObject.AddComponent<CanvasRenderer>();
            base.Awake();
            raycastTarget = false;
        }

        public void Segarkan() => SetVerticesDirty();

        /// <summary>Poligon luar bingkai dalam koordinat lokal (untuk uji dan dekorasi).</summary>
        public List<Vector2> Luar(Rect r)
        {
            float p = Potong;
            float b = PotongSudutBesar > 0f ? PotongSudutBesar : p;
            return PelukisUi.SudutPotong(r, p, b, p, b);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            if (r.width <= 1f || r.height <= 1f) return;
            float uk = Mathf.Min(r.width, r.height);
            float tepi = TebalTepi;
            var luar = Luar(r);

            if (Pendar > 0f && AlfaPendar > 0f && Tepi.a > 0f)
                PelukisUi.Pita(vh, luar, true, Pendar * 2f + tepi, PelukisUi.Alfa(Tepi, AlfaPendar * Tepi.a), PelukisUi.Alfa(Tepi, 0f));
            PelukisUi.IsiGradasi(vh, luar, r, Isi, IsiBawah);
            if (tepi > 0f && Tepi.a > 0f) PelukisUi.Pita(vh, luar, true, tepi, Tepi, Tepi);

            if (BraketPanjang > 0f)
            {
                var dalam = new Rect(r.xMin + BraketJarak, r.yMin + BraketJarak, r.width - 2f * BraketJarak, r.height - 2f * BraketJarak);
                PelukisUi.BraketSudut(vh, dalam, Mathf.Min(BraketPanjang, uk * 0.4f), BraketTebal, Braket);
            }
            if (AksenAtasLebar > 0f)
            {
                float lebar = r.width * AksenAtasLebar;
                float cx = r.center.x;
                PelukisUi.Garis(vh, new Vector2(cx - lebar * 0.5f, r.yMax - AksenAtasTebal * 0.5f), new Vector2(cx + lebar * 0.5f, r.yMax - AksenAtasTebal * 0.5f), AksenAtasTebal, AksenAtas);
            }
            if (AksenSampingPanjang > 0f)
            {
                float pj = r.height * AksenSampingPanjang;
                float t = 4f;
                PelukisUi.Garis(vh, new Vector2(r.xMin + t * 0.5f, r.center.y - pj * 0.5f), new Vector2(r.xMin + t * 0.5f, r.center.y + pj * 0.5f), t, AksenSamping);
                PelukisUi.Garis(vh, new Vector2(r.xMax - t * 0.5f, r.center.y - pj * 0.5f), new Vector2(r.xMax - t * 0.5f, r.center.y + pj * 0.5f), t, AksenSamping);
            }
            if (BatangKiri > 0f)
                PelukisUi.Kotak(vh, new Rect(r.xMin, r.yMin + Potong * 0.0f, BatangKiri, r.height), WarnaBatangKiri);
            if (Sirkuit) Hiasan(vh, r);
        }

        private void Hiasan(VertexHelper vh, Rect r)
        {
            var c = PelukisUi.Alfa(Tepi, 0.5f);
            float atas = r.yMax - TinggiSirkuit * 0.35f;
            for (int sisi = -1; sisi <= 1; sisi += 2)
            {
                float x0 = r.center.x + sisi * r.width * 0.26f;
                float x1 = r.center.x + sisi * r.width * 0.43f;
                for (int i = 0; i < 3; i++)
                {
                    float y = atas - i * 9f;
                    float geser = i * 9f * sisi;
                    var a = new Vector2(x0 + geser, y);
                    var b = new Vector2(x1 - geser * 0.4f, y);
                    var d = new Vector2(x1 + 12f * sisi - geser * 0.4f, y - 12f);
                    PelukisUi.Pita(vh, new[] { a, b, d }, false, 1.2f, c, c);
                    PelukisUi.Lingkaran(vh, d, 2.2f, c, 8);
                }
            }
        }
    }
}
