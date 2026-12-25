using System.Collections;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using AsSiyadah.Tampilan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace AsSiyadah.Tests
{
    /// <summary>
    /// Kamera, minimap, dan label daerah di medan Jatim (paket B), memakai medan P0 (tanah datar) lewat <see cref="PermainanUji"/>.
    /// Arena dijaga tak berubah. Tiap uji membersihkan dunia di TearDown (juga mengembalikan <c>Sesi.Mode</c> ke Arena).
    /// </summary>
    public sealed class UjiKameraJatim
    {
        private PermainanUji _p;

        [TearDown]
        public void Bersihkan()
        {
            _p?.Selesai();
            _p = null;
        }

        private IEnumerator MulaiJatim()
        {
            _p = PermainanUji.Mulai(false, ModeMedan.Jatim);
            yield return PermainanUji.Bingkai(4);
        }

        private static Hud HudModul(PermainanUji p)
        {
            Hud hud = null;
            foreach (var m in p.Utama.ModulTerpasang)
                if (m is ModulTampilan tampilan) hud = tampilan.Hud as Hud;
            Assert.IsNotNull(hud, "modul tampilan memasang HUD");
            return hud;
        }

        private static MinimapJatim Mini(Hud hud)
        {
            Assert.IsNotNull(hud.Minimap, "Hud.Minimap terisi pada Jatim");
            var m = hud.Minimap.GetComponent<MinimapJatim>();
            Assert.IsNotNull(m, "komponen MinimapJatim");
            return m;
        }

        // ------------------------------------------------------------------ kamera

        [UnityTest]
        public IEnumerator ArenaTidakBerubah()
        {
            _p = PermainanUji.Mulai(true);   // arena
            yield return PermainanUji.Bingkai(3);
            var k = _p.Kamera;
            Assert.IsFalse(k.Luas);
            for (int i = 0; i < 60; i++) k.Zoom(1);
            Assert.AreEqual(KameraRts.JarakMaks, k.Jarak, 1e-4f, "zoom arena maks 60");
            for (int i = 0; i < 80; i++) k.Zoom(-1);
            Assert.AreEqual(KameraRts.JarakMin, k.Jarak, 1e-4f);
            yield return PermainanUji.Bingkai(2);
            Assert.AreEqual(0.3f, k.Kamera.nearClipPlane, 1e-4f);
            Assert.AreEqual(400f, k.Kamera.farClipPlane, 1e-4f);
            Assert.AreEqual(KameraRts.Sudut, k.SudutSaatIni);
            Assert.AreEqual(new Rect(-50, -50, 100, 100), k.BatasGeser);
            k.PetaPenuh();
            Assert.IsFalse(k.PetaPenuhAktif, "peta penuh hanya Jatim");
        }

        [UnityTest]
        public IEnumerator JatimZoomJauhDanDekatDenganNearFarMenyesuaikan()
        {
            yield return MulaiJatim();
            var k = _p.Kamera;
            Assert.IsTrue(k.Luas, "mode Jatim memberi kamera luas");
            Assert.AreEqual(40f, k.Jarak, 1e-4f, "awal Jarak 40");
            Assert.AreEqual(180f, k.Yaw, 1e-3f, "layar-atas = utara");
            for (int i = 0; i < 60; i++) k.Zoom(1);
            Assert.AreEqual(KameraRts.JarakMaksJatim, k.Jarak, 1e-3f, "zoom jauh sampai 1500");
            yield return PermainanUji.Bingkai(2);
            Assert.AreEqual(3f, k.Kamera.nearClipPlane, 1e-3f);
            Assert.GreaterOrEqual(k.Kamera.farClipPlane, 3000f);
            Assert.AreEqual(KameraRts.SudutJauh, k.SudutSaatIni, 1e-3f);
            float tinggi = k.Kamera.transform.position.y;
            Assert.That(tinggi, Is.InRange(1400f, 1500f), "tinggi pandang ±1450 m");
            for (int i = 0; i < 80; i++) k.Zoom(-1);
            yield return PermainanUji.Bingkai(2);
            Assert.AreEqual(KameraRts.JarakMin, k.Jarak, 1e-3f);
            Assert.AreEqual(0.3f, k.Kamera.nearClipPlane, 1e-3f);
            Assert.AreEqual(400f, k.Kamera.farClipPlane, 1e-3f);
            Assert.AreEqual(KameraRts.Sudut, k.SudutSaatIni, 1e-3f);
        }

        [UnityTest]
        public IEnumerator KameraTidakKeluarDariBentangPeta()
        {
            yield return MulaiJatim();
            var k = _p.Kamera;
            var batas = _p.Peta.BatasKamera;
            Assert.AreEqual(batas, k.BatasGeser);
            Assert.AreEqual(2120f, batas.width, 1e-2f, "peta + margin 60 m tiap sisi");

            k.transform.position = new Vector3(99999f, 0f, -99999f);
            yield return PermainanUji.Bingkai(2);
            var p = k.transform.position;
            Assert.AreEqual(batas.xMax, p.x, 1e-2f);
            Assert.AreEqual(batas.yMin, p.z, 1e-2f);

            for (int i = 0; i < 60; i++) k.Zoom(1);
            yield return PermainanUji.Bingkai(2);
            var efektif = KameraRts.BatasEfektif(batas, k.Jarak, true);
            p = k.transform.position;
            Assert.LessOrEqual(p.x, efektif.xMax + 1e-2f, "zoom jauh menjepit rig ke bentang yang menyempit");
            Assert.LessOrEqual(p.x, batas.center.x + batas.width * 0.5f * 0.36f);
            Assert.AreEqual(0f, p.y);
            for (int i = 0; i < 10; i++) { k.transform.position = new Vector3(-9e4f, 0f, 9e4f); yield return null; }
            p = k.transform.position;
            Assert.AreEqual(efektif.xMin, p.x, 1e-2f);
            Assert.AreEqual(efektif.yMax, p.z, 1e-2f);
        }

        [UnityTest]
        public IEnumerator PetaPenuhMemuatSeluruhPetaLaluKembali()
        {
            yield return MulaiJatim();
            var k = _p.Kamera;
            k.Kamera.aspect = 16f / 9f;
            var awal = k.transform.position;
            float jarakAwal = k.Jarak;
            k.PetaPenuh();
            yield return PermainanUji.Bingkai(2);
            Assert.IsTrue(k.PetaPenuhAktif);
            Assert.Greater(k.Jarak, 1000f);
            var batas = Medan.Batas;
            foreach (var sudut in new[]
            {
                new Vector3(batas.xMin, 0, batas.yMin), new Vector3(batas.xMax, 0, batas.yMin),
                new Vector3(batas.xMin, 0, batas.yMax), new Vector3(batas.xMax, 0, batas.yMax),
            })
            {
                var v = k.Kamera.WorldToViewportPoint(sudut);
                Assert.That(v.z, Is.GreaterThan(0f), "di depan kamera");
                Assert.That(v.x, Is.InRange(0f, 1f), "pojok peta " + sudut + " masuk layar (x)");
                Assert.That(v.y, Is.InRange(0f, 1f), "pojok peta " + sudut + " masuk layar (y)");
            }
            k.PetaPenuh();
            Assert.IsFalse(k.PetaPenuhAktif);
            Assert.AreEqual(jarakAwal, k.Jarak, 1e-3f);
            Assert.AreEqual(awal.x, k.transform.position.x, 1e-2f);
            Assert.AreEqual(awal.z, k.transform.position.z, 1e-2f);
        }

        // ------------------------------------------------------------------ minimap

        [UnityTest]
        public IEnumerator MinimapJatimTerpasangDiPojokKananBawahDanDalamLayar()
        {
            yield return MulaiJatim();
            var hud = HudModul(_p);
            var mini = Mini(hud);
            var akar = (RectTransform)hud.transform;
            var rt = hud.Minimap;
            Assert.AreEqual(MinimapJatim.Lebar, rt.rect.width, 1e-2f);
            Assert.AreEqual(MinimapJatim.Tinggi, rt.rect.height, 1e-2f);
            var sudut = new Vector3[4];
            rt.GetWorldCorners(sudut);
            var a = akar.InverseTransformPoint(sudut[0]);
            var b = akar.InverseTransformPoint(sudut[2]);
            var r = Rect.MinMaxRect(a.x, a.y, b.x, b.y);
            Assert.IsTrue(akar.rect.Contains(new Vector2(r.xMin, r.yMin)) && akar.rect.Contains(new Vector2(r.xMax, r.yMax)), "minimap di dalam layar");
            Assert.AreEqual(akar.rect.xMax - 12f, r.xMax, 1.5f, "jarak 12 dari tepi kanan");
            Assert.AreEqual(akar.rect.yMin + 12f, r.yMin, 1.5f, "jarak 12 dari tepi bawah");
            Assert.IsTrue(rt.GetComponent<Graphic>().raycastTarget, "minimap menelan klik (tak tembus ke seleksi)");
            Assert.IsNotNull(mini.Dunia);
        }

        [UnityTest]
        public IEnumerator KlikMinimapMemindahkanKameraKeDaerahYangDiklik()
        {
            yield return MulaiJatim();
            var mini = Mini(HudModul(_p));
            foreach (string kunci in new[] { "banyuwangi", "sumenep", "pacitan", "kota_mojokerto", "lamongan" })
            {
                var n = MinimapJatim.DuniaKeNormal(Medan.Pusat(kunci));
                mini.Klik(n, false);
                mini.LepasTarik();
                yield return null;
                var p = _p.Kamera.transform.position;
                Assert.AreEqual(kunci, Medan.DaerahDi(p), "kamera di daerah yang diklik: " + kunci);
                Assert.AreEqual(Medan.Pusat(kunci).x, p.x, 0.05f);
                Assert.AreEqual(Medan.Pusat(kunci).z, p.z, 0.05f);
            }
            // Klik kanan: perintah, kamera tidak bergerak.
            Vector3? diterima = null;
            mini.KlikKanan = w => diterima = w;
            var sebelum = _p.Kamera.transform.position;
            mini.Klik(MinimapJatim.DuniaKeNormal(Medan.Pusat("tuban")), true);
            Assert.IsNotNull(diterima);
            Assert.AreEqual(Medan.Pusat("tuban").x, diterima.Value.x, 0.05f);
            Assert.AreEqual(sebelum, _p.Kamera.transform.position, "klik kanan tidak menggeser kamera");
        }

        [UnityTest]
        public IEnumerator KlikMinimapMenggeserSebenarnyaLewatPemetaanLayar()
        {
            // Jalur sungguhan: titik layar -> lokal RectTransform -> normal -> dunia (tanpa memanggil Klik langsung).
            yield return MulaiJatim();
            var hud = HudModul(_p);
            var mini = Mini(hud);
            var rt = hud.Minimap;
            var kanvas = _p.Utama.UiAkar.GetComponentInParent<Canvas>().rootCanvas;
            var kamera = kanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : kanvas.worldCamera;
            var normal = MinimapJatim.DuniaKeNormal(Medan.Pusat("jember"));
            var lokal = MinimapJatim.NormalKeLokal(normal, rt.rect);
            var dunia = rt.TransformPoint(lokal);
            var layar = RectTransformUtility.WorldToScreenPoint(kamera, dunia);
            var data = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
            {
                position = layar, button = UnityEngine.EventSystems.PointerEventData.InputButton.Left
            };
            mini.OnPointerDown(data);
            Assert.IsTrue(mini.Menyeret);
            mini.OnPointerUp(data);
            Assert.IsFalse(mini.Menyeret);
            Assert.AreEqual("jember", Medan.DaerahDi(_p.Kamera.transform.position));
        }

        [UnityTest]
        public IEnumerator MinimapDiperbaruiPalingBanyakEmpatKaliPerDetik()
        {
            yield return MulaiJatim();
            var mini = Mini(HudModul(_p));
            yield return PermainanUji.Bingkai(10);
            int awal = mini.JumlahPembaruan;
            float t0 = Time.unscaledTime;
            yield return PermainanUji.Bingkai(120);
            float lama = Time.unscaledTime - t0;
            int n = mini.JumlahPembaruan - awal;
            TestContext.Out.WriteLine($"pembaruan minimap {n} dalam {lama:F2} detik tak berskala");
            Assert.LessOrEqual(n, Mathf.CeilToInt(lama * 4f) + 1, "maks 4 per detik");
            Assert.GreaterOrEqual(n, Mathf.FloorToInt(lama * 4f) - 1, "tetap hidup (±4 per detik)");
        }

        [UnityTest]
        public IEnumerator WarnaDaerahMengikutiKepemilikan()
        {
            yield return MulaiJatim();
            var mini = Mini(HudModul(_p));
            GeometriMinimapJatim.Siapkan();
            Color32 Warna(string k) => mini.WarnaDaerah[GeometriMinimapJatim.Indeks(k)];
            Color32 biru = Warna("lamongan");
            Assert.Greater(biru.b, biru.r + 60, "milik pemain: biru");
            Color32 tuban = Warna("tuban");
            Assert.Greater(tuban.r, tuban.b + 60, "lawan: merah");
            Color32 bos = Warna("mojokerto");
            Assert.AreEqual(bos.r, bos.g, 12, "bos terkunci: abu");
            Assert.AreNotEqual(biru, tuban);
            // Tingkat lebih tinggi = merah lebih gelap.
            int t1 = -1, t6 = -1;
            for (int i = 0; i < GeometriMinimapJatim.Kunci.Length; i++)
            {
                if (GeometriMinimapJatim.Kunci[i] == "lamongan") continue;
                if (GeometriMinimapJatim.Tingkat[i] == 1 && t1 < 0) t1 = i;
                if (GeometriMinimapJatim.Tingkat[i] == 6 && t6 < 0) t6 = i;
            }
            Assert.Greater(mini.WarnaDaerah[t1].r, mini.WarnaDaerah[t6].r, "tingkat 1 lebih terang daripada tingkat 6");

            _p.Dunia.Wilayah.Rebut("tuban");
            yield return PermainanUji.Bingkai(3);
            Color32 baru = Warna("tuban");
            Assert.Greater(baru.b, baru.r + 60, "daerah direbut menjadi biru segera");
        }

        [UnityTest]
        public IEnumerator MeshMinimapTergambarDanMuatSatuMesh()
        {
            yield return MulaiJatim();
            var hud = HudModul(_p);
            var mini = Mini(hud);
            _p.Dunia.BuatBangunan("rumah", _p.Dunia.Pemain, Medan.Pusat("lamongan") + new Vector3(20, 0, 20));
            mini.Segarkan();
            Canvas.ForceUpdateCanvases();
            var cr = hud.Minimap.GetComponent<CanvasRenderer>();
            Assert.IsNotNull(cr, "CanvasRenderer ada (Graphic buatan sendiri)");
            var mesh = cr.GetMesh();
            Assert.IsNotNull(mesh);
            TestContext.Out.WriteLine("titik mesh minimap: " + mesh.vertexCount + ", segitiga: " + mesh.triangles.Length / 3);
            Assert.Greater(mesh.vertexCount, 3000, "38 daerah tergambar");
            Assert.Less(mesh.vertexCount, 65000);
            var ukuran = mesh.bounds.size;
            Assert.AreEqual(MinimapJatim.Lebar, ukuran.x, 2f, "mesh memenuhi area");
            Assert.AreEqual(MinimapJatim.Tinggi, ukuran.y, 2f);
        }

        [UnityTest]
        public IEnumerator BingkaiKameraDiMinimapMengikutiPosisiDanZoom()
        {
            yield return MulaiJatim();
            var mini = Mini(HudModul(_p));
            mini.Segarkan();
            Assert.IsTrue(mini.BingkaiAda);
            var tengah0 = Rata(mini);
            var n = MinimapJatim.DuniaKeNormal(_p.Kamera.transform.position);
            Assert.AreEqual(n.x, tengah0.x, 0.02f, "bingkai berpusat di sekitar titik pandang (x)");
            float lebar0 = LebarBingkai(mini);
            for (int i = 0; i < 12; i++) _p.Kamera.Zoom(1);
            yield return PermainanUji.Bingkai(2);
            mini.Segarkan();
            Assert.Greater(LebarBingkai(mini), lebar0 * 3f, "zoom keluar memperbesar bingkai");
        }

        private static Vector2 Rata(MinimapJatim m)
        {
            var s = Vector2.zero;
            for (int i = 0; i < 4; i++) s += m.BingkaiNormal(i);
            return s * 0.25f;
        }

        private static float LebarBingkai(MinimapJatim m) => (m.BingkaiNormal(1) - m.BingkaiNormal(0)).magnitude;

        // ------------------------------------------------------------------ info daerah

        [UnityTest]
        public IEnumerator InfoDaerahMenyebutDaerahDiTengahPandangan()
        {
            yield return MulaiJatim();
            var info = _p.Utama.UiAkar.GetComponentInChildren<InfoDaerah>(true);
            Assert.IsNotNull(info);
            info.Segarkan();
            Assert.AreEqual("lamongan", info.KunciSaatIni);
            StringAssert.Contains("Lamongan", info.Teks.text);
            StringAssert.Contains("milikmu", info.Teks.text);

            _p.Kamera.KeTitik(Medan.Pusat("tuban"));
            info.Segarkan();
            Assert.AreEqual("tuban", info.KunciSaatIni);
            StringAssert.Contains("Tuban", info.Teks.text);
            int tingkat = Data.Daerah["tuban"].Tingkat;
            StringAssert.Contains("lawan tingkat " + tingkat, info.Teks.text);

            _p.Kamera.KeTitik(Medan.Pusat("mojokerto"));
            info.Segarkan();
            StringAssert.Contains("terkunci 1/36", info.Teks.text, "bos tersegel: kemajuan");

            Vector3? laut = null;
            var b = Medan.Batas;
            for (float x = b.xMin + 20f; x < b.xMax && laut == null; x += 40f)
                for (float z = b.yMin + 20f; z < b.yMax; z += 40f)
                    if (Medan.DaerahDi(new Vector3(x, 0, z)).Length == 0) { laut = new Vector3(x, 0, z); break; }
            Assert.IsNotNull(laut, "ada titik laut di dalam batas peta");
            _p.Kamera.KeTitik(laut.Value);
            info.Segarkan();
            Assert.AreEqual("", info.KunciSaatIni);
            Assert.AreEqual("Laut", info.Teks.text);

            _p.Dunia.Wilayah.Rebut("tuban");
            _p.Kamera.KeTitik(Medan.Pusat("tuban"));
            info.Segarkan();
            StringAssert.Contains("milikmu", info.Teks.text, "sesudah direbut");
        }

        [UnityTest]
        public IEnumerator InfoDaerahDiAtasMinimapDanDalamLayar()
        {
            yield return MulaiJatim();
            var hud = HudModul(_p);
            var info = _p.Utama.UiAkar.GetComponentInChildren<InfoDaerah>(true);
            var akar = (RectTransform)hud.transform;
            var mini = Tepi(akar, hud.Minimap);
            var lbl = Tepi(akar, info.Teks.rectTransform);
            Assert.GreaterOrEqual(lbl.yMin, mini.yMax - 0.5f, "label di atas minimap, tak menimpanya");
            Assert.LessOrEqual(lbl.yMax, akar.rect.yMax, "label di dalam layar");
            Assert.AreEqual(mini.xMax, lbl.xMax, 1.5f, "rata kanan dengan minimap");
            var bilah = Tepi(akar, hud.Bilah);
            Assert.Less(lbl.yMax, bilah.yMin, "tidak bentrok dengan bilah atas");
        }

        [UnityTest]
        public IEnumerator BingkaiBergayaMengelilingiMinimapJatimDenganZoom()
        {
            // UI-1 (bingkai) + paket B (isi minimap): bingkai membungkus area minimap Jatim, tetap di layar, label daerah di atasnya.
            yield return MulaiJatim();
            yield return PermainanUji.Bingkai(3);
            var hud = HudModul(_p);
            var akar = (RectTransform)hud.transform;
            var induk = hud.Minimap.parent;
            var bingkai = (RectTransform)induk.Find("BingkaiMinimap");
            var penanda = (RectTransform)induk.Find("PenandaMinimap");
            Assert.IsNotNull(bingkai, "bingkai minimap");
            Assert.IsNotNull(penanda, "penanda sudut + tombol zoom");
            var mini = Tepi(akar, hud.Minimap);
            var kotak = Tepi(akar, bingkai);
            Assert.LessOrEqual(kotak.xMin, mini.xMin - Hud.LapikBingkaiMinimap + 0.5f);
            Assert.GreaterOrEqual(kotak.xMax, mini.xMax + Hud.LapikBingkaiMinimap - 0.5f);
            Assert.LessOrEqual(kotak.yMin, mini.yMin - Hud.LapikBingkaiMinimap + 0.5f);
            Assert.GreaterOrEqual(kotak.yMax, mini.yMax + Hud.LapikBingkaiMinimap - 0.5f);
            Assert.GreaterOrEqual(kotak.xMin, akar.rect.xMin, "bingkai di dalam layar (kiri)");
            Assert.LessOrEqual(kotak.xMax, akar.rect.xMax, "bingkai di dalam layar (kanan)");
            Assert.GreaterOrEqual(kotak.yMin, akar.rect.yMin, "bingkai di dalam layar (bawah)");
            Assert.IsTrue(bingkai.GetComponent<Graphic>().raycastTarget, "bingkai menelan klik di pinggirannya");
            Assert.Less(bingkai.GetSiblingIndex(), hud.Minimap.GetSiblingIndex(), "bingkai di bawah isi minimap");
            Assert.Greater(penanda.GetSiblingIndex(), hud.Minimap.GetSiblingIndex(), "penanda dan tombol di atas isi minimap");
            var info = _p.Utama.UiAkar.GetComponentInChildren<InfoDaerah>(true);
            var lbl = Tepi(akar, info.Teks.rectTransform);
            Assert.GreaterOrEqual(lbl.yMin, kotak.yMax - 0.5f, "label daerah di atas bingkai, tak menimpanya");
            // Tombol zoom (+/-) bekerja pada kamera Jatim.
            var plus = penanda.Find("ZoomMasuk").GetComponent<Button>();
            var minus = penanda.Find("ZoomKeluar").GetComponent<Button>();
            float j0 = _p.Kamera.Jarak;
            minus.onClick.Invoke();
            Assert.Greater(_p.Kamera.Jarak, j0, "tombol - menjauhkan kamera");
            float j1 = _p.Kamera.Jarak;
            plus.onClick.Invoke();
            Assert.Less(_p.Kamera.Jarak, j1, "tombol + mendekatkan kamera");
        }

        private static Rect Tepi(RectTransform akar, RectTransform r)
        {
            var sudut = new Vector3[4];
            r.GetWorldCorners(sudut);
            var a = akar.InverseTransformPoint(sudut[0]);
            var b = akar.InverseTransformPoint(sudut[2]);
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        // ------------------------------------------------------------------ alokasi

        [UnityTest]
        public IEnumerator PembaruanTanpaAlokasi()
        {
            yield return MulaiJatim();
            var hud = HudModul(_p);
            var mini = Mini(hud);
            var info = _p.Utama.UiAkar.GetComponentInChildren<InfoDaerah>(true);
            for (int i = 0; i < 20; i++) { mini.Segarkan(); info.Segarkan(); }   // pemanasan
            long awal = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 300; i++) { mini.Segarkan(); info.Segarkan(); }
            long alokasi = System.GC.GetAllocatedBytesForCurrentThread() - awal;
            TestContext.Out.WriteLine("alokasi 300 pembaruan minimap + info: " + alokasi + " B");
            Assert.Less(alokasi, 4096, "tanpa alokasi per pembaruan");
        }
    }
}
