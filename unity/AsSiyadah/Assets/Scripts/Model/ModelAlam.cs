using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AsSiyadah.Model
{
    /// <summary>
    /// Bising 2D halus untuk warna tanah. Pengganti FastNoiseLite Godot (benih 5, frekuensi 0,045):
    /// bentuk bercak sama jenisnya tetapi nilai di tiap titik TIDAK identik dengan Godot.
    /// Keluaran kira-kira -1..1.
    /// </summary>
    public sealed class BisingTanah
    {
        readonly byte[] _perm = new byte[512];
        readonly float _frekuensi;

        static readonly Vector2[] Grad =
        {
            new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(-1, -1),
            new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1),
        };

        public BisingTanah(int benih = 5, float frekuensi = 0.045f)
        {
            _frekuensi = frekuensi;
            var p = new byte[256];
            for (int i = 0; i < 256; i++)
                p[i] = (byte)i;
            var acak = new AcakGodot(benih);
            for (int i = 255; i > 0; i--)
            {
                int j = (int)(acak.Berikut() % (uint)(i + 1));
                byte t = p[i];
                p[i] = p[j];
                p[j] = t;
            }
            for (int i = 0; i < 512; i++)
                _perm[i] = p[i & 255];
        }

        public float Ambil(float x, float y)
        {
            x *= _frekuensi;
            y *= _frekuensi;
            const float F2 = 0.3660254f;
            const float G2 = 0.21132487f;
            float s = (x + y) * F2;
            int i = Mathf.FloorToInt(x + s);
            int j = Mathf.FloorToInt(y + s);
            float t = (i + j) * G2;
            float x0 = x - (i - t);
            float y0 = y - (j - t);
            int i1 = x0 > y0 ? 1 : 0;
            int j1 = x0 > y0 ? 0 : 1;
            float x1 = x0 - i1 + G2;
            float y1 = y0 - j1 + G2;
            float x2 = x0 - 1f + 2f * G2;
            float y2 = y0 - 1f + 2f * G2;
            int ii = i & 255;
            int jj = j & 255;
            float n0 = Sudut(ii, jj, x0, y0);
            float n1 = Sudut(ii + i1, jj + j1, x1, y1);
            float n2 = Sudut(ii + 1, jj + 1, x2, y2);
            return Mathf.Clamp(70f * (n0 + n1 + n2), -1f, 1f);
        }

        float Sudut(int i, int j, float x, float y)
        {
            float t = 0.5f - x * x - y * y;
            if (t < 0f)
                return 0f;
            t *= t;
            var g = Grad[_perm[(i & 255) + _perm[j & 255]] & 7];
            return t * t * (g.x * x + g.y * y);
        }
    }

    /// <summary>
    /// Model alam buatan sendiri: tanah, pohon, batu, tebing, sumber bahan, pegunungan latar
    /// (padanan skrip/modul/model_alam.gd). Koordinat sama dengan Godot (tidak dicerminkan).
    /// Bentuk acak (batu, tebing, gunung) memakai AcakGodot sehingga identik dengan Godot untuk benih yang sama.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ModelAlam
    {
        public static readonly Color WarnaRumput = new Color(0.33f, 0.57f, 0.18f);
        public static readonly Color WarnaTanahDasar = new Color(0.5f, 0.4f, 0.26f);
        static readonly Color Batang = new Color(0.38f, 0.26f, 0.16f);
        static readonly Color Emas = new Color(1.0f, 0.8f, 0.22f);
        const float Tau = Mathf.PI * 2f;

        static readonly Dictionary<string, Mesh> _cache = new Dictionary<string, Mesh>();

        /// <summary>Bahan sumber yang punya model (sama dengan Data.BAHAN di Godot).</summary>
        public static readonly string[] Bahan = { "pangan", "kayu", "emas", "batu", "minyak", "uranium" };

        public static void LepasCache()
        {
            foreach (var m in _cache.Values)
                Rakit.DestroyAman(m);
            _cache.Clear();
        }

        static Mesh Ambil(string kunci, Func<Mesh> buat)
        {
            if (!_cache.TryGetValue(kunci, out var m) || m == null)
            {
                m = buat();
                _cache[kunci] = m;
            }
            return m;
        }

        /// <summary>GameObject berisi mesh alam (MeshFilter + MeshRenderer), nama bebas.</summary>
        public static GameObject Buat(string nama, Mesh mesh)
        {
            var go = new GameObject(nama);
            Rakit.Pasang(go, mesh);
            return go;
        }

        // ------------------------------------------------------------ pohon

        /// <summary>variasi 0: mahoni berdaun bulat, 1: cemara runcing, 2: kelapa.</summary>
        public static Mesh Pohon(int variasi, bool terang = false)
        {
            return Ambil("pohon/" + variasi + "/" + terang, () =>
            {
                var r = new Rakit(40 + variasi);
                var g = new Color(0.16f, 0.4f, 0.19f);
                if (terang)
                    g = new Color(0.3f, 0.55f, 0.2f);
                switch (variasi)
                {
                    case 0:
                        r.Silinder(Vector3.zero, 0.3f, 0.2f, 1.8f, 6, Batang);
                        r.Bola(new Vector3(0f, 2.5f, 0f), 1.15f, g, 7, 4, new Vector3(1f, 0.85f, 1f));
                        r.Bola(new Vector3(0.5f, 3.1f, 0.2f), 0.8f, g.Terangkan(0.1f), 6, 3);
                        r.Bola(new Vector3(-0.5f, 2.9f, -0.3f), 0.7f, g.Gelapkan(0.1f), 6, 3);
                        break;
                    case 1:
                        r.Silinder(Vector3.zero, 0.28f, 0.2f, 1.0f, 6, Batang);
                        r.Silinder(new Vector3(0f, 0.8f, 0f), 1.2f, 0f, 1.8f, 7, g.Gelapkan(0.05f));
                        r.Silinder(new Vector3(0f, 1.8f, 0f), 0.95f, 0f, 1.7f, 7, g);
                        r.Silinder(new Vector3(0f, 2.7f, 0f), 0.65f, 0f, 1.6f, 7, g.Terangkan(0.08f));
                        break;
                    default:
                        r.Silinder(Vector3.zero, 0.28f, 0.17f, 3.6f, 6, new Color(0.5f, 0.38f, 0.25f), new Vector3(0.06f, 0f, 0.04f));
                        for (int i = 0; i < 6; i++)
                        {
                            float a = Tau * i / 6f;
                            var ujung = new Vector3(Mathf.Sin(a) * 1.5f, 3.3f, Mathf.Cos(a) * 1.5f);
                            r.Batang(new Vector3(0.1f, 3.6f, 0f), ujung, 0.12f, g.Terangkan(0.05f));
                            r.Bola(ujung * 0.7f + new Vector3(0.07f, 0.3f, 0f), 0.38f, g, 5, 3, new Vector3(1.4f, 0.3f, 1.4f), new Vector3(0f, a, 0f));
                        }
                        r.Bola(new Vector3(0.1f, 3.5f, 0f), 0.18f, new Color(0.5f, 0.35f, 0.15f), 5, 3);
                        break;
                }
                return r.KeMesh("pohon" + variasi);
            });
        }

        /// <summary>Semak: tiga gundukan daun dengan buah.</summary>
        public static Mesh Semak()
        {
            return Ambil("semak", () =>
            {
                var r = new Rakit(51);
                var g = new Color(0.2f, 0.5f, 0.2f);
                r.Bola(new Vector3(0f, 0.45f, 0f), 0.7f, g, 7, 4, new Vector3(1.0f, 0.7f, 1.0f));
                r.Bola(new Vector3(0.5f, 0.4f, 0.3f), 0.5f, g.Terangkan(0.1f), 6, 3);
                r.Bola(new Vector3(-0.45f, 0.4f, -0.25f), 0.5f, g.Gelapkan(0.1f), 6, 3);
                for (int i = 0; i < 9; i++)
                {
                    float a = Tau * i / 9f + i * 0.7f;
                    float d = 0.55f + (i % 3) * 0.12f;
                    r.Bola(new Vector3(Mathf.Sin(a) * d, 0.5f + (i % 2) * 0.25f, Mathf.Cos(a) * d), 0.1f, new Color(0.85f, 0.15f, 0.3f), 4, 3);
                }
                return r.KeMesh("semak");
            });
        }

        static void BatuBulat(Rakit r, Vector3 pos, float jari, Color w, long benih)
        {
            var a = new AcakGodot(benih);
            var skala = new Vector3(a.RandfRange(0.9f, 1.3f), a.RandfRange(0.6f, 1.0f), a.RandfRange(0.9f, 1.3f));
            var rot = new Vector3(0f, a.Randf() * Tau, 0f);
            r.Bola(pos, jari, w, 6, 3, skala, rot);
        }

        static Mesh Tambang(Color w, Color kristal, bool kilap, bool cahaya)
        {
            var r = new Rakit(AcakGodot.Hash(w.KeHtml()));
            BatuBulat(r, new Vector3(0f, 0.35f, 0f), 0.8f, w, 1);
            BatuBulat(r, new Vector3(0.55f, 0.3f, 0.45f), 0.55f, w.Terangkan(0.08f), 2);
            BatuBulat(r, new Vector3(-0.5f, 0.3f, -0.4f), 0.55f, w.Gelapkan(0.08f), 3);
            if (cahaya)
                r.Mode = Rakit.Cahaya;
            else if (kilap)
                r.Mode = Rakit.Kilap;
            for (int i = 0; i < 6; i++)
            {
                float a = Tau * i / 6f + 0.4f;
                float d = 0.35f + (i % 2) * 0.3f;
                float tinggi = 0.5f + (i % 3) * 0.22f;
                r.Silinder(new Vector3(Mathf.Sin(a) * d, 0.5f, Mathf.Cos(a) * d), 0.12f, 0f, tinggi, 5, kristal, new Vector3(Mathf.Sin(a) * 0.4f, 0f, Mathf.Cos(a) * 0.4f));
            }
            return r.KeMesh("tambang");
        }

        /// <summary>Model sumber bahan; bahan tak dikenal memakai semak (tidak melempar error).</summary>
        public static Mesh Sumber(string bahan)
        {
            switch (bahan)
            {
                case "pangan":
                    return Semak();
                case "kayu":
                    return Pohon(0, true);
                case "emas":
                    return Ambil("emas", () => Tambang(new Color(0.5f, 0.45f, 0.38f), Emas, true, false));
                case "batu":
                    return Ambil("batu", () =>
                    {
                        var r = new Rakit(61);
                        var abu = new Color(0.55f, 0.53f, 0.5f);
                        BatuBulat(r, new Vector3(0f, 0.45f, 0f), 0.9f, abu, 11);
                        BatuBulat(r, new Vector3(0.7f, 0.35f, 0.4f), 0.6f, abu.Terangkan(0.1f), 12);
                        BatuBulat(r, new Vector3(-0.6f, 0.3f, 0.5f), 0.5f, abu.Gelapkan(0.1f), 13);
                        BatuBulat(r, new Vector3(-0.2f, 0.3f, -0.7f), 0.55f, abu.Terangkan(0.05f), 14);
                        return r.KeMesh("batu");
                    });
                case "minyak":
                    return Ambil("minyak", () =>
                    {
                        var r = new Rakit(62);
                        var hitam = new Color(0.06f, 0.06f, 0.07f);
                        r.Mode = Rakit.Kilap;
                        r.Silinder(new Vector3(0f, 0f, 0f), 1.3f, 1.25f, 0.08f, 10, hitam);
                        r.Mode = Rakit.Biasa;
                        var baja = new Color(0.55f, 0.58f, 0.62f);
                        foreach (float sx in new[] { -1f, 1f })
                            foreach (float sz in new[] { -1f, 1f })
                                r.Batang(new Vector3(sx * 0.55f, 0.08f, sz * 0.55f), new Vector3(sx * 0.14f, 2.6f, sz * 0.14f), 0.09f, baja);
                        foreach (float y in new[] { 0.9f, 1.6f })
                        {
                            float s = 0.55f - (y - 0.08f) * 0.16f;
                            r.Batang(new Vector3(-s, y, -s), new Vector3(s, y, -s), 0.06f, baja);
                            r.Batang(new Vector3(-s, y, s), new Vector3(s, y, s), 0.06f, baja);
                            r.Batang(new Vector3(-s, y, -s), new Vector3(-s, y, s), 0.06f, baja);
                            r.Batang(new Vector3(s, y, -s), new Vector3(s, y, s), 0.06f, baja);
                        }
                        r.Kotak(new Vector3(0f, 2.6f, 0f), new Vector3(0.4f, 0.25f, 0.4f), new Color(0.8f, 0.3f, 0.15f));
                        r.Silinder(new Vector3(1.0f, 0.08f, 0.7f), 0.3f, 0.3f, 0.6f, 7, new Color(0.7f, 0.2f, 0.12f));
                        r.Silinder(new Vector3(0.6f, 0.08f, 1.0f), 0.3f, 0.3f, 0.6f, 7, new Color(0.2f, 0.3f, 0.5f));
                        return r.KeMesh("minyak");
                    });
                case "uranium":
                    return Ambil("uranium", () => Tambang(new Color(0.22f, 0.24f, 0.22f), new Color(0.45f, 1.0f, 0.2f), false, true));
            }
            return Semak();
        }

        // ------------------------------------------------------------ tebing dan tanah

        static int Bulatkan(float x)
        {
            return (int)Math.Floor(x + 0.5f);
        }

        /// <summary>
        /// Dinding batu dari bongkahan yang menutupi persegi (rect: x, y = x dan z dunia) yang sama
        /// dengan rintangan. Mesh berpusat di pusat persegi (pasang di posisi pusat persegi).
        /// Tidak dimasukkan ke cache (seperti Godot).
        /// </summary>
        public static Mesh Tebing(Rect rect, int benih)
        {
            var r = new Rakit(benih);
            var a = new AcakGodot(benih);
            const float sel = 2.2f;
            float lebar = rect.width;
            float dalam = rect.height;
            int nx = Math.Max(1, Bulatkan(lebar / sel));
            int nz = Math.Max(1, Bulatkan(dalam / sel));
            for (int i = 0; i < nx; i++)
            {
                for (int j = 0; j < nz; j++)
                {
                    float px = (i + 0.5f) / nx * lebar - lebar * 0.5f;
                    float pz = (j + 0.5f) / nz * dalam - dalam * 0.5f;
                    float lebarX = lebar / nx;
                    float lebarZ = dalam / nz;
                    float jari = Mathf.Max(lebarX, lebarZ) * 0.62f;
                    var abu = new Color(0.46f, 0.42f, 0.37f).Campur(new Color(0.38f, 0.45f, 0.32f), a.Randf() * 0.35f);
                    float tinggi = a.RandfRange(0.8f, 1.1f);
                    var skala = new Vector3(lebarX / (jari * 1.7f), tinggi * 1.2f / jari, lebarZ / (jari * 1.7f));
                    var rot = new Vector3(0f, a.Randf() * Tau, 0f);
                    r.Bola(new Vector3(px, 0.4f, pz), jari, abu, 6, 3, skala, rot);
                    if (a.Randf() < 0.7f)
                    {
                        float ox = a.RandfRange(-0.3f, 0.3f);
                        float oz = a.RandfRange(-0.3f, 0.3f);
                        var rot2 = new Vector3(0f, a.Randf() * Tau, 0f);
                        r.Bola(new Vector3(px + ox, 1.4f, pz + oz), jari * 0.45f, abu.Terangkan(0.08f), 6, 3, new Vector3(1f, 0.8f, 1f), rot2);
                    }
                }
            }
            return r.KeMesh("tebing");
        }

        /// <summary>Warna tanah di titik (x, z): rumput bercak, jalur tanah di tengah, halaman markas.</summary>
        public static Color WarnaTanah(float x, float z, BisingTanah bising)
        {
            float n = bising.Ambil(x, z);
            var c = WarnaRumput.Campur(new Color(0.42f, 0.64f, 0.2f), Mathf.Clamp01(n * 1.5f + 0.2f));
            c = c.Campur(new Color(0.24f, 0.48f, 0.16f), Mathf.Clamp(-n * 1.6f, 0f, 0.7f));
            float tanah = 0f;
            foreach (float tengah in new[] { 36.0f, -38.0f }) // halaman markas
                tanah = Mathf.Max(tanah, 1f - Mathf.Clamp01((Vector2.Distance(new Vector2(x, z), new Vector2(0f, tengah)) - 5f) / 6f));
            float jalur = 1f - Mathf.Clamp01((Mathf.Abs(x + n * 3f) - 1.2f) / 2f);
            tanah = Mathf.Max(tanah, jalur * 0.85f * (1f - Mathf.Clamp01((Mathf.Abs(z + 2f) - 40f) / 6f)));
            c = c.Campur(WarnaTanahDasar.Campur(new Color(0.62f, 0.52f, 0.36f), Mathf.Clamp01(n + 0.5f) * 0.5f), tanah * 0.7f);
            float luar = Mathf.Clamp01((Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) - 48f) / 6f);
            return c.Campur(new Color(0.3f, 0.42f, 0.24f), luar * 0.7f);
        }

        /// <summary>Tanah 110 m x 110 m (44 x 44 sel) berwarna per titik, satu permukaan, normal ke atas.</summary>
        public static Mesh Tanah()
        {
            return Ambil("tanah", () =>
            {
                var bising = new BisingTanah(5, 0.045f);
                var titik = new List<Vector3>();
                var warna = new List<Color>();
                var normal = new List<Vector3>();
                var idx = new List<int>();
                const float sel = 2.5f;
                const int n = 44; // 110 m
                float awal = -n * sel * 0.5f;
                for (int i = 0; i < n; i++)
                {
                    for (int j = 0; j < n; j++)
                    {
                        float x0 = awal + i * sel;
                        float z0 = awal + j * sel;
                        var p = new[] { new Vector2(x0, z0), new Vector2(x0 + sel, z0), new Vector2(x0 + sel, z0 + sel), new Vector2(x0, z0 + sel) };
                        // Godot: 0,1,2,0,2,3 searah jarum jam dari atas dengan sisi depan searah jarum jam;
                        // di Unity (tangan kiri) urutan itu menghadap ke bawah, jadi dibalik: 0,2,1,0,3,2.
                        foreach (int k in new[] { 0, 2, 1, 0, 3, 2 })
                        {
                            var q = p[k];
                            titik.Add(new Vector3(q.x, 0f, q.y));
                            warna.Add(WarnaTanah(q.x, q.y, bising));
                            normal.Add(Vector3.up);
                            idx.Add(titik.Count - 1);
                        }
                    }
                }
                var mesh = new Mesh { name = "tanah", hideFlags = HideFlags.DontUnloadUnusedAsset };
                mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(titik);
                mesh.SetNormals(normal);
                mesh.SetColors(warna);
                mesh.SetTriangles(idx, 0);
                mesh.RecalculateBounds();
                Rakit.Daftar(mesh, Rakit.Biasa);
                return mesh;
            });
        }

        /// <summary>
        /// Bidang tanah luar peta 900 m x 900 m (padanan PlaneMesh "luar" di tampilan.gd, y = -0,06,
        /// warna (0,3, 0,42, 0,24)), dibuat sebagai kotak tipis supaya memakai bahan model yang sama.
        /// </summary>
        public static Mesh BidangLuar()
        {
            return Ambil("bidang_luar", () =>
            {
                var r = new Rakit(74) { Jitter = 0f };
                r.Kotak(new Vector3(0f, -0.26f, 0f), new Vector3(900f, 0.2f, 900f), new Color(0.3f, 0.42f, 0.24f));
                return r.KeMesh("bidang_luar");
            });
        }

        public static Mesh Rumput()
        {
            return Ambil("rumput", () =>
            {
                var r = new Rakit(71) { Jitter = 0.1f };
                for (int i = 0; i < 5; i++)
                {
                    float a = Tau * i / 5f;
                    r.Silinder(new Vector3(Mathf.Sin(a) * 0.1f, 0f, Mathf.Cos(a) * 0.1f), 0.05f, 0f, 0.35f + (i % 3) * 0.12f, 3,
                        new Color(0.35f, 0.6f, 0.25f).Terangkan(i * 0.03f), new Vector3(Mathf.Sin(a) * 0.35f, 0f, Mathf.Cos(a) * 0.35f), false);
                }
                return r.KeMesh("rumput");
            });
        }

        public static Mesh Bunga(Color warna)
        {
            return Ambil("bunga/" + warna.KeHtml(), () =>
            {
                var r = new Rakit(72);
                r.Silinder(Vector3.zero, 0.02f, 0.02f, 0.3f, 3, new Color(0.3f, 0.55f, 0.22f));
                r.Bola(new Vector3(0f, 0.32f, 0f), 0.08f, warna, 5, 3);
                return r.KeMesh("bunga");
            });
        }

        public static Mesh BatuKecil()
        {
            return Ambil("batu_kecil", () =>
            {
                var r = new Rakit(73);
                BatuBulat(r, new Vector3(0f, 0.12f, 0f), 0.25f, new Color(0.58f, 0.57f, 0.55f), 5);
                BatuBulat(r, new Vector3(0.28f, 0.08f, 0.1f), 0.15f, new Color(0.5f, 0.5f, 0.5f), 6);
                return r.KeMesh("batu_kecil");
            });
        }

        /// <summary>Gunung latar di luar peta.</summary>
        public static Mesh Gunung(int benih)
        {
            return Ambil("gunung/" + benih, () =>
            {
                var r = new Rakit(benih);
                var a = new AcakGodot(benih);
                float tinggi = a.RandfRange(22.0f, 44.0f);
                float jari = tinggi * a.RandfRange(1.3f, 1.7f);
                var hijau = new Color(0.26f, 0.4f, 0.28f).Campur(new Color(0.34f, 0.4f, 0.4f), a.Randf() * 0.6f);
                r.Silinder(Vector3.zero, jari, jari * 0.45f, tinggi * 0.5f, 7, hijau.Gelapkan(0.1f));
                r.Silinder(new Vector3(0f, tinggi * 0.5f, 0f), jari * 0.45f, jari * 0.07f, tinggi * 0.5f, 7, hijau.Terangkan(0.12f), new Vector3(0f, 0.4f, 0f));
                return r.KeMesh("gunung" + benih);
            });
        }
    }
}
