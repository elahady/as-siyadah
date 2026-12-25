using System;
using System.Collections;
using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kontrak;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using LawanModul = AsSiyadah.Lawan.Lawan;

namespace AsSiyadah.Tests
{
    /// <summary>
    /// Padanan uji/uji_lawan.gd (tahap 5) ditambah uji jalur cadangan dan modul tiruan.
    /// Dunia penuh dari Utama: yang ikut terpasang hanya modul yang ada di rakitan (tempur dan lawan); modul lain
    /// (ekonomi, markas, peradaban) dibuat agent lain, jadi lawan berjalan lewat jalur cadangannya, atau lewat modul tiruan
    /// yang mengimplementasikan antarmuka kontrak (ModulTiruan.cs).
    /// </summary>
    public class UjiLawan
    {
        private HarnaPertempuran _h;
        private Dunia Dunia => _h.Dunia;
        private LawanModul _lawan;

        [TearDown]
        public void Bersihkan() => _h?.Selesai();

        /// <summary>Hanya modul tempur dan lawan (jalur cadangan lawan, atau ditambah modul tiruan).</summary>
        private IEnumerator Mulai(string daerahLawan = "tuban", string[] dikuasai = null) =>
            MulaiDengan(daerahLawan, dikuasai, "tempur", "lawan");

        private IEnumerator MulaiDengan(string daerahLawan, string[] dikuasai, params string[] modul)
        {
            _h = HarnaPertempuran.Mulai(modeUji: true, daerahLawan, dikuasai);
            yield return _h.IsiPertempuran(modul);
            _lawan = Dunia.AmbilModul("lawan") as LawanModul;
            Assert.IsNotNull(_lawan, "modul lawan ditemukan dan dipasang");
        }

        private static IEnumerator Tunggu(float detik)
        {
            int n = Mathf.RoundToInt(detik * 60f);
            for (int i = 0; i < n; i++) yield return null;
        }

        private List<Unit> Musuh(Func<Unit, bool> saring = null)
        {
            var hasil = new List<Unit>();
            foreach (var u in Dunia.DaftarUnit)
                if (u.Tim == Dunia.Musuh && (saring == null || saring(u))) hasil.Add(u);
            return hasil;
        }

        // ------------------------------------------------------------ jadwal dan ukuran (rumus Godot)

        [UnityTest, Timeout(300000)]
        public IEnumerator Jadwal_SeranganPertamaTidakPernahSebelumDetik180_DanRumusGelombang()
        {
            // Tingkat dan koalisi mengikuti 38 daerah: tingkat = jarak ke Lamongan (maks 6, bos 7), koalisi = (dikuasai - 1) / 4 maks 6.
            string tingkat3 = DaerahUji.DenganTingkat(3);
            Assert.IsNotNull(tingkat3, "ada daerah bertingkat 3");
            var kasus = new (string daerah, int dikuasai, int tingkat, int koalisi, double pertama, int ukuran, double selang)[]
            {
                ("lamongan", 1, 0, 0, 330.0, 3, 130.0),
                ("tuban", 1, 1, 0, 305.0, 3, 120.0),
                // 5 daerah dikuasai: koalisi 1; 305 * 0,95 = 289,75; ukuran 3 + 1 / 2 + 1
                ("tuban", 5, 1, 1, 305.0 * 0.95, 4, 120.0 / 1.15),
                (tingkat3, 9, 3, 2, 255.0 * 0.95 * 0.95, 3 + 1 + 2, 100.0 / 1.3),
                // bos: tingkat 7, koalisi sudah mentok 6 (>= 25 daerah): serangan tetap >= 180, ukuran 3 + 3 + 6, selang 60 / 1,9 = 31,6 -> lantai 40
                ("mojokerto", 30, 7, 6, 180.0, 12, 40.0),
            };
            foreach (var k in kasus)
            {
                var dikuasai = DaerahUji.Rantai(k.dikuasai, kecuali: k.daerah);
                Assert.AreEqual(k.dikuasai, dikuasai.Count, "rantai uji cukup panjang untuk " + k.daerah);
                yield return Mulai(k.daerah, dikuasai.ToArray());
                Assert.AreEqual(k.tingkat, _lawan.Tingkat, k.daerah + ": tingkat");
                Assert.AreEqual(k.koalisi, _lawan.Koalisi, k.daerah + ": koalisi");
                Assert.AreEqual(k.pertama, _lawan.SeranganBerikut, 1e-9, k.daerah + ": serangan pertama");
                Assert.GreaterOrEqual(_lawan.SeranganBerikut, 180.0, k.daerah + ": paling cepat menit ke-3");
                Assert.AreEqual(k.ukuran, _lawan.UkuranGelombang(), k.daerah + ": ukuran gelombang 0");
                Assert.AreEqual(k.selang, _lawan.SelangGelombang(), 1e-9, k.daerah + ": selang gelombang");
                _lawan.Gelombang = 2;
                Assert.AreEqual(k.ukuran + 4, _lawan.UkuranGelombang(), k.daerah + ": +2 per gelombang");
                _lawan.Gelombang = 100;
                Assert.AreEqual(25, _lawan.UkuranGelombang(), k.daerah + ": batas 25");
                _h.Selesai();
                _h = null;
                yield return null;
            }
        }

