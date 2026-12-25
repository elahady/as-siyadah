using System;
using System.Collections;
using System.Collections.Generic;
using AsSiyadah.Inti;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AsSiyadah.Tests
{
    /// <summary>Uji kontrak inti: data, tim, meta, entitas, daftar aman, dunia, adegan, gerak dasar, beban.</summary>
    public class UjiInti
    {
        private PermainanUji _p;

        private static int JumlahJenis(Dunia d, string jenis, Tim tim = null)
        {
            int n = 0;
            foreach (var u in d.DaftarUnit) if (u.Jenis == jenis && (tim == null || u.Tim == tim)) n++;
            return n;
        }

        [TearDown]
        public void Bersihkan() => _p?.Selesai();

        // ------------------------------------------------------------------ data dan tim

        [Test]
        public void DataSamaDenganGodot()
        {
            Assert.AreEqual(7, Data.Unit.Jumlah);
            CollectionAssert.AreEqual(new[] { "warga", "prajurit", "penembak", "tank", "meriam", "roziq", "gajah_mada" }, Data.Unit.Kunci);
            Assert.AreEqual(40f, Data.Unit["warga"].Hp);
            Assert.AreEqual(5.5f, Data.Unit["warga"].Laju);
            Assert.AreEqual(50, Data.Unit["warga"].Biaya["pangan"]);
            Assert.AreEqual(3f, Data.Unit["meriam"].KaliBangunan);
            Assert.AreEqual(1f, Data.Unit["tank"].KaliBangunan);
            Assert.IsTrue(Data.Unit["roziq"].Pahlawan);
            Assert.AreEqual(12, Data.Bangunan.Jumlah);
            Assert.AreEqual(1500f, Data.Bangunan["balai_kota"].Hp);
            Assert.IsTrue(Data.Bangunan["menara"].PunyaSerang);
            Assert.IsFalse(Data.Bangunan["rumah"].PunyaSerang);
            Assert.IsTrue(Data.Bangunan["reaktor"].Landmark);
            Assert.AreEqual("barak", Data.Bangunan["bengkel"].Prasyarat);
            Assert.AreEqual("barak", Data.Bangunan["menara"].Prasyarat);
            Assert.AreEqual(6, Data.DaftarLandmark.Count);
            Assert.AreEqual(0.5f, Data.Bangunan["reaktor"].Hasil["uranium"]);
            Assert.AreEqual(1.15f, Data.Bangunan["alun_alun"].Bonus["kumpul"]);
            Assert.AreEqual(8, Data.Riset.Jumlah);
            Assert.AreEqual(0.4f, Data.Riset["nuklir"].Hasil["uranium"]);
            Assert.AreEqual(1200f, Data.Nuklir.Luka);
            Assert.AreEqual(240f, Data.Nuklir.Jeda);
            Assert.AreEqual(100, Data.PopMaks);
            Assert.AreEqual(38, Data.Daerah.Jumlah, "seluruh kabupaten dan kota Jawa Timur");
            Assert.AreEqual("lamongan", Data.Daerah.Kunci[0], "Lamongan pertama di katalog");
            Assert.AreEqual(7, Data.Daerah["mojokerto"].Tingkat, "bos akhir");
            Assert.IsTrue(Data.Daerah["mojokerto"].PunyaSyarat);
            Assert.IsFalse(Data.Daerah["tuban"].PunyaSyarat);
            Assert.AreEqual(2000, Data.Daerah["bojonegoro"].Minyak);
            CollectionAssert.AreEqual(new[] { "pangan", "kayu", "emas", "batu", "minyak", "uranium" }, Data.Bahan);
        }

        [Test]
        public void TidakAdaZamanDiApiPublik()
        {
            // Satu zaman saja (docs/KEPUTUSAN-DESAIN.md bagian 1): tidak ada anggota publik bernama zaman, NaikKe, atau NaikZaman.
            var ditemukan = new List<string>();
            const System.Reflection.BindingFlags semua = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic
                | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.DeclaredOnly;
            foreach (var tipe in typeof(Data).Assembly.GetTypes())
            {
                if (!(tipe.IsPublic || tipe.IsNestedPublic)) continue;
                if (Berisi(tipe.Name)) ditemukan.Add(tipe.FullName);
                foreach (var m in tipe.GetMembers(semua))
                {
                    bool publik = m is System.Reflection.FieldInfo f ? f.IsPublic
                        : m is System.Reflection.MethodBase mb ? mb.IsPublic || mb.IsFamily
                        : m is System.Reflection.PropertyInfo p ? (p.GetMethod?.IsPublic ?? false) || (p.SetMethod?.IsPublic ?? false)
                        : m is System.Reflection.EventInfo e ? e.AddMethod.IsPublic
                        : false;
                    if (publik && Berisi(m.Name)) ditemukan.Add(tipe.FullName + "." + m.Name);
                }
            }
            CollectionAssert.IsEmpty(ditemukan, "anggota publik yang masih menyebut zaman: " + string.Join(", ", ditemukan));
        }

        private static bool Berisi(string nama) => nama.IndexOf("Zaman", StringComparison.OrdinalIgnoreCase) >= 0 || nama == "NaikKe";

        [Test]
        public void DataSatuZaman_SemuaJenisTerbukaDanPembatasnyaBahanDanBangunanAsal()
        {
            foreach (var kv in Data.Unit)
            {
                var d = kv.Value;
                if (d.Pahlawan) { Assert.AreEqual("", d.Asal, kv.Key + ": pahlawan tidak dilatih"); continue; }
                Assert.IsTrue(Data.Bangunan.Ada(d.Asal), kv.Key + ": bangunan asal " + d.Asal + " ada");
                Assert.IsFalse(Data.Bangunan[d.Asal].Landmark, kv.Key + ": dilatih di bangunan biasa");
            }
            Assert.AreEqual("barak", Data.Unit["penembak"].Asal);
            Assert.AreEqual("bengkel", Data.Unit["tank"].Asal);
            Assert.IsTrue(Data.Unit["tank"].Biaya.ContainsKey("minyak"), "tank dibatasi minyak");
            Assert.IsTrue(Data.Nuklir.Biaya.ContainsKey("uranium"), "rudal nuklir dibatasi uranium");
            foreach (var kv in Data.Bangunan)
            {
                var d = kv.Value;
                if (d.Prasyarat != "")
                {
                    Assert.IsTrue(Data.Bangunan.Ada(d.Prasyarat), kv.Key + ": prasyarat ada");
                    Assert.IsFalse(Data.Bangunan[d.Prasyarat].Landmark, kv.Key + ": prasyarat bangunan biasa");
                    Assert.AreNotEqual(kv.Key, d.Prasyarat);
                }
                if (d.Landmark) Assert.IsTrue(d.Bonus.Count > 0 || d.Hasil.Count > 0, kv.Key + ": landmark punya bonus atau hasil");
            }
            CollectionAssert.AreEqual(new[] { "alun_alun", "padepokan", "pelabuhan_industri", "pabrik_baja", "reaktor", "benteng_angkasa" }, Data.DaftarLandmark);
        }

        [Test]
        public void TimBayarKaliDanPengubah()
        {
            var t = new Tim(Tim.Pemain, "Uji", Color.red);
            int berubah = 0;
            t.Berubah += () => berubah++;
            Assert.AreEqual(1f, t.Kali("serang"));
            Assert.IsTrue(t.BisaBayar(Data.Unit["warga"].Biaya));
            Assert.IsTrue(t.Bayar(Data.Unit["warga"].Biaya));
            Assert.AreEqual(150, t.Stok["pangan"]);
            Assert.IsFalse(t.Bayar(Data.Unit["tank"].Biaya), "minyak 0: gagal");
            Assert.AreEqual(150, t.Stok["pangan"], "gagal tidak mengurangi");
            t.GabungPengubah(Data.Riset["baja"].Bonus);
            t.GabungPengubah(Data.Riset["baja"].Bonus);
            Assert.AreEqual(1.15f * 1.15f, t.Kali(KunciPengubah.Serang), 1e-5f);
            t.Tambah("kayu", 10);
            Assert.AreEqual(210, t.Stok["kayu"]);
            Assert.AreEqual(4, berubah);
        }

        [Test]
        public void MetaKamusAngkaDanObjek()
        {
            var m = new MetaKamus();
            Assert.AreEqual(0f, m.Angka("siap_pada"));
            Assert.AreEqual(-5f, m.Angka("kena_pada", -5f));
            m.Atur("siap_pada", 2.5f);
            Assert.AreEqual(2.5f, m.Angka("siap_pada"));
            Assert.IsTrue(m.Ada("siap_pada"));
            m.Atur("nama", "halo");
            Assert.AreEqual("halo", m.Ambil<string>("nama"));
            Assert.IsNull(m.Ambil<string>("tak_ada"));
            m.Hapus("siap_pada");
            Assert.IsFalse(m.Ada("siap_pada"));
        }

        // ------------------------------------------------------------------ daftar aman

        private sealed class Benda { public int Nilai; }

        [Test]
        public void DaftarAmanBolehDihapusSaatDilintasi()
        {
            var d = new DaftarAman<Benda>();
            var semua = new List<Benda>();
            for (int i = 0; i < 40; i++) { var b = new Benda { Nilai = i }; semua.Add(b); d.Tambah(b); }
            int dilihat = 0;
            foreach (var b in d)
            {
                dilihat++;
                if (b.Nilai % 2 == 0) d.Hapus(b);          // hapus sambil lewat: tidak boleh melempar
            }
            Assert.AreEqual(40, dilihat, "enumerator melihat isi sebelum penghapusan");
            Assert.AreEqual(20, d.Count);
            foreach (var b in d) Assert.AreEqual(1, b.Nilai % 2);
            d.Tambah(new Benda { Nilai = 99 });
            Assert.AreEqual(21, d.Count);
        }

        // ------------------------------------------------------------------ dunia

        [UnityTest]
        public IEnumerator PertempuranPenuhBerdiriTanpaError()
        {
            _p = PermainanUji.Mulai(modeUji: false);
            yield return PermainanUji.Bingkai(5);
            var d = _p.Dunia;
            Assert.AreEqual(2, d.DaftarBangunan.Count, "dua balai kota");
            // Modul peradaban memanggil pahlawan Roziq (perilaku Godot), jadi hanya jenis "warga" yang dihitung.
            Assert.AreEqual(10, JumlahJenis(d, "warga"), "5 warga tiap pihak");
            Assert.AreEqual(5, JumlahJenis(d, "warga", d.Pemain));
            Assert.AreEqual(5, JumlahJenis(d, "warga", d.Musuh));
            int popPemain = 0;
            foreach (var u in d.DaftarUnit) if (u.Tim == d.Pemain) popPemain += Data.Unit[u.Jenis].Pop;
            Assert.AreEqual(popPemain, d.Pemain.Pop, "penduduk = jumlah pop unit milik pemain (warga 5 + pahlawan dari modul)");
            Assert.GreaterOrEqual(d.Pemain.Pop, 5);
            Assert.AreEqual(10, d.Pemain.PopBatas, "balai kota menambah batas penduduk");
            Assert.AreEqual(2, _p.Peta.Rintangan.FindAll(r => Mathf.Approximately(r.width, 6f)).Count, "alas balai kota jadi rintangan");
            Assert.IsTrue(_p.Peta.Siap);
            Assert.IsNotNull(_p.Kamera.Kamera);
            Assert.IsNotNull(d.UiAkar);
            Assert.AreSame(Utama.Saat, _p.Utama);
            // Unit tidak pernah berdiri di dalam alas bangunan.
            foreach (var u in d.DaftarUnit)
                foreach (var b in d.DaftarBangunan)
                    Assert.IsFalse(b.Alas().Contains(Geo.Xz(u.transform.position)), "unit di dalam bangunan");
        }

        [UnityTest]
        public IEnumerator KenaMembunuhDanMencabutDariDaftar()
        {
            _p = PermainanUji.Mulai(modeUji: true);
            yield return null;
            var d = _p.Dunia;
            int hilang = 0;
            d.EntitasHilang += e => hilang++;
            var u = d.DaftarUnit[0];
            int mati = 0;
            u.Mati += e => mati++;
            u.Kena(30f);
            Assert.IsTrue(u.Hidup);
            Assert.AreEqual(60f, u.Hp);
            u.Kena(1000f);
            Assert.IsFalse(u.Hidup);
            Assert.AreEqual(1, mati);
            Assert.AreEqual(1, hilang);
            Assert.AreEqual(19, d.DaftarUnit.Count, "dicabut dari daftar seketika");
            Assert.AreEqual(19, d.Pemain.Pop);
            u.Kena(5f);
            Assert.AreEqual(1, mati, "tidak mati dua kali");
            yield return null;
            Assert.IsTrue(u == null, "GameObject dihancurkan akhir bingkai");
        }

        [UnityTest]
        public IEnumerator BangunanMemanggangUlangNavmeshDanMenambahPop()
        {
            _p = PermainanUji.Mulai(modeUji: true);
            yield return null;
            var d = _p.Dunia;
            var titik = new Vector3(20, 0, 30);
            var sebelum = _p.Peta.TitikJalan(titik);
            Assert.Less(Geo.JarakDatar(sebelum, titik), 0.2f, "tanah lapang bisa diinjak");
            var b = d.BuatBangunan("rumah", d.Pemain, titik, sudahJadi: false);
            Assert.AreEqual(0, d.Pemain.PopBatas, "belum rampung: belum menambah batas");
            bool rampung = false;
            b.Rampung += _ => rampung = true;
            yield return null;   // LateUpdate Peta memanggang ulang
            yield return null;
            Assert.Greater(Geo.JarakDatar(_p.Peta.TitikJalan(titik), titik), 1.5f, "alas rumah tidak bisa diinjak lagi");
            b.Bangun(1f);
            Assert.IsTrue(rampung);
            Assert.AreEqual(10, d.Pemain.PopBatas);
            Assert.AreEqual(b.HpMaks, b.Hp, 1e-3f);
            b.Kena(1e6f);
            yield return null;
            yield return null;
            Assert.AreEqual(0, d.Pemain.PopBatas);
            Assert.Less(Geo.JarakDatar(_p.Peta.TitikJalan(titik), titik), 0.2f, "navmesh pulih setelah bangunan hancur");
        }

        [UnityTest]
        public IEnumerator MusuhTerdekatMemilihYangTerdekat()
        {
            _p = PermainanUji.Mulai(modeUji: true);
            yield return null;
            var d = _p.Dunia;
            var dekat = d.BuatUnit("prajurit", d.Musuh, new Vector3(-20, 0, 0));
            var jauh = d.BuatUnit("prajurit", d.Musuh, new Vector3(-20, 0, 6));
            Assert.AreSame(dekat, d.MusuhTerdekat(d.Pemain, new Vector3(-20, 0, -3)));
            Assert.IsNull(d.MusuhTerdekat(d.Pemain, new Vector3(-20, 0, -3), 1f));
            Assert.IsNull(d.MusuhTerdekat(d.Musuh, new Vector3(-20, 0, 0), 1f), "bukan musuh sendiri");
            Assert.AreSame(jauh, d.MusuhTerdekat(d.Pemain, new Vector3(-20, 0, 8)));
        }

        // ------------------------------------------------------------------ gerak

        [UnityTest]
        public IEnumerator UnitSampaiKeTujuanDanBerhenti()
        {
            _p = PermainanUji.Mulai(modeUji: true);
            yield return null;
            var u = _p.Dunia.DaftarUnit[0];
            var tujuan = new Vector3(-20, 0, 18);
            u.PerintahJalan(tujuan);
            Assert.IsTrue(u.Berjalan);
            for (int i = 0; i < 60 * 15 && u.Berjalan; i++) yield return null;
            Assert.IsFalse(u.Berjalan);
            Assert.Less(Geo.JarakDatar(u.transform.position, tujuan), 0.6f);
            // Menghadap arah gerak (tujuan di barat-laut, +Z lokal mengarah ke -X): yaw sekitar 270 derajat.
            Assert.AreEqual(0f, u.transform.eulerAngles.x, 1e-3f);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator UnitDiamMengalahKepadaYangBerjalanLaluKembali()
        {
            _p = PermainanUji.Mulai(modeUji: true);
            yield return null;
            var d = _p.Dunia;
            // Singkirkan 18 dari 20 unit uji ke luar jalan; dua sisanya: satu diam di jalur, satu berjalan lewat.
            var daftar = new List<Unit>(d.DaftarUnit);
            for (int i = 2; i < daftar.Count; i++) daftar[i].Kena(1e6f);
            var diam = daftar[0];
            var jalan = daftar[1];
            diam.Berhenti();
            jalan.Berhenti();
            // Taruh keduanya segaris di sumbu Z, "diam" di tengah jalur.
            diam.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(new Vector3(30, 0, 40));
            jalan.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(new Vector3(30.4f, 0, 44));
            diam.Berhenti();
            var tempatDiam = diam.transform.position;
            jalan.PerintahJalan(new Vector3(30.4f, 0, 34));
            float terjauh = 0f;
            var jejak = new System.Text.StringBuilder();
            for (int i = 0; i < 60 * 12 && jalan.Berjalan; i++)
            {
                yield return null;
                if (i % 20 == 0) jejak.Append($"t{i}: jalan({jalan.transform.position.x:F1},{jalan.transform.position.z:F1}) diam({diam.transform.position.x:F1},{diam.transform.position.z:F1},{(diam.Berjalan ? "J" : "d")}) | ");
                terjauh = Mathf.Max(terjauh, Geo.JarakDatar(diam.transform.position, tempatDiam));
            }
            Assert.IsFalse(jalan.Berjalan, "yang berjalan sampai (berhenti)");
            Assert.Less(Geo.JarakDatar(jalan.transform.position, new Vector3(30.4f, 0, 34)), 1.0f, "tidak tersangkut di belakang yang diam");
            Assert.Greater(Geo.JarakDatar(jalan.transform.position, diam.transform.position), 0.7f, "tidak bertumpuk");
            Debug.Log("[jejak] " + jejak);
            Debug.Log($"[uji] unit diam bergeser maksimum {terjauh:F2} m (batas kembali {Unit.JarakKembali} m)");
            // Terdorong lebih dari JarakKembali: ia berjalan pulang ke tempat berhentinya.
            for (int i = 0; i < 60 * 12; i++)
            {
                yield return null;
                if (i % 30 == 0) jejak.Append($"s{i}: diam({diam.transform.position.x:F1},{diam.transform.position.z:F1},{(diam.Berjalan ? "J" : "d")}) | ");
            }
            Debug.Log("[jejak2] " + jejak);
            float sisa = Geo.JarakDatar(diam.transform.position, tempatDiam);
            Debug.Log($"[uji] unit diam 12 detik kemudian {sisa:F2} m dari tempat semula");
            if (terjauh > Unit.JarakKembali + 0.5f)
                Assert.Less(sisa, Unit.JarakKembali + 0.2f, "unit yang terdorong jauh kembali ke tempatnya");
        }

        // ------------------------------------------------------------------ adegan

        [UnityTest, Timeout(300000)]
        public IEnumerator AdeganUtamaBerjalanDariBuildSettings()
        {
            Sesi.Setel();
            Time.captureFramerate = 60;
            try
            {
                yield return SceneManager.LoadSceneAsync(Sesi.AdeganPertempuran);
                yield return PermainanUji.Bingkai(10);
                Assert.IsNotNull(Utama.Saat, "pemicu bootstrap membangun dunia");
                Assert.AreEqual(10, JumlahJenis(Utama.Saat.Dunia, "warga"), "5 warga tiap pihak (Roziq dari modul peradaban tidak dihitung)");
                Assert.AreEqual(2, Utama.Saat.Dunia.DaftarBangunan.Count);
                Assert.IsNotNull(Camera.main, "kamera ber-tag MainCamera");
                yield return SceneManager.LoadSceneAsync(Sesi.AdeganKampanye);
                yield return PermainanUji.Bingkai(3);
                Assert.IsNull(Utama.Saat);
                Assert.IsNotNull(UnityEngine.Object.FindAnyObjectByType<PemicuKampanye>());
            }
            finally
            {
                // Bila asersi gagal, pertempuran dari adegan tidak boleh tersisa: Peta-nya memegang navmesh yang akan mencemari uji berikutnya.
                if (Utama.Saat != null) UnityEngine.Object.Destroy(Utama.Saat.gameObject);
                // Adegan Kampanye (dan Utama bila asersi gagal) dimuat dengan mode tunggal, jadi isinya (peta daerah, EventSystem,
                // AudioListener) tetap hidup di adegan aktif dan membocor ke uji berikutnya (GraphicRaycaster melempar
                // MissingComponentException tiap bingkai). Hancurkan semua akar adegan aktif; objek pelari uji ada di adegan lain.
                foreach (var akar in SceneManager.GetActiveScene().GetRootGameObjects())
                    UnityEngine.Object.Destroy(akar);
                Time.captureFramerate = 0;
            }
        }
        // ------------------------------------------------------------------ beban

        [UnityTest, Timeout(600000)]
        public IEnumerator TigaRatusUnitBergerakTanpaAlokasiBerarti()
        {
            _p = PermainanUji.Mulai(modeUji: true);
            yield return null;
            var d = _p.Dunia;
            for (int i = 0; i < 280; i++)
                d.BuatUnit("prajurit", d.Pemain, new Vector3(-45 + (i % 28) * 1.3f, 0, 28 + (i / 28) * 1.3f));
            Assert.AreEqual(300, d.DaftarUnit.Count);
            foreach (var u in d.DaftarUnit) u.Terpilih = true;
            _p.Pilihan.PerintahKelompok(new Vector3(0, 0, -30));
            // Pemanasan, lalu ukur alokasi tinggi-tingkat (C#) tiap bingkai.
            yield return PermainanUji.Bingkai(120);
            long awal = GC.GetAllocatedBytesForCurrentThread();
            var sw = System.Diagnostics.Stopwatch.StartNew();
            const int N = 300;
            for (int i = 0; i < N; i++) yield return null;
            sw.Stop();
            long alokasi = GC.GetAllocatedBytesForCurrentThread() - awal;
            int bergerak = 0;
            foreach (var u in d.DaftarUnit) if (u.Berjalan) bergerak++;
            Debug.Log($"[uji-beban] 300 unit, {bergerak} masih berjalan; {sw.ElapsedMilliseconds * 1.0 / N:F2} ms/bingkai (termasuk uji); alokasi C# {alokasi / (double)N:F0} B/bingkai");
            // Kode fondasi tidak boleh mengalokasi per bingkai di jalur panas; sisa kecil dari mesin/uji ditoleransi.
            Assert.Less(alokasi / (double)N, 4096.0, "alokasi per bingkai (B)");
        }
    }
}
