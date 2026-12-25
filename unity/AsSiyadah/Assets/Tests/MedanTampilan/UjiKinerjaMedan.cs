using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using AsSiyadah.Inti;
using AsSiyadah.Penghuni;
using AsSiyadah.Tampilan;
using AsSiyadah.Tests;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace AsSiyadah.Tests.MedanTampilanUji
{
    /// <summary>
    /// Ukur kinerja tampilan medan Jatim (paket G). BUKAN uji biasa ([Explicit]): <c>unity test ... --filter UjiKinerjaMedan</c>.
    /// Hasil ke <c>docs/status-unity/medan-tampilan-kinerja.txt</c>. Catatan: ini Editor batch (bukan build Player), GPU sungguhan; tiap sampel =
    /// satu bingkai permainan (Update semua modul) + satu render kamera ke RenderTexture dengan sinkronisasi GPU (ReadPixels 1 piksel).
    /// Bandingkan LOD jarak MATI/NYALA pada 4 daerah penghuni terbangun (kasus terburuk menurut BatasAktif).
    /// </summary>
    [Explicit("Mengukur dan menulis docs/status-unity/medan-tampilan-kinerja.txt")]
    [Category("Kinerja")]
    public sealed class UjiKinerjaMedan
    {
        private const int Pemanasan = 30;
        private const int Sampel = 90;

        [UnityTest]
        public IEnumerator Ukur()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("tanpa perangkat grafis");
            var laporan = new StringBuilder();
            laporan.AppendLine("Kinerja tampilan medan Jatim (paket G), Editor batch, GPU: " + SystemInfo.graphicsDeviceName
                               + ", API: " + SystemInfo.graphicsDeviceType);
            laporan.AppendLine("Sampel " + Sampel + " bingkai per skenario setelah pemanasan " + Pemanasan + ". ms = rata-rata (p95).");

            // ---- biaya awal (sekali per sesi Jatim) ----
            var sw = Stopwatch.StartNew();
            var darat = new bool[JarakPantai.Lebar * JarakPantai.Tinggi];
            for (int z = 0; z < JarakPantai.Tinggi; z++)
                for (int x = 0; x < JarakPantai.Lebar; x++)
                    darat[z * JarakPantai.Lebar + x] = Medan.Daratan(JarakPantai.TengahSel(x, z));
            double msDaratan = sw.Elapsed.TotalMilliseconds;
            sw.Restart();
            JarakPantai.Hitung(JarakPantai.Lebar, JarakPantai.Tinggi, darat, JarakPantai.UkuranSel);
            double msHitung = sw.Elapsed.TotalMilliseconds;
            sw.Restart();
            int simpul = 0, segitiga = 0;
            foreach (var k in AsSiyadah.Kampanye.GeometriPeta.Kunci)
            {
                var m = PembangunGaris.Bangun(k);
                simpul += m.vertexCount;
                segitiga += (int)(m.GetIndexCount(0) / 3);
                Object.Destroy(m);
            }
            double msGaris = sw.Elapsed.TotalMilliseconds;
            laporan.AppendLine(string.Format("Awal: sampel daratan {0:F0} ms + jarak pantai {1:F0} ms ({2}x{3} sel); pita garis 38 daerah {4:F0} ms ({5} simpul, {6} segitiga)",
                msDaratan, msHitung, JarakPantai.Lebar, JarakPantai.Tinggi, msGaris, simpul, segitiga));

            var p = PermainanUji.Mulai(false, ModeMedan.Jatim);
            RenderTexture rt = null;
            try
            {
                yield return PermainanUji.Bingkai(30);
                var d = p.Dunia;
                var penjaga = d.AmbilModul<PenjagaDaerah>();
                var urut = new List<RekamDaerah>(penjaga.Daftar);
                urut.Sort((a, b) => b.Tingkat.CompareTo(a.Tingkat));
                foreach (var r in new List<RekamDaerah>(penjaga.Daftar)) penjaga.Redam(r.Kunci);
                var terbangun = new List<string>();
                foreach (var r in urut)
                {
                    if (terbangun.Count >= PenjagaDaerah.BatasAktif) break;
                    if (r.Kunci == "lamongan" || r.Kunci == "mojokerto") continue;
                    if (penjaga.Aktifkan(r.Kunci)) terbangun.Add(r.Kunci);
                }
                yield return PermainanUji.Bingkai(150);
                int unit = 0, bangunan = 0;
                foreach (var e in d.SemuaEntitas()) { if (e is Unit) unit++; else if (e is Bangunan) bangunan++; }
                laporan.AppendLine("Daerah terbangun: " + string.Join(", ", terbangun) + "; entitas: " + unit + " unit, " + bangunan + " bangunan (semua tim)");

                var kamera = p.Kamera.Kamera;
                var t = (ModulTampilan)d.AmbilModul("tampilan");
                var pusat = Medan.Pusat(terbangun[0]);
                var ukuranRt = new[] { new Vector2Int(1600, 900), new Vector2Int(3440, 1440) };
                var skenario = new (string nama, System.Action atur)[]
                {
                    ("dekat 60 m", () => { p.Kamera.KeTitik(pusat); p.Kamera.Jarak = 60f; }),
                    ("sedang 260 m", () => { p.Kamera.KeTitik(pusat); p.Kamera.Jarak = 260f; }),
                    ("peta penuh", () => p.Kamera.PetaPenuh()),
                };
                foreach (var u in ukuranRt)
                {
                    rt = new RenderTexture(u.x, u.y, 24, RenderTextureFormat.ARGB32);
                    kamera.targetTexture = rt;
                    var piksel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    foreach (var s in skenario)
                    {
                        foreach (bool lod in new[] { false, true })
                        {
                            ModulTampilan.RincianJarak = lod;
                            s.atur();
                            // pastikan 4 daerah tetap terbangun selama pengukuran
                            foreach (var kk in terbangun) penjaga.Aktifkan(kk);
                            for (int i = 0; i < Pemanasan; i++) { yield return null; kamera.Render(); }   // pemanasan termasuk render (kompilasi varian shader, cache)
                            var ms = new List<double>(Sampel);
                            var msRender = new List<double>(Sampel);
                            for (int i = 0; i < Sampel; i++)
                            {
                                var a = Stopwatch.StartNew();
                                yield return null;
                                double bingkai = a.Elapsed.TotalMilliseconds;
                                a.Restart();
                                kamera.Render();
                                var lama = RenderTexture.active;
                                RenderTexture.active = rt;
                                piksel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);   // sinkron: menunggu GPU selesai
                                RenderTexture.active = lama;
                                msRender.Add(a.Elapsed.TotalMilliseconds);
                                ms.Add(bingkai);
                            }
                            int aktif = 0;
                            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                                if (r.enabled && r.gameObject.activeInHierarchy) aktif++;
                            string baris = string.Format("{0}x{1} | {2,-13} | LOD {3,-5} | bingkai {4} | render+GPU {5} | total {6:F2} ms (~{7:F0} FPS) | renderer aktif {8} | unit jauh {9}, bangunan jauh {10}",
                                u.x, u.y, s.nama, lod ? "nyala" : "mati", Ringkas(ms), Ringkas(msRender),
                                Rata(ms) + Rata(msRender), 1000.0 / (Rata(ms) + Rata(msRender)), aktif, t.UnitJauh, t.BangunanJauh);
                            laporan.AppendLine(baris);
                            Debug.Log("[kinerja] " + baris);
                        }
                    }
                    Object.Destroy(piksel);
                    kamera.targetTexture = null;
                    rt.Release();
                    Object.Destroy(rt);
                    rt = null;
                }
            }
            finally
            {
                ModulTampilan.RincianJarak = true;
                if (p.Kamera != null && p.Kamera.Kamera != null) p.Kamera.Kamera.targetTexture = null;
                p.Selesai();
                if (rt != null) rt.Release();
                string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "docs", "status-unity"));
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, "medan-tampilan-kinerja.txt"), laporan.ToString());
            }
        }

        private static double Rata(List<double> v)
        {
            double s = 0;
            foreach (var x in v) s += x;
            return s / v.Count;
        }

        private static string Ringkas(List<double> v)
        {
            var salin = new List<double>(v);
            salin.Sort();
            return string.Format("{0:F2} ({1:F2})", Rata(v), salin[Mathf.Min(salin.Count - 1, (int)(salin.Count * 0.95f))]);
        }
    }
}
