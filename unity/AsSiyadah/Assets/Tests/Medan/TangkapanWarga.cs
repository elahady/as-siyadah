using System.Collections;
using System.IO;
using AsSiyadah.Inti;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace AsSiyadah.Tests.MedanUji
{
    /// <summary>
    /// Tangkapan layar warga berprefab Blender ke <c>docs/grafis/warga-model-*.png</c> pada 1600x900: adegan awal Jatim (Lamongan) dengan HUD,
    /// kamera dekat dua tim, dan pertempuran/rebah. BUKAN uji biasa ([Explicit]): <c>--filter TangkapanWarga</c>.
    /// Kamera merender ke RenderTexture; tidak menjalankan .exe, tidak mengubah pengaturan layar.
    /// </summary>
    [Explicit("Menulis PNG ke docs/grafis; jalankan dengan filter TangkapanWarga")]
    [Category("Tangkapan")]
    public sealed class TangkapanWarga
    {
        private PermainanUji _p;
        private RenderTexture _rt;
        private string _folder;

        [UnityTest, Timeout(900000)]
        public IEnumerator Semua()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("tanpa perangkat grafis");
            _folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "docs", "grafis"));
            Directory.CreateDirectory(_folder);
            _p = PermainanUji.Mulai(false, ModeMedan.Jatim);
            try
            {
                yield return PermainanUji.Bingkai(60);
                var d = _p.Dunia;
                var kanvas = _p.Utama.UiAkar.GetComponentInParent<Canvas>();
                Bangunan balai = null;
                foreach (var b in d.DaftarBangunan) if (b.Tim == d.Pemain && b.Jenis == "balai_kota") balai = b;
                Assert.IsNotNull(balai, "balai kota pemain");
                Unit warga0 = null;
                foreach (var u in d.DaftarUnit) if (u.Tim == d.Pemain && u.Jenis == "warga") { warga0 = u; break; }
                Assert.IsNotNull(warga0, "warga awal ada");

                // 1. adegan awal Lamongan seperti dilihat pemain (HUD tampil, warga di dekat balai)
                _p.Kamera.KeTitik(balai.transform.position);
                _p.Kamera.Jarak = 40f;
                yield return PermainanUji.Bingkai(150);
                yield return Ambil(kanvas, "1-awal-lamongan");

                // 2. kamera dekat: warga awal terpilih
                warga0.Terpilih = true;
                _p.Kamera.KeTitik(warga0.transform.position);
                _p.Kamera.Jarak = 14f;
                yield return PermainanUji.Bingkai(60);
                yield return Ambil(kanvas, "2-dekat-warga-awal");
                warga0.Terpilih = false;

                // 3. dua tim berdampingan, jarak dekat; satu berjalan, satu diam
                var pusat = _p.Peta.TitikJalan(balai.transform.position + new Vector3(0f, 0f, -22f));
                var bar = new Unit[6];
                for (int i = 0; i < 3; i++)
                {
                    bar[i] = d.BuatUnit("warga", d.Pemain, _p.Peta.TitikJalan(pusat + new Vector3(-3f + i * 1.8f, 0, 0)));
                    bar[i + 3] = d.BuatUnit("warga", d.Musuh, _p.Peta.TitikJalan(pusat + new Vector3(-3f + i * 1.8f, 0, 3f)));
                    bar[i].Kebal = true; bar[i + 3].Kebal = true;
                }
                _p.Kamera.KeTitik(pusat + new Vector3(0, 0, 1.5f));
                _p.Kamera.Jarak = 11f;
                yield return PermainanUji.Bingkai(90);
                bar[1].PerintahJalan(_p.Peta.TitikJalan(pusat + new Vector3(8f, 0, -8f)));
                yield return PermainanUji.Bingkai(40);
                yield return Ambil(kanvas, "3-dua-tim-dekat");

                // 4. pertempuran: tiga warga pemain melawan dua prajurit musuh (serang, luka, rebah)
                foreach (var u in bar) if (Entitas.Sah(u)) d.Lepas(u);
                var medan = _p.Peta.TitikJalan(balai.transform.position + new Vector3(18f, 0, -18f));
                var kawan = new Unit[3];
                for (int i = 0; i < 3; i++) kawan[i] = d.BuatUnit("warga", d.Pemain, _p.Peta.TitikJalan(medan + new Vector3(-2f, 0, i * 1.8f - 1.8f)));
                var lawan = new Unit[2];
                for (int i = 0; i < 2; i++) lawan[i] = d.BuatUnit("prajurit", d.Musuh, _p.Peta.TitikJalan(medan + new Vector3(2.5f, 0, i * 2.2f - 1.1f)));
                _p.Kamera.KeTitik(medan);
                _p.Kamera.Jarak = 16f;
                yield return PermainanUji.Bingkai(20);
                // modul tempur memilih sasaran sendiri (musuh dalam jangkauan)
                yield return PermainanUji.Bingkai(50);
                yield return Ambil(kanvas, "4-tempur-a");
                yield return PermainanUji.Bingkai(40);
                yield return Ambil(kanvas, "4-tempur-b");
                kawan[0].Kena(9999f);   // satu warga gugur: klip Mati dari kamera dekat
                yield return PermainanUji.Bingkai(70);
                yield return Ambil(kanvas, "5-warga-rebah");
                yield return PermainanUji.Bingkai(60);
                yield return Ambil(kanvas, "5-warga-rebah-b");
            }
            finally
            {
                if (_p != null && _p.Kamera != null && _p.Kamera.Kamera != null) _p.Kamera.Kamera.targetTexture = null;
                _p?.Selesai();
                _p = null;
                if (_rt != null) _rt.Release();
            }
        }

        private IEnumerator Ambil(Canvas kanvas, string nama)
        {
            const int w = 1600, h = 900;
            if (_rt != null) _rt.Release();
            _rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { name = "TangkapanWarga" };
            var kamera = _p.Kamera.Kamera;
            kamera.targetTexture = _rt;
            kanvas.renderMode = RenderMode.ScreenSpaceCamera;
            kanvas.worldCamera = kamera;
            kanvas.planeDistance = Mathf.Max(1f, kamera.nearClipPlane + 1f);
            yield return null;
            Canvas.ForceUpdateCanvases();
            kamera.Render();
            var lama = RenderTexture.active;
            RenderTexture.active = _rt;
            var tekstur = new Texture2D(w, h, TextureFormat.RGB24, false);
            tekstur.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tekstur.Apply();
            RenderTexture.active = lama;
            var jalur = Path.Combine(_folder, "warga-model-" + nama + ".png");
            File.WriteAllBytes(jalur, tekstur.EncodeToPNG());
            Object.Destroy(tekstur);
            Debug.Log("Tangkapan: " + jalur);
        }
    }
}
