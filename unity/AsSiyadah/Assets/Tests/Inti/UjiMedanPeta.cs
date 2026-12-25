using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Debug = UnityEngine.Debug;

namespace AsSiyadah.Tests
{
    /// <summary>
    /// Medan Jatim sungguhan (paket A): NavMesh dari daratan 38 daerah, Jembatan Suramadu, laut, bake awal bertahap, pembaruan inkremental,
    /// dan adegan Jatim.unity. Tiap uji membersihkan dunia (<see cref="PermainanUji.Selesai"/> mengembalikan <c>Sesi.Mode</c> ke Arena).
    /// </summary>
    public sealed class UjiMedanPeta
    {
        private PermainanUji _p;

        [TearDown]
        public void Bersihkan()
        {
            _p?.Selesai();
            _p = null;
        }

        private static NavMeshPathStatus Jalur(Vector3 dari, Vector3 ke, out NavMeshPath path)
        {
            path = new NavMeshPath();
            if (!NavMesh.CalculatePath(dari, ke, NavMesh.AllAreas, path)) return NavMeshPathStatus.PathInvalid;
            return path.status;
        }

        private static float Panjang(NavMeshPath p)
        {
            float d = 0f;
            for (int i = 1; i < p.corners.Length; i++) d += Vector3.Distance(p.corners[i - 1], p.corners[i]);
            return d;
        }

        private IEnumerator MulaiJatim()
        {
            _p = PermainanUji.Mulai(modeUji: true, ModeMedan.Jatim);
            yield return null;
        }

        // ------------------------------------------------------------------ jalur melintasi Jatim

        [UnityTest, Timeout(300000)]
        public IEnumerator JalurLamonganKeBanyuwangiDanKeSumenepViaSuramaduBerhasil()
        {
            yield return MulaiJatim();
            Assert.IsTrue(_p.Peta.Siap);
            var lam = Medan.Pusat("lamongan");
            var st = Jalur(lam, Medan.Pusat("banyuwangi"), out var path);
            Assert.AreEqual(NavMeshPathStatus.PathComplete, st, "Lamongan -> Banyuwangi");
            Debug.Log("[uji] Lamongan->Banyuwangi " + Panjang(path).ToString("F0") + " m, " + path.corners.Length + " sudut");
            Assert.Greater(Panjang(path), 900f, "jauh (garis lurus ±1180 m)");

            st = Jalur(lam, Medan.Pusat("sumenep"), out path);
            Assert.AreEqual(NavMeshPathStatus.PathComplete, st, "Lamongan -> Sumenep");
            Debug.Log("[uji] Lamongan->Sumenep " + Panjang(path).ToString("F0") + " m, " + path.corners.Length + " sudut");
            // Jalur ke Madura harus melewati Suramadu.
            var tengah = (Medan.SuramaduBangkalan + Medan.SuramaduSurabaya) * 0.5f;
            float terdekat = float.MaxValue;
            var c = path.corners;
            for (int i = 1; i < c.Length; i++)
                terdekat = Mathf.Min(terdekat, JarakTitikKeRuas(tengah, c[i - 1], c[i]));
            Assert.Less(terdekat, 4f, "jalur ke Sumenep melewati tengah Jembatan Suramadu");
        }

