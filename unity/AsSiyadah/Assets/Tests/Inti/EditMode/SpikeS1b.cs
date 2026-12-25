using System.Collections.Generic;
using System.Diagnostics;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using Debug = UnityEngine.Debug;

namespace AsSiyadah.Tests
{
    /// <summary>Spike S1b: apakah NavMeshData bersebelahan tersambung (selaras ubin, tumpang tindih)?</summary>
    public sealed class SpikeS1b
    {
        private static NavMeshBuildSettings Atur(float voksel, int ubin)
        {
            var s = NavMesh.GetSettingsByID(0);
            s.agentRadius = 0.5f; s.agentHeight = 2f;
            s.overrideVoxelSize = true; s.voxelSize = voksel;
            s.overrideTileSize = true; s.tileSize = ubin;
            s.minRegionArea = 0.5f;
            return s;
        }

        private static List<NavMeshBuildSource> Sumber(List<Mesh> mesh)
        {
            var l = new List<NavMeshBuildSource>();
            foreach (var m in mesh)
                l.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Mesh, sourceObject = m, transform = Matrix4x4.identity, area = 0 });
            PembangunTanah.GeometriJembatan(out var pusat, out var putar, out float panjang);
            l.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, transform = Matrix4x4.TRS(new Vector3(pusat.x, -0.5f, pusat.z), putar, Vector3.one),
                size = new Vector3(PembangunTanah.LebarJembatan, 1f, panjang), area = 0 });
            return l;
        }

        private static string Jalur(Vector3 a, Vector3 b)
        {
            var p = new NavMeshPath();
            bool ok = NavMesh.CalculatePath(a, b, NavMesh.AllAreas, p);
            return ok + "/" + p.status;
        }

        [Test, Explicit]
        public void Jalankan()
        {
            var mesh = new List<Mesh>();
            foreach (var k in GeometriPeta.Kunci) mesh.Add(PembangunTanah.BuatMeshDaerah(k));
            var lam = Medan.Pusat("lamongan");
            var banyuwangi = Medan.Pusat("banyuwangi");
            var sumenep = Medan.Pusat("sumenep");
            var b = Medan.Batas;
            var src = Sumber(mesh);

            // sel yang memuat segitiga (bbox)
            foreach (var (sel, tumpang, voks, ubin, offset) in new[] {
                (128f, 0f, 0.5f, 256, 0f), (128f, 4f, 0.5f, 256, 0f), (128f, 16f, 0.5f, 256, 0f), (128f, 128f, 0.5f, 256, 0f),
                (256f, 8f, 0.5f, 256, 0f), (128f, 4f, 0.5f, 128, 0f), (128f, 0f, 0.5f, 128, 0f), (500f, 8f, 0.5f, 256, 0f) })
            {
                var set = Atur(voks, ubin);
                int nx = Mathf.CeilToInt(b.width / sel) + 1, nz = Mathf.CeilToInt(b.height / sel) + 1;
                var ada = new bool[nx, nz];
                float ox = Mathf.Floor(b.xMin / sel) * sel, oz = Mathf.Floor(b.yMin / sel) * sel;
                foreach (var m in mesh)
                {
                    var v = m.vertices; var t = m.triangles;
                    for (int i = 0; i < t.Length; i += 3)
                    {
                        var p0 = v[t[i]]; var p1 = v[t[i + 1]]; var p2 = v[t[i + 2]];
                        float x0 = Mathf.Min(p0.x, p1.x, p2.x), x1 = Mathf.Max(p0.x, p1.x, p2.x), z0 = Mathf.Min(p0.z, p1.z, p2.z), z1 = Mathf.Max(p0.z, p1.z, p2.z);
                        for (int ix = Mathf.FloorToInt((x0 - ox) / sel); ix <= Mathf.FloorToInt((x1 - ox) / sel); ix++)
                            for (int iz = Mathf.FloorToInt((z0 - oz) / sel); iz <= Mathf.FloorToInt((z1 - oz) / sel); iz++)
                                if (ix >= 0 && iz >= 0 && ix < nx && iz < nz) ada[ix, iz] = true;
                    }
                }
                var data = new List<(NavMeshData, NavMeshDataInstance)>();
                var sw = Stopwatch.StartNew();
                for (int ix = 0; ix < nx; ix++)
                    for (int iz = 0; iz < nz; iz++)
                    {
                        if (!ada[ix, iz]) continue;
                        var batas = new Bounds(new Vector3(ox + (ix + 0.5f) * sel, 0f, oz + (iz + 0.5f) * sel), new Vector3(sel + 2 * tumpang, 20f, sel + 2 * tumpang));
                        var d = NavMeshBuilder.BuildNavMeshData(set, src, batas, Vector3.zero, Quaternion.identity);
                        data.Add((d, NavMesh.AddNavMeshData(d)));
                    }
                sw.Stop();
                Debug.Log("[spike] E sel " + sel + " tumpang " + tumpang + " voksel " + voks + " ubin " + ubin + ": " + data.Count + " data, " + sw.ElapsedMilliseconds + " ms; "
                    + "Banyuwangi " + Jalur(lam, banyuwangi) + " Sumenep " + Jalur(lam, sumenep));
                foreach (var (d, i) in data) { NavMesh.RemoveNavMeshData(i); Object.DestroyImmediate(d); }
            }
        }
    }
}
