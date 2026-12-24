using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Bentuk dan bahan sementara dari primitif (kapsul, kubus, bidang, kerucut, cincin) supaya semuanya terlihat.
    /// Agent tampilan menggantinya dengan model sungguhan; pemanggil lain tidak perlu menyentuh ini.
    /// Tanpa collider (pemilihan memakai proyeksi layar dan bidang tanah, bukan raycast fisika).
    /// Mesh dibagi (satu per bentuk); warna lewat MaterialPropertyBlock di atas satu bahan bersama.
    /// </summary>
    public static class Primitif
    {
        private static readonly Dictionary<string, Mesh> _mesh = new Dictionary<string, Mesh>();
        private static Material _lit;
        private static Material _tanpaCahaya;
        private static readonly int _idWarna = Shader.PropertyToID("_BaseColor");
        private static readonly int _idWarnaLama = Shader.PropertyToID("_Color");
        private static readonly MaterialPropertyBlock _blok = new MaterialPropertyBlock();

        /// <summary>Kubus 1x1x1 berpusat di asal.</summary>
        public static Mesh Kubus => Bawaan(PrimitiveType.Cube);
        /// <summary>Bola diameter 1.</summary>
        public static Mesh Bola => Bawaan(PrimitiveType.Sphere);
        /// <summary>Kapsul tinggi 2, jari-jari 0,5 (skala Y 1 = 2 m).</summary>
        public static Mesh Kapsul => Bawaan(PrimitiveType.Capsule);
        /// <summary>Silinder tinggi 2, jari-jari 0,5.</summary>
        public static Mesh Silinder => Bawaan(PrimitiveType.Cylinder);
        /// <summary>Bidang 10x10 (skala 1 = 10 m) menghadap atas.</summary>
        public static Mesh Bidang => Bawaan(PrimitiveType.Plane);

        private static Mesh Bawaan(PrimitiveType jenis)
        {
            string kunci = jenis.ToString();
            if (_mesh.TryGetValue(kunci, out var m) && m != null) return m;
            var sementara = GameObject.CreatePrimitive(jenis);
            m = sementara.GetComponent<MeshFilter>().sharedMesh;
            if (Application.isPlaying) Object.Destroy(sementara); else Object.DestroyImmediate(sementara);
            _mesh[kunci] = m;
            return m;
        }

        /// <summary>Kerucut tinggi 1, jari-jari alas 1, titik puncak di y = 0,5 (pusat di tengah tinggi). segmen 4 dengan putar 45 derajat = limas.</summary>
        public static Mesh Kerucut(int segmen)
        {
            string kunci = "kerucut" + segmen;
            if (_mesh.TryGetValue(kunci, out var m) && m != null) return m;
            m = new Mesh { name = kunci };
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            var puncak = new Vector3(0, 0.5f, 0);
            var pusat = new Vector3(0, -0.5f, 0);
            for (int i = 0; i < segmen; i++)
            {
                float a0 = 2f * Mathf.PI * i / segmen;
                float a1 = 2f * Mathf.PI * (i + 1) / segmen;
                var p0 = new Vector3(Mathf.Sin(a0), -0.5f, Mathf.Cos(a0));
                var p1 = new Vector3(Mathf.Sin(a1), -0.5f, Mathf.Cos(a1));
                SegitigaRata(v, n, t, p0, p1, puncak, (p0 + p1) * 0.5f + Vector3.up * 0.25f);  // sisi, menghadap keluar
                SegitigaRata(v, n, t, pusat, p0, p1, Vector3.down);                           // alas
            }
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            _mesh[kunci] = m;
            return m;
        }


        /// <summary>Segitiga bersisi rata; urutan titik dibalik bila perlu agar muka depan (searah jarum jam di Unity) menghadap "keluar".</summary>
        private static void SegitigaRata(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 keluar)
        {
            var normal = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(normal, keluar) < 0f) { var x = b; b = c; c = x; normal = -normal; }
            normal.Normalize();
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            n.Add(normal); n.Add(normal); n.Add(normal);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        /// <summary>Cincin datar di bidang XZ (padanan TorusMesh pilihan): jari-jari dalam jari, tebal 0,15.</summary>
        public static Mesh Cincin(float jari)
        {
            string kunci = "cincin" + Mathf.RoundToInt(jari * 100f);
            if (_mesh.TryGetValue(kunci, out var m) && m != null) return m;
            const int Segmen = 32;
            float dalam = jari, luar = jari + 0.15f;
            m = new Mesh { name = kunci };
            var v = new Vector3[Segmen * 2];
            var n = new Vector3[Segmen * 2];
            var t = new int[Segmen * 6 * 2];
            for (int i = 0; i < Segmen; i++)
            {
                float a = 2f * Mathf.PI * i / Segmen;
                float s = Mathf.Sin(a), c = Mathf.Cos(a);
                v[i * 2] = new Vector3(s * dalam, 0, c * dalam);
                v[i * 2 + 1] = new Vector3(s * luar, 0, c * luar);
                n[i * 2] = n[i * 2 + 1] = Vector3.up;
            }
            int k = 0;
            for (int i = 0; i < Segmen; i++)
            {
                int a0 = i * 2, a1 = i * 2 + 1, b0 = ((i + 1) % Segmen) * 2, b1 = b0 + 1;
                // Dua sisi supaya terlihat dari atas dan bawah.
                t[k++] = a0; t[k++] = b0; t[k++] = a1;
                t[k++] = a1; t[k++] = b0; t[k++] = b1;
                t[k++] = a0; t[k++] = a1; t[k++] = b0;
                t[k++] = a1; t[k++] = b1; t[k++] = b0;
            }
            m.vertices = v;
            m.normals = n;
            m.triangles = t;
            m.RecalculateBounds();
            _mesh[kunci] = m;
            return m;
        }

        /// <summary>Bahan bersama bercahaya (URP Lit) memakai bahan bawaan pipeline supaya shader pasti ikut build.</summary>
        public static Material BahanLit
        {
            get
            {
                if (_lit == null) _lit = BuatBahan(false);
                return _lit;
            }
        }

        public static Material BahanTanpaCahaya
        {
            get
            {
                if (_tanpaCahaya == null) _tanpaCahaya = BuatBahan(true);
                return _tanpaCahaya;
            }
        }

        private static Material BuatBahan(bool tanpaCahaya)
        {
            Shader sh = null;
            var rp = GraphicsSettings.currentRenderPipeline;
            if (!tanpaCahaya && rp != null && rp.defaultMaterial != null) sh = rp.defaultMaterial.shader;
            if (sh == null) sh = Shader.Find(tanpaCahaya ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            if (sh == null && rp != null && rp.defaultMaterial != null) sh = rp.defaultMaterial.shader;
            if (sh == null) sh = Shader.Find("Standard");
            var b = new Material(sh) { name = tanpaCahaya ? "AsSiyadah_TanpaCahaya" : "AsSiyadah_Lit" };
            b.enableInstancing = true;
            if (b.HasProperty("_Smoothness")) b.SetFloat("_Smoothness", 0.1f);
            if (b.HasProperty("_Metallic")) b.SetFloat("_Metallic", 0f);
            return b;
        }

        public static void Warnai(Renderer r, Color warna)
        {
            r.GetPropertyBlock(_blok);
            _blok.SetColor(_idWarna, warna);
            _blok.SetColor(_idWarnaLama, warna);
            r.SetPropertyBlock(_blok);
        }

        /// <summary>Buat anak bermesh tanpa collider. posisi/skala lokal terhadap induk.</summary>
        public static GameObject Tambah(Transform induk, Mesh mesh, Vector3 posisi, Vector3 skala, Color warna,
            string nama = "Bentuk", bool tanpaCahaya = false, bool bayangan = true)
        {
            var go = new GameObject(nama);
            go.transform.SetParent(induk, false);
            go.transform.localPosition = posisi;
            go.transform.localScale = skala;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = tanpaCahaya ? BahanTanpaCahaya : BahanLit;
            mr.shadowCastingMode = bayangan ? ShadowCastingMode.On : ShadowCastingMode.Off;
            Warnai(mr, warna);
            return go;
        }
    }
}
