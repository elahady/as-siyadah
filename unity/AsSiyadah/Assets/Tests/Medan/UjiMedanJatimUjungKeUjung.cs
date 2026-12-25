using System.Collections;
using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using AsSiyadah.Penghuni;
using AsSiyadah.Tampilan;
using AsSiyadah.Tempur;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using TempurModul = AsSiyadah.Tempur.Tempur;

namespace AsSiyadah.Tests.MedanUji
{
    /// <summary>
    /// Paket F: uji integrasi medan Jatim dari ujung ke ujung. Sebagian besar mulai dari adegan <c>Jatim.unity</c> (dimuat bertahap seperti
    /// pemain sungguhan), memakai penghuni asli paket C (bukan entitas buatan uji), kepemilikan paket D, selimut paket G, dan HUD.
    /// Tiap uji membersihkan dunia dan mengembalikan <c>Sesi.Mode</c> (domain reload dimatikan).
    /// </summary>
    public sealed class UjiMedanJatimUjungKeUjung
    {
        private PermainanUji _p;
        private Utama _utama;
        private Dunia _d;
        private PenjagaDaerah _penjaga;
        private readonly List<string> _pesan = new List<string>();

        [TearDown]
        public void Bersihkan()
        {
            _p?.Selesai();
            _p = null;
            if (_utama != null)
            {
                Object.Destroy(_utama.gameObject);
                foreach (var akar in SceneManager.GetActiveScene().GetRootGameObjects()) Object.Destroy(akar);
                Time.captureFramerate = 0;
                Sesi.Setel();
            }
            _utama = null;
            _d = null;
            _penjaga = null;
        }

        // ------------------------------------------------------------------ pembantu

        /// <summary>Muat adegan Jatim.unity sampai selesai memuat bertahap (layar muat tertutup).</summary>
        private IEnumerator MuatAdegan()
        {
            Sesi.Setel();
            Time.captureFramerate = 60;
            yield return SceneManager.LoadSceneAsync("Jatim");
            yield return null;
            _utama = Utama.Saat;
            Assert.IsNotNull(_utama, "adegan Jatim membangun Utama");
            int bingkai = 0;
            while (_utama.Memuat && bingkai < 6000) { bingkai++; yield return null; }
            Assert.IsFalse(_utama.Memuat, "selesai memuat");
            yield return PermainanUji.Bingkai(5);
            Pasang(_utama);
        }

        /// <summary>Jatim lewat Utama buatan uji (sinkron, tanpa adegan): untuk uji yang tidak peduli proses muat.</summary>
        private IEnumerator MulaiLangsung()
        {
            _p = PermainanUji.Mulai(modeUji: false, ModeMedan.Jatim);
            yield return PermainanUji.Bingkai(5);
            Pasang(_p.Utama);
        }

        private void Pasang(Utama u)
        {
            _d = u.Dunia;
            _penjaga = _d.AmbilModul<PenjagaDaerah>();
            _pesan.Clear();
            _d.Pesan += _pesan.Add;
        }

        /// <summary>Redam semua daerah dan jauhkan kamera/pemain, supaya hanya daerah yang kita bangunkan yang hidup.</summary>
        private IEnumerator Tenangkan()
        {
            foreach (var e in _d.SemuaEntitas()) if (e.Tim == _d.Pemain) _d.Lepas(e);
            _d.Kamera.Jarak = 400f;
            _d.Kamera.KeTitik(Medan.Pusat("banyuwangi"));
            foreach (var r in new List<RekamDaerah>(_penjaga.Daftar)) _penjaga.Redam(r.Kunci);
            yield return PermainanUji.Bingkai(3);
            Assert.AreEqual(0, _penjaga.JumlahAktif);
        }

        private static IEnumerator Tunggu(System.Func<bool> syarat, int maksBingkai, string pesan)
        {
            for (int i = 0; i < maksBingkai; i++)
            {
                if (syarat()) yield break;
                yield return null;
            }
            Assert.Fail("waktu habis menunggu: " + pesan);
        }

