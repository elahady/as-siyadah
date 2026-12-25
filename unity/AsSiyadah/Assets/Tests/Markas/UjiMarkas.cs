using System;
using System.Collections;
using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kontrak;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using ModulMarkas = AsSiyadah.Markas.Markas;
using TugasBangun = AsSiyadah.Markas.TugasBangun;
using TugasNaik = AsSiyadah.Markas.TugasNaik;

namespace AsSiyadah.Tests
{
    /// <summary>
    /// Uji markas dan tembok (tahap 3 dan 7), padanan uji/uji_markas.gd. Pertempuran penuh lewat PermainanUji
    /// (balai kota, 5 warga tiap pihak, dan hanya modul markas; lihat Mulai).
    /// Waktu: 1 bingkai = 1/60 detik permainan (captureFramerate = 60), jadi "detik" di bawah = detik permainan.
    /// </summary>
    public class UjiMarkas
    {
        private PermainanUji _p;
        private ModulMarkas _markas;

        private sealed class TugasDiam : Tugas
        {
            public override bool Jalankan(Unit unit, float delta) => true;
        }

        [TearDown]
        public void Bersihkan()
        {
            _p?.Selesai();
            _p = null;
        }

        private Dunia Dunia => _p.Dunia;

        /// <summary>
        /// Pertempuran dengan HANYA modul markas (padanan uji Godot yang ditulis saat markas satu-satunya modul): balai kota,
        /// lima warga tiap pihak, lalu modul markas. Modul lain (ekonomi menugasi warga menganggur mengumpulkan bahan, tempur
        /// menangani klik kanan ke musuh dan menambah tombol "Serang Jalan", peradaban menambah tombol riset dan rudal di balai kota)
        /// sengaja tidak dipasang: mereka sah menambah perilaku, tetapi uji ini mengukur markas sendiri. Pola sama dengan
        /// HarnaPertempuran.IsiPertempuran("markas"). Perilaku gabungan diuji di UjiGabungan dan uji modul masing-masing.
        /// </summary>
        private IEnumerator Mulai()
        {
            _p = PermainanUji.Mulai(modeUji: true);
            yield return null;
            foreach (var u in Dunia.DaftarUnit) u.Kena(99999f);   // 20 prajurit mode uji dibuang
            yield return null;
            Dunia.BuatBangunan("balai_kota", Dunia.Pemain, new Vector3(0, 0, 36));
            Dunia.BuatBangunan("balai_kota", Dunia.Musuh, new Vector3(0, 0, -38));
            Dunia.Peta.PanggangSekarang();
            for (int i = 0; i < 5; i++)
            {
                Dunia.BuatUnit("warga", Dunia.Pemain, new Vector3(i * 1.6f - 3.2f, 0, 30));
                Dunia.BuatUnit("warga", Dunia.Musuh, new Vector3(i * 1.6f - 3.2f, 0, -32));
            }
            PenemuModul.PasangSemua(Dunia, _p.Utama.UiAkar, _p.Utama.transform, t => t.Nama == "markas");
            _markas = Dunia.AmbilModul("markas") as ModulMarkas;
            Assert.IsNotNull(_markas, "modul markas dimuat");
            yield return PermainanUji.Bingkai(10);
        }

        private List<Unit> Warga(Tim tim)
        {
            var hasil = new List<Unit>();
            foreach (var u in Dunia.DaftarUnit)
                if (u.Tim == tim && u.Jenis == "warga") hasil.Add(u);
            return hasil;
        }

        private Bangunan Cari(string jenis, Tim tim)
        {
            foreach (var b in Dunia.DaftarBangunan)
                if (b.Jenis == jenis && b.Tim == tim) return b;
            return null;
        }

        private static IEnumerator Sampai(Func<bool> syarat, int detik)
        {
            for (int i = 0; i < detik * 60; i++)
            {
                if (syarat()) yield break;
                yield return null;
            }
        }

        private bool Ditangani(List<Unit> pilih, Vector3 titik)
        {
            foreach (var p in Dunia.PenanganPerintah)
                if (p(pilih, titik)) return true;
            return false;
        }

        // ------------------------------------------------------------------ kontrak dan fungsi murni

        [UnityTest]
        public IEnumerator ModulMarkasDitemukanUrutan20DanMemenuhiKontrak()
        {
            yield return Mulai();
            Assert.IsInstanceOf<IMarkas>(Dunia.AmbilModul("markas"));
            Assert.AreSame(_markas, Dunia.AmbilModul<ModulMarkas>());
            bool ada = false;
            foreach (var t in PenemuModul.Temukan())
                if (t.Nama == "markas") { ada = true; Assert.AreEqual(20, t.Urutan); }
            Assert.IsTrue(ada, "tertera di penemu modul");
        }

        [UnityTest]
        public IEnumerator TempelSnapKePetakSepertiGodot()
        {
            yield return Mulai();
            Assert.AreEqual(new Vector3(4, 0, 1), _markas.Tempel("rumah", new Vector3(3.5f, 0, 0.6f)));
            Assert.AreEqual(new Vector3(3, 0, -2), _markas.Tempel("rumah", new Vector3(2.5f, 0, -1.6f)));
            Assert.AreEqual(new Vector3(4, 0, 0), _markas.Tempel("tembok", new Vector3(3.1f, 0, 0.9f)));
            Assert.AreEqual(new Vector3(-2, 0, 2), _markas.Tempel("tembok", new Vector3(-1.2f, 0, 1.1f)));
        }

        [UnityTest]
        public IEnumerator PetakTembokRapatTanpaCelah()
        {
            yield return Mulai();
            var miring = _markas.PetakTembok(Vector3.zero, new Vector3(8, 0, 6));
            Assert.AreEqual(8, miring.Count, "tembok miring 8 ruas");
            for (int i = 1; i < miring.Count; i++)
                Assert.AreEqual(2f, Vector3.Distance(miring[i], miring[i - 1]), 1e-4f, "ruas " + i + " bersisian");
            Assert.AreEqual(Vector3.zero, miring[0]);
            Assert.AreEqual(new Vector3(8, 0, 6), miring[miring.Count - 1]);

            var datar = _markas.PetakTembok(new Vector3(-8, 0, 20), new Vector3(8, 0, 20));
            Assert.AreEqual(9, datar.Count);
            var tegak = _markas.PetakTembok(new Vector3(4, 0, 10), new Vector3(4, 0, -2));
            Assert.AreEqual(7, tegak.Count, "tarikan mundur ke z negatif");
            Assert.AreEqual(new Vector3(4, 0, -2), tegak[tegak.Count - 1]);
            Assert.AreEqual(1, _markas.PetakTembok(new Vector3(5, 0, 5), new Vector3(5.2f, 0, 5.3f)).Count, "satu petak");
        }

