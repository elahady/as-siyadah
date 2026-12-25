using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using AsSiyadah.Inti;
using AsSiyadah.Penghuni;
using AsSiyadah.Tampilan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace AsSiyadah.Tests.MedanUji
{
    /// <summary>
    /// Benchmark S2 (paket F): kinerja medan Jatim dengan penghuni. BUKAN uji biasa ([Explicit]):
    /// <c>unity test ... --mode PlayMode --filter UjiBebanMedan</c>. Hasil ke <c>docs/status-unity/medan-jatim-benchmark.txt</c>.
    /// Editor batch (bukan build Player), GPU sungguhan. Dua kasus: (1) bawaan, 4 daerah aktif (BatasAktif=4); (2) kasus terburuk,
    /// BatasAktif dinaikkan sehingga SEMUA 37 daerah penghuni terbangun serentak (±1.270 entitas), sesuatu yang tak pernah terjadi di permainan.
    /// </summary>
    [Explicit("Mengukur dan menulis docs/status-unity/medan-jatim-benchmark.txt")]
    [Category("Kinerja")]
    public sealed class UjiBebanMedan
    {
        private const int Pemanasan = 20;
        private const int Sampel = 60;

        [UnityTest, Timeout(1800000)]
        public IEnumerator Ukur()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("tanpa perangkat grafis");
            var laporan = new StringBuilder();
            laporan.AppendLine("Benchmark S2 medan Jatim (paket F), Editor batch, GPU: " + SystemInfo.graphicsDeviceName + ", API: " + SystemInfo.graphicsDeviceType);
            laporan.AppendLine("Sampel " + Sampel + " bingkai per skenario setelah pemanasan " + Pemanasan
                + ". ms = rata-rata (p95). Tiap sampel = satu bingkai permainan + satu render kamera ke RenderTexture 1600x900 dengan sinkronisasi GPU.");
            int batasLama = PenjagaDaerah.BatasAktif;
            bool rincianLama = ModulTampilan.RincianJarak;
            // Pembanding model warga: ASSIYADAH_BEBAN_TANPA_WARGA=1 memaksa warga prosedural lama (tanpa prefab Blender);
            // ASSIYADAH_BEBAN_KELUARAN=<nama berkas> menulis ke docs/status-unity/<nama> alih-alih berkas bawaan.
            bool tanpaWarga = System.Environment.GetEnvironmentVariable("ASSIYADAH_BEBAN_TANPA_WARGA") == "1";
            string namaKeluaran = System.Environment.GetEnvironmentVariable("ASSIYADAH_BEBAN_KELUARAN");
            if (string.IsNullOrEmpty(namaKeluaran)) namaKeluaran = "medan-jatim-benchmark.txt";
            if (tanpaWarga)
            {
                ModelPrefab.Pemuat = jenis => jenis == "warga" ? null : Resources.Load<GameObject>("Unit/" + ModelPrefab.PascalCase(jenis));
                laporan.AppendLine("Model warga: PROSEDURAL (pembanding sebelum model Blender).");
            }
            else laporan.AppendLine("Model warga: " + (ModelPrefab.Ada("warga") ? "prefab Blender (Resources/Unit/Warga.prefab)" : "prosedural"));
            foreach (int batas in new[] { 4, 40 })
            {
                var p = PermainanUji.Mulai(false, ModeMedan.Jatim);
                RenderTexture rt = null;
                Texture2D piksel = null;
                try
                {
                    PenjagaDaerah.BatasAktif = batas;
                    yield return PermainanUji.Bingkai(30);
                    var d = p.Dunia;
                    var penjaga = d.AmbilModul<PenjagaDaerah>();
                    foreach (var e in new List<Entitas>(d.SemuaEntitas())) if (e.Tim == d.Pemain) d.Lepas(e);   // pemain tak membangunkan daerah sendiri
                    d.Kamera.Jarak = 400f;
                    foreach (var r in new List<RekamDaerah>(penjaga.Daftar)) penjaga.Redam(r.Kunci);
                    yield return PermainanUji.Bingkai(3);
                    var urut = new List<RekamDaerah>(penjaga.Daftar);
                    urut.Sort((a, b) => b.Tingkat.CompareTo(a.Tingkat));
                    long memAwal = Profiler.GetTotalAllocatedMemoryLong(), gcAwal = System.GC.GetTotalMemory(false);

                    // ---- fase bangun: ukur waktu tiap bingkai selagi daerah dibuat bertahap (±8 entitas/bingkai)
                    var terbangun = new List<string>();
                    foreach (var r in urut)
                    {
                        if (terbangun.Count >= batas) break;
                        if (penjaga.Aktifkan(r.Kunci)) terbangun.Add(r.Kunci);
                    }
                    var msBangun = new List<double>();
                    var sw = Stopwatch.StartNew();
                    int bingkaiBangun = 0;
                    while (bingkaiBangun < 3000)
                    {
                        bool selesai = true;
                        foreach (var k in terbangun) if (penjaga.Rekam(k).Status != StatusDaerah.Bangun) selesai = false;
                        if (selesai) break;
                        var a = Stopwatch.StartNew();
                        yield return null;
                        msBangun.Add(a.Elapsed.TotalMilliseconds);
                        bingkaiBangun++;
                    }
                    double totalBangun = sw.Elapsed.TotalMilliseconds;
                    yield return PermainanUji.Bingkai(60);
                    int unit = 0, bangunan = 0;
                    foreach (var e in d.SemuaEntitas()) { if (e is Unit) unit++; else if (e is Bangunan) bangunan++; }
                    long memSesudah = Profiler.GetTotalAllocatedMemoryLong(), gcSesudah = System.GC.GetTotalMemory(false);
                    laporan.AppendLine();
                    laporan.AppendLine(string.Format("== BatasAktif = {0}: {1} daerah terbangun, {2} unit + {3} bangunan = {4} entitas ==",
                        batas, terbangun.Count, unit, bangunan, unit + bangunan));
                    laporan.AppendLine(string.Format("Fase bangun: {0} bingkai, {1:F0} ms nyata total; bingkai rata-rata {2}, terburuk {3:F1} ms",
                        bingkaiBangun, totalBangun, Ringkas(msBangun), Maks(msBangun)));
                    laporan.AppendLine(string.Format("Memori Unity {0:F0} -> {1:F0} MB (+{2:F0}); heap terkelola {3:F0} -> {4:F0} MB",
                        memAwal / 1048576.0, memSesudah / 1048576.0, (memSesudah - memAwal) / 1048576.0, gcAwal / 1048576.0, gcSesudah / 1048576.0));
                    Debug.Log("[beban] " + terbangun.Count + " daerah, " + (unit + bangunan) + " entitas, bangun " + bingkaiBangun + " bingkai");

                    // ---- fase ukur render
                    var kamera = p.Kamera.Kamera;
                    var t = (ModulTampilan)d.AmbilModul("tampilan");
                    rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
                    kamera.targetTexture = rt;
                    piksel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    var pusat = Medan.Pusat(terbangun[0]);
                    var skenario = new (string nama, System.Action atur)[]
                    {
                        ("dekat 60 m", () => { p.Kamera.KeTitik(pusat); p.Kamera.Jarak = 60f; }),
                        ("sedang 260 m", () => { p.Kamera.KeTitik(pusat); p.Kamera.Jarak = 260f; }),
                        ("peta penuh", () => p.Kamera.PetaPenuh()),
                    };
                    foreach (var s in skenario)   // pemanasan global: kompilasi varian shader dan cache dipicu sekali sebelum ada yang diukur
                    {
                        s.atur();
                        for (int i = 0; i < 8; i++) { yield return null; kamera.Render(); }
                    }
                    foreach (var s in skenario)
                        foreach (bool lod in new[] { false, true })
                        {
                            ModulTampilan.RincianJarak = lod;
                            s.atur();
                            foreach (var rr in penjaga.Daftar) if (rr.Status != StatusDaerah.Tidur) rr.TerakhirDekat = d.Waktu;   // jangan diredam aturan 30 detik
                            for (int i = 0; i < Pemanasan; i++) { yield return null; kamera.Render(); }
                            var ms = new List<double>(Sampel);
                            var msRender = new List<double>(Sampel);
                            for (int i = 0; i < Sampel; i++)
                            {
                                var a = Stopwatch.StartNew();
                                yield return null;
                                ms.Add(a.Elapsed.TotalMilliseconds);
                                a.Restart();
                                kamera.Render();
                                var lama = RenderTexture.active;
                                RenderTexture.active = rt;
                                piksel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0);
                                RenderTexture.active = lama;
                                msRender.Add(a.Elapsed.TotalMilliseconds);
                            }
                            int aktif = 0;
                            foreach (var r in Object.FindObjectsByType<Renderer>()) if (r.enabled && r.gameObject.activeInHierarchy) aktif++;
                            string baris = string.Format("{0,-13} | LOD {1,-5} | bingkai {2} | render+GPU {3} | total {4:F2} ms (~{5:F0} FPS) | renderer aktif {6} | unit jauh {7}, bangunan jauh {8} | daerah aktif {9}",
                                s.nama, lod ? "nyala" : "mati", Ringkas(ms), Ringkas(msRender), Rata(ms) + Rata(msRender), 1000.0 / (Rata(ms) + Rata(msRender)),
                                aktif, t.UnitJauh, t.BangunanJauh, penjaga.JumlahAktif);
                            laporan.AppendLine(baris);
                            Debug.Log("[beban] " + baris);
                        }
                }
                finally
                {
                    PenjagaDaerah.BatasAktif = batasLama;
                    ModulTampilan.RincianJarak = rincianLama;
                    if (tanpaWarga) ModelPrefab.Pemuat = null;
                    if (p.Kamera != null && p.Kamera.Kamera != null) p.Kamera.Kamera.targetTexture = null;
                    p.Selesai();
                    if (rt != null) rt.Release();
                    if (piksel != null) Object.Destroy(piksel);
                    string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "docs", "status-unity"));
                    File.WriteAllText(Path.Combine(folder, namaKeluaran), laporan.ToString());
                }
                yield return null;
            }
        }

        private static double Rata(List<double> v)
        {
            if (v.Count == 0) return 0;
            double s = 0;
            foreach (var x in v) s += x;
            return s / v.Count;
        }

        private static double Maks(List<double> v)
        {
            double m = 0;
            foreach (var x in v) if (x > m) m = x;
            return m;
        }

        private static string Ringkas(List<double> v)
        {
            if (v.Count == 0) return "-";
            var salin = new List<double>(v);
            salin.Sort();
            return string.Format("{0:F2} ({1:F2})", Rata(v), salin[Mathf.Min(salin.Count - 1, (int)(salin.Count * 0.95f))]);
        }
    }
}
