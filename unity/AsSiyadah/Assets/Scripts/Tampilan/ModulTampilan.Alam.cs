using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Model;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AsSiyadah.Tampilan
{
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed partial class ModulTampilan
    {
        private sealed class DataSumber
        {
            public Transform Simpul;
            public float Awal;
        }

        private readonly Dictionary<int, DataSumber> _sumber = new Dictionary<int, DataSumber>();
        private readonly List<Mesh> _meshSendiri = new List<Mesh>();
        private readonly List<UnityEngine.Object> _bendaSendiri = new List<UnityEngine.Object>();
        private float _waktuSumber;

        /// <summary>Hidupkan tonemapping dan bloom (padanan tonemap filmic, exposure 0,8, glow di Godot). Dibaca saat Pasang.</summary>
        public static bool PascaOlah = true;

        /// <summary>Simpul "Alam" berisi tanah, gunung, tebing, pohon, dan hiasan (anak Peta).</summary>
        public Transform AkarAlam { get; private set; }

        private void LepasMesh()
        {
            foreach (var m in _meshSendiri) if (m != null) Destroy(m);
            _meshSendiri.Clear();
            foreach (var o in _bendaSendiri) if (o != null) Destroy(o);
            _bendaSendiri.Clear();
        }

        // ---------------------------------------------------------------- alam

        private GameObject BuatSimpul(string nama, Transform induk, Mesh mesh, Vector3 posisi, bool bayangan)
        {
            var go = new GameObject(nama);
            go.transform.SetParent(induk, false);
            go.transform.localPosition = posisi;
            var mr = Rakit.Pasang(go, mesh);
            mr.shadowCastingMode = bayangan ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        /// <summary>
        /// Titik sambung medan Jatim (KOSONG di P0): paket tampilan medan mengganti tanah/gunung/pohon arena dengan alam Jatim
        /// (tanah dan laut dibuat Peta). Visual Peta Jatim TIDAK dibuang di sini seperti pada arena.
        /// </summary>
        private void GantiAlamJatim()
        {
            if (_kamera != null && _kamera.Kamera != null) _kamera.Kamera.backgroundColor = new Color(0.72f, 0.83f, 0.93f);
            var peta = Dunia.Peta;
            if (peta == null || peta.Bentuk != ModeMedan.Jatim) return;
            // Paket G: selimut wilayah (tint dan garis batas tiap daerah) dan penanda daerah untuk kamera jauh. Tanah dan laut
            // sudah ber-shader sendiri sejak Peta.BuatTanahJatim (BahanMedan).
            var akar = new GameObject("AlamJatim").transform;
            akar.SetParent(peta.transform, false);
            _akarJatim = akar;
            AkarAlam = akar;
            _selimut = SelimutWilayah.Pasang(peta, Dunia.Wilayah, akar);
            _penanda = PenandaDaerah.Pasang(akar, _kamera, Dunia.Wilayah);
        }

        /// <summary>Selimut wilayah medan Jatim (null di arena atau bila belum terpasang); untuk uji.</summary>
        public SelimutWilayah Selimut => _selimut;

        /// <summary>Penanda daerah medan Jatim (null di arena); untuk uji.</summary>
        public PenandaDaerah Penanda => _penanda;

        private Transform _akarJatim;
        private SelimutWilayah _selimut;
        private PenandaDaerah _penanda;

        /// <summary>Kabut jarak ringan (eksponensial kuadrat) berwarna cakrawala: menyembunyikan tepi bidang laut dan menjauhkan latar.</summary>
        public const float KepekatanKabutJatim = 0.00022f;

        private static void AturKabutJatim()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = KepekatanKabutJatim;
            RenderSettings.fogColor = new Color(0.72f, 0.83f, 0.93f);
        }

        private void GantiAlam()
        {
            if (Dunia.Medan)
            {
                GantiAlamJatim();
                return;
            }
            var peta = Dunia.Peta;
            var pohon = new List<Vector2>();
            var batu = new List<Rect>();
            var visual = peta.transform.Find("Visual");
            if (visual != null)
            {
                // Sama dengan Godot: bentuk sederhana dibaca (kotak = batu, batang = pohon) lalu dibuang.
                for (int i = 0; i < visual.childCount; i++)
                {
                    var c = visual.GetChild(i);
                    if (c.name == "Batu")
                    {
                        var p = c.localPosition;
                        var s = c.localScale;
                        batu.Add(new Rect(p.x - s.x * 0.5f, p.z - s.z * 0.5f, s.x, s.z));
                    }
                    else if (c.name == "Batang")
                    {
                        pohon.Add(new Vector2(c.localPosition.x, c.localPosition.z));
                    }
                    c.gameObject.SetActive(false);
                    Destroy(c.gameObject);
                }
            }
            var akar = new GameObject("Alam").transform;
            akar.SetParent(peta.transform, false);
            AkarAlam = akar;

            BuatSimpul("Tanah", akar, ModelAlam.Tanah(), Vector3.zero, false);
            // Bidang tanah luar peta: mesh sudah membawa y = -0,26 (kotak tipis); digeser 0,1 supaya permukaannya di -0,06 seperti Godot.
            BuatSimpul("Luar", akar, ModelAlam.BidangLuar(), new Vector3(0f, 0.1f, 0f), false);
            for (int i = 0; i < 26; i++)   // pegunungan latar
            {
                float a = Mathf.PI * 2f * i / 26f + Mathf.Sin(i * 2.3f) * 0.08f;
                float jarak = 135f + (i % 4) * 22f;
                var g = BuatSimpul("Gunung" + i, akar, ModelAlam.Gunung(i % 7 + 1), new Vector3(Mathf.Sin(a) * jarak, -1f, Mathf.Cos(a) * jarak), false);
                g.transform.localRotation = Quaternion.Euler(0f, i * Mathf.Rad2Deg, 0f);
            }
            for (int i = 0; i < batu.Count; i++)
            {
                var mesh = ModelAlam.Tebing(batu[i], 100 + i);
                _meshSendiri.Add(mesh);
                var pusat = batu[i].center;
                BuatSimpul("Tebing" + i, akar, mesh, new Vector3(pusat.x, 0f, pusat.y), true);
            }
            SebarPohon(akar, pohon);
            SebarHiasan(akar);
            if (_kamera != null && _kamera.Kamera != null) _kamera.Kamera.backgroundColor = new Color(0.72f, 0.83f, 0.93f);
        }

        private void SebarPohon(Transform akar, List<Vector2> titik)
        {
            var acak = new AcakGodot(9);
            var kelompok = new List<Vector2>[] { new List<Vector2>(), new List<Vector2>(), new List<Vector2>() };
            foreach (var p in titik)
            {
                // kelompok[randi() % 3 if randf() < 0.85 else 1]: randf dievaluasi lebih dulu, randi hanya bila lolos.
                int v = acak.Randf() < 0.85f ? (int)(acak.Berikut() % 3u) : 1;
                kelompok[v].Add(p);
            }
            for (int v = 0; v < 3; v++)
            {
                if (kelompok[v].Count == 0) continue;
                var matriks = new List<Matrix4x4>(kelompok[v].Count);
                foreach (var p in kelompok[v])
                {
                    float skala = acak.RandfRange(0.85f, 1.3f);
                    float putar = acak.Randf() * Mathf.PI * 2f;
                    float tinggi = skala * acak.RandfRange(0.9f, 1.2f);
                    matriks.Add(Matrix4x4.TRS(new Vector3(p.x, 0f, p.y), Quaternion.Euler(0f, putar * Mathf.Rad2Deg, 0f), new Vector3(skala, tinggi, skala)));
                }
                var sumber = ModelAlam.Pohon(v);
                Gabung("Pohon" + v, akar, sumber, matriks, true);
            }
        }

        /// <summary>Rumput, bunga, dan batu kecil di tempat kosong: hanya hiasan, tidak punya hitbox.</summary>
        private void SebarHiasan(Transform akar)
        {
            var acak = new AcakGodot(21);
            var jenis = new (Mesh mesh, int jumlah, bool bayangan, string nama)[]
            {
                (ModelAlam.Rumput(), 520, false, "Rumput"),
                (ModelAlam.Bunga(new Color(0.95f, 0.9f, 0.3f)), 70, false, "BungaKuning"),
                (ModelAlam.Bunga(new Color(0.95f, 0.95f, 0.95f)), 70, false, "BungaPutih"),
                (ModelAlam.Bunga(new Color(0.85f, 0.35f, 0.6f)), 50, false, "BungaMerah"),
                (ModelAlam.BatuKecil(), 70, true, "BatuKecil"),
            };
            var rintangan = Dunia.Peta.Rintangan;
            foreach (var entri in jenis)
            {
                var titik = new List<Vector3>();
                int percobaan = 0;
                while (titik.Count < entri.jumlah && percobaan < 4000)
                {
                    percobaan++;
                    float x = acak.RandfRange(-47f, 47f);
                    float z = acak.RandfRange(-47f, 47f);
                    var p = new Vector2(x, z);
                    bool kena = false;
                    for (int i = 0; i < rintangan.Count; i++)
                    {
                        if (Geo.Tumbuh(rintangan[i], 0.4f).Contains(p))
                        {
                            kena = true;
                            break;
                        }
                    }
                    if (!kena) titik.Add(new Vector3(x, 0f, z));
                }
                var matriks = new List<Matrix4x4>(titik.Count);
                for (int i = 0; i < titik.Count; i++)
                {
                    float s = acak.RandfRange(0.7f, 1.4f);
                    float putar = acak.Randf() * Mathf.PI * 2f;
                    matriks.Add(Matrix4x4.TRS(titik[i], Quaternion.Euler(0f, putar * Mathf.Rad2Deg, 0f), Vector3.one * s));
                }
                Gabung(entri.nama, akar, entri.mesh, matriks, entri.bayangan);
            }
        }

        /// <summary>Menggabungkan banyak salinan satu mesh jadi satu mesh (pengganti MultiMesh Godot): satu panggilan gambar per jenis.</summary>
        private GameObject Gabung(string nama, Transform induk, Mesh sumber, List<Matrix4x4> matriks, bool bayangan)
        {
            var v = sumber.vertices;
            var n = sumber.normals;
            var c = sumber.colors;
            int sub = sumber.subMeshCount;
            var segitiga = new int[sub][];
            for (int s = 0; s < sub; s++) segitiga[s] = sumber.GetTriangles(s);
            int total = v.Length * matriks.Count;
            var V = new List<Vector3>(total);
            var N = new List<Vector3>(total);
            var C = new List<Color>(total);
            var T = new List<int>[sub];
            for (int s = 0; s < sub; s++) T[s] = new List<int>(segitiga[s].Length * matriks.Count);
            foreach (var m in matriks)
            {
                var mn = m.inverse.transpose;
                int dasar = V.Count;
                for (int i = 0; i < v.Length; i++)
                {
                    V.Add(m.MultiplyPoint3x4(v[i]));
                    N.Add(mn.MultiplyVector(n[i]).normalized);
                    C.Add(c.Length > i ? c[i] : Color.white);
                }
                for (int s = 0; s < sub; s++)
                    foreach (int t in segitiga[s]) T[s].Add(dasar + t);
            }
            var mesh = new Mesh { name = nama, hideFlags = HideFlags.DontUnloadUnusedAsset };
            if (V.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(V);
            mesh.SetNormals(N);
            mesh.SetColors(C);
            mesh.subMeshCount = sub;
            for (int s = 0; s < sub; s++) mesh.SetTriangles(T[s], s, false);
            mesh.RecalculateBounds();
            _meshSendiri.Add(mesh);
            var go = new GameObject(nama);
            go.transform.SetParent(induk, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = Rakit.BahanUntuk(sumber);
            mr.shadowCastingMode = bayangan ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        private void GantiLangit()
        {
            var shader = Shader.Find("AsSiyadah/LangitGradien");
            if (shader != null)
            {
                var bahan = new Material(shader) { name = "Langit" };
                bahan.SetColor("_Atas", new Color(0.22f, 0.46f, 0.82f));
                bahan.SetColor("_Cakrawala", new Color(0.72f, 0.83f, 0.93f));
                bahan.SetColor("_Bawah", new Color(0.35f, 0.45f, 0.3f));
                RenderSettings.skybox = bahan;
                _bendaSendiri.Add(bahan);
                if (_kamera != null && _kamera.Kamera != null) _kamera.Kamera.clearFlags = CameraClearFlags.Skybox;
            }
            // Cahaya sekitar dari langit (energi 0,4).
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.22f, 0.46f, 0.82f) * 0.8f;
            RenderSettings.ambientEquatorColor = new Color(0.72f, 0.83f, 0.93f) * 0.8f;
            RenderSettings.ambientGroundColor = new Color(0.35f, 0.45f, 0.3f) * 0.8f;
            RenderSettings.fog = false;
            if (Dunia.Medan) AturKabutJatim();
            var akar = Dunia.transform.parent;
            var lampu = akar != null ? akar.GetComponentInChildren<Light>() : FindAnyObjectByType<Light>();
            if (lampu != null && lampu.type == LightType.Directional)
            {
                lampu.color = new Color(1f, 0.95f, 0.85f);
                lampu.intensity = 1.2f;
                lampu.shadowStrength = 0.75f;
                RenderSettings.sun = lampu;
            }
            if (PascaOlah && _kamera != null && _kamera.Kamera != null) PasangPascaOlah();
        }

        private void PasangPascaOlah()
        {
            var data = _kamera.Kamera.GetUniversalAdditionalCameraData();
            if (data == null) return;
            data.renderPostProcessing = true;
            var go = new GameObject("PascaOlah");
            go.transform.SetParent(AkarEfek, false);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            var profil = ScriptableObject.CreateInstance<VolumeProfile>();
            _bendaSendiri.Add(profil);
            var tonemap = profil.Add<Tonemapping>();
            tonemap.mode.Override(TonemappingMode.Neutral);
            var bloom = profil.Add<Bloom>();
            bloom.threshold.Override(1.5f);
            bloom.intensity.Override(0.35f);
            var warna = profil.Add<ColorAdjustments>();
            warna.postExposure.Override(Mathf.Log(0.8f, 2f));
            volume.sharedProfile = profil;
        }

        // ---------------------------------------------------------------- sumber bahan

        private void HiasSumber()
        {
            foreach (var s in Dunia.DaftarSumber)
            {
                if (s == null || _sumber.ContainsKey(s.GetHashCode())) continue;
                for (int i = s.transform.childCount - 1; i >= 0; i--)
                {
                    var c = s.transform.GetChild(i);
                    if (c.GetComponent<MeshRenderer>() != null)
                    {
                        c.gameObject.SetActive(false);
                        Destroy(c.gameObject);
                    }
                }
                var m = ModelAlam.Buat("Model", ModelAlam.Sumber(s.Bahan));
                m.transform.SetParent(s.transform, false);
                var p = s.transform.position;
                float putar = Mathf.Repeat(p.x * 7.3f + p.z * 3.1f, Mathf.PI * 2f);
                m.transform.localRotation = Quaternion.Euler(0f, putar * Mathf.Rad2Deg, 0f);
                _sumber[s.GetHashCode()] = new DataSumber { Simpul = m.transform, Awal = Mathf.Max(1f, s.Isi) };
            }
        }


        private readonly List<int> _sumberMati = new List<int>();

        /// <summary>
        /// Buang entri <c>_sumber</c> yang modelnya sudah hancur (sumber habis dipanen atau daerahnya tidur: <c>PemeliharaSumber</c> menghancurkan
        /// GameObject-nya beserta simpul model). Tanpa ini kamus tumbuh tiap bangun-tidur daerah. Kembalian: jumlah entri yang dibuang.
        /// </summary>
        private int BersihkanSumber()
        {
            _sumberMati.Clear();
            foreach (var kv in _sumber)
                if (kv.Value.Simpul == null) _sumberMati.Add(kv.Key);
            for (int i = 0; i < _sumberMati.Count; i++) _sumber.Remove(_sumberMati[i]);
            return _sumberMati.Count;
        }

        private void SesuaikanSumber()
        {
            BersihkanSumber();
            HiasSumber();
            foreach (var s in Dunia.DaftarSumber)
            {
                if (s == null || !_sumber.TryGetValue(s.GetHashCode(), out var d)) continue;
                if (d.Simpul == null) continue;
                float sisa = Mathf.Clamp01(s.Isi / d.Awal);
                float k = Mathf.Lerp(0.55f, 1f, sisa);
                d.Simpul.localScale = new Vector3(k, k, k);
            }
        }

        /// <summary>Jumlah sumber bahan yang sudah bermodel (untuk uji).</summary>
        public int JumlahSumberBermodel => _sumber.Count;
    }
}
