using System;
using System.Collections;
using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kontrak;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using LawanModul = AsSiyadah.Lawan.Lawan;
using TugasBangunLawan = AsSiyadah.Lawan.TugasBangunLawan;
using EkonomiAsli = AsSiyadah.Ekonomi.Ekonomi;
using TugasKumpulAsli = AsSiyadah.Ekonomi.TugasKumpul;
using MarkasAsli = AsSiyadah.Markas.Markas;
using TugasBangunMarkas = AsSiyadah.Markas.TugasBangun;
using TempurAsli = AsSiyadah.Tempur.Tempur;

namespace AsSiyadah.Tests
{
    /// <summary>
    /// Uji gabungan: lawan bersama modul ekonomi, markas, tempur (dan peradaban) ASLI, bukan tiruan (UjiLawan memakai tiruan).
    /// Bug Godot yang sengaja dipertahankan (<c>Lawan.Membangun</c>, <c>TugasBangunUntuk</c>) TIDAK diperbaiki di sini; ujinya
    /// justru mengunci perilaku itu (lihat docs/status-unity/tempur.md, "Beda perilaku").
    /// </summary>
    public class UjiGabungan
    {
        private HarnaPertempuran _h;
        private Dunia Dunia => _h.Dunia;
        private LawanModul _lawan;

        [TearDown]
        public void Bersihkan() => _h?.Selesai();

        /// <summary>Ekonomi, markas, tempur, dan lawan asli (tanpa peradaban, tampilan, suara).</summary>
        private IEnumerator MulaiInti(string daerahLawan = "tuban", string[] dikuasai = null, params string[] tambahan)
        {
            var nama = new List<string> { "ekonomi", "markas", "tempur", "lawan" };
            nama.AddRange(tambahan);
            _h = HarnaPertempuran.Mulai(modeUji: true, daerahLawan, dikuasai);
            yield return _h.IsiPertempuran(nama.ToArray());
            _lawan = Dunia.AmbilModul("lawan") as LawanModul;
            Assert.IsNotNull(_lawan, "modul lawan dipasang");
        }

        private static IEnumerator Tunggu(float detik)
        {
            int n = Mathf.RoundToInt(detik * 60f);
            for (int i = 0; i < n; i++) yield return null;
        }

        private static IEnumerator TungguSampai(Func<bool> syarat, float batasDetik)
        {
            int n = Mathf.RoundToInt(batasDetik * 60f);
            for (int i = 0; i < n && !syarat(); i++) yield return null;
        }

        private List<Unit> Musuh(Func<Unit, bool> saring = null)
        {
            var hasil = new List<Unit>();
            foreach (var u in Dunia.DaftarUnit)
                if (u.Tim == Dunia.Musuh && (saring == null || saring(u))) hasil.Add(u);
            return hasil;
        }

        private Bangunan CariBangunanMusuh(string jenis)
        {
            foreach (var b in Dunia.DaftarBangunan)
                if (b.Tim == Dunia.Musuh && b.Jenis == jenis) return b;
            return null;
        }

        // ------------------------------------------------------------ modul asli ditemukan lewat kontrak

        [UnityTest, Timeout(300000)]
        public IEnumerator ModulAsli_DitemukanLawanLewatKontrak()
        {
            yield return MulaiInti();
            Assert.IsInstanceOf<EkonomiAsli>(Dunia.AmbilModul("ekonomi"));
            Assert.IsInstanceOf<MarkasAsli>(Dunia.AmbilModul("markas"));
            Assert.IsInstanceOf<TempurAsli>(Dunia.AmbilModul("tempur"));
            Assert.IsNotNull(Dunia.AmbilModul("ekonomi") as IEkonomi);
            Assert.IsNotNull(Dunia.AmbilModul("markas") as IMarkas);
            Assert.IsNotNull(Dunia.AmbilModul("tempur") as ITempur);
            Assert.Greater(Dunia.DaftarSumber.Count, 0, "ekonomi asli menaruh sumber daya di peta (ekonomi dianggap nyata oleh lawan)");
        }

        // ------------------------------------------------------------ ekonomi asli