        /// <summary>Bangunkan daerah dan tunggu sampai semua penghuninya selesai dibuat.</summary>
        private IEnumerator Bangunkan(string kunci)
        {
            Assert.IsTrue(_penjaga.Aktifkan(kunci), kunci + " bisa dibangunkan");
            yield return Tunggu(() => _penjaga.Rekam(kunci).Status == StatusDaerah.Bangun, 600, kunci + " selesai dibangun");
        }

        private List<Entitas> Penghuni(string daerah)
        {
            var hasil = new List<Entitas>();
            foreach (var e in _d.SemuaEntitas()) if (e.Hidup && e.Daerah == daerah) hasil.Add(e);
            return hasil;
        }

        private static string TeksPesan(IEnumerable<string> p) => string.Join(" | ", p);

        private bool AdaPesan(string potongan) => _pesan.Exists(s => s.Contains(potongan));

        private Text CariTeks(string awalan)
        {
            var layar = Akar().Find("LayarAkhir");
            Assert.IsNotNull(layar, "layar akhir tampil");
            foreach (var t in layar.GetComponentsInChildren<Text>()) if (t.text.StartsWith(awalan)) return t;
            return null;
        }

        private RectTransform Akar() => (_utama != null ? _utama : _p.Utama).UiAkar;

        // ------------------------------------------------------------------ adegan awal

        [UnityTest, Timeout(600000)]
        public IEnumerator AdeganJatimMembentukPetaDanLamonganMilikPemain()
        {
            yield return MuatAdegan();
            Assert.AreEqual(ModeMedan.Jatim, Sesi.Mode);
            Assert.IsTrue(_utama.Peta.Siap, "NavMesh Jatim sudah dipanggang");
            Assert.IsTrue(_d.Medan);
            Assert.IsNull(_d.AmbilModul("lawan"), "AI penghuni hanya bertahan: modul lawan tidak dipasang");

            // Kepemilikan: hanya Lamongan.
            Assert.IsNotNull(_d.Wilayah);
            Assert.AreEqual(1, _d.Wilayah.Jumlah);
            Assert.IsTrue(_d.Wilayah.Milik("lamongan"));
            Assert.IsFalse(_d.Wilayah.Milik("tuban"));
            CollectionAssert.AreEqual(new[] { "lamongan" }, Sesi.Dikuasai);

            // Satu balai kota + lima warga di Lamongan.
            Bangunan balai = null;
            int balaiPemain = 0;
            foreach (var b in _d.DaftarBangunan) if (b.Tim == _d.Pemain) { balaiPemain++; balai = b; }
            Assert.AreEqual(1, balaiPemain, "satu bangunan pemain");
            Assert.AreEqual("balai_kota", balai.Jenis);
            Assert.AreEqual("lamongan", Medan.DaerahDi(balai.Posisi));
            Assert.Less(Vector3.Distance(balai.Posisi, Medan.Pusat("lamongan")), 1f);
            int warga = 0;
            foreach (var u in _d.DaftarUnit)
                if (u.Tim == _d.Pemain)
                {
                    Assert.AreEqual("lamongan", Medan.DaerahDi(u.Posisi));
                    if (u.Jenis == "warga") warga++; else Assert.AreEqual("roziq", u.Jenis, "selain warga hanya pahlawan awal");
                }
            Assert.AreEqual(5, warga);
            Assert.AreEqual(200, _d.Pemain.Stok["pangan"]);
            Assert.AreEqual(200, _d.Pemain.Stok["kayu"]);
            Assert.AreEqual(100, _d.Pemain.Stok["emas"]);

            // 37 rekaman penghuni (Lamongan milik pemain), 38 daerah di selimut, kamera di Lamongan menghadap utara.
            Assert.AreEqual(37, _penjaga.Daftar.Count);
            Assert.IsNull(_penjaga.Rekam("lamongan"));
            var t = (ModulTampilan)_d.AmbilModul("tampilan");
            Assert.IsNotNull(t.Selimut, "selimut wilayah terpasang");
            Assert.AreEqual(38, t.Selimut.Jumlah);
            Assert.IsTrue(t.Selimut.Milik("lamongan"));
            Assert.IsFalse(t.Selimut.Milik("tuban"));
            Assert.Less(Vector3.Distance(Geo.Datar(_d.Kamera.transform.position), Medan.Pusat("lamongan")), 30f, "kamera awal di Lamongan");
            Assert.AreEqual(180f, _d.Kamera.Yaw, 0.01f);
            Assert.IsNotNull(_utama.UiAkar.Find("Minimap") ?? FindAnak(_utama.UiAkar, "Minimap"), "minimap terpasang");
            foreach (var u in _d.DaftarUnit)
                Assert.IsTrue(UnityEngine.AI.NavMesh.SamplePosition(u.transform.position, out _, 1f, UnityEngine.AI.NavMesh.AllAreas), "unit di atas NavMesh");
        }

