using System.Collections;
using System.Collections.Generic;
using System.IO;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using AsSiyadah.Kontrak;
using AsSiyadah.Peradaban;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace AsSiyadah.Tests
{
    public partial class UjiPeradaban
    {
        private static List<string> Teks(List<Aksi> aksi) => aksi.ConvertAll(a => a.Teks.Replace("\n", " "));

        private void NaikKeZaman(int tujuan)
        {
            for (int z = _p.Saya.Zaman + 1; z <= tujuan; z++)
            {
                PermainanPeradaban.Isi(_p.Saya);
                Assert.IsTrue(_p.Per.NaikZaman(_p.Saya), "naik ke zaman " + z);
                _p.ProyekBelumJadi(_p.Saya).Bangun(1f);
            }
            Assert.AreEqual(tujuan, _p.Saya.Zaman);
        }

        // ------------------------------------------------------------------ tombol dan penempatan

        [UnityTest]
        public IEnumerator TombolMunculDiBalaiKotaPemainSaja()
        {
            _p = PermainanPeradaban.Mulai(new[] { "lamongan" }, "tuban");
            yield return null;
            var per = _p.Per;
            var saya = _p.Saya;
            var balai = _p.BalaiKota(saya);
            var hasil = new List<Aksi>();
            per.IsiAksi(new List<Entitas> { balai }, hasil);
            var teks = Teks(hasil);
            CollectionAssert.Contains(teks, "Naik zaman: Alun-Alun Kadipaten");
            CollectionAssert.Contains(teks, "Naik zaman: Padepokan Joko Tingkir");
            CollectionAssert.Contains(teks, "Riset: Irigasi Bengawan");
            CollectionAssert.Contains(teks, "Riset: Latihan Laskar");
            CollectionAssert.DoesNotContain(teks, "Riset: Senjata Baja", "riset zaman 2 belum muncul di zaman 1");
            Assert.IsFalse(teks.Exists(t => t.StartsWith("Rudal Nuklir") || t.StartsWith("Nuklir")), "belum ada tombol nuklir");

            var alun = hasil.Find(a => a.Teks == "Naik zaman:\nAlun-Alun Kadipaten");
            Assert.AreEqual("Alun-Alun Kadipaten\nMenuju Zaman Kadipaten. Manfaat: laju kumpul +15%.\nBiaya: 400 pangan, 200 emas", alun.Info);
            var irigasi = hasil.Find(a => a.Teks == "Riset:\nIrigasi Bengawan");
            Assert.AreEqual("Irigasi Bengawan\nManfaat: laju kumpul +15%.\nBiaya: 100 pangan, 100 kayu, 30 detik", irigasi.Info);

            // Aktif hanya bila mampu.
            PermainanPeradaban.Isi(saya);
            hasil.Clear();
            per.IsiAksi(new List<Entitas> { balai }, hasil);
            Assert.IsTrue(hasil.TrueForAll(a => a.Aktif), "semua tombol aktif bila bahan cukup");
            PermainanPeradaban.Kosongkan(saya);
            hasil.Clear();
            per.IsiAksi(new List<Entitas> { balai }, hasil);
            Assert.IsTrue(hasil.TrueForAll(a => !a.Aktif), "semua tombol mati tanpa bahan");

            // Bukan miliknya: bangunan lawan, unit, dua pilihan, bangunan belum jadi, permainan berakhir.
            foreach (var bukan in new Entitas[][]
            {
                new Entitas[] { _p.BalaiKota(_p.Lawan) },
                new Entitas[] { CariUnit(saya, "warga") },
                new Entitas[] { balai, balai },
                new Entitas[0],
            })
            {
                hasil.Clear();
                per.IsiAksi(bukan, hasil);
                Assert.AreEqual(0, hasil.Count);
            }
            var rumah = _p.Dunia.BuatBangunan("rumah", saya, new Vector3(-20, 0, 20), true);
            hasil.Clear();
            per.IsiAksi(new List<Entitas> { rumah }, hasil);
            Assert.AreEqual(0, hasil.Count, "rumah bukan tempat riset");
            var belum = _p.Dunia.BuatBangunan("balai_kota", saya, new Vector3(30, 0, 30), false);
            per.IsiAksi(new List<Entitas> { belum }, hasil);
            Assert.AreEqual(0, hasil.Count, "balai kota yang belum jadi tidak punya tombol");
            _p.Dunia.Berakhir = true;
            per.IsiAksi(new List<Entitas> { balai }, hasil);
            Assert.AreEqual(0, hasil.Count, "permainan berakhir");
        }

        [UnityTest]
        public IEnumerator TombolRisetMenjalankanRisetDanSembunyiBilaSudahDimiliki()
        {
            _p = PermainanPeradaban.Mulai(new[] { "lamongan" }, "tuban");
            yield return null;
            var per = _p.Per;
            var saya = _p.Saya;
            PermainanPeradaban.Isi(saya);
            var balai = _p.BalaiKota(saya);
            var hasil = new List<Aksi>();
            per.IsiAksi(new List<Entitas> { balai }, hasil);
            hasil.Find(a => a.Teks == "Riset:\nIrigasi Bengawan").Panggil();
            Assert.AreEqual("irigasi", per.SedangMeriset(saya));
            hasil.Clear();
            per.IsiAksi(new List<Entitas> { balai }, hasil);
            var sisa = hasil.Find(a => a.Teks == "Riset:\nLatihan Laskar");
            Assert.IsNotNull(sisa);
            Assert.IsFalse(sisa.Aktif, "riset lain mati selama ada yang berjalan");
            Assert.IsNull(hasil.Find(a => a.Teks == "Riset:\nIrigasi Bengawan"), "riset yang sedang berjalan disembunyikan");
            Maju(per, 31f);
            hasil.Clear();
            per.IsiAksi(new List<Entitas> { balai }, hasil);
            Assert.IsNull(hasil.Find(a => a.Teks == "Riset:\nIrigasi Bengawan"), "riset yang sudah dimiliki disembunyikan");
        }

        [UnityTest]
        public IEnumerator ModePenempatanLandmarkTerhalangBatalDanBerhasil()
        {
            _p = PermainanPeradaban.Mulai(new[] { "lamongan" }, "tuban");
            yield return null;
            var per = _p.Per;
            var saya = _p.Saya;
            PermainanPeradaban.Isi(saya);
            var pesan = new List<string>();
            _p.Dunia.Pesan += pesan.Add;
            var hasil = new List<Aksi>();
            per.IsiAksi(new List<Entitas> { _p.BalaiKota(saya) }, hasil);
            var penangkap = _p.Utama.UiAkar.Find("PenangkapTempat");
            Assert.IsNotNull(penangkap);
            Assert.IsFalse(penangkap.gameObject.activeSelf, "penangkap klik mati saat tidak menempatkan");

            hasil.Find(a => a.Teks == "Naik zaman:\nAlun-Alun Kadipaten").Panggil();
            Assert.AreEqual("alun_alun", per.ModeTempat);
            Assert.IsTrue(penangkap.gameObject.activeSelf, "penangkap klik aktif selama mode penempatan");
            Assert.AreEqual(0, penangkap.GetSiblingIndex(), "di belakang HUD lain");
            per.SegarkanHud();
            StringAssert.EndsWith("[Klik kiri: tentukan tempat, klik kanan atau Esc: batal]", per.BarisZaman.text);

            // Di atas batu: terhalang, mode tetap.
            per.Tempatkan(new Vector3(-13f, 0f, -2.5f));
            CollectionAssert.Contains(pesan, "Tempat itu terhalang.");
            Assert.AreEqual("alun_alun", per.ModeTempat);
            Assert.IsNull(_p.ProyekBelumJadi(saya));
            // Di luar peta: terhalang.
            Assert.IsFalse(per.TempatKosong("alun_alun", new Vector3(48f, 0f, 0f)));
            Assert.IsFalse(per.TempatKosong("alun_alun", new Vector3(0f, 0f, -48f)));
            Assert.IsTrue(per.TempatKosong("alun_alun", new Vector3(-20f, 0f, 20f)));

            // Batal.
            per.BatalkanTempat();
            Assert.AreEqual("", per.ModeTempat);
            Assert.IsFalse(penangkap.gameObject.activeSelf);
            per.Tempatkan(new Vector3(-20f, 0f, 20f));
            Assert.IsNull(_p.ProyekBelumJadi(saya), "tanpa mode, klik tidak mendirikan apa-apa");

            // Berhasil.
            int pangan = saya.Stok["pangan"];
            hasil.Clear();
            per.IsiAksi(new List<Entitas> { _p.BalaiKota(saya) }, hasil);
            hasil.Find(a => a.Teks == "Naik zaman:\nPadepokan Joko Tingkir").Panggil();
            per.Tempatkan(new Vector3(-20f, 0f, 20f));
            var proyek = _p.ProyekBelumJadi(saya);
            Assert.IsNotNull(proyek);
            Assert.AreEqual("padepokan", proyek.Jenis);
            Assert.AreEqual(new Vector3(-20f, 0f, 20f), proyek.transform.position);
            Assert.AreEqual(pangan - 400, saya.Stok["pangan"]);
            Assert.AreEqual("", per.ModeTempat);
            Assert.IsFalse(penangkap.gameObject.activeSelf);

            // Tidak mampu: pesan gagal dan mode berakhir.
            proyek.Bangun(1f);
            // Mode diatur lewat tombol (butuh bahan cukup); bahan baru dikosongkan sesudah mode aktif.
            PermainanPeradaban.Isi(saya);
            hasil.Clear();
            per.IsiAksi(new List<Entitas> { _p.BalaiKota(saya) }, hasil);
            hasil.Find(a => a.Teks.StartsWith("Naik zaman")).Panggil();
            PermainanPeradaban.Kosongkan(saya);
            pesan.Clear();
            per.Tempatkan(new Vector3(-20f, 0f, 30f));
            CollectionAssert.Contains(pesan, "Landmark belum bisa didirikan.");
            Assert.AreEqual("", per.ModeTempat);
        }

        // ------------------------------------------------------------------ nuklir

        [UnityTest, Timeout(1800000)]
        public IEnumerator NuklirDariRisetSampaiLedakanMelukaKawanDanLawan()
        {
            _p = PermainanPeradaban.Mulai(LamonganGresik, "jombang");
            yield return null;
            var per = _p.Per;
            IPeradaban ip = per;
            var saya = _p.Saya;
            var lawan = _p.Lawan;
            NaikKeZaman(4);
            PermainanPeradaban.Isi(saya);
            Assert.IsFalse(per.LuncurkanNuklir(saya, Vector3.zero), "nuklir ditolak sebelum diriset");
            Assert.IsFalse(per.BisaNuklir(saya));
            Assert.IsTrue(per.Riset(saya, "nuklir"), "riset nuklir dimulai");
            yield return _p.Tunggu(91f);   // 90 detik
            Assert.IsTrue(saya.Teknologi.Contains("nuklir"), "program nuklir selesai");
            saya.Stok["uranium"] = 0;
            yield return _p.Tunggu(5f);
            Assert.GreaterOrEqual(saya.Stok["uranium"], 1, "uranium diperkaya sendiri (" + saya.Stok["uranium"] + ")");

            PermainanPeradaban.Isi(saya);
            var balaiLawan = _p.BalaiKota(lawan);
            var sasaran = balaiLawan.transform.position;
            float hpAwal = balaiLawan.Hp;
            var wargaLawan = CariUnit(lawan, "warga");
            float hpWarga = wargaLawan.Hp;
            int uranium = saya.Stok["uranium"], emas = saya.Stok["emas"];
            var luncur = new List<(Vector3, float)>();
            var jatuh = new List<Vector3>();
            ip.NuklirLuncur += (t, d) => luncur.Add((t, d));
            ip.NuklirJatuh += t => jatuh.Add(t);
            var pesan = new List<string>();
            _p.Dunia.Pesan += pesan.Add;

            Assert.IsTrue(ip.BisaNuklir(saya));
            Assert.IsTrue(ip.LuncurkanNuklir(saya, sasaran), "rudal diluncurkan");
            Assert.AreEqual(uranium - Data.Nuklir.Biaya["uranium"], saya.Stok["uranium"], "uranium terpakai");
            Assert.AreEqual(emas - Data.Nuklir.Biaya["emas"], saya.Stok["emas"], "emas terpakai");
            Assert.IsFalse(per.LuncurkanNuklir(saya, sasaran), "ada jeda antar peluncuran");
            Assert.AreEqual(Data.Nuklir.Jeda, per.JedaNuklir(saya), 0.01f);
            Assert.AreEqual(1, luncur.Count);
            Assert.AreEqual(sasaran, luncur[0].Item1);
            Assert.AreEqual(Data.Nuklir.Jatuh, luncur[0].Item2);
            CollectionAssert.Contains(pesan, "PERINGATAN! " + saya.Nama + " meluncurkan rudal nuklir!");
            Assert.IsNotNull(_p.Dunia.transform.Find("TandaNuklir"), "cincin peringatan di tanah");
            per.SegarkanHud();
            Assert.AreEqual("RUDAL NUKLIR JATUH DALAM 10 DETIK", per.PeringatanNuklir.text);
            StringAssert.Contains("Nuklir: 240 detik", per.BarisZaman.text);

            yield return _p.Tunggu(5f);
            Assert.AreEqual(hpAwal, balaiLawan.Hp, "belum meledak selama peringatan");
            Assert.AreEqual(0, jatuh.Count);
            per.SegarkanHud();
            StringAssert.StartsWith("RUDAL NUKLIR JATUH DALAM", per.PeringatanNuklir.text);
            yield return _p.Tunggu(6f);
            Assert.AreEqual(1, jatuh.Count, "sinyal jatuh sekali");
            Assert.AreEqual(sasaran, jatuh[0]);
            Assert.IsTrue(balaiLawan == null || balaiLawan.Hp < hpAwal - 500, "ledakan melukai balai kota lawan");
            Assert.AreEqual(hpAwal - Data.Nuklir.Luka, balaiLawan.Hp, 1f, "luka penuh di pusat ledakan");
            Assert.IsTrue(wargaLawan == null || wargaLawan.Hp < hpWarga, "unit lawan di radius ikut terluka");
            per.SegarkanHud();
            Assert.AreEqual("", per.PeringatanNuklir.text);
            Assert.IsNull(_p.Dunia.transform.Find("TandaNuklir"), "cincin peringatan hilang");
            Assert.Greater(per.JedaNuklir(saya), 200f);
            Assert.IsFalse(per.BisaNuklir(saya), "masih jeda");
        }

        [UnityTest]
        public IEnumerator NuklirMelukaKawanDenganRumusJarakDanPemakaiTempurTiruan()
        {
            _p = PermainanPeradaban.Mulai(LamonganGresik, "jombang");
            yield return null;
            var per = _p.Per;
            var saya = _p.Saya;
            var lawan = _p.Lawan;
            var tempur = (TempurTiruan)PenemuModul.PasangSemua(_p.Dunia, _p.Utama.UiAkar, _p.Utama.transform,
                t => t.Tipe == typeof(TempurTiruan), termasukEksplisit: true)[0];
            saya.Zaman = 4;
            per.BeriTeknologi(saya, "nuklir");
            PermainanPeradaban.Isi(saya);
            // Sasaran di dekat markas sendiri: kawan ikut kena; jarak menentukan luka.
            var pusat = new Vector3(20f, 0f, 20f);
            var dekat = _p.Dunia.BuatUnit("warga", saya, pusat + new Vector3(2f, 0f, 0f));
            var jauh = _p.Dunia.BuatUnit("warga", saya, pusat + new Vector3(10f, 0f, 0f));
            var luar = _p.Dunia.BuatUnit("warga", saya, pusat + new Vector3(25f, 0f, 0f));
            Assert.IsTrue(per.LuncurkanNuklir(saya, pusat));
            Maju(per, 9.9f);
            Assert.AreEqual(0, tempur.Luka.Count, "belum meledak");
            Maju(per, 0.2f);
            Assert.IsNotNull(_p.Dunia.transform.Find("ApiNuklir"), "bola api muncul");
            float Luka(Entitas e) => tempur.Luka.Find(x => x.target == e).luka;
            float radius = Data.Nuklir.Radius;
            Assert.AreEqual(Data.Nuklir.Luka * (1f - 0.6f * dekat.JarakDari(pusat) / radius), Luka(dekat), 0.5f, "luka menurun menurut jarak");
            Assert.Greater(Luka(dekat), Luka(jauh));
            Assert.IsFalse(tempur.Luka.Exists(x => x.target == luar), "di luar radius tidak kena");
            Assert.IsFalse(tempur.Luka.Exists(x => x.target == _p.BalaiKota(lawan)), "balai lawan jauh dari ledakan");
            Assert.AreEqual(40f, dekat.Hp, "luka dilewatkan ke modul tempur, bukan diterapkan sendiri");
        }

        [UnityTest]
        public IEnumerator TombolNuklirMenyalaDanMeluncurkanLewatPenempatan()
        {
            _p = PermainanPeradaban.Mulai(LamonganGresik, "jombang");
            yield return null;
            var per = _p.Per;
            var saya = _p.Saya;
            saya.Zaman = 4;
            per.BeriTeknologi(saya, "nuklir");
            PermainanPeradaban.Isi(saya);
            var hasil = new List<Aksi>();
            per.IsiAksi(new List<Entitas> { _p.BalaiKota(saya) }, hasil);
            var tombol = hasil.Find(a => a.Teks == "Rudal Nuklir");
            Assert.IsNotNull(tombol);
            Assert.IsTrue(tombol.Aktif);
            Assert.AreEqual("Biaya: 100 uranium, 200 emas. Melukai kawan dan lawan di daerah ledakan.", tombol.Info);
            tombol.Panggil();
            Assert.AreEqual("nuklir", per.ModeTempat);
            per.Tempatkan(_p.BalaiKota(_p.Lawan).transform.position);
            Assert.AreEqual("", per.ModeTempat);
            Assert.AreEqual(Data.Nuklir.Jeda, per.JedaNuklir(saya), 0.01f);
            hasil.Clear();
            per.IsiAksi(new List<Entitas> { _p.BalaiKota(saya) }, hasil);
            var jeda = hasil.Find(a => a.Teks.StartsWith("Nuklir "));
            Assert.IsNotNull(jeda);
            Assert.AreEqual("Nuklir 240 dtk", jeda.Teks);
            Assert.IsFalse(jeda.Aktif);
            Maju(per, 100f);
            Assert.AreEqual(140f, per.JedaNuklir(saya), 0.1f, "jeda berkurang tiap detik");
        }

        [UnityTest]
        public IEnumerator AkhirPertempuranMembatalkanRudalDiUdara()
        {
            _p = PermainanPeradaban.Mulai(LamonganGresik, "jombang");
            yield return null;
            var per = _p.Per;
            var saya = _p.Saya;
            saya.Zaman = 4;
            per.BeriTeknologi(saya, "nuklir");
            PermainanPeradaban.Isi(saya);
            var jatuh = new List<Vector3>();
            ((IPeradaban)per).NuklirJatuh += jatuh.Add;
            Assert.IsTrue(per.LuncurkanNuklir(saya, new Vector3(0, 0, 0)));
            Maju(per, 3f);
            _p.Dunia.Akhiri(false);
            yield return null;
            per.SegarkanHud();
            Assert.AreEqual("", per.PeringatanNuklir.text, "tidak ada peringatan setelah berakhir");
            Assert.IsNull(_p.Dunia.transform.Find("TandaNuklir"), "tanda rudal dihapus");
            Maju(per, 20f);
            Assert.AreEqual(0, jatuh.Count, "rudal yang masih di udara tidak jatuh");
        }

        // ------------------------------------------------------------------ markas tiruan (kontrak IMarkas)

        [UnityTest]
        public IEnumerator LandmarkDiserahkanKeModulMarkasBilaAda()
        {
            _p = PermainanPeradaban.Mulai(LamonganGresik, "jombang");
            yield return null;
            var per = _p.Per;
            var saya = _p.Saya;
            var markas = (MarkasTiruan)PenemuModul.PasangSemua(_p.Dunia, _p.Utama.UiAkar, _p.Utama.transform,
                t => t.Tipe == typeof(MarkasTiruan), termasukEksplisit: true)[0];
            Assert.AreSame(markas, _p.Dunia.AmbilModul("markas"));
            PermainanPeradaban.Isi(saya);
            int pangan = saya.Stok["pangan"];
            Assert.IsTrue(per.NaikZaman(saya));
            Assert.AreEqual(1, markas.JumlahDirikan, "pembangunan diserahkan ke markas");
            Assert.IsTrue(Data.Bangunan[markas.JenisTerakhir].Landmark);
            Assert.AreEqual(4, markas.JumlahPekerja, "empat warga terdekat");
            Assert.AreEqual(pangan, saya.Stok["pangan"], "biaya dibayar markas (tiruan tidak membayar), bukan peradaban");
            var proyek = _p.ProyekBelumJadi(saya);
            Assert.IsNotNull(proyek);
            Maju(per, 120f);
            Assert.IsFalse(proyek.Selesai(), "peradaban tidak membangun sendiri bila markas yang mengurus");
            Assert.IsTrue(per.LandmarkDibangun(saya));
            proyek.Bangun(1f);
            Assert.AreEqual(2, saya.Zaman);
        }

        // ------------------------------------------------------------------ pahlawan

        [UnityTest]
        public IEnumerator RoziqKembaliSetelahGugurDanMemulihkanPasukanDiSekitarnya()
        {
            _p = PermainanPeradaban.Mulai(new[] { "lamongan" }, "tuban");
            yield return null;
            var per = _p.Per;
            var pesan = new List<string>();
            _p.Dunia.Pesan += pesan.Add;
            // Aura: unit dekat Roziq pulih 2 per detik, yang jauh tidak.
            var dekat = CariUnit(_p.Saya, "warga");
            var jauh = _p.Dunia.BuatUnit("warga", _p.Saya, new Vector3(-40f, 0f, -10f));
            dekat.Hp = 10f;
            jauh.Hp = 10f;
            Maju(per, 1f);
            Assert.AreEqual(12f, dekat.Hp, 0.2f, "aura Roziq 2 darah per detik");
            Assert.AreEqual(10f, jauh.Hp, 1e-4f, "di luar jarak aura tidak pulih");

            var lama = per.Pahlawan;
            var papanLama = per.PapanNamaPahlawan;
            Assert.IsNotNull(papanLama);
            lama.Kena(99999f);
            yield return null;   // objek dihancurkan di akhir bingkai
            yield return null;   // papan nama menyusul lenyap di LateUpdate berikutnya
            Assert.IsTrue(papanLama == null, "papan nama ikut lenyap bersama Roziq");
            Assert.IsFalse(Entitas.Sah(per.Pahlawan));
            CollectionAssert.Contains(pesan, "Roziq terluka parah. Ia kembali dalam 60 detik.");
            Maju(per, 58f);
            Assert.IsFalse(Entitas.Sah(per.Pahlawan), "belum kembali sebelum 60 detik");
            Maju(per, 3f);
            Assert.IsTrue(Entitas.Sah(per.Pahlawan), "Roziq kembali setelah gugur");
            Assert.AreNotSame(lama, per.Pahlawan);
            Assert.AreEqual("roziq", per.Pahlawan.Jenis);
            Assert.IsNotNull(per.PapanNamaPahlawan, "Roziq yang kembali punya papan nama baru");
        }

        // ------------------------------------------------------------------ ciri khas dan hasil daerah

        [UnityTest]
        public IEnumerator AmukRanggaloweSekaliBilaBangunanRusakParah()
        {
            _p = PermainanPeradaban.Mulai(new[] { "lamongan" }, "tuban");
            yield return null;
            var per = _p.Per;
            var lawan = _p.Lawan;
            var pesan = new List<string>();
            _p.Dunia.Pesan += pesan.Add;
            Assert.IsTrue(lawan.Teknologi.Contains("khas_tuban"));
            Assert.AreEqual(2f, lawan.Kali("pulih"), 1e-5f, "komoditas Tuban");
            per.Langkah(1f / 60f);
            Assert.AreEqual(1f, lawan.Kali("serang"), 1e-5f, "utuh: belum menguat");
            var balai = _p.BalaiKota(lawan);
            balai.Hp = balai.HpMaks * 0.49f;
            per.Langkah(1f / 60f);
            Assert.AreEqual(1.3f, lawan.Kali("serang"), 1e-5f, "Amuk Ranggalawe");
            CollectionAssert.Contains(pesan, "Amuk Ranggalawe! Serangan Tuban menguat.");
            per.Langkah(1f / 60f);
            Assert.AreEqual(1.3f, lawan.Kali("serang"), 1e-5f, "hanya sekali");
        }

        [UnityTest]
        public IEnumerator BojonegoroMemulihkanPasukanPerlahan()
        {
            _p = PermainanPeradaban.Mulai(new[] { "lamongan", "bojonegoro" }, "tuban");
            yield return null;
            var per = _p.Per;
            Assert.AreEqual(0.8f, _p.Saya.Kali("biaya_bangunan"), 1e-5f, "komoditas Bojonegoro");
            var u = _p.Dunia.BuatUnit("warga", _p.Saya, new Vector3(-40f, 0f, -10f));   // jauh dari Roziq
            u.Hp = 20f;
            Maju(per, 10f);
            Assert.AreEqual(35f, u.Hp, 0.3f, "1,5 darah per detik");
            Maju(per, 100f);
            Assert.AreEqual(u.HpMaks, u.Hp, 1e-4f, "tidak melebihi darah maksimum");
            Assert.AreEqual(350, _p.Saya.Stok["kayu"], "bekal Bojonegoro 150 kayu di atas 200 awal");
        }

        [UnityTest]
        public IEnumerator SumpahPalapaMojokertoMenghadirkanBhayangkaraBerkala()
        {
            _p = PermainanPeradaban.Mulai(new[] { "lamongan" }, "mojokerto");
            yield return null;
            var per = _p.Per;
            var lawan = _p.Lawan;
            Assert.IsNotNull(CariUnit(lawan, "gajah_mada"), "Gajah Mada hadir di pihak Mojokerto");
            Assert.IsNull(CariUnit(_p.Saya, "gajah_mada"));
            Assert.AreEqual(1.2f, lawan.Kali("serang"), 1e-5f);
            Maju(per, 89f);
            Assert.IsNull(CariUnit(lawan, "prajurit"), "belum 90 detik");
            Maju(per, 2f);
            int n = 0;
            foreach (var u in _p.Dunia.DaftarUnit)
            {
                if (u.Tim != lawan || u.Jenis != "prajurit") continue;
                n++;
                Assert.AreEqual(Data.Unit["prajurit"].Hp * 1.4f, u.HpMaks, 0.01f);
                Assert.AreEqual(u.HpMaks, u.Hp, 0.01f);
            }
            Assert.AreEqual(2, n, "dua prajurit Bhayangkara");
            Maju(per, 90f);
            n = 0;
            foreach (var u in _p.Dunia.DaftarUnit) if (u.Tim == lawan && u.Jenis == "prajurit") n++;
            Assert.AreEqual(4, n, "datang lagi tiap 90 detik");
        }

        [UnityTest]
        public IEnumerator SumpahPalapaBerhentiBilaPendudukPenuh()
        {
            _p = PermainanPeradaban.Mulai(new[] { "lamongan" }, "mojokerto");
            yield return null;
            var lawan = _p.Lawan;
            lawan.Pop = lawan.PopBatas;
            Maju(_p.Per, 91f);
            Assert.IsNull(CariUnit(lawan, "prajurit"), "tidak melewati batas penduduk");
        }

        [UnityTest]
        public IEnumerator HasilTerusMenerusDariTambakDanBandarDagang()
        {
            _p = PermainanPeradaban.Mulai(LamonganGresik, "tuban");
            yield return null;
            var per = _p.Per;
            var saya = _p.Saya;
            int pangan = saya.Stok["pangan"], emas = saya.Stok["emas"], uranium = saya.Stok["uranium"];
            Maju(per, 10f);
            Assert.AreEqual(pangan + 5, saya.Stok["pangan"], 1, "Tambak Lele 0,5 pangan per detik");
            Assert.AreEqual(emas + 10, saya.Stok["emas"], 1, "Bandar Dagang 1 emas per detik");
            Assert.AreEqual(uranium, saya.Stok["uranium"]);
            // Reaktor menghasilkan uranium 0,5 per detik begitu jadi; belum jadi = belum menghasilkan.
            saya.Zaman = 3;
            var reaktor = _p.Dunia.BuatBangunan("reaktor", saya, new Vector3(-20, 0, 20), false);
            Maju(per, 10f);
            Assert.AreEqual(uranium, saya.Stok["uranium"], "kerangka belum menghasilkan");
            reaktor.Bangun(1f);
            Assert.AreEqual(4, saya.Zaman);
            Maju(per, 20f);
            Assert.AreEqual(uranium + 10, saya.Stok["uranium"], 1, "reaktor 0,5 uranium per detik");
        }

        // ------------------------------------------------------------------ akhir pertempuran

        [UnityTest]
        public IEnumerator MenangMerebutDaerahMenyimpanProgresDanMenampilkanTombolKembali()
        {
            _p = PermainanPeradaban.Mulai(LamonganGresik, "jombang");
            yield return null;
            var pesan = new List<string>();
            _p.Dunia.Pesan += pesan.Add;
            Assert.IsNull(_p.Utama.UiAkar.Find("TombolKembaliKePeta"));
            _p.Dunia.Akhiri(true);
            Assert.Contains("jombang", Sesi.Dikuasai, "Jombang direbut setelah menang");
            CollectionAssert.Contains(pesan, "Jombang kini milikmu!");
            Assert.IsTrue(File.Exists(_berkas), "progres disimpan");
            var tombol = _p.Utama.UiAkar.Find("TombolKembaliKePeta");
            Assert.IsNotNull(tombol, "tombol Kembali ke peta");
            Assert.AreEqual("Kembali ke peta", tombol.GetComponentInChildren<Text>().text);
            Assert.IsNotNull(tombol.GetComponent<Button>());
            Sesi.Dikuasai = new List<string> { "lamongan" };
            ProgresKampanye.Muat();
            CollectionAssert.IsSubsetOf(new[] { "lamongan", "gresik", "jombang" }, Sesi.Dikuasai);
            Assert.AreEqual(3, Sesi.Dikuasai.Count, "progres tersimpan dan terbaca");
            // Berakhir menghentikan waktu modul.
            var per = _p.Per;
            Assert.IsTrue(per.Riset(_p.Saya, "irigasi"));
            Maju(per, 40f);
            Assert.IsFalse(_p.Saya.Teknologi.Contains("irigasi"), "setelah berakhir modul tidak berjalan");
        }

        [UnityTest]
        public IEnumerator KalahTidakMerebutDanTetapBisaKembaliKePeta()
        {
            _p = PermainanPeradaban.Mulai(LamonganGresik, "jombang");
            yield return null;
            _p.Dunia.Akhiri(false);
            CollectionAssert.DoesNotContain(Sesi.Dikuasai, "jombang");
            Assert.IsFalse(File.Exists(_berkas), "kalah tidak menyimpan apa-apa");
            Assert.IsNotNull(_p.Utama.UiAkar.Find("TombolKembaliKePeta"));
            _p.Dunia.Akhiri(true);   // sudah berakhir: tidak berlaku dua kali
            CollectionAssert.DoesNotContain(Sesi.Dikuasai, "jombang");
        }
    }
}