        // ------------------------------------------------------------ pertempuran utuh (jalur cadangan)

        [UnityTest, Timeout(1800000)]
        public IEnumerator PertempuranUtuh_PemainDiam_LawanMembangunMenyerangDanMenang()
        {
            yield return Mulai("gresik");
            var hasil = new List<bool>();
            Dunia.Selesai += m => hasil.Add(m);
            Assert.GreaterOrEqual(_lawan.SeranganBerikut, 180.0, "serangan pertama paling cepat menit ke-3 (" + _lawan.SeranganBerikut + " s)");

            double pertama = -1, diserang = -1;
            var jam = System.Diagnostics.Stopwatch.StartNew();
            while (_lawan.Waktu < 900.0 && hasil.Count == 0)
            {
                yield return null;
                if (pertama < 0 && _lawan.Gelombang > 0)
                {
                    pertama = _lawan.Waktu;
                    Laporan();
                }
                if (diserang < 0)
                {
                    foreach (var e in Dunia.SemuaEntitas())
                        if (e.Tim == Dunia.Pemain && e.Hp < e.HpMaks) { diserang = _lawan.Waktu; break; }
                }
            }
            Laporan();
            Debug.Log($"[UjiLawan] pertempuran utuh: {_lawan.Waktu:F0} detik permainan dalam {jam.Elapsed.TotalSeconds:F0} detik nyata");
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
            CollectionAssert.AreEqual(new[] { false }, hasil, "pemain yang diam akhirnya kalah (" + _lawan.Waktu + " s)");
        }