        private static Transform FindAnak(Transform akar, string nama)
        {
            foreach (var t in akar.GetComponentsInChildren<Transform>(true)) if (t.name.Contains(nama)) return t;
            return null;
        }

        // ------------------------------------------------------------------ penghuni menurut tingkat

        [UnityTest, Timeout(600000)]
        public IEnumerator DaerahLawanTerisiSesuaiTingkatDanBerada_DiDalamDaerahnya()
        {
            yield return MulaiLangsung();
            // Satu daerah per tingkat 1..7: yang paling penuh menurut TataLetak (menghindari kota kecil yang diperkecil).
            var wakil = new Dictionary<int, string>();
            var isi = new Dictionary<int, int>();
            foreach (var r in _penjaga.Daftar)
            {
                int n = TataLetak.Susun(r.Kunci, r.Tingkat).JumlahEntitas;
                if (!isi.TryGetValue(r.Tingkat, out int terbaik) || n > terbaik) { isi[r.Tingkat] = n; wakil[r.Tingkat] = r.Kunci; }
            }
            Assert.AreEqual(7, wakil.Count, "tingkat 1..7 semuanya ada");
            Assert.AreEqual("mojokerto", wakil[7], "tingkat 7 = bos");
            for (int tingkat = 2; tingkat <= 7; tingkat++)
                Assert.GreaterOrEqual(isi[tingkat], isi[tingkat - 1], "isi rencana tidak turun menurut tingkat (wakil terpenuh): " + tingkat);
            Assert.Greater(isi[7], isi[1]);

            var jumlahHidup = new Dictionary<int, int>();
            foreach (var kelompok in new[] { new[] { 1, 2, 3, 4 }, new[] { 5, 6, 7 } })
            {
                yield return Tenangkan();
                foreach (int tingkat in kelompok) yield return Bangunkan(wakil[tingkat]);
                foreach (int tingkat in kelompok)
                {
                    string k = wakil[tingkat];
                    var rek = _penjaga.Rekam(k);
                    var hidup = Penghuni(k);
                    int bangunan = 0, unit = 0, balai = 0;
                    foreach (var e in hidup)
                    {
                        Assert.AreSame(_d.Musuh, e.Tim, k + ": penghuni satu tim bersama");
                        Assert.IsFalse(e.Kebal && e.Daerah != "mojokerto", k + ": hanya balai bos yang kebal");
                        Assert.AreEqual(k, Medan.DaerahDi(e.Posisi), k + ": " + (e is Bangunan ? "bangunan" : "unit") + " di dalam poligon daerahnya");
                        if (e is Bangunan b) { bangunan++; if (b.Jenis == "balai_kota") balai++; } else unit++;
                    }
                    Assert.AreEqual(1, balai, k + ": tepat satu balai kota");
                    Assert.AreEqual(rek.JumlahHidup, hidup.Count, k + ": semua penghuni rencana hidup");
                    Assert.AreEqual(TataLetak.Susun(k, tingkat).Bangunan.Count, bangunan, k + ": bangunan sesuai rencana tingkat " + tingkat);
                    Assert.AreEqual(TataLetak.Susun(k, tingkat).Pasukan.Count, unit, k + ": pasukan sesuai rencana tingkat " + tingkat);
                    jumlahHidup[tingkat] = hidup.Count;
                    UnityEngine.Debug.Log("[uji] tingkat " + tingkat + " " + k + ": " + bangunan + " bangunan + " + unit + " unit");
                }
            }
            Assert.Greater(jumlahHidup[7], jumlahHidup[1], "bos jauh lebih penuh dari tingkat 1");
            Assert.AreEqual(1, Count(Penghuni("mojokerto"), "gajah_mada"), "Gajah Mada garnisun Kab. Mojokerto");
            Assert.IsTrue(_penjaga.Balai("mojokerto").Kebal, "balai bos tersegel");
        }

