using System.Collections;
using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kontrak;
using AsSiyadah.Tampilan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace AsSiyadah.Tests
{
    /// <summary>
    /// Kontrak medan Jatim (P0) yang berlaku juga di arena: <c>Kebal</c>, <c>Terluka</c>, <c>Dunia.Lepas</c>, <c>Dunia.AlihkanKepemilikan</c>,
    /// parameter baru <c>BuatUnit/BuatBangunan</c>, dan kerangka Jatim (mode, peta datar, modul tanpa lawan). Tiap uji membersihkan dunia
    /// lewat <see cref="PermainanUji.Selesai"/> (juga mengembalikan <c>Sesi.Mode</c> ke Arena).
    /// </summary>
    public sealed class UjiKontrakMedan
    {
        private PermainanUji _p;

        [TearDown]
        public void Bersihkan()
        {
            _p?.Selesai();
            _p = null;
        }

        private static int Hitung(IReadOnlyList<Rect> daftar, Rect r)
        {
            int n = 0;
            for (int i = 0; i < daftar.Count; i++) if (daftar[i] == r) n++;
            return n;
        }

        // ------------------------------------------------------------------ Kebal dan Terluka

        [UnityTest]
        public IEnumerator KebalMenolakLukaTanpaEfek()
        {
            _p = PermainanUji.Mulai(modeUji: true);
            yield return null;
            var d = _p.Dunia;
            var u = d.DaftarUnit[0];
            int terluka = 0;
            u.Terluka += (e, l) => terluka++;
            u.Kebal = true;
            u.Kena(30f);
            u.Kena(100000f);
            Assert.AreEqual(90f, u.Hp, "kebal: darah tak berubah");
            Assert.IsTrue(u.Hidup);
            Assert.AreEqual(0, terluka, "kebal: Terluka tidak dipancarkan");

            var b = d.BuatBangunan("balai_kota", d.Musuh, new Vector3(30, 0, 30));
            b.Kebal = true;
            b.Kena(100000f);
            Assert.IsTrue(b.Hidup, "bangunan kebal tak runtuh");
            Assert.AreEqual(b.HpMaks, b.Hp);
            b.Kebal = false;
            b.Kena(100f);
            Assert.AreEqual(b.HpMaks - 100f, b.Hp, 1e-3f, "tak kebal lagi: luka diterapkan");
        }

        [UnityTest]
        public IEnumerator TerlukaDipancarkanSetelahLukaDiterapkanTanpaAlokasi()
        {
            _p = PermainanUji.Mulai(modeUji: true);
            yield return null;
            var u = _p.Dunia.DaftarUnit[0];
            var luka = new List<float>();
            var sisaSaatDipancarkan = new List<float>();
            Entitas pengirim = null;
            u.Terluka += (e, l) => { pengirim = e; luka.Add(l); sisaSaatDipancarkan.Add(e.Hp); };
            u.Kena(30f);
            CollectionAssert.AreEqual(new[] { 30f }, luka);
            Assert.AreSame(u, pengirim);
            Assert.AreEqual(60f, sisaSaatDipancarkan[0], "dipancarkan SESUDAH luka diterapkan");
            int mati = 0;
            u.Mati += e => mati++;
            u.Kena(1000f);
            Assert.AreEqual(2, luka.Count, "luka yang mematikan juga dipancarkan");
            Assert.AreEqual(1, mati);
            u.Kena(5f);
            Assert.AreEqual(2, luka.Count, "sudah mati: tidak dipancarkan lagi");

            // Tanpa alokasi per panggilan (delegasi tanpa pelanggan maupun dengan pelanggan statis).
            var u2 = _p.Dunia.DaftarUnit[0];
            u2.Terluka += PelangganStatis;
            u2.HpMaks = u2.Hp = 1e9f;
            u2.Kena(1f);   // pemanasan
            long awal = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) u2.Kena(1f);
            long alokasi = System.GC.GetAllocatedBytesForCurrentThread() - awal;
            Assert.Less(alokasi, 2048, "alokasi 1000 panggilan Kena (B)");
        }

        private static void PelangganStatis(Entitas e, float luka) { }

        // ------------------------------------------------------------------ BuatUnit/BuatBangunan

        [UnityTest]
        public IEnumerator ParameterBaruBuatUnitDanBuatBangunanBerlakuBilaDiisi()
        {
            _p = PermainanUji.Mulai(modeUji: true);
            yield return null;
            var d = _p.Dunia;
            var biasa = d.DaftarUnit[0];
            Assert.AreEqual("", biasa.Daerah, "bawaan: bukan penghuni");
            Assert.IsNull(biasa.WarnaTampil);
            Assert.AreEqual(biasa.Tim.Warna, biasa.WarnaPakai);

            var ungu = new Color(0.5f, 0.1f, 0.7f);
            var u = d.BuatUnit("prajurit", d.Musuh, new Vector3(-20, 0, 20), "tuban", ungu);
            Assert.AreEqual("tuban", u.Daerah);
            Assert.AreEqual(ungu, u.WarnaTampil);
            Assert.AreEqual(ungu, u.WarnaPakai);
            Assert.AreEqual(d.Musuh, u.Tim, "tim tetap Musuh");

            var b = d.BuatBangunan("rumah", d.Musuh, new Vector3(30, 0, 30), true, "gresik");
            Assert.AreEqual("gresik", b.Daerah);
            Assert.AreEqual(1, Hitung(d.Peta.Rintangan, b.Alas()), "rintangan ditambah seperti biasa");

            // rintanganSudahAda: tidak ditambah lagi, tetapi tetap dicabut saat hilang.
            var alas = new Rect(-30 - 1.5f, 30 - 1.5f, 3f, 3f);
            d.Peta.TambahRintangan(alas);
            var c = d.BuatBangunan("rumah", d.Musuh, new Vector3(-30, 0, 30), true, "tuban", rintanganSudahAda: true);
            Assert.AreEqual(1, Hitung(d.Peta.Rintangan, c.Alas()), "tidak ganda");
            d.Lepas(c);
            Assert.AreEqual(0, Hitung(d.Peta.Rintangan, alas), "dicabut saat hilang");
        }

        // ------------------------------------------------------------------ Lepas

        [UnityTest]
        public IEnumerator LepasUnitMembersihkanSemuaDaftarTanpaMati()
        {
            _p = PermainanUji.Mulai(modeUji: true);
            yield return null;
            var d = _p.Dunia;
            var u = d.DaftarUnit[0];
            int mati = 0, hilang = 0;
            bool dilepasSaatHilang = false;
            u.Mati += e => mati++;
            d.EntitasHilang += e => { hilang++; dilepasSaatHilang = e.Dilepas; };
            Assert.AreEqual(20, d.Pemain.Pop);

            d.Lepas(u);
            Assert.AreEqual(0, mati, "tanpa Mati");
            Assert.AreEqual(1, hilang, "EntitasHilang dipancarkan");
            Assert.IsTrue(dilepasSaatHilang, "Dilepas sudah true saat EntitasHilang");
            Assert.IsTrue(u.Dilepas);
            Assert.IsFalse(u.Hidup);
            Assert.AreEqual(19, d.DaftarUnit.Count);
            Assert.IsFalse(d.DaftarUnit.Berisi(u));
            Assert.AreEqual(19, d.Pemain.Pop, "penduduk berkurang");
            d.Lepas(u);
            d.Lepas(null);
            Assert.AreEqual(1, hilang, "tidak dua kali");
            u.Kena(5f);
            Assert.AreEqual(0, mati, "sudah lepas: Kena tak berefek");
            yield return null;
            Assert.IsTrue(u == null, "GameObject dihancurkan akhir bingkai");
        }

        [UnityTest]
        public IEnumerator LepasBangunanMencabutRintanganDanBatasPenduduk()
        {
            _p = PermainanUji.Mulai(modeUji: true);
            yield return null;
            var d = _p.Dunia;
            var b = d.BuatBangunan("rumah", d.Pemain, new Vector3(30, 0, 30));
            int batas = d.Pemain.PopBatas;
            int jumlah = d.DaftarBangunan.Count;
            int mati = 0;
            b.Mati += e => mati++;
            Assert.AreEqual(1, Hitung(d.Peta.Rintangan, b.Alas()));
            d.Lepas(b);
            Assert.AreEqual(0, mati);
            Assert.IsTrue(b.Dilepas);
            Assert.AreEqual(jumlah - 1, d.DaftarBangunan.Count);
            Assert.AreEqual(0, Hitung(d.Peta.Rintangan, b.Alas()), "rintangan dicabut");
            Assert.AreEqual(batas - 10, d.Pemain.PopBatas, "batas penduduk rumah berkurang");
            yield return null;
            Assert.IsTrue(b == null);
        }

        [UnityTest]
        public IEnumerator LepasTidakMemberiEfekMatiDanTidakDihitungGugur()
        {
            _p = PermainanUji.Mulai(modeUji: false);
            yield return PermainanUji.Bingkai(10);
            var d = _p.Dunia;
            var tampilan = d.AmbilModul("tampilan") as ModulTampilan;
            Assert.IsNotNull(tampilan);
            int efek = 0;
            tampilan.Peristiwa += (nama, pos) => { if (nama == "mati_unit" || nama == "ledak" || nama == "runtuh") efek++; };

            // Pembanding: gugur memberi efek.
            Unit korban = null;
            foreach (var u in d.DaftarUnit) if (u.Tim == d.Musuh && u.Jenis == "warga") { korban = u; break; }
            Assert.IsNotNull(korban);
            korban.Kena(100000f);
            yield return PermainanUji.Bingkai(3);
            Assert.Greater(efek, 0, "pembanding: Kena yang mematikan memicu efek kematian");

            // Dilepas: semua entitas Musuh dicabut tanpa efek dan tanpa mengakhiri pertempuran.
            efek = 0;
            var semua = d.SemuaEntitas();
            foreach (var e in semua) if (e.Tim == d.Musuh && e.Hidup) d.Lepas(e);
            yield return PermainanUji.Bingkai(5);
            Assert.AreEqual(0, efek, "Lepas tidak memicu mati_unit/ledak/runtuh");
            foreach (var e in d.SemuaEntitas()) Assert.AreNotEqual(d.Musuh, e.Tim);
            Assert.IsFalse(d.Berakhir, "yang dilepas bukan korban: tim Musuh habis tidak mengakhiri pertempuran");

            // Kekalahan pemain tetap bekerja.
            foreach (var e in d.SemuaEntitas()) e.Kena(100000f);
            yield return PermainanUji.Bingkai(3);
            Assert.IsTrue(d.Berakhir, "pemain kehilangan semuanya: berakhir");
        }

        // ------------------------------------------------------------------ AlihkanKepemilikan

        [UnityTest]
        public IEnumerator AlihkanKepemilikanUnitMemindahkanPenduduk()
        {
            _p = PermainanUji.Mulai(modeUji: true);
            yield return null;
            var d = _p.Dunia;
            var u = d.DaftarUnit[0];
            u.WarnaTampil = Color.cyan;
            int kejadian = 0;
            Tim lama = null;
            Entitas dikirim = null;
            d.KepemilikanBerubah += (e, t) => { kejadian++; lama = t; dikirim = e; };
            Assert.AreEqual(20, d.Pemain.Pop);
            Assert.AreEqual(0, d.Musuh.Pop);

            Assert.IsTrue(d.AlihkanKepemilikan(u, d.Musuh));
            Assert.AreSame(d.Musuh, u.Tim);
            Assert.AreEqual(19, d.Pemain.Pop);
            Assert.AreEqual(1, d.Musuh.Pop);
            Assert.IsNull(u.WarnaTampil, "WarnaTampil dibersihkan");
            Assert.AreEqual(1, kejadian);
            Assert.AreSame(d.Pemain, lama);
            Assert.AreSame(u, dikirim);
            Assert.IsTrue(u.Hidup);
            Assert.IsTrue(d.DaftarUnit.Berisi(u));
            Assert.AreEqual(20, d.DaftarUnit.Count, "tak ditambah/dikurangi");

            Assert.IsFalse(d.AlihkanKepemilikan(u, d.Musuh), "tim sama");
            Assert.IsFalse(d.AlihkanKepemilikan(u, null));
            Assert.IsFalse(d.AlihkanKepemilikan(null, d.Pemain));
            Assert.AreEqual(1, kejadian);
            u.Kena(100000f);
            Assert.AreEqual(0, d.Musuh.Pop, "gugur: penduduk pemilik baru yang berkurang");
            Assert.AreEqual(19, d.Pemain.Pop);
            Assert.IsFalse(d.AlihkanKepemilikan(u, d.Pemain), "sudah mati");
        }

        [UnityTest]
        public IEnumerator AlihkanKepemilikanBangunanMemindahkanBatasPendudukTanpaMenyentuhRintangan()
        {
            _p = PermainanUji.Mulai(modeUji: true);
            yield return null;
            var d = _p.Dunia;
            var b = d.BuatBangunan("rumah", d.Musuh, new Vector3(30, 0, 30), true, "tuban");
            int batasMusuh = d.Musuh.PopBatas, batasPemain = d.Pemain.PopBatas;
            int rintangan = d.Peta.Rintangan.Count;
            int hilang = 0;
            d.EntitasHilang += e => hilang++;

            Assert.IsTrue(d.AlihkanKepemilikan(b, d.Pemain));
            Assert.AreSame(d.Pemain, b.Tim);
            Assert.AreEqual(batasMusuh - 10, d.Musuh.PopBatas);
            Assert.AreEqual(batasPemain + 10, d.Pemain.PopBatas);
            Assert.AreEqual(rintangan, d.Peta.Rintangan.Count, "rintangan NavMesh tidak berubah");
            Assert.AreEqual("tuban", b.Daerah, "daerah asal tetap");
            Assert.AreEqual(0, hilang, "bukan hilang");
            Assert.IsTrue(d.DaftarBangunan.Berisi(b));

            // Hilang sesudah berpindah mengurangi batas pemilik BARU.
            b.Kena(100000f);
            Assert.AreEqual(batasPemain, d.Pemain.PopBatas);
            Assert.AreEqual(batasMusuh - 10, d.Musuh.PopBatas);
        }

        [UnityTest]
        public IEnumerator AlihkanKepemilikanBangunanBelumRampungMenambahBatasPemilikBaruSaatRampung()
        {
            _p = PermainanUji.Mulai(modeUji: true);
            yield return null;
            var d = _p.Dunia;
            var b = d.BuatBangunan("rumah", d.Musuh, new Vector3(30, 0, 30), false);
            int batasMusuh = d.Musuh.PopBatas, batasPemain = d.Pemain.PopBatas;
            Assert.IsTrue(d.AlihkanKepemilikan(b, d.Pemain));
            Assert.AreEqual(batasMusuh, d.Musuh.PopBatas, "belum rampung: belum ada yang dipindah");
            Assert.AreEqual(batasPemain, d.Pemain.PopBatas);
            b.Bangun(1f);
            Assert.AreEqual(batasPemain + 10, d.Pemain.PopBatas, "rampung: batas milik pemilik baru");
            Assert.AreEqual(batasMusuh, d.Musuh.PopBatas);
        }

        [UnityTest]
        public IEnumerator AlihkanKepemilikanMemasangUlangModelDanMembatalkanAntreanLatih()
        {
            _p = PermainanUji.Mulai(modeUji: false);
            yield return PermainanUji.Bingkai(10);
            var d = _p.Dunia;
            var tampilan = d.AmbilModul("tampilan") as ModulTampilan;
            var markas = d.AmbilModul("markas") as IMarkas;
            Assert.IsNotNull(tampilan);
            Assert.IsNotNull(markas);
            Bangunan balai = null;
            foreach (var b in d.DaftarBangunan) if (b.Tim == d.Pemain && b.Jenis == "balai_kota") balai = b;
            Assert.IsNotNull(balai);
            var modelLama = tampilan.ModelDari(balai);
            Assert.IsNotNull(modelLama);

            int pangan = d.Pemain.Stok["pangan"];
            Assert.IsTrue(markas.Latih(balai, "warga"));
            Assert.AreEqual(pangan - 50, d.Pemain.Stok["pangan"]);
            Assert.IsTrue(markas.AdaAntrean(balai));

            Assert.IsTrue(d.AlihkanKepemilikan(balai, d.Musuh));
            yield return PermainanUji.Bingkai(2);
            Assert.AreEqual(pangan, d.Pemain.Stok["pangan"], "biaya pesanan dikembalikan ke tim lama");
            Assert.IsFalse(markas.AdaAntrean(balai), "antrean tim lama dibatalkan");
            var modelBaru = tampilan.ModelDari(balai);
            Assert.IsNotNull(modelBaru, "model terpasang ulang");
            Assert.IsFalse(modelBaru == modelLama, "model baru berwarna pemilik baru");
            Assert.IsTrue(modelLama == null, "model lama dihancurkan");
        }

        // ------------------------------------------------------------------ kerangka Jatim

        [UnityTest, Timeout(300000)]
        public IEnumerator ModeJatimMembangunPetaModulTanpaLawanDanBalaiDiLamongan()
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            _p = PermainanUji.Mulai(modeUji: false, ModeMedan.Jatim);
            sw.Stop();
            Debug.Log("[uji] bangun medan Jatim (bake awal + balai + modul): " + sw.ElapsedMilliseconds + " ms");
            yield return PermainanUji.Bingkai(10);
            var d = _p.Dunia;
            Assert.AreEqual(ModeMedan.Jatim, Sesi.Mode);
            Assert.IsTrue(d.Medan);
            Assert.AreEqual(ModeMedan.Jatim, _p.Peta.Bentuk);
            Assert.IsNotNull(d.Wilayah);
            Assert.AreEqual(1, d.Wilayah.Jumlah);
            Assert.IsTrue(d.Wilayah.Milik("lamongan"));
            Assert.IsTrue(_p.Peta.Siap);

            Assert.IsNull(d.AmbilModul("lawan"), "AI penghuni bertahan saja: modul lawan tidak dipasang");
            foreach (var nama in new[] { "ekonomi", "markas", "tempur", "peradaban", "tampilan" })
                Assert.IsNotNull(d.AmbilModul(nama), nama);

            var lam = Medan.Pusat("lamongan");
            Bangunan balai = null;
            foreach (var b in d.DaftarBangunan) if (b.Jenis == "balai_kota" && b.Tim == d.Pemain) balai = b;   // penghuni (paket C) boleh ada di dunia
            Assert.IsNotNull(balai, "balai kota pemain");
            Assert.AreSame(d.Pemain, balai.Tim);
            Assert.Less(Geo.JarakDatar(balai.Posisi, lam), 0.01f, "balai di Lamongan");
            int warga = 0;
            foreach (var u in d.DaftarUnit) if (u.Jenis == "warga" && u.Tim == d.Pemain) warga++;
            Assert.AreEqual(5, warga);
            Assert.IsNotNull(d.AmbilModul("penjaga"), "paket C: penjaga daerah terpasang (penghuni tetangga Lamongan boleh sudah terbangun)");
            Assert.AreEqual(Medan.Batas.xMin - 60f, _p.Kamera.BatasGeser.xMin, 1e-3f, "kamera dibatasi peta + 60 m");
            Assert.AreEqual(Medan.Batas.yMax + 60f, _p.Kamera.BatasGeser.yMax, 1e-3f);
            Assert.AreEqual(180f, _p.Kamera.Yaw, 0.01f);
            Assert.Less(Geo.JarakDatar(_p.Kamera.transform.position, lam), 0.01f, "kamera awal di Lamongan");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator JatimHanyaPemainYangBisaKalahDanPenghuniBukanKorban()
        {
            _p = PermainanUji.Mulai(modeUji: false, ModeMedan.Jatim);
            yield return PermainanUji.Bingkai(10);
            var d = _p.Dunia;
            // Satu penghuni lalu habis: Tim.Musuh kosong tidak boleh dianggap kemenangan pemain.
            var penghuni = d.BuatUnit("prajurit", d.Musuh, Medan.Pusat("tuban"), "tuban");
            penghuni.Kena(100000f);
            yield return PermainanUji.Bingkai(3);
            Assert.IsFalse(d.Berakhir, "tim penghuni habis tidak mengakhiri permainan");
            var lepas = d.BuatUnit("prajurit", d.Musuh, Medan.Pusat("tuban"), "tuban");
            d.Lepas(lepas);
            Assert.IsFalse(d.Berakhir);

            foreach (var e in d.SemuaEntitas()) if (e.Tim == d.Pemain) e.Kena(100000f);
            yield return PermainanUji.Bingkai(3);
            Assert.IsTrue(d.Berakhir, "pemain habis = kalah");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator JatimNavMeshMenutupDaratanDanPembaruanSebagianTidakMenghapusBagianLain()
        {
            _p = PermainanUji.Mulai(modeUji: true, ModeMedan.Jatim);
            yield return null;
            var d = _p.Dunia;
            // Peta Jatim sungguhan (paket A): ujung barat (Pacitan) dan ujung timur (Banyuwangi) daratan.
            var jauhTimur = Medan.Pusat("banyuwangi");
            var jauhBarat = Medan.Pusat("pacitan");
            var path = new NavMeshPath();
            Assert.IsTrue(NavMesh.CalculatePath(jauhBarat, jauhTimur, NavMesh.AllAreas, path), "jalur lintas peta sebelum bangunan");
            Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status);

            // Bangunan di tengah peta: pembaruan tidak boleh menghapus bagian peta lain.
            var sw = System.Diagnostics.Stopwatch.StartNew();
            d.BuatBangunan("balai_kota", d.Pemain, Medan.Pusat("lamongan") + new Vector3(30f, 0f, 0f));
            _p.Peta.PanggangSekarang();
            sw.Stop();
            Debug.Log("[uji] pembaruan navmesh Jatim (seluruh peta) untuk satu bangunan: " + sw.ElapsedMilliseconds + " ms");
            path = new NavMeshPath();
            Assert.IsTrue(NavMesh.CalculatePath(jauhBarat, jauhTimur, NavMesh.AllAreas, path), "jalur lintas peta sesudah bangunan");
            Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status);
            Assert.IsTrue(NavMesh.SamplePosition(jauhTimur, out var kena, 2f, NavMesh.AllAreas), "tile jauh masih ada");
            Assert.Less(Geo.JarakDatar(kena.position, jauhTimur), 2f);
            // Di dalam bangunan baru tidak bisa dilalui.
            Assert.IsFalse(NavMesh.SamplePosition(Medan.Pusat("lamongan") + new Vector3(30f, 0f, 0f), out kena, 0.5f, NavMesh.AllAreas),
                "alas bangunan menjadi rintangan");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator PetaBatasKameraAlasBebasDanBatchDiArena()
        {
            _p = PermainanUji.Mulai(modeUji: true);
            yield return null;
            var peta = _p.Peta;
            Assert.AreEqual(ModeMedan.Arena, peta.Bentuk);
            Assert.AreEqual(new Rect(-50, -50, 100, 100), peta.BatasKamera, "arena persis lama");
            Assert.AreEqual(new Rect(-50, -50, 100, 100), _p.Kamera.BatasGeser);
            Assert.IsTrue(peta.AlasBebas(new Rect(30, 30, 3, 3), _p.Dunia.Pemain));
            Assert.IsFalse(peta.AlasBebas(new Rect(49, 0, 3, 3), _p.Dunia.Pemain), "keluar batas 50");
            Assert.IsFalse(peta.AlasBebas(new Rect(-22, -4, 18, 3), _p.Dunia.Pemain), "menabrak batu");

            // Batch: tanpa panggang otomatis selama kelompok terbuka.
            int dipanggang = 0;
            peta.NavmeshBerubah += () => dipanggang++;
            peta.MulaiBatch();
            Assert.IsTrue(peta.DalamBatch);
            _p.Dunia.BuatBangunan("rumah", _p.Dunia.Pemain, new Vector3(30, 0, 30));
            _p.Dunia.BuatBangunan("rumah", _p.Dunia.Pemain, new Vector3(36, 0, 30));
            yield return PermainanUji.Bingkai(3);
            Assert.AreEqual(0, dipanggang, "selama batch tak ada panggang di akhir bingkai");
            peta.AkhiriBatch();
            Assert.IsFalse(peta.DalamBatch);
            yield return PermainanUji.Bingkai(3);
            Assert.AreEqual(1, dipanggang, "satu panggang untuk dua bangunan setelah batch selesai");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator PetaJatimAlasBebasHanyaDiDaratan()
        {
            _p = PermainanUji.Mulai(modeUji: true, ModeMedan.Jatim);
            yield return null;
            var peta = _p.Peta;
            Assert.AreEqual(Geo.Tumbuh(Medan.Batas, 60f), peta.BatasKamera);
            var darat = Medan.Pusat("malang");
            Assert.IsTrue(peta.AlasBebas(new Rect(darat.x - 2.5f, darat.z - 2.5f, 5, 5), _p.Dunia.Pemain), "darat lapang");
            var laut = Medan.DariPeta(new Vector2(30f, 30f));
            Assert.IsFalse(peta.AlasBebas(new Rect(laut.x - 2.5f, laut.z - 2.5f, 5, 5), _p.Dunia.Pemain), "laut");
            Assert.IsFalse(peta.AlasBebas(new Rect(-2000, 0, 5, 5), _p.Dunia.Pemain), "di luar peta");
            var tengahSuramadu = (Medan.SuramaduBangkalan + Medan.SuramaduSurabaya) * 0.5f;
            Assert.IsFalse(peta.AlasBebas(new Rect(tengahSuramadu.x - 2.5f, tengahSuramadu.z - 2.5f, 5, 5), _p.Dunia.Pemain), "celah selat");
            var balai = Medan.Pusat("lamongan");
            _p.Dunia.BuatBangunan("balai_kota", _p.Dunia.Pemain, balai);
            Assert.IsFalse(peta.AlasBebas(new Rect(balai.x - 2.5f, balai.z - 2.5f, 5, 5), _p.Dunia.Pemain), "menabrak rintangan");
        }
    }
}
