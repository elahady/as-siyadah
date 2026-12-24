using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace AsSiyadah.Model
{
    /// <summary>
    /// Model 3D bangunan dan landmark (padanan skrip/modul/model_bangunan.gd). Pintu menghadap +Z
    /// (ke arah kamera awal), sama seperti di Godot: koordinat bangunan TIDAK dicerminkan.
    /// Warna tim dipakai pada atap, bendera, dan hiasan.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ModelBangunan
    {
        static readonly Color Batu = new Color(0.64f, 0.62f, 0.57f);
        static readonly Color BatuGelap = new Color(0.44f, 0.43f, 0.41f);
        static readonly Color Krem = new Color(0.89f, 0.83f, 0.68f);
        static readonly Color Kayu = new Color(0.5f, 0.33f, 0.19f);
        static readonly Color KayuTua = new Color(0.33f, 0.21f, 0.12f);
        static readonly Color Emas = new Color(0.95f, 0.78f, 0.25f);
        static readonly Color Gelap = new Color(0.1f, 0.1f, 0.12f);
        static readonly Color Putih = new Color(0.94f, 0.93f, 0.9f);
        static readonly Color Baja = new Color(0.52f, 0.56f, 0.62f);
        static readonly Color Bata = new Color(0.55f, 0.25f, 0.18f);

        /// <summary>Semua jenis yang punya model khusus (bangunan dasar dan landmark). Jenis lain memakai kotak 2x2x2.</summary>
        public static readonly string[] JenisKhusus =
        {
            "balai_kota", "rumah", "barak", "bengkel", "tembok", "menara",
            "alun_alun", "padepokan", "pelabuhan_industri", "pabrik_baja", "reaktor", "benteng_angkasa",
        };

        /// <summary>Bangunan yang mengeluarkan asap saat jadi (dibaca tampilan.gd: BANGUNAN_BERASAP).</summary>
        public static readonly string[] JenisBerasap = { "bengkel", "pabrik_baja", "reaktor" };

        static readonly Dictionary<string, Mesh> _cache = new Dictionary<string, Mesh>();

        public static void LepasCache()
        {
            foreach (var m in _cache.Values)
                Rakit.DestroyAman(m);
            _cache.Clear();
        }

        public static bool PunyaModelKhusus(string jenis)
        {
            return System.Array.IndexOf(JenisKhusus, jenis) >= 0;
        }

        public static bool Berasap(string jenis)
        {
            return System.Array.IndexOf(JenisBerasap, jenis) >= 0;
        }

        /// <summary>
        /// Posisi pemancar asap cerobong di ruang lokal bangunan (angka dari tampilan.gd _pasang_kebul);
        /// null bila bangunan itu tidak berasap. Reaktor memakai uap (menara pendingin), bukan asap.
        /// </summary>
        public static Vector3? PosisiAsap(string jenis)
        {
            switch (jenis)
            {
                case "bengkel": return new Vector3(1.7f, 4.95f, -1.6f);
                case "pabrik_baja": return new Vector3(0f, 5.9f, -2.1f);
                case "reaktor": return new Vector3(-1.7f, 6.5f, -1.3f);
            }
            return null;
        }

        /// <summary>Tinggi puncak model (sumbu y) di ruang lokal bangunan, dari batas mesh.</summary>
        public static float Tinggi(string jenis, Color warnaTim)
        {
            return AmbilMesh(jenis, warnaTim).bounds.max.y;
        }

        /// <summary>Mesh bangunan (satu mesh banyak permukaan), dipakai bersama per jenis dan warna tim.</summary>
        public static Mesh AmbilMesh(string jenis, Color w)
        {
            jenis = jenis ?? "";
            string kunci = jenis + "/" + w.KeHtml();
            if (!_cache.TryGetValue(kunci, out var mesh) || mesh == null)
            {
                var r = new Rakit(AcakGodot.Hash(jenis));
                switch (jenis)
                {
                    case "balai_kota": BalaiKota(r, w); break;
                    case "rumah": Rumah(r, w); break;
                    case "barak": Barak(r, w); break;
                    case "bengkel": Bengkel(r, w); break;
                    case "tembok": Tembok(r, w); break;
                    case "menara": Menara(r, w); break;
                    case "alun_alun": AlunAlun(r, w); break;
                    case "padepokan": Padepokan(r, w); break;
                    case "pelabuhan_industri": Pelabuhan(r, w); break;
                    case "pabrik_baja": Pabrik(r, w); break;
                    case "reaktor": Reaktor(r, w); break;
                    case "benteng_angkasa": Benteng(r, w); break;
                    default: r.Kotak(Vector3.zero, new Vector3(2f, 2f, 2f), w); break;
                }
                mesh = r.KeMesh(jenis);
                _cache[kunci] = mesh;
            }
            return mesh;
        }

        /// <summary>GameObject "Model" berisi mesh bangunan (padanan MB.node di Godot).</summary>
        public static GameObject Buat(string jenis, Color warnaTim)
        {
            var go = new GameObject("Model");
            Rakit.Pasang(go, AmbilMesh(jenis, warnaTim));
            return go;
        }

        /// <summary>Iga-iga perancah yang tampil selama dibangun (mesh bersama per ukuran, kunci 1 desimal).</summary>
        public static Mesh Perancah(float ukuran)
        {
            string kunci = "perancah/" + ukuran.ToString("F1", CultureInfo.InvariantCulture);
            if (!_cache.TryGetValue(kunci, out var mesh) || mesh == null)
            {
                var r = new Rakit(3);
                float s = ukuran * 0.5f + 0.1f;
                const float t = 3.2f;
                foreach (float sx in new[] { -1f, 1f })
                    foreach (float sz in new[] { -1f, 1f })
                        r.Kotak(new Vector3(sx * s, 0f, sz * s), new Vector3(0.12f, t, 0.12f), Kayu);
                foreach (float y in new[] { 1.0f, 2.1f, 3.0f })
                {
                    foreach (float sx in new[] { -1f, 1f })
                        r.Batang(new Vector3(sx * s, y, -s), new Vector3(sx * s, y, s), 0.08f, Kayu.Terangkan(0.15f));
                    foreach (float sz in new[] { -1f, 1f })
                        r.Batang(new Vector3(-s, y, sz * s), new Vector3(s, y, sz * s), 0.08f, Kayu.Terangkan(0.15f));
                }
                r.Batang(new Vector3(-s, 0.2f, s), new Vector3(s, 2.9f, s), 0.06f, Kayu);
                r.Batang(new Vector3(s, 0.2f, -s), new Vector3(-s, 2.9f, -s), 0.06f, Kayu);
                mesh = r.KeMesh("perancah");
                _cache[kunci] = mesh;
            }
            return mesh;
        }

        /// <summary>GameObject "Perancah" (padanan simpul Perancah di tampilan.gd).</summary>
        public static GameObject BuatPerancah(float ukuran)
        {
            var go = new GameObject("Perancah");
            Rakit.Pasang(go, Perancah(ukuran));
            return go;
        }

        static void Bendera(Rakit r, Vector3 pos, float tinggi, Color w)
        {
            r.Silinder(pos, 0.05f, 0.04f, tinggi, 5, new Color(0.8f, 0.8f, 0.82f));
            r.Bola(pos + new Vector3(0f, tinggi + 0.04f, 0f), 0.07f, Emas, 5, 3);
            r.Kotak(pos + new Vector3(0.43f, tinggi - 0.62f, 0f), new Vector3(0.8f, 0.55f, 0.03f), w);
            r.Kotak(pos + new Vector3(0.43f, tinggi - 0.4f, 0.01f), new Vector3(0.8f, 0.08f, 0.03f), Emas);
        }

        static void Jendela(Rakit r, Vector3 pos, float lebar, float tinggi, Vector3 rot = default)
        {
            r.Kotak(pos, new Vector3(lebar + 0.12f, tinggi + 0.12f, 0.05f), KayuTua, rot);
            r.Mode = Rakit.Cahaya;
            r.Kotak(pos + new Vector3(0f, 0.06f, 0.03f), new Vector3(lebar, tinggi, 0.03f), new Color(1.0f, 0.85f, 0.5f), rot);
            r.Mode = Rakit.Biasa;
        }

        // ------------------------------------------------------------ bangunan dasar

        static void BalaiKota(Rakit r, Color w)
        {
            r.Kotak(new Vector3(0f, 0f, 0f), new Vector3(6f, 0.45f, 6f), BatuGelap);
            for (int i = 0; i < 3; i++) // tangga depan
                r.Kotak(new Vector3(0f, 0.45f - i * 0.12f, 2.65f + i * 0.1f), new Vector3(2.8f - i * 0.2f, 0.12f, 0.62f - i * 0.1f), Batu);
            r.Kotak(new Vector3(0f, 0.45f, -0.4f), new Vector3(4.4f, 2.2f, 4.0f), Krem);
            r.Kotak(new Vector3(0f, 0.45f, -0.4f), new Vector3(4.6f, 0.25f, 4.2f), Batu); // bingkai bawah
            for (int i = 0; i < 6; i++) // tiang serambi
                r.Silinder(new Vector3(-2.0f + i * 0.8f, 0.45f, 2.35f), 0.13f, 0.11f, 2.2f, 6, Putih);
            r.Kotak(new Vector3(0f, 2.62f, 0.55f), new Vector3(4.8f, 0.2f, 3.5f), w.Gelapkan(0.15f)); // atap serambi
            r.Kotak(new Vector3(0f, 0.45f, 1.6f), new Vector3(1.0f, 1.6f, 0.12f), KayuTua); // pintu
            r.Mode = Rakit.Kilap;
            r.Kotak(new Vector3(0f, 2.05f, 1.62f), new Vector3(1.3f, 0.08f, 0.1f), Emas);
            r.Mode = Rakit.Biasa;
            Jendela(r, new Vector3(-1.5f, 1.2f, 1.61f), 0.55f, 0.7f);
            Jendela(r, new Vector3(1.5f, 1.2f, 1.61f), 0.55f, 0.7f);
            r.Limas(new Vector3(0f, 2.82f, -0.4f), new Vector2(5.6f, 5.4f), new Vector2(3.2f, 3.0f), 1.1f, w);
            r.Kotak(new Vector3(0f, 3.9f, -0.4f), new Vector3(2.6f, 0.9f, 2.4f), Krem);
            Jendela(r, new Vector3(0f, 4.15f, 0.82f), 0.6f, 0.5f);
            r.Limas(new Vector3(0f, 4.8f, -0.4f), new Vector2(3.5f, 3.3f), new Vector2(0.3f, 0.3f), 1.6f, w.Terangkan(0.05f));
            Bendera(r, new Vector3(0f, 6.35f, -0.4f), 1.7f, w);
            foreach (float sx in new[] { -1f, 1f }) // lampu taman
            {
                r.Silinder(new Vector3(sx * 2.6f, 0.45f, 2.8f), 0.05f, 0.05f, 1.0f, 5, Gelap);
                r.Mode = Rakit.Cahaya;
                r.Bola(new Vector3(sx * 2.6f, 1.55f, 2.8f), 0.13f, new Color(1f, 0.9f, 0.6f), 5, 3);
                r.Mode = Rakit.Biasa;
            }
        }

        static void Rumah(Rakit r, Color w)
        {
            r.Kotak(new Vector3(0f, 0f, 0f), new Vector3(2.8f, 0.22f, 2.8f), BatuGelap);
            r.Kotak(new Vector3(0f, 0.22f, 0f), new Vector3(2.3f, 1.25f, 2.3f), Krem);
            r.AtapPelana(new Vector3(0f, 1.45f, 0f), 3.1f, 3.0f, 1.15f, w);
            r.Kotak(new Vector3(0f, 0.22f, 1.15f), new Vector3(0.55f, 0.95f, 0.07f), KayuTua);
            Jendela(r, new Vector3(-0.7f, 0.8f, 1.16f), 0.4f, 0.4f);
            Jendela(r, new Vector3(1.16f, 0.8f, 0.0f), 0.4f, 0.4f, new Vector3(0f, Mathf.PI / 2f, 0f));
            r.Kotak(new Vector3(0.7f, 1.9f, -0.6f), new Vector3(0.32f, 0.9f, 0.32f), Bata);
            r.Kotak(new Vector3(0f, 0.22f, 1.35f), new Vector3(1.1f, 0.1f, 0.4f), Batu); // teras
        }

        static void Barak(Rakit r, Color w)
        {
            r.Kotak(new Vector3(0f, 0f, 0f), new Vector3(4.8f, 0.3f, 4.8f), BatuGelap);
            r.Kotak(new Vector3(0f, 0.3f, -0.5f), new Vector3(4.3f, 1.5f, 3.0f), Kayu);
            for (int i = 0; i < 5; i++)
                r.Kotak(new Vector3(-1.9f + i * 0.95f, 0.3f, 1.0f), new Vector3(0.14f, 1.5f, 0.14f), KayuTua);
            r.AtapPelana(new Vector3(0f, 1.8f, -0.5f), 3.9f, 4.8f, 1.3f, w.Gelapkan(0.1f), new Vector3(0f, Mathf.PI / 2f, 0f));
            r.Kotak(new Vector3(0f, 0.3f, 1.02f), new Vector3(1.0f, 1.2f, 0.08f), KayuTua);
            Jendela(r, new Vector3(-1.5f, 0.95f, 1.03f), 0.5f, 0.45f);
            Jendela(r, new Vector3(1.5f, 0.95f, 1.03f), 0.5f, 0.45f);
            for (int i = 0; i < 3; i++) // rak tombak dan perisai
            {
                float x = -1.8f + i * 0.4f;
                r.Batang(new Vector3(x, 0.3f, 1.9f), new Vector3(x + 0.1f, 2.0f, 1.9f), 0.05f, Kayu);
                r.Mode = Rakit.Kilap;
                r.SilinderAntara(new Vector3(x + 0.1f, 2.0f, 1.9f), new Vector3(x + 0.12f, 2.3f, 1.9f), 0.06f, 0f, 4, new Color(0.8f, 0.8f, 0.85f));
                r.Mode = Rakit.Biasa;
            }
            r.Kotak(new Vector3(-1.4f, 0.3f, 1.9f), new Vector3(1.4f, 0.1f, 0.4f), KayuTua);
            r.Kotak(new Vector3(1.0f, 0.3f, 1.9f), new Vector3(0.1f, 1.5f, 0.1f), Kayu); // boneka latihan
            r.Kotak(new Vector3(1.0f, 1.0f, 1.9f), new Vector3(0.9f, 0.1f, 0.1f), Kayu);
            r.Bola(new Vector3(1.0f, 1.7f, 1.9f), 0.2f, new Color(0.75f, 0.62f, 0.35f), 5, 3);
            r.Kotak(new Vector3(1.0f, 0.7f, 1.84f), new Vector3(0.4f, 0.55f, 0.1f), w);
            Bendera(r, new Vector3(-2.2f, 0.3f, 2.0f), 2.6f, w);
        }

        static void Bengkel(Rakit r, Color w)
        {
            r.Kotak(new Vector3(0f, 0f, 0f), new Vector3(4.8f, 0.25f, 4.8f), BatuGelap);
            r.Kotak(new Vector3(0f, 0.25f, -0.5f), new Vector3(4.4f, 2.0f, 3.4f), Baja);
            r.Kotak(new Vector3(0f, 0.25f, 1.2f), new Vector3(2.4f, 1.7f, 0.1f), Gelap); // gerbang
            r.Kotak(new Vector3(0f, 1.95f, 1.22f), new Vector3(2.6f, 0.3f, 0.12f), w);
            for (int i = 0; i < 3; i++) // atap bergerigi
                r.Limas(new Vector3(0f, 2.25f, -1.7f + i * 1.2f), new Vector2(4.6f, 1.2f), new Vector2(4.6f, 0.2f), 0.8f, w.Gelapkan(0.2f), Vector3.zero, new Vector2(0f, 0.5f));
            r.Silinder(new Vector3(1.7f, 2.25f, -1.6f), 0.32f, 0.26f, 2.6f, 8, Bata);
            r.Silinder(new Vector3(1.7f, 4.8f, -1.6f), 0.3f, 0.3f, 0.12f, 8, Gelap);
            r.Mode = Rakit.Kilap; // roda gigi
            r.SilinderAntara(new Vector3(-1.7f, 1.3f, 1.26f), new Vector3(-1.7f, 1.3f, 1.36f), 0.5f, 0.5f, 8, new Color(0.85f, 0.5f, 0.15f));
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.PI * 2f * i / 8f;
                var xf = Matrix4x4.TRS(new Vector3(-1.7f + Mathf.Sin(a) * 0.55f, 1.3f + Mathf.Cos(a) * 0.55f, 1.32f),
                    Quaternion.Euler(0f, 0f, a * Mathf.Rad2Deg), Vector3.one);
                r.KotakXf(xf, new Vector3(0.18f, 0.18f, 0.1f), new Color(0.85f, 0.5f, 0.15f));
            }
            r.Mode = Rakit.Biasa;
            r.Kotak(new Vector3(-1.9f, 0.25f, 2.0f), new Vector3(0.8f, 0.6f, 0.8f), Kayu); // peti
            r.Kotak(new Vector3(-1.9f, 0.85f, 2.0f), new Vector3(0.6f, 0.5f, 0.6f), Kayu.Terangkan(0.1f));
            r.Silinder(new Vector3(1.8f, 0.25f, 2.0f), 0.3f, 0.3f, 0.7f, 7, new Color(0.7f, 0.2f, 0.15f)); // tong
            r.Batang(new Vector3(2.0f, 0.25f, 0.9f), new Vector3(2.0f, 3.0f, 0.9f), 0.1f, new Color(0.9f, 0.7f, 0.15f)); // derek
            r.Batang(new Vector3(2.0f, 3.0f, 0.9f), new Vector3(1.0f, 3.0f, 0.9f), 0.1f, new Color(0.9f, 0.7f, 0.15f));
        }

        static void Tembok(Rakit r, Color w)
        {
            r.Kotak(new Vector3(0f, 0f, 0f), new Vector3(2.0f, 1.0f, 2.0f), BatuGelap);
            r.Kotak(new Vector3(0f, 1.0f, 0f), new Vector3(2.0f, 1.0f, 2.0f), Batu);
            r.Kotak(new Vector3(0f, 1.0f, 0f), new Vector3(2.04f, 0.07f, 2.04f), BatuGelap.Gelapkan(0.15f));
            r.Kotak(new Vector3(0f, 1.55f, 0f), new Vector3(2.03f, 0.1f, 2.03f), w); // pita warna tim
            foreach (float s in new[] { -0.93f, 0.93f }) // pagar tepi
            {
                r.Kotak(new Vector3(s, 2.0f, 0f), new Vector3(0.14f, 0.28f, 2.0f), Batu);
                r.Kotak(new Vector3(0f, 2.0f, s), new Vector3(2.0f, 0.28f, 0.14f), Batu);
            }
        }

        static void Menara(Rakit r, Color w)
        {
            r.Kotak(new Vector3(0f, 0f, 0f), new Vector3(2.8f, 0.35f, 2.8f), BatuGelap);
            r.Limas(new Vector3(0f, 0.35f, 0f), new Vector2(2.4f, 2.4f), new Vector2(1.9f, 1.9f), 3.3f, Batu);
            for (int i = 0; i < 3; i++)
                r.Kotak(new Vector3(0f, 0.6f + i * 1.0f, 1.02f - i * 0.04f), new Vector3(0.12f, 0.45f, 0.08f), Gelap);
            r.Kotak(new Vector3(0f, 1.8f, 0.9f), new Vector3(2.0f, 0.1f, 0.1f), w);
            r.Kotak(new Vector3(0f, 3.65f, 0f), new Vector3(2.9f, 0.3f, 2.9f), BatuGelap);
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.PI * 2f * i / 8f;
                r.Kotak(new Vector3(Mathf.Sin(a) * 1.25f, 3.95f, Mathf.Cos(a) * 1.25f), new Vector3(0.5f, 0.45f, 0.5f), Batu, new Vector3(0f, a, 0f));
            }
            foreach (float sx in new[] { -0.85f, 0.85f })
                foreach (float sz in new[] { -0.85f, 0.85f })
                    r.Silinder(new Vector3(sx, 3.95f, sz), 0.07f, 0.07f, 1.1f, 5, Kayu);
            r.Limas(new Vector3(0f, 5.0f, 0f), new Vector2(2.5f, 2.5f), new Vector2(0.2f, 0.2f), 1.0f, w);
            r.Mode = Rakit.Kilap; // busur kepung
            r.Batang(new Vector3(-0.6f, 4.55f, -0.1f), new Vector3(0.6f, 4.55f, -0.1f), 0.06f, Gelap);
            r.Batang(new Vector3(0f, 4.55f, 0.4f), new Vector3(0f, 4.55f, -0.9f), 0.07f, new Color(0.4f, 0.4f, 0.44f));
            r.Mode = Rakit.Biasa;
        }

        // ------------------------------------------------------------ landmark

        static void AlunAlun(Rakit r, Color w)
        {
            r.Kotak(new Vector3(0f, 0f, 0f), new Vector3(6f, 0.2f, 6f), new Color(0.76f, 0.73f, 0.63f));
            foreach (float s in new[] { -2.85f, 2.85f }) // pagar rendah, depan terbuka
                r.Kotak(new Vector3(s, 0.2f, 0f), new Vector3(0.25f, 0.5f, 6f), Batu);
            r.Kotak(new Vector3(0f, 0.2f, -2.85f), new Vector3(6f, 0.5f, 0.25f), Batu);
            foreach (float s in new[] { -1f, 1f }) // gapura
            {
                r.Kotak(new Vector3(s * 1.0f, 0.2f, 2.8f), new Vector3(0.5f, 2.3f, 0.5f), Batu);
                r.Limas(new Vector3(s * 1.0f, 2.5f, 2.8f), new Vector2(0.6f, 0.6f), new Vector2(0.1f, 0.1f), 0.5f, w);
            }
            r.Kotak(new Vector3(0f, 2.0f, 2.8f), new Vector3(1.6f, 0.4f, 0.4f), Emas);
            r.Kotak(new Vector3(0f, 0.2f, -0.3f), new Vector3(3.4f, 0.4f, 3.4f), Batu); // pendopo
            foreach (float sx in new[] { -1.35f, 1.35f })
                foreach (float sz in new[] { -1.65f, 1.05f })
                    r.Silinder(new Vector3(sx, 0.6f, sz), 0.14f, 0.12f, 2.5f, 6, KayuTua);
            r.Limas(new Vector3(0f, 3.0f, -0.3f), new Vector2(4.6f, 4.6f), new Vector2(2.2f, 2.2f), 0.9f, w);
            r.Limas(new Vector3(0f, 3.9f, -0.3f), new Vector2(2.3f, 2.3f), new Vector2(0.3f, 0.3f), 1.1f, w.Terangkan(0.08f));
            r.Mode = Rakit.Kilap;
            r.Bola(new Vector3(0f, 5.1f, -0.3f), 0.18f, Emas, 6, 4);
            r.Silinder(new Vector3(2.3f, 0.2f, 2.3f), 0.35f, 0.12f, 3.8f, 6, Emas); // tugu
            r.Bola(new Vector3(2.3f, 4.1f, 2.3f), 0.2f, Emas, 5, 3);
            r.Mode = Rakit.Biasa;
            foreach (float sx in new[] { -2.0f, 2.0f }) // beringin
            {
                r.Silinder(new Vector3(sx, 0.2f, -2.1f), 0.3f, 0.2f, 2.2f, 6, new Color(0.36f, 0.26f, 0.17f));
                r.Bola(new Vector3(sx, 3.0f, -2.1f), 1.1f, new Color(0.14f, 0.38f, 0.17f), 7, 4, new Vector3(1f, 0.8f, 1f));
                r.Bola(new Vector3(sx + 0.5f, 3.5f, -2.0f), 0.8f, new Color(0.2f, 0.46f, 0.2f), 6, 3);
            }
        }

        static void Padepokan(Rakit r, Color w)
        {
            r.Kotak(new Vector3(0f, 0f, 0f), new Vector3(6f, 0.3f, 6f), BatuGelap);
            r.Kotak(new Vector3(0f, 0.3f, 0f), new Vector3(5.0f, 0.3f, 5.0f), Batu);
            r.Kotak(new Vector3(0f, 0.6f, -0.4f), new Vector3(3.4f, 1.7f, 3.2f), Kayu);
            for (int i = 0; i < 5; i++)
                r.Silinder(new Vector3(-1.7f + i * 0.85f, 0.6f, 1.5f), 0.12f, 0.12f, 1.9f, 6, KayuTua);
            r.Kotak(new Vector3(0f, 0.6f, 1.2f), new Vector3(0.9f, 1.4f, 0.1f), KayuTua);
            r.Limas(new Vector3(0f, 2.3f, -0.4f), new Vector2(5.0f, 4.8f), new Vector2(3.4f, 3.2f), 0.9f, w);
            r.Kotak(new Vector3(0f, 3.15f, -0.4f), new Vector3(2.8f, 0.5f, 2.6f), Kayu);
            r.Limas(new Vector3(0f, 3.65f, -0.4f), new Vector2(3.8f, 3.6f), new Vector2(2.2f, 2.2f), 0.8f, w.Terangkan(0.05f));
            r.Kotak(new Vector3(0f, 4.4f, -0.4f), new Vector3(1.8f, 0.5f, 1.8f), Kayu);
            r.Limas(new Vector3(0f, 4.85f, -0.4f), new Vector2(2.6f, 2.6f), new Vector2(0.2f, 0.2f), 1.3f, w.Terangkan(0.1f));
            r.Mode = Rakit.Kilap;
            r.Bola(new Vector3(0f, 6.3f, -0.4f), 0.16f, Emas, 5, 3);
            r.Mode = Rakit.Biasa;
            for (int i = 0; i < 5; i++) // tonggak latihan
            {
                float x = -2.3f + i * 0.55f;
                r.Silinder(new Vector3(x, 0.3f, 2.45f), 0.1f, 0.1f, 0.7f + (i % 3) * 0.35f, 6, Kayu);
            }
            foreach (float sx in new[] { -1f, 1f }) // gong
                r.Kotak(new Vector3(sx * 2.45f, 0.3f, -0.6f), new Vector3(0.12f, 2.1f, 0.12f), KayuTua);
            r.Kotak(new Vector3(2.45f, 2.3f, -0.6f), new Vector3(0.12f, 0.12f, 0.1f), KayuTua);
            r.Mode = Rakit.Kilap;
            r.SilinderAntara(new Vector3(-2.45f, 1.45f, -0.7f), new Vector3(-2.45f, 1.45f, -0.55f), 0.45f, 0.45f, 8, Emas);
            r.Mode = Rakit.Biasa;
            r.Kotak(new Vector3(-2.45f, 2.3f, -0.6f), new Vector3(0.12f, 0.12f, 0.1f), KayuTua);
        }

        static void Pelabuhan(Rakit r, Color w)
        {
            r.Kotak(new Vector3(0f, 0f, 0f), new Vector3(6f, 0.25f, 6f), new Color(0.32f, 0.34f, 0.37f));
            r.Kotak(new Vector3(-0.9f, 0.25f, -1.3f), new Vector3(3.8f, 2.3f, 3.0f), new Color(0.45f, 0.55f, 0.62f));
            r.AtapPelana(new Vector3(-0.9f, 2.55f, -1.3f), 3.8f, 3.4f, 0.9f, w.Gelapkan(0.2f), new Vector3(0f, Mathf.PI / 2f, 0f));
            r.Kotak(new Vector3(-0.9f, 0.25f, 0.2f), new Vector3(2.0f, 1.7f, 0.1f), Gelap);
            var warnaPeti = new[] { new Color(0.75f, 0.2f, 0.15f), new Color(0.2f, 0.4f, 0.7f), new Color(0.9f, 0.6f, 0.15f), w };
            for (int i = 0; i < 4; i++)
            {
                int lantai = i % 2;
                int kolom = i / 2;
                r.Kotak(new Vector3(1.9f + kolom * 0.0f, 0.25f + lantai * 0.75f, -1.7f + kolom * 1.9f), new Vector3(1.25f, 0.72f, 1.7f), warnaPeti[i]);
            }
            r.Kotak(new Vector3(-2.3f, 0.25f, 1.8f), new Vector3(1.2f, 0.72f, 1.7f), warnaPeti[2]);
            {
                const float sz = 2.4f; // kran portal
                foreach (float sx in new[] { -2.6f, 2.6f })
                    r.Kotak(new Vector3(sx, 0.25f, sz), new Vector3(0.22f, 4.4f, 0.22f), new Color(0.95f, 0.75f, 0.1f));
                r.Kotak(new Vector3(0f, 4.65f, sz), new Vector3(5.6f, 0.28f, 0.35f), new Color(0.95f, 0.75f, 0.1f));
                r.Kotak(new Vector3(0f, 4.35f, sz), new Vector3(0.6f, 0.3f, 0.6f), w);
                r.Batang(new Vector3(0f, 4.3f, sz), new Vector3(0f, 2.4f, sz), 0.04f, Gelap);
                r.Kotak(new Vector3(0f, 2.1f, sz - 0.4f), new Vector3(0.7f, 0.3f, 0.7f), warnaPeti[1]);
            }
            r.Mode = Rakit.Cahaya;
            r.Bola(new Vector3(-2.9f, 2.6f, -2.9f), 0.15f, new Color(1f, 0.6f, 0.2f), 5, 3);
            r.Mode = Rakit.Biasa;
        }

        static void Pabrik(Rakit r, Color w)
        {
            r.Kotak(new Vector3(0f, 0f, 0f), new Vector3(6f, 0.25f, 6f), new Color(0.3f, 0.3f, 0.32f));
            r.Kotak(new Vector3(0f, 0.25f, -0.6f), new Vector3(5.2f, 2.4f, 3.8f), new Color(0.45f, 0.3f, 0.25f));
            for (int i = 0; i < 4; i++)
                r.Limas(new Vector3(0f, 2.65f, -2.1f + i * 1.0f), new Vector2(5.4f, 1.0f), new Vector2(5.4f, 0.15f), 0.8f, w.Gelapkan(0.25f), Vector3.zero, new Vector2(0f, 0.42f));
            for (int i = 0; i < 3; i++)
            {
                float x = -1.8f + i * 1.8f;
                float h = 4.6f + (i % 2) * 1.2f;
                r.Silinder(new Vector3(x, 0.25f, -2.1f), 0.42f, 0.3f, h, 8, Bata);
                r.Silinder(new Vector3(x, 0.25f + h * 0.55f, -2.1f), 0.36f, 0.36f, 0.2f, 8, w);
                r.Mode = Rakit.Cahaya;
                r.Silinder(new Vector3(x, 0.25f + h, -2.1f), 0.3f, 0.3f, 0.06f, 8, new Color(1f, 0.5f, 0.15f));
                r.Mode = Rakit.Biasa;
            }
            r.Kotak(new Vector3(0f, 0.25f, 1.32f), new Vector3(2.2f, 1.6f, 0.12f), Gelap);
            r.Mode = Rakit.Cahaya;
            r.Kotak(new Vector3(0f, 0.5f, 1.4f), new Vector3(1.7f, 1.0f, 0.05f), new Color(1.0f, 0.55f, 0.15f));
            r.Mode = Rakit.Kilap;
            r.SilinderAntara(new Vector3(-2.7f, 2.4f, 1.4f), new Vector3(2.7f, 2.4f, 1.4f), 0.15f, 0.15f, 6, Baja);
            r.SilinderAntara(new Vector3(-2.7f, 1.9f, 1.4f), new Vector3(2.7f, 1.9f, 1.4f), 0.1f, 0.1f, 6, new Color(0.8f, 0.4f, 0.15f));
            for (int i = 0; i < 4; i++) // tumpukan batang baja
            {
                for (int j = 0; j < 3 - i / 2; j++)
                    r.SilinderAntara(new Vector3(2.0f + j * 0.3f - i * 0.0f, 0.5f + (i % 2) * 0.25f, 1.9f + i * 0.0f), new Vector3(2.0f + j * 0.3f, 0.5f + (i % 2) * 0.25f, 2.8f), 0.12f, 0.12f, 5, new Color(0.7f, 0.73f, 0.78f));
            }
            r.Mode = Rakit.Biasa;
            r.Kotak(new Vector3(-2.2f, 0.25f, 2.0f), new Vector3(1.2f, 0.5f, 1.0f), new Color(0.3f, 0.25f, 0.22f));
        }

        static void Reaktor(Rakit r, Color w)
        {
            r.Kotak(new Vector3(0f, 0f, 0f), new Vector3(7f, 0.3f, 7f), new Color(0.55f, 0.56f, 0.58f));
            r.TabungPinggang(new Vector3(-1.7f, 0.3f, -1.3f), new[] { 1.9f, 1.3f, 1.55f }, 6.0f, 10, new Color(0.78f, 0.78f, 0.76f));
            r.Silinder(new Vector3(-1.7f, 0.3f + 5.8f, -1.3f), 1.55f, 1.55f, 0.2f, 10, Gelap);
            r.Silinder(new Vector3(-1.7f, 0.3f + 1.4f, -1.3f), 1.55f, 1.55f, 0.2f, 10, w);
            r.Silinder(new Vector3(2.0f, 0.3f, 0.9f), 1.6f, 1.6f, 1.7f, 10, new Color(0.85f, 0.85f, 0.82f)); // kubah kungkung
            r.Kubah(new Vector3(2.0f, 2.0f, 0.9f), 1.6f, new Color(0.82f, 0.83f, 0.8f), 10, 3);
            r.Mode = Rakit.Cahaya;
            r.Silinder(new Vector3(2.0f, 1.2f, 0.9f), 1.64f, 1.64f, 0.16f, 10, new Color(0.3f, 1.0f, 0.4f));
            r.Kotak(new Vector3(-2.7f, 0.3f, 2.3f), new Vector3(2.2f, 0.08f, 0.5f), new Color(0.3f, 1.0f, 0.4f));
            r.Mode = Rakit.Biasa;
            r.Kotak(new Vector3(-1.2f, 0.3f, 2.3f), new Vector3(3.2f, 1.6f, 2.0f), new Color(0.6f, 0.62f, 0.64f)); // ruang kendali
            r.Kotak(new Vector3(-1.2f, 1.9f, 2.3f), new Vector3(3.4f, 0.2f, 2.2f), w);
            Jendela(r, new Vector3(-1.9f, 1.1f, 3.31f), 0.8f, 0.5f);
            Jendela(r, new Vector3(-0.5f, 1.1f, 3.31f), 0.8f, 0.5f);
            r.Mode = Rakit.Kilap;
            r.SilinderAntara(new Vector3(-1.7f, 1.0f, -0.1f), new Vector3(2.0f, 1.0f, 0.9f), 0.2f, 0.2f, 6, Baja);
            r.SilinderAntara(new Vector3(-1.7f, 2.1f, 1.7f), new Vector3(-1.7f, 1.0f, 1.7f), 0.12f, 0.12f, 6, Baja);
            r.Mode = Rakit.Biasa;
            r.Kotak(new Vector3(2.8f, 0.3f, -2.6f), new Vector3(1.8f, 0.9f, 1.4f), new Color(0.45f, 0.47f, 0.5f)); // gardu
        }

        static void Benteng(Rakit r, Color w)
        {
            r.Limas(new Vector3(0f, 0f, 0f), new Vector2(7f, 7f), new Vector2(5.6f, 5.6f), 1.3f, Baja.Gelapkan(0.15f));
            r.Kotak(new Vector3(0f, 1.3f, 0f), new Vector3(5.6f, 0.2f, 5.6f), Baja);
            r.Mode = Rakit.Cahaya;
            r.Kotak(new Vector3(0f, 0.4f, 3.0f), new Vector3(3.0f, 0.1f, 0.4f), new Color(0.3f, 0.8f, 1.0f));
            r.Mode = Rakit.Kilap;
            r.Silinder(new Vector3(0f, 1.5f, 0f), 1.5f, 1.2f, 3.8f, 8, Baja.Terangkan(0.1f));
            r.Silinder(new Vector3(0f, 5.3f, 0f), 1.4f, 1.4f, 0.25f, 8, w);
            r.Mode = Rakit.Cahaya;
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.PI * 2f * i / 8f;
                r.Kotak(new Vector3(Mathf.Sin(a) * 1.46f, 2.2f, Mathf.Cos(a) * 1.46f), new Vector3(0.22f, 2.4f, 0.1f), new Color(0.3f, 0.8f, 1.0f), new Vector3(0f, a, 0f));
            }
            r.Mode = Rakit.Kilap;
            r.Silinder(new Vector3(0f, 5.55f, 0f), 0.15f, 0.1f, 1.2f, 6, Baja);
            r.Kubah(new Vector3(0f, 6.6f, 0f), 0.9f, new Color(0.9f, 0.92f, 0.95f), 10, 3, new Vector3(1f, 0.5f, 1f), new Vector3(-0.7f, 0f, 0.2f)); // piringan radar
            r.SilinderAntara(new Vector3(0f, 6.6f, 0f), new Vector3(0.2f, 7.5f, -0.5f), 0.04f, 0.04f, 4, Gelap);
            r.Bola(new Vector3(0.2f, 7.55f, -0.5f), 0.08f, new Color(1f, 0.3f, 0.2f), 4, 3);
            foreach (float sx in new[] { -1f, 1f }) // silo rudal
            {
                foreach (float sz in new[] { -1f, 1f })
                {
                    r.Silinder(new Vector3(sx * 2.3f, 1.5f, sz * 2.3f), 0.75f, 0.75f, 0.7f, 8, Baja.Gelapkan(0.2f));
                    r.Silinder(new Vector3(sx * 2.3f, 2.2f, sz * 2.3f), 0.4f, 0.4f, 0.9f, 7, Putih);
                    r.Silinder(new Vector3(sx * 2.3f, 3.1f, sz * 2.3f), 0.4f, 0f, 0.7f, 7, w);
                }
            }
            r.Mode = Rakit.Biasa;
        }
    }
}
