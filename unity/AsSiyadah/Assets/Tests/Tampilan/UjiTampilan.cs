using System;
using System.Collections;
using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kontrak;
using AsSiyadah.Suara;
using AsSiyadah.Tampilan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;
using UnityEngine.TestTools;

namespace AsSiyadah.Tests.TampilanUji
{
    // ------------------------------------------------------------------ tiruan

    /// <summary>Peradaban tiruan: hanya memancarkan sinyal nuklir (padanan sinyal nuklir_luncur / nuklir_jatuh).</summary>
    internal sealed class PeradabanTiruan : IPeradaban
    {
        public event Action<Vector3, float> NuklirLuncur;
        public event Action<Vector3> NuklirJatuh;
        public void Luncur(Vector3 titik, float detik) => NuklirLuncur?.Invoke(titik, detik);
        public void Jatuh(Vector3 titik) => NuklirJatuh?.Invoke(titik);
        public bool PunyaLandmark(Tim tim, string jenis) => false;
        public bool BangunLandmark(Tim tim, string jenis) => false;
        public bool Riset(Tim tim, string nama) => false;
        public bool DirikanLandmark(Tim tim, string jenis, Vector3 titik) => false;
        public void BeriTeknologi(Tim tim, string nama) { }
        public bool BisaNuklir(Tim tim) => true;
        public bool LuncurkanNuklir(Tim tim, Vector3 titik) => true;
    }

    internal sealed class HudTiruan : IHud
    {
        public int Dipasang;
        public readonly List<float> Kilat = new List<float>();
        public Dunia DuniaDiterima;
        public RectTransform UiDiterima;
        public KameraRts KameraDiterima;
        public Modul TampilanDiterima;

        public void Pasang(Dunia dunia, RectTransform ui, KameraRts kamera, Modul tampilan)
        {
            Dipasang++;
            DuniaDiterima = dunia;
            UiDiterima = ui;
            KameraDiterima = kamera;
            TampilanDiterima = tampilan;
        }

        public void KilatPutih(float lama) => Kilat.Add(lama);
    }

    /// <summary>Model prefab tiruan: mencatat panggilan animasi dan warna tim.</summary>
    internal sealed class AnimasiTiruan : MonoBehaviour, IAnimasiWujud, IWarnaTim
    {
        public readonly List<float> Laju = new List<float>();
        public readonly List<float> Serangan = new List<float>();
        public bool MatiDipanggil;
        public Color Warna = Color.clear;

        public void SetLaju(float laju) => Laju.Add(laju);
        public void Serang(float lamaDetik) => Serangan.Add(lamaDetik);
        public void Mati() => MatiDipanggil = true;
        public void Atur(Color warna) => Warna = warna;
    }

    /// <summary>Peluru tiruan dikenali lewat anggota Luka + Penyerang (tanpa antarmuka), seperti "luka" in n and "penyerang" in n di Godot.</summary>
    internal sealed class PeluruAnggota : MonoBehaviour
    {
        public float Luka = 10f;
        public Entitas Penyerang;
    }

    internal sealed class PeluruAntarmuka : MonoBehaviour, IPeluru
    {
        public float Luka { get; set; } = 40f;
        public Entitas Penyerang { get; set; }
    }

    // ------------------------------------------------------------------ uji

    /// <summary>
    /// Padanan bagian tampilan uji/uji_tampilan.gd (model terpasang, animasi bergerak, efek tanpa error, tidak mengubah aturan permainan,
    /// hitbox, atau navmesh) ditambah uji khas Unity: jalur model prefab Blender (prefab tiruan), sambungan HUD, dan modul suara.
    /// Modul tempur dan peradaban dikerjakan agent lain, jadi tanda serangan/luka diberikan langsung lewat Meta (cara kerja modul tampilan
    /// memang hanya membaca Meta) dan sinyal nuklir lewat IPeradaban tiruan.
    /// </summary>
    public class UjiTampilan
    {
        private PermainanUji _p;
        private Dunia _d;
        private ModulTampilan _t;
        private ModulSuara _s;
        private readonly List<string> _ev = new List<string>();

        private sealed class TugasKumpul : Tugas
        {
            public int Muatan;
            public string Bahan = "kayu";
            public override bool Jalankan(Unit unit, float delta) => true;
        }

        private sealed class TugasBangun : Tugas
        {
            public override bool Jalankan(Unit unit, float delta) => true;
        }

        [UnitySetUp]
        public IEnumerator Siapkan()
        {
            _ev.Clear();
            _p = PermainanUji.Mulai(false);
            _d = _p.Dunia;
            // Godot: peristiwa "latih" hanya setelah 4 detik permainan; tunggu supaya unit baru ikut berbunyi.
            yield return PermainanUji.Bingkai(250);
            _t = _d.AmbilModul("tampilan") as ModulTampilan;
            _s = _d.AmbilModul("suara") as ModulSuara;
            Assert.IsNotNull(_t, "modul tampilan dimuat");
            Assert.IsNotNull(_s, "modul suara dimuat");
            _t.Peristiwa += (n, pos) => _ev.Add(n);
        }

        [TearDown]
        public void Bersihkan()
        {
            ModelPrefab.Pemuat = null;
            _p?.Selesai();
            _p = null;
        }

        private static IEnumerator Detik(float detik) => PermainanUji.Bingkai(Mathf.CeilToInt(detik * 60f));

        private Vector3 TitikAman(float x, float z) => _p.Peta.TitikJalan(new Vector3(x, 0, z));

