using UnityEngine;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Penghasil sprite bingkai futuristik dengan kode: sudut dipotong (chamfer), garis tepi, garis dalam, glow dalam, penanda sudut
    /// (bracket), dan garis serong (hatch). Hasilnya Sprite 9-irisan: tajam pada resolusi apa pun karena digambar 4 texel per satuan kanvas.
    /// Dipakai oleh <see cref="GayaFuturistik"/> (cache satu kali); jangan dipanggil langsung dari layar.
    /// </summary>
    internal static class PembuatSprite
    {
        /// <summary>Texel per satuan kanvas.</summary>
        public const int Skala = 4;
        private const int TexelTengah = 8;   // bagian tengah yang diregangkan

        /// <summary>Resep satu bingkai. Semua panjang dalam satuan kanvas.</summary>
        public struct Resep
        {
            public Color Isi;            // warna isi (bawah)
            public Color IsiAtas;        // warna isi di tepi atas (gradien vertikal); alfa 0 = pakai Isi
            public Color Tepi;           // garis tepi
            public float Garis;          // tebal garis tepi
            public Vector4 Potong;       // sudut dipotong: kiri-atas, kanan-atas, kanan-bawah, kiri-bawah
            public Color Sudut;          // warna penanda sudut (alfa 0 = tanpa)
            public float PanjangSudut;   // panjang penanda sudut
            public float TebalSudut;     // tebal penanda sudut
            public Color Dalam;          // garis tipis kedua di sebelah dalam (alfa 0 = tanpa)
            public float JarakDalam;
            public Color Glow;           // cahaya tipis di dalam sepanjang tepi (alfa 0 = tanpa)
            public float LebarGlow;
            public Color Hatch;          // garis serong di pojok (alfa 0 = tanpa)
            public float LebarHatch;     // lebar pita hatch di sebelah dalam tepi
            public float PanjangHatch;   // panjang hatch dari pojok
        }

        private static float Maks(Vector4 v) => Mathf.Max(Mathf.Max(v.x, v.y), Mathf.Max(v.z, v.w));

        /// <summary>Lebar irisan (satuan) untuk resep ini.</summary>
        public static float Batas(Resep r)
        {
            float b = Maks(r.Potong) + r.Garis + 2f;
            b = Mathf.Max(b, r.PanjangSudut + 1f);
            b = Mathf.Max(b, r.PanjangHatch + 1f);
            return Mathf.Ceil(Mathf.Max(b, 4f));
        }

        private static Color Atas(Color bawah, Color atas, float t) => atas.a <= 0f ? bawah : Color.Lerp(bawah, atas, t);

        /// <summary>Komposit straight-alpha: <paramref name="atas"/> di atas <paramref name="bawah"/>.</summary>
        private static Color Timpa(Color bawah, Color atas, float liputan)
        {
            float a = atas.a * liputan;
            if (a <= 0f) return bawah;
            float ab = bawah.a * (1f - a);
            float hasil = a + ab;
            if (hasil <= 0f) return new Color(0, 0, 0, 0);
            return new Color(
                (atas.r * a + bawah.r * ab) / hasil,
                (atas.g * a + bawah.g * ab) / hasil,
                (atas.b * a + bawah.b * ab) / hasil, hasil);
        }

        /// <summary>Jarak bertanda (negatif = di dalam) ke persegi panjang dengan sudut dipotong; x, y dari pusat.</summary>
        private static float Jarak(float x, float y, float hw, float hh, Vector4 potong)
        {
            float d = Mathf.Max(Mathf.Abs(x) - hw, Mathf.Abs(y) - hh);
            const float akar2 = 0.70710678f;
            for (int i = 0; i < 4; i++)
            {
                float p = potong[i];
                if (p <= 0f) continue;
                float sx = (i == 0 || i == 3) ? -1f : 1f;   // kiri / kanan
                float sy = (i == 0 || i == 1) ? 1f : -1f;   // atas / bawah (y ke atas)
                if (sx * x <= 0f || sy * y <= 0f) continue;
                float t = (sx * x + sy * y - (hw + hh - p)) * akar2;
                d = Mathf.Max(d, t);
            }
            return d;
        }

        public static Sprite Bingkai(Resep r, string nama)
        {
            float batas = Batas(r);
            int texBatas = Mathf.RoundToInt(batas * Skala);
            int ukuran = texBatas * 2 + TexelTengah;
            float sisi = ukuran / (float)Skala;
            float hw = sisi * 0.5f, hh = sisi * 0.5f;
            var piksel = new Color32[ukuran * ukuran];
            for (int py = 0; py < ukuran; py++)
            {
                for (int px = 0; px < ukuran; px++)
                {
                    float x = (px + 0.5f) / Skala - hw;
                    float y = (py + 0.5f) / Skala - hh;   // y ke atas
                    float d = Jarak(x, y, hw, hh, r.Potong);
                    float liputan = Mathf.Clamp01(0.5f - d * Skala);
                    if (liputan <= 0f) { piksel[py * ukuran + px] = new Color32(0, 0, 0, 0); continue; }
                    float tAtas = Mathf.Clamp01((y + hh) / sisi);   // 0 bawah .. 1 atas
                    var c = Atas(r.Isi, r.IsiAtas, tAtas);
                    float ex = hw - Mathf.Abs(x), ey = hh - Mathf.Abs(y);   // jarak ke tepi terdekat pada tiap sumbu

                    if (r.Glow.a > 0f && r.LebarGlow > 0f && d < 0f)
                    {
                        float g = Mathf.Clamp01(1f + d / r.LebarGlow);
                        c = Timpa(c, r.Glow, g * g);
                    }
                    if (r.Hatch.a > 0f && ex < r.PanjangHatch && ey < r.PanjangHatch && d < -r.Garis && d > -(r.Garis + r.LebarHatch))
                    {
                        float fase = ((x + y) / 3.2f) - Mathf.Floor((x + y) / 3.2f);
                        if (fase < 0.5f) c = Timpa(c, r.Hatch, 1f);
                    }
                    if (r.Dalam.a > 0f)
                    {
                        float a = r.JarakDalam, tb = 0.75f;
                        float cincin = Mathf.Clamp01(0.5f - (d + a) * Skala) * Mathf.Clamp01(0.5f + (d + a + tb) * Skala);
                        c = Timpa(c, r.Dalam, cincin);
                    }
                    if (r.Garis > 0f)
                    {
                        float cincin = Mathf.Clamp01(0.5f + (d + r.Garis) * Skala);
                        c = Timpa(c, r.Tepi, cincin);
                    }
                    if (r.Sudut.a > 0f && ex < r.PanjangSudut && ey < r.PanjangSudut)
                    {
                        float tebal = r.TebalSudut > 0f ? r.TebalSudut : r.Garis * 2f;
                        float cincin = Mathf.Clamp01(0.5f + (d + tebal) * Skala);
                        c = Timpa(c, r.Sudut, cincin);
                    }
                    c.a *= liputan;
                    piksel[py * ukuran + px] = c;
                }
            }
            var tekstur = new Texture2D(ukuran, ukuran, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
                name = "Futuristik_" + nama,
            };
            tekstur.SetPixelData(piksel, 0);
            tekstur.Apply(false, false);
            return Sprite.Create(tekstur, new Rect(0, 0, ukuran, ukuran), new Vector2(0.5f, 0.5f), 100f * Skala, 0,
                SpriteMeshType.FullRect, new Vector4(texBatas, texBatas, texBatas, texBatas));
        }

        /// <summary>Cahaya lembut di luar kotak: dipakai sebagai latar yang melebihi tepi elemen (9-irisan, tengah transparan penuh).</summary>
        public static Sprite Cahaya(Color warna, string nama)
        {
            const float lebar = 10f;    // satuan, cahaya meluruh keluar
            int tb = Mathf.RoundToInt(lebar * Skala);
            int ukuran = tb * 2 + TexelTengah;
            var piksel = new Color32[ukuran * ukuran];
            float hw = ukuran * 0.5f / Skala;
            for (int py = 0; py < ukuran; py++)
            {
                for (int px = 0; px < ukuran; px++)
                {
                    float x = Mathf.Abs((px + 0.5f) / Skala - hw), y = Mathf.Abs((py + 0.5f) / Skala - hw);
                    float inti = hw - lebar;   // tepi kotak elemen
                    float dx = Mathf.Max(x - inti, 0f), dy = Mathf.Max(y - inti, 0f);
                    float jarak = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - jarak / lebar);
                    a = a * a * a * warna.a;
                    piksel[py * ukuran + px] = new Color(warna.r, warna.g, warna.b, a);
                }
            }
            var tekstur = new Texture2D(ukuran, ukuran, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
                name = "Futuristik_" + nama,
            };
            tekstur.SetPixelData(piksel, 0);
            tekstur.Apply(false, false);
            return Sprite.Create(tekstur, new Rect(0, 0, ukuran, ukuran), new Vector2(0.5f, 0.5f), 100f * Skala, 0,
                SpriteMeshType.FullRect, new Vector4(tb, tb, tb, tb));
        }

        // ------------------------------------------------------------------ gambar garis (ikon prosedural, penanda)

        /// <summary>Kanvas alfa untuk ikon garis kecil: bentuk digambar dengan jarak bertanda, tepi antialias.</summary>
        public sealed class Lukis
        {
            public readonly int Ukuran;
            private readonly float[] _a;

            public Lukis(int ukuran)
            {
                Ukuran = ukuran;
                _a = new float[ukuran * ukuran];
            }

            private void Isi(System.Func<float, float, float> jarak)
            {
                for (int y = 0; y < Ukuran; y++)
                    for (int x = 0; x < Ukuran; x++)
                    {
                        float d = jarak(x + 0.5f, y + 0.5f);
                        float a = Mathf.Clamp01(0.5f - d);
                        int i = y * Ukuran + x;
                        if (a > _a[i]) _a[i] = a;
                    }
            }

            private static float SdRuas(float px, float py, Vector2 a, Vector2 b)
            {
                var pa = new Vector2(px, py) - a;
                var ba = b - a;
                float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
                return (pa - ba * h).magnitude;
            }

            /// <summary>Garis tebal <paramref name="tebal"/> piksel dari a ke b (asal kiri-bawah).</summary>
            public Lukis Garis(Vector2 a, Vector2 b, float tebal)
            {
                float r = tebal * 0.5f;
                Isi((x, y) => SdRuas(x, y, a, b) - r);
                return this;
            }

            public Lukis Poligon(float tebal, bool tutup, params Vector2[] t)
            {
                for (int i = 0; i < t.Length - 1; i++) Garis(t[i], t[i + 1], tebal);
                if (tutup) Garis(t[t.Length - 1], t[0], tebal);
                return this;
            }

            public Lukis Cincin(Vector2 pusat, float jari, float tebal)
            {
                Isi((x, y) => Mathf.Abs((new Vector2(x, y) - pusat).magnitude - jari) - tebal * 0.5f);
                return this;
            }

            public Lukis Cakram(Vector2 pusat, float jari)
            {
                Isi((x, y) => (new Vector2(x, y) - pusat).magnitude - jari);
                return this;
            }

            public Lukis Kotak(float x0, float y0, float x1, float y1, float tebal, bool isi)
            {
                float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f, hx = (x1 - x0) * 0.5f, hy = (y1 - y0) * 0.5f;
                Isi((x, y) =>
                {
                    float qx = Mathf.Abs(x - cx) - hx, qy = Mathf.Abs(y - cy) - hy;
                    float d = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0);
                    return isi ? d : Mathf.Abs(d) - tebal * 0.5f;
                });
                return this;
            }

            public Sprite Jadi(Color warna, string nama)
            {
                var piksel = new Color32[Ukuran * Ukuran];
                for (int i = 0; i < piksel.Length; i++)
                    piksel[i] = new Color(warna.r, warna.g, warna.b, warna.a * _a[i]);
                var tekstur = new Texture2D(Ukuran, Ukuran, TextureFormat.RGBA32, true)
                {
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave,
                    name = "Futuristik_" + nama,
                };
                tekstur.SetPixelData(piksel, 0);
                tekstur.Apply(true, false);
                return Sprite.Create(tekstur, new Rect(0, 0, Ukuran, Ukuran), new Vector2(0.5f, 0.5f), Ukuran);
            }
        }

        /// <summary>Garis serong berulang (untuk isi bilah progres), tile dapat diulang.</summary>
        public static Sprite Serong(Color warna, string nama)
        {
            const int u = 32;
            var piksel = new Color32[u * u];
            for (int y = 0; y < u; y++)
                for (int x = 0; x < u; x++)
                {
                    float f = (x + y) % 16 < 8 ? 1f : 0f;   // pita serong 8 texel
                    piksel[y * u + x] = new Color(warna.r, warna.g, warna.b, warna.a * f);
                }
            var tekstur = new Texture2D(u, u, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Repeat,
                hideFlags = HideFlags.HideAndDontSave,
                name = "Futuristik_" + nama,
            };
            tekstur.SetPixelData(piksel, 0);
            tekstur.Apply(false, false);
            return Sprite.Create(tekstur, new Rect(0, 0, u, u), new Vector2(0.5f, 0.5f), 100f * Skala, 0, SpriteMeshType.FullRect);
        }
    }
}