        [UnityTest]
        public IEnumerator BiayaBangunanMengalikanPengubahDanMembulatkanSepertiGodot()
        {
            yield return Mulai();
            var tim = Dunia.Pemain;
            Assert.AreEqual(150, _markas.BiayaBangunan(tim, "barak")["kayu"]);
            tim.Pengubah["biaya_bangunan"] = 0.85f;   // Pelabuhan Industri
            Assert.AreEqual(128, _markas.BiayaBangunan(tim, "barak")["kayu"], "150 x 0,85 = 127,5 -> 128 (setengah menjauhi nol, roundi Godot)");
            Assert.AreEqual(43, _markas.BiayaBangunan(tim, "rumah")["kayu"], "50 x 0,85 = 42,5 -> 43");
            Assert.AreEqual(17, _markas.BiayaBangunan(tim, "tembok")["batu"]);
            tim.Pengubah.Remove("biaya_bangunan");
            Assert.AreEqual(100, _markas.BiayaLatih(tim, "tank")["minyak"]);
            tim.Pengubah["biaya_minyak"] = 0.5f;
            Assert.AreEqual(50, _markas.BiayaLatih(tim, "tank")["minyak"], "pengubah biaya_minyak");
            Assert.AreEqual(150, _markas.BiayaLatih(tim, "tank")["emas"], "emas tidak terpengaruh");
            tim.Pengubah.Remove("biaya_minyak");
        }

        [UnityTest]
        public IEnumerator TempatBolehMenolakBatuLuarPetaTumpangTindihSumberDanMusuh()
        {
            yield return Mulai();
            var tim = Dunia.Pemain;
            Assert.IsTrue(_markas.TempatBoleh(tim, "rumah", new Vector3(14, 0, 32)));
            Assert.IsFalse(_markas.TempatBoleh(tim, "rumah", new Vector3(-12, 0, -24)), "di atas batu");
            Assert.IsFalse(_markas.TempatBoleh(tim, "rumah", new Vector3(60, 0, 0)), "luar peta");
            Assert.IsFalse(_markas.TempatBoleh(tim, "rumah", new Vector3(49.5f, 0, 0)), "alas menyentuh luar peta");
            Assert.IsTrue(_markas.TempatBoleh(tim, "rumah", new Vector3(48, 0, 0)), "tepat di dalam batas");
            Assert.IsFalse(_markas.TempatBoleh(tim, "rumah", new Vector3(0, 0, 36)), "di atas balai kota");
            var sumber = Dunia.BuatSumber("kayu", new Vector3(20, 0, 30), 100);
            Assert.IsFalse(_markas.TempatBoleh(tim, "rumah", new Vector3(21, 0, 30)), "terlalu dekat sumber bahan");
            Assert.IsTrue(_markas.TempatBoleh(tim, "rumah", new Vector3(26, 0, 30)));
            // Unit musuh di dalam alas menghalangi; unit sendiri tidak.
            var musuh = Dunia.BuatUnit("prajurit", Dunia.Musuh, new Vector3(-20, 0, 30));
            var kawan = Dunia.BuatUnit("prajurit", tim, new Vector3(-26, 0, 30));
            var pm = musuh.transform.position;
            var pk = kawan.transform.position;
            Assert.IsFalse(_markas.TempatBoleh(tim, "rumah", pm), "unit musuh di alas");
            Assert.IsTrue(_markas.TempatBoleh(tim, "rumah", pk), "unit sendiri tidak menghalangi");
            Assert.IsTrue(_markas.TempatBoleh(Dunia.Musuh, "rumah", pm), "bagi musuh itu unit sendiri");
        }

        // ------------------------------------------------------------------ satu zaman: prasyarat dan bangunan khas

        [UnityTest]
        public IEnumerator SemuaBangunanBiasaTerbukaSejakAwalBengkelDanMenaraButuhBarakRampung()
        {
            yield return Mulai();
            var tim = Dunia.Pemain;
            var warga = Warga(tim);
            foreach (var bahan in Data.Bahan) tim.Stok[bahan] = 9000;
            // Tanpa barak: bengkel dan menara ditolak dengan alasan, tidak ada biaya terpungut.
            Assert.AreEqual("Perlu Barak", AturanBangun.Alasan(Dunia, tim, "bengkel"));
            Assert.AreEqual("Perlu Barak", AturanBangun.Alasan(Dunia, tim, "menara"));
            int batu = tim.Stok["batu"];
            Assert.IsNull(_markas.Dirikan(tim, "bengkel", new Vector3(20, 0, 40), warga));
            Assert.IsNull(_markas.Dirikan(tim, "menara", new Vector3(-20, 0, 40), warga));
            Assert.AreEqual(batu, tim.Stok["batu"]);
            // Barak masih kerangka: belum cukup.
            var barak = _markas.Dirikan(tim, "barak", new Vector3(14, 0, 28), warga);
            Assert.IsNotNull(barak);
            Assert.IsNull(_markas.Dirikan(tim, "bengkel", new Vector3(20, 0, 40), warga), "barak belum rampung");
            barak.Bangun(1f);
            var bengkel = _markas.Dirikan(tim, "bengkel", new Vector3(20, 0, 40), warga);
            Assert.IsNotNull(bengkel, "barak rampung: bengkel boleh dari zaman satu-satunya");
            Assert.IsNotNull(_markas.Dirikan(tim, "menara", new Vector3(-20, 0, 40), warga));
            // Semua jenis pasukan non-pahlawan terbuka sejak awal di bangunan asalnya; pembatasnya bahan.
            bengkel.Bangun(1f);
            foreach (var kv in Data.Unit)
            {
                if (kv.Value.Pahlawan) continue;
                var asal = Cari(kv.Value.Asal, tim);
                tim.Pop = 0;
                Assert.IsTrue(_markas.Latih(asal, kv.Key), kv.Key + " dapat dilatih sejak awal di " + kv.Value.Asal);
            }
            // Pembatas bahan: tanpa minyak tank ditolak, meriam (kayu dan emas) tetap jalan.
            tim.Stok["minyak"] = 0;
            tim.Stok["kayu"] = 9000;
            tim.Stok["emas"] = 9000;
            Assert.IsFalse(_markas.Latih(bengkel, "tank"), "tank butuh minyak");
            Assert.IsTrue(_markas.Latih(bengkel, "meriam"), "meriam tidak butuh minyak");
            Assert.IsFalse(_markas.Latih(Cari("barak", tim), "tank"), "tank hanya dari bengkel");
        }

        /// <summary>Petak kosong pertama (menurut markas) di separuh peta milik tim itu, mencari dari tengah ke tepi.</summary>
        private Vector3? TempatKosong(Tim tim, string jenis)
        {
            float tanda = tim == Dunia.Pemain ? 1f : -1f;
            for (float z = 14f; z <= 44f; z += 2f)
                for (float x = -40f; x <= 40f; x += 2f)
                    if (_markas.TempatBoleh(tim, jenis, new Vector3(x, 0f, tanda * z))) return new Vector3(x, 0f, tanda * z);
            return null;
        }

