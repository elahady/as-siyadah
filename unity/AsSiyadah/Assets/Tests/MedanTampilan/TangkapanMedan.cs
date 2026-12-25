using System.Collections;
using System.IO;
using AsSiyadah.Inti;
using AsSiyadah.Tests;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace AsSiyadah.Tests.MedanTampilanUji
{
    /// <summary>
    /// Tangkapan layar tampilan medan Jatim (paket G) ke <c>docs/grafis/medan-tampilan-*.png</c>. BUKAN uji biasa ([Explicit]):
    /// <c>unity test ... --filter TangkapanMedan</c>. Resolusi lewat RenderTexture (bukan jendela), HUD ikut lewat kanvas Screen Space Camera.
    /// </summary>
    [Explicit("Menulis PNG ke docs/grafis; jalankan dengan filter TangkapanMedan")]
    [Category("Tangkapan")]
    public sealed class TangkapanMedan
    {
        private static readonly Vector2Int[] Ukuran = { new Vector2Int(1600, 900), new Vector2Int(3440, 1440) };

        [UnityTest]
        public IEnumerator Semua()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("tanpa perangkat grafis");
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "docs", "grafis"));
            Directory.CreateDirectory(folder);
            var p = PermainanUji.Mulai(false, ModeMedan.Jatim);
            RenderTexture rt = null;
            try
            {
                yield return PermainanUji.Bingkai(40);
                var d = p.Dunia;
                var lam = Medan.Pusat("lamongan");
                foreach (var jenis in new[] { "rumah", "barak", "menara" })
                    d.BuatBangunan(jenis, d.Pemain, lam + new Vector3(jenis == "rumah" ? 30 : jenis == "barak" ? -30 : 0, 0, jenis == "menara" ? 40 : 25));
                var kanvas = p.Utama.UiAkar.GetComponentInParent<Canvas>();
                foreach (var u in Ukuran)
                {
                    rt = new RenderTexture(u.x, u.y, 24, RenderTextureFormat.ARGB32) { name = "Tangkapan" };
                    var kamera = p.Kamera.Kamera;
                    kamera.targetTexture = rt;
                    kanvas.renderMode = RenderMode.ScreenSpaceCamera;
                    kanvas.worldCamera = kamera;
                    kanvas.planeDistance = 1f;
                    string akhiran = "-" + u.x + "x" + u.y;
                    foreach (var langkah in Adegan(p))
                    {
                        yield return langkah.Item1;
                        yield return Ambil(p, rt, Path.Combine(folder, "medan-tampilan-" + langkah.Item2 + akhiran + ".png"));
                    }
                    kamera.targetTexture = null;
                    rt.Release();
                    Object.Destroy(rt);
                    rt = null;
                }
            }
            finally
            {
                if (p.Kamera != null && p.Kamera.Kamera != null) p.Kamera.Kamera.targetTexture = null;
                p.Selesai();
                if (rt != null) rt.Release();
            }
        }

        private static System.Collections.Generic.IEnumerable<(IEnumerator, string)> Adegan(PermainanUji p)
        {
            p.Kamera.KeTitik(Medan.Pusat("lamongan"));
            p.Kamera.Jarak = 40f;
            yield return (PermainanUji.Bingkai(15), "1-awal-lamongan");
            p.Kamera.Jarak = 120f;
            yield return (PermainanUji.Bingkai(15), "2-lamongan-sedang");
            p.Kamera.KeTitik(Medan.Pusat("malang"));
            for (int i = 0; i < 14; i++) p.Kamera.Zoom(1);
            yield return (PermainanUji.Bingkai(20), "3-zoom-malang");
            var sura = (Medan.SuramaduBangkalan + Medan.SuramaduSurabaya) * 0.5f;
            p.Kamera.KeTitik(sura);
            p.Kamera.Jarak = 90f;
            yield return (PermainanUji.Bingkai(20), "4-suramadu");
            p.Kamera.PetaPenuh();
            yield return (PermainanUji.Bingkai(20), "5-peta-penuh");
            p.Dunia.Wilayah.Rebut("tuban");
            p.Dunia.Wilayah.Rebut("bojonegoro");
            p.Dunia.Wilayah.Rebut("gresik");
            yield return (PermainanUji.Bingkai(20), "6-sesudah-rebut-awal-animasi");
            yield return (PermainanUji.Bingkai(120), "7-sesudah-rebut-peta-penuh");
            p.Kamera.KeTitik(Medan.Pusat("tuban"));
            p.Kamera.Jarak = 260f;
            yield return (PermainanUji.Bingkai(20), "8-tuban-milikmu-260m");
            p.Kamera.Jarak = 60f;
            yield return (PermainanUji.Bingkai(20), "9-tuban-milikmu-dekat");
        }

        private static IEnumerator Ambil(PermainanUji p, RenderTexture rt, string berkas)
        {
            // Render manual (WaitForEndOfFrame tidak pernah datang di Editor batch tanpa jendela Game view).
            yield return null;
            Canvas.ForceUpdateCanvases();
            p.Kamera.Kamera.Render();
            var lama = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = lama;
            File.WriteAllBytes(berkas, tex.EncodeToPNG());
            Object.Destroy(tex);
        }
    }
}
