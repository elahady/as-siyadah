using System.Collections;
using System.Collections.Generic;
using AsSiyadah.Inti;
using UnityEngine;
using UnityEngine.Rendering;

namespace AsSiyadah.Peradaban
{
    /// <summary>
    /// Bentuk dan efek sementara milik modul peradaban (tugu landmark, cincin peringatan nuklir, bola api, nama Roziq).
    /// Murni tampilan: logika tidak bergantung padanya; agent tampilan boleh menggantinya.
    /// </summary>
    public static class EfekPeradaban
    {
        private static readonly Dictionary<string, Mesh> _mesh = new Dictionary<string, Mesh>();
        private static Material _bahanTembus;
        private static readonly MaterialPropertyBlock _blok = new MaterialPropertyBlock();
        private static readonly int _idWarna = Shader.PropertyToID("_BaseColor");
        private static readonly int _idWarnaLama = Shader.PropertyToID("_Color");

        /// <summary>Kerucut terpancung (silinder meruncing) tinggi 1, berpusat di asal; jari-jari atas dan bawah dalam meter (skala XZ 1).</summary>
        public static Mesh Terpancung(float jariAtas, float jariBawah, int segmen = 16)
        {
            string kunci = $"terpancung{Mathf.RoundToInt(jariAtas * 1000f)}_{Mathf.RoundToInt(jariBawah * 1000f)}_{segmen}";
            if (_mesh.TryGetValue(kunci, out var m) && m != null) return m;
            m = new Mesh { name = kunci };
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i < segmen; i++)
            {
                float a0 = 2f * Mathf.PI * i / segmen, a1 = 2f * Mathf.PI * (i + 1) / segmen;
                var b0 = new Vector3(Mathf.Sin(a0) * jariBawah, -0.5f, Mathf.Cos(a0) * jariBawah);
                var b1 = new Vector3(Mathf.Sin(a1) * jariBawah, -0.5f, Mathf.Cos(a1) * jariBawah);
                var a0v = new Vector3(Mathf.Sin(a0) * jariAtas, 0.5f, Mathf.Cos(a0) * jariAtas);
                var a1v = new Vector3(Mathf.Sin(a1) * jariAtas, 0.5f, Mathf.Cos(a1) * jariAtas);
                var keluar = new Vector3(Mathf.Sin((a0 + a1) * 0.5f), 0f, Mathf.Cos((a0 + a1) * 0.5f));
                Segitiga(v, n, t, b0, b1, a1v, keluar);
                Segitiga(v, n, t, b0, a1v, a0v, keluar);
                Segitiga(v, n, t, new Vector3(0, 0.5f, 0), a0v, a1v, Vector3.up);
                Segitiga(v, n, t, new Vector3(0, -0.5f, 0), b0, b1, Vector3.down);
            }
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            _mesh[kunci] = m;
            return m;
        }