        [UnityTest]
        public IEnumerator BangunanKhasSatuPerTimLewatMarkasDanBayarSekali()
        {
            yield return Mulai();
            var tim = Dunia.Pemain;
            var lawan = Dunia.Musuh;
            var warga = Warga(tim);
            foreach (var bahan in Data.Bahan) { tim.Stok[bahan] = 9000; lawan.Stok[bahan] = 9000; }
            for (int i = 0; i < Data.DaftarLandmark.Count; i++)
            {
                string jenis = Data.DaftarLandmark[i];
                int pangan = tim.Stok["pangan"];
                var lokasi = TempatKosong(tim, jenis);
                Assert.IsTrue(lokasi.HasValue, "ada tempat kosong untuk " + jenis);
                var b = _markas.Dirikan(tim, jenis, lokasi.Value, warga);
                Assert.IsNotNull(b, jenis + " dapat didirikan sejak awal");
                Assert.AreEqual(Data.Bangunan[jenis].Biaya["pangan"], pangan - tim.Stok["pangan"], jenis + " dibayar sekali");
                int sesudah = tim.Stok["pangan"];
                Assert.IsNull(_markas.Dirikan(tim, jenis, lokasi.Value + new Vector3(0, 0, -14), warga), "satu " + jenis + " per tim (yang dibangun ikut dihitung)");
                Assert.AreEqual("Sudah dimiliki", AturanBangun.Alasan(Dunia, tim, jenis));
                Assert.AreEqual(sesudah, tim.Stok["pangan"], "yang ditolak tidak memungut biaya");
            }
            // Tim lawan punya jatah sendiri.
            var tempatLawan = TempatKosong(lawan, "alun_alun");
            Assert.IsTrue(tempatLawan.HasValue);
            Assert.IsNotNull(_markas.Dirikan(lawan, "alun_alun", tempatLawan.Value, Warga(lawan)), "tiap tim punya jatah satu per jenis");
            // Runtuh: boleh didirikan lagi.
            var alun = Cari("alun_alun", tim);
            alun.Kena(1e9f);
            yield return null;
            Assert.AreEqual("", AturanBangun.Alasan(Dunia, tim, "alun_alun"));
        }

        [UnityTest]
        public IEnumerator MenuBangunMemuatKelompokBangunanKhasDanMenandaiYangSudahDimiliki()
        {
            yield return Mulai();
            var tim = Dunia.Pemain;
            foreach (var bahan in Data.Bahan) tim.Stok[bahan] = 9000;
            var hasil = new List<Aksi>();
            foreach (var pa in Dunia.PenyediaAksi) pa(new List<Entitas> { Warga(tim)[0] }, hasil);
            var khas = hasil.FindAll(a => a.Kelompok == "Bangunan khas");
            Assert.AreEqual(Data.DaftarLandmark.Count, khas.Count, "satu tombol per bangunan khas");
            Assert.IsTrue(khas.TrueForAll(a => a.Aktif), "bahan cukup: semua aktif");
            StringAssert.Contains("Padepokan", khas[1].Teks);
            Assert.AreEqual(0, hasil.FindAll(a => a.Kelompok == "").FindAll(a => a.Teks.Contains("Padepokan")).Count);
            // Dimiliki: tombolnya mati dengan alasan.
            Dunia.BuatBangunan("padepokan", tim, new Vector3(-20, 0, 24), false);
            hasil.Clear();
            foreach (var pa in Dunia.PenyediaAksi) pa(new List<Entitas> { Warga(tim)[0] }, hasil);
            var pad = hasil.Find(a => a.Teks.StartsWith("Padepokan"));
            Assert.IsFalse(pad.Aktif);
            Assert.AreEqual("Sudah dimiliki", pad.Info);
            // Mode taruh lewat tombol: pratinjau merah untuk yang sudah dimiliki tidak muncul karena tombolnya mati; yang lain hijau.
            var alun = hasil.Find(a => a.Teks.StartsWith("Alun-Alun"));
            Assert.IsTrue(alun.Aktif);
            alun.Panggil();
            Assert.AreEqual("alun_alun", _markas.ModeTaruh);
        }

        // ------------------------------------------------------------------ mendirikan bangunan

        [UnityTest, Timeout(900000)]
        public IEnumerator DirikanBayarTolakDanSelesaiDibangunWarga()
        {
            yield return Mulai();
            var tim = Dunia.Pemain;
            var warga = Warga(tim);
            tim.Stok["kayu"] = 1000;
            tim.Stok["batu"] = 1000;
            int kayu = tim.Stok["kayu"];
            int batas = tim.PopBatas;
            var rumah = _markas.Dirikan(tim, "rumah", new Vector3(14, 0, 32), warga);
            Assert.IsNotNull(rumah);
            Assert.IsFalse(rumah.Selesai(), "rumah diletakkan, belum jadi");
            Assert.AreEqual(50, kayu - tim.Stok["kayu"], "biaya rumah 50 kayu dibayar");
            Assert.IsNull(_markas.Dirikan(tim, "rumah", new Vector3(15, 0, 32), warga), "tumpang tindih ditolak");
            Assert.IsNull(_markas.Dirikan(tim, "rumah", new Vector3(-12, 0, -24), warga), "di atas batu ditolak");
            Assert.IsNull(_markas.Dirikan(tim, "rumah", new Vector3(60, 0, 0), warga), "luar peta ditolak");
            Assert.IsNull(_markas.Dirikan(tim, "bengkel", new Vector3(20, 0, 40), warga), "bengkel butuh barak yang sudah rampung");
            Assert.AreEqual(50, kayu - tim.Stok["kayu"], "yang ditolak tidak memungut biaya");
            yield return Sampai(() => rumah.Selesai(), 30);
            Assert.IsTrue(rumah.Selesai(), "warga menyelesaikan rumah");
            Assert.AreEqual(batas + 10, tim.PopBatas, "batas penduduk bertambah");

            // Perbaikan lewat klik kanan.
            rumah.Kena(100);
            float luka = rumah.Hp;
            var pekerja = new List<Unit> { warga[0] };
            Assert.IsTrue(Ditangani(pekerja, rumah.transform.position), "klik kanan bangunan rusak ditangani");
            yield return Sampai(() => rumah.Hp >= rumah.HpMaks, 30);
            Assert.Greater(rumah.Hp, luka);
            Assert.GreaterOrEqual(rumah.Hp, rumah.HpMaks, "diperbaiki sampai penuh");
            Assert.IsFalse(Ditangani(pekerja, rumah.transform.position), "sudah sehat: klik kanan tidak lagi ditangani");

            // Pengubah biaya bangunan.
            tim.Pengubah["biaya_bangunan"] = 0.8f;
            kayu = tim.Stok["kayu"];
            var rumah2 = _markas.Dirikan(tim, "rumah", new Vector3(-14, 0, 32), new List<Unit>());
            Assert.IsNotNull(rumah2);
            Assert.AreEqual(40, kayu - tim.Stok["kayu"], "pengubah biaya_bangunan dipakai");
            tim.Pengubah.Remove("biaya_bangunan");

            // Komputer memakai jalur yang sama.
            var lawan = Dunia.Musuh;
            lawan.Stok["kayu"] = 500;
            var barak = _markas.Dirikan(lawan, "barak", new Vector3(14, 0, -36), Warga(lawan));
            Assert.IsNotNull(barak, "komputer bisa mendirikan barak");
            yield return Sampai(() => barak.Selesai(), 45);
            Assert.IsTrue(barak.Selesai(), "warga komputer menyelesaikan barak");
        }