        private static int Count(List<Entitas> l, string jenis)
        {
            int n = 0;
            foreach (var e in l) if (e is Unit u && u.Jenis == jenis) n++;
            return n;
        }

        // ------------------------------------------------------------------ merebut daerah (adegan, penghuni asli)

        [UnityTest, Timeout(600000)]
        public IEnumerator MerebutDaerahMemindahKepemilikanBangunanPasukanDanSelimut()
        {
            yield return MuatAdegan();
            var t = (ModulTampilan)_d.AmbilModul("tampilan");
            // Tuban berbatasan dengan Lamongan: dipakai tuk uji. Bangunkan lewat API (bisa saja sudah bangun otomatis).
            string daerah = "tuban";
            foreach (var r in new List<RekamDaerah>(_penjaga.Daftar)) _penjaga.Redam(r.Kunci);   // kosongkan slot (tetangga Lamongan bangun otomatis)
            Assert.IsTrue(_penjaga.Aktifkan(daerah));
            yield return Tunggu(() => _penjaga.Rekam(daerah).Status == StatusDaerah.Bangun, 900, "Tuban dibangun");
            var sebelum = Penghuni(daerah);
            var bangunanSebelum = sebelum.FindAll(e => e is Bangunan);
            var unitSebelum = sebelum.FindAll(e => e is Unit);
            Assert.Greater(bangunanSebelum.Count, 1, "Tuban punya beberapa bangunan");
            Assert.Greater(unitSebelum.Count, 0, "dan pasukan");
            var balai = _penjaga.Balai(daerah);
            Assert.IsNotNull(balai);
            Assert.IsFalse(_d.Wilayah.Milik(daerah));
            Assert.IsFalse(t.Selimut.Milik(daerah));
            var direbut = new List<string>();
            _d.Wilayah.DaerahDirebut += direbut.Add;
            int batasPemainSebelum = _d.Pemain.PopBatas;

            balai.Kena(1e7f);   // runtuh
            Assert.IsTrue(_d.Wilayah.Milik(daerah), "direbut seketika");
            CollectionAssert.AreEqual(new[] { daerah }, direbut, "sekali saja");
            Assert.AreEqual(2, _d.Wilayah.Jumlah);
            CollectionAssert.Contains(Sesi.Dikuasai, daerah);
            Assert.IsTrue(AdaPesan("Tuban kini milikmu"), TeksPesan(_pesan));
            Assert.IsTrue(_penjaga.Rekam(daerah).Bubar, "penjaga tak lagi mengelola daerah itu");

            // Bangunan lawan yang berdiri berpindah milik (termasuk menara) dan tetap di tempat.
            yield return PermainanUji.Bingkai(3);
            foreach (var e in bangunanSebelum)
            {
                if (e == balai) continue;
                Assert.IsTrue(e.Hidup, e.name);
                Assert.AreSame(_d.Pemain, e.Tim, "bangunan di daerah direbut berpindah ke pemain");
            }
            Assert.GreaterOrEqual(_d.Pemain.PopBatas, batasPemainSebelum, "batas penduduk pemain tidak turun");

            // Pasukan menyerah sesudah jeda tanpa efek kematian dan tanpa korban.
            int gugurPemain = _d.AmbilModul<TempurModul>().UnitPemainGugur;
            yield return PermainanUji.Bingkai(PemantauJeda() + 60);
            foreach (var u in unitSebelum) Assert.IsTrue(u == null || u.Dilepas || !u.Hidup, "pasukan Tuban menyerah");
            Assert.AreEqual(0, Penghuni(daerah).FindAll(e => e is Unit).Count, "tak ada unit lawan Tuban tersisa");
            Assert.AreEqual(gugurPemain, _d.AmbilModul<TempurModul>().UnitPemainGugur, "yang menyerah bukan korban");
            Assert.AreEqual(unitSebelum.Count, _d.AmbilModul<PemantauBalai>().PasukanMenyerah);

            // Daerah lain tidak tersentuh.
            foreach (var e in _d.SemuaEntitas())
                if (e.Daerah != "" && e.Daerah != daerah && e.Hidup) Assert.AreSame(_d.Musuh, e.Tim, "daerah lain tetap milik penghuni: " + e.Daerah);
            Assert.IsFalse(_d.Berakhir);

            // Selimut: peralihan halus selesai, milik pemain, tak ada kerja tersisa.
            Assert.IsTrue(t.Selimut.Milik(daerah));
            Assert.AreEqual(1f, t.Selimut.Kemajuan(daerah), 1e-3f);
            Assert.AreEqual(0, t.Selimut.SedangBeralih);
            Assert.IsFalse(t.Selimut.Milik("gresik"));
        }

