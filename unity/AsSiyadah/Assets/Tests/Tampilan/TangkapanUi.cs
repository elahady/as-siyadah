using System.Collections;
using System.IO;
using AsSiyadah.Inti;
using AsSiyadah.Tampilan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AsSiyadah.Tests.TampilanUji
{
    /// <summary>
    /// Tangkapan layar UI futuristik (1600x900) ke <c>docs/grafis/ui-*.png</c>: HUD tanpa pilihan, HUD dengan warga terpilih (menu bangun),
    /// HUD dengan balai kota terpilih, dan menu jeda. BUKAN uji biasa ([Explicit]); jalankan dengan filter TangkapanUi.
    /// Caranya sama dengan <see cref="TangkapanLayar"/>: kamera merender ke RenderTexture, kanvas UI dipindah ke Screen Space Camera.
    /// </summary>
    [Explicit("Menulis PNG ke docs/grafis; jalankan dengan filter TangkapanUi")]
    [Category("Tangkapan")]
    public class TangkapanUi
    {
        private const int Lebar = 1600;
        private const int Tinggi = 900;

        private PermainanUji _p;
        private RenderTexture _rt;
        private string _folder;

        [UnitySetUp]
        public IEnumerator Siapkan()
        {
            _folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "docs", "grafis"));
            Directory.CreateDirectory(_folder);
            _p = PermainanUji.Mulai(false);
            yield return PermainanUji.Bingkai(250);
            _rt = new RenderTexture(Lebar, Tinggi, 24, RenderTextureFormat.ARGB32) { name = "TangkapanUi" };
            var kamera = _p.Kamera.Kamera;
            kamera.targetTexture = _rt;
            Ke(_p.Utama.UiAkar.GetComponentInParent<Canvas>(), kamera);
        }

        [TearDown]
        public void Bersihkan()
        {
            Time.timeScale = 1f;
            var jeda = Object.FindAnyObjectByType<MenuJeda>();
            if (jeda != null) Object.DestroyImmediate(jeda.gameObject);
            if (_p != null && _p.Kamera != null && _p.Kamera.Kamera != null) _p.Kamera.Kamera.targetTexture = null;
            _p?.Selesai();
            _p = null;
            if (_rt != null) _rt.Release();
        }

        private static void Ke(Canvas kanvas, Camera kamera)
        {
            kanvas.renderMode = RenderMode.ScreenSpaceCamera;
            kanvas.worldCamera = kamera;
            kanvas.planeDistance = 1f;
        }

        private IEnumerator Foto(string nama)
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            _p.Kamera.Kamera.Render();
            var lama = RenderTexture.active;
            RenderTexture.active = _rt;
            var tekstur = new Texture2D(Lebar, Tinggi, TextureFormat.RGB24, false);
            tekstur.ReadPixels(new Rect(0, 0, Lebar, Tinggi), 0, 0);
            tekstur.Apply();
            RenderTexture.active = lama;
            var jalur = Path.Combine(_folder, "ui-" + nama + ".png");
            File.WriteAllBytes(jalur, tekstur.EncodeToPNG());
            Object.Destroy(tekstur);
            Debug.Log("Tangkapan: " + jalur);
        }

        [UnityTest]
        public IEnumerator HudDanMenuJeda()
        {
            var d = _p.Dunia;
            d.BuatBangunan("barak", d.Pemain, new Vector3(-12, 0, 34));
            d.BuatBangunan("rumah", d.Pemain, new Vector3(-6, 0, 24));
            _p.Kamera.transform.position = new Vector3(0f, 0f, 30f);
            _p.Kamera.Jarak = 26f;
            yield return PermainanUji.Bingkai(60);
            yield return Foto("hud-kosong");

            foreach (var u in d.DaftarUnit)
                if (u.Tim == d.Pemain && u.Jenis == "warga") u.Terpilih = true;
            yield return PermainanUji.Bingkai(40);
            yield return Foto("hud-warga");

            foreach (var u in d.DaftarUnit) u.Terpilih = false;
            foreach (var b in d.DaftarBangunan)
                if (b.Tim == d.Pemain && b.Jenis == "balai_kota") { _p.Pilihan.BangunanTerpilih = b; b.Terpilih = true; break; }
            yield return PermainanUji.Bingkai(40);
            yield return Foto("hud-balai");

            _p.Pilihan.BangunanTerpilih = null;
            foreach (var b in d.DaftarBangunan) b.Terpilih = false;
            var menu = MenuJeda.Buat();
            Ke(menu.GetComponentInChildren<Canvas>(true), _p.Kamera.Kamera);
            menu.Buka();
            for (int i = 0; i < 30; i++) yield return null;   // masuk memakai waktu tak berskala
            yield return Foto("menu-jeda");
            menu.Tutup();
        }

    }
}
