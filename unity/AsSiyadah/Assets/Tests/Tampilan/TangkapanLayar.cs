using System.Collections;
using System.IO;
using AsSiyadah.Inti;
using AsSiyadah.Kontrak;
using AsSiyadah.Tampilan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AsSiyadah.Tests.TampilanUji
{
    /// <summary>
    /// Membuat tangkapan layar pertempuran (1600x900) ke <c>docs/grafis/unity-tampilan-*.png</c>. BUKAN uji biasa ([Explicit]): tidak ikut
    /// "unity test" tanpa filter. Jalankan:
    /// <c>unity test unity/AsSiyadah --mode PlayMode --filter "TangkapanLayar" --output C:/w/hasil-tangkapan.xml</c>.
    ///
    /// Cara kerja: kamera permainan merender ke RenderTexture 1600x900 dan kanvas UI dipindah ke Screen Space Camera pada kamera yang sama,
    /// jadi HUD ikut tergambar tanpa jendela Game view, dialog, atau perintah Editor tambahan. Waktu tetap 60 bingkai/detik
    /// (<see cref="PermainanUji"/>), jadi urutan adegan dapat diulang.
    /// </summary>
    [Explicit("Menulis PNG ke docs/grafis; jalankan dengan filter TangkapanLayar")]
    [Category("Tangkapan")]
    public class TangkapanLayar
    {
        private const int Lebar = 1600;
        private const int Tinggi = 900;

        private PermainanUji _p;
        private Dunia _d;
        private RenderTexture _rt;
        private string _folder;

        [UnitySetUp]
        public IEnumerator Siapkan()
        {
            _folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "docs", "grafis"));
            Directory.CreateDirectory(_folder);
            _p = PermainanUji.Mulai(false);
            _d = _p.Dunia;
            yield return PermainanUji.Bingkai(250);
            _rt = new RenderTexture(Lebar, Tinggi, 24, RenderTextureFormat.ARGB32) { name = "Tangkapan" };
            var kamera = _p.Kamera.Kamera;
            kamera.targetTexture = _rt;
            var kanvas = _p.Utama.UiAkar.GetComponentInParent<Canvas>();
            kanvas.renderMode = RenderMode.ScreenSpaceCamera;
            kanvas.worldCamera = kamera;
            kanvas.planeDistance = 1f;
        }

        [TearDown]
        public void Bersihkan()
        {
            if (_p != null && _p.Kamera != null && _p.Kamera.Kamera != null) _p.Kamera.Kamera.targetTexture = null;
            _p?.Selesai();
            _p = null;
            if (_rt != null) _rt.Release();
        }

        private Vector3 Aman(float x, float z) => _p.Peta.TitikJalan(new Vector3(x, 0, z));

        private IEnumerator Foto(string nama)
        {
            // Render manual (tanpa WaitForEndOfFrame: pada Editor tanpa jendela Game view bingkai-akhir tak pernah datang dan uji menggantung).
            yield return null;
            Canvas.ForceUpdateCanvases();
            _p.Kamera.Kamera.Render();
            var lama = RenderTexture.active;
            RenderTexture.active = _rt;
            var tekstur = new Texture2D(Lebar, Tinggi, TextureFormat.RGB24, false);
            tekstur.ReadPixels(new Rect(0, 0, Lebar, Tinggi), 0, 0);
            tekstur.Apply();
            RenderTexture.active = lama;
            var jalur = Path.Combine(_folder, "unity-tampilan-" + nama + ".png");
            File.WriteAllBytes(jalur, tekstur.EncodeToPNG());
            Object.Destroy(tekstur);
            Debug.Log("Tangkapan: " + jalur);
        }

        private void Bidik(float x, float z, float jarak, float yaw = 0f)
        {
            var rig = _p.Kamera;
            rig.transform.position = new Vector3(x, 0f, z);
            rig.Yaw = yaw;
            rig.Jarak = jarak;
        }

        private static IEnumerator Detik(float detik) => PermainanUji.Bingkai(Mathf.CeilToInt(detik * 60f));

        [UnityTest]
        public IEnumerator PertempuranDanEfek()
        {
            // Markas pemain dengan bangunan industri (asap cerobong) dan menara.
            _d.BuatBangunan("barak", _d.Pemain, new Vector3(-12, 0, 34));
            _d.BuatBangunan("bengkel", _d.Pemain, new Vector3(12, 0, 34));
            _d.BuatBangunan("rumah", _d.Pemain, new Vector3(-6, 0, 24));
            _d.BuatBangunan("menara", _d.Pemain, new Vector3(8, 0, 24));
            _d.BuatBangunan("barak", _d.Musuh, new Vector3(-12, 0, -36));
            _d.BuatBangunan("bengkel", _d.Musuh, new Vector3(12, 0, -36));
            _d.BuatBangunan("menara", _d.Musuh, new Vector3(0, 0, -26));
            for (int i = 0; i < 4; i++) _d.BuatUnit("warga", _d.Pemain, Aman(-4 + i * 2.2f, 27));
            yield return Detik(1.5f);
            Bidik(0f, 30f, 26f);
            yield return Detik(0.5f);
            yield return Foto("markas");

            // Dua pasukan bertemu di tengah peta.
            var pasukan = new System.Collections.Generic.List<Unit>();
            for (int i = 0; i < 8; i++)
            {
                pasukan.Add(_d.BuatUnit("prajurit", _d.Pemain, Aman(-9 + i * 2.5f, 12)));
                _d.BuatUnit(i % 3 == 0 ? "penembak" : "prajurit", _d.Musuh, Aman(-9 + i * 2.5f, -3));
            }
            pasukan.Add(_d.BuatUnit("tank", _d.Pemain, Aman(-3, 15)));
            pasukan.Add(_d.BuatUnit("meriam", _d.Pemain, Aman(4, 16)));
            _d.BuatUnit("tank", _d.Musuh, Aman(3, -6));
            yield return null;
            foreach (var u in pasukan) u.PerintahJalan(Aman(u.transform.position.x, -2));
            Bidik(0f, 4f, 24f);
            yield return Detik(3.2f);
            yield return Foto("pertempuran");
            yield return Detik(1.3f);
            yield return Foto("pertempuran-2");
            Bidik(0f, 2f, 15f, 0f);
            yield return Detik(1.0f);
            yield return Foto("pertempuran-dekat");

            // Bangunan hancur: debu, serpih, reruntuhan, guncangan kamera.
            var barak = _d.BuatBangunan("barak", _d.Musuh, new Vector3(-18, 0, -8));
            Bidik(-18f, -6f, 22f);
            yield return Detik(0.4f);
            barak.Kena(99999f);
            yield return Detik(0.6f);
            yield return Foto("runtuh");

            // Rudal nuklir dari peradaban sungguhan: bola api dan awan jamur, kilat putih lewat HUD.
            var per = _d.AmbilModul("peradaban") as IPeradaban;
            Assert.IsNotNull(per);
            _d.Pemain.Zaman = 4;
            _d.Pemain.Teknologi.Add("nuklir");
            _d.Pemain.Stok["uranium"] = 500;
            _d.Pemain.Stok["emas"] = 500;
            Bidik(0f, -4f, 34f);
            Assert.IsTrue(per.LuncurkanNuklir(_d.Pemain, new Vector3(0, 0, -8)));
            yield return Detik(Data.Nuklir.Jatuh + 0.05f);
            yield return Foto("nuklir-kilat");
            // Kilat putih Hud memudar dalam waktu NYATA (waktu tak berskala), sedangkan uji berjalan ratusan bingkai/detik nyata: tanpa ini
            // layar tetap putih pada tangkapan berikutnya. Padamkan lewat Hud supaya bola api dan awan jamur terlihat.
            ((Hud)_p.Utama.Dunia.AmbilModul<ModulTampilan>().Hud).KilatPutih(0.0001f);
            yield return Detik(1.0f);
            yield return Foto("nuklir-bola-api");
            yield return Detik(3.5f);
            yield return Foto("nuklir-awan-jamur");
        }
    }
}
