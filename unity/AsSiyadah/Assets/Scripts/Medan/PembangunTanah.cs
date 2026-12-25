using System.Collections.Generic;
using AsSiyadah.Kampanye;
using AsSiyadah.Model;
using UnityEngine;
using UnityEngine.Rendering;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Membangun bentuk tanah medan Jatim dari <see cref="GeometriPeta"/>: satu mesh daratan per daerah (38 mesh, hemat draw call dan
    /// bisa disaring kamera per daerah), bidang laut, dan Jembatan Suramadu. Murni bentuk (bisa diuji EditMode); <see cref="Peta"/>
    /// yang memasangnya ke adegan dan memakai meshnya sebagai sumber NavMesh. Koordinat dunia lewat <see cref="Medan.DariPeta"/>.
    /// </summary>
    public static class PembangunTanah
    {
        public static readonly Color WarnaDarat = new Color(0.42f, 0.55f, 0.27f);
        public static readonly Color WarnaLaut = new Color(0.16f, 0.36f, 0.55f);
        public static readonly Color WarnaJembatan = new Color(0.62f, 0.62f, 0.6f);
        /// <summary>Seberapa banyak warna daerah dicampur ke warna daratan (6-10%: tiap daerah sedikit berbeda tanpa menjadi peta politik).</summary>
        public const float CampurDaerah = 0.08f;

        public const float LebarJembatan = 8f;
        /// <summary>Jembatan menjorok sekian meter ke daratan di tiap ujung supaya NavMesh pasti menyambung.</summary>
        public const float TumpangJembatan = 3f;
        public const float YLaut = -0.3f;

        /// <summary>
        /// Mesh daratan satu daerah di koordinat dunia (y = 0), sisi atas menghadap ke atas, warna per titik. Kosong bila tak dikenal.
        /// Lubang enklaf tidak punya segitiga (kotanya mesh sendiri).
        /// </summary>
        public static Mesh BuatMeshDaerah(string kunci)
        {
            var titik = GeometriPeta.Titik[kunci];
            var seg = GeometriPeta.Segitiga[kunci];
            var v = new Vector3[titik.Length];
            for (int i = 0; i < v.Length; i++) v[i] = Medan.DariPeta(titik[i]);
            var warna = Color.Lerp(WarnaDarat, Data.Daerah[kunci].Warna, CampurDaerah);
            var c = new Color[v.Length];
            var n = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                // Sedikit variasi per titik (deterministik) supaya tanah tidak sepenuhnya datar warnanya.
                float k = 1f + 0.05f * (Hash(v[i]) - 0.5f);
                c[i] = new Color(warna.r * k, warna.g * k, warna.b * k, 1f);
                n[i] = Vector3.up;
            }
            var idx = new int[seg.Length];
            for (int t = 0; t + 2 < seg.Length; t += 3)
            {
                int a = seg[t], b = seg[t + 1], d = seg[t + 2];
                // Medan.DariPeta mencerminkan sumbu z: bila luas bertanda (di XZ) negatif, sisi atas menghadap bawah: balik.
                float luas = (v[b].x - v[a].x) * (v[d].z - v[a].z) - (v[b].z - v[a].z) * (v[d].x - v[a].x);
                if (luas > 0f) { int x = b; b = d; d = x; }
                idx[t] = a; idx[t + 1] = b; idx[t + 2] = d;
            }
            var m = new Mesh { name = "Darat_" + kunci, indexFormat = IndexFormat.UInt32 };
            m.vertices = v;
            m.normals = n;
            m.colors = c;
            m.triangles = idx;
            m.RecalculateBounds();
            return m;
        }

        private static float Hash(Vector3 p)
        {
            unchecked
            {
                int h = Mathf.RoundToInt(p.x * 10f) * 73856093 ^ Mathf.RoundToInt(p.z * 10f) * 19349663;
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return (h & 0xFFFF) / 65535f;
            }
        }

        /// <summary>Bidang laut y = <see cref="YLaut"/> seluas batas medan ditambah <paramref name="tepi"/> meter di tiap sisi.</summary>
        public static Mesh BuatMeshLaut(float tepi = 3000f)
        {
            var b = Geo.Tumbuh(Medan.Batas, tepi);
            var v = new[]
            {
                new Vector3(b.xMin, YLaut, b.yMin), new Vector3(b.xMin, YLaut, b.yMax),
                new Vector3(b.xMax, YLaut, b.yMax), new Vector3(b.xMax, YLaut, b.yMin),
            };
            var m = new Mesh { name = "Laut" };
            m.vertices = v;
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.colors = new[] { WarnaLaut, WarnaLaut, WarnaLaut, WarnaLaut };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            m.RecalculateBounds();
            return m;
        }

        /// <summary>Pusat, arah (satuan, mendatar) dan panjang jembatan: dari pantai Bangkalan ke pantai Surabaya, menjorok <see cref="TumpangJembatan"/> ke tiap daratan.</summary>
        public static void GeometriJembatan(out Vector3 pusat, out Quaternion putar, out float panjang)
        {
            var a = Medan.SuramaduBangkalan;
            var b = Medan.SuramaduSurabaya;
            var arah = b - a;
            arah.y = 0f;
            float celah = arah.magnitude;
            pusat = (a + b) * 0.5f;
            putar = Quaternion.LookRotation(arah / celah, Vector3.up);   // sumbu z lokal sepanjang jembatan
            panjang = celah + 2f * TumpangJembatan;
        }

        /// <summary>Mesh dek jembatan (kotak) dalam koordinat dunia; sisi atas di y = <paramref name="atas"/>.</summary>
        public static Mesh BuatMeshJembatan(float atas = 0.03f, float tebal = 0.6f)
        {
            GeometriJembatan(out var pusat, out var putar, out float panjang);
            var tengah = new Vector3(pusat.x, atas - tebal * 0.5f, pusat.z);
            var m = new Mesh { name = "Suramadu" };
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            var sumbu = new[] { putar * Vector3.right, Vector3.up, putar * Vector3.forward };
            var setengah = new Vector3(LebarJembatan * 0.5f, tebal * 0.5f, panjang * 0.5f);
            for (int s = 0; s < 3; s++)
            {
                for (int tanda = -1; tanda <= 1; tanda += 2)
                {
                    var normal = sumbu[s] * tanda;
                    var u = sumbu[(s + 1) % 3];
                    var w = sumbu[(s + 2) % 3];
                    float hu = setengah[(s + 1) % 3], hw = setengah[(s + 2) % 3], hn = setengah[s];
                    var pusatSisi = tengah + normal * hn;
                    int i = v.Count;
                    v.Add(pusatSisi - u * hu - w * hw); v.Add(pusatSisi + u * hu - w * hw);
                    v.Add(pusatSisi + u * hu + w * hw); v.Add(pusatSisi - u * hu + w * hw);
                    for (int k = 0; k < 4; k++) n.Add(normal);
                    bool balik = Vector3.Dot(Vector3.Cross(u, w), normal) < 0f;
                    if (!balik) { t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3); }
                    else { t.Add(i); t.Add(i + 2); t.Add(i + 1); t.Add(i); t.Add(i + 3); t.Add(i + 2); }
                }
            }
            var c = new Color[v.Count];
            for (int i = 0; i < c.Length; i++) c[i] = WarnaJembatan;
            m.SetVertices(v);
            m.SetNormals(n);
            m.SetColors(c);
            m.SetTriangles(t, 0);
            m.RecalculateBounds();
            return m;
        }

        // Mesh deterministik (turunan konstanta): satu salinan bersama semua Peta (domain reload mati; dibangun ulang bila dihancurkan Unity).
        private static readonly Dictionary<string, Mesh> _daerah = new Dictionary<string, Mesh>();
        private static Mesh _laut, _jembatan;

        /// <summary>Mesh daratan satu daerah, dibagi semua <see cref="Peta"/> (jangan diubah atau dihancurkan). Tanpa alokasi sesudah dibuat.</summary>
        public static Mesh MeshDaerah(string kunci)
        {
            if (_daerah.TryGetValue(kunci, out var m) && m != null) return m;
            m = BuatMeshDaerah(kunci);
            _daerah[kunci] = m;
            return m;
        }

        public static Mesh MeshLaut() => _laut != null ? _laut : (_laut = BuatMeshLaut());

        public static Mesh MeshJembatan() => _jembatan != null ? _jembatan : (_jembatan = BuatMeshJembatan());

        /// <summary>Bahan bersama tanah dan laut (vertex color, ber-bayangan).</summary>
        public static Material Bahan => Rakit.Bahan(Rakit.Biasa);
    }
}
