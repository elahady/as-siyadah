using System.Collections;
using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using AsSiyadah.Kontrak;
using AsSiyadah.Peradaban;
using AsSiyadah.Tempur;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace AsSiyadah.Tests
{
    /// <summary>
    /// Paket D (medan Jatim): balai penghuni runtuh merebut daerah (sekali), bangunan berpindah ke pemain, pasukan menyerah,
    /// segel bos, menang di 38 daerah, kalah, dan pembangunan hanya di daerah milik. Tiap uji membersihkan dunia lewat
    /// <see cref="PermainanUji.Selesai"/> (juga mengembalikan <c>Sesi.Mode</c>/<c>Sesi.Dikuasai</c>).
    /// </summary>
    public sealed class UjiKepemilikanDaerah
    {
        private PermainanUji _p;
        private Dunia _d;
        private PemantauBalai _pemantau;
        private readonly List<string> _pesan = new List<string>();

        [TearDown]
        public void Bersihkan()
        {
            _p?.Selesai();
            _p = null;
            _d = null;
        }

        private IEnumerator Mulai()
        {
            _p = PermainanUji.Mulai(modeUji: false, ModeMedan.Jatim);
            _p.TanpaPenghuni();   // uji ini membuat penghuninya sendiri; penjaga paket C (bangun otomatis dekat Lamongan) dimatikan
            yield return PermainanUji.Bingkai(5);
            _d = _p.Dunia;
            _pesan.Clear();
            _d.Pesan += _pesan.Add;
            _pemantau = _d.AmbilModul<PemantauBalai>();
            Assert.IsNotNull(_pemantau, "modul pemantau terpasang di Jatim");
            Assert.IsTrue(_pemantau.enabled);
            _pemantau.JedaMenyerah = 1f;
        }

        private Bangunan Bangun(string jenis, string daerah, float dx = 0f, float dz = 0f) =>
            _d.BuatBangunan(jenis, _d.Musuh, Medan.Pusat(daerah) + new Vector3(dx, 0f, dz), true, daerah);

        private Unit Prajurit(string daerah, float dx = 0f, float dz = 8f) =>
            _d.BuatUnit("prajurit", _d.Musuh, Medan.Pusat(daerah) + new Vector3(dx, 0f, dz), daerah);

        private bool AdaPesan(string potongan) => _pesan.Exists(s => s.Contains(potongan));

        /// <summary>Penduduk dan batas penduduk kedua tim cocok dengan isi dunia.</summary>
        private void CekPenduduk()
        {
            foreach (var t in _d.DaftarTim)
            {
                int pop = 0, batas = 0;
                foreach (var u in _d.DaftarUnit) if (u.Tim == t) pop += Data.Unit[u.Jenis].Pop;
                foreach (var b in _d.DaftarBangunan) if (b.Tim == t && b.Selesai()) batas += Data.Bangunan[b.Jenis].Pop;
                Assert.AreEqual(pop, t.Pop, "penduduk " + t.Nama);
                Assert.AreEqual(Mathf.Min(Data.PopMaks, batas), t.PopBatas, "batas penduduk " + t.Nama);
            }
        }

        private Text CariTeks(string awalan)
        {
            var layar = _p.Utama.UiAkar.Find("LayarAkhir");
            Assert.IsNotNull(layar, "layar akhir tampil");
            foreach (var t in layar.GetComponentsInChildren<Text>())
                if (t.text.StartsWith(awalan)) return t;
            return null;
        }

        /// <summary>Nilai baris statistik pada tabel DialogHasil di layar akhir (label huruf besar), atau null bila barisnya tak ada.</summary>
        private string NilaiBaris(string label)
        {
            var tabel = _p.Utama.UiAkar.Find("LayarAkhir/" + LayarAkhir.JalurKotak + "/Tabel");
            Assert.IsNotNull(tabel, "tabel statistik di layar akhir");
            for (int i = 0; i < tabel.childCount; i++)
            {
                var baris = tabel.GetChild(i);
                if (baris.Find("Label").GetComponent<Text>().text == label) return baris.Find("Nilai").GetComponent<Text>().text;
            }
            return null;
        }

        // ------------------------------------------------------------------ merebut

        [UnityTest, Timeout(300000)]
        public IEnumerator BalaiRuntuhMerebutDaerahSekaliSaja()
        {
            yield return Mulai();
            var balai = Bangun("balai_kota", "tuban");
            var balaiKedua = Bangun("balai_kota", "tuban", 0f, 20f);
            var direbut = new List<string>();
            _d.Wilayah.DaerahDirebut += direbut.Add;
            Assert.AreEqual(1, _d.Wilayah.Jumlah);

            balai.Kena(1e6f);
            Assert.IsTrue(_d.Wilayah.Milik("tuban"), "direbut seketika saat balai runtuh");
            Assert.AreEqual(2, _d.Wilayah.Jumlah);
            CollectionAssert.Contains(Sesi.Dikuasai, "tuban");
            CollectionAssert.AreEqual(new[] { "tuban" }, direbut);
            Assert.IsTrue(AdaPesan("Tuban kini milikmu"), "pemain diberi tahu");
            Assert.IsTrue(AdaPesan("(2/38)"));

            // Balai kedua di daerah yang sama ikut berpindah (bangunan lawan yang masih berdiri), lalu runtuh: bukan rebut ulang.
            Assert.AreSame(_d.Pemain, balaiKedua.Tim);
            balaiKedua.Kena(1e6f);
            Assert.AreEqual(1, direbut.Count, "tidak ada hitungan ganda");
            Assert.AreEqual(2, _d.Wilayah.Jumlah);
            Assert.AreEqual(1, Sesi.Dikuasai.FindAll(k => k == "tuban").Count);
            Assert.IsFalse(_d.Berakhir);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator BalaiDilepasBukanKeruntuhanDanBalaiPemainBukanRebutan()
        {
            yield return Mulai();
            var balai = Bangun("balai_kota", "tuban");
            _d.Lepas(balai);
            Assert.IsFalse(_d.Wilayah.Milik("tuban"), "balai dilepas (tidur) tidak merebut daerah");
            var balaiLain = Bangun("balai_kota", "gresik");
            var pemain = _d.BuatBangunan("balai_kota", _d.Pemain, Medan.Pusat("lamongan") + new Vector3(30f, 0f, 0f));
            pemain.Kena(1e6f);
            Assert.AreEqual(1, _d.Wilayah.Jumlah, "balai milik pemain yang runtuh tidak merebut apa pun");
            Assert.IsTrue(balaiLain.Hidup);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator BangunanLawanDiDaerahItuBerpindahKePemainDanDaerahLainTetap()
        {
            yield return Mulai();
            _d.Pemain.Pengubah[KunciPengubah.HpBangunan] = 1.5f;
            var balai = Bangun("balai_kota", "tuban");
            var rumah = Bangun("rumah", "tuban", 12f, 0f);
            var barak = Bangun("barak", "tuban", -12f, 0f);
            var menara = Bangun("menara", "tuban", 0f, 14f);
            var luar = Bangun("menara", "gresik");
            menara.Hp = menara.HpMaks * 0.5f;
            yield return null;
            int batasPemain = _d.Pemain.PopBatas, batasMusuh = _d.Musuh.PopBatas;
            Assert.AreEqual(10, batasPemain);
            Assert.AreEqual(20, batasMusuh, "balai + rumah penghuni");

            balai.Kena(1e6f);
            yield return null;
            foreach (var b in new[] { rumah, barak, menara })
            {
                Assert.AreSame(_d.Pemain, b.Tim, b.Jenis + " milik pemain");
                Assert.IsTrue(b.Hidup);
                Assert.IsTrue(_d.DaftarBangunan.Berisi(b));
                Assert.AreEqual("tuban", b.Daerah, "asal daerah tidak berubah");
            }
            Assert.AreSame(_d.Musuh, luar.Tim, "daerah lain tidak tersentuh");
            Assert.AreEqual(batasPemain + 10, _d.Pemain.PopBatas, "rumah menambah batas penduduk pemain");
            Assert.AreEqual(batasMusuh - 20, _d.Musuh.PopBatas, "balai runtuh dan rumah pindah: batas penghuni turun");
            // Darah dihitung ulang dengan pengubah pemain (porsi sama).
            Assert.AreEqual(300f * 1.5f, rumah.HpMaks, 1e-3f);
            Assert.AreEqual(rumah.HpMaks, rumah.Hp, 1e-3f, "darah penuh tetap penuh");
            Assert.AreEqual(700f * 1.5f, menara.HpMaks, 1e-3f);
            Assert.AreEqual(menara.HpMaks * 0.5f, menara.Hp, 1e-2f, "setengah darah tetap setengah");
            Assert.AreEqual(3, _pemantau.BangunanDiambil);
            Assert.IsTrue(AdaPesan("3 bangunan diambil alih"));
            CekPenduduk();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator AntreanLatihPenghuniDibatalkanDanBiayaKembaliKePenghuni()
        {
            yield return Mulai();
            var markas = _d.AmbilModul("markas") as IMarkas;
            var balai = Bangun("balai_kota", "tuban");
            var barak = Bangun("barak", "tuban", -12f, 0f);
            int pangan = _d.Musuh.Stok["pangan"], emas = _d.Musuh.Stok["emas"];
            Assert.IsTrue(markas.Latih(barak, "prajurit"));
            Assert.IsTrue(markas.AdaAntrean(barak));
            Assert.AreEqual(pangan - 60, _d.Musuh.Stok["pangan"]);

            balai.Kena(1e6f);
            yield return PermainanUji.Bingkai(2);
            Assert.AreSame(_d.Pemain, barak.Tim);
            Assert.IsFalse(markas.AdaAntrean(barak), "antrean penghuni dibatalkan");
            Assert.AreEqual(pangan, _d.Musuh.Stok["pangan"], "biaya kembali ke penghuni, bukan unit gratis bagi pemain");
            Assert.AreEqual(emas, _d.Musuh.Stok["emas"]);
            Assert.AreEqual(0, _d.Musuh.Pop);
            CekPenduduk();
            // Pemain bisa melatih dari barak rampasan bila punya bahan dan batas penduduk (balai Lamongan 10; lima warga sudah ada).
            Assert.IsTrue(markas.Latih(barak, "prajurit"), "barak rampasan dapat dipakai pemain");
        }

        // ------------------------------------------------------------------ pasukan menyerah

        [UnityTest, Timeout(300000)]
        public IEnumerator PasukanDiDaerahMenyerahSetelahJedaTanpaEfekKematianDanTanpaKorban()
        {
            yield return Mulai();
            var balai = Bangun("balai_kota", "tuban");
            var tuban = new List<Unit> { Prajurit("tuban", -6f, 10f), Prajurit("tuban", 0f, 10f), Prajurit("tuban", 6f, 10f) };
            var gresik = Prajurit("gresik");
            var pemainUnit = _d.DaftarUnit[0];
            Assert.AreSame(_d.Pemain, pemainUnit.Tim);
            int mati = 0, hilangDilepas = 0, hilangMati = 0;
            foreach (var u in tuban) u.Mati += e => mati++;
            _d.EntitasHilang += e => { if (e.Dilepas) hilangDilepas++; else hilangMati++; };
            var tempur = _d.AmbilModul<AsSiyadah.Tempur.Tempur>();
            Assert.AreEqual(4, _d.Musuh.Pop);

            balai.Kena(1e6f);   // satu gugur (balai: bangunan), tiga prajurit menyerah
            hilangMati = 0;
            yield return PermainanUji.Bingkai(10);
            foreach (var u in tuban) Assert.IsTrue(u.Hidup, "masih ada selama jeda menyerah");
            Assert.AreEqual(0, _pemantau.PasukanMenyerah);
            Assert.IsTrue(AdaPesan("3 prajurit menyerah"));

            yield return PermainanUji.Bingkai(90);
            foreach (var u in tuban) Assert.IsTrue(u == null || u.Dilepas, "dilepas sesudah jeda");
            Assert.AreEqual(3, _pemantau.PasukanMenyerah);
            Assert.AreEqual(3, hilangDilepas, "EntitasHilang dengan Dilepas=true");
            Assert.AreEqual(0, mati, "tanpa Mati");
            Assert.AreEqual(0, hilangMati, "tidak ada yang gugur");
            Assert.IsTrue(gresik.Hidup, "daerah lain tidak ikut menyerah");
            Assert.AreSame(_d.Musuh, gresik.Tim);
            Assert.AreEqual(1, _d.Musuh.Pop);
            Assert.AreEqual(0, tempur.UnitPemainGugur, "yang menyerah bukan korban");
            Assert.IsFalse(_d.Berakhir);
            CekPenduduk();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator UnitPenghuniYangGugurSelamaJedaBukanMenyerah()
        {
            yield return Mulai();
            var balai = Bangun("balai_kota", "tuban");
            var a = Prajurit("tuban", -4f, 10f);
            var b = Prajurit("tuban", 4f, 10f);
            balai.Kena(1e6f);
            yield return PermainanUji.Bingkai(5);
            a.Kena(1e6f);
            yield return PermainanUji.Bingkai(90);
            Assert.AreEqual(1, _pemantau.PasukanMenyerah, "hanya yang masih hidup yang menyerah");
            Assert.IsTrue(b == null || b.Dilepas);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator EntitasPenghuniBaruDiDaerahYangSudahDirebutIkutBerpindah()
        {
            yield return Mulai();
            Assert.IsTrue(_d.Wilayah.Rebut("tuban"));
            var rumah = Bangun("rumah", "tuban", 10f, 0f);
            var prajurit = Prajurit("tuban");
            Assert.AreSame(_d.Musuh, rumah.Tim, "ditangani di langkah berikutnya, bukan di tengah pembuatan");
            yield return PermainanUji.Bingkai(3);
            Assert.AreSame(_d.Pemain, rumah.Tim);
            yield return PermainanUji.Bingkai(90);
            Assert.IsTrue(prajurit == null || prajurit.Dilepas);
            Assert.AreEqual(1, _pemantau.BangunanDiambil);
            Assert.AreEqual(1, _pemantau.PasukanMenyerah);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator PemainYangMenyerangBangunanRampasanBerhenti()
        {
            yield return Mulai();
            var balai = Bangun("balai_kota", "tuban");
            var rumah = Bangun("rumah", "tuban", 12f, 0f);
            var tempur = _d.AmbilModul<AsSiyadah.Tempur.Tempur>();
            var penyerang = _d.BuatUnit("prajurit", _d.Pemain, Medan.Pusat("tuban") + new Vector3(30f, 0f, 0f));
            tempur.Serang(penyerang, rumah);
            Assert.IsNotNull(penyerang.Tugas);
            balai.Kena(1e6f);
            Assert.IsNull(penyerang.Tugas, "tidak menyerang bangunan yang kini miliknya");
        }

        // ------------------------------------------------------------------ segel bos

        [UnityTest, Timeout(300000)]
        public IEnumerator BosKebalSampaiTigaPuluhEnamDaerahTermasukLamongan()
        {
            yield return Mulai();
            var bos = Bangun("balai_kota", "mojokerto");
            Assert.IsTrue(bos.Kebal, "terkunci sejak dibuat");
            bos.Kena(1e6f);
            Assert.IsTrue(bos.Hidup);
            Assert.AreEqual(bos.HpMaks, bos.Hp);
            Assert.IsFalse(_pemantau.SegelTerbuka);

            var syarat = Data.Daerah["mojokerto"].Syarat;
            int dikuasai = 1;
            foreach (var s in syarat)
            {
                if (s == "lamongan") continue;
                if (dikuasai == 35) break;
                _d.Wilayah.Rebut(s);
                dikuasai++;
            }
            Assert.AreEqual(35, _d.Wilayah.Jumlah);
            Assert.IsTrue(bos.Kebal, "35 daerah belum cukup");
            Assert.IsFalse(AdaPesan("Segel Kab. Mojokerto terbuka"));

            string terakhir = null;
            foreach (var s in syarat) if (!_d.Wilayah.Milik(s)) { terakhir = s; break; }
            Assert.IsNotNull(terakhir);
            _d.Wilayah.Rebut(terakhir);
            Assert.AreEqual(36, _d.Wilayah.Jumlah);
            Assert.IsFalse(bos.Kebal, "36 daerah: segel dibuka");
            Assert.IsTrue(_pemantau.SegelTerbuka);
            Assert.AreEqual(1, _pesan.FindAll(s => s.Contains("Segel Kab. Mojokerto terbuka")).Count, "pemain diberi tahu sekali");

            bos.Kena(1e6f);
            Assert.IsTrue(_d.Wilayah.Milik("mojokerto"), "balai bos runtuh: Kab. Mojokerto direbut");
            Assert.AreEqual(37, _d.Wilayah.Jumlah);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator BalaiBosYangMunculSesudahSegelTerbukaTidakKebal()
        {
            yield return Mulai();
            foreach (var s in Data.Daerah["mojokerto"].Syarat) _d.Wilayah.Rebut(s);
            Assert.IsTrue(_pemantau.SegelTerbuka);
            var bos = Bangun("balai_kota", "mojokerto");
            Assert.IsFalse(bos.Kebal, "dibuat/dibangunkan sesudah segel terbuka");
            // Daerah biasa tak pernah kebal.
            Assert.IsFalse(Bangun("balai_kota", "tuban").Kebal);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator PemainDekatBosTerkunciDiberiTahuKemajuanSegel()
        {
            yield return Mulai();
            var bos = Bangun("balai_kota", "mojokerto");
            _d.BuatUnit("prajurit", _d.Pemain, bos.Posisi + new Vector3(15f, 0f, 0f));
            yield return PermainanUji.Bingkai(100);
            Assert.IsTrue(AdaPesan("Kab. Mojokerto terkunci: kuasai 36 daerah (1/36)"), string.Join(" | ", _pesan));
            int n = _pesan.FindAll(s => s.Contains("terkunci")).Count;
            yield return PermainanUji.Bingkai(100);
            Assert.AreEqual(n, _pesan.FindAll(s => s.Contains("terkunci")).Count, "pesan tidak diulang tiap detik");
        }

        // ------------------------------------------------------------------ menang dan kalah

        [UnityTest, Timeout(300000)]
        public IEnumerator MenangBilaSemuaTigaPuluhDelapanDaerahDikuasaiDenganLayarAkhir()
        {
            yield return Mulai();
            bool? hasil = null;
            _d.Selesai += m => hasil = m;
            foreach (var k in GeometriPeta.Kunci) if (k != "kota_mojokerto") _d.Wilayah.Rebut(k);
            Assert.AreEqual(37, _d.Wilayah.Jumlah);
            Assert.IsFalse(_d.Berakhir, "37 belum menang");
            Assert.IsNull(_p.Utama.UiAkar.Find("LayarAkhir"));

            var kantong = Bangun("balai_kota", "kota_mojokerto");
            kantong.Kena(1e6f);
            Assert.AreEqual(38, _d.Wilayah.Jumlah);
            Assert.IsTrue(_d.Wilayah.Lengkap);
            Assert.IsTrue(_d.Berakhir);
            Assert.AreEqual(true, hasil);
            Assert.IsTrue(AdaPesan("Seluruh Jawa Timur kini milikmu"));
            yield return PermainanUji.Bingkai(2);
            Assert.IsNotNull(CariTeks("JAWA TIMUR DIKUASAI"));
            Assert.AreEqual("38/38", NilaiBaris("DAERAH DIKUASAI"));
            Assert.AreEqual("0", NilaiBaris("UNIT HILANG"));
            Assert.IsNotNull(NilaiBaris("WAKTU"), "baris waktu");
            var layar = _p.Utama.UiAkar.Find("LayarAkhir");
            Assert.IsNotNull(layar.Find(LayarAkhir.JalurKotak + "/MainLagi"), "tombol Main lagi");
            Assert.IsNotNull(layar.Find(LayarAkhir.JalurKotak + "/Kembali"), "tombol Kembali ke peta (pintasan peta kampanye)");
            Assert.IsNull(layar.Find("MainLagi"), "tombol lama (tanpa dialog) sudah tak ada");
            Assert.IsNull(_p.Utama.UiAkar.Find("TombolKembaliKePeta"));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TemaTombolHudTidakMerusakTombolLayarAkhirBergayaSendiri()
        {
            // Hud menema semua Button di bawah akar UI; tombol DialogHasil memakai BingkaiSudut (bukan Image) dan harus dibiarkan.
            yield return Mulai();
            _d.Akhiri(true);
            yield return PermainanUji.Bingkai(120);   // beberapa putaran Hud.Tik (galat NRE di sini akan menggagalkan uji)
            var tombol = _p.Utama.UiAkar.Find("LayarAkhir/" + LayarAkhir.JalurKotak + "/MainLagi");
            Assert.IsNotNull(tombol);
            Assert.IsNotNull(tombol.GetComponent<AsSiyadah.Dialog.BingkaiSudut>(), "grafik tombol tetap bingkai bersudut");
            Assert.IsNull(tombol.GetComponent<Image>(), "tombol tidak diberi Image oleh tema HUD");
            Assert.IsTrue(tombol.GetComponent<Button>().interactable);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator KalahBilaPemainKehilanganSemuaBangunanDanUnitTermasukRampasan()
        {
            yield return Mulai();
            bool? hasil = null;
            _d.Selesai += m => hasil = m;
            var balai = Bangun("balai_kota", "tuban");
            var rumah = Bangun("rumah", "tuban", 12f, 0f);
            balai.Kena(1e6f);
            Assert.AreSame(_d.Pemain, rumah.Tim);

            int unitAwal = 0;
            foreach (var u in _d.DaftarUnit) if (u.Tim == _d.Pemain) unitAwal++;   // lima warga + Roziq
            // Semua milik awal pemain habis, tetapi rumah rampasan masih ada: belum kalah.
            foreach (var e in _d.SemuaEntitas()) if (e.Tim == _d.Pemain && e != rumah) e.Kena(1e6f);
            yield return PermainanUji.Bingkai(3);
            Assert.IsFalse(_d.Berakhir, "bangunan rampasan juga dihitung");
            rumah.Kena(1e6f);
            Assert.IsTrue(_d.Berakhir);
            Assert.AreEqual(false, hasil);
            yield return PermainanUji.Bingkai(2);
            Assert.IsNotNull(CariTeks("KALAH"));
            Assert.AreEqual(unitAwal.ToString(), NilaiBaris("UNIT HILANG"), "semua unit awal pemain gugur");
            Assert.AreEqual("2/38", NilaiBaris("DAERAH DIKUASAI"));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator PenghuniHabisTidakMengakhiriDanMenyerahTidakMengurangiKemajuan()
        {
            yield return Mulai();
            var balai = Bangun("balai_kota", "tuban");
            Prajurit("tuban");
            balai.Kena(1e6f);
            yield return PermainanUji.Bingkai(90);
            Assert.AreEqual(0, _d.Musuh.Pop);
            Assert.IsFalse(_d.Berakhir, "tim penghuni kosong bukan kemenangan");
            Assert.AreEqual(2, _d.Wilayah.Jumlah);
        }

        // ------------------------------------------------------------------ membangun

        [UnityTest, Timeout(300000)]
        public IEnumerator PemainHanyaBolehMembangunDiDaerahMilik()
        {
            yield return Mulai();
            var markas = _d.AmbilModul("markas") as IMarkas;
            var peradaban = _d.AmbilModul("peradaban") as ModulPeradaban;
            // Gugus sumber daya Lamongan (paket E) menempati sekitar balai: cari titik bebas di cincin 30-90 m (bukan titik tetap).
            var lam = Medan.Pusat("lamongan");
            bool bebas = false;
            for (float jari = 30f; jari <= 90f && !bebas; jari += 20f)
                for (int sudut = 0; sudut < 360 && !bebas; sudut += 30)
                {
                    var cobaan = Medan.Pusat("lamongan") + new Vector3(Mathf.Cos(sudut * Mathf.Deg2Rad), 0f, Mathf.Sin(sudut * Mathf.Deg2Rad)) * jari;
                    if (!markas.TempatBoleh(_d.Pemain, "rumah", cobaan) || !peradaban.TempatKosong("rumah", cobaan)) continue;
                    lam = cobaan;
                    bebas = true;
                }
            Assert.IsTrue(bebas, "ada titik bebas di Lamongan (milik pemain)");
            var tub = Medan.Pusat("tuban") + new Vector3(8f, 0f, 0f);
            Assert.IsTrue(markas.TempatBoleh(_d.Pemain, "rumah", lam), "Lamongan milik pemain");
            Assert.IsTrue(peradaban.TempatKosong("rumah", lam));
            Assert.IsFalse(markas.TempatBoleh(_d.Pemain, "rumah", tub), "Tuban belum direbut");
            Assert.IsFalse(peradaban.TempatKosong("rumah", tub));
            Assert.IsNull(markas.Dirikan(_d.Pemain, "rumah", tub, new List<Unit>()), "Dirikan menolak di daerah lawan");
            _d.Wilayah.Rebut("tuban");
            Assert.IsTrue(markas.TempatBoleh(_d.Pemain, "rumah", tub), "sesudah direbut");
            Assert.IsTrue(peradaban.TempatKosong("rumah", tub));
        }

        // ------------------------------------------------------------------ arena tidak berubah

        [UnityTest, Timeout(300000)]
        public IEnumerator ArenaTidakMemakaiPemantau()
        {
            _p = PermainanUji.Mulai(modeUji: false);
            yield return PermainanUji.Bingkai(5);
            var m = _p.Dunia.AmbilModul<PemantauBalai>();
            Assert.IsNotNull(m);
            Assert.IsFalse(m.enabled, "tidak aktif di arena");
            Assert.IsNull(_p.Dunia.Wilayah);
            Assert.IsFalse(m.SegelTerbuka);
        }
    }
}
