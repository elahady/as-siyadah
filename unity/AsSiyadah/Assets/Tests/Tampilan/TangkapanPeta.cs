using System.Collections;
using System.Collections.Generic;
using System.IO;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace AsSiyadah.Tests.TampilanUji
{
    /// <summary>
    /// Tangkapan layar peta kampanye 38 daerah ke <c>docs/grafis/unity-peta-jatim-*.png</c>. BUKAN uji biasa ([Explicit]). Jalankan:
    /// <c>unity test unity/AsSiyadah --mode PlayMode --filter "TangkapanPeta" --output C:/w/_hasil/peta.xml</c>.
    /// Layar kampanye dirender ke RenderTexture seukuran layar yang dituju; kanvas dipindah ke Screen Space Camera dan skalanya diatur
    /// sendiri (mode Expand 1600x900), jadi hasilnya sama dengan jendela sungguhan berukuran itu.
    /// </summary>
    [Explicit("Menulis PNG ke docs/grafis; jalankan dengan filter TangkapanPeta")]
    [Category("Tangkapan")]
    public class TangkapanPeta
    {
        private string _berkas;
        private GameObject _akar;
        private RenderTexture _rt;

        [SetUp]
        public void Siapkan()
        {
            Sesi.Setel();
            _berkas = Path.Combine(Application.temporaryCachePath, "tangkapan_peta_" + System.Guid.NewGuid().ToString("N") + ".json");
            ProgresKampanye.Berkas = _berkas;
        }

        [TearDown]
        public void Bersihkan()
        {
            if (_akar != null) Object.DestroyImmediate(_akar);
            if (_rt != null) _rt.Release();
            ProgresKampanye.Berkas = null;
            if (File.Exists(_berkas)) File.Delete(_berkas);
            Sesi.Setel();
        }

        private IEnumerator Foto(int lebar, int tinggi, string nama, IList<string> dikuasai, string pilihan)
        {
            Sesi.Dikuasai = new List<string>(dikuasai);
            _akar = new GameObject("AkarTangkapan");
            var kamGo = new GameObject("Kamera");
            kamGo.transform.SetParent(_akar.transform, false);
            var kamera = kamGo.AddComponent<Camera>();
            kamera.clearFlags = CameraClearFlags.SolidColor;
            kamera.backgroundColor = Color.black;
            kamera.orthographic = true;
            _rt = new RenderTexture(lebar, tinggi, 24, RenderTextureFormat.ARGB32) { name = "TangkapanPeta" };
            kamera.targetTexture = _rt;

            var ui = UiBantu.BuatKanvas(_akar.transform, out var kanvas);
            Object.DestroyImmediate(kanvas.GetComponent<CanvasScaler>());
            kanvas.renderMode = RenderMode.ScreenSpaceCamera;
            kanvas.worldCamera = kamera;
            kanvas.planeDistance = 1f;
            kanvas.scaleFactor = Mathf.Min(lebar / UiBantu.LebarAcuan, tinggi / UiBantu.TinggiAcuan);   // sama dengan CanvasScaler Expand

            var peta = new PetaKampanye { KePertempuran = () => { } };
            peta.Bangun(_akar.transform, ui);
            if (!string.IsNullOrEmpty(pilihan)) peta.Pilih(pilihan);
            yield return null;
            Canvas.ForceUpdateCanvases();
            peta.GambarDaerah.Segarkan();
            yield return null;
            Canvas.ForceUpdateCanvases();
            kamera.Render();

            var lama = RenderTexture.active;
            RenderTexture.active = _rt;
            var tekstur = new Texture2D(lebar, tinggi, TextureFormat.RGB24, false);
            tekstur.ReadPixels(new Rect(0, 0, lebar, tinggi), 0, 0);
            tekstur.Apply();
            RenderTexture.active = lama;
            var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "docs", "grafis"));
            Directory.CreateDirectory(folder);
            var jalur = Path.Combine(folder, "unity-peta-jatim-" + nama + ".png");
            File.WriteAllBytes(jalur, tekstur.EncodeToPNG());
            Object.DestroyImmediate(tekstur);
            Debug.Log("Tangkapan: " + jalur + " (ruang peta " + peta.GambarDaerah.GetComponent<RectTransform>().rect.size + ")");
            Object.DestroyImmediate(_akar);
            _akar = null;
            _rt.Release();
            _rt = null;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator PetaJatim()
        {
            var awal = new[] { "lamongan" };
            yield return Foto(1600, 900, "1600x900", awal, "");
            yield return Foto(3440, 1440, "3440x1440", awal, "");
            yield return Foto(1000, 640, "1000x640", awal, "");

            // Kampanye berjalan: sebagian daerah dikuasai, kota enklaf terpilih.
            var maju = new[] { "lamongan", "tuban", "gresik", "bojonegoro", "jombang", "mojokerto", "surabaya", "sidoarjo", "kota_mojokerto", "malang", "pasuruan" };
            yield return Foto(1600, 900, "1600x900-maju", maju, "kota_malang");
            yield return Foto(3440, 1440, "3440x1440-maju", maju, "sumenep");
        }
    }
}