        private static void Segitiga(List<Vector3> v, List<Vector3> n, List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 keluar)
        {
            var normal = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(normal, keluar) < 0f) { var x = b; b = c; c = x; normal = -normal; }
            if (normal.sqrMagnitude < 1e-12f) return;
            normal.Normalize();
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c);
            n.Add(normal); n.Add(normal); n.Add(normal);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        /// <summary>Cincin datar di bidang XZ dari jari-jari dalam ke luar, terlihat dari atas dan bawah.</summary>
        public static Mesh CincinLebar(float dalam, float luar)
        {
            string kunci = $"cincinlebar{Mathf.RoundToInt(dalam * 100f)}_{Mathf.RoundToInt(luar * 100f)}";
            if (_mesh.TryGetValue(kunci, out var m) && m != null) return m;
            const int Segmen = 48;
            m = new Mesh { name = kunci };
            var v = new Vector3[Segmen * 2];
            var n = new Vector3[Segmen * 2];
            var t = new int[Segmen * 12];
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

        /// <summary>Bahan tanpa cahaya bersama yang tembus pandang (URP Unlit, mode transparan).</summary>
        public static Material BahanTembus
        {
            get
            {
                if (_bahanTembus != null) return _bahanTembus;
                var sh = Shader.Find("Universal Render Pipeline/Unlit");
                if (sh == null) sh = Shader.Find("Sprites/Default");
                var m = new Material(sh) { name = "AsSiyadah_EfekTembus" };
                if (m.HasProperty("_Surface"))
                {
                    m.SetFloat("_Surface", 1f);
                    m.SetFloat("_Blend", 0f);
                    m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                    m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                    m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                    m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                    m.SetFloat("_ZWrite", 0f);
                    m.SetFloat("_Cull", 0f);
                    m.SetOverrideTag("RenderType", "Transparent");
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.renderQueue = (int)RenderQueue.Transparent;
                }
                _bahanTembus = m;
                return m;
            }
        }

        /// <summary>Anak bermesh dengan bahan tembus pandang (tanpa collider, tanpa bayangan).</summary>
        public static GameObject Tambah(Transform induk, Mesh mesh, Vector3 posisi, Vector3 skala, Color warna, string nama)
        {
            var go = new GameObject(nama);
            go.transform.SetParent(induk, false);
            go.transform.position = posisi;
            go.transform.localScale = skala;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = BahanTembus;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            Warnai(mr, warna);
            return go;
        }

        public static void Warnai(Renderer r, Color warna)
        {
            r.GetPropertyBlock(_blok);
            _blok.SetColor(_idWarna, warna);
            _blok.SetColor(_idWarnaLama, warna);
            r.SetPropertyBlock(_blok);
        }

        /// <summary>Tugu emas di landmark (Godot: silinder atas 0,15, bawah 0,45, tinggi 6), ikut "tumbuh" bersama badan bangunan.</summary>
        public static void HiasLandmark(Bangunan b)
        {
            var badan = b.transform.Find("Badan");
            var induk = badan != null ? badan : b.transform;
            Primitif.Tambah(induk, Terpancung(0.15f, 0.45f), new Vector3(b.Ukuran * 0.42f, 3f, b.Ukuran * 0.42f),
                new Vector3(1f, 6f, 1f), new Color(0.95f, 0.8f, 0.25f), "Tugu");
        }

        /// <summary>Bola api yang membesar lalu memudar (Godot: skala ke radius 0,6 detik, lalu alfa ke 0 selama 0,8 detik).</summary>
        public static IEnumerator AnimasiApi(GameObject api, float radius)
        {
            var mr = api.GetComponent<MeshRenderer>();
            float t = 0f;
            Vector3 awal = api.transform.localScale;
            Vector3 akhir = Vector3.one * radius * 2f;   // bola Unity berdiameter 1; Godot berjari-jari 1
            while (t < 0.6f)
            {
                t += Time.deltaTime;
                if (api == null) yield break;
                api.transform.localScale = Vector3.Lerp(awal, akhir, Mathf.Clamp01(t / 0.6f));
                yield return null;
            }
            t = 0f;
            while (t < 0.8f)
            {
                t += Time.deltaTime;
                if (api == null) yield break;
                Warnai(mr, new Color(1f, 0.7f, 0.2f, 0.85f * (1f - Mathf.Clamp01(t / 0.8f))));
                yield return null;
            }
            if (api != null) Object.Destroy(api);
        }

        /// <summary>
        /// Papan nama yang selalu menghadap kamera dan mengikuti <paramref name="ikuti"/> (nama pahlawan), dihancurkan bersama
        /// yang diikutinya. Sengaja BUKAN anak unit: modul tampilan membuang anak unit yang punya MeshRenderer saat memasang
        /// model (BuangBentukLama), dan uji tampilan memeriksa semua mesh di bawah unit hanya berasal dari model baru.
        /// </summary>
        public static GameObject PapanNama(Transform induk, Transform ikuti, string teks, Color warna, float tinggi, System.Func<Camera> kamera)
        {
            var go = new GameObject("NamaPahlawan");
            go.transform.SetParent(induk, false);
            go.transform.position = ikuti.position + new Vector3(0, tinggi, 0);
            var tm = go.AddComponent<TextMesh>();
            tm.text = teks;
            tm.font = UiBantu.FontBawaan;
            tm.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
            tm.fontSize = 64;
            tm.characterSize = 0.06f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = warna;
            var p = go.AddComponent<PapanMenghadapKamera>();
            p.Kamera = kamera;
            p.Ikuti = ikuti;
            p.Tinggi = tinggi;
            return go;
        }
    }

    /// <summary>Memutar objek agar menghadap kamera (padanan billboard Label3D) dan mengikuti sebuah transform; lenyap bila yang diikuti lenyap.</summary>
    public sealed class PapanMenghadapKamera : MonoBehaviour
    {
        public System.Func<Camera> Kamera;
        public Transform Ikuti;
        public float Tinggi;

        private void LateUpdate()
        {
            if (Ikuti == null)
            {
                Destroy(gameObject);
                return;
            }
            transform.position = Ikuti.position + new Vector3(0, Tinggi, 0);
            var k = Kamera != null ? Kamera() : null;
            if (k == null) k = Camera.main;
            if (k != null) transform.rotation = k.transform.rotation;
        }
    }
}