        [UnityTest]
        public IEnumerator PekerjaHanyaWargaSendiri()
        {
            yield return Mulai();
            var tim = Dunia.Pemain;
            var prajurit = Dunia.BuatUnit("prajurit", tim, new Vector3(5, 0, 28));
            var wargaMusuh = Warga(Dunia.Musuh);
            var wargaSendiri = Warga(tim);
            var campur = new List<Unit>(wargaMusuh) { prajurit, wargaSendiri[0] };
            var rumah = _markas.Dirikan(tim, "rumah", new Vector3(14, 0, 32), campur);
            Assert.IsNotNull(rumah);
            Assert.IsInstanceOf<TugasBangun>(wargaSendiri[0].Tugas);
            Assert.IsNull(prajurit.Tugas, "prajurit tidak membangun");
            foreach (var w in wargaMusuh) Assert.IsNull(w.Tugas, "warga tim lain tidak ikut");
            Assert.IsTrue(TugasBangun.Membangun(wargaSendiri[0]));
            Assert.IsFalse(TugasBangun.Membangun(prajurit));
            Assert.IsNotNull(_markas.Dirikan(tim, "rumah", new Vector3(20, 0, 32), null), "tanpa pekerja pun bangunan ditaruh");
        }

        [UnityTest]
        public IEnumerator UnitSendiriDiAtasAlasBaruDisuruhKeluar()
        {
            yield return Mulai();
            var tim = Dunia.Pemain;
            var w = Dunia.BuatUnit("prajurit", tim, new Vector3(20, 0, 30));
            yield return PermainanUji.Bingkai(3);
            var rumah = _markas.Dirikan(tim, "rumah", new Vector3(20, 0, 30), new List<Unit>());
            Assert.IsNotNull(rumah);
            var alas = rumah.Alas();
            yield return Sampai(() => !alas.Contains(Geo.Xz(w.transform.position)) && !w.Berjalan, 8);
            Assert.IsFalse(alas.Contains(Geo.Xz(w.transform.position)), "unit yang tertimpa alas keluar sendiri");
        }

        // ------------------------------------------------------------------ melatih unit

        [UnityTest, Timeout(900000)]
        public IEnumerator LatihAntreanBiayaWaktuDanBatas()
        {
            yield return Mulai();
            var tim = Dunia.Pemain;
            var balai = Cari("balai_kota", tim);
            IMarkas km = _markas;
            tim.Stok["pangan"] = 5000;
            int awal = Warga(tim).Count;
            int pangan = tim.Stok["pangan"];
            Assert.IsFalse(km.Latih(balai, "prajurit"), "prajurit tidak bisa dilatih di balai kota");
            Assert.IsTrue(km.Latih(balai, "warga"), "warga masuk antrean");
            Assert.IsTrue(km.AdaAntrean(balai));
            Assert.AreEqual(50, pangan - tim.Stok["pangan"], "biaya warga dibayar");
            tim.Pengubah.Remove("latih");
            km.Latih(balai, "warga");
            km.BatalLatih(balai);
            Assert.AreEqual(1, _markas.Antrean(balai).Count);
            Assert.AreEqual(50, pangan - tim.Stok["pangan"], "batal mengembalikan biaya");
            yield return PermainanUji.Bingkai(60 * 10);
            Assert.AreEqual(awal, Warga(tim).Count, "belum keluar sebelum 12 detik");
            yield return PermainanUji.Bingkai(60 * 3);
            Assert.AreEqual(awal + 1, Warga(tim).Count, "warga keluar setelah 12 detik");
            Assert.IsFalse(km.AdaAntrean(balai), "antrean kosong lagi");
            var semua = Warga(tim);
            var baru = semua[semua.Count - 1];
            Assert.IsFalse(balai.Alas().Contains(Geo.Xz(baru.transform.position)), "keluar di luar bangunan");

            tim.Pengubah["latih"] = 2.0f;
            km.Latih(balai, "warga");
            yield return PermainanUji.Bingkai(60 * 7);
            Assert.AreEqual(awal + 2, Warga(tim).Count, "pengubah latih mempercepat (2x)");
            tim.Pengubah.Remove("latih");

            int batas = tim.PopBatas;
            tim.PopBatas = tim.Pop + 2;
            Assert.IsTrue(km.Latih(balai, "warga") && km.Latih(balai, "warga"), "dua pesanan muat");
            Assert.AreEqual(2, km.PopAntrean(tim));
            Assert.IsFalse(km.Latih(balai, "warga"), "antrean ikut dihitung dalam batas penduduk");
            km.BatalLatih(balai);
            km.BatalLatih(balai);
            Assert.AreEqual(0, km.PopAntrean(tim));
            tim.PopBatas = batas;
        }

        [UnityTest]
        public IEnumerator LatihDitolakBilaSyaratTakTerpenuhi()
        {
            yield return Mulai();
            var tim = Dunia.Pemain;
            var balai = Cari("balai_kota", tim);
            tim.Stok["pangan"] = 5000;
            tim.PopBatas = 100;
            for (int i = 0; i < ModulMarkas.AntreanMaks; i++) Assert.IsTrue(_markas.Latih(balai, "warga"), "pesanan " + i);
            Assert.IsFalse(_markas.Latih(balai, "warga"), "antrean maksimum 10");
            // Tidak cukup bahan.
            var barak = Dunia.BuatBangunan("barak", tim, new Vector3(14, 0, 30), true);
            tim.Stok["pangan"] = 0;
            tim.Stok["emas"] = 0;
            Assert.IsFalse(_markas.Latih(barak, "prajurit"), "bahan kurang");
            tim.Stok["pangan"] = 500;
            tim.Stok["emas"] = 500;
            Assert.IsTrue(_markas.Latih(barak, "prajurit"));
            Assert.IsTrue(_markas.Latih(barak, "penembak"), "penembak terbuka sejak awal (satu zaman)");
            // Bangunan yang belum selesai tidak melatih.
            var belum = Dunia.BuatBangunan("barak", tim, new Vector3(-14, 0, 30), false);
            Assert.IsFalse(_markas.Latih(belum, "prajurit"), "belum selesai");
            Assert.IsFalse(_markas.Latih(null, "prajurit"));
        }

        [UnityTest]
        public IEnumerator BangunanHancurMengembalikanBiayaAntrean()
        {
            yield return Mulai();
            var lawan = Dunia.Musuh;
            var barak = Dunia.BuatBangunan("barak", lawan, new Vector3(14, 0, -36), true);
            lawan.Stok["pangan"] = 500;
            lawan.Stok["kayu"] = 500;
            lawan.Stok["emas"] = 500;
            Assert.IsTrue(_markas.Latih(barak, "prajurit"), "komputer melatih prajurit");
            int panganLawan = lawan.Stok["pangan"];
            barak.Kena(100000);
            Assert.AreEqual(panganLawan + 60, lawan.Stok["pangan"], "barak hancur: biaya antrean kembali");
            Assert.AreEqual(500, lawan.Stok["emas"], "emas 20 juga kembali");
            Assert.IsFalse(_markas.AdaAntrean(barak));
            yield return null;
        }