        private int PemantauJeda() => Mathf.CeilToInt(_d.AmbilModul<PemantauBalai>().JedaMenyerah * 60f);

        // ------------------------------------------------------------------ serangan sungguhan

        [UnityTest, Timeout(900000)]
        public IEnumerator PasukanPemainMenyerangBalaiLawanLaluMerebutDaerah()
        {
            yield return MulaiLangsung();
            yield return Tenangkan();
            // Daerah tingkat 1 terkecil jaraknya dari Lamongan tak penting: serang langsung dari dekat balainya.
            string daerah = null;
            foreach (var r in _penjaga.Daftar) if (r.Tingkat == 1 && r.Kunci != "kota_mojokerto") { daerah = r.Kunci; break; }
            Assert.IsNotNull(daerah);
            yield return Bangunkan(daerah);
            var balai = _penjaga.Balai(daerah);
            var tempur = _d.AmbilModul<TempurModul>();
            // Pasukan besar (tak terbatas penduduk karena dibuat langsung): 24 prajurit + 6 tank di 20 m dari balai.
            var pasukan = new List<Unit>();
            for (int i = 0; i < 30; i++)
            {
                var posisi = balai.Posisi + new Vector3(-26f + (i % 10) * 1.6f, 0f, -22f - (i / 10) * 1.6f);
                if (Medan.DaerahDi(posisi) != daerah) posisi = balai.Posisi + new Vector3(0f, 0f, -14f - i * 0.5f);
                pasukan.Add(_d.BuatUnit(i < 24 ? "prajurit" : "tank", _d.Pemain, posisi));
            }
            yield return PermainanUji.Bingkai(10);
            foreach (var u in pasukan) tempur.Serang(u, balai);
            int bingkai = 0;
            while (!_d.Wilayah.Milik(daerah) && bingkai < 9000)
            {
                bingkai++;
                if (bingkai % 120 == 0)
                    foreach (var u in pasukan)
                        if (u != null && u.Hidup && balai != null && balai.Hidup && u.Tugas == null) tempur.Serang(u, balai);   // hidupkan lagi yang menganggur
                yield return null;
            }
            UnityEngine.Debug.Log("[uji] merebut " + daerah + " lewat pertempuran: " + bingkai + " bingkai (" + (bingkai / 60f).ToString("F0") + " dtk permainan)");
            Assert.IsTrue(_d.Wilayah.Milik(daerah), daerah + " direbut lewat pertempuran sungguhan");
            Assert.AreEqual(2, _d.Wilayah.Jumlah);
            Assert.IsTrue(AdaPesan("kini milikmu"));
        }