        [UnityTest, Timeout(300000)]
        public IEnumerator EkonomiAsli_WargaLawanDibagiMenurutBobot_TanpaPasokanCadangan()
        {
            yield return MulaiInti();
            var warga = Musuh(u => u.Jenis == "warga");
            Assert.AreEqual(5, warga.Count);
            yield return Tunggu(3f);
            // Nilai = bobot / (jumlah + 1) - stok * 0,001: pangan, kayu, emas, lalu pangan, lalu kayu (urutan warga = urutan dibuat).
            var urut = new List<string>();
            foreach (var u in warga)
            {
                Assert.IsInstanceOf<TugasKumpulAsli>(u.Tugas, "warga lawan disuruh ekonomi asli mengumpulkan");
                urut.Add(((TugasKumpulAsli)u.Tugas).Bahan);
            }
            CollectionAssert.AreEqual(new[] { "pangan", "kayu", "emas", "pangan", "kayu" }, urut);

            // Ekonomi nyata: pasokan cadangan (0,8 per warga per detik) mati. Batu tidak dikumpulkan siapa pun dan tidak
            // ada bonus tingkat untuk batu, jadi stoknya tetap 0 (di jalur cadangan batu naik; lihat UjiLawan).
            Assert.AreEqual(0, Dunia.Musuh.Stok["batu"]);
            yield return Tunggu(14f);
            Assert.AreEqual(0, Dunia.Musuh.Stok["batu"], "tanpa pasokan cadangan");
            int dibawa = 0;
            foreach (var u in warga) if (u.Tugas is TugasKumpulAsli k) dibawa += k.Muatan;
            Assert.Greater(dibawa, 0, "warga benar-benar mengumpulkan (muatan " + dibawa + ")");
        }

        // ------------------------------------------------------------ markas asli