        [UnityTest]
        public IEnumerator PesananTertundaBilaPendudukPenuhLaluKeluarSetelahAdaTempat()
        {
            yield return Mulai();
            var tim = Dunia.Pemain;
            var balai = Cari("balai_kota", tim);
            tim.Stok["pangan"] = 5000;
            int awal = Warga(tim).Count;
            Assert.IsTrue(_markas.Latih(balai, "warga"));
            tim.PopBatas = tim.Pop;        // sesudah dipesan: batas turun (rumah hancur)
            yield return PermainanUji.Bingkai(60 * 14);
            Assert.AreEqual(awal, Warga(tim).Count, "penuh: unit menunggu tempat");
            Assert.IsTrue(_markas.AdaAntrean(balai));
            Assert.AreEqual(1f, _markas.Antrean(balai)[0].Maju, 1e-4f, "kemajuan tertahan di 100%");
            tim.PopBatas = tim.Pop + 1;
            yield return PermainanUji.Bingkai(5);
            Assert.AreEqual(awal + 1, Warga(tim).Count, "ada tempat: unit keluar");
        }

        // ------------------------------------------------------------------ tembok dan penembak

        [UnityTest, Timeout(900000)]
        public IEnumerator TembokMemanjangPenembakNaikJangkauanLukaJatuh()
        {
            yield return Mulai();
            var tim = Dunia.Pemain;
            tim.Stok["batu"] = 1000;
            int batu = tim.Stok["batu"];
            var warga = Warga(tim);
            IMarkas km = _markas;
            var tembok = new List<Bangunan>(km.DirikanTembok(tim, new Vector3(-8, 0, 20), new Vector3(8, 0, 20), warga));
            Assert.AreEqual(9, tembok.Count, "tembok 9 ruas");
            Assert.AreEqual(180, batu - tim.Stok["batu"], "180 batu");
            yield return Sampai(() => tembok.TrueForAll(b => b.Selesai()), 90);
            Assert.IsTrue(tembok.TrueForAll(b => b.Selesai()), "warga menyelesaikan seluruh tembok");

            var penembak = Dunia.BuatUnit("penembak", tim, new Vector3(0, 0, 25));
            var prajurit = Dunia.BuatUnit("prajurit", tim, new Vector3(3, 0, 25));
            var ruas = tembok[4];
            Assert.IsFalse(_markas.Naik(prajurit, ruas), "prajurit tidak bisa naik");
            var pilih = new List<Unit> { penembak };
            Assert.IsTrue(Ditangani(pilih, ruas.transform.position), "klik kanan tembok dengan penembak ditangani");
            yield return Sampai(() => penembak.DiAtas != null, 15);
            Assert.AreSame(ruas, penembak.DiAtas);
            Assert.AreEqual(Unit.TinggiTembok, penembak.transform.position.y, 1e-4f, "penembak di atas tembok");
            Assert.AreSame(penembak, _markas.Penghuni(ruas));
            yield return PermainanUji.Bingkai(120);
            Assert.AreSame(ruas, penembak.DiAtas, "tetap di atas");
            Assert.AreEqual(Unit.TinggiTembok, penembak.transform.position.y, 1e-4f);
            Assert.Greater(penembak.Jangkauan(), Data.Unit["penembak"].Jangkauan, "jangkauan bertambah");
            Assert.AreEqual(Data.Unit["penembak"].Jangkauan + 4f, penembak.Jangkauan(), 1e-4f);
            float hp = penembak.Hp;
            penembak.Kena(10);
            Assert.AreEqual(5f, hp - penembak.Hp, 1e-4f, "luka berkurang separuh");

            var penembak2 = Dunia.BuatUnit("penembak", tim, new Vector3(0, 0, 25));
            Assert.IsFalse(_markas.Naik(penembak2, ruas), "satu ruas satu penembak");

            penembak.BeriTugas(new TugasDiam());
            penembak.PerintahJalan(new Vector3(0, 0, 30));
            Assert.AreSame(ruas, penembak.DiAtas, "tugas lain tidak menariknya turun");
            penembak.BeriTugas(null);
            penembak.PerintahJalan(new Vector3(0, 0, 30));
            Assert.IsNull(penembak.DiAtas);
            Assert.AreEqual(0f, penembak.transform.position.y, 1e-4f, "perintah jalan: turun");
            Assert.Greater(penembak.transform.position.z, 20.5f, "turun di sisi tempat naik");
            yield return Sampai(() => !penembak.Berjalan, 15);
            Assert.Less(Vector3.Distance(penembak.transform.position, new Vector3(0, 0, 30)), 2f, "berjalan sesudah turun");

            _markas.Naik(penembak, ruas);
            yield return Sampai(() => penembak.DiAtas != null, 15);
            Assert.IsNotNull(penembak.DiAtas);
            hp = penembak.Hp;
            ruas.Kena(100000);
            Assert.IsTrue(penembak.Hidup && penembak.DiAtas == null && Mathf.Approximately(penembak.transform.position.y, 0f), "tembok runtuh: jatuh");
            Assert.AreEqual(hp - penembak.HpMaks * 0.25f, penembak.Hp, 1e-3f, "jatuh melukai 25% HP maks");
            yield return PermainanUji.Bingkai(10);

            _markas.Naik(penembak, tembok[2]);
            yield return Sampai(() => penembak.DiAtas != null, 15);
            int pop = tim.Pop;
            penembak.Kena(100000);
            yield return PermainanUji.Bingkai(5);
            Assert.AreEqual(pop - 1, tim.Pop, "mati di atas tembok aman");
            Assert.IsNull(_markas.Penghuni(tembok[2]));
        }

        [UnityTest]
        public IEnumerator KlikKananTembokMemilihRuasKosongTerdekatDanPenembakKeduaBerpindahRuas()
        {
            yield return Mulai();
            var tim = Dunia.Pemain;
            var tembok = new List<Bangunan>();
            foreach (var x in new[] { -2f, 0f, 2f })
            {
                var b = Dunia.BuatBangunan("tembok", tim, new Vector3(x, 0, 20), true);
                tembok.Add(b);
            }
            yield return PermainanUji.Bingkai(3);
            var a = Dunia.BuatUnit("penembak", tim, new Vector3(0, 0, 23));
            var b2 = Dunia.BuatUnit("penembak", tim, new Vector3(1, 0, 23));
            Assert.IsTrue(Ditangani(new List<Unit> { a }, tembok[1].transform.position));
            Assert.IsInstanceOf<TugasNaik>(a.Tugas);
            Assert.AreSame(tembok[1], ((TugasNaik)a.Tugas).Sasaran);
            // Penembak kedua mengklik ruas yang sama: ruas itu sudah dituju, jadi dipilih ruas kosong lain.
            Assert.IsTrue(Ditangani(new List<Unit> { b2 }, tembok[1].transform.position));
            var sasaranB = ((TugasNaik)b2.Tugas).Sasaran;
            Assert.AreNotSame(tembok[1], sasaranB, "ruas yang sudah dituju dilewati");
            yield return Sampai(() => a.DiAtas != null && b2.DiAtas != null, 15);
            Assert.AreSame(tembok[1], a.DiAtas);
            Assert.AreSame(sasaranB, b2.DiAtas);
            // Penembak yang sudah di ruas itu: klik kanan di ruasnya ditangani tanpa berbuat apa-apa.
            Assert.IsTrue(Ditangani(new List<Unit> { a }, tembok[1].transform.position));
            Assert.AreSame(tembok[1], a.DiAtas);
        }

