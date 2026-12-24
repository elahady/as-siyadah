using System.Collections.Generic;
using UnityEngine;

namespace AsSiyadah.Model
{
    /// <summary>
    /// Model 3D unit buatan sendiri dari kode (padanan skrip/modul/model_unit.gd). Tiap jenis punya
    /// bentuk dan perlengkapan sendiri, termasuk dua pahlawan. Mesh disimpan per (jenis, warna tim)
    /// dan dipakai bersama. Menghadap +Z Unity (lihat DataModelUnit untuk kontrak arah dan sudut).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ModelUnit
    {
        static readonly Color Kulit = new Color(0.86f, 0.66f, 0.5f);
        static readonly Color Gelap = new Color(0.13f, 0.13f, 0.15f);
        static readonly Color Logam = new Color(0.78f, 0.8f, 0.84f);
        static readonly Color Emas = new Color(0.95f, 0.78f, 0.25f);
        static readonly Color Kayu = new Color(0.45f, 0.3f, 0.17f);

        /// <summary>Skala model tiap jenis (pahlawan lebih besar).</summary>
        static readonly Dictionary<string, float> Skala = new Dictionary<string, float>
        {
            { "roziq", 1.22f },
            { "gajah_mada", 1.32f },
        };

        sealed class Bagian
        {
            public string Nama;
            public Mesh Mesh;
            public Vector3 Pos; // sudah dalam ruang Unity (z dicerminkan)
        }

        sealed class Data
        {
            public string Tipe;
            public string Gaya = "tebas";
            public float SudutK;
            public float SudutN;
            public List<Bagian> Bagian = new List<Bagian>();
        }

        static readonly Dictionary<string, Data> _cache = new Dictionary<string, Data>();

        /// <summary>Jenis yang punya bentuk khusus; jenis lain (tak dikenal) memakai manusia polos tanpa error.</summary>
        public static readonly string[] JenisKhusus = { "warga", "prajurit", "penembak", "tank", "meriam", "roziq", "gajah_mada" };

        public static float SkalaJenis(string jenis)
        {
            return jenis != null && Skala.TryGetValue(jenis, out var s) ? s : 1f;
        }

        /// <summary>Lepas cache mesh (dipanggil saat keluar, seperti _exit_tree tampilan di Godot).</summary>
        public static void LepasCache()
        {
            var sudah = new HashSet<Mesh>();
            foreach (var d in _cache.Values)
            {
                foreach (var b in d.Bagian)
                {
                    if (b.Mesh != null && sudah.Add(b.Mesh))
                        Rakit.DestroyAman(b.Mesh);
                }
            }
            _cache.Clear();
        }

        /// <summary>
        /// Pohon GameObject untuk satu unit, bernama "Wujud". Anak bernama: Badan, KakiK, KakiN,
        /// LenganK, LenganN, Karung, Laras, RodaK, RodaN (sesuai jenisnya). Komponen DataModelUnit
        /// memuat tipe ("manusia"/"kendaraan"), gaya, dan sudut awal lengan.
        /// </summary>
        public static GameObject Buat(string jenis, Color warnaTim)
        {
            jenis = jenis ?? "";
            string kunci = jenis + "/" + warnaTim.KeHtml();
            if (!_cache.TryGetValue(kunci, out var data) || data.Bagian.Exists(b => b.Mesh == null))
            {
                data = Rakitkan(jenis, warnaTim);
                _cache[kunci] = data;
            }
            var akar = new GameObject("Wujud");
            var meta = akar.AddComponent<DataModelUnit>();
            meta.Tipe = data.Tipe;
            meta.Gaya = data.Gaya;
            meta.SudutK = data.SudutK;
            meta.SudutN = data.SudutN;
            foreach (var bagian in data.Bagian)
            {
                var simpul = new GameObject(bagian.Nama);
                simpul.transform.SetParent(akar.transform, false);
                simpul.transform.localPosition = bagian.Pos;
                if (bagian.Mesh != null && bagian.Mesh.subMeshCount > 0)
                    Rakit.Pasang(simpul, bagian.Mesh);
            }
            if (Skala.TryGetValue(jenis, out var skala))
                akar.transform.localScale = Vector3.one * skala;
            return akar;
        }

        static Bagian Satu(string nama, Mesh mesh, Vector3 posGodot)
        {
            return new Bagian { Nama = nama, Mesh = mesh, Pos = new Vector3(posGodot.x, posGodot.y, -posGodot.z) };
        }

        static Rakit Baru(long benih)
        {
            return new Rakit(benih) { CerminZ = true };
        }

        static Data Rakitkan(string jenis, Color w)
        {
            if (jenis == "tank")
                return Tank(w);
            if (jenis == "meriam")
                return Meriam(w);
            return Manusia(jenis, w);
        }

        // ------------------------------------------------------------ manusia

        static Data Manusia(string jenis, Color w)
        {
            var baju = w;
            var celana = new Color(0.2f, 0.22f, 0.3f);
            switch (jenis)
            {
                case "warga":
                    baju = w.Terangkan(0.5f);
                    celana = new Color(0.38f, 0.3f, 0.2f);
                    break;
                case "prajurit":
                    celana = new Color(0.2f, 0.24f, 0.17f);
                    break;
                case "penembak":
                    baju = w.Gelapkan(0.2f);
                    celana = new Color(0.16f, 0.18f, 0.22f);
                    break;
                case "roziq":
                    baju = new Color(0.95f, 0.94f, 0.9f);
                    celana = new Color(0.12f, 0.12f, 0.17f);
                    break;
                case "gajah_mada":
                    baju = new Color(0.55f, 0.1f, 0.12f);
                    celana = new Color(0.15f, 0.2f, 0.4f);
                    break;
            }

            // --- badan (tidak bergerak): dada, kepala, perlengkapan
            var b = Baru(21);
            b.Kotak(new Vector3(0f, 0.75f, 0f), new Vector3(0.5f, 0.6f, 0.3f), baju);
            b.Kotak(new Vector3(0f, 0.72f, 0f), new Vector3(0.53f, 0.09f, 0.33f), Gelap);
            b.Kotak(new Vector3(0f, 1.3f, 0f), new Vector3(0.62f, 0.1f, 0.28f), baju.Gelapkan(0.12f)); // bahu
            b.Bola(new Vector3(0f, 1.52f, 0f), 0.17f, Kulit, 6, 4);
            b.Kotak(new Vector3(0f, 1.38f, -0.02f), new Vector3(0.1f, 0.07f, 0.1f), Kulit); // leher
            bool punyaKarung = false;
            switch (jenis)
            {
                case "warga":
                    b.Silinder(new Vector3(0f, 1.6f, 0f), 0.4f, 0f, 0.17f, 8, new Color(0.85f, 0.74f, 0.38f));
                    b.Kotak(new Vector3(0f, 0.78f, -0.16f), new Vector3(0.4f, 0.5f, 0.03f), new Color(0.35f, 0.25f, 0.15f)); // celemek
                    punyaKarung = true;
                    break;
                case "prajurit":
                    b.Kubah(new Vector3(0f, 1.52f, 0f), 0.2f, new Color(0.28f, 0.33f, 0.24f), 7, 3);
                    b.Kotak(new Vector3(0f, 0.85f, -0.14f), new Vector3(0.4f, 0.4f, 0.1f), w.Gelapkan(0.3f)); // pelindung dada
                    b.Kotak(new Vector3(-0.3f, 1.33f, 0f), new Vector3(0.18f, 0.1f, 0.3f), w.Terangkan(0.1f));
                    b.Kotak(new Vector3(0.3f, 1.33f, 0f), new Vector3(0.18f, 0.1f, 0.3f), w.Terangkan(0.1f));
                    break;
                case "penembak":
                    b.Kubah(new Vector3(0f, 1.53f, 0f), 0.19f, new Color(0.2f, 0.22f, 0.2f), 7, 3);
                    b.Kotak(new Vector3(0f, 1.52f, -0.17f), new Vector3(0.3f, 0.07f, 0.05f), new Color(0.1f, 0.35f, 0.55f)); // kacamata
                    b.Kotak(new Vector3(0f, 0.82f, 0.19f), new Vector3(0.36f, 0.45f, 0.16f), new Color(0.25f, 0.26f, 0.2f)); // ransel
                    b.Kotak(new Vector3(0f, 0.95f, -0.15f), new Vector3(0.34f, 0.1f, 0.05f), new Color(0.3f, 0.3f, 0.25f)); // magasin
                    break;
                case "roziq":
                    b.Silinder(new Vector3(0f, 1.62f, 0f), 0.155f, 0.135f, 0.12f, 8, Gelap); // peci
                    b.Mode = Rakit.Kilap;
                    b.Kotak(new Vector3(0f, 0.38f, 0.17f), new Vector3(0.58f, 0.95f, 0.04f), Emas); // jubah
                    b.Batang(new Vector3(-0.27f, 1.32f, -0.17f), new Vector3(0.27f, 0.78f, -0.17f), 0.07f, new Color(0.8f, 0.1f, 0.1f));
                    b.Mode = Rakit.Biasa;
                    b.Kotak(new Vector3(0f, 0.68f, -0.16f), new Vector3(0.18f, 0.06f, 0.04f), Emas);
                    break;
                case "gajah_mada":
                    b.Mode = Rakit.Kilap;
                    b.Silinder(new Vector3(0f, 1.62f, 0f), 0.15f, 0.2f, 0.15f, 8, Emas); // mahkota
                    for (int i = 0; i < 4; i++)
                    {
                        float a = Mathf.PI * 2f * i / 4f;
                        b.Silinder(new Vector3(Mathf.Sin(a) * 0.17f, 1.76f, Mathf.Cos(a) * 0.17f), 0.04f, 0f, 0.12f, 4, Emas);
                    }
                    b.Kotak(new Vector3(-0.34f, 1.32f, 0f), new Vector3(0.2f, 0.14f, 0.34f), Emas);
                    b.Kotak(new Vector3(0.34f, 1.32f, 0f), new Vector3(0.2f, 0.14f, 0.34f), Emas);
                    b.Mode = Rakit.Biasa;
                    b.Limas(new Vector3(0f, 0.3f, 0f), new Vector2(0.62f, 0.44f), new Vector2(0.52f, 0.34f), 0.5f, new Color(0.9f, 0.9f, 0.85f)); // kain
                    b.Kotak(new Vector3(0f, 0.3f, 0.19f), new Vector3(0.6f, 1.0f, 0.05f), new Color(0.35f, 0.05f, 0.08f)); // jubah
                    b.Kotak(new Vector3(0f, 1.0f, -0.16f), new Vector3(0.36f, 0.3f, 0.04f), new Color(0.9f, 0.9f, 0.85f));
                    break;
            }

            // --- kaki (satu mesh, dipasang dua kali)
            var k = Baru(22);
            k.Kotak(new Vector3(0f, -0.75f, 0f), new Vector3(0.2f, 0.75f, 0.22f), celana);
            k.Kotak(new Vector3(0f, -0.77f, -0.03f), new Vector3(0.23f, 0.15f, 0.3f), Gelap);

            // --- lengan kiri (polos, atau berperisai)
            var ln = Baru(23);
            ln.Kotak(new Vector3(0f, -0.55f, 0f), new Vector3(0.13f, 0.55f, 0.15f), baju.Gelapkan(0.08f));
            ln.Bola(new Vector3(0f, -0.6f, 0f), 0.07f, Kulit, 5, 3);
            if (jenis == "prajurit")
            {
                ln.Kotak(new Vector3(-0.1f, -0.78f, -0.05f), new Vector3(0.05f, 0.5f, 0.5f), w.Terangkan(0.05f), Vector3.zero);
                ln.Mode = Rakit.Kilap;
                ln.Kotak(new Vector3(-0.13f, -0.57f, -0.05f), new Vector3(0.04f, 0.12f, 0.12f), Emas);
                ln.Mode = Rakit.Biasa;
            }

            // --- lengan kanan memegang senjata
            var lk = Baru(24);
            lk.Kotak(new Vector3(0f, -0.55f, 0f), new Vector3(0.13f, 0.55f, 0.15f), baju.Gelapkan(0.08f));
            lk.Bola(new Vector3(0f, -0.6f, 0f), 0.07f, Kulit, 5, 3);
            float sudutK = 0.35f;
            float sudutN = 0f;
            string gaya = "tebas";
            switch (jenis)
            {
                case "warga": // kapak
                    lk.Batang(new Vector3(0f, -0.45f, 0f), new Vector3(0f, -1.1f, 0f), 0.05f, Kayu);
                    lk.Mode = Rakit.Kilap;
                    lk.Kotak(new Vector3(0f, -1.2f, -0.02f), new Vector3(0.05f, 0.16f, 0.24f), Logam);
                    lk.Mode = Rakit.Biasa;
                    gaya = "kerja";
                    break;
                case "prajurit": // pedang
                    sudutK = 1.9f;
                    lk.Mode = Rakit.Kilap;
                    lk.Batang(new Vector3(0f, -0.62f, 0f), new Vector3(0f, -1.5f, 0f), 0.05f, Logam);
                    lk.Kotak(new Vector3(0f, -0.64f, 0f), new Vector3(0.24f, 0.04f, 0.07f), Emas);
                    lk.Mode = Rakit.Biasa;
                    lk.Batang(new Vector3(0f, -0.5f, 0f), new Vector3(0f, -0.64f, 0f), 0.06f, Kayu);
                    break;
                case "penembak": // senapan, dua tangan
                    sudutK = 1.35f;
                    sudutN = 1.15f;
                    gaya = "tembak";
                    lk.Batang(new Vector3(0f, -0.35f, 0.02f), new Vector3(0f, -0.8f, 0.02f), 0.09f, Kayu);
                    lk.Mode = Rakit.Kilap;
                    lk.Batang(new Vector3(0f, -0.7f, 0f), new Vector3(0f, -1.55f, 0f), 0.06f, Gelap);
                    lk.Mode = Rakit.Biasa;
                    break;
                case "roziq": // keris emas
                    sudutK = 1.7f;
                    lk.Mode = Rakit.Kilap;
                    lk.Batang(new Vector3(0f, -0.62f, 0f), new Vector3(0f, -1.35f, 0f), 0.06f, Emas);
                    lk.Kotak(new Vector3(0f, -0.64f, 0f), new Vector3(0.2f, 0.04f, 0.08f), Emas.Gelapkan(0.2f));
                    lk.Mode = Rakit.Biasa;
                    break;
                case "gajah_mada": // tombak panjang
                    sudutK = 1.0f;
                    lk.Batang(new Vector3(0f, -0.2f, 0f), new Vector3(0f, -2.0f, 0f), 0.05f, Kayu);
                    lk.Mode = Rakit.Kilap;
                    lk.SilinderAntara(new Vector3(0f, -2.0f, 0f), new Vector3(0f, -2.4f, 0f), 0.07f, 0f, 4, Logam);
                    lk.Kotak(new Vector3(0f, -1.95f, 0f), new Vector3(0.18f, 0.05f, 0.05f), Emas);
                    lk.Mode = Rakit.Biasa;
                    break;
            }

            var kakiMesh = k.KeMesh("kaki");
            var data = new Data { Tipe = "manusia", Gaya = gaya, SudutK = sudutK, SudutN = sudutN };
            data.Bagian.Add(Satu("Badan", b.KeMesh("badan"), Vector3.zero));
            data.Bagian.Add(Satu("KakiK", kakiMesh, new Vector3(0.12f, 0.75f, 0f)));
            data.Bagian.Add(Satu("KakiN", kakiMesh, new Vector3(-0.12f, 0.75f, 0f)));
            data.Bagian.Add(Satu("LenganK", lk.KeMesh("lengan_k"), new Vector3(0.32f, 1.3f, 0f)));
            data.Bagian.Add(Satu("LenganN", ln.KeMesh("lengan_n"), new Vector3(-0.32f, 1.3f, 0f)));
            if (punyaKarung)
            {
                var s = Baru(25);
                s.Bola(Vector3.zero, 0.24f, new Color(0.62f, 0.5f, 0.3f), 6, 4, new Vector3(1.0f, 1.1f, 0.8f));
                s.Silinder(new Vector3(0f, 0.2f, 0f), 0.08f, 0.06f, 0.1f, 5, new Color(0.5f, 0.4f, 0.25f));
                data.Bagian.Add(Satu("Karung", s.KeMesh("karung"), new Vector3(0f, 0.95f, 0.3f)));
            }
            return data;
        }

        // ------------------------------------------------------------ kendaraan

        static Data Tank(Color w)
        {
            var b = Baru(31);
            var cat = w.Gelapkan(0.25f);
            b.Kotak(new Vector3(0f, 0.3f, 0f), new Vector3(1.2f, 0.42f, 1.9f), cat);
            b.Kotak(new Vector3(0f, 0.3f, -1.0f), new Vector3(1.1f, 0.35f, 0.3f), cat.Terangkan(0.08f), new Vector3(0.5f, 0f, 0f)); // miring depan
            b.Silinder(new Vector3(0f, 0.72f, 0.1f), 0.52f, 0.44f, 0.3f, 8, cat.Terangkan(0.05f)); // menara
            b.Silinder(new Vector3(0.22f, 1.02f, 0.25f), 0.14f, 0.14f, 0.06f, 6, Gelap); // palka
            b.Kotak(new Vector3(0f, 0.74f, 0.5f), new Vector3(0.7f, 0.24f, 0.3f), cat.Gelapkan(0.1f)); // bagasi menara
            b.Batang(new Vector3(-0.3f, 1.0f, 0.3f), new Vector3(-0.3f, 1.5f, 0.3f), 0.03f, Gelap); // antena
            b.Kotak(new Vector3(0f, 0.6f, 0.95f), new Vector3(0.9f, 0.16f, 0.1f), w); // panel tim
            // lintasan dan roda
            foreach (float sisi in new[] { -1.0f, 1.0f })
            {
                b.Kotak(new Vector3(sisi * 0.72f, 0f, 0f), new Vector3(0.3f, 0.46f, 2.1f), new Color(0.14f, 0.14f, 0.15f));
                for (int i = 0; i < 5; i++)
                {
                    float z = -0.8f + i * 0.4f;
                    b.SilinderAntara(new Vector3(sisi * 0.58f, 0.22f, z), new Vector3(sisi * 0.9f, 0.22f, z), 0.2f, 0.2f, 8, new Color(0.3f, 0.3f, 0.32f));
                }
            }
            b.Mode = Rakit.Kilap;
            b.Kotak(new Vector3(0f, 0.84f, 0.05f), new Vector3(0.2f, 0.12f, 0.2f), cat.Gelapkan(0.2f));
            var l = Baru(32);
            l.Mode = Rakit.Kilap;
            l.SilinderAntara(new Vector3(0f, 0f, 0.1f), new Vector3(0f, 0f, -1.6f), 0.09f, 0.075f, 7, new Color(0.22f, 0.23f, 0.25f));
            l.SilinderAntara(new Vector3(0f, 0f, -1.4f), new Vector3(0f, 0f, -1.7f), 0.12f, 0.12f, 7, new Color(0.18f, 0.18f, 0.2f));
            var data = new Data { Tipe = "kendaraan" };
            data.Bagian.Add(Satu("Badan", b.KeMesh("badan"), Vector3.zero));
            data.Bagian.Add(Satu("Laras", l.KeMesh("laras"), new Vector3(0f, 0.88f, -0.3f)));
            return data;
        }

        static Mesh Roda()
        {
            var r = Baru(33);
            const int cincin = 8;
            const float jari = 0.55f;
            for (int i = 0; i < cincin; i++)
            {
                float a = Mathf.PI * 2f * i / cincin;
                float c = Mathf.PI * 2f * (i + 1) / cincin;
                r.Batang(new Vector3(0f, Mathf.Sin(a) * jari, Mathf.Cos(a) * jari), new Vector3(0f, Mathf.Sin(c) * jari, Mathf.Cos(c) * jari), 0.1f, Kayu.Gelapkan(0.1f));
            }
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.PI * 2f * i / 8f;
                r.Batang(new Vector3(0f, Mathf.Sin(a) * jari, Mathf.Cos(a) * jari), new Vector3(0f, -Mathf.Sin(a) * jari, -Mathf.Cos(a) * jari), 0.07f, Kayu);
            }
            r.SilinderAntara(new Vector3(-0.08f, 0f, 0f), new Vector3(0.08f, 0f, 0f), 0.1f, 0.1f, 6, Gelap);
            return r.KeMesh("roda");
        }

