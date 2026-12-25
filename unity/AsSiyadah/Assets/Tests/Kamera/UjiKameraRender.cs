using System.Collections;
using System.IO;
using System.Text;
using AsSiyadah.Inti;
using AsSiyadah.Tampilan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace AsSiyadah.Tests
{
    /// <summary>
    /// Uji render kamera Jatim: presisi kedalaman (spike S3: dua bidang berjarak kecil dilihat dari 300-1500 m tanpa z-fighting) dan
    /// tangkapan layar ([Explicit], menulis PNG ke <c>docs/grafis/medan-kamera-*.png</c>).
    /// </summary>
    public sealed class UjiKameraRender
    {
        private static Material BuatBahan(Color warna)
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default");
            Assert.IsNotNull(sh, "ada shader tak-berlampu");
            var m = new Material(sh);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", warna);
            if (m.HasProperty("_Color")) m.SetColor("_Color", warna);
            m.color = warna;
            return m;
        }

        private static GameObject Bidang(string nama, float y, Color warna, float sisi)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = nama;
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.position = new Vector3(0, y, 0);
            go.transform.rotation = Quaternion.Euler(90, 0, 0);   // menghadap atas
            go.transform.localScale = new Vector3(sisi, sisi, 1);
            go.GetComponent<Renderer>().sharedMaterial = BuatBahan(warna);
            return go;
        }

        /// <summary>Pecahan piksel di tengah gambar yang berwarna bidang bawah (hijau) padahal seharusnya bidang atas (merah) menutupinya.</summary>
        private static float PecahanSalah(KameraRts kr, int bitKedalaman)
        {
            var rt = new RenderTexture(512, 288, bitKedalaman, RenderTextureFormat.ARGB32) { name = "UjiKedalaman" };
            var lama = RenderTexture.active;
            try
            {
                kr.Kamera.targetTexture = rt;
                kr.Kamera.clearFlags = CameraClearFlags.SolidColor;
                kr.Kamera.backgroundColor = Color.blue;
                kr.Kamera.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(512, 288, TextureFormat.RGBA32, false);
                tex.ReadPixels(new Rect(0, 0, 512, 288), 0, 0);
                tex.Apply();
                var px = tex.GetPixels32();
                Object.Destroy(tex);
                int salah = 0, total = 0;
                for (int y = 60; y < 228; y++)
                    for (int x = 100; x < 412; x++)
                    {
                        var c = px[y * 512 + x];
                        total++;
                        if (c.g > c.r) salah++;   // hijau (bawah) menembus merah (atas); biru = tanah belum tertutup (juga dihitung salah)
                        else if (c.b > c.r) salah++;
                    }
                return salah / (float)total;
            }
            finally
            {
                kr.Kamera.targetTexture = null;
                RenderTexture.active = lama;
                rt.Release();
                Object.Destroy(rt);
            }
        }

        [UnityTest]
        public IEnumerator PresisiKedalamanPadaZoomJauhTanpaZFighting()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("tanpa perangkat grafis");
            var akar = new GameObject("UjiKedalaman");
            try
            {
                var kr = akar.AddComponent<KameraRts>();
                kr.Luas = true;
                kr.GeserTepi = false;
                kr.BatasGeser = new Rect(-2000, -2000, 4000, 4000);
                Bidang("bawah", 0f, Color.green, 6000f);
                var atasList = new System.Collections.Generic.List<GameObject>();
                var laporan = new StringBuilder("\npemisahan(m) | jarak ");
                float[] jarak = { 300f, 700f, 1000f, 1500f };
                float[] pisah = { 0.01f, 0.02f, 0.05f, 0.1f, 0.2f, 0.5f, 1f };
                foreach (var j in jarak) laporan.Append(j.ToString("F0")).Append("m  ");
                laporan.AppendLine($"(depth {(SystemInfo.usesReversedZBuffer ? "reversed-Z" : "standar")}, {SystemInfo.graphicsDeviceType})");
                float terkecilBersih = float.MaxValue;
                yield return null;
                foreach (int bit in new[] { 24, 32 })
                {
                    laporan.AppendLine("-- RenderTexture depth " + bit + " bit");
                    foreach (var p in pisah)
                    {
                        foreach (var g in atasList) Object.Destroy(g);
                        atasList.Clear();
                        atasList.Add(Bidang("atas", p, Color.red, 6000f));
                        laporan.Append(p.ToString("F2").PadLeft(6)).Append("        ");
                        bool bersih = true;
                        foreach (var j in jarak)
                        {
                            kr.Jarak = j;
                            kr.transform.position = Vector3.zero;
                            kr.Jarak = j;
                            kr.Terapkan();
                            float s = PecahanSalah(kr, bit);
                            laporan.Append((s * 100f).ToString("F2").PadLeft(6)).Append("%  ");
                            if (s > 0.002f) bersih = false;
                        }
                        if (bersih && bit == 24) terkecilBersih = Mathf.Min(terkecilBersih, p);
                        laporan.AppendLine();
                        yield return null;
                    }
                }
                TestContext.Out.WriteLine(laporan.ToString());
                Debug.Log(laporan.ToString());
                // Bidang bertumpuk 0,5 m harus bersih pada semua jarak sampai 1500 m (lapisan wilayah/jembatan harus ≥ itu dari tanah).
                Assert.LessOrEqual(terkecilBersih, 0.5f, "pemisahan 0,5 m bersih pada 300-1500 m");
            }
            finally
            {
                foreach (var go in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                    if (go.name == "atas" || go.name == "bawah") Object.Destroy(go.gameObject);
                Object.Destroy(akar);
            }
        }

        // ------------------------------------------------------------------ tangkapan layar

        [Explicit("Menulis PNG ke docs/grafis; jalankan dengan filter TangkapanKameraJatim")]
        [Category("Tangkapan")]
        [UnityTest]
        public IEnumerator TangkapanKameraJatim()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) Assert.Ignore("tanpa perangkat grafis");
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "docs", "grafis"));
            Directory.CreateDirectory(folder);
            var p = PermainanUji.Mulai(false, ModeMedan.Jatim);
            RenderTexture rt = null;
            try
            {
                yield return PermainanUji.Bingkai(30);
                var d = p.Dunia;
                foreach (var jenis in new[] { "rumah", "barak" })
                    d.BuatBangunan(jenis, d.Pemain, Medan.Pusat("lamongan") + new Vector3(jenis == "rumah" ? 30 : -30, 0, 25));
                rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { name = "Tangkapan" };
                var kamera = p.Kamera.Kamera;
                kamera.targetTexture = rt;
                var kanvas = p.Utama.UiAkar.GetComponentInParent<Canvas>();
                kanvas.renderMode = RenderMode.ScreenSpaceCamera;
                kanvas.worldCamera = kamera;
                kanvas.planeDistance = 1f;
                yield return PermainanUji.Bingkai(10);

                yield return Ambil(p, rt, Path.Combine(folder, "medan-kamera-1-awal-lamongan.png"));
                p.Kamera.KeTitik(Medan.Pusat("malang"));
                for (int i = 0; i < 14; i++) p.Kamera.Zoom(1);
                yield return PermainanUji.Bingkai(20);
                yield return Ambil(p, rt, Path.Combine(folder, "medan-kamera-2-zoom-sedang-malang.png"));
                p.Kamera.PetaPenuh();
                yield return PermainanUji.Bingkai(20);
                yield return Ambil(p, rt, Path.Combine(folder, "medan-kamera-3-peta-penuh.png"));
                p.Dunia.Wilayah.Rebut("tuban");
                p.Dunia.Wilayah.Rebut("bojonegoro");
                p.Kamera.PetaPenuh();
                p.Kamera.KeTitik(Medan.Pusat("tuban"));
                yield return PermainanUji.Bingkai(20);
                yield return Ambil(p, rt, Path.Combine(folder, "medan-kamera-4-sesudah-rebut.png"));
            }
            finally
            {
                if (p.Kamera != null && p.Kamera.Kamera != null) p.Kamera.Kamera.targetTexture = null;
                p.Selesai();
                if (rt != null) rt.Release();
            }
        }

        private static IEnumerator Ambil(PermainanUji p, RenderTexture rt, string berkas)
        {
            yield return new WaitForEndOfFrame();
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
