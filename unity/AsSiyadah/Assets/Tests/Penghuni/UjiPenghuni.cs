using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using AsSiyadah.Inti;
using AsSiyadah.Penghuni;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using TempurModul = AsSiyadah.Tempur.Tempur;

namespace AsSiyadah.Tests
{
    /// <summary>
    /// Penghuni AI medan Jatim (paket C) di dunia nyata: tanah datar P0 (kotak ±1000), titik hanya di daratan asli lewat <c>Medan.Daratan</c>.
    /// AI pasif, tidur-bangun paling banyak 4 daerah, serangan pemain memicu balasan lalu penjaga pulang.
    /// </summary>
    public sealed class UjiPenghuni
    {
        private PermainanUji _p;
        private Dunia D => _p.Dunia;
        private PenjagaDaerah Penjaga => D.AmbilModul<PenjagaDaerah>();

        [TearDown]
        public void Bersihkan()
        {
            _p?.Selesai();
            _p = null;
        }

        private IEnumerator Mulai()
        {
            _p = PermainanUji.Mulai(modeUji: false, ModeMedan.Jatim);
            yield return PermainanUji.Bingkai(2);
        }

        /// <summary>Mulai tanpa kehadiran pemain di Lamongan (entitas awal dilepas, kamera jauh) dan tanpa daerah yang sempat terbangun otomatis.</summary>
        private IEnumerator MulaiTenang()
        {
            yield return Mulai();
            foreach (var e in D.SemuaEntitas()) if (e.Tim == D.Pemain) D.Lepas(e);
            D.Kamera.Jarak = 400f;
            foreach (var r in new List<RekamDaerah>(Penjaga.Daftar)) Penjaga.Redam(r.Kunci);
            yield return PermainanUji.Bingkai(2);
            Assert.AreEqual(0, Penjaga.JumlahAktif);
        }

        private static IEnumerator Tunggu(Func<bool> syarat, int maksBingkai, string pesan)
        {
            for (int i = 0; i < maksBingkai; i++)
            {
                if (syarat()) yield break;
                yield return null;
            }
            Assert.Fail("waktu habis menunggu: " + pesan);
        }

        private int Penghuni(string daerah, bool bangunan)
        {
            int n = 0;
            if (bangunan) { foreach (var b in D.DaftarBangunan) if (b.Hidup && b.Daerah == daerah) n++; }
            else { foreach (var u in D.DaftarUnit) if (u.Hidup && u.Daerah == daerah) n++; }
            return n;
        }

        private static Vector3 TitikDi(string daerah, float jarakDariPusat, Vector3 arah)
        {
            var pusat = Medan.Pusat(daerah);
            var p = pusat + arah.normalized * jarakDariPusat;
            Assert.IsTrue(Medan.Daratan(p), daerah + ": titik uji harus di daratan asli");
            return p;
        }

        // ------------------------------------------------------------------ kerangka