        private static int HitungRenderer(GameObject go)
        {
            int n = 0;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) if (r.sharedMesh() != null) n++;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.sharedMesh != null) n++;
            return n;
        }

        /// <summary>
        /// Paksa model prosedural untuk semua jenis (tanpa prefab Blender). Uji yang memeriksa sendi buatan kode (KakiK, LenganK, Karung, ...)
        /// memakai ini, karena prajurit sungguhan kini berupa prefab Blender (Resources/Unit/Prajurit.prefab) tanpa simpul-simpul itu.
        /// </summary>
        private static void TanpaPrefab() => ModelPrefab.Pemuat = _ => null;

        // ------------------------------------------------------------------ pasang

        [UnityTest]
        public IEnumerator UnitDanBangunanAwalSudahBermodel()
        {
            Assert.GreaterOrEqual(_d.DaftarUnit.Count, 10);
            foreach (var u in _d.DaftarUnit)
            {
                Assert.IsNotNull(u.transform.Find("Wujud"), "unit " + u.Jenis + " punya Wujud");
                Assert.Greater(HitungRenderer(_t.ModelDari(u)), 0, "Wujud punya mesh: " + u.Jenis + " model=" + (_t.ModelDari(u) != null ? _t.ModelDari(u).name + " anak=" + _t.ModelDari(u).transform.childCount : "null"));
            }
            foreach (var b in _d.DaftarBangunan)
            {
                Assert.IsNotNull(b.transform.Find("Badan/Model"), "bangunan " + b.Jenis + " punya Model di Badan");
                Assert.Greater(HitungRenderer(_t.ModelDari(b)), 0);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator BentukSederhanaLamaSudahDilepas()
        {
            yield return PermainanUji.Bingkai(3);
            foreach (var u in _d.DaftarUnit)
            {
                foreach (var r in u.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (r.name == "Cincin") continue;
                    Assert.IsTrue(r.transform.IsChildOf(u.transform.Find("Wujud")), "mesh " + r.name + " pada " + u.Jenis + " hanya dari model baru");
                }
            }
            foreach (var b in _d.DaftarBangunan)
            {
                Assert.IsNull(b.transform.Find("Badan/Dinding"));
                Assert.IsNull(b.transform.Find("Badan/Atap"));
            }
        }

        [UnityTest]
        public IEnumerator UnitBaruIkutBermodelDanPahlawanLebihBesar()
        {
            var tank = _d.BuatUnit("tank", _d.Pemain, TitikAman(10, 30));
            var hero = _d.BuatUnit("gajah_mada", _d.Pemain, TitikAman(12, 30));
            var roziq = _d.BuatUnit("roziq", _d.Pemain, TitikAman(14, 30));
            yield return null;
            Assert.IsNotNull(tank.transform.Find("Wujud/Laras"), "tank punya laras");
            Assert.Greater(tank.transform.Find("Wujud").localScale.x, 0.99f);
            Assert.Greater(hero.transform.Find("Wujud").localScale.x, 1.2f, "pahlawan lebih besar");
            Assert.Greater(roziq.transform.Find("Wujud").localScale.x, 1.2f);
        }

        [UnityTest]
        public IEnumerator LatihBerbunyiUntukUnitPemainBiasaSaja()
        {
            _ev.Clear();
            _d.BuatUnit("prajurit", _d.Pemain, TitikAman(0, 20));
            Assert.AreEqual(1, _ev.FindAll(e => e == "latih").Count, "unit pemain baru: latih");
            _d.BuatUnit("prajurit", _d.Musuh, TitikAman(0, -20));
            _d.BuatUnit("roziq", _d.Pemain, TitikAman(2, 20));
            _d.BuatUnit("gajah_mada", _d.Pemain, TitikAman(4, 20));
            Assert.AreEqual(1, _ev.FindAll(e => e == "latih").Count, "musuh dan pahlawan tidak memicu latih");
            yield return null;
        }

        [UnityTest]
        public IEnumerator SemuaJenisUnitDanBangunanPunyaModel()
        {
            var warna = Color.red;
            int i = 0;
            foreach (var kv in Data.Unit)
            {
                var u = _d.BuatUnit(kv.Key, _d.Pemain, TitikAman(-20 + (i++) * 1.5f, 38));
                yield return null;
                Assert.Greater(HitungRenderer(_t.ModelDari(u)), 0, "unit " + kv.Key);
            }
            i = 0;
            foreach (var kv in Data.Bangunan)
            {
                var b = _d.BuatBangunan(kv.Key, _d.Pemain, new Vector3(-40 + (i++) * 7f, 0, 44));
                yield return null;
                Assert.Greater(HitungRenderer(_t.ModelDari(b)), 0, "bangunan " + kv.Key);
            }
            Assert.IsNotNull(warna);
        }

        [UnityTest]
        public IEnumerator BangunanSedangDibangunBerperancahLaluRampung()
        {
            var rumah = _d.BuatBangunan("rumah", _d.Pemain, new Vector3(16, 0, 28), false);
            yield return null;
            Assert.IsNotNull(rumah.transform.Find("Perancah"), "bangunan sedang dibangun berperancah");
            int sebelum = _ev.FindAll(e => e == "selesai_bangun").Count;
            rumah.Bangun(1f);
            yield return PermainanUji.Bingkai(3);
            Assert.IsNull(rumah.transform.Find("Perancah"), "perancah hilang setelah rampung");
            Assert.AreEqual(sebelum + 1, _ev.FindAll(e => e == "selesai_bangun").Count);
        }

        [UnityTest]
        public IEnumerator BangunanIndustriBerasapSetelahJadi()
        {
            var bengkel = _d.BuatBangunan("bengkel", _d.Pemain, new Vector3(24, 0, 30));
            var reaktor = _d.BuatBangunan("reaktor", _d.Pemain, new Vector3(30, 0, 36));
            var rumah = _d.BuatBangunan("rumah", _d.Pemain, new Vector3(18, 0, 30));
            yield return null;
            Assert.IsNotNull(bengkel.GetComponentInChildren<ParticleSystem>(), "bengkel mengeluarkan asap");
            Assert.IsNotNull(reaktor.GetComponentInChildren<ParticleSystem>(), "reaktor mengeluarkan uap");
            Assert.IsNull(rumah.GetComponentInChildren<ParticleSystem>(), "rumah tidak berasap");
            yield return Detik(1f);
            Assert.Greater(bengkel.GetComponentInChildren<ParticleSystem>().particleCount, 0, "asap sungguh keluar");
        }

        [UnityTest]
        public IEnumerator AlamBaruTerpasangDanNavmeshTidakBerubah()
        {
            var alam = _p.Peta.transform.Find("Alam");
            Assert.IsNotNull(alam, "alam baru terpasang");
            Assert.IsNotNull(alam.Find("Tanah"));
            Assert.IsNotNull(alam.Find("Luar"));
            int gunung = 0, tebing = 0;
            foreach (Transform c in alam)
            {
                if (c.name.StartsWith("Gunung")) gunung++;
                if (c.name.StartsWith("Tebing")) tebing++;
            }
            Assert.AreEqual(26, gunung, "pegunungan latar");
            Assert.AreEqual(5, tebing, "satu tebing per batu");
            foreach (var nama in new[] { "Pohon0", "Pohon1", "Pohon2", "Rumput", "BungaKuning", "BatuKecil" })
                Assert.IsNotNull(alam.Find(nama), nama);
            Assert.AreEqual(1, alam.Find("Rumput").GetComponent<MeshFilter>().sharedMesh.subMeshCount >= 1 ? 1 : 0);
            int aktif = 0;
            var visual = _p.Peta.transform.Find("Visual");
            foreach (Transform c in visual) if (c.gameObject.activeSelf) aktif++;
            Assert.AreEqual(0, aktif, "bentuk sederhana peta lama dibuang");
            Assert.Greater(_p.Peta.Rintangan.Count, 20, "rintangan navmesh tidak berubah (" + _p.Peta.Rintangan.Count + ")");
            Assert.IsNotNull(RenderSettings.skybox, "langit baru");
            Assert.AreEqual(CameraClearFlags.Skybox, _p.Kamera.Kamera.clearFlags);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SumberBahanBermodelDanMengecilBilaDikurangi()
        {
            var s = _d.BuatSumber("kayu", new Vector3(10, 0, 10), 100);
            var tambang = _d.BuatSumber("emas", new Vector3(14, 0, 10), 100);
            yield return Detik(0.7f);
            Assert.IsNull(s.transform.Find("Visual"), "bentuk lama sumber dilepas");
            var m = s.transform.Find("Model");
            Assert.IsNotNull(m);
            Assert.IsNotNull(tambang.transform.Find("Model"));
            Assert.AreEqual(1f, m.localScale.x, 0.01f);
            s.Ambil(60);
            yield return Detik(0.7f);
            Assert.AreEqual(Mathf.Lerp(0.55f, 1f, 0.4f), m.localScale.x, 0.02f, "skala mengikuti sisa isi");
        }

        // ------------------------------------------------------------------ tidak mengubah aturan permainan

        [UnityTest]
        public IEnumerator TidakAdaColliderDanAngkaUnitTidakBerubah()
        {
            var u = _d.BuatUnit("tank", _d.Pemain, TitikAman(5, 30));
            var w = _d.BuatUnit("warga", _d.Pemain, TitikAman(7, 30));
            var b = _d.BuatBangunan("menara", _d.Pemain, new Vector3(20, 0, 20));
            yield return PermainanUji.Bingkai(5);
            Assert.AreEqual(0, _p.Utama.GetComponentsInChildren<Collider>(true).Length, "tampilan tidak menambah hitbox");
            Assert.AreEqual(Data.Unit["tank"].Hp, u.HpMaks);
            Assert.AreEqual(0.9f, u.Radius);
            Assert.AreEqual(0.4f, w.Radius);
            Assert.AreEqual(Data.Unit["warga"].Laju, w.LajuMaks);
            Assert.AreEqual(Data.Bangunan["menara"].Ukuran, b.Ukuran);
            var agen = u.GetComponent<NavMeshAgent>();
            Assert.AreEqual(0.55f, agen.radius, 1e-5f);
            Assert.AreEqual(1, u.GetComponents<NavMeshAgent>().Length);
            Assert.AreEqual(1, b.GetComponentsInChildren<Bangunan>().Length);
            var alas = b.Alas();
            Assert.IsTrue(_p.Peta.Rintangan.Contains(alas), "alas bangunan tetap jadi rintangan navmesh");
        }

        [UnityTest]
        public IEnumerator UnitTetapSampaiKeTujuanDenganModel()
        {
            var u = _d.BuatUnit("prajurit", _d.Pemain, TitikAman(-10, 20));
            var tujuan = TitikAman(-10, 8);
            u.PerintahJalan(tujuan);
            // 12 m pada 6 m/s: sekitar 2 detik.
            yield return Detik(3.5f);
            Assert.Less(Geo.JarakDatar(u.transform.position, tujuan), 1.5f, "unit bermodel tetap sampai ke tujuan");
        }

        // ------------------------------------------------------------------ animasi

        [UnityTest]
        public IEnumerator KakiDanLenganBergerakSaatJalanDanDiamSaatBerhenti()
        {
            TanpaPrefab();
            var u = _d.BuatUnit("prajurit", _d.Pemain, TitikAman(-10, 20));
            yield return null;
            var wujud = u.transform.Find("Wujud");
            var kakiK = wujud.Find("KakiK");
            var lenganN = wujud.Find("LenganN");
            Assert.IsNotNull(kakiK);
            float diamK = Mathf.DeltaAngle(0, kakiK.localEulerAngles.x);
            Assert.AreEqual(0f, diamK, 0.5f, "diam: kaki tegak");
            u.PerintahJalan(TitikAman(-10, 2));
            float min = 999f, maks = -999f, minL = 999f, maksL = -999f;
            for (int i = 0; i < 90; i++)
            {
                yield return null;
                float sk = Mathf.DeltaAngle(0, kakiK.localEulerAngles.x);
                float sl = Mathf.DeltaAngle(0, lenganN.localEulerAngles.x);
                min = Mathf.Min(min, sk);
                maks = Mathf.Max(maks, sk);
                minL = Mathf.Min(minL, sl);
                maksL = Mathf.Max(maksL, sl);
            }
            Assert.Greater(maks - min, 25f, "kaki mengayun (selisih sudut " + (maks - min) + ")");
            Assert.Greater(maksL - minL, 5f, "lengan ikut mengayun");
            u.Berhenti();
            yield return Detik(1f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(0, kakiK.localEulerAngles.x), 1f, "berhenti: kaki kembali tegak");
        }

        [UnityTest]
        public IEnumerator RodaMeriamBerputarSaatJalan()
        {
            var tank = _d.BuatUnit("meriam", _d.Pemain, TitikAman(-10, 20));
            yield return null;
            var roda = tank.transform.Find("Wujud/RodaK");
            Assert.IsNotNull(roda);
            var awal = roda.localRotation;
            tank.PerintahJalan(TitikAman(-10, 4));
            float terjauh = 0f;   // putaran roda bisa melewati 360 derajat dalam 1 detik: ukur sudut terjauh, bukan sudut akhir
            for (int i = 0; i < 60; i++)
            {
                yield return null;
                terjauh = Mathf.Max(terjauh, Quaternion.Angle(awal, roda.localRotation));
            }
            Assert.Greater(terjauh, 20f, "roda berputar");
        }

        [UnityTest]
        public IEnumerator SerangMemicuPeristiwaDanAyunanLengan()
        {
            TanpaPrefab();
            var a = _d.BuatUnit("prajurit", _d.Pemain, TitikAman(-30, 0));
            var t = _d.BuatUnit("penembak", _d.Pemain, TitikAman(-26, 6));
            var k = _d.BuatUnit("tank", _d.Pemain, TitikAman(-22, 6));
            var m = _d.BuatUnit("meriam", _d.Pemain, TitikAman(-18, 6));
            yield return null;
            _ev.Clear();
            var lengan = a.transform.Find("Wujud/LenganK");
            float awal = Mathf.DeltaAngle(0, lengan.localEulerAngles.x);
            a.Meta.Atur("siap_pada", 1f);
            t.Meta.Atur("siap_pada", 1f);
            k.Meta.Atur("siap_pada", 1f);
            m.Meta.Atur("siap_pada", 1f);
            float simpang = 0f;
            for (int i = 0; i < 20; i++)
            {
                yield return null;
                simpang = Mathf.Max(simpang, Mathf.Abs(Mathf.DeltaAngle(awal, lengan.localEulerAngles.x)));
            }
            CollectionAssert.Contains(_ev, "pukul");
            CollectionAssert.Contains(_ev, "tembak");
            CollectionAssert.Contains(_ev, "meriam");
            Assert.AreEqual(2, _ev.FindAll(e => e == "meriam").Count, "tank dan meriam sama-sama 'meriam'");
            Assert.Greater(simpang, 30f, "lengan mengayun memukul (" + simpang + ")");
            Assert.Greater(_t.PartikelAktif, 0, "kilat moncong dan asap");
            // Serangan baru (siap_pada berubah) memicu lagi; nilai sama tidak.
            _ev.Clear();
            a.Meta.Atur("siap_pada", 1f);
            yield return null;
            CollectionAssert.DoesNotContain(_ev, "pukul");
            a.Meta.Atur("siap_pada", 2.2f);
            yield return null;
            CollectionAssert.Contains(_ev, "pukul");
        }

        [UnityTest]
        public IEnumerator LarasTankMenyentakSaatMenembak()
        {
            var k = _d.BuatUnit("tank", _d.Pemain, TitikAman(-22, 6));
            yield return null;
            var laras = k.transform.Find("Wujud/Laras");
            float z0 = laras.localPosition.z;
            k.Meta.Atur("siap_pada", 1f);
            float geser = 0f;
            for (int i = 0; i < 32; i++)   // LamaSerang 0,42 s = 25 bingkai; sisa bingkai memastikan laras sudah kembali
            {
                yield return null;
                geser = Mathf.Max(geser, Mathf.Abs(laras.localPosition.z - z0));
            }
            Assert.Greater(geser, 0.2f, "laras bergeser " + geser);
            Assert.AreEqual(z0, laras.localPosition.z, 0.01f, "kembali ke tempat semula");
        }

        [UnityTest]
        public IEnumerator LukaMemicuKilatDarahDanPeristiwa()
        {
            TanpaPrefab();
            var u = _d.BuatUnit("prajurit", _d.Pemain, TitikAman(-30, 0));
            var b = _d.BuatBangunan("barak", _d.Musuh, new Vector3(-30, 0, -20));
            yield return null;
            _ev.Clear();
            u.Meta.Atur("kena_pada", 5f);
            b.Meta.Atur("kena_pada", 5f);
            yield return null;
            CollectionAssert.Contains(_ev, "kena_unit");
            CollectionAssert.Contains(_ev, "kena_bangunan");
            Assert.IsTrue(_t.SedangBerkilat(u), "unit berkilat putih");
            var r = u.GetComponentInChildren<MeshRenderer>();
            Assert.AreEqual("AsSiyadah/Lapis", r.sharedMaterials[0].shader.name);
            yield return Detik(0.3f);
            Assert.IsFalse(_t.SedangBerkilat(u), "kilat padam");
            Assert.AreEqual("AsSiyadah/VertexColorLit", u.transform.Find("Wujud/Badan").GetComponent<MeshRenderer>().sharedMaterials[0].shader.name, "bahan asli kembali");
        }

        [UnityTest]
        public IEnumerator WargaProseduralMenebangMengayunKapakDanBerbunyiDanMembawaKarung()
        {
            TanpaPrefab();   // warga sungguhan kini prefab Blender; ayunan kapak dan karung adalah milik model prosedural cadangan
            var w = _d.BuatUnit("warga", _d.Pemain, TitikAman(8, 26));
            yield return null;
            var karung = w.transform.Find("Wujud/Karung");
            Assert.IsNotNull(karung);
            Assert.IsFalse(karung.gameObject.activeSelf, "karung tersembunyi di awal");
            var tugas = new TugasKumpul { Muatan = 0, Bahan = "kayu" };
            w.BeriTugas(tugas);
            _ev.Clear();
            var lengan = w.transform.Find("Wujud/LenganK");
            float min = 99f, maks = -99f;
            for (int i = 0; i < 100; i++)
            {
                yield return null;
                float s = Mathf.DeltaAngle(0, lengan.localEulerAngles.x);
                min = Mathf.Min(min, s);
                maks = Mathf.Max(maks, s);
            }
            Assert.Greater(maks - min, 60f, "lengan bekerja menebang");
            Assert.GreaterOrEqual(_ev.FindAll(e => e == "tebang").Count, 2, "peristiwa tebang tiap ayunan");
            Assert.IsFalse(karung.gameObject.activeSelf);
            tugas.Muatan = 7;
            yield return PermainanUji.Bingkai(2);
            Assert.IsTrue(karung.gameObject.activeSelf, "membawa muatan: karung tampak");
            tugas.Bahan = "emas";
            _ev.Clear();
            yield return Detik(1f);
            CollectionAssert.Contains(_ev, "tambang");
            tugas.Bahan = "pangan";
            _ev.Clear();
            yield return Detik(1f);
            CollectionAssert.Contains(_ev, "petik");
            w.BeriTugas(null);
            yield return PermainanUji.Bingkai(2);
            Assert.IsFalse(karung.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator WargaProseduralMembangunBerbunyiBangun()
        {
            TanpaPrefab();
            var w = _d.BuatUnit("warga", _d.Pemain, TitikAman(8, 26));
            yield return null;
            w.BeriTugas(new TugasBangun());
            _ev.Clear();
            yield return Detik(1.5f);
            CollectionAssert.Contains(_ev, "bangun");
        }

        [UnityTest]
        public IEnumerator BangunanBerasapLaluBerapiLaluPulih()
        {
            var b = _d.BuatBangunan("barak", _d.Musuh, new Vector3(-30, 0, -20));
            yield return null;
            Assert.AreEqual(0, b.GetComponentsInChildren<ParticleSystem>().Length);
            b.Kena(b.HpMaks * 0.6f);
            yield return PermainanUji.Bingkai(3);
            Assert.AreEqual(1, b.GetComponentsInChildren<ParticleSystem>().Length, "rusak parah: berasap");
            b.Kena(b.HpMaks * 0.2f);
            yield return PermainanUji.Bingkai(3);
            Assert.AreEqual(2, b.GetComponentsInChildren<ParticleSystem>().Length, "makin rusak: berapi");
            b.Pulihkan(b.HpMaks);
            yield return PermainanUji.Bingkai(3);
            Assert.AreEqual(0, b.GetComponentsInChildren<ParticleSystem>().Length, "diperbaiki: asap dan api hilang");
        }

        [UnityTest]
        public IEnumerator MenaraMenembakMemicuKilatDanPeristiwa()
        {
            var m = _d.BuatBangunan("menara", _d.Pemain, new Vector3(20, 0, 20));
            yield return null;
            _ev.Clear();
            m.Meta.Atur("siap_pada", 3f);
            yield return PermainanUji.Bingkai(2);
            CollectionAssert.Contains(_ev, "tembak");
        }

        // ------------------------------------------------------------------ mati dan runtuh

        [UnityTest]
        public IEnumerator PrajuritMatiJatuhMenjadiMayatLaluTenggelam()
        {
            TanpaPrefab();
            var u = _d.BuatUnit("prajurit", _d.Musuh, TitikAman(-30, 0));
            yield return null;
            _ev.Clear();
            int sebelum = _t.AkarEfek.childCount;
            u.Kena(9999f);
            yield return PermainanUji.Bingkai(2);
            CollectionAssert.Contains(_ev, "mati_unit");
            Assert.Greater(_t.AkarEfek.childCount, sebelum, "mayat ada di Efek");
            Transform mayat = null;
            foreach (Transform c in _t.AkarEfek) if (c.name == "Wujud") mayat = c;
            Assert.IsNotNull(mayat);
            yield return Detik(0.6f);
            Assert.Less(Vector3.Dot(mayat.up, Vector3.up), 0.35f, "mayat terbaring (up.y = " + Vector3.Dot(mayat.up, Vector3.up) + ")");
            Assert.AreEqual(0.12f, mayat.position.y, 0.02f);
            yield return Detik(3.7f);
            Assert.Less(mayat.position.y, 0f, "mulai tenggelam");
            yield return Detik(1.4f);
            Assert.IsTrue(mayat == null, "mayat dihapus");
        }

        [UnityTest]
        public IEnumerator TankMeledakMenjadiBangkaiBerasap()
        {
            var u = _d.BuatUnit("tank", _d.Musuh, TitikAman(-30, 0));
            yield return null;
            _ev.Clear();
            u.Kena(9999f);
            yield return PermainanUji.Bingkai(2);
            CollectionAssert.Contains(_ev, "ledak");
            CollectionAssert.DoesNotContain(_ev, "mati_unit");
            Transform bangkai = null;
            foreach (Transform c in _t.AkarEfek) if (c.name == "Wujud") bangkai = c;
            Assert.IsNotNull(bangkai);
            Assert.IsNotNull(bangkai.GetComponentInChildren<ParticleSystem>(), "bangkai berasap");
            var r = bangkai.GetComponentInChildren<MeshRenderer>();
            Assert.AreEqual("AsSiyadah/Lapis", r.sharedMaterials[0].shader.name, "bangkai kelabu");
            Assert.Greater(_t.PartikelAktif, 0);
            yield return Detik(0.2f);
            Assert.Greater(bangkai.position.y, 0.05f, "terlonjak sebentar");
            yield return Detik(8.6f);
            Assert.IsTrue(bangkai == null, "bangkai hilang");
        }

        [UnityTest]
        public IEnumerator BangunanHancurRuntuhDenganReruntuhanDanGuncangan()
        {
            var bk = _d.BuatBangunan("barak", _d.Musuh, new Vector3(-30, 0, -20));
            yield return null;
            _ev.Clear();
            bk.Kena(99999f);
            yield return PermainanUji.Bingkai(2);
            CollectionAssert.Contains(_ev, "runtuh");
            Assert.Greater(_t.Guncang, 0.2f, "kamera berguncang");
            var puing = _t.AkarEfek.Find("Puing");
            Assert.IsNotNull(puing);
            Assert.IsNotNull(puing.Find("Model"));
            Assert.IsNotNull(puing.Find("Tumpukan"));
            bool geser = false;
            for (int i = 0; i < 20; i++)
            {
                yield return null;
                if (_p.Kamera.OffsetGetar != Vector2.zero) geser = true;
            }
            Assert.IsTrue(geser, "kamera bergeser saat guncangan");
            yield return Detik(1.3f);
            Assert.AreEqual(0.08f, puing.Find("Model").localScale.y, 0.01f, "bangunan ambruk");
            Assert.AreEqual(1f, puing.Find("Tumpukan").localScale.y, 0.02f);
            yield return Detik(1f);
            Assert.AreEqual(Vector2.zero, _p.Kamera.OffsetGetar, "guncangan reda");
            yield return Detik(12f);
            Assert.IsTrue(puing == null, "puing dibersihkan");
        }

        [UnityTest]
        public IEnumerator SumberDiriBangunanHilangMembersihkanWujud()
        {
            int sebelum = _t.JumlahWujud;
            var u = _d.BuatUnit("prajurit", _d.Pemain, TitikAman(-10, 20));
            yield return null;
            Assert.AreEqual(sebelum + 1, _t.JumlahWujud);
            u.Kena(9999f);
            yield return PermainanUji.Bingkai(2);
            Assert.AreEqual(sebelum, _t.JumlahWujud);
        }

        // ------------------------------------------------------------------ efek

        [UnityTest]
        public IEnumerator BanyakLetusanTidakMelewatiBatasPartikelDanTanpaError()
        {
            // Modul tempur dan lawan sungguhan ikut berjalan dan menimbulkan letusan sendiri: matikan keputusannya supaya
            // yang diukur terutama letusan buatan uji ini (pembangunan warga lawan yang sudah berjalan tetap bisa berdebu).
            foreach (var nama in new[] { "tempur", "lawan" })
                if (_d.AmbilModul(nama) is Behaviour modul) modul.enabled = false;
            var units = new List<Unit>();
            for (int i = 0; i < 40; i++) units.Add(_d.BuatUnit(i % 2 == 0 ? "tank" : "prajurit", _d.Musuh, TitikAman(-40 + i, -10)));
            yield return null;
            foreach (var u in units)
            {
                u.Meta.Atur("kena_pada", 1f);
                u.Meta.Atur("siap_pada", 1f);
            }
            yield return null;
            foreach (var u in units) u.Kena(9999f);
            yield return PermainanUji.Bingkai(3);
            Assert.LessOrEqual(_t.UkuranKolamPartikel, ModulTampilan.BatasPartikel);
            Assert.AreEqual(ModulTampilan.BatasPartikel, _t.UkuranKolamPartikel, "kolam penuh saat letusan melimpah");
            // Dunia terus berjalan (warga lawan membangun, dst.) dan menimbulkan letusan baru; yang dituntut: kolam menguras diri,
            // yaitu ada bingkai tanpa letusan memancar dalam 15 detik (slot tidak tersangkut memancar selamanya).
            bool habis = false;
            for (int i = 0; i < 15 * 60 && !habis; i++)
            {
                yield return null;
                habis = _t.PartikelAktif == 0;
            }
            Assert.IsTrue(habis, "semua letusan selesai (aktif " + _t.PartikelAktif + ")");
        }

        [UnityTest]
        public IEnumerator PeluruMendapatJejakDanBeratBerasap()
        {
            var ringan = new GameObject("PeluruRingan");
            ringan.transform.SetParent(_d.transform, false);
            ringan.transform.position = new Vector3(0, 1, 20);
            ringan.AddComponent<PeluruAnggota>().Luka = 9f;
            GameObject.CreatePrimitive(PrimitiveType.Sphere).transform.SetParent(ringan.transform, false);
            var berat = new GameObject("PeluruBerat");
            berat.transform.SetParent(_d.transform, false);
            berat.transform.position = new Vector3(0, 1, 22);
            berat.AddComponent<PeluruAntarmuka>().Luka = 35f;
            yield return PermainanUji.Bingkai(3);
            Assert.AreEqual(2, _t.JumlahPeluru);
            Assert.IsNotNull(ringan.transform.Find("Jejak"));
            Assert.IsNotNull(berat.transform.Find("Jejak"));
            Assert.AreEqual(0, ringan.GetComponentsInChildren<ParticleSystem>().Length, "peluru ringan tanpa asap");
            Assert.AreEqual(1, berat.GetComponentsInChildren<ParticleSystem>().Length, "peluru berat berasap");
            // Bola lama dilepas; jejak menghadap berlawanan arah terbang.
            Assert.AreEqual(1, ringan.GetComponentsInChildren<MeshFilter>().Length, "tinggal mesh jejak");
            for (int i = 0; i < 10; i++)
            {
                ringan.transform.position += new Vector3(0.5f, 0, 0);
                yield return null;
            }
            Assert.Greater(Vector3.Dot(ringan.transform.Find("Jejak").forward, Vector3.left), 0.9f, "ekor jejak di belakang peluru");
            UnityEngine.Object.Destroy(ringan);
            yield return PermainanUji.Bingkai(2);
            Assert.AreEqual(1, _t.JumlahPeluru, "peluru yang hilang dibersihkan");
        }

        [UnityTest]
        public IEnumerator PeluruModulTempurSungguhanMendapatJejakSesuaiBeratnya()
        {
            // Peluru Tempur memakai bidang privat _luka/_penyerang; peluru dikolamkan dan dipakai ulang oleh unit berbeda.
            var penembak = _d.BuatUnit("penembak", _d.Pemain, TitikAman(-30, 0));
            var sasaran = _d.BuatUnit("prajurit", _d.Musuh, TitikAman(-30, -8));
            AsSiyadah.Tempur.Peluru ringan = null;
            for (int i = 0; i < 4 * 60 && ringan == null; i++)
            {
                yield return null;
                foreach (var p in _d.GetComponentsInChildren<AsSiyadah.Tempur.Peluru>(false)) ringan = p;
            }
            Assert.IsNotNull(ringan, "penembak menembakkan peluru (modul tempur sungguhan)");
            yield return null;
            Assert.IsNotNull(ringan.transform.Find("Jejak"), "peluru tempur sungguhan diberi jejak cahaya");
            Assert.AreEqual(0, ringan.GetComponentsInChildren<ParticleSystem>().Length, "peluru senapan tanpa asap");
            Assert.GreaterOrEqual(_t.JumlahPeluru, 1);
            Assert.IsNull(ringan.transform.Find("Visual"), "bola kuning bawaan modul tempur dilepas");

            // Tank menembak peluru berat: asap. Peluru dari kolam (dipakai ulang) harus ikut berganti jenis.
            _d.BuatUnit("tank", _d.Pemain, TitikAman(-26, 0));
            AsSiyadah.Tempur.Peluru berat = null;
            for (int i = 0; i < 8 * 60 && berat == null; i++)
            {
                yield return null;
                foreach (var p in _d.GetComponentsInChildren<AsSiyadah.Tempur.Peluru>(false))
                    if (p.GetComponentsInChildren<ParticleSystem>().Length > 0) berat = p;
            }
            Assert.IsNotNull(berat, "peluru berat (tank) berasap, termasuk bila berasal dari kolam yang dipakai ulang");
        }

        // ------------------------------------------------------------------ nuklir

        [UnityTest]
        public IEnumerator RudalNuklirLuncurJatuhDenganSemuaEfek()
        {
            var per = new PeradabanTiruan();
            _t.SambungPeradaban(per);
            var hud = new HudTiruan();
            _t.PasangHud(hud);
            Assert.AreEqual(1, hud.Dipasang);
            Assert.AreSame(_d, hud.DuniaDiterima);
            Assert.AreSame(_t, hud.TampilanDiterima);
            Assert.AreSame(_p.Kamera, hud.KameraDiterima);
            Assert.AreSame(_d.UiAkar, hud.UiDiterima);
            var titik = new Vector3(0, 0, 0);
            per.Luncur(titik, 3f);
            yield return null;
            CollectionAssert.Contains(_ev, "nuklir_luncur");
            Assert.AreEqual(1, _t.JumlahRudal);
            var rudal = _t.AkarEfek.Find("Rudal");
            Assert.IsNotNull(rudal);
            Assert.AreEqual(170f, rudal.position.y, 1f);
            Assert.AreEqual(1.6f, rudal.localScale.x, 1e-4f);
            Assert.IsNotNull(rudal.GetComponentInChildren<ParticleSystem>(), "jejak api");
            yield return Detik(1.5f);
            float y = rudal.position.y;
            Assert.Less(y, 170f * 0.8f + 2f, "rudal menukik");
            Assert.Greater(y, 2f);
            yield return Detik(1.6f);
            per.Jatuh(titik);
            yield return PermainanUji.Bingkai(2);
            CollectionAssert.Contains(_ev, "nuklir_ledak");
            Assert.AreEqual(0, _t.JumlahRudal);
            Assert.IsTrue(rudal == null, "rudal dihapus saat jatuh");
            Assert.AreEqual(1, hud.Kilat.Count, "kilat putih lewat HUD");
            Assert.AreEqual(1f, hud.Kilat[0]);
            Assert.Greater(_t.Guncang, 1.4f, "guncangan 1,6 detik");
            foreach (var nama in new[] { "BolaApi", "GelombangKejut", "AwanJamur", "BekasLedakan" })
                Assert.IsNotNull(_t.AkarEfek.Find(nama), nama);
            yield return Detik(0.8f);
            float radius = Data.Nuklir.Radius;
            Assert.AreEqual(radius * 0.9f, _t.AkarEfek.Find("BolaApi").localScale.x, 0.1f, "bola api membesar");
            Assert.Greater(_t.AkarEfek.Find("GelombangKejut").localScale.x, 1f);
            Assert.Greater(_t.AkarEfek.Find("AwanJamur").localScale.x, 0.15f);
            yield return Detik(2.5f);
            Assert.IsNull(_t.AkarEfek.Find("BolaApi"), "bola api padam");
            Assert.IsNull(_t.AkarEfek.Find("GelombangKejut"));
            Assert.IsNotNull(_t.AkarEfek.Find("AwanJamur"), "awan jamur masih ada");
            Assert.AreEqual(radius / 14f, _t.AkarEfek.Find("AwanJamur").localScale.x, 0.05f, "jamur selesai membesar");
            yield return Detik(10f);
            Assert.IsNull(_t.AkarEfek.Find("AwanJamur"), "awan jamur memudar lalu hilang");
            Assert.IsNotNull(_t.AkarEfek.Find("BekasLedakan"), "bekas ledakan bertahan");
        }

        [UnityTest]
        public IEnumerator HudSungguhanTerpasangDanKilatNuklirLewatHud()
        {
            var hud = _t.Hud as Hud;
            Assert.IsNotNull(hud, "modul tampilan memasang Hud sungguhan");
            Assert.AreSame(_d, hud.Dunia);
            Assert.AreSame(_d.UiAkar, hud.Ui);
            Assert.AreSame(_p.Kamera, hud.Kamera);
            Assert.AreSame(_t, hud.Tampilan, "Hud tahu modul tampilan yang memasangnya");
            Assert.AreSame(_d.UiAkar, hud.transform.parent, "Hud anak Ui");
            Assert.AreEqual(1, _d.UiAkar.GetComponentsInChildren<Hud>(true).Length, "satu Hud");
            Assert.IsNotNull(hud.Bilah, "bilah bahan HUD dibuat");
            Assert.IsNotNull(hud.Minimap, "minimap HUD dibuat");
            Assert.AreEqual(0f, hud.AlfaKilat, "belum ada kilat");

            var per = new PeradabanTiruan();
            _t.SambungPeradaban(per);
            per.Luncur(Vector3.zero, 1f);
            yield return PermainanUji.Bingkai(2);
            Assert.AreEqual(0f, hud.AlfaKilat, "rudal baru meluncur: belum ada kilat");
            per.Jatuh(Vector3.zero);
            yield return PermainanUji.Bingkai(2);
            Assert.Greater(hud.AlfaKilat, 0.9f, "nuklir jatuh: Hud.KilatPutih(1) menyalakan layar putih");
            Assert.IsFalse(_t.KilatBawaanAktif, "kilat bawaan modul tampilan tidak dipakai bila Hud ada");
            Assert.IsNull(_d.UiAkar.Find("KilatPutih"), "tidak ada lapisan putih ganda di bawah Ui");
            // Hud memakai waktu tak berskala (tetap hidup saat jeda): tunggu waktu nyata 1 detik lebih.
            yield return new WaitForSecondsRealtime(1.3f);
            Assert.AreEqual(0f, hud.AlfaKilat, 0.01f, "kilat memudar habis");
        }

        [UnityTest]
        public IEnumerator NuklirDariPeradabanSungguhanTampakLewatTampilanDanHud()
        {
            // Padanan _uji_nuklir uji_tampilan.gd: modul peradaban sungguhan meluncurkan, tampilan menggambar, suara dan Hud ikut.
            var per = _d.AmbilModul("peradaban") as IPeradaban;
            Assert.IsNotNull(per, "modul peradaban sungguhan dimuat");
            var tim = _d.Pemain;
            tim.Teknologi.Add("nuklir");
            tim.Stok["uranium"] = 500;
            tim.Stok["emas"] = 500;
            var hud = (Hud)_t.Hud;
            Assert.IsTrue(per.LuncurkanNuklir(tim, new Vector3(0, 0, 0)), "rudal diluncurkan");
            yield return Detik(1f);
            CollectionAssert.Contains(_ev, "nuklir_luncur");
            Assert.AreEqual(1, _t.JumlahRudal, "rudal tampak melayang");
            Assert.IsNotNull(_t.AkarEfek.Find("Rudal"));
            Assert.IsTrue(_s.Pemutar.SireneMenyala, "sirene menyala selama rudal melayang");
            yield return Detik(Data.Nuklir.Jatuh + 1f);
            CollectionAssert.Contains(_ev, "nuklir_ledak");
            Assert.AreEqual(0, _t.JumlahRudal);
            Assert.IsFalse(_s.Pemutar.SireneMenyala, "sirene padam saat ledakan");
            Assert.IsNotNull(_t.AkarEfek.Find("AwanJamur"), "awan jamur ada");
            Assert.IsNotNull(_t.AkarEfek.Find("BekasLedakan"));
            Assert.Greater(hud.AlfaKilat, 0f, "layar masih berkilat putih lewat Hud (memudar 1 detik waktu nyata)");
        }

        [UnityTest]
        public IEnumerator KilatPutihBawaanBilaTanpaHud()
        {
            _t.PasangHud(null);
            Assert.IsNull(_t.Hud, "tanpa HUD");
            var per = new PeradabanTiruan();
            _t.SambungPeradaban(per);
            per.Luncur(Vector3.zero, 1f);
            yield return PermainanUji.Bingkai(1);
            per.Jatuh(Vector3.zero);
            yield return PermainanUji.Bingkai(3);
            Assert.IsTrue(_t.KilatBawaanAktif);
            var kilat = _d.UiAkar.Find("KilatPutih").GetComponent<Image>();
            Assert.Greater(kilat.color.a, 0.5f);
            yield return Detik(1.2f);
            Assert.IsFalse(_t.KilatBawaanAktif);
            Assert.IsFalse(kilat.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator SelesaiPermainanMembersihkanRudal()
        {
            var per = new PeradabanTiruan();
            _t.SambungPeradaban(per);
            per.Luncur(new Vector3(5, 0, 5), 20f);
            yield return null;
            Assert.AreEqual(1, _t.JumlahRudal);
            _d.Akhiri(true);
            yield return PermainanUji.Bingkai(2);
            Assert.AreEqual(0, _t.JumlahRudal);
            Assert.IsNull(_t.AkarEfek.Find("Rudal"));
        }

        // ------------------------------------------------------------------ model prefab (Blender)

        private GameObject BuatPrefabTiruan(out AnimasiTiruan anim)
        {
            var prefab = new GameObject("PrefabTiruan");
            prefab.SetActive(false);
            anim = prefab.AddComponent<AnimasiTiruan>();
            var kubus = GameObject.CreatePrimitive(PrimitiveType.Cube);
            UnityEngine.Object.Destroy(kubus.GetComponent<Collider>());
            kubus.transform.SetParent(prefab.transform, false);
            kubus.transform.localPosition = new Vector3(0, 0.9f, 0);
            kubus.transform.localScale = new Vector3(0.5f, 1.8f, 0.5f);
            return prefab;
        }

        [UnityTest]
        public IEnumerator PrefabBlenderDipakaiBilaAdaDanProseduralBilaTidak()
        {
            var prefab = BuatPrefabTiruan(out _);
            ModelPrefab.Pemuat = jenis => jenis == "prajurit" ? prefab : null;
            Assert.IsTrue(ModelPrefab.Ada("prajurit"));
            Assert.IsFalse(ModelPrefab.Ada("warga"));
            var prajurit = _d.BuatUnit("prajurit", _d.Pemain, TitikAman(-10, 20));
            var warga = _d.BuatUnit("warga", _d.Pemain, TitikAman(-8, 20));
            yield return null;
            var wujud = prajurit.transform.Find("Wujud");
            Assert.IsNotNull(wujud);
            Assert.IsNotNull(wujud.GetComponent<AnimasiTiruan>(), "prajurit memakai prefab");
            Assert.IsNull(wujud.Find("KakiK"), "bukan model prosedural");
            Assert.IsNotNull(warga.transform.Find("Wujud/KakiK"), "jenis tanpa prefab tetap prosedural");
            Assert.AreEqual(_d.Pemain.Warna, wujud.GetComponent<AnimasiTiruan>().Warna, "warna tim lewat IWarnaTim");
            var musuh = _d.BuatUnit("prajurit", _d.Musuh, TitikAman(-6, -20));
            yield return null;
            Assert.AreEqual(_d.Musuh.Warna, musuh.transform.Find("Wujud").GetComponent<AnimasiTiruan>().Warna);
            UnityEngine.Object.Destroy(prefab);
        }

        [UnityTest]
        public IEnumerator PrefabMenerimaLajuSerangDanMati()
        {
            var prefab = BuatPrefabTiruan(out _);
            ModelPrefab.Pemuat = jenis => jenis == "prajurit" ? prefab : null;
            var u = _d.BuatUnit("prajurit", _d.Pemain, TitikAman(-10, 20));
            yield return PermainanUji.Bingkai(3);
            var anim = u.transform.Find("Wujud").GetComponent<AnimasiTiruan>();
            Assert.Greater(anim.Laju.Count, 0, "SetLaju dipanggil tiap bingkai");
            Assert.AreEqual(0f, anim.Laju[anim.Laju.Count - 1], "diam: laju 0");
            u.PerintahJalan(TitikAman(-10, 4));
            yield return Detik(0.7f);
            Assert.Greater(anim.Laju[anim.Laju.Count - 1], 3f, "jalan: laju dunia (m/s)");
            u.Berhenti();
            yield return Detik(0.5f);
            Assert.AreEqual(0f, anim.Laju[anim.Laju.Count - 1]);
            Assert.AreEqual(0, anim.Serangan.Count);
            _ev.Clear();
            u.Meta.Atur("siap_pada", 1f);
            yield return PermainanUji.Bingkai(2);
            Assert.AreEqual(1, anim.Serangan.Count, "Serang dipanggil sekali per serangan baru");
            Assert.AreEqual(ModulTampilan.LamaSerang, anim.Serangan[0], 1e-5f);
            CollectionAssert.Contains(_ev, "pukul");
            u.Meta.Atur("kena_pada", 2f);
            yield return null;
            Assert.IsTrue(_t.SedangBerkilat(u), "kilat luka juga untuk prefab");
            yield return Detik(0.3f);
            Assert.IsFalse(_t.SedangBerkilat(u));
            Assert.IsFalse(anim.MatiDipanggil);
            _ev.Clear();
            u.Kena(9999f);
            yield return PermainanUji.Bingkai(2);
            CollectionAssert.Contains(_ev, "mati_unit");
            AnimasiTiruan bangkai = null;
            foreach (var a in _t.AkarEfek.GetComponentsInChildren<AnimasiTiruan>()) bangkai = a;
            Assert.IsNotNull(bangkai, "bangkai prefab ada di Efek");
            Assert.IsTrue(bangkai.MatiDipanggil, "Mati() dipanggil pada bangkai");
            Assert.AreEqual(_d.Pemain.Warna, bangkai.Warna);
            yield return Detik(6f);
            Assert.IsTrue(bangkai == null, "bangkai dibersihkan");
            UnityEngine.Object.Destroy(prefab);
        }

        // ------------------------------------------------------------------ prajurit Blender sungguhan (Resources/Unit/Prajurit.prefab)

        private static bool Di(Animator a, string nama) => a.GetCurrentAnimatorStateInfo(0).IsName(nama);

        [UnityTest]
        public IEnumerator PrajuritSungguhanMemakaiPrefabBlenderBerwarnaTim()
        {
            Assert.IsTrue(ModelPrefab.Ada("prajurit"), "Resources/Unit/Prajurit.prefab ditemukan untuk jenis 'prajurit'");
            Assert.IsFalse(ModelPrefab.Ada("teknisi"), "jenis lain belum punya prefab Blender");
            var u = _d.BuatUnit("prajurit", _d.Pemain, TitikAman(-10, 20));
            var m = _d.BuatUnit("prajurit", _d.Musuh, TitikAman(-6, -20));
            yield return PermainanUji.Bingkai(2);
            var wujud = u.transform.Find("Wujud");
            Assert.IsNotNull(wujud);
            Assert.IsNull(wujud.Find("KakiK"), "bukan model prosedural");
            Assert.Greater(wujud.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length, 0, "model berangka (skinned mesh)");
            Assert.Greater(HitungRenderer(wujud.gameObject), 0);
            var pengendali = wujud.GetComponent<PengendaliAnimasi>();
            Assert.IsNotNull(pengendali);
            Assert.IsNotNull(wujud.GetComponent<Animator>().runtimeAnimatorController);
            var warna = wujud.GetComponent<WarnaTim>();
            Assert.IsNotNull(warna);
            Assert.Greater(warna.JumlahSlot, 0, "ada slot material WARNA_TIM");
            Assert.AreEqual(_d.Pemain.Warna, warna.Warna);
            Assert.AreEqual(_d.Musuh.Warna, m.transform.Find("Wujud").GetComponent<WarnaTim>().Warna, "musuh berwarna tim musuh");
            Assert.AreEqual(0, u.GetComponentsInChildren<Collider>(true).Length, "prefab tidak membawa hitbox");
            Assert.AreEqual(1, u.GetComponents<NavMeshAgent>().Length);
        }

        [UnityTest]
        public IEnumerator PrajuritSungguhanAnimasiDiamJalanSerangDanMati()
        {
            var u = _d.BuatUnit("prajurit", _d.Pemain, TitikAman(-10, 20));
            yield return PermainanUji.Bingkai(10);
            var an = u.transform.Find("Wujud").GetComponent<Animator>();
            Assert.IsTrue(Di(an, "Diam"), "awal: Diam");
            u.PerintahJalan(TitikAman(-10, 2));
            yield return Detik(0.8f);
            Assert.IsTrue(Di(an, "Jalan"), "bergerak: klip Jalan");
            Assert.Greater(an.GetFloat("KecepatanJalan"), 0.99f, "kecepatan klip mengikuti laju unit");
            u.Berhenti();
            yield return Detik(0.8f);
            Assert.IsTrue(Di(an, "Diam"), "berhenti: kembali Diam");
            Assert.AreEqual(0f, an.GetFloat("Laju"), 1e-4f);

            u.Meta.Atur("siap_pada", 1f);
            bool serang = false;
            for (int i = 0; i < 30 && !serang; i++)
            {
                yield return null;
                serang = Di(an, "Serang");
            }
            Assert.IsTrue(serang, "siap_pada berubah: klip Serang dimainkan");
            yield return Detik(1f);
            Assert.IsTrue(Di(an, "Diam"), "selesai menyerang: kembali Diam");

            _ev.Clear();
            u.Kena(9999f);
            yield return PermainanUji.Bingkai(2);
            CollectionAssert.Contains(_ev, "mati_unit");
            PengendaliAnimasi bangkai = null;
            foreach (var p in _t.AkarEfek.GetComponentsInChildren<PengendaliAnimasi>()) bangkai = p;
            Assert.IsNotNull(bangkai, "bangkai prajurit ada di Efek");
            Assert.IsTrue(bangkai.SudahMati, "Mati() dipanggil pada bangkai");
            yield return Detik(0.6f);
            Assert.IsTrue(Di(bangkai.Animator, "Mati"), "klip Mati dimainkan");
            Assert.AreEqual(_d.Pemain.Warna, bangkai.GetComponent<WarnaTim>().Warna, "bangkai tetap berwarna tim");
            yield return Detik(5.5f);
            Assert.IsTrue(bangkai == null, "bangkai dibersihkan setelah tenggelam");
        }

        // ------------------------------------------------------------------ warga Blender sungguhan (Resources/Unit/Warga.prefab)

        [UnityTest]
        public IEnumerator WargaSungguhanMemakaiPrefabBlenderBerwarnaTimTanpaMengubahAturan()
        {
            Assert.IsTrue(ModelPrefab.Ada("warga"), "Resources/Unit/Warga.prefab ditemukan untuk jenis 'warga'");
            var w = _d.BuatUnit("warga", _d.Pemain, TitikAman(7, 30));
            var m = _d.BuatUnit("warga", _d.Musuh, TitikAman(11, -20));
            yield return PermainanUji.Bingkai(2);
            var wujud = w.transform.Find("Wujud");
            Assert.IsNotNull(wujud);
            Assert.IsNull(wujud.Find("KakiK"), "bukan model prosedural");
            Assert.IsNull(wujud.Find("Karung"), "tanpa karung prosedural");
            Assert.Greater(wujud.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length, 0, "model berangka");
            Assert.IsNotNull(wujud.GetComponent<PengendaliAnimasi>());
            var warna = wujud.GetComponent<WarnaTim>();
            Assert.AreEqual(2, warna.JumlahSlot, "garis helm dan pelat ransel");
            Assert.AreEqual(_d.Pemain.Warna, warna.Warna);
            Assert.AreEqual(_d.Musuh.Warna, m.transform.Find("Wujud").GetComponent<WarnaTim>().Warna, "musuh berwarna tim musuh");
            Assert.AreNotEqual(_d.Pemain.Warna, _d.Musuh.Warna);
            // aturan permainan tidak berubah oleh model
            Assert.AreEqual(0, w.GetComponentsInChildren<Collider>(true).Length, "prefab tidak membawa hitbox");
            Assert.AreEqual(1, w.GetComponents<NavMeshAgent>().Length);
            Assert.AreEqual(0.4f, w.Radius);
            Assert.AreEqual(Data.Unit["warga"].Hp, w.HpMaks);
            Assert.AreEqual(Data.Unit["warga"].Laju, w.LajuMaks);
            // ukuran dunia: tinggi ±1,8 m, kaki di tanah (model prosedural lama sama tingginya), menghadap arah unit
            float minY = float.MaxValue, maksY = float.MinValue;
            foreach (var r in wujud.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = new Mesh();
                r.BakeMesh(mesh, true);
                foreach (var v in mesh.vertices)
                {
                    float y = r.transform.TransformPoint(v).y - w.transform.position.y;
                    minY = Mathf.Min(minY, y); maksY = Mathf.Max(maksY, y);
                }
                UnityEngine.Object.Destroy(mesh);
            }
            Assert.AreEqual(0f, minY, 0.05f, "kaki menapak");
            Assert.AreEqual(1.8f, maksY - minY, 0.08f, "tinggi 1,8 m");
        }

        [UnityTest]
        public IEnumerator WargaSungguhanAnimasiDiamJalanSerangDanMatiTidakTenggelam()
        {
            var u = _d.BuatUnit("warga", _d.Pemain, TitikAman(-10, 20));
            yield return PermainanUji.Bingkai(10);
            var an = u.transform.Find("Wujud").GetComponent<Animator>();
            Assert.IsTrue(Di(an, "Diam"), "awal: Diam");
            u.PerintahJalan(TitikAman(-10, 2));
            yield return Detik(0.8f);
            Assert.IsTrue(Di(an, "Jalan"), "bergerak: klip Jalan");
            u.Berhenti();
            yield return Detik(0.8f);
            Assert.IsTrue(Di(an, "Diam"), "berhenti: kembali Diam");

            u.Meta.Atur("siap_pada", 1f);
            bool serang = false;
            for (int i = 0; i < 30 && !serang; i++) { yield return null; serang = Di(an, "Serang"); }
            Assert.IsTrue(serang, "siap_pada berubah: klip Serang");
            yield return Detik(1f);
            Assert.IsTrue(Di(an, "Diam"), "selesai menyerang: kembali Diam");

            _ev.Clear();
            var pos = u.transform.position;
            u.Kena(9999f);
            yield return PermainanUji.Bingkai(2);
            CollectionAssert.Contains(_ev, "mati_unit");
            PengendaliAnimasi bangkai = null;
            foreach (var p in _t.AkarEfek.GetComponentsInChildren<PengendaliAnimasi>()) bangkai = p;
            Assert.IsNotNull(bangkai, "bangkai warga ada di Efek");
            Assert.IsTrue(bangkai.SudahMati);
            Assert.AreEqual(_d.Pemain.Warna, bangkai.GetComponent<WarnaTim>().Warna, "bangkai tetap berwarna tim");
            yield return Detik(1.8f);   // klip Mati selesai, belum mulai tenggelam (4,5 s)
            Assert.IsTrue(Di(bangkai.Animator, "Mati"));
            float minY = float.MaxValue;
            foreach (var r in bangkai.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = new Mesh();
                r.BakeMesh(mesh, true);
                foreach (var v in mesh.vertices) minY = Mathf.Min(minY, r.transform.TransformPoint(v).y);
                UnityEngine.Object.Destroy(mesh);
            }
            Assert.GreaterOrEqual(minY, -0.12f, "mayat tidak tenggelam ke tanah sebelum waktunya");
            yield return Detik(5f);
            Assert.IsTrue(bangkai == null, "bangkai dibersihkan setelah tenggelam");
        }

        [UnityTest]
        public IEnumerator WargaSungguhanBekerjaMasihBerbunyiTanpaKlipKerja()
        {
            var w = _d.BuatUnit("warga", _d.Pemain, TitikAman(8, 26));
            yield return null;
            Assert.IsNotNull(w.transform.Find("Wujud").GetComponent<PengendaliAnimasi>(), "model Blender terpasang");
            var tugas = new TugasKumpul { Muatan = 0, Bahan = "kayu" };
            w.BeriTugas(tugas);
            _ev.Clear();
            yield return Detik(1.6f);
            Assert.GreaterOrEqual(_ev.FindAll(e => e == "tebang").Count, 2, "bunyi tebang tiap ayunan walau modelnya tidak mengayun");
            tugas.Bahan = "pangan";
            _ev.Clear();
            yield return Detik(1f);
            CollectionAssert.Contains(_ev, "petik");
            w.BeriTugas(new TugasBangun());
            _ev.Clear();
            yield return Detik(1.5f);
            CollectionAssert.Contains(_ev, "bangun");
            Assert.AreEqual(0, w.GetComponentsInChildren<Collider>(true).Length);
        }

        // ------------------------------------------------------------------ suara dan HUD

        [UnityTest]
        public IEnumerator ModulSuaraMenyambungPeristiwaPesanDanSelesai()
        {
            Assert.IsNotNull(_s.Pemutar);
            Assert.IsNotNull(_s.Penghubung);
            Assert.AreSame(_p.Kamera.Kamera.transform, _s.Pemutar.Pendengar);
            Assert.IsTrue(_s.Pemutar.Pendengar.GetComponent<AudioListener>() != null);
            var pos = new Vector3(0, 0, 30);
            _t.Pancar("pukul", pos);
            _t.Pancar("runtuh", pos);
            Assert.AreEqual(1, _s.Pemutar.HitungBunyi3D["pukul"]);
            Assert.AreEqual(1, _s.Pemutar.HitungBunyi3D["runtuh"]);
            _d.KirimPesan("Markas diserang!");
            Assert.AreEqual("peringatan", _s.Pemutar.KlipUiTerakhir);
            _t.Pancar("nuklir_luncur", pos);
            Assert.IsTrue(_s.Pemutar.SireneMenyala);
            _t.Pancar("nuklir_ledak", pos);
            Assert.IsFalse(_s.Pemutar.SireneMenyala);
            Assert.AreEqual("nuklir_ledak", _s.Pemutar.KlipUiTerakhir);
            _d.Akhiri(false);
            Assert.IsTrue(_s.Pemutar.Selesai);
            Assert.AreEqual("kalah", _s.Pemutar.KlipUiTerakhir);
            yield return null;
        }

        [UnityTest]
        public IEnumerator PeristiwaTampilanSungguhanDidengarSuara()
        {
            var u = _d.BuatUnit("prajurit", _d.Pemain, TitikAman(0, 28));
            yield return null;
            u.Meta.Atur("siap_pada", 1f);
            yield return PermainanUji.Bingkai(2);
            Assert.GreaterOrEqual(_s.Pemutar.HitungBunyi3D.TryGetValue("pukul", out var n) ? n : 0, 1, "serangan berbunyi");
        }

        [UnityTest]
        public IEnumerator TombolUiMendapatBunyiKlik()
        {
            int sebelum = _s.JumlahTombolTersambung;
            var go = new GameObject("TombolUji", typeof(RectTransform));
            go.transform.SetParent(_d.UiAkar, false);
            go.AddComponent<Image>();
            var tombol = go.AddComponent<Button>();
            // ModulSuara memindai tombol tiap 0,25 detik WAKTU NYATA (unscaledDeltaTime); dengan captureFramerate satu bingkai uji
            // hanya Â±0,3 ms waktu nyata, jadi tunggu waktu nyata (bukan Detik()).
            yield return new WaitForSecondsRealtime(0.6f);
            Assert.AreEqual(sebelum + 1, _s.JumlahTombolTersambung, "tombol baru tersambung ke bunyi klik");
            tombol.onClick.Invoke();
            Assert.AreEqual("klik", _s.Pemutar.KlipUiTerakhir);
        }

        [UnityTest]
        public IEnumerator TombolMMengabarkanStatusMusikLewatPesanDunia()
        {
            var pesan = new List<string>();
            _d.Pesan += pesan.Add;
            _s.Pemutar.AlihkanMusik();
            CollectionAssert.Contains(pesan, "Musik mati");
            _s.Pemutar.AlihkanMusik();
            CollectionAssert.Contains(pesan, "Musik nyala");
            yield return null;
        }
    }

    internal static class UjiPembantu
    {
        public static Mesh sharedMesh(this MeshRenderer r)
        {
            var f = r.GetComponent<MeshFilter>();
            return f != null ? f.sharedMesh : null;
        }
    }
}
