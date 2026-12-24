using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace AsSiyadah.Model
{
    /// <summary>
    /// Perakit mesh low-poly dari kode (padanan skrip/modul/rakit.gd): bentuk dasar (kotak, silinder,
    /// bola, atap) digabung menjadi satu Mesh yang warnanya melekat di titik (vertex color).
    /// Semua bentuk bertumpu di "pos" (tengah alas), kecuali bola (tengah bola). Satuan meter.
    /// Koordinat sama dengan Godot (tidak ada konversi), kecuali bila CerminZ dinyalakan
    /// (dipakai model unit supaya menghadap +Z Unity).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class Rakit
    {
        public const int Biasa = 0;
        public const int Kilap = 1;
        public const int Cahaya = 2;

        const string NamaShader = "AsSiyadah/VertexColorLit";
        static readonly string[] NamaBahan = { "Model_Biasa", "Model_Kilap", "Model_Cahaya" };
        static Material[] _bahan;
        static readonly bool[] _dariAset = new bool[3];
        static readonly ConditionalWeakTable<Mesh, int[]> _modeMesh = new ConditionalWeakTable<Mesh, int[]>();

        /// <summary>Mode permukaan yang sedang dipakai: Biasa, Kilap (logam), atau Cahaya (menyala, tanpa pencahayaan).</summary>
        public int Mode = Biasa;
        /// <summary>Variasi kecerahan per sisi supaya kesan low-poly terlihat.</summary>
        public float Jitter = 0.05f;
        /// <summary>Bila benar, semua titik dicerminkan z menjadi -z (sebelum dihitung arah sisi luarnya).</summary>
        public bool CerminZ;

        readonly List<Vector3>[] _v = { new List<Vector3>(), new List<Vector3>(), new List<Vector3>() };
        readonly List<Vector3>[] _n = { new List<Vector3>(), new List<Vector3>(), new List<Vector3>() };
        readonly List<Color>[] _c = { new List<Color>(), new List<Color>(), new List<Color>() };
        readonly AcakGodot _acak;
        Matrix4x4 _xf = Matrix4x4.identity;

        public Rakit(long benih = 7)
        {
            _acak = new AcakGodot(benih);
        }

        // ------------------------------------------------------------ bahan dan mesh

        /// <summary>
        /// Bahan bersama tiap mode; warna datang dari titik. Dibaca dari Resources
        /// (Assets/Materials/Model/Resources/AsSiyadah) bila ada, kalau tidak dibuat saat jalan.
        /// </summary>
        public static Material Bahan(int mode)
        {
            if (_bahan == null)
                _bahan = new Material[3];
            if (_bahan[mode] == null)
            {
                var m = Resources.Load<Material>("AsSiyadah/" + NamaBahan[mode]);
                _dariAset[mode] = m != null;
                if (m == null)
                    m = BuatBahan(mode);
                _bahan[mode] = m;
            }
            return _bahan[mode];
        }

        /// <summary>Membuat material mode tertentu dengan setelan Godot (Biasa: kasar 0,9; Kilap: kasar 0,35 logam 0,7; Cahaya: tanpa pencahayaan).</summary>
        public static Material BuatBahan(int mode)
        {
            var shader = Shader.Find(NamaShader);
            var m = new Material(shader) { name = NamaBahan[mode], hideFlags = HideFlags.DontUnloadUnusedAsset };
            TerapkanSetelan(m, mode);
            return m;
        }

        public static void TerapkanSetelan(Material m, int mode)
        {
            m.SetColor("_Tint", Color.white);
            m.SetFloat("_Metallic", mode == Kilap ? 0.7f : 0f);
            m.SetFloat("_Smoothness", mode == Kilap ? 0.65f : 0.1f);
            m.SetFloat("_Unlit", mode == Cahaya ? 1f : 0f);
        }

        /// <summary>Lepas cache bahan (material runtime dihancurkan).</summary>
        public static void BersihkanBahan()
        {
            if (_bahan != null)
            {
                for (int i = 0; i < _bahan.Length; i++)
                {
                    if (_bahan[i] != null && !_dariAset[i])
                        DestroyAman(_bahan[i]);
                }
            }
            _bahan = null;
        }

        internal static void DestroyAman(UnityEngine.Object o)
        {
            if (o == null)
                return;
            if (Application.isPlaying)
                UnityEngine.Object.Destroy(o);
            else
                UnityEngine.Object.DestroyImmediate(o);
        }

        public bool Kosong()
        {
            return _v[Biasa].Count == 0 && _v[Kilap].Count == 0 && _v[Cahaya].Count == 0;
        }

        /// <summary>Jumlah titik mentah per mode (Biasa, Kilap, Cahaya).</summary>
        public int JumlahTitik(int mode)
        {
            return _v[mode].Count;
        }

        /// <summary>
        /// Mesh dengan satu submesh per mode yang terisi (urutan Biasa, Kilap, Cahaya), normal datar,
        /// warna titik, batas (bounds) dihitung. Pakai Pasang() atau BahanUntuk() untuk materialnya.
        /// </summary>
        public Mesh KeMesh(string nama = null)
        {
            var titik = new List<Vector3>();
            var normal = new List<Vector3>();
            var warna = new List<Color>();
            var submesh = new List<int[]>();
            var mode = new List<int>();
            for (int m = 0; m < 3; m++)
            {
                if (_v[m].Count == 0)
                    continue;
                int awal = titik.Count;
                titik.AddRange(_v[m]);
                normal.AddRange(_n[m]);
                warna.AddRange(_c[m]);
                var idx = new int[_v[m].Count];
                for (int i = 0; i < idx.Length; i++)
                    idx[i] = awal + i;
                submesh.Add(idx);
                mode.Add(m);
            }
            var mesh = new Mesh();
            // Cache statis memegang mesh ini; tanpa bendera ini pemuatan adegan (UnloadUnusedAssets) menghancurkannya.
            mesh.hideFlags = HideFlags.DontUnloadUnusedAsset;
            if (nama != null)
                mesh.name = nama;
            if (titik.Count > 65000)
                mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(titik);
            mesh.SetNormals(normal);
            mesh.SetColors(warna);
            mesh.subMeshCount = submesh.Count;
            for (int i = 0; i < submesh.Count; i++)
                mesh.SetTriangles(submesh[i], i, false);
            mesh.RecalculateBounds();
            _modeMesh.Remove(mesh);
            _modeMesh.Add(mesh, mode.ToArray());
            return mesh;
        }

        /// <summary>Mendaftarkan mode tiap submesh untuk mesh buatan lain (mis. tanah) supaya BahanUntuk/Pasang bekerja.</summary>
        internal static void Daftar(Mesh mesh, params int[] mode)
        {
            _modeMesh.Remove(mesh);
            _modeMesh.Add(mesh, mode);
        }

        /// <summary>Daftar bahan sesuai urutan submesh sebuah mesh buatan KeMesh().</summary>
        public static Material[] BahanUntuk(Mesh mesh)
        {
            if (mesh == null || !_modeMesh.TryGetValue(mesh, out var mode))
                return new Material[0];
            var hasil = new Material[mode.Length];
            for (int i = 0; i < mode.Length; i++)
                hasil[i] = Bahan(mode[i]);
            return hasil;
        }

        /// <summary>Menambahkan MeshFilter + MeshRenderer berisi mesh dan bahannya ke sebuah GameObject.</summary>
        public static MeshRenderer Pasang(GameObject go, Mesh mesh)
        {
            var mf = go.GetComponent<MeshFilter>();
            if (mf == null)
                mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr == null)
                mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = BahanUntuk(mesh);
            return mr;
        }

        // ------------------------------------------------------------ bentuk

        /// <summary>Kotak; pos = tengah alas. rot = sudut Euler (radian) urutan YXZ seperti Godot.</summary>
        public void Kotak(Vector3 pos, Vector3 ukuran, Color warna, Vector3 rot = default, bool tutup = true)
        {
            var b = Putaran(rot);
            KotakXf(Rangka(b, pos + b * new Vector3(0f, ukuran.y * 0.5f, 0f)), ukuran, warna, tutup);
        }

        /// <summary>Kotak yang titik tengahnya di titik asal transformasi.</summary>
        public void KotakXf(Matrix4x4 xf, Vector3 ukuran, Color warna, bool tutup = true)
        {
            _xf = xf;
            var s = ukuran * 0.5f;
            Padat(Persegi(s.x, s.z, -s.y), Persegi(s.x, s.z, s.y), warna, Vector3.zero, tutup, true);
        }

        /// <summary>Balok yang menyempit ke atas: limas (atas = 0), atap tumpang, atau sisi miring.</summary>
        public void Limas(Vector3 pos, Vector2 bawah, Vector2 atas, float tinggi, Color warna, Vector3 rot = default, Vector2 geser = default)
        {
            _xf = Rangka(Putaran(rot), pos);
            var a = Persegi(atas.x * 0.5f, atas.y * 0.5f, tinggi);
            for (int i = 0; i < a.Length; i++)
                a[i] += new Vector3(geser.x, 0f, geser.y);
            Padat(Persegi(bawah.x * 0.5f, bawah.y * 0.5f, 0f), a, warna, new Vector3(0f, tinggi * 0.5f, 0f), false, true);
        }

        /// <summary>Atap pelana: bubungan sejajar sumbu z.</summary>
        public void AtapPelana(Vector3 pos, float lebar, float panjang, float tinggi, Color warna, Vector3 rot = default)
        {
            _xf = Rangka(Putaran(rot), pos);
            float w = lebar * 0.5f;
            float p = panjang * 0.5f;
            var bawah = new[] { new Vector3(-w, 0f, -p), new Vector3(w, 0f, -p), new Vector3(w, 0f, p), new Vector3(-w, 0f, p) };
            var atas = new[] { new Vector3(0f, tinggi, -p), new Vector3(0f, tinggi, -p), new Vector3(0f, tinggi, p), new Vector3(0f, tinggi, p) };
            Padat(bawah, atas, warna, new Vector3(0f, tinggi * 0.35f, 0f), true, false);
        }

        /// <summary>Silinder atau kerucut terpancung (rAtas = 0: kerucut).</summary>
        public void Silinder(Vector3 pos, float rBawah, float rAtas, float tinggi, int seg, Color warna, Vector3 rot = default, bool tutup = true)
        {
            _xf = Rangka(Putaran(rot), pos);
            Padat(Bulat(rBawah, seg, 0f), Bulat(rAtas, seg, tinggi), warna, new Vector3(0f, tinggi * 0.5f, 0f), tutup, true);
        }

        /// <summary>Silinder dari titik a ke titik b (laras, cerobong miring, pipa).</summary>
        public void SilinderAntara(Vector3 a, Vector3 b, float rA, float rB, int seg, Color warna)
        {
            var arah = b - a;
            if (arah.magnitude < 0.001f)
                return;
            var y = arah.normalized;
            var x = Vector3.Cross(y, Mathf.Abs(y.x) < 0.9f ? Vector3.right : Vector3.up).normalized;
            var z = Vector3.Cross(x, y);
            _xf = Rangka(x, y, z, a);
            Padat(Bulat(rA, seg, 0f), Bulat(rB, seg, arah.magnitude), warna, new Vector3(0f, arah.magnitude * 0.5f, 0f), true, true);
        }

        /// <summary>Batang kotak dari a ke b (tiang miring, palang, tali).</summary>
        public void Batang(Vector3 a, Vector3 b, float tebal, Color warna)
        {
            var arah = b - a;
            if (arah.magnitude < 0.001f)
                return;
            var z = arah.normalized;
            var x = Vector3.Cross(z, Mathf.Abs(z.y) < 0.95f ? Vector3.up : Vector3.right).normalized;
            var y = Vector3.Cross(z, x);
            KotakXf(Rangka(x, y, z, (a + b) * 0.5f), new Vector3(tebal, tebal, arah.magnitude), warna);
        }

        /// <summary>Bola low-poly; skala membuatnya lonjong. pos = pusat bola.</summary>
        public void Bola(Vector3 pos, float jari, Color warna, int seg = 7, int cincin = 4, Vector3? skala = null, Vector3 rot = default)
        {
            _xf = Matrix4x4.TRS(pos, KuaternionEuler(rot), skala ?? Vector3.one);
            var gelang = new List<Vector3[]>();
            for (int k = 0; k <= cincin; k++)
            {
                float t = Mathf.PI * k / cincin;
                gelang.Add(Bulat(jari * Mathf.Sin(t), seg, -jari * Mathf.Cos(t), k * 0.5f));
            }
            for (int k = 0; k < cincin; k++)
                Padat(gelang[k], gelang[k + 1], warna, Vector3.zero, false, false);
        }

        /// <summary>Kubah: separuh atas bola.</summary>
        public void Kubah(Vector3 pos, float jari, Color warna, int seg = 8, int cincin = 3, Vector3? skala = null, Vector3 rot = default)
        {
            _xf = Matrix4x4.TRS(pos, KuaternionEuler(rot), skala ?? Vector3.one);
            var gelang = new List<Vector3[]>();
            for (int k = 0; k <= cincin; k++)
            {
                float t = Mathf.PI * 0.5f * k / cincin;
                gelang.Add(Bulat(jari * Mathf.Cos(t), seg, jari * Mathf.Sin(t)));
            }
            for (int k = 0; k < cincin; k++)
                Padat(gelang[k], gelang[k + 1], warna, new Vector3(0f, -jari * 0.3f, 0f), false, false);
        }

        /// <summary>Tabung yang pinggangnya menyempit (menara pendingin): r = [bawah, pinggang, atas].</summary>
        public void TabungPinggang(Vector3 pos, float[] r, float tinggi, int seg, Color warna)
        {
            const int bagian = 4;
            _xf = Rangka(Matrix4x4.identity, pos);
            var gelang = new List<Vector3[]>();
            for (int k = 0; k <= bagian; k++)
            {
                float t = (float)k / bagian;
                float jari;
                if (t < 0.5f)
                    jari = Mathf.LerpUnclamped(r[0], r[1], Mathf.Sin(t * Mathf.PI));
                else
                    jari = Mathf.LerpUnclamped(r[2], r[1], Mathf.Sin(t * Mathf.PI));
                gelang.Add(Bulat(jari, seg, tinggi * t, k * 0.5f));
            }
            for (int k = 0; k < bagian; k++)
                Padat(gelang[k], gelang[k + 1], warna, new Vector3(0f, tinggi * 0.5f, 0f), k == 0, false);
        }

        // ------------------------------------------------------------ dalam

        /// <summary>Euler YXZ Godot = Quaternion.Euler Unity (Y·X·Z); sudut dalam radian.</summary>
        static Quaternion KuaternionEuler(Vector3 rot)
        {
            return Quaternion.Euler(rot * Mathf.Rad2Deg);
        }

        static Quaternion Putaran(Vector3 rot)
        {
            return KuaternionEuler(rot);
        }

        static Matrix4x4 Rangka(Quaternion q, Vector3 pos)
        {
            return Matrix4x4.TRS(pos, q, Vector3.one);
        }

        static Matrix4x4 Rangka(Matrix4x4 basis, Vector3 pos)
        {
            basis.SetColumn(3, new Vector4(pos.x, pos.y, pos.z, 1f));
            return basis;
        }

        static Matrix4x4 Rangka(Vector3 x, Vector3 y, Vector3 z, Vector3 pos)
        {
            var m = Matrix4x4.identity;
            m.SetColumn(0, new Vector4(x.x, x.y, x.z, 0f));
            m.SetColumn(1, new Vector4(y.x, y.y, y.z, 0f));
            m.SetColumn(2, new Vector4(z.x, z.y, z.z, 0f));
            m.SetColumn(3, new Vector4(pos.x, pos.y, pos.z, 1f));
            return m;
        }

        static Vector3[] Persegi(float sx, float sz, float y)
        {
            return new[] { new Vector3(-sx, y, -sz), new Vector3(sx, y, -sz), new Vector3(sx, y, sz), new Vector3(-sx, y, sz) };
        }

        static Vector3[] Bulat(float jari, int seg, float y, float putar = 0f)
        {
            var hasil = new Vector3[seg];
            for (int i = 0; i < seg; i++)
            {
                float s = Mathf.PI * 2f * (i + putar * 0.5f) / seg;
                hasil[i] = new Vector3(Mathf.Sin(s) * jari, y, Mathf.Cos(s) * jari);
            }
            return hasil;
        }

        Vector3 KeDunia(Vector3 p)
        {
            var q = _xf.MultiplyPoint3x4(p);
            if (CerminZ)
                q.z = -q.z;
            return q;
        }

        void Padat(Vector3[] bawah, Vector3[] atas, Color warna, Vector3 pusat, bool tutupBawah, bool tutupAtas)
        {
            int n = bawah.Length;
            var b = new Vector3[n];
            var a = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                b[i] = KeDunia(bawah[i]);
                a[i] = KeDunia(atas[i]);
            }
            var p = KeDunia(pusat);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Segitiga(b[i], b[j], a[j], p, warna);
                Segitiga(b[i], a[j], a[i], p, warna);
            }
            if (tutupBawah)
            {
                for (int i = 1; i < n - 1; i++)
                    Segitiga(b[0], b[i], b[i + 1], p, warna);
            }
            if (tutupAtas)
            {
                for (int i = 1; i < n - 1; i++)
                    Segitiga(a[0], a[i], a[i + 1], p, warna);
            }
        }

        /// <summary>
        /// Satu segitiga; sisi luarnya ditentukan oleh titik pusat bentuk. Unity memakai urutan searah
        /// jarum jam untuk sisi depan, yaitu (b-a)x(c-a) menunjuk ke penonton, jadi urutan dipilih
        /// supaya hasil kali silang searah dengan sisi luar (kebalikan Godot, yang tangan kanan).
        /// </summary>
        void Segitiga(Vector3 a, Vector3 b, Vector3 c, Vector3 pusat, Color warna)
        {
            var k = Vector3.Cross(b - a, c - a);
            if (k.sqrMagnitude < 0.000001f)
                return;
            var luar = (a + b + c) / 3f - pusat;
            var n = k.normalized;
            if (Vector3.Dot(n, luar) < 0f)
                n = -n;
            if (Vector3.Dot(k, luar) < 0f)
            {
                var t = b;
                b = c;
                c = t;
            }
            float f = 1f + _acak.RandfRange(-Jitter, Jitter);
            var w = new Color(Mathf.Clamp01(warna.r * f), Mathf.Clamp01(warna.g * f), Mathf.Clamp01(warna.b * f), warna.a);
            var vm = _v[Mode];
            vm.Add(a);
            vm.Add(b);
            vm.Add(c);
            for (int i = 0; i < 3; i++)
            {
                _n[Mode].Add(n);
                _c[Mode].Add(w);
            }
        }
    }
}
