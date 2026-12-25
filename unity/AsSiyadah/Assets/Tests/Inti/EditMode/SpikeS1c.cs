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
    /// <summary>Spike S1c (sisa dari S1 di dokumen medan-peta.md): satu NavMeshData seluruh peta dengan ±650 rintangan: bake awal dan pembaruan inkremental (sinkron dan async).</summary>
    public sealed class SpikeS1c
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

        private static NavMeshBuildSource Halangan(Vector2 c, float w = 6f) => new NavMeshBuildSource
        {
            shape = NavMeshBuildSourceShape.ModifierBox,
            transform = Matrix4x4.TRS(new Vector3(c.x, 1f, c.y), Quaternion.identity, Vector3.one),
            size = new Vector3(w, 4f, w), area = 1,
        };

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
            var tepi = Geo.Tumbuh(Medan.Batas, 5f);
            var batas = new Bounds(new Vector3(tepi.center.x, 0f, tepi.center.y), new Vector3(tepi.width, 20f, tepi.height));

            // rintangan: 17 per daerah di titik acak dalam daerah (±650)
            var rnd = new System.Random(5);
            var halangan = new List<Vector2>();
            foreach (var k in GeometriPeta.Kunci)
            {
                var pusat = Medan.Pusat(k);
                float jari = Mathf.Max(3f, Medan.Jari(k) * 0.7f);
                for (int i = 0; i < 17; i++)
                {
                    var o = new Vector2((float)rnd.NextDouble() * 2f - 1f, (float)rnd.NextDouble() * 2f - 1f) * jari;
                    var w = pusat + new Vector3(o.x, 0, o.y);
                    if (Medan.DaerahDi(w) == k) halangan.Add(new Vector2(w.x, w.z));
                }
            }
            Debug.Log("[spike] C: rintangan " + halangan.Count);

            foreach (var (voks, ubin) in new[] { (0.5f, 256), (0.5f, 128), (0.5f, 64), (0.25f, 256) })
            {
                var set = Atur(voks, ubin);
                var src = Sumber(mesh);
                foreach (var h in halangan) src.Add(Halangan(h));
                var sw = Stopwatch.StartNew();
                var data = NavMeshBuilder.BuildNavMeshData(set, src, batas, Vector3.zero, Quaternion.identity);
                long bake = sw.ElapsedMilliseconds;
                var inst = NavMesh.AddNavMeshData(data);
                string r1 = "Banyuwangi " + Jalur(lam, banyuwangi) + " Sumenep " + Jalur(lam, sumenep);

                // update identik
                sw.Restart();
                NavMeshBuilder.UpdateNavMeshData(data, set, src, batas);
                long upIdentik = sw.ElapsedMilliseconds;
                // update dengan satu rintangan tambahan
                var src2 = new List<NavMeshBuildSource>(src);
                src2.Add(Halangan(new Vector2(lam.x + 20, lam.z + 20)));
                sw.Restart();
                NavMeshBuilder.UpdateNavMeshData(data, set, src2, batas);
                long upSatu = sw.ElapsedMilliseconds;
                // update kembali
                sw.Restart();
                NavMeshBuilder.UpdateNavMeshData(data, set, src, batas);
                long upKembali = sw.ElapsedMilliseconds;
                // update dengan rintangan di tempat jauh
                var src3 = new List<NavMeshBuildSource>(src);
                var jauh = Medan.Pusat("banyuwangi");
                src3.Add(Halangan(new Vector2(jauh.x, jauh.z)));
                sw.Restart();
                NavMeshBuilder.UpdateNavMeshData(data, set, src3, batas);
                long upJauh = sw.ElapsedMilliseconds;
                string r2 = "Banyuwangi " + Jalur(lam, banyuwangi) + " Sumenep " + Jalur(lam, sumenep);
                Debug.Log("[spike] C: voksel " + voks + " ubin " + ubin + ": bake " + bake + " ms; update identik " + upIdentik + " ms; +1 rintangan " + upSatu + " ms; kembali " + upKembali
                    + " ms; rintangan jauh " + upJauh + " ms; jalur awal [" + r1 + "] sesudah [" + r2 + "]");
                // pembaruan dengan BATAS kecil: ubin di luar batas hilang?
                var kecil = new Bounds(new Vector3(lam.x, 0f, lam.z), new Vector3(100f, 20f, 100f));
                sw.Restart();
                NavMeshBuilder.UpdateNavMeshData(data, set, src, kecil);
                long upKecil = sw.ElapsedMilliseconds;
                bool jauhAda = NavMesh.SamplePosition(banyuwangi, out _, 3f, NavMesh.AllAreas);
                bool dekatAda = NavMesh.SamplePosition(lam, out _, 3f, NavMesh.AllAreas);
                Debug.Log("[spike] C: update batas kecil 100x100 " + upKecil + " ms: ubin jauh (Banyuwangi) masih ada=" + jauhAda + ", ubin dekat=" + dekatAda);
                NavMesh.RemoveNavMeshData(inst);
                Object.DestroyImmediate(data);
            }
        }
    }
}
