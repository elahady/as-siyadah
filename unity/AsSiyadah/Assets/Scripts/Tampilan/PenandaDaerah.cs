using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using AsSiyadah.Model;
using UnityEngine;
using UnityEngine.Rendering;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Penanda 38 daerah di dunia saat kamera jauh (paket G): daerah yang tidur tidak punya bangunan sama sekali, dan bangunan AI jauh
    /// tidak digambar, jadi tanpa penanda peta penuh tampak kosong. Tiap daerah punya satu "pin" (layang-layang berwarna) yang selalu
    /// menghadap kamera, berujung di pusat daerah; ukurannya mengikuti jarak supaya di layar tetap ±25 piksel. Muncul bertahap antara
    /// <see cref="MulaiTampak"/> dan <see cref="PenuhTampak"/> meter dari kamera dan hilang di dekat. Warna sama dengan minimap:
    /// milik pemain biru, bos disegel abu, lawan merah menurut tingkat. Tanpa alokasi per bingkai.
    /// </summary>
    public sealed class PenandaDaerah : MonoBehaviour
    {
        public const float MulaiTampak = 220f;
        public const float PenuhTampak = 320f;
        /// <summary>Tinggi pin = jarak kamera x ini (±25 piksel pada layar 900 piksel, fov 50).</summary>
        public const float SkalaLayar = 0.019f;
        public const float TinggiPin = 1.35f;

        private sealed class Pin
        {
            public string Kunci;
            public int Tingkat;
            public Vector3 Pusat;
            public Transform Tf;
            public MeshRenderer Renderer;
            public MaterialPropertyBlock Blok;
            public float Besar = 1f;
        }

        private readonly List<Pin> _pin = new List<Pin>();
        private readonly Dictionary<string, Pin> _peta = new Dictionary<string, Pin>();
        private KameraRts _kamera;
        private Wilayah _wilayah;
        private static Mesh _mesh;
        private static readonly int IdTint = Shader.PropertyToID("_Tint");

        public static PenandaDaerah Pasang(Transform induk, KameraRts kamera, Wilayah wilayah)
        {
            var go = new GameObject("Penanda");
            go.transform.SetParent(induk, false);
            var p = go.AddComponent<PenandaDaerah>();
            p._kamera = kamera;
            p._wilayah = wilayah;
            p.Bangun();
            return p;
        }

        public int Jumlah => _pin.Count;

        /// <summary>Skala pin (0 = tak tampak) untuk jarak kamera tertentu; murni, untuk uji.</summary>
        public static float Ukuran(float jarak)
        {
            if (jarak <= MulaiTampak) return 0f;
            float t = Mathf.Clamp01((jarak - MulaiTampak) / (PenuhTampak - MulaiTampak));
            return Mathf.SmoothStep(0f, 1f, t) * jarak * SkalaLayar;
        }

        /// <summary>true bila pin daerah itu sedang tampak (aktif).</summary>
        public bool Tampak(string kunci) => _peta.TryGetValue(kunci, out var p) && p.Tf.gameObject.activeSelf;

        /// <summary>Warna pin daerah (tint) sekarang; Color.clear bila tak dikenal.</summary>
        public Color Warna(string kunci) => _peta.TryGetValue(kunci, out var p) ? WarnaUntuk(p) : Color.clear;

        private static Mesh BuatMesh()
        {
            // Layang-layang berujung di titik asal, menghadap -z (ke kamera setelah diputar mengikuti kamera). Luar gelap, dalam putih (diwarnai _Tint).
            var v = new List<Vector3>();
            var c = new List<Color>();
            var t = new List<int>();
            void Layang(float skala, float z, Color warna)
            {
                float ay = TinggiPin * 0.63f;   // lebar maksimum
                var bawah = new Vector3(0f, skala < 1f ? TinggiPin * 0.1f : 0f, z);
                var kiri = new Vector3(-0.5f * skala, ay, z);
                var atas = new Vector3(0f, TinggiPin * (skala < 1f ? 0.93f : 1f), z);
                var kanan = new Vector3(0.5f * skala, ay, z);
                int i = v.Count;
                v.Add(bawah); v.Add(kiri); v.Add(atas); v.Add(kanan);
                for (int k = 0; k < 4; k++) c.Add(warna);
                t.Add(i); t.Add(i + 1); t.Add(i + 2);
                t.Add(i); t.Add(i + 2); t.Add(i + 3);
            }
            Layang(1f, 0f, new Color(0.10f, 0.10f, 0.12f, 1f));
            Layang(0.68f, -0.01f, Color.white);
            var m = new Mesh { name = "PinDaerah", hideFlags = HideFlags.DontUnloadUnusedAsset };
            m.SetVertices(v);
            var n = new List<Vector3>();
            for (int i = 0; i < v.Count; i++) n.Add(Vector3.back);
            m.SetNormals(n);
            m.SetColors(c);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            var b = m.bounds;
            b.Expand(1f);
            m.bounds = b;
            return m;
        }

        private Color WarnaUntuk(Pin p)
        {
            if (_wilayah != null && _wilayah.Milik(p.Kunci)) return BahanMedan.WarnaMilikPemain;
            if (_wilayah != null && _wilayah.Terkunci(p.Kunci)) return BahanMedan.WarnaDaerahSegel;
            return BahanMedan.WarnaLawan(p.Tingkat);
        }

        private void Bangun()
        {
            if (_mesh == null) _mesh = BuatMesh();
            var bahan = Rakit.Bahan(Rakit.Cahaya);
            foreach (var k in GeometriPeta.Kunci)
            {
                var go = new GameObject("Pin_" + k);
                go.transform.SetParent(transform, false);
                var pusat = Medan.Pusat(k) + Vector3.up * 1.5f;
                go.transform.position = pusat;
                go.AddComponent<MeshFilter>().sharedMesh = _mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = bahan;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                var p = new Pin
                {
                    Kunci = k,
                    Tingkat = Data.Daerah.Ada(k) ? Data.Daerah[k].Tingkat : 1,
                    Pusat = pusat,
                    Tf = go.transform,
                    Renderer = mr,
                    Blok = new MaterialPropertyBlock(),
                    Besar = k == PenyambungDaerah.Bos ? 1.3f : 1f,
                };
                go.SetActive(false);
                _pin.Add(p);
                _peta[k] = p;
                TerapkanWarna(p);
            }
            if (_wilayah != null) _wilayah.DaerahDirebut += SaatDirebut;
        }

        private void OnDestroy()
        {
            if (_wilayah != null) _wilayah.DaerahDirebut -= SaatDirebut;
        }

        private void SaatDirebut(string kunci)
        {
            // Segel bos ikut berubah saat daerah mana pun direbut: perbarui semua warna (38 blok, jarang terjadi).
            for (int i = 0; i < _pin.Count; i++) TerapkanWarna(_pin[i]);
        }

        private void TerapkanWarna(Pin p)
        {
            p.Renderer.GetPropertyBlock(p.Blok);
            p.Blok.SetColor(IdTint, WarnaUntuk(p));
            p.Renderer.SetPropertyBlock(p.Blok);
        }

        private void LateUpdate()
        {
            var kam = _kamera != null ? _kamera.Kamera : null;
            if (kam == null) return;
            var tfKam = kam.transform;
            var posKam = tfKam.position;
            var putar = tfKam.rotation;
            for (int i = 0; i < _pin.Count; i++)
            {
                var p = _pin[i];
                float jarak = Vector3.Distance(posKam, p.Pusat);
                float u = Ukuran(jarak) * p.Besar;
                bool aktif = u > 0.001f;
                if (p.Tf.gameObject.activeSelf != aktif) p.Tf.gameObject.SetActive(aktif);
                if (!aktif) continue;
                p.Tf.SetPositionAndRotation(p.Pusat, putar);
                p.Tf.localScale = new Vector3(u, u, u);
            }
        }
    }
}