        // ------------------------------------------------------------------ segel bos

        [UnityTest, Timeout(600000)]
        public IEnumerator SegelBosMembukaSesudahTigaPuluhEnamDaerahLaluBosBisaDirebut()
        {
            yield return MulaiLangsung();
            yield return Tenangkan();
            yield return Bangunkan("mojokerto");
            var bos = _penjaga.Balai("mojokerto");
            Assert.IsNotNull(bos);
            Assert.IsTrue(bos.Kebal, "tersegel");
            float hp = bos.Hp;
            _d.AmbilModul<TempurModul>().BeriLuka(bos, 5000f, null);
            bos.Kena(1e6f);
            Assert.AreEqual(hp, bos.Hp, "kebal: darah tak berkurang");
            Assert.IsTrue(bos.Hidup);

            // Pemain mendekat: pesan segel dengan kemajuan (1/36).
            var prajurit = _d.BuatUnit("prajurit", _d.Pemain, bos.Posisi + new Vector3(15f, 0f, 0f));
            prajurit.Kebal = true;   // penjaga bos boleh menyerang, tetapi pemain tak boleh kalah di tengah uji
            yield return PermainanUji.Bingkai(100);
            Assert.IsTrue(AdaPesan("Kab. Mojokerto terkunci: kuasai 36 daerah (1/36)"), TeksPesan(_pesan));
            if (Entitas.Sah(prajurit)) _d.Lepas(prajurit);

            var syarat = Data.Daerah["mojokerto"].Syarat;
            int n = 1;
            foreach (var s in syarat)
            {
                if (_d.Wilayah.Milik(s)) continue;
                if (n == 35) break;
                _d.Wilayah.Rebut(s);
                n++;
            }
            yield return PermainanUji.Bingkai(3);
            Assert.AreEqual(35, _d.Wilayah.Jumlah);
            Assert.IsTrue(bos.Kebal, "35 daerah belum cukup");
            foreach (var s in syarat) if (!_d.Wilayah.Milik(s)) { _d.Wilayah.Rebut(s); break; }
            yield return PermainanUji.Bingkai(3);
            Assert.AreEqual(36, _d.Wilayah.Jumlah);
            Assert.IsFalse(bos.Kebal, "36 daerah: segel terbuka");
            Assert.IsTrue(AdaPesan("Segel Kab. Mojokerto terbuka"), TeksPesan(_pesan));
            bos.Kena(1e7f);
            Assert.IsTrue(_d.Wilayah.Milik("mojokerto"), "balai bos runtuh: Kab. Mojokerto direbut");
            Assert.AreEqual(37, _d.Wilayah.Jumlah);
            Assert.IsFalse(_d.Berakhir, "Kota Mojokerto (kantong) masih di tangan lawan");
        }

        // ------------------------------------------------------------------ menang dan kalah