        [UnityTest]
        public IEnumerator KlikKananDiTanahKosongTidakDitanganiMarkas()
        {
            yield return Mulai();
            var w = Warga(Dunia.Pemain);
            Assert.IsFalse(Ditangani(w, new Vector3(30, 0, 5)), "tanah kosong: jalan biasa oleh Pilihan");
            // Bangunan musuh bukan urusan markas.
            Assert.IsFalse(Ditangani(w, new Vector3(0, 0, -38)), "bangunan musuh tidak ditangani");
            // Bangunan sehat sendiri + warga: tidak ada yang perlu dikerjakan.
            Assert.IsFalse(Ditangani(w, new Vector3(0, 0, 36)), "balai kota sehat tidak perlu dikerjakan");
            yield return null;
        }

        [UnityTest]
        public IEnumerator CampuranKlikKananYangLainBerjalanKeTitik()
        {
            yield return Mulai();
            var tim = Dunia.Pemain;
            var rumah = Dunia.BuatBangunan("rumah", tim, new Vector3(14, 0, 32), false);
            var warga = Warga(tim)[0];
            var prajurit = Dunia.BuatUnit("prajurit", tim, new Vector3(6, 0, 28));
            Assert.IsTrue(Ditangani(new List<Unit> { warga, prajurit }, rumah.transform.position));
            Assert.IsInstanceOf<TugasBangun>(warga.Tugas);
            Assert.IsTrue(prajurit.Berjalan, "unit lain ikut berjalan ke titik itu");
            Assert.IsNull(prajurit.Tugas);
        }

        // ------------------------------------------------------------------ tombol

        [UnityTest]
        public IEnumerator TombolDirikanUntukWargaDanLatihUntukBangunan()
        {
            yield return Mulai();
            var tim = Dunia.Pemain;
            var hasil = new List<Aksi>();
            var w = new List<Entitas> { Warga(tim)[0] };
            foreach (var pa in Dunia.PenyediaAksi) pa(w, hasil);
            var teks = new List<string>();
            foreach (var a in hasil) teks.Add(a.Teks);
            // Berurutan: balai_kota, rumah, barak, bengkel, tembok, menara, lalu kelompok "Bangunan khas" (enam landmark).
            Assert.AreEqual(12, hasil.Count, string.Join("|", teks));
            for (int i = 0; i < 12; i++)
                Assert.AreEqual(i >= 6 ? "Bangunan khas" : "", hasil[i].Kelompok, "kelompok tombol " + i);
            Assert.AreEqual("Alun-Alun Kadipaten\n400 pangan, 200 emas", hasil[6].Teks);
            Assert.IsFalse(hasil[6].Aktif, "bahan awal (200 pangan, 100 emas) belum cukup untuk Alun-Alun");
            Assert.AreEqual("Alun-Alun Kadipaten", hasil[6].Info.Substring(0, "Alun-Alun Kadipaten".Length), "info bangunan khas menyebut namanya");
            Assert.AreEqual("Balai Kota\n300 kayu, 200 batu", hasil[0].Teks);
            Assert.AreEqual("Rumah\n50 kayu", hasil[1].Teks);
            Assert.AreEqual("Tembok\n20 batu", hasil[4].Teks);
            Assert.IsTrue(hasil[1].Aktif, "rumah terjangkau");
            Assert.IsFalse(hasil[0].Aktif, "balai kota: batu 0");
            Assert.IsFalse(hasil[3].Aktif, "bengkel butuh barak yang sudah rampung");
            Assert.AreEqual("Perlu Barak", hasil[3].Info);
            Assert.AreEqual("Perlu Barak", hasil[5].Info, "menara juga butuh barak");
            Assert.AreEqual("Tarik untuk memanjangkan. Klik kanan: batal", hasil[4].Info);
            Assert.AreEqual("Klik kiri: taruh (Shift: taruh lagi). Klik kanan: batal", hasil[1].Info);

            hasil.Clear();
            var balai = Cari("balai_kota", tim);
            foreach (var pa in Dunia.PenyediaAksi) pa(new List<Entitas> { balai }, hasil);
            Assert.AreEqual(1, hasil.Count);
            Assert.AreEqual("Latih Warga\n50 pangan", hasil[0].Teks);
            Assert.IsTrue(hasil[0].Aktif);
            hasil[0].Panggil();
            Assert.IsTrue(_markas.AdaAntrean(balai), "tombol memasukkan ke antrean");
            hasil.Clear();
            foreach (var pa in Dunia.PenyediaAksi) pa(new List<Entitas> { balai }, hasil);
            Assert.AreEqual(2, hasil.Count);
            Assert.AreEqual("Batal (1 antre)\nWarga 0%", hasil[1].Teks);
            hasil[1].Panggil();
            Assert.IsFalse(_markas.AdaAntrean(balai));

            // Bangunan musuh dan unit non-warga tidak menghasilkan tombol.
            hasil.Clear();
            var balaiMusuh = Cari("balai_kota", Dunia.Musuh);
            var prajurit = Dunia.BuatUnit("prajurit", tim, new Vector3(6, 0, 28));
            foreach (var pa in Dunia.PenyediaAksi) pa(new List<Entitas> { balaiMusuh, prajurit }, hasil);
            Assert.AreEqual(0, hasil.Count);
        }

