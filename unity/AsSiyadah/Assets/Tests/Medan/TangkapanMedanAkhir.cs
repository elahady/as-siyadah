using System.Collections;
using System.Collections.Generic;
using System.IO;
using AsSiyadah.Inti;
using AsSiyadah.Penghuni;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.TestTools;

namespace AsSiyadah.Tests.MedanUji
{
    /// <summary>
    /// Tangkapan layar medan Jatim akhir (paket F, dengan HUD, minimap, pesan) ke <c>docs/grafis/medan-jatim-akhir-*.png</c>
    /// pada 1600x900, 2560x1080, dan 1000x640. BUKAN uji biasa ([Explicit]): <c>--filter TangkapanMedanAkhir</c>.
    /// Kamera merender ke RenderTexture seukuran target dan kanvas dipindah ke Screen Space Camera: tidak menjalankan .exe,
    /// tidak mengubah pengaturan layar atau registri.
    /// </summary>
    [Explicit("Menulis PNG ke docs/grafis; jalankan dengan filter TangkapanMedanAkhir")]
    [Category("Tangkapan")]
    public sealed class TangkapanMedanAkhir
    {
        private static readonly Vector2Int Besar = new Vector2Int(1600, 900), Lebar = new Vector2Int(2560, 1080), Kecil = new Vector2Int(1000, 640);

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
                var penjaga = d.AmbilModul<PenjagaDaerah>();
                var kanvas = _p.Utama.UiAkar.GetComponentInParent<Canvas>();
                var semua = new[] { Besar, Lebar, Kecil };
                var sendiri = new[] { Besar };

                // 1. awal permainan di Lamongan (warga terpilih: panel bangun tampil)
                foreach (var u in d.DaftarUnit) if (u.Tim == d.Pemain && u.Jenis == "warga") u.Terpilih = true;
                _p.Kamera.KeTitik(Medan.Pusat("lamongan"));
                _p.Kamera.Jarak = 40f;
                yield return PermainanUji.Bingkai(120);
                yield return Ambil(kanvas, "1-awal-lamongan", semua);
                foreach (var u in d.DaftarUnit) u.Terpilih = false;

                // 2. markas lawan tingkat rendah (Tuban) dari dekat
                foreach (var r in new List<RekamDaerah>(penjaga.Daftar)) penjaga.Redam(r.Kunci);
                _p.Kamera.KeTitik(Medan.Pusat("tuban") + new Vector3(0f, 0f, -20f));
                _p.Kamera.Jarak = 70f;
                penjaga.Aktifkan("tuban");
                yield return PermainanUji.Bingkai(150);
                yield return Ambil(kanvas, "2-markas-tuban", sendiri);

                // 3. Jembatan Suramadu
                _p.Kamera.KeTitik((Medan.SuramaduBangkalan + Medan.SuramaduSurabaya) * 0.5f);
                _p.Kamera.Jarak = 90f;
                yield return PermainanUji.Bingkai(90);
                yield return Ambil(kanvas, "3-suramadu", sendiri);

                // 4. peta penuh (38 daerah, minimap)
                _p.Kamera.PetaPenuh();
                yield return PermainanUji.Bingkai(90);
                yield return Ambil(kanvas, "4-peta-penuh", semua);

                // 5. markas bos tingkat 7 dan pesan segel
                foreach (var r in new List<RekamDaerah>(penjaga.Daftar)) penjaga.Redam(r.Kunci);
                var bosPusat = Medan.Pusat("mojokerto");
                _p.Kamera.KeTitik(bosPusat + new Vector3(0f, 0f, -30f));
                _p.Kamera.Jarak = 80f;
                penjaga.Aktifkan("mojokerto");
                yield return PermainanUji.Bingkai(200);
                var bos = penjaga.Balai("mojokerto");
                Assert.IsNotNull(bos);
                var peninjau = d.BuatUnit("prajurit", d.Pemain, bos.Posisi + new Vector3(0f, 0f, -26f));
                peninjau.Kebal = true;
                yield return PermainanUji.Bingkai(100);
                yield return Ambil(kanvas, "5-bos-mojokerto-tersegel", semua);
                if (Entitas.Sah(peninjau)) d.Lepas(peninjau);

                // 6. sesudah merebut Tuban (balai lawan runtuh): selimut biru, bangunan milik pemain, pesan
                foreach (var r in new List<RekamDaerah>(penjaga.Daftar)) penjaga.Redam(r.Kunci);
                _p.Kamera.KeTitik(Medan.Pusat("tuban") + new Vector3(0f, 0f, -20f));
                _p.Kamera.Jarak = 120f;
                penjaga.Aktifkan("tuban");
                yield return PermainanUji.Bingkai(150);
                var balai = penjaga.Balai("tuban");
                Assert.IsNotNull(balai);
                balai.Kena(1e7f);
                yield return PermainanUji.Bingkai(100);
                yield return Ambil(kanvas, "6-sesudah-rebut-tuban", sendiri);
                _p.Kamera.PetaPenuh();
                yield return PermainanUji.Bingkai(60);
                yield return Ambil(kanvas, "7-peta-penuh-sesudah-rebut", sendiri);
            }
            finally
            {
                if (_p != null && _p.Kamera != null && _p.Kamera.Kamera != null) _p.Kamera.Kamera.targetTexture = null;
                _p?.Selesai();
                _p = null;
                if (_rt != null) _rt.Release();
            }
        }

        private IEnumerator Ambil(Canvas kanvas, string nama, Vector2Int[] ukuran)
        {
            foreach (var u in ukuran)
            {
                if (_rt != null) _rt.Release();
                _rt = new RenderTexture(u.x, u.y, 24, RenderTextureFormat.ARGB32) { name = "TangkapanMedanAkhir" };
                var kamera = _p.Kamera.Kamera;
                kamera.targetTexture = _rt;
                kanvas.renderMode = RenderMode.ScreenSpaceCamera;
                kanvas.worldCamera = kamera;
                kanvas.planeDistance = Mathf.Max(1f, kamera.nearClipPlane + 1f);   // zoom jauh menaikkan nearClip; kanvas harus di depannya
                for (int i = 0; i < 30; i++) yield return null;
                yield return null;
                Canvas.ForceUpdateCanvases();
                kamera.Render();
                var lama = RenderTexture.active;
                RenderTexture.active = _rt;
                var tekstur = new Texture2D(u.x, u.y, TextureFormat.RGB24, false);
                tekstur.ReadPixels(new Rect(0, 0, u.x, u.y), 0, 0);
                tekstur.Apply();
                RenderTexture.active = lama;
                var jalur = Path.Combine(_folder, "medan-jatim-akhir-" + nama + "-" + u.x + "x" + u.y + ".png");
                File.WriteAllBytes(jalur, tekstur.EncodeToPNG());
                Object.Destroy(tekstur);
                Debug.Log("Tangkapan: " + jalur);
            }
        }
    }
}
