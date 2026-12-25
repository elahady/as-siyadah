using System.Collections.Generic;
using AsSiyadah.Kampanye;
using UnityEngine;
using UnityEngine.Rendering;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Pita garis batas satu daerah (murni bentuk, bisa diuji EditMode): mengikuti tiap cincin <see cref="GeometriPeta.Cincin"/> (garis
    /// luar dan lubang enklaf) dan menjorok KE DALAM daerah itu. Tiap titik cincin punya dua simpul: simpul tepi (uv.x = 0) dan simpul dalam
    /// (uv.x = 1) pada arah normal ke dalam yang disimpan di <c>normal.xz</c> (panjang = faktor sudut tajam). Lebar pita ditentukan shader
    /// (<c>AsSiyadah/GarisWilayah</c>): bertambah dengan jarak kamera supaya garis tetap tampak saat zoom jauh dan tetap tipis saat dekat.
    /// Dua daerah bertetangga masing-masing menggambar pita di sisinya sendiri, sehingga warna kepemilikan tiap sisi terbaca terpisah.
    /// </summary>
    public static class PembangunGaris
    {
        /// <summary>Faktor maksimum panjang normal di sudut tajam (batas miter), supaya pita tidak melonjak di sudut lancip.</summary>
        public const float BatasMiter = 2.2f;
        /// <summary>Titik cincin yang lebih dekat dari ini (m) ke titik sebelumnya dilewati.</summary>
        public const float JarakMinTitik = 0.05f;
        /// <summary>Perluasan batas mesh (m) karena shader menggeser simpul sampai selebar ini.</summary>
        public const float PerluasBatas = 40f;

        /// <summary>Titik cincin (dunia, x/z) setelah membuang titik kembar berdekatan.</summary>
        public static List<Vector2> TitikCincin(Vector2[] cincinPeta)
        {
            var hasil = new List<Vector2>(cincinPeta.Length);
            foreach (var p in cincinPeta)
            {
                var w = Medan.DariPeta(p);
                var xz = new Vector2(w.x, w.z);
                if (hasil.Count > 0 && (xz - hasil[hasil.Count - 1]).sqrMagnitude < JarakMinTitik * JarakMinTitik) continue;
                hasil.Add(xz);
            }
            while (hasil.Count > 1 && (hasil[0] - hasil[hasil.Count - 1]).sqrMagnitude < JarakMinTitik * JarakMinTitik) hasil.RemoveAt(hasil.Count - 1);
            return hasil;
        }

        /// <summary>Luas bertanda cincin (rumus tali sepatu) di bidang x/z; positif = berlawanan arah jarum jam pada sumbu (x ke kanan, z ke atas).</summary>
        public static float LuasBertanda(IList<Vector2> t)
        {
            float luas = 0f;
            for (int i = 0, j = t.Count - 1; i < t.Count; j = i++) luas += t[j].x * t[i].y - t[i].x * t[j].y;
            return luas * 0.5f;
        }

        /// <summary>
        /// Normal ke dalam daerah (satuan, dikali faktor miter) tiap titik cincin. <paramref name="lubang"/> = cincin ini lubang enklaf:
        /// bagian dalam daerah ada di LUAR cincin, jadi arahnya dibalik.
        /// </summary>
        public static Vector2[] NormalDalam(IList<Vector2> t, bool lubang)
        {
            int n = t.Count;
            var hasil = new Vector2[n];
            float tanda = (LuasBertanda(t) > 0f ? 1f : -1f) * (lubang ? -1f : 1f);   // +1: dalam = sisi kiri arah jalan
            for (int i = 0; i < n; i++)
            {
                var a = t[(i + n - 1) % n];
                var b = t[i];
                var c = t[(i + 1) % n];
                var e0 = (b - a).normalized;
                var e1 = (c - b).normalized;
                var n0 = new Vector2(-e0.y, e0.x) * tanda;
                var n1 = new Vector2(-e1.y, e1.x) * tanda;
                var jumlah = n0 + n1;
                float panjang = jumlah.magnitude;
                if (panjang < 1e-4f) { hasil[i] = n0; continue; }   // balik arah (ujung lancip): pakai normal ruas sebelumnya
                var rata = jumlah / panjang;
                float cos = Mathf.Max(0.01f, Vector2.Dot(rata, n0));
                hasil[i] = rata * Mathf.Min(BatasMiter, 1f / cos);
            }
            return hasil;
        }

        /// <summary>Mesh pita satu daerah (semua cincinnya), koordinat dunia y = 0. Kosong (tanpa simpul) bila tak dikenal.</summary>
        public static Mesh Bangun(string kunci)
        {
            var v = new List<Vector3>();
            var nrm = new List<Vector3>();
            var uv = new List<Vector2>();
            var idx = new List<int>();
            if (GeometriPeta.Cincin.TryGetValue(kunci, out var cincin))
            {
                for (int r = 0; r < cincin.Length; r++)
                {
                    var t = TitikCincin(cincin[r]);
                    if (t.Count < 3) continue;
                    var nd = NormalDalam(t, r > 0);
                    int dasar = v.Count;
                    for (int i = 0; i < t.Count; i++)
                    {
                        v.Add(new Vector3(t[i].x, 0f, t[i].y));
                        nrm.Add(new Vector3(nd[i].x, 0f, nd[i].y));
                        uv.Add(new Vector2(0f, 0f));
                        v.Add(new Vector3(t[i].x, 0f, t[i].y));
                        nrm.Add(new Vector3(nd[i].x, 0f, nd[i].y));
                        uv.Add(new Vector2(1f, 0f));
                    }
                    for (int i = 0; i < t.Count; i++)
                    {
                        int j = (i + 1) % t.Count;
                        int a0 = dasar + 2 * i, a1 = a0 + 1, b0 = dasar + 2 * j, b1 = b0 + 1;
                        idx.Add(a0); idx.Add(a1); idx.Add(b1);
                        idx.Add(a0); idx.Add(b1); idx.Add(b0);
                    }
                }
            }
            var m = new Mesh { name = "Garis_" + kunci, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(v);
            m.SetNormals(nrm);
            m.SetUVs(0, uv);
            m.SetTriangles(idx, 0, false);
            m.RecalculateBounds();
            var b = m.bounds;
            b.Expand(PerluasBatas);
            m.bounds = b;
            return m;
        }

        private static readonly Dictionary<string, Mesh> _cache = new Dictionary<string, Mesh>();

        /// <summary>Mesh pita bersama (jangan diubah atau dihancurkan); dibangun sekali per daerah.</summary>
        public static Mesh MeshGaris(string kunci)
        {
            if (_cache.TryGetValue(kunci, out var m) && m != null) return m;
            m = Bangun(kunci);
            m.hideFlags = HideFlags.DontUnloadUnusedAsset;
            _cache[kunci] = m;
            return m;
        }
    }
}
