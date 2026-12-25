using System.Collections;
using System.IO;
using AsSiyadah.Inti;
using AsSiyadah.Tampilan;
using AsSiyadah.Tempur;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AsSiyadah.Tests.TampilanUji
{
    /// <summary>
    /// Tangkapan layar integrasi UI (HUD + minimap Jatim + layar akhir + menu jeda) pada tiga ukuran: 1600x900, 2560x1080, 1000x640,
    /// ke <c>docs/grafis/integrasi-ui-*.png</c>. BUKAN uji biasa ([Explicit]); jalankan dengan filter TangkapanIntegrasi.
    /// Kamera merender ke RenderTexture seukuran yang dituju dan kanvas dipindah ke Screen Space Camera (CanvasScaler tetap aktif),
    /// jadi tanpa menjalankan .exe dan tanpa mengubah pengaturan layar.
    /// </summary>
    [Explicit("Menulis PNG ke docs/grafis; jalankan dengan filter TangkapanIntegrasi")]
    [Category("Tangkapan")]
    public class TangkapanIntegrasi
    {
        private static readonly Vector2Int[] Ukuran = { new Vector2Int(1600, 900), new Vector2Int(2560, 1080), new Vector2Int(1000, 640) };

        private PermainanUji _p;
        private RenderTexture _rt;
        private string _folder;

        [SetUp]
        public void Siapkan()
        {
            _folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "docs", "grafis"));
            Directory.CreateDirectory(_folder);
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

        private IEnumerator Mulai(ModeMedan mode)
        {
            _p = PermainanUji.Mulai(false, mode);
            yield return PermainanUji.Bingkai(200);
        }

        private IEnumerator Ke(Canvas kanvas, Vector2Int u)
        {
            if (_rt != null) _rt.Release();
            _rt = new RenderTexture(u.x, u.y, 24, RenderTextureFormat.ARGB32) { name = "TangkapanIntegrasi" };
            var kamera = _p.Kamera.Kamera;
            kamera.targetTexture = _rt;
            kanvas.renderMode = RenderMode.ScreenSpaceCamera;
            kanvas.worldCamera = kamera;
            kanvas.planeDistance = 1f;
            for (int i = 0; i < 30; i++) yield return null;
        }

        private IEnumerator Foto(string nama, Vector2Int u)
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            _p.Kamera.Kamera.Render();
            var lama = RenderTexture.active;
            RenderTexture.active = _rt;
            var tekstur = new Texture2D(u.x, u.y, TextureFormat.RGB24, false);
            tekstur.ReadPixels(new Rect(0, 0, u.x, u.y), 0, 0);
            tekstur.Apply();
            RenderTexture.active = lama;
            var jalur = Path.Combine(_folder, "integrasi-ui-" + nama + "-" + u.x + "x" + u.y + ".png");
            File.WriteAllBytes(jalur, tekstur.EncodeToPNG());
            Object.Destroy(tekstur);
            Debug.Log("Tangkapan: " + jalur);
        }

        private Canvas KanvasUtama() => _p.Utama.UiAkar.GetComponentInParent<Canvas>();

        [UnityTest]
        public IEnumerator HudJatimDenganMinimapDanLayarAkhir()
        {
            yield return Mulai(ModeMedan.Jatim);
            var d = _p.Dunia;
            foreach (var u in d.DaftarUnit)
                if (u.Tim == d.Pemain && u.Jenis == "warga") u.Terpilih = true;
            foreach (var ukuran in Ukuran)
            {
                yield return Ke(KanvasUtama(), ukuran);
                yield return Foto("jatim-hud", ukuran);

                var akhir = LayarAkhir.Tampilkan(_p.Utama.UiAkar,
                    new HasilAkhir { Menang = true, Waktu = 1458f, UnitHilang = 34, DaerahDikuasai = 38 }, null, () => { });
                yield return null;
                yield return Foto("jatim-menang", ukuran);
                Object.DestroyImmediate(akhir.gameObject);

                akhir = LayarAkhir.Tampilkan(_p.Utama.UiAkar,
                    new HasilAkhir { Menang = false, Waktu = 312f, UnitHilang = 7, DaerahDikuasai = 3 }, null, () => { });
                yield return null;
                yield return Foto("jatim-kalah", ukuran);
                Object.DestroyImmediate(akhir.gameObject);
            }
        }

        [UnityTest]
        public IEnumerator HudArenaDanMenuJeda()
        {
            yield return Mulai(ModeMedan.Arena);
            var d = _p.Dunia;
            d.BuatBangunan("barak", d.Pemain, new Vector3(-12, 0, 34));
            _p.Kamera.transform.position = new Vector3(0f, 0f, 30f);
            _p.Kamera.Jarak = 26f;
            foreach (var u in d.DaftarUnit)
                if (u.Tim == d.Pemain && u.Jenis == "warga") u.Terpilih = true;
            yield return PermainanUji.Bingkai(40);
            foreach (var ukuran in Ukuran)
            {
                yield return Ke(KanvasUtama(), ukuran);
                yield return Foto("arena-hud", ukuran);
            }
            var menu = MenuJeda.Buat();
            menu.Buka();
            for (int i = 0; i < 30; i++) yield return null;
            foreach (var ukuran in Ukuran)
            {
                yield return Ke(menu.GetComponentInChildren<Canvas>(true), ukuran);
                yield return Foto("menu-jeda", ukuran);
            }
            menu.Tutup();
        }
    }
}
