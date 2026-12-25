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
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace AsSiyadah.Tests.MedanUji
{
    /// <summary>
    /// Benchmark beban warga berprefab Blender di medan Jatim. BUKAN uji biasa ([Explicit]): <c>unity test ... --mode PlayMode --filter UjiBebanWarga</c>.
    /// Penghuni daerah medan Jatim tidak memuat warga, jadi <see cref="UjiBebanMedan"/> tidak mengukur model warga; uji ini menambahkan N warga
    /// pemain yang berjalan di sekitar satu daerah, di atas 4 daerah aktif atau 37 daerah serentak.
    /// Pembanding: ASSIYADAH_BEBAN_TANPA_WARGA=1 (warga prosedural lama); ASSIYADAH_BEBAN_KELUARAN=&lt;berkas&gt; di docs/status-unity.
    /// </summary>
    [Explicit("Mengukur dan menulis docs/status-unity/<ASSIYADAH_BEBAN_KELUARAN>")]
    [Category("Kinerja")]
    public sealed class UjiBebanWarga
    {
        private const int Pemanasan = 20;
        private const int Sampel = 60;

        [UnityTest, Timeout(2400000)]
        public IEnumerator Ukur()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("tanpa perangkat grafis");
            bool tanpaWarga = System.Environment.GetEnvironmentVariable("ASSIYADAH_BEBAN_TANPA_WARGA") == "1";
            string namaKeluaran = System.Environment.GetEnvironmentVariable("ASSIYADAH_BEBAN_KELUARAN");
            if (string.IsNullOrEmpty(namaKeluaran)) namaKeluaran = "warga-beban.txt";
            var laporan = new StringBuilder();
            laporan.AppendLine("Beban warga di medan Jatim, Editor batch, GPU: " + SystemInfo.graphicsDeviceName + ", API: " + SystemInfo.graphicsDeviceType);
            bool ringan = System.Environment.GetEnvironmentVariable("ASSIYADAH_BEBAN_WARGA_RINGAN") == "1";
            laporan.AppendLine("Model warga: " + (tanpaWarga ? "PROSEDURAL (pembanding)" : ringan ? "prefab Blender RINGAN (WargaRingan.prefab, 4,8 ribu segitiga, 1 renderer)" : "prefab Blender penuh"));
            laporan.AppendLine("Sampel " + Sampel + " bingkai setelah pemanasan " + Pemanasan + "; LOD jarak nyala (bawaan game); ms = rata-rata (p95); satu bingkai permainan + satu render 1600x900 dengan sinkronisasi GPU. Warga berjalan acak (PerintahJalan tiap ±1,5 detik).");
            if (tanpaWarga) ModelPrefab.Pemuat = jenis => jenis == "warga" ? null : Resources.Load<GameObject>("Unit/" + ModelPrefab.PascalCase(jenis));
#if UNITY_EDITOR
            if (ringan)
            {
                var pr = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Warga/WargaRingan.prefab");
                ModelPrefab.Pemuat = jenis => jenis == "warga" ? pr : Resources.Load<GameObject>("Unit/" + ModelPrefab.PascalCase(jenis));
            }
#endif
            int batasLama = PenjagaDaerah.BatasAktif;
            foreach (int batas in new[] { 4, 40 })
            foreach (int jumlah in new[] { 100, 400 })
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
                    foreach (var e in new List<Entitas>(d.SemuaEntitas())) if (e.Tim == d.Pemain) d.Lepas(e);
                    d.Kamera.Jarak = 400f;
                    foreach (var r in new List<RekamDaerah>(penjaga.Daftar)) penjaga.Redam(r.Kunci);
                    yield return PermainanUji.Bingkai(3);
                    var urut = new List<RekamDaerah>(penjaga.Daftar);
                    urut.Sort((a, b) => b.Tingkat.CompareTo(a.Tingkat));
                    var terbangun = new List<string>();
                    foreach (var r in urut)
                    {
                        if (terbangun.Count >= batas) break;
                        if (penjaga.Aktifkan(r.Kunci)) terbangun.Add(r.Kunci);
                    }
                    int tunggu = 0;
                    while (tunggu++ < 3000)
                    {
                        bool selesai = true;
                        foreach (var k in terbangun) if (penjaga.Rekam(k).Status != StatusDaerah.Bangun) selesai = false;
                        if (selesai) break;
                        yield return null;
                    }
                    yield return PermainanUji.Bingkai(30);

                    // warga pemain di kisi 12 x N di sekitar pusat daerah pertama
                    var pusat = Medan.Pusat(terbangun[0]);
                    var warga = new List<Unit>();
                    for (int i = 0; i < jumlah; i++)
                    {
                        var titik = p.Peta.TitikJalan(pusat + new Vector3((i % 20 - 10) * 1.5f, 0, (i / 20 - jumlah / 40) * 1.5f));
                        warga.Add(d.BuatUnit("warga", d.Pemain, titik));
                    }
                    yield return PermainanUji.Bingkai(30);

                    var kamera = p.Kamera.Kamera;
                    rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32);
                    kamera.targetTexture = rt;
                    piksel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    ModulTampilan.RincianJarak = true;
                    var skenario = new (string nama, System.Action atur)[]
                    {
                        ("dekat 40 m", () => { p.Kamera.KeTitik(pusat); p.Kamera.Jarak = 40f; }),
                        ("sedang 260 m", () => { p.Kamera.KeTitik(pusat); p.Kamera.Jarak = 260f; }),
                        ("peta penuh", () => p.Kamera.PetaPenuh()),
                    };
                    var acak = new System.Random(7);
                    float perintahBerikut = 0f;
                    void GerakkanAcak()
                    {
                        if (d.Waktu < perintahBerikut) return;
                        perintahBerikut = d.Waktu + 1.5f;
                        foreach (var w in warga)
                            if (w != null) w.PerintahJalan(p.Peta.TitikJalan(pusat + new Vector3((float)acak.NextDouble() * 40f - 20f, 0, (float)acak.NextDouble() * 40f - 20f)));
                    }
                    laporan.AppendLine();
                    laporan.AppendLine(string.Format("== BatasAktif = {0} ({1} daerah), {2} warga pemain ==", batas, terbangun.Count, warga.Count));
                    foreach (var s in skenario)
                    {
                        s.atur();
                        foreach (var rr in penjaga.Daftar) if (rr.Status != StatusDaerah.Tidur) rr.TerakhirDekat = d.Waktu;
                        for (int i = 0; i < Pemanasan; i++) { GerakkanAcak(); yield return null; kamera.Render(); }
                        var ms = new List<double>(Sampel);
                        var msRender = new List<double>(Sampel);
                        for (int i = 0; i < Sampel; i++)
                        {
                            GerakkanAcak();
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
                        string baris = string.Format("{0,-13} | bingkai {1} | render+GPU {2} | total {3:F2} ms (~{4:F0} FPS) | renderer aktif {5}",
                            s.nama, Ringkas(ms), Ringkas(msRender), Rata(ms) + Rata(msRender), 1000.0 / (Rata(ms) + Rata(msRender)), aktif);
                        laporan.AppendLine(baris);
                        UnityEngine.Debug.Log("[bebanwarga] " + batas + "/" + jumlah + " " + baris);
                    }
                }
                finally
                {
                    PenjagaDaerah.BatasAktif = batasLama;
                    if (p.Kamera != null && p.Kamera.Kamera != null) p.Kamera.Kamera.targetTexture = null;
                    p.Selesai();
                    if (rt != null) rt.Release();
                    if (piksel != null) Object.Destroy(piksel);
                }
                yield return null;
            }
            if (tanpaWarga || ringan) ModelPrefab.Pemuat = null;
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "docs", "status-unity"));
            File.WriteAllText(Path.Combine(folder, namaKeluaran), laporan.ToString());
        }

        private static double Rata(List<double> v)
        {
            if (v.Count == 0) return 0;
            double s = 0;
            foreach (var x in v) s += x;
            return s / v.Count;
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