        [UnityTest, Timeout(300000)]
        public IEnumerator ArenaMembiarkanModulPenjagaDiam()
        {
            _p = PermainanUji.Mulai(modeUji: false);
            yield return PermainanUji.Bingkai(5);
            var m = D.AmbilModul("penjaga");
            Assert.IsNotNull(m, "modul ditemukan lewat refleksi");
            Assert.IsFalse(m.enabled, "arena: modul penjaga mati");
            int penghuni = 0;
            foreach (var e in D.SemuaEntitas()) if (e.Daerah.Length > 0) penghuni++;
            Assert.AreEqual(0, penghuni);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator JatimMemasangPenjagaUrutan42DenganRekaman37Daerah()
        {
            yield return Mulai();
            var m = D.AmbilModul("penjaga");
            Assert.IsInstanceOf<PenjagaDaerah>(m);
            foreach (var t in PenemuModul.Temukan()) if (t.Nama == "penjaga") Assert.AreEqual(42, t.Urutan);
            Assert.AreEqual(37, Penjaga.Daftar.Count, "37 daerah lawan (Lamongan milik pemain)");
            Assert.IsNull(Penjaga.Rekam("lamongan"));
            foreach (var r in Penjaga.Daftar) Assert.AreEqual(Data.Daerah[r.Kunci].Tingkat, r.Tingkat);
            Assert.AreEqual(7, Penjaga.Rekam("mojokerto").Tingkat);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator DaerahTidurTidakPunyaEntitasSamaSekali()
        {
            yield return Mulai();
            // Daerah yang jauh dari Lamongan tak pernah dibuat.
            foreach (var jauh in new[] { "banyuwangi", "sumenep", "pacitan", "kota_batu" })
            {
                Assert.AreEqual(StatusDaerah.Tidur, Penjaga.Rekam(jauh).Status, jauh);
                Assert.AreEqual(0, Penghuni(jauh, true) + Penghuni(jauh, false), jauh);
            }
        }

        // ------------------------------------------------------------------ tidur-bangun

        [UnityTest, Timeout(300000)]
        public IEnumerator PaketBangunkanDanTidurkanDenganDarahTersimpan()
        {
            yield return MulaiTenang();
            Assert.IsTrue(Penjaga.Aktifkan("kota_kediri"));
            var r = Penjaga.Rekam("kota_kediri");
            r.Siapkan();
            yield return Tunggu(() => r.Status == StatusDaerah.Bangun, 60, "kota_kediri selesai dibuat");
            int unit = Penghuni("kota_kediri", false), bangunan = Penghuni("kota_kediri", true);
            Assert.AreEqual(r.Pasukan.Count, unit);
            Assert.AreEqual(r.Bangunan.Count, bangunan);
            // Warna daerah dan penanda daerah.
            foreach (var e in D.SemuaEntitas())
                if (e.Daerah == "kota_kediri")
                {
                    Assert.AreSame(D.Musuh, e.Tim);
                    Assert.IsTrue(e.WarnaTampil.HasValue, e.Jenis + " berwarna daerah");
                    Assert.AreEqual(Data.Daerah["kota_kediri"].Warna, e.WarnaTampil.Value);
                }
            Assert.IsNotNull(Penjaga.Balai("kota_kediri"));

            // Satu penjaga gugur, satu bangunan terluka.
            Unit korban = null;
            foreach (var isi in r.Pasukan) if (isi.Wujud is Unit uu) { korban = uu; break; }
            Bangunan menara = null;
            foreach (var isi in r.Bangunan) if (isi.Tempat.Jenis != "balai_kota" && isi.Wujud is Bangunan bb) { menara = bb; break; }
            Assert.IsNotNull(korban); Assert.IsNotNull(menara);
            float hpMenara = menara.HpMaks * 0.5f;
            menara.Hp = hpMenara;
            korban.Kena(100000f);
            yield return PermainanUji.Bingkai(2);

            int popSebelum = D.Musuh.Pop;
            Penjaga.Redam("kota_kediri");
            Assert.AreEqual(StatusDaerah.Tidur, r.Status);
            Assert.AreEqual(0, Penghuni("kota_kediri", false) + Penghuni("kota_kediri", true), "semua dilepas");
            Assert.AreEqual(0, D.Musuh.Pop, "penduduk dikembalikan");
            Assert.AreEqual(unit - 1, r.JumlahHidup - r.Bangunan.Count, "satu gugur tercatat");
            yield return PermainanUji.Bingkai(2);

            Assert.IsTrue(Penjaga.Aktifkan("kota_kediri"));
            yield return Tunggu(() => r.Status == StatusDaerah.Bangun, 60, "bangun lagi");
            Assert.AreEqual(unit - 1, Penghuni("kota_kediri", false), "penjaga gugur tidak diganti");
            Assert.AreEqual(bangunan, Penghuni("kota_kediri", true));
            int ditemukan = 0;
            foreach (var isi in r.Bangunan)
                if (isi.Wujud is Bangunan b && Mathf.Approximately(b.Hp, hpMenara) && b.Jenis == menara.Jenis) ditemukan++;
            Assert.GreaterOrEqual(ditemukan, 1, "darah bangunan terluka tersimpan");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator PaksaAktifkanTidakMelebihiEmpatDaerahDanAnggaranUnit()
        {
            yield return MulaiTenang();
            // Tahan pembangkit otomatis: pakai daerah yang jauh dari Lamongan, aktifkan lewat API.
            var daftar = new[] { "banyuwangi", "sumenep", "mojokerto", "jember", "pacitan", "kota_batu" };
            int berhasil = 0;
            foreach (var k in daftar)
                if (Penjaga.Aktifkan(k)) berhasil++;
            Assert.LessOrEqual(Penjaga.JumlahAktif, PenjagaDaerah.BatasAktif);
            Assert.LessOrEqual(berhasil, PenjagaDaerah.BatasAktif);
            yield return Tunggu(() =>
            {
                foreach (var r in Penjaga.Daftar) if (r.Status == StatusDaerah.Membangun) return false;
                return true;
            }, 200, "semua selesai dibuat");
            Assert.LessOrEqual(Penjaga.JumlahAktif, PenjagaDaerah.BatasAktif);
            var lap = new StringBuilder("[UjiPenghuni] daerah aktif: ");
            foreach (var r in Penjaga.Daftar)
                if (r.Status != StatusDaerah.Tidur) lap.Append(r.Kunci).Append("(T").Append(r.Tingkat).Append(", ").Append(r.JumlahDunia).Append(" entitas) ");
            lap.Append("| unit AI aktif ").Append(Penjaga.UnitAktif).Append(" bangunan ").Append(D.DaftarBangunan.Count);
            Debug.Log(lap.ToString());
            Assert.LessOrEqual(Penjaga.UnitAktif, 200, "anggaran ±200 unit AI aktif");
            foreach (var k in daftar) Penjaga.Redam(k);
            Assert.AreEqual(0, Penjaga.JumlahAktif);
            Assert.AreEqual(0, D.Musuh.Pop);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TidurBangunOtomatisMengikutiPemainDanSelaluMaksEmpat()
        {
            yield return Mulai();
            // Pemain meninggalkan Lamongan (entitas awal dilepas, kamera jauh) lalu enam pasukan muncul di enam daerah jauh sekaligus.
            foreach (var e in D.SemuaEntitas()) if (e.Tim == D.Pemain) D.Lepas(e);
            D.Kamera.Jarak = 400f;
            var tujuan = new[] { "banyuwangi", "sumenep", "pacitan", "jember", "kota_batu", "trenggalek" };
            var pasukan = new List<Unit>();
            foreach (var k in tujuan)
            {
                var u = D.BuatUnit("prajurit", D.Pemain, Medan.Pusat(k) + new Vector3(0, 0, 0));
                u.HpMaks = u.Hp = 100000f;
                pasukan.Add(u);
            }
            int puncak = 0;
            for (int i = 0; i < 300; i++)
            {
                yield return null;
                puncak = Mathf.Max(puncak, Penjaga.JumlahAktif);
                Assert.LessOrEqual(Penjaga.JumlahAktif, PenjagaDaerah.BatasAktif, "bingkai " + i);
            }
            Assert.AreEqual(PenjagaDaerah.BatasAktif, puncak, "daerah terbuka sampai batas");
            // Semua pemain pergi (dilepas): daerah dekat Lamongan pun akan tidur bila Lamongan tak ada pemain? Lamongan tetap ada,
            // jadi hanya daerah di sekitar pasukan yang tidur.
            foreach (var u in pasukan) D.Lepas(u);
            yield return PermainanUji.Bingkai(Mathf.RoundToInt((PenjagaDaerah.TidurSetelah + 3f) * 60f));
            foreach (var k in tujuan)
                Assert.AreEqual(StatusDaerah.Tidur, Penjaga.Rekam(k).Status, k + " tidur lagi setelah 30 detik tanpa pemain");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator PemainDekatMembangunkanDaerahDanKameraJugaMembangunkan()
        {
            yield return MulaiTenang();
            Assert.IsFalse(Penjaga.Aktif("kota_malang"));
            D.Kamera.Jarak = 60f;   // zoom dekat
            D.Kamera.transform.position = Medan.Pusat("kota_malang");
            yield return Tunggu(() => Penjaga.Aktif("kota_malang"), 120, "kamera dekat membangunkan kota_malang");
            Assert.IsTrue(Penjaga.Aktif("kota_malang"));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator KameraYangMelihatDaerahLainMengalahkanTetanggaLamongan()
        {
            yield return Mulai();
            yield return Tunggu(() => Penjaga.JumlahAktif >= 2, 120, "tetangga Lamongan terbangun karena unit pemain");
            D.Kamera.Jarak = 60f;
            D.Kamera.transform.position = Medan.Pusat("kota_malang");
            for (int i = 0; i < 240; i++)
            {
                yield return null;
                Assert.LessOrEqual(Penjaga.JumlahAktif, PenjagaDaerah.BatasAktif);
            }
            Assert.IsTrue(Penjaga.Aktif("kota_malang"), "yang dilihat kamera dibangunkan walau slot dipakai tetangga Lamongan");
        }

        // ------------------------------------------------------------------ perilaku

        [UnityTest, Timeout(900000)]
        public IEnumerator AiPasif120DetikTanpaMenyerangDanTetapDiPos()
        {
            yield return Mulai();
            // Daerah di sekitar Lamongan terbangun sendiri (pemain di Lamongan). Tunggu selesai dibuat.
            yield return Tunggu(() =>
            {
                if (Penjaga.JumlahAktif == 0) return false;
                foreach (var r in Penjaga.Daftar) if (r.Status == StatusDaerah.Membangun) return false;
                return true;
            }, 600, "daerah sekitar Lamongan terbangun");
            Assert.Greater(Penjaga.JumlahAktif, 0);
            var awal = new Dictionary<Unit, Vector3>();
            foreach (var u in D.DaftarUnit) if (u.Tim == D.Musuh) awal[u] = u.Posisi;
            Assert.Greater(awal.Count, 10, "ada penjaga");
            int lukaPemain = 0;
            foreach (var e in D.SemuaEntitas()) if (e.Tim == D.Pemain) e.Terluka += (x, l) => lukaPemain++;
            foreach (var r in Penjaga.Daftar) r.TerakhirDekat = D.Waktu;
            float t0 = D.Waktu;
            while (D.Waktu - t0 < 120f)
            {
                yield return null;
                if (lukaPemain > 0) break;
            }
            Assert.Greater(D.Waktu - t0, 119f, "berjalan 120 detik");
            Assert.AreEqual(0, lukaPemain, "AI tidak pernah menyerang");
            foreach (var kv in awal)
            {
                if (kv.Key == null || !kv.Key.Hidup) continue;
                Assert.Less(Geo.JarakDatar(kv.Key.Posisi, kv.Value), 3f, "penjaga " + kv.Key.Daerah + " tetap di pos");
                Assert.IsFalse(kv.Key.Tugas is TugasBela, "tidak ada balasan tanpa pemicu");
            }
            foreach (var e in D.SemuaEntitas())
                if (e.Tim == D.Pemain) Assert.AreEqual(e.HpMaks, e.Hp, 1e-3f, e.Jenis + " pemain utuh");
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator SeranganPemainMemicuBalasanLaluPenjagaPulang()
        {
            yield return MulaiTenang();
            const string daerah = "kota_kediri";   // jauh dari Lamongan: tidak ikut terbangun otomatis
            Assert.IsTrue(Penjaga.Aktifkan(daerah));
            var r = Penjaga.Rekam(daerah);
            yield return Tunggu(() => r.Status == StatusDaerah.Bangun, 60, "daerah dibuat");
            r.TerakhirDekat = D.Waktu + 1000f;   // jangan tidur selama uji
            var penjaga = new List<Unit>();
            foreach (var isi in r.Pasukan) if (isi.Wujud is Unit u && u.Jenis == "prajurit") penjaga.Add(u);
            Assert.GreaterOrEqual(penjaga.Count, 2);
            var korbanPertama = penjaga[0];
            Assert.IsFalse(r.Siaga(D.Waktu), "awalnya tenang");

            // Penyerang di luar jarak pandang (balai + jangkauan + 30 m) tetapi masih di dalam jangkauan cari penyerang (80 m dari yang terluka).
            var dariPusat = r.Pusat;
            var arah = (Medan.Pusat("lamongan") - dariPusat); arah.y = 0f;
            var tempur = D.AmbilModul<TempurModul>();
            Vector3 titikPenyerang = default;
            bool ketemu = false;
            for (int jarak = (int)(r.Jangkauan + 36f); jarak <= (int)(r.Jangkauan + 60f) && !ketemu; jarak += 2)
                foreach (var sudut in new[] { 0f, 40f, -40f, 80f, -80f, 120f, -120f, 160f })
                {
                    var p = dariPusat + Quaternion.Euler(0f, sudut, 0f) * arah.normalized * jarak;
                    if (Medan.Daratan(p)) { titikPenyerang = p; ketemu = true; break; }
                }
            Assert.IsTrue(ketemu, "titik penyerang di daratan");
            var penyerang = D.BuatUnit("prajurit", D.Pemain, titikPenyerang);
            penyerang.HpMaks = penyerang.Hp = 100000f;
            Assert.Greater(Geo.JarakDatar(penyerang.Posisi, dariPusat), r.Jangkauan + 30f + 1f, "di luar jarak pandang");
            yield return PermainanUji.Bingkai(70);
            Assert.IsFalse(r.Siaga(D.Waktu), "di luar jarak pandang: tak ada alarm");
            foreach (var u in penjaga) Assert.IsFalse(u.Tugas is TugasBela);

            tempur.BeriLuka(korbanPertama, 1f, penyerang);   // pemain menyerang penghuni
            Assert.IsTrue(r.Siaga(D.Waktu), "terluka memicu alarm 20 detik");
            float alarm = r.AlarmSampai;
            yield return Tunggu(() =>
            {
                foreach (var u in penjaga) if (u != null && u.Hidup && u.Tugas is TugasBela) return true;
                return false;
            }, 300, "penjaga membalas");
            // Penjaga bergerak keluar dari pos menuju penyerang.
            yield return PermainanUji.Bingkai(120);
            float geser = 0f;
            foreach (var isi in r.Pasukan)
                if (isi.Wujud is Unit u && u.Hidup) geser = Mathf.Max(geser, Geo.JarakDatar(u.Posisi, isi.Tempat.Titik));
            Assert.Greater(geser, 4f, "penjaga bergerak membalas");

            // Penyerang pergi; alarm padam; semua pulang ke pos.
            D.Lepas(penyerang);
            yield return PermainanUji.Bingkai(Mathf.RoundToInt((PenjagaDaerah.LamaSiaga + 25f) * 60f));
            Assert.IsFalse(r.Siaga(D.Waktu));
            foreach (var isi in r.Pasukan)
                if (isi.Wujud is Unit u && u.Hidup)
                    Assert.Less(Geo.JarakDatar(u.Posisi, isi.Tempat.Titik), 3.5f, "penjaga " + u.Jenis + " kembali ke pos");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator UnitPemainMasukJarakPandangMenyiagakanDaerah()
        {
            yield return MulaiTenang();
            const string daerah = "kota_madiun";
            Assert.IsTrue(Penjaga.Aktifkan(daerah));
            var r = Penjaga.Rekam(daerah);
            yield return Tunggu(() => r.Status == StatusDaerah.Bangun, 60, "dibuat");
            Assert.IsFalse(r.Siaga(D.Waktu));
            var u = D.BuatUnit("warga", D.Pemain, r.Pusat + new Vector3(r.Jangkauan + 12f, 0f, 0f));
            yield return Tunggu(() => r.Siaga(D.Waktu), 90, "alarm jarak pandang");
            Assert.IsTrue(r.Siaga(D.Waktu));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator DaerahDirebutDibubarkanDanEntitasDibiarkan()
        {
            yield return MulaiTenang();
            Assert.IsTrue(Penjaga.Aktifkan("kota_blitar"));
            var r = Penjaga.Rekam("kota_blitar");
            yield return Tunggu(() => r.Status == StatusDaerah.Bangun, 60, "dibuat");
            int sebelum = Penghuni("kota_blitar", true) + Penghuni("kota_blitar", false);
            Assert.Greater(sebelum, 0);
            Assert.IsTrue(D.Wilayah.Rebut("kota_blitar"));
            Assert.IsTrue(r.Bubar, "direbut = dibubarkan");
            Penjaga.Redam("kota_blitar");   // tidak berefek
            Assert.AreEqual(sebelum, Penghuni("kota_blitar", true) + Penghuni("kota_blitar", false));
            Assert.IsFalse(Penjaga.Aktifkan("kota_blitar"));
            Assert.AreEqual(0, Penjaga.JumlahAktif, "daerah bubar tidak dihitung aktif");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator BalaiBosDiTandaiDaerahMojokerto()
        {
            yield return MulaiTenang();
            Assert.IsTrue(Penjaga.Aktifkan("mojokerto"));
            var r = Penjaga.Rekam("mojokerto");
            yield return Tunggu(() => r.Status == StatusDaerah.Bangun, 120, "bos dibuat");
            var balai = Penjaga.Balai("mojokerto");
            Assert.IsNotNull(balai);
            Assert.AreEqual("mojokerto", balai.Daerah);
            int gajah = 0;
            foreach (var u in D.DaftarUnit) if (u.Jenis == "gajah_mada" && u.Daerah == "mojokerto") gajah++;
            Assert.AreEqual(1, gajah, "garnisun bos: Gajah Mada");
            Assert.IsTrue(balai.Kebal, "segel bos dipasang paket kepemilikan (PemantauBalai) saat daerah bangun, dan belum terbuka");
        }
    }
}

