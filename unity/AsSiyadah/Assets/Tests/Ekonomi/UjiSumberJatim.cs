using System;
using System.Collections;
using AsSiyadah.Ekonomi;
using AsSiyadah.Inti;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AsSiyadah.Tests
{
    /// <summary>Sumber daya medan Jatim (paket E) di dunia sungguhan: warga Lamongan memanen, pembuatan malas, hitungan objek terkendali.</summary>
    public sealed class UjiSumberJatim
    {
        private PermainanUji _p;

        [TearDown]
        public void Bersihkan() => _p?.Selesai();

        private static IEnumerator Tunggu(float detik) => PermainanUji.Bingkai(Mathf.RoundToInt(detik * 60f));

        private static SumberDaya Terdekat(Dunia d, string bahan, Vector3 dari)
        {
            SumberDaya hasil = null;
            float terbaik = float.MaxValue;
            foreach (var s in d.DaftarSumber)
                if (s != null && s.Bahan == bahan)
                {
                    float j = Geo.JarakDatar(s.transform.position, dari);
                    if (j < terbaik) { terbaik = j; hasil = s; }
                }
            return hasil;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator AwalPermainanAdaSumberLengkapDanWargaBisaMemanen()
        {
            _p = PermainanUji.Mulai(modeUji: false, ModeMedan.Jatim);
            yield return PermainanUji.Bingkai(10);
            var d = _p.Dunia;
            var balai = Medan.Pusat("lamongan");
            var pemelihara = PemeliharaSumber.Saat;
            Assert.IsNotNull(pemelihara, "pemelihara berjalan di medan Jatim");
            Assert.IsTrue(pemelihara.Aktif("lamongan"));

            var dekat = new System.Collections.Generic.Dictionary<string, int>();
            foreach (var s in d.DaftarSumber)
                if (Geo.JarakDatar(s.transform.position, balai) <= 60f)
                {
                    dekat.TryGetValue(s.Bahan, out int n);
                    dekat[s.Bahan] = n + 1;
                }
            foreach (var b in new[] { "pangan", "kayu", "emas", "batu" })
                Assert.IsTrue(dekat.ContainsKey(b), "dalam 60 m dari balai ada " + b);
            Assert.GreaterOrEqual(d.DaftarSumber.Count, 20);

            var eko = (Ekonomi.Ekonomi)d.AmbilModul("ekonomi");
            Unit warga = null;
            foreach (var u in d.DaftarUnit) if (u.Jenis == "warga" && u.Tim == d.Pemain) { warga = u; break; }
            Assert.IsNotNull(warga);
            var kayu = Terdekat(d, "kayu", warga.transform.position);
            Assert.IsNotNull(kayu);
            int awal = d.Pemain.Stok["kayu"];
            eko.SuruhKumpul(warga, kayu);
            yield return Tunggu(45f);
            Assert.Greater(d.Pemain.Stok["kayu"], awal, "warga Lamongan memanen dan menyetor kayu di awal permainan");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator HitunganObjekTerkendaliDanDaerahJauhBangunLaluTidur()
        {
            _p = PermainanUji.Mulai(modeUji: false, ModeMedan.Jatim);
            yield return PermainanUji.Bingkai(10);
            var d = _p.Dunia;
            var pem = PemeliharaSumber.Saat;
            int awal = d.DaftarSumber.Count;
            Assert.Less(awal, SebarSumber.BatasObjek);
            Assert.Less(awal, SebarSumber.Total(), "sebagian besar sumber hanya data");
            Assert.AreEqual(awal, pem.ObjekAktif);
            Assert.AreEqual(0, pem.HidupDi("banyuwangi"), "daerah jauh (±1200 m) tidak punya objek");
            Assert.IsFalse(pem.Aktif("banyuwangi"));

            // pasukan pemain tiba di Banyuwangi: sumbernya dibuat
            var pusat = Medan.Pusat("banyuwangi");
            var pengintai = d.BuatUnit("prajurit", d.Pemain, pusat);
            pem.Langkah(0.6f);
            Assert.IsTrue(pem.Aktif("banyuwangi"));
            int jumlahBanyuwangi = SebarSumber.Titik("banyuwangi").Count;
            Assert.AreEqual(jumlahBanyuwangi, pem.HidupDi("banyuwangi"));
            Assert.LessOrEqual(pem.ObjekAktif, SebarSumber.BatasObjek);
            Assert.AreEqual(pem.ObjekAktif, d.DaftarSumber.Count, "objek hidup = isi DaftarSumber");

            // panen sebagian dan habiskan satu: tersimpan saat tidur
            SumberDaya sebagian = null, habis = null;
            foreach (var s in d.DaftarSumber)
            {
                if (Medan.DaerahDi(s.transform.position) != "banyuwangi") continue;
                if (sebagian == null) sebagian = s; else if (habis == null) habis = s;
            }
            var posSebagian = sebagian.transform.position;
            var posHabis = habis.transform.position;
            sebagian.Ambil(7);
            int sisaSebagian = sebagian.Isi;
            habis.Ambil(1000000);
            yield return null;   // Destroy berlaku akhir bingkai

            // pasukan pergi: sesudah jeda tidur objeknya dihancurkan
            d.Lepas(pengintai);
            for (int i = 0; i < 12; i++) pem.Langkah(0.6f);   // ±7 detik: belum tidur
            Assert.IsTrue(pem.Aktif("banyuwangi"), "belum lewat jeda tidur");
            for (int i = 0; i < 12; i++) pem.Langkah(0.6f);   // ±14 detik
            Assert.IsFalse(pem.Aktif("banyuwangi"));
            yield return null;
            Assert.AreEqual(0, pem.HidupDi("banyuwangi"));
            Assert.AreEqual(awal, d.DaftarSumber.Count, "hitungan kembali ke awal");

            // kembali: sisa panen bertahan, yang habis tidak muncul lagi
            var kembali = d.BuatUnit("prajurit", d.Pemain, pusat);
            pem.Langkah(0.6f);
            yield return null;
            Assert.AreEqual(jumlahBanyuwangi - 1, pem.HidupDi("banyuwangi"), "sumber yang habis tidak dibuat lagi");
            bool adaSebagian = false, adaHabis = false;
            foreach (var s in d.DaftarSumber)
            {
                if (Geo.JarakDatar(s.transform.position, posSebagian) < 0.01f) { adaSebagian = true; Assert.AreEqual(sisaSebagian, s.Isi, "sisa panen bertahan"); }
                if (Geo.JarakDatar(s.transform.position, posHabis) < 0.01f) adaHabis = true;
            }
            Assert.IsTrue(adaSebagian);
            Assert.IsFalse(adaHabis);
            d.Lepas(kembali);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator AktifkanDanRedamPaketLainMengendalikanDaerah()
        {
            _p = PermainanUji.Mulai(modeUji: false, ModeMedan.Jatim);
            yield return PermainanUji.Bingkai(5);
            var d = _p.Dunia;
            var pem = PemeliharaSumber.Saat;
            SebarSumber.Aktifkan("sumenep");
            Assert.AreEqual(SebarSumber.Titik("sumenep").Count, pem.HidupDi("sumenep"));
            for (int i = 0; i < 60; i++) pem.Langkah(0.6f);   // ditahan: tidak diredam oleh jarak
            Assert.IsTrue(pem.Aktif("sumenep"));
            SebarSumber.Redam("sumenep");
            Assert.AreEqual(0, pem.HidupDi("sumenep"));
            Assert.IsFalse(pem.Aktif("sumenep"));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator PemeriksaanJarakTanpaAlokasi()
        {
            _p = PermainanUji.Mulai(modeUji: false, ModeMedan.Jatim);
            yield return PermainanUji.Bingkai(10);
            var pem = PemeliharaSumber.Saat;
            for (int i = 0; i < 4; i++) pem.Langkah(0.6f);   // pemanasan
            long sebelum = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 20; i++) pem.Langkah(0.6f);
            long selisih = GC.GetAllocatedBytesForCurrentThread() - sebelum;
            Debug.Log("[uji] alokasi 20 pemeriksaan jarak sumber: " + selisih + " byte");
            Assert.LessOrEqual(selisih, 1024, "pemeriksaan jarak hampir tanpa alokasi");
        }
    }
}