        [UnityTest]
        public IEnumerator TombolBangunanBelumJadiTombolTurunDanPendudukPenuh()
        {
            yield return Mulai();
            var tim = Dunia.Pemain;
            var rumah = Dunia.BuatBangunan("rumah", tim, new Vector3(14, 0, 32), false);
            rumah.Bangun(0.5f);
            var hasil = new List<Aksi>();
            foreach (var pa in Dunia.PenyediaAksi) pa(new List<Entitas> { rumah }, hasil);
            Assert.AreEqual(1, hasil.Count);
            Assert.AreEqual("Dibangun 50%", hasil[0].Teks);
            Assert.IsFalse(hasil[0].Aktif);

            var balai = Cari("balai_kota", tim);
            tim.Stok["pangan"] = 1000;
            tim.PopBatas = tim.Pop;
            hasil.Clear();
            foreach (var pa in Dunia.PenyediaAksi) pa(new List<Entitas> { balai }, hasil);
            Assert.IsFalse(hasil[0].Aktif);
            Assert.AreEqual("Penduduk penuh: dirikan rumah", hasil[0].Info);

            // Penembak di tembok: tombol Turun.
            var tembok = Dunia.BuatBangunan("tembok", tim, new Vector3(0, 0, 20), true);
            yield return PermainanUji.Bingkai(3);
            var penembak = Dunia.BuatUnit("penembak", tim, new Vector3(0, 0, 22.5f));
            Assert.IsTrue(_markas.Naik(penembak, tembok));
            yield return Sampai(() => penembak.DiAtas != null, 10);
            hasil.Clear();
            foreach (var pa in Dunia.PenyediaAksi) pa(new List<Entitas> { penembak }, hasil);
            Assert.AreEqual(1, hasil.Count);
            Assert.AreEqual("Turun", hasil[0].Teks);
            hasil[0].Panggil();
            Assert.IsNull(penembak.DiAtas);
            Assert.IsNull(penembak.Tugas);
        }

        [UnityTest]
        public IEnumerator PanelTombolBawahMenampilkanTombolDariMarkas()
        {
            yield return Mulai();
            var w = Warga(Dunia.Pemain)[0];
            Dunia.Pilihan.LepasSemua();
            w.Terpilih = true;
            _p.Utama.SegarkanPanel();
            yield return null;
            Assert.AreEqual(12, _p.Utama.PanelTombol.childCount, "dua belas tombol dirikan: enam biasa dan enam bangunan khas");
        }

        // ------------------------------------------------------------------ mode menaruh dan input

        private void SiapkanTaruh(Vector3 kamera)
        {
            _markas.PakaiTetikusFisik = false;
            var tim = Dunia.Pemain;
            Dunia.Pilihan.LepasSemua();
            var w = Warga(tim)[0];
            w.Terpilih = true;
            w.BeriTugas(null);
            w.Berhenti();
            _p.Kamera.transform.position = kamera;
        }

        private Vector2 Layar(Vector3 dunia)
        {
            var s = _p.Kamera.KeLayar(dunia);
            return new Vector2(s.x, s.y);
        }

        [UnityTest]
        public IEnumerator ModeTaruhPratinjauHijauMerahDanKlikKiriMenaruh()
        {
            yield return Mulai();
            SiapkanTaruh(new Vector3(-24, 0, 36));
            yield return PermainanUji.Bingkai(3);
            var tim = Dunia.Pemain;
            tim.Stok["kayu"] = 100;
            var w = Warga(tim)[0];
            int jumlah = Dunia.DaftarBangunan.Count;

            _markas.MulaiTaruh("rumah");
            Assert.AreEqual("rumah", _markas.ModeTaruh);
            Assert.IsFalse(Dunia.Pilihan.enabled, "pemilihan dimatikan selama mode");
            _markas.ArahkanTetikus(Layar(new Vector3(-24, 0, 32)));
            yield return null;
            Assert.AreEqual(1, _markas.JumlahKotakTampil, "satu kotak pratinjau");
            Assert.IsTrue(_markas.KotakHijau(0), "tanah kosong dan bahan cukup: hijau");

            _markas.ArahkanTetikus(Layar(new Vector3(-12, 0, -22)));   // di atas batu
            yield return null;
            Assert.IsFalse(_markas.KotakHijau(0), "di atas batu: merah");
            _markas.ArahkanTetikus(Layar(new Vector3(-24, 0, 32)));
            tim.Stok["kayu"] = 10;
            yield return null;
            Assert.IsFalse(_markas.KotakHijau(0), "bahan kurang: merah");
            tim.Stok["kayu"] = 100;

            // Menaruh di tempat terhalang: pesan, tetap di mode.
            var pesan = new List<string>();
            Dunia.Pesan += pesan.Add;
            _markas.KlikTaruh(new Vector3(-12, 0, -22), true, false);
            Assert.AreEqual("rumah", _markas.ModeTaruh, "gagal: tetap di mode");
            Assert.AreEqual("Tempat terhalang", pesan[pesan.Count - 1]);
            tim.Stok["kayu"] = 10;
            _markas.KlikTaruh(new Vector3(-24, 0, 32), true, false);
            Assert.AreEqual("Bahan tidak cukup", pesan[pesan.Count - 1]);
            tim.Stok["kayu"] = 100;
            Dunia.Pesan -= pesan.Add;

            _markas.KlikTaruh(new Vector3(-24, 0, 32), true, false);
            Assert.AreEqual(jumlah + 1, Dunia.DaftarBangunan.Count, "klik kiri menaruh bangunan");
            Assert.IsTrue(w.Terpilih, "warga tetap terpilih");
            Assert.AreEqual("", _markas.ModeTaruh, "mode selesai");
            Assert.IsInstanceOf<TugasBangun>(w.Tugas, "warga terpilih disuruh membangun");
            Assert.IsFalse(Dunia.Pilihan.enabled, "pemilihan baru menyala satu bingkai kemudian");
            yield return null;
            yield return null;
            Assert.IsTrue(Dunia.Pilihan.enabled, "pemilihan menyala lagi");
        }

        [UnityTest]
        public IEnumerator ModeTaruhShiftTarukLagiDanBatalTanpaMelepasPilihan()
        {
            yield return Mulai();
            SiapkanTaruh(new Vector3(-24, 0, 36));
            yield return PermainanUji.Bingkai(3);
            var tim = Dunia.Pemain;
            tim.Stok["kayu"] = 1000;
            var w = Warga(tim)[0];
            int jumlah = Dunia.DaftarBangunan.Count;
            _markas.MulaiTaruh("rumah");
            _markas.KlikTaruh(new Vector3(-24, 0, 30), true, true);
            Assert.AreEqual("rumah", _markas.ModeTaruh, "Shift: tetap di mode");
            _markas.KlikTaruh(new Vector3(-30, 0, 30), true, true);
            Assert.AreEqual(jumlah + 2, Dunia.DaftarBangunan.Count);
            _markas.BatalTaruh();
            Assert.AreEqual("", _markas.ModeTaruh);
            Assert.IsTrue(w.Terpilih, "batal tidak melepas pilihan");
            Assert.IsFalse(w.Berjalan, "batal tidak menyuruh jalan");
            yield return PermainanUji.Bingkai(3);
            Assert.AreEqual(0, _markas.JumlahKotakTampil, "pratinjau hilang");

            // Tanpa warga terpilih, mode dibatalkan sendiri.
            _markas.MulaiTaruh("rumah");
            w.Terpilih = false;
            yield return PermainanUji.Bingkai(2);
            Assert.AreEqual("", _markas.ModeTaruh);
        }

