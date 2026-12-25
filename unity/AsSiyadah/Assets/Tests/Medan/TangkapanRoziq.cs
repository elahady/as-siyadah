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
    /// Tangkapan layar Roziq berprefab Blender ke <c>docs/grafis/roziq-model-*.png</c> pada 1600x900: adegan awal Jatim (Lamongan) dengan HUD,
    /// kamera dekat, dua tim, berjalan, menyerang, dan rebah. BUKAN uji biasa ([Explicit]): <c>--filter TangkapanRoziq</c>.
    /// Kamera merender ke RenderTexture; tidak menjalankan .exe, tidak mengubah pengaturan layar.
    /// </summary>
    [Explicit("Menulis PNG ke docs/grafis; jalankan dengan filter TangkapanRoziq")]
    [Category("Tangkapan")]
    public sealed class TangkapanRoziq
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
                Unit roziq = null;
                foreach (var u in d.DaftarUnit) if (u.Tim == d.Pemain && u.Jenis == "roziq") { roziq = u; break; }
                Assert.IsNotNull(roziq, "Roziq awal ada");
                roziq.Kebal = true;

                // 1. adegan awal Lamongan seperti dilihat pemain (kamera awal, Roziq di dekat balai kota)
                _p.Kamera.KeTitik(balai.transform.position);
                _p.Kamera.Jarak = 40f;
                yield return PermainanUji.Bingkai(150);
                yield return Ambil(kanvas, "1-awal-lamongan");

                // 2. kamera dekat: Roziq terpilih dan diam (nama di atas kepala)
                roziq.Terpilih = true;
                _p.Kamera.KeTitik(roziq.transform.position);
                _p.Kamera.Jarak = 12f;
                yield return PermainanUji.Bingkai(60);
                yield return Ambil(kanvas, "2-dekat-diam");
                _p.Kamera.Jarak = 7f;
                yield return PermainanUji.Bingkai(30);
                yield return Ambil(kanvas, "2b-sangat-dekat");
                roziq.Terpilih = false;

                // 3. Roziq pemain dan Roziq lawan berdampingan (warna tim di puncak peci) di samping warga dan prajurit sebagai pembanding ukuran
                var pusat = _p.Peta.TitikJalan(balai.transform.position + new Vector3(0f, 0f, -22f));
                var lawanRoziq = d.BuatUnit("roziq", d.Musuh, _p.Peta.TitikJalan(pusat + new Vector3(2f, 0, 3f)));
                var kawanRoziq = d.BuatUnit("roziq", d.Pemain, _p.Peta.TitikJalan(pusat + new Vector3(-2f, 0, 3f)));
                var pembanding = new[]
                {
                    d.BuatUnit("warga", d.Pemain, _p.Peta.TitikJalan(pusat + new Vector3(-4f, 0, 0))),
                    d.BuatUnit("prajurit", d.Pemain, _p.Peta.TitikJalan(pusat + new Vector3(0f, 0, 0))),
                    d.BuatUnit("prajurit", d.Musuh, _p.Peta.TitikJalan(pusat + new Vector3(4f, 0, 0))),
                };
                lawanRoziq.Kebal = true; kawanRoziq.Kebal = true;
                foreach (var u in pembanding) u.Kebal = true;
                _p.Kamera.KeTitik(pusat + new Vector3(0, 0, 1.5f));
                _p.Kamera.Jarak = 11f;
                yield return PermainanUji.Bingkai(90);
                yield return Ambil(kanvas, "3-dua-tim-dan-pembanding");
                lawanRoziq.Kebal = false; kawanRoziq.Kebal = false;
                d.Lepas(lawanRoziq); d.Lepas(kawanRoziq);
                foreach (var u in pembanding) if (Entitas.Sah(u)) d.Lepas(u);

                // 4. berjalan (dua bingkai berbeda)
                roziq.PerintahJalan(_p.Peta.TitikJalan(balai.transform.position + new Vector3(14f, 0, -14f)));
                _p.Kamera.KeTitik(roziq.transform.position + new Vector3(4f, 0, -4f));
                _p.Kamera.Jarak = 12f;
                yield return PermainanUji.Bingkai(36);
                _p.Kamera.KeTitik(roziq.transform.position);
                yield return Ambil(kanvas, "4-berjalan-a");
                yield return PermainanUji.Bingkai(9);
                _p.Kamera.KeTitik(roziq.transform.position);
                yield return Ambil(kanvas, "4-berjalan-b");
                roziq.Berhenti();

                // 5. menyerang: Roziq melawan dua prajurit musuh
                var medan = _p.Peta.TitikJalan(balai.transform.position + new Vector3(20f, 0, -20f));
                roziq.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(medan);
                var lawan = new Unit[2];
                for (int i = 0; i < 2; i++)
                {
                    lawan[i] = d.BuatUnit("prajurit", d.Musuh, _p.Peta.TitikJalan(medan + new Vector3(1.6f, 0, i * 1.8f - 0.9f)));
                    lawan[i].Kebal = true;
                }
                _p.Kamera.KeTitik(medan);
                _p.Kamera.Jarak = 10f;
                yield return PermainanUji.Bingkai(40);
                for (int i = 0; i < 4; i++)
                {
                    yield return PermainanUji.Bingkai(11);
                    yield return Ambil(kanvas, "5-serang-" + (char)('a' + i));
                }

                // 6. gugur: rebah di tanah
                roziq.Kebal = false;
                roziq.Kena(99999f);
                _p.Kamera.KeTitik(medan);
                yield return PermainanUji.Bingkai(80);
                yield return Ambil(kanvas, "6-rebah");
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
            _rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { name = "TangkapanRoziq" };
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
            var jalur = Path.Combine(_folder, "roziq-model-" + nama + ".png");
            File.WriteAllBytes(jalur, tekstur.EncodeToPNG());
            Object.Destroy(tekstur);
            Debug.Log("Tangkapan: " + jalur);
        }
    }
}