        static Data Meriam(Color w)
        {
            var b = Baru(34);
            b.Kotak(new Vector3(0f, 0.45f, 0.2f), new Vector3(0.5f, 0.22f, 1.5f), Kayu);
            b.Kotak(new Vector3(0f, 0.45f, 0.9f), new Vector3(0.35f, 0.12f, 0.9f), Kayu.Gelapkan(0.15f)); // ekor
            b.SilinderAntara(new Vector3(-0.62f, 0.55f, 0.1f), new Vector3(0.62f, 0.55f, 0.1f), 0.06f, 0.06f, 6, Gelap); // as
            b.Kotak(new Vector3(0f, 0.67f, -0.5f), new Vector3(0.9f, 0.7f, 0.07f), w.Gelapkan(0.1f), new Vector3(-0.2f, 0f, 0f)); // perisai
            b.Kotak(new Vector3(0f, 0.67f, 0.0f), new Vector3(0.3f, 0.12f, 0.3f), w);
            var l = Baru(35);
            l.Mode = Rakit.Kilap;
            l.SilinderAntara(new Vector3(0f, 0f, 0.55f), new Vector3(0f, 0.3f, -1.4f), 0.2f, 0.14f, 8, new Color(0.42f, 0.3f, 0.16f));
            l.SilinderAntara(new Vector3(0f, 0.3f, -1.4f), new Vector3(0f, 0.34f, -1.6f), 0.19f, 0.19f, 8, new Color(0.3f, 0.22f, 0.12f));
            l.SilinderAntara(new Vector3(0f, -0.05f, 0.4f), new Vector3(0f, 0f, 0.7f), 0.09f, 0.09f, 6, Gelap);
            var roda = Roda();
            var data = new Data { Tipe = "kendaraan" };
            data.Bagian.Add(Satu("Badan", b.KeMesh("badan"), Vector3.zero));
            data.Bagian.Add(Satu("Laras", l.KeMesh("laras"), new Vector3(0f, 0.78f, 0.2f)));
            data.Bagian.Add(Satu("RodaK", roda, new Vector3(0.65f, 0.55f, 0.1f)));
            data.Bagian.Add(Satu("RodaN", roda, new Vector3(-0.65f, 0.55f, 0.1f)));
            return data;
        }
    }
}