        [UnityTest, Timeout(300000)]
        public IEnumerator MarkasAsli_BalaiKotaMelatihWarga_DanBarakDidirikanLalurampung()
        {
            yield return MulaiInti();
            var t = Dunia.Musuh;
            var markas = (MarkasAsli)Dunia.AmbilModul("markas");
            // Bahan berlimpah supaya biaya tidak menghalangi (lawan membayar lewat markas).
            foreach (var bahan in new[] { "pangan", "kayu", "emas", "batu" }) t.Tambah(bahan, 2000);
            _lawan.Waktu = 41.0;
            yield return Tunggu(2.5f);
            var balai = CariBangunanMusuh("balai_kota");
            Assert.IsTrue(markas.AdaAntrean(balai) || Musuh(u => u.Jenis == "warga").Count > 5, "balai kota melatih warga lewat markas asli");
            var barak = CariBangunanMusuh("barak");
            Assert.IsNotNull(barak, "barak didirikan lewat IMarkas.Dirikan");
            Assert.IsFalse(barak.Selesai());
            yield return TungguSampai(() => barak.Selesai(), 120f);
            Assert.IsTrue(barak.Selesai(), "barak rampung dibangun warga lawan (kemajuan " + barak.Kemajuan + ")");
            yield return TungguSampai(() => Musuh(u => u.Jenis == "warga").Count > 5, 60f);
            Assert.Greater(Musuh(u => u.Jenis == "warga").Count, 5, "warga bertambah dilatih markas (antrean " + markas.Antrean(balai).Count + ", pop " + t.Pop + "/" + t.PopBatas + ")");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator MarkasAsli_BugGodotDipertahankan_TugasBangunMarkasTidakTerdeteksiDanDitugasiUlang()
        {
            // lawan.gd memeriksa "sasaran" in u.tugas, tetapi tugas_bangun.gd markas hanya punya _sasaran privat: tidak pernah terdeteksi.
            // Di Unity tugas bangun markas juga tidak boleh terdeteksi (keputusan pemilik; jangan diperbaiki diam-diam).
            yield return MulaiInti();
            var markas = (MarkasAsli)Dunia.AmbilModul("markas");
            var rumah = Dunia.BuatBangunan("rumah", Dunia.Musuh, new Vector3(20, 0, -30), sudahJadi: false);
            var warga = Musuh(u => u.Jenis == "warga");
            var tugasMarkas = markas.BuatTugasBangun(rumah);
            Assert.IsInstanceOf<TugasBangunMarkas>(tugasMarkas);
            foreach (var u in warga) u.BeriTugas(null);
            warga[0].BeriTugas(tugasMarkas);
            yield return Tunggu(1.5f);
            Assert.AreNotSame(tugasMarkas, warga[0].Tugas, "tugas bangun markas tidak dianggap sedang membangun: diganti tugas baru");
            int ulang = 0;
            foreach (var u in warga) if (u.Tugas is TugasBangunMarkas) ulang++;
            Assert.AreEqual(2, ulang, "dua warga ditugasi ulang (tugas bangun milik markas, seperti load(TUGAS_MARKAS) Godot)");
            foreach (var u in warga) Assert.IsNotInstanceOf<TugasBangunLawan>(u.Tugas, "bersama markas asli lawan tidak memakai tugas cadangannya");
            // Bangunan tetap rampung (hanya boros pergantian tugas).
            yield return TungguSampai(() => rumah.Selesai(), 120f);
            Assert.IsTrue(rumah.Selesai(), "rumah rampung walau tugas diganti tiap detik (" + rumah.Kemajuan + ")");
        }

        // ------------------------------------------------------------ tempur asli

        [UnityTest, Timeout(300000)]
        public IEnumerator TempurAsli_GelombangLawanMenyerangBangunanPemain()
        {
            yield return MulaiInti("tuban");
            var pesan = new List<string>();
            Dunia.Pesan += p => pesan.Add(p);
            var hasil = new List<bool>();
            Dunia.Selesai += m => hasil.Add(m);
            // Pasukan lawan siap; gelombang segera.
            for (int i = 0; i < 4; i++)
                Dunia.BuatUnit("prajurit", Dunia.Musuh, new Vector3(i * 1.5f - 2f, 0, -28));
            _lawan.Waktu = _lawan.SeranganBerikut + 1.0;
            yield return Tunggu(1.5f);
            Assert.AreEqual(1, _lawan.Gelombang, "gelombang 1");
            // Prajurit menempuh jarak ke balai kota pemain lalu melukainya lewat Tempur asli.
            Bangunan balaiPemain = null;
            foreach (var b in Dunia.DaftarBangunan) if (b.Tim == Dunia.Pemain && b.Jenis == "balai_kota") balaiPemain = b;
            Assert.IsNotNull(balaiPemain);
            yield return TungguSampai(() => balaiPemain.Hp < balaiPemain.HpMaks, 90f);
            Assert.Less(balaiPemain.Hp, balaiPemain.HpMaks, "pasukan lawan menyerang balai kota pemain lewat serang jalan Tempur asli");
            Assert.IsTrue(pesan.Exists(p => p.StartsWith("Bangunanmu diserang") || p.StartsWith("Pasukanmu diserang")), "peringatan tempur: " + string.Join(" | ", pesan));
            Assert.IsTrue(pesan.Exists(p => p.Contains("menyerang! (gelombang 1)")));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TempurDanMarkasAsli_PenembakDiTembokDilindungiDariJarakDekat_LaluJatuhBilaTembokRuntuh()
        {
            _h = HarnaPertempuran.Mulai(modeUji: true);
            yield return _h.IsiPertempuran("markas", "tempur");
            var markas = (MarkasAsli)Dunia.AmbilModul("markas");
            var tempur = (TempurAsli)Dunia.AmbilModul("tempur");
            var tembok = Dunia.BuatBangunan("tembok", Dunia.Musuh, new Vector3(0, 0, -5));
            var penembak = Dunia.BuatUnit("penembak", Dunia.Musuh, new Vector3(0, 0, -7));
            yield return Tunggu(0.2f);
            Assert.IsTrue(markas.Naik(penembak, tembok), "markas asli menyuruh penembak naik");
            yield return TungguSampai(() => penembak.DiAtas == tembok, 15f);
            Assert.AreSame(tembok, penembak.DiAtas, "penembak sudah di atas tembok");
            Assert.AreEqual(Data.Unit["penembak"].Jangkauan + Unit.BonusJangkauan, tempur.Jangkauan(penembak), 1e-4f, "jangkauan di atas tembok memuat bonus (ITempur.Jangkauan)");
            var pedang = Dunia.BuatUnit("prajurit", Dunia.Pemain, new Vector3(0, 0, -2));
            tempur.Serang(pedang, penembak);
            yield return Tunggu(3f);
            Assert.AreEqual(penembak.HpMaks, penembak.Hp, "jarak dekat tidak memukul unit di atas tembok");
            Assert.Less(tembok.Hp, tembok.HpMaks, "pedang menyerang ruas temboknya");
            tembok.Kena(99999f);
            yield return Tunggu(0.5f);
            Assert.IsTrue(penembak != null && penembak.Hidup, "penembak selamat dari jatuh");
            Assert.IsNull(penembak.DiAtas, "penembak turun ketika tembok runtuh");
            Assert.Less(penembak.Hp, penembak.HpMaks, "jatuh melukai (Markas.LukaJatuh)");
        }

        // ------------------------------------------------------------ peradaban asli

        [UnityTest, Timeout(600000)]
        public IEnumerator PeradabanAsli_LawanMendirikanLandmarkPertamaDanBonusBerlaku()
        {
            yield return MulaiInti("tuban", null, "peradaban");
            Assert.IsNotNull(Dunia.AmbilModul("peradaban") as IPeradaban, "peradaban asli terpasang");
            var t = Dunia.Musuh;
            foreach (var bahan in new[] { "pangan", "kayu", "emas", "batu" }) t.Tambah(bahan, 5000);
            float kumpulAwal = t.Kali(KunciPengubah.Kumpul);
            _lawan.Waktu = 230.0;   // ambang landmark 1 untuk tingkat 1 = 225
            yield return TungguSampai(() => AturanBangun.JumlahLandmarkJadi(Dunia, t) >= 1, 150f);
            Assert.IsTrue(AturanBangun.PunyaBangunan(Dunia, t, "alun_alun", true), "lawan mendirikan Alun-Alun lewat peradaban asli, rampung");
            Assert.AreEqual(kumpulAwal * 1.15f, t.Kali(KunciPengubah.Kumpul), 1e-4f, "bonus kumpul +15% berlaku begitu rampung");
        }

        // ------------------------------------------------------------ pertempuran utuh

        [UnityTest, Timeout(1800000)]
        public IEnumerator PertempuranUtuh_ModulInti_PemainDiam_LawanMembangunMenyerangDanMenang()
        {
            yield return MulaiInti("gresik");
            yield return PertempuranDiam(_lawan);
        }

        /// <summary>Seluruh permainan: SEMUA modul yang ditemukan (ekonomi, markas, tempur, lawan, peradaban, tampilan, suara, HUD).</summary>
        [UnityTest, Timeout(1800000)]
        public IEnumerator PertempuranUtuh_SemuaModul_PemainDiam_LawanMembangunMenyerangDanMenang()
        {
            // Tingkat 2 seperti Gresik sebelum peta 38 daerah (sekarang Gresik tingkat 1): pada tingkat 1 lawan penuh-modul belum menambah warga dalam 900 detik.
            _h = HarnaPertempuran.Mulai(modeUji: false, DaerahUji.DenganTingkat(2));
            yield return null;
            _lawan = Dunia.AmbilModul("lawan") as LawanModul;
            Assert.IsNotNull(_lawan);
            yield return PertempuranDiam(_lawan);
        }

        private IEnumerator PertempuranDiam(LawanModul lawan)
        {
            var hasil = new List<bool>();
            Dunia.Selesai += m => hasil.Add(m);
            Assert.GreaterOrEqual(lawan.SeranganBerikut, 180.0);
            double pertama = -1, diserang = -1;
            var jam = System.Diagnostics.Stopwatch.StartNew();
            while (lawan.Waktu < 900.0 && hasil.Count == 0)
            {
                yield return null;
                if (pertama < 0 && lawan.Gelombang > 0) pertama = lawan.Waktu;
                if (diserang < 0)
                {
                    foreach (var e in Dunia.SemuaEntitas())
                        if (e.Tim == Dunia.Pemain && e.Hp < e.HpMaks) { diserang = lawan.Waktu; break; }
                }
            }
            Debug.Log($"[UjiGabungan] pertempuran utuh: {lawan.Waktu:F0} detik permainan dalam {jam.Elapsed.TotalSeconds:F0} detik nyata, bangunan khas lawan {AturanBangun.JumlahLandmarkJadi(Dunia, Dunia.Musuh)}");
            var t = Dunia.Musuh;
            Assert.Greater(Musuh(u => u.Jenis == "warga").Count, 5, "lawan menambah warga");
            foreach (var jenis in new[] { "rumah", "barak" })
            {
                bool ada = false;
                foreach (var b in Dunia.DaftarBangunan) if (b.Tim == t && b.Jenis == jenis && b.Selesai()) ada = true;
                Assert.IsTrue(ada, "lawan membangun " + jenis);
            }
            Assert.IsTrue(AturanBangun.PunyaBangunan(Dunia, t, "alun_alun", false), "lawan mendirikan bangunan khas pertama (Alun-Alun) pada jadwalnya");
            Assert.GreaterOrEqual(pertama, 180.0, "gelombang pertama pada " + pertama + " s");
            Assert.Greater(diserang, 0.0, "pemain diserang pada " + diserang + " s");
            CollectionAssert.AreEqual(new[] { false }, hasil, "pemain yang diam akhirnya kalah (" + lawan.Waktu + " s)");
        }
    }
}
