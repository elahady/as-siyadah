using System.Collections;
using System.Collections.Generic;
using AsSiyadah.Ekonomi;
using AsSiyadah.Inti;
using AsSiyadah.Tampilan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AsSiyadah.Tests.MedanTampilanUji
{
    /// <summary>
    /// Uji PlayMode tampilan medan Jatim (paket G): bahan tanah/laut, selimut wilayah, penanda daerah, LOD jarak penghuni AI,
    /// pembersihan kamus sumber. Tiap uji membangun dunia lewat <see cref="PermainanUji"/> dan membersihkannya di <c>finally</c>.
    /// </summary>
    public sealed class UjiTampilanMedan
    {
        private PermainanUji _p;

        [TearDown]
        public void Bersihkan()
        {
            ModulTampilan.RincianJarak = true;
            RenderSettings.fog = false;
            _p?.Selesai();
            _p = null;
        }

        private IEnumerator MulaiJatim(bool tanpaPenghuni = true, int bingkai = 20)
        {
            _p = PermainanUji.Mulai(false, ModeMedan.Jatim);
            if (tanpaPenghuni) _p.TanpaPenghuni();
            yield return PermainanUji.Bingkai(bingkai);
        }

        private ModulTampilan Tampilan => (ModulTampilan)_p.Dunia.AmbilModul("tampilan");

        [UnityTest]
        public IEnumerator TanahLautDanGarisMemakaiShaderMedan()
        {
            yield return MulaiJatim();
            var peta = _p.Peta;
            foreach (var k in AsSiyadah.Kampanye.GeometriPeta.Kunci)
            {
                var r = peta.RendererDarat(k);
                Assert.IsNotNull(r, k);
                Assert.AreEqual("AsSiyadah/TanahJatim", r.sharedMaterial.shader.name, k);
            }
            var laut = peta.transform.Find("Visual/Laut").GetComponent<MeshRenderer>();
            Assert.AreEqual("AsSiyadah/LautJatim", laut.sharedMaterial.shader.name);
            Assert.IsNotNull(JarakPantai.Tekstur);
            Assert.IsTrue(laut.sharedMaterial.GetTexture("_PetaPantai") == JarakPantai.Tekstur);
            Assert.IsTrue(RenderSettings.fog, "kabut jarak Jatim menyala");
            var s = Tampilan.Selimut;
            Assert.AreEqual(38, s.Jumlah);
            Assert.AreEqual("AsSiyadah/GarisWilayah", s.RendererGaris("tuban").sharedMaterial.shader.name);
        }

        [UnityTest]
        public IEnumerator ArenaTidakMemakaiTampilanMedan()
        {
            Sesi.Setel();
            _p = PermainanUji.Mulai(false);
            yield return PermainanUji.Bingkai(10);
            Assert.IsNull(Tampilan.Selimut);
            Assert.IsNull(Tampilan.Penanda);
            Assert.IsFalse(RenderSettings.fog);
            Assert.AreEqual(0, Tampilan.UnitJauh + Tampilan.BangunanJauh);
        }

        [UnityTest]
        public IEnumerator SelimutBerpindahMulusSaatDaerahDirebut()
        {
            yield return MulaiJatim();
            var s = Tampilan.Selimut;
            Assert.IsTrue(s.Milik("lamongan"));
            Assert.AreEqual(1f, s.Kemajuan("lamongan"));
            Assert.IsFalse(s.Milik("tuban"));
            Assert.AreEqual(0f, s.Kemajuan("tuban"));
            var blok = new MaterialPropertyBlock();
            _p.Peta.RendererDarat("lamongan").GetPropertyBlock(blok);
            Assert.AreEqual(1f, blok.GetFloat("_Milik"), 1e-3f, "tint pemain pada tanah Lamongan");

            Assert.IsTrue(_p.Dunia.Wilayah.Rebut("tuban"));
            yield return PermainanUji.Bingkai(5);
            Assert.IsTrue(s.Milik("tuban"));
            Assert.Greater(s.Kemajuan("tuban"), 0f);
            Assert.Less(s.Kemajuan("tuban"), 1f, "beralih bertahap, bukan seketika");
            Assert.Greater(s.Kilat("tuban"), 0.5f);
            Assert.AreEqual(1, s.SedangBeralih);
            yield return PermainanUji.Bingkai(Mathf.CeilToInt((SelimutWilayah.LamaPindah + 0.3f) * 60f));
            Assert.AreEqual(1f, s.Kemajuan("tuban"), 1e-3f);
            Assert.AreEqual(0f, s.Kilat("tuban"), 1e-3f);
            Assert.AreEqual(0, s.SedangBeralih, "animasi selesai, tidak ada pekerjaan tersisa");
            _p.Peta.RendererDarat("tuban").GetPropertyBlock(blok);
            Assert.AreEqual(1f, blok.GetFloat("_Milik"), 1e-3f);
            // daerah lain tidak ikut berubah
            Assert.AreEqual(0f, s.Kemajuan("bojonegoro"));
        }

        [UnityTest]
        public IEnumerator PenandaDaerahMunculHanyaSaatKameraJauh()
        {
            yield return MulaiJatim();
            var pn = Tampilan.Penanda;
            Assert.AreEqual(38, pn.Jumlah);
            Assert.IsFalse(pn.Tampak("lamongan"), "pin daerah di bawah kamera tersembunyi");
            _p.Kamera.PetaPenuh();
            yield return PermainanUji.Bingkai(5);
            int tampak = 0;
            foreach (var k in AsSiyadah.Kampanye.GeometriPeta.Kunci) if (pn.Tampak(k)) tampak++;
            Assert.AreEqual(38, tampak, "peta penuh: 38 pin");
            Assert.AreEqual(BahanMedan.WarnaMilikPemain, pn.Warna("lamongan"));
            Assert.AreEqual(BahanMedan.WarnaDaerahSegel, pn.Warna("mojokerto"), "bos disegel abu");
            Assert.AreNotEqual(BahanMedan.WarnaMilikPemain, pn.Warna("tuban"));
            _p.Dunia.Wilayah.Rebut("tuban");
            Assert.AreEqual(BahanMedan.WarnaMilikPemain, pn.Warna("tuban"), "pin ikut biru saat direbut");
        }

        private Unit Taruh(string jenis, Tim tim, Vector3 titik) => _p.Dunia.BuatUnit(jenis, tim, titik);

        [UnityTest]
        public IEnumerator UnitAiJauhDigambarSebagaiTitikDanKembaliSaatDekat()
        {
            yield return MulaiJatim();
            var t = Tampilan;
            var lam = Medan.Pusat("lamongan");
            var jauhPusat = Medan.Pusat("malang");
            Assert.Greater(Vector3.Distance(jauhPusat, lam), TingkatRincian.JarakUnit + 80f, "Malang cukup jauh dari Lamongan");
            var dekat = Taruh("prajurit", _p.Dunia.Musuh, lam + new Vector3(8, 0, -10));
            var jauh = Taruh("prajurit", _p.Dunia.Musuh, jauhPusat + new Vector3(8, 0, 0));
            var milikJauh = Taruh("prajurit", _p.Dunia.Pemain, jauhPusat - new Vector3(8, 0, 0));
            yield return PermainanUji.Bingkai(10);
            Assert.IsFalse(t.SedangJauh(dekat), "dekat kamera: model penuh");
            Assert.IsTrue(t.SedangJauh(jauh), "AI jauh");
            Assert.IsFalse(t.SedangJauh(milikJauh), "unit pemain tidak pernah dijauhkan");
            Assert.AreEqual(1, t.UnitJauh);
            foreach (var r in t.AmbilWujudUji(jauh).Meshes) Assert.IsFalse(r.enabled, "renderer unit jauh mati");
            foreach (var r in t.AmbilWujudUji(dekat).Meshes) Assert.IsTrue(r.enabled);

            // kamera mendekat: kembali penuh dan mulai menganimasikan lagi
            _p.Kamera.KeTitik(jauh.transform.position);
            _p.Kamera.Jarak = 30f;
            yield return PermainanUji.Bingkai(10);
            Assert.IsFalse(t.SedangJauh(jauh));
            foreach (var r in t.AmbilWujudUji(jauh).Meshes) Assert.IsTrue(r.enabled);
            Assert.IsTrue(t.SedangJauh(dekat), "yang tadinya dekat kini jauh dari kamera");
        }

        [UnityTest]
        public IEnumerator HisterisisMencegahBerkelipDiAmbang()
        {
            yield return MulaiJatim();
            var t = Tampilan;
            var lam = Medan.Pusat("lamongan");
            _p.Kamera.KeTitik(lam);
            _p.Kamera.Jarak = 40f;
            yield return PermainanUji.Bingkai(3);
            var kam = _p.Kamera.Kamera.transform.position;
            // unit tepat sedikit di bawah ambang dari kamera: dekat; lalu sedikit di atas: jauh; lalu kembali sedikit di bawah: tetap jauh.
            var arah = Vector3.right;
            var u = Taruh("prajurit", _p.Dunia.Musuh, lam + new Vector3(8, 0, -10));
            u.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled = false;   // posisi diatur langsung oleh uji
            var pos0 = new Vector3(kam.x, 0f, kam.z);
            float tinggi = kam.y;
            float JarakUntuk(float jarak3d) => Mathf.Sqrt(Mathf.Max(0f, jarak3d * jarak3d - tinggi * tinggi));
            u.transform.position = pos0 + arah * JarakUntuk(TingkatRincian.JarakUnit - 5f);
            yield return PermainanUji.Bingkai(3);
            Assert.IsFalse(t.SedangJauh(u));
            u.transform.position = pos0 + arah * JarakUntuk(TingkatRincian.JarakUnit + 5f);
            yield return PermainanUji.Bingkai(3);
            Assert.IsTrue(t.SedangJauh(u));
            u.transform.position = pos0 + arah * JarakUntuk(TingkatRincian.JarakUnit - 5f);
            yield return PermainanUji.Bingkai(3);
            Assert.IsTrue(t.SedangJauh(u), "masih di pita histeresis");
        }

        [UnityTest]
        public IEnumerator BangunanAiJauhTersembunyiDanPemainTidak()
        {
            yield return MulaiJatim();
            var t = Tampilan;
            var lam = Medan.Pusat("lamongan");
            var jauhAi = _p.Dunia.BuatBangunan("rumah", _p.Dunia.Musuh, Medan.Pusat("banyuwangi"));
            var dekatAi = _p.Dunia.BuatBangunan("rumah", _p.Dunia.Musuh, lam + new Vector3(20, 0, 25));
            yield return PermainanUji.Bingkai(10);
            Assert.IsTrue(t.SedangJauh(jauhAi));
            Assert.IsFalse(t.SedangJauh(dekatAi));
            foreach (var r in t.AmbilWujudUji(jauhAi).Meshes) Assert.IsFalse(r.enabled);
            Assert.AreEqual(1, t.BangunanJauh);
        }

        [UnityTest]
        public IEnumerator RincianBisaDimatikan()
        {
            yield return MulaiJatim();
            var lam = Medan.Pusat("lamongan");
            ModulTampilan.RincianJarak = false;
            var jauh = Taruh("prajurit", _p.Dunia.Musuh, Medan.Pusat("malang"));
            yield return PermainanUji.Bingkai(10);
            Assert.IsFalse(Tampilan.SedangJauh(jauh));
        }

        [UnityTest]
        public IEnumerator UnitJauhYangGugurTanpaMayat()
        {
            yield return MulaiJatim();
            var lam = Medan.Pusat("lamongan");
            var jauh = Taruh("prajurit", _p.Dunia.Musuh, Medan.Pusat("malang"));
            yield return PermainanUji.Bingkai(10);
            Assert.IsTrue(Tampilan.SedangJauh(jauh));
            int anakSebelum = Tampilan.AkarEfek.childCount;
            jauh.Kena(99999f);
            yield return PermainanUji.Bingkai(5);
            Assert.AreEqual(anakSebelum, Tampilan.AkarEfek.childCount, "tidak ada mayat atau efek untuk unit jauh");
        }

        [UnityTest]
        public IEnumerator KamusSumberDibersihkanSaatSumberHancur()
        {
            yield return MulaiJatim();
            var t = Tampilan;
            int awal = t.JumlahSumberBermodel;
            var lam = Medan.Pusat("lamongan");
            var daftar = new List<SumberDaya>();
            for (int i = 0; i < 6; i++) daftar.Add(_p.Dunia.BuatSumber("kayu", lam + new Vector3(60 + i * 3, 0, 60), 100));
            yield return PermainanUji.Bingkai(40);
            Assert.AreEqual(awal + 6, t.JumlahSumberBermodel);
            foreach (var s in daftar) { _p.Dunia.DaftarSumber.Hapus(s); Object.Destroy(s.gameObject); }
            yield return PermainanUji.Bingkai(40);
            Assert.AreEqual(awal, t.JumlahSumberBermodel, "entri sumber yang hancur dibuang");
        }

        [UnityTest]
        public IEnumerator KamusSumberTidakTumbuhPadaBangunTidurBerulang()
        {
            yield return MulaiJatim();
            var t = Tampilan;
            // Bangun-tidur satu daerah beberapa kali (SebarSumber.Aktifkan/Redam menghancurkan dan membuat ulang objek sumber).
            for (int putaran = 0; putaran < 4; putaran++)
            {
                SebarSumber.Aktifkan("gresik");
                yield return PermainanUji.Bingkai(40);
                SebarSumber.Redam("gresik");
                yield return PermainanUji.Bingkai(40);
            }
            int hidup = _p.Dunia.DaftarSumber.Count;
            Assert.LessOrEqual(t.JumlahSumberBermodel, hidup, "kamus tidak memuat sumber yang sudah hancur (" + t.JumlahSumberBermodel + " vs " + hidup + ")");
        }
    }
}
