using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using AsSiyadah.Dialog;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace AsSiyadah.Tests.TampilanUji
{
    /// <summary>
    /// Tangkapan layar peta kampanye bergaya futuristik dan dialog hasil ke <c>docs/grafis/unity-ui-kampanye-*.png</c> dan <c>unity-ui-dialog-*.png</c>.
    /// BUKAN uji biasa ([Explicit]). Jalankan: <c>unity test unity/AsSiyadah --mode PlayMode --filter "TangkapanKampanye" --output C:/w/_hasil/uilayar-foto.xml</c>.
    /// Kanvas dirender ke RenderTexture seukuran layar yang dituju (Screen Space Camera, skala Expand 1600x900 diatur sendiri).
    /// </summary>
    [Explicit("Menulis PNG ke docs/grafis; jalankan dengan filter TangkapanKampanye")]
    [Category("Tangkapan")]
    public class TangkapanKampanye
    {
        private string _berkas;
        private GameObject _akar;
        private RenderTexture _rt;

        [SetUp]
        public void Siapkan()
        {
            Sesi.Setel();
            _berkas = Path.Combine(Application.temporaryCachePath, "tangkapan_kampanye_" + Guid.NewGuid().ToString("N") + ".json");
            ProgresKampanye.Berkas = _berkas;
        }

        [TearDown]
        public void Bersihkan()
        {
            if (_akar != null) UnityEngine.Object.DestroyImmediate(_akar);
            if (_rt != null) _rt.Release();
            ProgresKampanye.Berkas = null;
            if (File.Exists(_berkas)) File.Delete(_berkas);
            Sesi.Setel();
        }

        private IEnumerator Foto(int lebar, int tinggi, string berkas, Action<RectTransform, Transform> bangun, Action<RectTransform> sesudah = null)
        {
            _akar = new GameObject("AkarTangkapan");
            var kamGo = new GameObject("Kamera");
            kamGo.transform.SetParent(_akar.transform, false);
            var kamera = kamGo.AddComponent<Camera>();
            kamera.clearFlags = CameraClearFlags.SolidColor;
            kamera.backgroundColor = new Color(0.039f, 0.067f, 0.157f);
            kamera.orthographic = true;
            _rt = new RenderTexture(lebar, tinggi, 24, RenderTextureFormat.ARGB32) { name = "TangkapanKampanye" };
            kamera.targetTexture = _rt;

            var ui = UiBantu.BuatKanvas(_akar.transform, out var kanvas);
            UnityEngine.Object.DestroyImmediate(kanvas.GetComponent<CanvasScaler>());
            kanvas.renderMode = RenderMode.ScreenSpaceCamera;
            kanvas.worldCamera = kamera;
            kanvas.planeDistance = 1f;
            kanvas.scaleFactor = Mathf.Min(lebar / UiBantu.LebarAcuan, tinggi / UiBantu.TinggiAcuan);   // sama dengan CanvasScaler Expand

            bangun(ui, _akar.transform);
            yield return null;
            Canvas.ForceUpdateCanvases();
            sesudah?.Invoke(ui);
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
            var jalur = Path.Combine(folder, berkas + ".png");
            File.WriteAllBytes(jalur, tekstur.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tekstur);
            Debug.Log("Tangkapan: " + jalur);
            UnityEngine.Object.DestroyImmediate(_akar);
            _akar = null;
            _rt.Release();
            _rt = null;
        }

        private IEnumerator Peta(int lebar, int tinggi, string nama, IList<string> dikuasai, string pilihan, string sorot = "")
        {
            Sesi.Dikuasai = new List<string>(dikuasai);
            PetaKampanye peta = null;
            yield return Foto(lebar, tinggi, "unity-ui-kampanye-" + nama, (ui, akar) =>
            {
                peta = new PetaKampanye { KePertempuran = () => { } };
                peta.Bangun(akar, ui);
                if (!string.IsNullOrEmpty(pilihan)) peta.Pilih(pilihan);
                if (!string.IsNullOrEmpty(sorot)) peta.GambarDaerah.DaerahSorot = sorot;
            }, ui => peta.GambarDaerah.Segarkan());
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator FotoPeta()
        {
            var awal = new[] { "lamongan" };
            yield return Peta(1600, 900, "1600x900", awal, "");
            yield return Peta(2560, 1080, "2560x1080", awal, "");
            yield return Peta(1000, 640, "1000x640", awal, "");
            var maju = new[] { "lamongan", "tuban", "gresik", "bojonegoro", "jombang", "mojokerto", "surabaya", "sidoarjo", "kota_mojokerto", "malang", "pasuruan" };
            yield return Peta(1600, 900, "1600x900-maju", maju, "kediri", "madiun");
            yield return Peta(2560, 1080, "2560x1080-maju", maju, "sumenep");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator FotoDialog()
        {
            var statistik = new (string, string)[] { ("WAKTU PERTEMPURAN", "24:18"), ("UNIT HILANG", "34 / 218"), ("DAERAH DIKUASAI", "13 / 38") };
            yield return Foto(1600, 900, "unity-ui-dialog-menang", (ui, akar) =>
                IsiDialogHasil(ui, true, statistik));
            yield return Foto(1600, 900, "unity-ui-dialog-kalah", (ui, akar) =>
                IsiDialogHasil(ui, false, statistik));
            yield return Foto(1600, 900, "unity-ui-dialog-konfirmasi", (ui, akar) =>
                DialogKonfirmasi.Buat(ui, "Tanya", "SERANG DAERAH", "Serang daerah ini?", "Serang", "Batal", null, null, false));
        }

        private static void IsiDialogHasil(RectTransform ui, bool menang, IReadOnlyList<(string Label, string Nilai)> baris)
        {
            AsSiyadah.Dialog.DialogHasil.Tampilkan(ui, menang, baris, () => { }, () => { });
        }
    }
}
