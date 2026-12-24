using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AsSiyadah.Tampilan
{
    /// <summary>Fungsi pelunak gerak (padanan Tween.TRANS_* / EASE_* Godot yang dipakai tampilan.gd). t dan hasil dalam 0..1.</summary>
    public static class Pelunak
    {
        public static float KuadratMasuk(float t) => t * t;
        public static float KuadratKeluar(float t) => 1f - (1f - t) * (1f - t);
        public static float KubikKeluar(float t) { float s = 1f - t; return 1f - s * s * s; }

        /// <summary>TRANS_BOUNCE + EASE_OUT (rumus pantulan Godot).</summary>
        public static float PantulKeluar(float t)
        {
            if (t < 4f / 11f) return 121f * t * t / 16f;
            if (t < 8f / 11f) return 363f / 40f * t * t - 99f / 10f * t + 17f / 5f;
            if (t < 9f / 10f) return 4356f / 361f * t * t - 35442f / 1805f * t + 16061f / 1805f;
            return 54f / 5f * t * t - 513f / 25f * t + 268f / 25f;
        }

        /// <summary>Jalankan <paramref name="terap"/>(nilai 0..1 setelah pelunak) selama <paramref name="lama"/> detik (waktu permainan).</summary>
        public static IEnumerator Jalan(float lama, Func<float, float> pelunak, Action<float> terap)
        {
            if (lama <= 0f)
            {
                terap(1f);
                yield break;
            }
            float t = 0f;
            while (t < lama)
            {
                terap(pelunak != null ? pelunak(t / lama) : t / lama);
                yield return null;
                t += Time.deltaTime;
            }
            terap(pelunak != null ? pelunak(1f) : 1f);
        }

        /// <summary>Tunggu detik permainan (mengikuti timeScale, seperti tween_interval Godot).</summary>
        public static IEnumerator Tunggu(float lama)
        {
            float t = 0f;
            while (t < lama)
            {
                yield return null;
                t += Time.deltaTime;
            }
        }
    }

    /// <summary>
    /// Partikel dan bahan efek (padanan blok partikel tampilan.gd: _siapkan_partikel, _buat_pemancar, _letus).
    /// Kumpulan letusan sekali pakai dipakai ulang (paling banyak <see cref="BatasPartikel"/>), pemancar terus-menerus dibuat per pemakai.
    /// </summary>
    internal sealed class Efek
    {
        public const int BatasPartikel = 48;

        private readonly Transform _akar;
        private readonly List<ParticleSystem> _kolam = new List<ParticleSystem>();
        private readonly Dictionary<string, Gradient> _gradien = new Dictionary<string, Gradient>();
        private readonly AnimationCurve _susut = AnimationCurve.Linear(0f, 1f, 1f, 0.1f);
        private readonly AnimationCurve _tumbuh = AnimationCurve.Linear(0f, 0.4f, 1f, 1.5f);
        private readonly List<UnityEngine.Object> _milik = new List<UnityEngine.Object>();
        private Shader _shaderEfek;
        private Shader _shaderLapis;

        /// <summary>Bahan partikel lembut (kuad bertekstur bulat memudar).</summary>
        public Material Kabut { get; private set; }
        /// <summary>Lapisan putih alfa 0,55: kilat luka.</summary>
        public Material Kilat { get; private set; }
        /// <summary>Lapisan hitam kelabu alfa 0,78: bangkai kendaraan.</summary>
        public Material Kelabu { get; private set; }

        public Efek(Transform akar)
        {
            _akar = akar;
            _shaderEfek = Shader.Find("AsSiyadah/EfekLembut");
            if (_shaderEfek == null) _shaderEfek = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (_shaderEfek == null) _shaderEfek = Shader.Find("Sprites/Default");
            _shaderLapis = Shader.Find("AsSiyadah/Lapis");

            Kabut = new Material(_shaderEfek) { name = "Efek_Kabut" };
            var tekstur = TeksturBulat();
            Kabut.SetTexture("_MainTex", tekstur);
            Kabut.mainTexture = tekstur;
            _milik.Add(Kabut);
            _milik.Add(tekstur);
            if (_shaderLapis != null)
            {
                Kilat = new Material(_shaderLapis) { name = "Efek_Kilat" };
                Kilat.SetColor("_Lapis", new Color(1f, 1f, 1f, 0.55f));
                Kelabu = new Material(_shaderLapis) { name = "Efek_Kelabu" };
                Kelabu.SetColor("_Lapis", new Color(0.05f, 0.05f, 0.05f, 0.78f));
                _milik.Add(Kilat);
                _milik.Add(Kelabu);
            }

            _gradien["darah"] = Gradien((0f, new Color(0.8f, 0.05f, 0.05f, 1f)), (1f, new Color(0.4f, 0f, 0f, 0f)));
            _gradien["debu"] = Gradien((0f, new Color(0.72f, 0.64f, 0.5f, 0.75f)), (1f, new Color(0.72f, 0.64f, 0.5f, 0f)));
            _gradien["asap"] = Gradien((0f, new Color(0.22f, 0.22f, 0.24f, 0.7f)), (0.6f, new Color(0.35f, 0.35f, 0.37f, 0.45f)), (1f, new Color(0.5f, 0.5f, 0.52f, 0f)));
            _gradien["uap"] = Gradien((0f, new Color(0.95f, 0.95f, 0.95f, 0.55f)), (1f, new Color(1f, 1f, 1f, 0f)));
            _gradien["api"] = Gradien((0f, new Color(1f, 0.9f, 0.4f, 1f)), (0.4f, new Color(1f, 0.45f, 0.1f, 0.9f)), (1f, new Color(0.3f, 0.1f, 0.05f, 0f)));
            _gradien["serpih"] = Gradien((0f, new Color(0.35f, 0.3f, 0.25f, 1f)), (1f, new Color(0.3f, 0.25f, 0.2f, 0f)));
            _gradien["kilat"] = Gradien((0f, new Color(1f, 0.95f, 0.6f, 1f)), (1f, new Color(1f, 0.5f, 0.1f, 0f)));
        }

        public Gradient Gradien(string nama) => _gradien[nama];

        /// <summary>Tekstur radial putih ke transparan 64x64 (GradientTexture2D FILL_RADIAL dari tengah ke tepi).</summary>
        private static Texture2D TeksturBulat()
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "Efek_Bulat", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n - 0.5f, dy = (y + 0.5f) / n - 0.5f;
                    float a = 1f - Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / 0.5f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                }
            }
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        private static Gradient Gradien(params (float t, Color c)[] titik)
        {
            var g = new Gradient();
            var w = new GradientColorKey[titik.Length];
            var a = new GradientAlphaKey[titik.Length];
            for (int i = 0; i < titik.Length; i++)
            {
                w[i] = new GradientColorKey(new Color(titik[i].c.r, titik[i].c.g, titik[i].c.b), titik[i].t);
                a[i] = new GradientAlphaKey(titik[i].c.a, titik[i].t);
            }
            g.SetKeys(w, a);
            return g;
        }

        // ------------------------------------------------------------------ pemancar

        /// <summary>
        /// Pemancar baru (padanan _buat_pemancar): belum menyala. Kembalian sengaja dibiarkan berhenti dan bersih;
        /// pemanggil mengatur sisanya lewat <see cref="Atur"/> lalu <c>Play()</c>.
        /// </summary>
        public ParticleSystem BuatPemancar(string jenis, int jumlah, float umur, Transform induk = null)
        {
            var go = new GameObject("Pemancar_" + jenis);
            go.transform.SetParent(induk != null ? induk : _akar, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Kabut;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.maxParticleSize = 10f;
            var main = ps.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startColor = Color.white;
            main.scalingMode = ParticleSystemScalingMode.Local;
            Atur(ps, new Konf { Jenis = jenis, Jumlah = jumlah, Umur = umur, Sekali = false });
            return ps;
        }

        /// <summary>Parameter pemancar, nama dan arti sama dengan properti CPUParticles3D Godot yang dipakai tampilan.gd.</summary>
        public struct Konf
        {
            public string Jenis;
            public int Jumlah;
            public float Umur;
            public bool Sekali;
            public float KecMin, KecMaks;
            public Vector3 Gravitasi;
            public float SkalaMin, SkalaMaks;
            public bool Tumbuh;
            /// <summary>Setengah sudut kerucut sebar di sekitar atas (derajat). 180 = ke segala arah.</summary>
            public float Sebar;
            public float RadiusEmisi;
            public bool Meledak;
        }

        /// <summary>Terapkan konfigurasi. Sistem harus berhenti (duration tak bisa diubah saat jalan).</summary>
        public void Atur(ParticleSystem ps, Konf k)
        {
            if (ps.isPlaying || ps.particleCount > 0) ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = !k.Sekali;
            main.duration = Mathf.Max(0.05f, k.Umur);
            main.startLifetime = k.Umur;
            main.startSpeed = new ParticleSystem.MinMaxCurve(k.KecMin, Mathf.Max(k.KecMin, k.KecMaks));
            main.startSize = new ParticleSystem.MinMaxCurve(k.SkalaMin > 0f ? k.SkalaMin : 1f, Mathf.Max(k.SkalaMin > 0f ? k.SkalaMin : 1f, k.SkalaMaks > 0f ? k.SkalaMaks : 1f));
            main.maxParticles = Mathf.Max(8, k.Jumlah * (k.Sekali ? 1 : 2) + 4);
            main.gravityModifier = 0f;
            var em = ps.emission;
            em.enabled = true;
            if (k.Sekali)
            {
                em.rateOverTime = 0f;
                em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Max(1, k.Jumlah)) });
            }
            else
            {
                em.SetBursts(Array.Empty<ParticleSystem.Burst>());
                em.rateOverTime = k.Jumlah / Mathf.Max(0.05f, k.Umur);
            }
            var sh = ps.shape;
            sh.enabled = true;
            sh.rotation = new Vector3(-90f, 0f, 0f);
            sh.radiusThickness = 1f;
            if (k.Sebar >= 170f)
            {
                sh.shapeType = ParticleSystemShapeType.Sphere;
                sh.rotation = Vector3.zero;
                sh.radius = Mathf.Max(0.01f, k.RadiusEmisi);
            }
            else if (k.Sebar >= 90f)
            {
                sh.shapeType = ParticleSystemShapeType.Hemisphere;
                sh.radius = Mathf.Max(0.01f, k.RadiusEmisi);
            }
            else
            {
                sh.shapeType = ParticleSystemShapeType.Cone;
                sh.angle = Mathf.Max(0.1f, k.Sebar);
                sh.radius = Mathf.Max(0.01f, k.RadiusEmisi);
            }
            var gaya = ps.forceOverLifetime;
            gaya.enabled = k.Gravitasi != Vector3.zero;
            gaya.space = ParticleSystemSimulationSpace.World;
            gaya.x = k.Gravitasi.x;
            gaya.y = k.Gravitasi.y;
            gaya.z = k.Gravitasi.z;
            var warna = ps.colorOverLifetime;
            warna.enabled = true;
            warna.color = new ParticleSystem.MinMaxGradient(_gradien[k.Jenis]);
            var ukuran = ps.sizeOverLifetime;
            ukuran.enabled = true;
            ukuran.size = new ParticleSystem.MinMaxCurve(1f, k.Tumbuh ? _tumbuh : _susut);
        }

        // ------------------------------------------------------------------ letusan

        /// <summary>Letusan sekali pakai dari kumpulan pemancar yang dipakai ulang (padanan _letus).</summary>
        public void Letus(Vector3 titik, string jenis, int jumlah, float skala = 1f)
        {
            ParticleSystem p = null;
            for (int i = 0; i < _kolam.Count; i++)
            {
                if (_kolam[i] != null && !_kolam[i].isEmitting)
                {
                    p = _kolam[i];
                    break;
                }
            }
            if (p == null)
            {
                if (_kolam.Count >= BatasPartikel) return;
                p = BuatPemancar("debu", 8, 1f);
                // Bawaan Automatic menjeda sistem tak-berulang yang di luar layar sampai terlihat lagi: slot kolam akan tersangkut
                // "memancar" selamanya bila letusan terjadi di luar kamera. Letusan pendek, jadi simulasi terus murah.
                var utama = p.main;
                utama.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
                _kolam.Add(p);
            }
            var k = new Konf { Jenis = jenis, Jumlah = jumlah, Sekali = true, Sebar = 70f, RadiusEmisi = 0.2f * skala };
            switch (jenis)
            {
                case "darah":
                    k.Umur = 0.6f; k.KecMin = 2f; k.KecMaks = 4f; k.Gravitasi = new Vector3(0, -9, 0);
                    k.SkalaMin = 0.12f; k.SkalaMaks = 0.22f; k.Tumbuh = false;
                    break;
                case "debu":
                    k.Umur = 1.8f; k.KecMin = 0.6f * skala; k.KecMaks = 2.2f * skala; k.Gravitasi = new Vector3(0, 0.3f, 0);
                    k.SkalaMin = 0.8f * skala; k.SkalaMaks = 1.8f * skala; k.Tumbuh = true; k.Sebar = 100f;
                    break;
                case "asap":
                    k.Umur = 2.4f; k.KecMin = 0.5f; k.KecMaks = 1.6f; k.Gravitasi = new Vector3(0.2f, 1f, 0);
                    k.SkalaMin = 0.8f * skala; k.SkalaMaks = 1.6f * skala; k.Tumbuh = true; k.Sebar = 40f;
                    break;
                case "api":
                    k.Umur = 1f; k.KecMin = 1f * skala; k.KecMaks = 3f * skala; k.Gravitasi = new Vector3(0, 1.5f, 0);
                    k.SkalaMin = 0.7f * skala; k.SkalaMaks = 1.4f * skala; k.Tumbuh = false; k.Sebar = 90f;
                    break;
                case "serpih":
                    k.Umur = 0.9f; k.KecMin = 3f * skala; k.KecMaks = 7f * skala; k.Gravitasi = new Vector3(0, -14, 0);
                    k.SkalaMin = 0.12f; k.SkalaMaks = 0.3f; k.Tumbuh = false; k.Sebar = 80f;
                    break;
                case "kilat":
                    k.Umur = 0.16f; k.KecMin = 0.5f; k.KecMaks = 2.5f * skala; k.Gravitasi = Vector3.zero;
                    k.SkalaMin = 0.3f * skala; k.SkalaMaks = 0.7f * skala; k.Tumbuh = false; k.Sebar = 180f;
                    break;
                default:
                    return;
            }
            Atur(p, k);
            p.transform.position = titik;
            p.Play();
        }

        /// <summary>Jumlah pemancar letusan yang masih memancar (padanan ada_partikel_aktif).</summary>
        public int Aktif()
        {
            int n = 0;
            for (int i = 0; i < _kolam.Count; i++) if (_kolam[i] != null && _kolam[i].isEmitting) n++;
            return n;
        }

        public int UkuranKolam => _kolam.Count;

        // ------------------------------------------------------------------ mesh efek (nuklir)

        /// <summary>Bahan transparan tanpa cahaya untuk mesh efek; satu per efek supaya alfa bisa dipudarkan (properti _Color).</summary>
        public Material BahanMeshEfek(string nama)
        {
            var m = new Material(_shaderEfek) { name = "Efek_" + nama };
            m.SetColor("_Color", Color.white);
            return m;
        }

        /// <summary>Lepas semua bahan dan tekstur milik efek (saat modul keluar).</summary>
        public void Bersihkan()
        {
            foreach (var o in _milik)
                if (o != null) UnityEngine.Object.Destroy(o);
            _milik.Clear();
            _kolam.Clear();
        }
    }
}