        [UnityTest]
        public IEnumerator ModeTaruhTembokDiseretMenaruhBeberapaRuas()
        {
            yield return Mulai();
            SiapkanTaruh(new Vector3(24, 0, 36));
            yield return PermainanUji.Bingkai(3);
            var tim = Dunia.Pemain;
            tim.Stok["batu"] = 1000;
            int jumlah = Dunia.DaftarBangunan.Count;
            _markas.MulaiTaruh("tembok");
            _markas.KlikTaruh(new Vector3(18, 0, 30), true, false);
            Assert.IsNotNull(_markas.AwalTembok);
            Assert.AreEqual("tembok", _markas.ModeTaruh, "masih menarik");
            _markas.ArahkanTetikus(Layar(new Vector3(30, 0, 30)));
            yield return null;
            Assert.AreEqual(7, _markas.JumlahKotakTampil, "pratinjau 7 ruas (x 18..30)");
            Assert.IsTrue(_markas.KotakHijau(0) && _markas.KotakHijau(6));
            _markas.KlikTaruh(new Vector3(30, 0, 30), false, false);
            Assert.AreEqual(jumlah + 7, Dunia.DaftarBangunan.Count, "seret menaruh 7 ruas");
            Assert.AreEqual("", _markas.ModeTaruh);
            Assert.IsNull(_markas.AwalTembok);

            // Gagal total: pesan.
            tim.Stok["batu"] = 0;
            var pesan = new List<string>();
            Dunia.Pesan += pesan.Add;
            _markas.MulaiTaruh("tembok");
            _markas.KlikTaruh(new Vector3(18, 0, 10), true, false);
            _markas.KlikTaruh(new Vector3(24, 0, 10), false, false);
            Assert.AreEqual("Tembok tidak bisa didirikan di situ", pesan[pesan.Count - 1]);
            Dunia.Pesan -= pesan.Add;
            Assert.AreEqual("", _markas.ModeTaruh);
        }

        [UnityTest]
        public IEnumerator TembokBerhentiBilaBahanHabisDanRuasTerhalangDilewati()
        {
            yield return Mulai();
            var tim = Dunia.Pemain;
            tim.Stok["batu"] = 60;   // cukup 3 ruas
            var hasil = _markas.DirikanTembok(tim, new Vector3(-8, 0, 20), new Vector3(8, 0, 20), Warga(tim));
            Assert.AreEqual(3, hasil.Count, "berhenti bila bahan habis");
            Assert.AreEqual(0, tim.Stok["batu"]);
            tim.Stok["batu"] = 1000;
            // Menyilang batu Rect(-22,-4,18,3): ruas yang terhalang dilewati.
            var lewat = _markas.DirikanTembok(tim, new Vector3(-24, 0, -3), new Vector3(0, 0, -3), new List<Unit>());
            Assert.Less(lewat.Count, 13, "ada ruas yang terhalang batu");
            Assert.Greater(lewat.Count, 0);
            Assert.AreEqual(1000 - 20 * lewat.Count, tim.Stok["batu"]);
            yield return null;
        }

        /// <summary>
        /// Mouse dan papan ketik tiruan (Input System): klik kanan dan Esc membatalkan tanpa menyuruh jalan, klik kiri menaruh,
        /// dan semua itu tidak bocor ke pemilihan unit (Pilihan) walau Pilihan juga membaca mouse yang sama.
        /// </summary>
        [UnityTest]
        public IEnumerator InputTiruanKlikKananEscDanKlikKiriTidakBocorKePilihan()
        {
            yield return Mulai();
            var tim = Dunia.Pemain;
            tim.Stok["kayu"] = 1000;
            Dunia.Pilihan.LepasSemua();
            var w = Warga(tim)[0];
            w.Terpilih = true;
            w.BeriTugas(null);
            w.Berhenti();
            _p.Kamera.transform.position = new Vector3(-24, 0, 36);
            yield return PermainanUji.Bingkai(3);
            var layar = Layar(new Vector3(-24, 0, 31));
            var tujuan = w.Tujuan();
            int jumlah = Dunia.DaftarBangunan.Count;

#if UNITY_EDITOR
            var pengaturan = UnityEngine.InputSystem.InputSystem.settings;
            var perilakuLama = pengaturan.editorInputBehaviorInPlayMode;
            var latarLama = pengaturan.backgroundBehavior;
            // Batch/tanpa fokus: terima input dari perangkat tiruan walau jendela Game tak berfokus.
            UnityEngine.InputSystem.InputSystem.settings.editorInputBehaviorInPlayMode =
                UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior =
                UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
#endif
            var mouse = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Mouse>("MouseUjiMarkas");
            var papan = UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>("PapanUjiMarkas");
            try
            {
                yield return KirimMouse(mouse, layar, false, false);

                // Klik kanan membatalkan tanpa menyuruh jalan.
                _markas.MulaiTaruh("rumah");
                yield return KirimMouse(mouse, layar, false, true);
                yield return KirimMouse(mouse, layar, false, false);
                yield return PermainanUji.Bingkai(3);
                Assert.AreEqual("", _markas.ModeTaruh, "klik kanan membatalkan");
                Assert.IsFalse(w.Berjalan, "tanpa menyuruh jalan");
                Assert.AreEqual(tujuan, w.Tujuan());
                Assert.IsTrue(w.Terpilih);

                // Esc membatalkan tanpa melepas pilihan.
                _markas.MulaiTaruh("rumah");
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(papan,
                    new UnityEngine.InputSystem.LowLevel.KeyboardState(UnityEngine.InputSystem.Key.Escape));
                yield return null;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(papan, new UnityEngine.InputSystem.LowLevel.KeyboardState());
                yield return PermainanUji.Bingkai(3);
                Assert.AreEqual("", _markas.ModeTaruh, "Esc membatalkan");
                Assert.IsTrue(w.Terpilih, "Esc tidak melepas pilihan");

                // Klik kiri menaruh, tanpa mengubah pilihan.
                _markas.MulaiTaruh("rumah");
                yield return PermainanUji.Bingkai(2);
                yield return KirimMouse(mouse, layar, true, false);
                yield return KirimMouse(mouse, layar, false, false);
                yield return PermainanUji.Bingkai(4);
                Assert.AreEqual(jumlah + 1, Dunia.DaftarBangunan.Count, "klik kiri menaruh bangunan");
                Assert.IsTrue(w.Terpilih, "warga tetap terpilih");
                Assert.AreEqual("", _markas.ModeTaruh);
                Assert.IsTrue(Dunia.Pilihan.enabled, "pemilihan menyala lagi");
            }
            finally
            {
                UnityEngine.InputSystem.InputSystem.RemoveDevice(mouse);
                UnityEngine.InputSystem.InputSystem.RemoveDevice(papan);
#if UNITY_EDITOR
                pengaturan.editorInputBehaviorInPlayMode = perilakuLama;
                pengaturan.backgroundBehavior = latarLama;
#endif
            }
        }

        private static IEnumerator KirimMouse(UnityEngine.InputSystem.Mouse mouse, Vector2 posisi, bool kiri, bool kanan)
        {
            var s = new UnityEngine.InputSystem.LowLevel.MouseState { position = posisi };
            if (kiri) s = s.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left);
            if (kanan) s = s.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Right);
            UnityEngine.InputSystem.InputSystem.QueueStateEvent(mouse, s);
            yield return null;
            yield return null;
        }
    }
}
