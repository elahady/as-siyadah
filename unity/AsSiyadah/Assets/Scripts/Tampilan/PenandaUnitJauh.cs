using System.Collections.Generic;
using AsSiyadah.Model;
using UnityEngine;
using UnityEngine.Rendering;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Titik berwarna pengganti unit AI yang jauh dari kamera (LOD jauh): satu mesh segi-delapan kecil digambar berinstans
    /// (<c>Graphics.RenderMeshInstanced</c>) per warna, maksimal 1023 per panggilan. Tanpa alokasi per bingkai sesudah larik terisi
    /// (larik dibesarkan sesuai kebutuhan). Dimiliki dan dipanggil <see cref="ModulTampilan"/> (bukan MonoBehaviour).
    /// </summary>
    public sealed class PenandaUnitJauh
    {
        private sealed class Kelompok
        {
            public Material Bahan;
            public Matrix4x4[] Isi = new Matrix4x4[64];
            public int Jumlah;
        }

        private readonly Dictionary<int, Kelompok> _kelompok = new Dictionary<int, Kelompok>();
        private readonly List<Kelompok> _urut = new List<Kelompok>();
        private Mesh _mesh;
        private int _total;

        /// <summary>Jumlah titik yang ditambahkan pada bingkai ini.</summary>
        public int Jumlah => _total;
        public int JumlahWarna => _kelompok.Count;

        public static Mesh BuatMesh()
        {
            // Segi-delapan (dua limas) tinggi 2, lebar 1: berdiri di tanah.
            var v = new[]
            {
                new Vector3(0, 0, 0), new Vector3(0.5f, 1, 0), new Vector3(0, 1, 0.5f), new Vector3(-0.5f, 1, 0), new Vector3(0, 1, -0.5f), new Vector3(0, 2, 0),
            };
            var t = new[] { 0, 2, 1, 0, 3, 2, 0, 4, 3, 0, 1, 4, 5, 1, 2, 5, 2, 3, 5, 3, 4, 5, 4, 1 };
            var c = new Color[v.Length];
            for (int i = 0; i < c.Length; i++) c[i] = Color.white;
            var n = new Vector3[v.Length];
            for (int i = 0; i < n.Length; i++) n[i] = (v[i] - new Vector3(0, 1, 0)).normalized;
            var m = new Mesh { name = "TitikUnitJauh", hideFlags = HideFlags.DontUnloadUnusedAsset };
            m.vertices = v;
            m.normals = n;
            m.colors = c;
            m.triangles = t;
            m.RecalculateBounds();
            return m;
        }

        public void Mulai()
        {
            for (int i = 0; i < _urut.Count; i++) _urut[i].Jumlah = 0;
            _total = 0;
        }

        public void Tambah(Color warna, Vector3 posisi, float skala)
        {
            int kunci = ((Color32)warna).GetHashCode();
            if (!_kelompok.TryGetValue(kunci, out var k))
            {
                var bahan = Rakit.BuatBahan(Rakit.Cahaya);
                bahan.SetColor("_Tint", warna);
                bahan.enableInstancing = true;
                bahan.name = "TitikJauh";
                k = new Kelompok { Bahan = bahan };
                _kelompok[kunci] = k;
                _urut.Add(k);
            }
            if (k.Jumlah == k.Isi.Length) System.Array.Resize(ref k.Isi, k.Isi.Length * 2);
            k.Isi[k.Jumlah++] = Matrix4x4.TRS(posisi, Quaternion.identity, new Vector3(skala, skala, skala));
            _total++;
        }

        public void Gambar()
        {
            if (_total == 0) return;
            if (_mesh == null) _mesh = BuatMesh();
            for (int i = 0; i < _urut.Count; i++)
            {
                var k = _urut[i];
                for (int mulai = 0; mulai < k.Jumlah; mulai += 1023)
                {
                    int n = Mathf.Min(1023, k.Jumlah - mulai);
                    var rp = new RenderParams(k.Bahan) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
                    Graphics.RenderMeshInstanced(rp, _mesh, 0, k.Isi, n, mulai);
                }
            }
        }

        public void Bersihkan()
        {
            foreach (var k in _urut) if (k.Bahan != null) Object.Destroy(k.Bahan);
            _kelompok.Clear();
            _urut.Clear();
            if (_mesh != null) Object.Destroy(_mesh);
            _mesh = null;
            _total = 0;
        }
    }
}