        private void Laporan()
        {
            var t = Dunia.Musuh;
            var jenis = new SortedDictionary<string, int>();
            foreach (var e in Dunia.SemuaEntitas())
                if (e.Tim == t) { jenis.TryGetValue(e.Jenis, out int c); jenis[e.Jenis] = c + 1; }
            var sb = new System.Text.StringBuilder();
            foreach (var kv in jenis) sb.Append(kv.Key).Append('=').Append(kv.Value).Append(' ');
            var stok = new System.Text.StringBuilder();
            foreach (var kv in t.Stok) stok.Append(kv.Key).Append('=').Append(kv.Value).Append(' ');
            Debug.Log($"[UjiLawan] [{_lawan.Waktu:F0} s] gelombang {_lawan.Gelombang}, tahap {_lawan.Tahap}, lawan {sb}| stok {stok}");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Koalisi_PemainTerlaluBesar_SekutuMengirimPasukan()
        {
            var dikuasai = DaerahUji.Rantai(30, kecuali: "mojokerto");
            yield return Mulai("mojokerto", dikuasai.ToArray());
            var pesan = new List<string>();
            Dunia.Pesan += p => pesan.Add(p);
            Assert.AreEqual(LawanModul.BatasKoalisi, _lawan.Koalisi, "koalisi mentok di batas");
            Assert.AreEqual(6, _lawan.Koalisi);
            Assert.GreaterOrEqual(_lawan.SeranganBerikut, 180.0, "tetap ada waktu membangun (" + _lawan.SeranganBerikut + " s)");
            _lawan.Waktu = _lawan.SeranganBerikut + 60.0;   // tentara sendiri masih kosong
            yield return Tunggu(1.5f);
            var pasukan = Musuh(u => u.Jenis != "warga");
            Assert.IsTrue(_lawan.Gelombang == 1 && pasukan.Count >= 12, "sekutu mengirim 12 pasukan (gelombang " + _lawan.Gelombang + ", " + pasukan.Count + " pasukan)");
            var nama = new List<string>();
            foreach (var k in LawanModul.DaftarSekutu("mojokerto", dikuasai)) nama.Add(Data.Daerah[k].Nama);
            string siapa = nama.Count > 0 ? string.Join(" dan ", nama.GetRange(0, Mathf.Min(2, nama.Count))) : "Koalisi";
            Assert.IsTrue(pesan.Exists(p => p == siapa + " bersekutu dengan Mojokerto melawanmu!"), "pesan sekutu: " + string.Join(" | ", pesan));
            Assert.IsTrue(pesan.Exists(p => p.StartsWith("Mojokerto menyerang! (gelombang 1)")), "pesan gelombang");
            Assert.IsTrue(pasukan.Exists(u => u.Jenis == "tank"), "koalisi >= 3 mengirim tank");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Koalisi_NamaSekutuBerasalDariTetanggaSasaranDanWilayahPemain()
        {
            var dikuasai = DaerahUji.Rantai(5, kecuali: "tuban");
            yield return Mulai("tuban", dikuasai.ToArray());
            var pesan = new List<string>();
            Dunia.Pesan += p => pesan.Add(p);
            Assert.AreEqual(1, _lawan.Koalisi);
            _lawan.Waktu = _lawan.SeranganBerikut + 60.0;
            yield return Tunggu(1.5f);
            Assert.AreEqual(1, _lawan.Gelombang);
            Assert.AreEqual(2, Musuh(u => u.Jenis != "warga").Count, "koalisi 1: dua prajurit sekutu");
            var sekutu = LawanModul.DaftarSekutu("tuban", dikuasai);
            Assert.Greater(sekutu.Count, 0);
            string siapa = Data.Daerah[sekutu[0]].Nama + (sekutu.Count > 1 ? " dan " + Data.Daerah[sekutu[1]].Nama : "");
            Assert.IsTrue(pesan.Exists(p => p == siapa + " bersekutu dengan Tuban melawanmu!"), "pesan sekutu: " + string.Join(" | ", pesan));
        }

        // ------------------------------------------------------------ jalur cadangan (tanpa modul lain)

        [UnityTest, Timeout(300000)]
        public IEnumerator Cadangan_PasokanTanpaEkonomi_DanMelatihWargaTanpaMarkas()
        {
            yield return Mulai();
            Assert.IsNull(Dunia.AmbilModul("ekonomi"));
            Assert.IsNull(Dunia.AmbilModul("markas"));
            Assert.IsNull(Dunia.AmbilModul("peradaban"));
            var t = Dunia.Musuh;
            Assert.AreEqual(0, t.Stok["batu"]);
            yield return Tunggu(14f);
            Assert.Greater(t.Stok["batu"], 0, "pasokan cadangan menambah batu (" + t.Stok["batu"] + ")");
            Assert.AreEqual(6, Musuh(u => u.Jenis == "warga").Count, "balai kota melatih satu warga (12 s) lewat antrean cadangan");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Cadangan_BangunanKhasPertamaDidirikanSendiriTanpaPeradaban()
        {
            yield return Mulai();
            var t = Dunia.Musuh;
            _lawan.Waktu = 230.0;   // ambang landmark 1 untuk tingkat 1 = 225
            yield return Tunggu(2.5f);
            Assert.IsFalse(AturanBangun.PunyaBangunan(Dunia, t, "alun_alun", false), "bahan belum cukup (400 pangan 200 emas): menabung");
            t.Stok["pangan"] = 1000;
            t.Stok["emas"] = 1000;
            yield return Tunggu(2.5f);
            Assert.IsTrue(AturanBangun.PunyaBangunan(Dunia, t, "alun_alun", false), "Alun-Alun didirikan setelah bahan cukup");
            Assert.Less(t.Stok["pangan"], 1000, "biaya dibayar");
            Assert.AreEqual(0, AturanBangun.JumlahLandmarkJadi(Dunia, t), "baru kerangka: belum rampung");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Cadangan_MembangunBarakSendiriSetelahDetik40()
        {
            yield return Mulai();
            _lawan.Waktu = 41.0;
            yield return Tunggu(2.5f);
            Bangunan barak = null;
            foreach (var b in Dunia.DaftarBangunan) if (b.Tim == Dunia.Musuh && b.Jenis == "barak") barak = b;
            Assert.IsNotNull(barak, "barak didirikan (kerangka)");
            Assert.IsFalse(barak.Selesai());
            int pekerja = 0;
            foreach (var u in Musuh(u => u.Jenis == "warga")) if (u.Tugas is AsSiyadah.Lawan.TugasBangunLawan) pekerja++;
            Assert.AreEqual(3, pekerja, "tiga warga ditugaskan membangun");
            yield return Tunggu(45f);
            Assert.IsTrue(barak.Selesai(), "barak rampung dibangun warga (" + barak.Kemajuan + ")");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Cadangan_PasukanDanBangunanBerat_BukaBertahapMenurutWaktuBukanZaman()
        {
            // Tidak ada zaman, tetapi lawan tidak boleh langsung membanjiri penembak, menara, bengkel, dan tank sejak menit pertama:
            // semuanya dibuka bertahap oleh ambang waktu yang sama dengan jadwal landmark (tingkat 1: 225, 560, 900 detik).
            yield return Mulai();
            var t = Dunia.Musuh;
            foreach (var bahan in Data.Bahan) t.Stok[bahan] = 6000;
            _lawan.Waktu = 100.0;
            Assert.AreEqual(0, _lawan.Tahap);
            yield return Tunggu(70f);
            Assert.IsTrue(AturanBangun.PunyaBangunan(Dunia, t, "barak", true), "barak rampung");
            Assert.AreEqual(0, Musuh(u => u.Jenis == "penembak").Count, "tahap 0: belum ada penembak");
            Assert.AreEqual(0, Musuh(u => u.Jenis == "tank" || u.Jenis == "meriam").Count, "tahap 0: belum ada tank atau meriam");
            Assert.IsFalse(AturanBangun.PunyaBangunan(Dunia, t, "bengkel", false), "tahap 0: belum membangun bengkel");
            Assert.IsFalse(AturanBangun.PunyaBangunan(Dunia, t, "menara", false), "tahap 0: belum membangun menara");

            _lawan.Waktu = 700.0;   // tahap 2
            Assert.AreEqual(2, _lawan.Tahap);
            yield return Tunggu(12f);
            Assert.IsTrue(AturanBangun.PunyaBangunan(Dunia, t, "bengkel", false) || AturanBangun.PunyaBangunan(Dunia, t, "menara", false),
                "tahap 2: bengkel atau menara mulai dibangun (barak sudah rampung)");
        }

        // ------------------------------------------------------------ modul tiruan lewat antarmuka kontrak

        [UnityTest, Timeout(300000)]
        public IEnumerator Ekonomi_WargaMenganggurDibagiMenurutBobotBahan()
        {
            yield return Mulai();
            var e = (EkonomiTiruan)_h.PasangTiruan("ekonomi");
            Assert.IsNotNull(Dunia.AmbilModul("ekonomi") as IEkonomi);
            Dunia.BuatSumber("pangan", new Vector3(-15, 0, -20), 500);
            Dunia.BuatSumber("kayu", new Vector3(-20, 0, -20), 500);
            Dunia.BuatSumber("emas", new Vector3(15, 0, -20), 500);
            Dunia.BuatSumber("batu", new Vector3(20, 0, -20), 500);
            for (int i = 0; i < 200 && e.Panggilan.Count < 5; i++) yield return null;
            Assert.GreaterOrEqual(e.Panggilan.Count, 5);
            // Nilai = bobot / (jumlah + 1) - stok * 0,001: pangan 3,8; kayu 2,8; emas 2,4; lalu pangan 1,8; lalu kayu 1,3.
            var urut = new List<string>();
            for (int i = 0; i < 5; i++) urut.Add(e.Panggilan[i].bahan);
            CollectionAssert.AreEqual(new[] { "pangan", "kayu", "emas", "pangan", "kayu" }, urut);
            int jumlah = e.Panggilan.Count;
            yield return Tunggu(3f);
            // Warga yang sibuk tidak diperintah lagi (kecuali warga baru dari balai kota).
            foreach (var p in e.Panggilan.GetRange(0, 5))
                Assert.AreEqual(1, e.Panggilan.FindAll(x => x.unit == p.unit).Count, "satu warga diperintah sekali");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Ekonomi_TanpaSumberDiMapTetapCadangan()
        {
            yield return Mulai();
            var e = (EkonomiTiruan)_h.PasangTiruan("ekonomi");
            yield return Tunggu(3f);
            Assert.AreEqual(0, e.Panggilan.Count, "tanpa sumber daya di peta: ekonomi tidak dipakai (jalur cadangan)");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Markas_BalaiKotaMelatihWargaLewatMarkas_DanBarakDirikanOlehMarkas()
        {
            yield return Mulai();
            var m = (MarkasTiruan)_h.PasangTiruan("markas");
            _lawan.Waktu = 41.0;
            yield return Tunggu(2.5f);
            Assert.IsTrue(m.Dilatih.Exists(x => x.jenis == "warga" && x.bangunan.Jenis == "balai_kota"), "latih warga lewat IMarkas.Latih");
            CollectionAssert.Contains(m.Didirikan, "barak");
            int dilatih = m.Dilatih.Count;

            m.Antre = true;   // ada antrean di bangunan: tidak melatih lagi
            yield return Tunggu(3f);
            Assert.AreEqual(dilatih, m.Dilatih.Count, "bangunan beranrean tidak dilatih lagi");
        }

        private Dictionary<Unit, Tugas> TugasBangunWarga()
        {
            var hasil = new Dictionary<Unit, Tugas>();
            foreach (var u in Musuh(x => x.Jenis == "warga"))
                if (u.Tugas is AsSiyadah.Lawan.TugasBangunLawan) hasil[u] = u.Tugas;
            return hasil;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Bangun_TanpaMarkas_PekerjaTerdeteksiDanTidakDitugasiUlang()
        {
            yield return Mulai();
            Dunia.BuatBangunan("rumah", Dunia.Musuh, new Vector3(20, 0, -30), sudahJadi: false);
            yield return Tunggu(1.5f);
            var awal = TugasBangunWarga();
            Assert.AreEqual(2, awal.Count, "dua warga ditugasi ke bangunan yang belum rampung");
            foreach (var kv in awal) Assert.IsTrue(((AsSiyadah.Lawan.TugasBangunLawan)kv.Value).Terhitung);
            yield return Tunggu(3f);
            foreach (var kv in awal)
                Assert.AreSame(kv.Value, kv.Key.Tugas, "pekerja terdeteksi membangun: tidak ditugasi ulang");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Bangun_DenganMarkas_MeniruGodot_PekerjaTidakTerdeteksiDanDitugasiUlangTiapDetik()
        {
            // Bug Godot yang SENGAJA dipertahankan: tugas bangun milik markas tidak terdeteksi oleh lawan
            // ("sasaran" in tugas selalu salah), jadi 2 warga ditugasi ulang ke bangunan yang belum rampung tiap detik.
            yield return Mulai();
            _h.PasangTiruan("markas");
            Dunia.BuatBangunan("rumah", Dunia.Musuh, new Vector3(20, 0, -30), sudahJadi: false);
            yield return Tunggu(1.5f);
            var awal = TugasBangunWarga();
            Assert.AreEqual(2, awal.Count);
            foreach (var kv in awal) Assert.IsFalse(((AsSiyadah.Lawan.TugasBangunLawan)kv.Value).Terhitung, "tidak terhitung membangun (meniru Godot)");
            yield return Tunggu(3f);
            var kemudian = TugasBangunWarga();
            int sama = 0;
            foreach (var kv in awal) if (ReferenceEquals(kv.Value, kv.Key.Tugas)) sama++;
            Assert.AreEqual(0, sama, "tugas diganti baru tiap detik (" + kemudian.Count + " pekerja)");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Peradaban_JadwalLandmarkBerurutanDanRiset()
        {
            yield return Mulai();
            var p = (PeradabanTiruan)_h.PasangTiruan("peradaban");
            _lawan.Waktu = 230.0;   // lewat ambang landmark 1 (225 untuk tingkat 1)
            yield return Tunggu(1.5f);
            Assert.IsTrue(p.BangunDipanggil.Count >= 1 && p.BangunDipanggil[0] == "alun_alun", "IPeradaban.BangunLandmark(alun_alun) dipanggil: ekonomi dulu");
            Assert.AreEqual(0, p.RisetDipanggil.Count, "gagal membangun: menabung, tidak meriset");

            p.BangunBerhasil = true;
            yield return Tunggu(1.5f);
            Assert.GreaterOrEqual(p.RisetDipanggil.Count, 1, "berhasil: meriset");
            Assert.AreEqual("irigasi", p.RisetDipanggil[0], "riset pertama menurut urutan Data.Riset");
            var diminta = new List<string>(p.BangunDipanggil);

            // Landmark berikutnya hanya pada ambangnya (tingkat 1: 560 dan 900), berurutan: militer lalu reaktor.
            yield return Tunggu(2.5f);
            Assert.AreEqual(diminta.Count, p.BangunDipanggil.Count, "belum ambang berikutnya: tidak membangun lagi");
            _lawan.Waktu = 570.0;
            yield return Tunggu(1.5f);
            Assert.AreEqual("pabrik_baja", p.BangunDipanggil[p.BangunDipanggil.Count - 1], "landmark kedua: Pabrik Baja");
            _lawan.Waktu = 910.0;
            yield return Tunggu(1.5f);
            Assert.AreEqual("reaktor", p.BangunDipanggil[p.BangunDipanggil.Count - 1], "landmark ketiga: Reaktor");
            int akhir = p.BangunDipanggil.Count;
            _lawan.Waktu = 2000.0;
            yield return Tunggu(2.5f);
            Assert.AreEqual(akhir, p.BangunDipanggil.Count, "jadwal habis: tiga landmark saja");
            var tanpaUlang = new List<string>();
            foreach (var jenis in p.BangunDipanggil) if (!tanpaUlang.Contains(jenis)) tanpaUlang.Add(jenis);
            CollectionAssert.AreEqual(new[] { "alun_alun", "pabrik_baja", "reaktor" }, tanpaUlang, "urutan jadwal");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Peradaban_NuklirHanyaUntukLawanBerat()
        {
            yield return Mulai("tuban");   // tingkat 1
            var p = (PeradabanTiruan)_h.PasangTiruan("peradaban");
            p.NuklirSiap = true;
            yield return Tunggu(2.5f);
            Assert.AreEqual(0, p.NuklirDiluncurkan.Count, "tingkat < 3: tidak memakai rudal");
            _h.Selesai();
            _h = null;
            yield return null;

            yield return Mulai(DaerahUji.DenganTingkat(3));   // tingkat 3
            p = (PeradabanTiruan)_h.PasangTiruan("peradaban");
            p.NuklirSiap = true;
            yield return Tunggu(2.5f);
            Assert.GreaterOrEqual(p.NuklirDiluncurkan.Count, 1, "tingkat 3: rudal diluncurkan");
            var sasaran = p.NuklirDiluncurkan[0];
            Assert.AreEqual(36f, sasaran.z, 0.01f, "ke bangunan pemain terdekat (balai kota z = 36)");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Tempur_GelombangDikirimLewatSerangJalan()
        {
            yield return Mulai();
            ((Modul)Dunia.AmbilModul("tempur")).enabled = false;   // yang asli dimatikan: hanya tiruan yang menerima perintah
            var t = (TempurTiruan)_h.PasangTiruan("tempur");
            Assert.IsNotNull(Dunia.AmbilModul("tempur") as ITempur);
            for (int i = 0; i < 3; i++)
                Dunia.BuatUnit("prajurit", Dunia.Musuh, new Vector3(i * 1.5f - 1.5f, 0, -28));
            _lawan.Waktu = _lawan.SeranganBerikut + 1.0;
            yield return Tunggu(1.5f);
            Assert.AreEqual(1, _lawan.Gelombang, "gelombang 1 diluncurkan");
            Assert.IsTrue(t.SerangJalanDipanggil.Count >= 1, "ITempur.SerangJalan dipanggil");
            var (jumlah, titik) = t.SerangJalanDipanggil[t.SerangJalanDipanggil.Count - 1];
            Assert.GreaterOrEqual(jumlah, 3);
            Assert.AreEqual(36f, titik.z, 0.01f, "sasaran = bangunan pemain terdekat dari markas lawan");
            Assert.Greater(_lawan.SeranganBerikut, _lawan.Waktu + 100.0, "gelombang berikut dijadwalkan (selang 120 s)");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Bertahan_PasukanLawanMenghadangMusuhDekatBangunannya()
        {
            yield return Mulai();
            ((Modul)Dunia.AmbilModul("tempur")).enabled = false;
            var t = (TempurTiruan)_h.PasangTiruan("tempur");
            var jaga = Dunia.BuatUnit("prajurit", Dunia.Musuh, new Vector3(0, 0, -30));
            var penyusup = Dunia.BuatUnit("prajurit", Dunia.Pemain, new Vector3(0, 0, -25));   // 13 m dari balai kota lawan (< 20)
            yield return Tunggu(1.5f);
            Assert.IsTrue(t.SerangJalanDipanggil.Exists(x => Mathf.Abs(x.titik.z - -25f) < 1f), "pasukan menganggur dikirim ke penyusup");
            Assert.Greater(jaga.Posisi.z, -29.5f, "penjaga bergerak ke arah penyusup (keputusan pertama jatuh di bingkai pertama, jadi ia mungkin sudah tiba)");
        }
    }
}