        [UnityTest, Timeout(600000)]
        public IEnumerator MenangSesudahSemuaTigaPuluhDelapanDaerahDikuasai()
        {
            yield return MulaiLangsung();
            yield return Tenangkan();
            bool? hasil = null;
            _d.Selesai += m => hasil = m;
            foreach (var k in GeometriPeta.Kunci) if (k != "kota_mojokerto") _d.Wilayah.Rebut(k);
            Assert.AreEqual(37, _d.Wilayah.Jumlah);
            Assert.IsFalse(_d.Berakhir);
            yield return Bangunkan("kota_mojokerto");
            var balai = _penjaga.Balai("kota_mojokerto");
            Assert.IsNotNull(balai);
            balai.Kena(1e7f);
            Assert.AreEqual(38, _d.Wilayah.Jumlah);
            Assert.IsTrue(_d.Wilayah.Lengkap);
            Assert.IsTrue(_d.Berakhir);
            Assert.AreEqual(true, hasil);
            yield return PermainanUji.Bingkai(3);
            Assert.IsNotNull(CariTeks("JAWA TIMUR DIKUASAI"), "judul kemenangan Jatim");
            Assert.IsNotNull(Akar().Find("LayarAkhir/" + LayarAkhir.JalurKotak + "/MainLagi"));
            Assert.IsNotNull(Akar().Find("LayarAkhir/" + LayarAkhir.JalurKotak + "/Kembali"), "tombol Kembali ke peta (pintasan peta kampanye)");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator KalahBilaPemainKehilanganSemuanya()
        {
            yield return MulaiLangsung();
            bool? hasil = null;
            _d.Selesai += m => hasil = m;
            Assert.IsFalse(_d.Berakhir);
            foreach (var e in _d.SemuaEntitas()) if (e.Tim == _d.Pemain) e.Kena(1e7f);
            yield return PermainanUji.Bingkai(3);
            Assert.IsTrue(_d.Berakhir);
            Assert.AreEqual(false, hasil);
            Assert.IsNotNull(CariTeks("KALAH"));
        }

        // ------------------------------------------------------------------ mode Arena tetap jalan

        [UnityTest, Timeout(600000)]
        public IEnumerator ArenaTetapJalanDenganLawanAktifDanTanpaBekasMedan()
        {
            _p = PermainanUji.Mulai(modeUji: false);   // mode bawaan = Arena
            yield return PermainanUji.Bingkai(5);
            Pasang(_p.Utama);
            Assert.AreEqual(ModeMedan.Arena, Sesi.Mode);
            Assert.IsFalse(_d.Medan);
            Assert.IsNull(_d.Wilayah);
            Assert.IsNotNull(_d.AmbilModul("lawan"), "AI lawan terpasang di arena");
            Assert.IsFalse(_d.AmbilModul<PenjagaDaerah>().enabled, "penjaga daerah diam di arena");
            Assert.IsFalse(_d.AmbilModul<PemantauBalai>().enabled);
            Assert.IsNull(((ModulTampilan)_d.AmbilModul("tampilan")).Selimut, "tanpa selimut wilayah di arena");
            int balai = 0;
            foreach (var b in _d.DaftarBangunan) if (b.Jenis == "balai_kota") balai++;
            Assert.AreEqual(2, balai, "dua balai kota (pemain dan lawan)");
            int stokAwal = _d.Musuh.Stok["pangan"] + _d.Musuh.Stok["kayu"];
            int unitAwal = _d.Musuh.Pop;
            var bangunanAwal = _d.DaftarBangunan.Count;
            yield return PermainanUji.Bingkai(60 * 90);   // 90 detik permainan
            Assert.IsFalse(_d.Berakhir);
            Assert.Greater(_d.DaftarBangunan.Count + _d.Musuh.Pop, bangunanAwal + unitAwal, "AI lawan berkembang (membangun/melatih)");
            // Arena berakhir normal: lawan habis = menang, dengan layar akhir.
            bool? hasil = null;
            _d.Selesai += m => hasil = m;
            foreach (var e in _d.SemuaEntitas()) if (e.Tim == _d.Musuh) e.Kena(1e7f);
            yield return PermainanUji.Bingkai(3);
            Assert.IsTrue(_d.Berakhir);
            Assert.AreEqual(true, hasil);
            Assert.IsNotNull(CariTeks("MENANG"));
            Assert.IsNotNull(Akar().Find("LayarAkhir/" + LayarAkhir.JalurKotak + "/MainLagi"));
        }
    }
}