        private static float JarakTitikKeRuas(Vector3 p, Vector3 a, Vector3 b)
        {
            a.y = b.y = p.y = 0f;
            var ab = b - a;
            float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector3.Distance(p, a + ab * t);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator SemuaTigaPuluhDelapanPusatDaerahTerjangkauDariLamongan()
        {
            yield return MulaiJatim();
            var lam = Medan.Pusat("lamongan");
            int jumlah = 0;
            foreach (var k in GeometriPeta.Kunci)
            {
                var pusat = Medan.Pusat(k);
                Assert.IsTrue(NavMesh.SamplePosition(pusat, out var kena, 2f, NavMesh.AllAreas), "pusat " + k + " ada di NavMesh");
                Assert.AreEqual(NavMeshPathStatus.PathComplete, Jalur(lam, kena.position, out _), "Lamongan -> " + k);
                jumlah++;
            }
            Assert.AreEqual(38, jumlah);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TanpaJembatanMaduraTidakTerjangkauDanKembaliBilaDibuka()
        {
            yield return MulaiJatim();
            var peta = _p.Peta;
            var lam = Medan.Pusat("lamongan");
            var madura = new[] { "bangkalan", "sampang", "pamekasan", "sumenep" };
            foreach (var k in madura)
                Assert.AreEqual(NavMeshPathStatus.PathComplete, Jalur(lam, Medan.Pusat(k), out _), "dengan jembatan: " + k);

            int berubah = 0;
            peta.NavmeshBerubah += () => berubah++;
            peta.JembatanTerbuka = false;
            var sw = Stopwatch.StartNew();
            peta.PanggangSekarang();
            sw.Stop();
            Debug.Log("[uji] tutup Suramadu + panggang: " + sw.ElapsedMilliseconds + " ms");
            Assert.AreEqual(1, berubah, "NavmeshBerubah dipancarkan sekali");
            foreach (var k in madura)
                Assert.AreNotEqual(NavMeshPathStatus.PathComplete, Jalur(lam, Medan.Pusat(k), out _), "jembatan ditutup: " + k);
            Assert.AreEqual(NavMeshPathStatus.PathComplete, Jalur(lam, Medan.Pusat("banyuwangi"), out _), "Jawa tetap tersambung");
            Assert.AreEqual(NavMeshPathStatus.PathComplete, Jalur(Medan.Pusat("sumenep"), Medan.Pusat("bangkalan"), out _), "Madura tersambung di dalamnya");
            Assert.IsFalse(peta.transform.Find("Visual/Suramadu").gameObject.activeSelf, "dek disembunyikan");

            peta.JembatanTerbuka = true;
            peta.PanggangSekarang();
            foreach (var k in madura)
                Assert.AreEqual(NavMeshPathStatus.PathComplete, Jalur(lam, Medan.Pusat(k), out _), "jembatan dibuka lagi: " + k);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TitikDiLautTidakBisaDijalani()
        {
            yield return MulaiJatim();
            var titikLaut = new[]
            {
                new Vector2(30f, 30f),        // sudut barat laut, Laut Jawa
                new Vector2(1000f, 80f),      // utara Gresik/Madura, selat
                new Vector2(1000f, 1080f),    // selatan, Samudra Hindia
                new Vector2(1990f, 600f),     // timur, Selat Bali
            };
            foreach (var t in titikLaut)
            {
                var w = Medan.DariPeta(t);
                Assert.IsFalse(Medan.Daratan(w), "titik uji memang laut " + t);
                Assert.IsFalse(NavMesh.SamplePosition(w, out _, 3f, NavMesh.AllAreas), "NavMesh tidak menutup laut " + t);
            }
            // Celah selat di tengah Suramadu dengan jembatan dibuka: dek ya, 12 m ke samping: tidak.
            var tengah = (Medan.SuramaduBangkalan + Medan.SuramaduSurabaya) * 0.5f;
            Assert.IsTrue(NavMesh.SamplePosition(tengah, out _, 1f, NavMesh.AllAreas), "dek jembatan bisa dilalui");
            var samping = tengah + new Vector3(-12f, 0f, 0f);
            if (!Medan.Daratan(samping)) Assert.IsFalse(NavMesh.SamplePosition(samping, out _, 1f, NavMesh.AllAreas), "laut di samping jembatan");
        }

        // ------------------------------------------------------------------ konsistensi Medan dan posisi bangunan

        [UnityTest, Timeout(300000)]
        public IEnumerator BangunanDiPusatDaerahMenjadiRintanganDanDaerahnyaKonsisten()
        {
            yield return MulaiJatim();
            var d = _p.Dunia;
            var peta = _p.Peta;
            foreach (var k in new[] { "malang", "jember", "kediri", "tuban", "banyuwangi" })
            {
                var pusat = Medan.Pusat(k);
                var alas = new Rect(pusat.x - 3f, pusat.z - 3f, 6f, 6f);
                Assert.IsTrue(peta.AlasBebas(alas, d.Pemain), "alas bebas di pusat " + k);
                var b = d.BuatBangunan("balai_kota", d.Pemain, pusat);
                Assert.AreEqual(k, Medan.DaerahDi(b.Posisi), "DaerahDi(posisi bangunan) " + k);
                Assert.IsFalse(peta.AlasBebas(alas, d.Pemain), "alas sudah terpakai " + k);
            }
            peta.PanggangSekarang();
            foreach (var k in new[] { "malang", "jember", "kediri", "tuban", "banyuwangi" })
                Assert.IsFalse(NavMesh.SamplePosition(Medan.Pusat(k), out _, 0.5f, NavMesh.AllAreas), "dalam alas bangunan tak bisa dilalui: " + k);
            // Daerah-daerah itu tetap tersambung (bangunan hanya menutup alasnya).
            Assert.AreEqual(NavMeshPathStatus.PathComplete, Jalur(Medan.Pusat("lamongan") + new Vector3(0, 0, -10), Medan.Pusat("banyuwangi") + new Vector3(10, 0, 0), out _));
        }

        // ------------------------------------------------------------------ kinerja

        [UnityTest, Timeout(300000)]
        public IEnumerator PembaruanSatuBangunanDiBawahSeratusMilidetikDenganSeribuRintangan()
        {
            yield return MulaiJatim();
            var peta = _p.Peta;
            var rnd = new System.Random(11);
            int dipasang = 0;
            var sw = Stopwatch.StartNew();
            peta.MulaiBatch();
            foreach (var k in GeometriPeta.Kunci)
            {
                var pusat = Medan.Pusat(k);
                float jari = Mathf.Max(2f, Medan.Jari(k) * 0.7f);
                for (int i = 0; i < 27; i++)
                {
                    var o = new Vector3((float)rnd.NextDouble() * 2f - 1f, 0f, (float)rnd.NextDouble() * 2f - 1f) * jari;
                    var alas = new Rect(pusat.x + o.x - 1.5f, pusat.z + o.z - 1.5f, 3f, 3f);
                    if (peta.AlasBebas(alas, _p.Dunia.Pemain)) { peta.TambahRintangan(alas); dipasang++; }
                }
            }
            peta.AkhiriBatch();
            peta.PanggangSekarang();
            sw.Stop();
            Debug.Log("[uji] " + dipasang + " rintangan dipasang + satu pembaruan: " + sw.ElapsedMilliseconds + " ms");
            Assert.Greater(dipasang, 800);
            Assert.Less(sw.ElapsedMilliseconds, 2000, "pembaruan massal");

            // Satu bangunan baru.
            var lam = Medan.Pusat("lamongan");
            long terburuk = 0;
            for (int i = 0; i < 10; i++)
            {
                var alas = new Rect(lam.x + 25f + i * 4f, lam.z + 25f, 3f, 3f);
                if (!peta.AlasBebas(alas, _p.Dunia.Pemain)) continue;
                peta.TambahRintangan(alas);
                sw.Restart();
                peta.PanggangSekarang();
                sw.Stop();
                terburuk = System.Math.Max(terburuk, sw.ElapsedMilliseconds);
            }
            Debug.Log("[uji] pembaruan satu bangunan (" + dipasang + " rintangan ada), terburuk dari 10: " + terburuk + " ms");
            Assert.Less(terburuk, 100, "pembaruan satu bangunan di utas utama");
            Assert.AreEqual(NavMeshPathStatus.PathComplete, Jalur(lam + new Vector3(0, 0, -10), Medan.Pusat("banyuwangi"), out _));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator AlasBebasBerindeksTanpaAlokasiDanKonsistenDenganDaftarRintangan()
        {
            yield return MulaiJatim();
            var peta = _p.Peta;
            var lam = Medan.Pusat("lamongan");
            var a = new Rect(lam.x + 40f, lam.z + 10f, 6f, 6f);
            Assert.IsTrue(peta.AlasBebas(a, _p.Dunia.Pemain));
            peta.TambahRintangan(a);
            Assert.IsFalse(peta.AlasBebas(new Rect(a.x + 5f, a.y, 6f, 6f), _p.Dunia.Pemain), "tumpang tindih sebagian");
            Assert.IsTrue(peta.AlasBebas(new Rect(a.xMax, a.y, 6f, 6f), _p.Dunia.Pemain), "bersentuhan saja tidak bersilang");
            peta.HapusRintangan(a);
            Assert.IsTrue(peta.AlasBebas(a, _p.Dunia.Pemain), "setelah dicabut bebas lagi");
            Assert.AreEqual(0, peta.Rintangan.FindAll(r => r == a).Count);

            peta.AlasBebas(a, _p.Dunia.Pemain);   // pemanasan
            long awal = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 2000; i++) peta.AlasBebas(new Rect(lam.x + i % 50, lam.z + 20f, 6f, 6f), _p.Dunia.Pemain);
            long alokasi = System.GC.GetAllocatedBytesForCurrentThread() - awal;
            Assert.Less(alokasi, 2048, "alokasi 2000 panggilan AlasBebas (B)");
        }

        // ------------------------------------------------------------------ bake awal bertahap

        [UnityTest, Timeout(300000)]
        public IEnumerator PanggangAwalBertahapMelaporkanKemajuanDanBaruSiapSesudahSelesai()
        {
            Sesi.Setel();
            var akar = new GameObject("UjiPeta");
            try
            {
                var peta = Peta.Buat(akar.transform, ModeMedan.Jatim);
                Assert.IsFalse(peta.Siap, "belum dipanggang");
                Assert.IsFalse(NavMesh.SamplePosition(Medan.Pusat("lamongan"), out _, 1f, NavMesh.AllAreas), "belum ada NavMesh (peta ini)");
                var laporan = new List<float>();
                int siapSaatLaporan = 0;
                var sw = Stopwatch.StartNew();
                yield return peta.PanggangAwal(p => { laporan.Add(p); if (peta.Siap) siapSaatLaporan++; });
                sw.Stop();
                Debug.Log("[uji] bake awal bertahap: " + sw.ElapsedMilliseconds + " ms, " + laporan.Count + " laporan kemajuan");
                Assert.IsTrue(peta.Siap, "Siap sesudah selesai");
                Assert.Greater(laporan.Count, 2);
                Assert.AreEqual(0f, laporan[0]);
                Assert.AreEqual(1f, laporan[laporan.Count - 1]);
                for (int i = 1; i < laporan.Count; i++) Assert.GreaterOrEqual(laporan[i], laporan[i - 1], "kemajuan tidak mundur");
                Assert.LessOrEqual(siapSaatLaporan, 1, "Siap hanya true pada laporan terakhir");
                Assert.Less(sw.ElapsedMilliseconds, 15000, "target ≤ 15 detik");
                Assert.IsTrue(NavMesh.SamplePosition(Medan.Pusat("lamongan"), out _, 1f, NavMesh.AllAreas));
                Assert.AreEqual(NavMeshPathStatus.PathComplete, Jalur(Medan.Pusat("lamongan"), Medan.Pusat("sumenep"), out _));

                // Rintangan yang didaftarkan SEBELUM bake ikut terpanggang tanpa pembaruan tambahan.
                Object.Destroy(peta.gameObject);
                yield return null;
                var peta2 = Peta.Buat(akar.transform, ModeMedan.Jatim);
                var lam = Medan.Pusat("lamongan");
                peta2.TambahRintangan(new Rect(lam.x - 3f, lam.z - 3f, 6f, 6f));
                yield return peta2.PanggangAwal(null);
                Assert.IsTrue(peta2.Siap);
                Assert.IsFalse(NavMesh.SamplePosition(lam, out _, 0.5f, NavMesh.AllAreas), "rintangan awal ikut dibake");
            }
            finally
            {
                Object.Destroy(akar);
                Sesi.Setel();
            }
            yield return null;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator PanggangSekarangSebelumBakeAwalMelakukanBakeSinkron()
        {
            Sesi.Setel();
            var akar = new GameObject("UjiPeta");
            try
            {
                var peta = Peta.Buat(akar.transform, ModeMedan.Jatim);
                Assert.IsFalse(peta.Siap);
                peta.PanggangSekarang();
                Assert.IsTrue(peta.Siap);
                Assert.IsTrue(NavMesh.SamplePosition(Medan.Pusat("malang"), out _, 1f, NavMesh.AllAreas));
            }
            finally
            {
                Object.Destroy(akar);
                Sesi.Setel();
            }
            yield return null;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TanahDipasangSatuMeshPerDaerahDanSedikitDrawCall()
        {
            yield return MulaiJatim();
            var peta = _p.Peta;
            Assert.IsNotNull(peta.AkarDarat);
            Assert.AreEqual(38, peta.AkarDarat.childCount, "satu mesh per daerah");
            foreach (var k in GeometriPeta.Kunci)
            {
                var mr = peta.RendererDarat(k);
                Assert.IsNotNull(mr, k);
                Assert.AreSame(BahanMedan.Tanah, mr.sharedMaterial, "bahan bersama (satu bahan tanah Jatim, paket G)");
                Assert.IsFalse(mr.GetComponent<Collider>() != null, "tanpa collider");
            }
            Assert.IsNotNull(peta.transform.Find("Visual/Laut"));
            Assert.IsNotNull(peta.transform.Find("Visual/Suramadu"));
            Assert.IsNull(peta.transform.Find("Visual/Tanah"), "bidang datar P0 tidak dipakai lagi");
            Assert.AreEqual(40, peta.transform.Find("Visual").GetComponentsInChildren<MeshRenderer>().Length, "38 daerah + laut + jembatan");
        }

        // ------------------------------------------------------------------ adegan Jatim.unity

        [UnityTest, Timeout(600000)]
        public IEnumerator AdeganJatimMemuatBertahapLalu_BalaiDanWargaDiLamongan()
        {
            Sesi.Setel();
            Time.captureFramerate = 60;
            try
            {
                yield return SceneManager.LoadSceneAsync("Jatim");
                yield return null;
                var utama = Utama.Saat;
                Assert.IsNotNull(utama, "adegan Jatim membangun Utama");
                Assert.AreEqual(ModeMedan.Jatim, Sesi.Mode, "penanda adegan mengatur mode");
                Assert.IsTrue(utama.Memuat, "memuat bertahap: dunia belum berisi, layar muat tampil");
                Assert.IsFalse(utama.Peta.Siap);
                Assert.IsNotNull(GameObject.Find("LayarMuat"), "layar muat");
                Assert.AreEqual(0, utama.Dunia.DaftarBangunan.Count);
                var sw = Stopwatch.StartNew();
                int bingkai = 0;
                while (utama.Memuat && bingkai < 3000) { bingkai++; yield return null; }
                sw.Stop();
                Debug.Log("[uji] adegan Jatim siap sesudah " + bingkai + " bingkai (" + sw.ElapsedMilliseconds + " ms nyata)");
                Assert.IsFalse(utama.Memuat, "selesai memuat");
                Assert.IsTrue(utama.Peta.Siap);
                yield return null;
                Assert.IsNull(GameObject.Find("LayarMuat"), "layar muat ditutup");
                int balaiPemain = 0;
                foreach (var b in utama.Dunia.DaftarBangunan) if (b.Tim == utama.Dunia.Pemain) balaiPemain++;   // penghuni (paket C) boleh ada di dunia
                Assert.AreEqual(1, balaiPemain, "balai kota pemain");
                int warga = 0;
                foreach (var u in utama.Dunia.DaftarUnit) if (u.Jenis == "warga" && u.Tim == utama.Dunia.Pemain) warga++;
                Assert.AreEqual(5, warga);
                Assert.IsNotNull(utama.Dunia.AmbilModul("ekonomi"));
                Assert.IsNull(utama.Dunia.AmbilModul("lawan"));
                foreach (var u in utama.Dunia.DaftarUnit)
                    Assert.IsTrue(NavMesh.SamplePosition(u.transform.position, out _, 1f, NavMesh.AllAreas), "unit di atas NavMesh");
            }
            finally
            {
                if (Utama.Saat != null) Object.Destroy(Utama.Saat.gameObject);
                foreach (var akar in SceneManager.GetActiveScene().GetRootGameObjects()) Object.Destroy(akar);
                Time.captureFramerate = 0;
                Sesi.Setel();
            }
            yield return null;
        }
    }
}
