using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using AsSiyadah.Tempur;
using NUnit.Framework;
using UnityEngine;

namespace AsSiyadah.Tests
{
    /// <summary>Paket D, bagian murni: <see cref="Wilayah"/> (menang, tempat membangun) dan <see cref="HasilAkhir"/>. Tanpa adegan.</summary>
    public sealed class UjiWilayah
    {
        private static Tim Pemain() => new Tim(Tim.Pemain, "Pemain", Color.blue);
        private static Tim Penghuni() => new Tim(Tim.Musuh, "Penghuni", Color.red);

        [SetUp, TearDown]
        public void Reset() => Sesi.Setel();

        [Test]
        public void LengkapHanyaBilaSemuaTigaPuluhDelapanDaerahMilikPemain()
        {
            var w = new Wilayah();
            Assert.IsFalse(w.Lengkap);
            int n = 0;
            foreach (var k in GeometriPeta.Kunci)
            {
                w.Rebut(k);
                n = w.Jumlah;
                Assert.AreEqual(n == Wilayah.Total, w.Lengkap, "jumlah " + n);
            }
            Assert.AreEqual(38, n);
            Assert.IsTrue(w.Lengkap);
        }

        [Test]
        public void SegelBosTerbukaTepatPadaDaerahKetigaPuluhEnamTermasukLamongan()
        {
            var w = new Wilayah();
            var syarat = Data.Daerah["mojokerto"].Syarat;
            Assert.AreEqual(36, syarat.Count);
            Assert.IsTrue(w.Terkunci("mojokerto"));
            int dikuasai = 1;   // Lamongan
            foreach (var s in syarat)
            {
                if (w.Rebut(s)) dikuasai++;
                Assert.AreEqual(dikuasai < 36, w.Terkunci("mojokerto"), "dikuasai " + dikuasai);
            }
            Assert.AreEqual(36, w.Jumlah);
            // Kota Mojokerto bukan syarat: menguasainya (atau tidak) tak mengubah segel, dan baru menjadi ke-37.
            Assert.IsTrue(w.Rebut("kota_mojokerto"));
            Assert.IsFalse(w.Terkunci("mojokerto"));
        }

        [Test]
        public void PemainHanyaBolehMembangunDiDaerahMilik()
        {
            var w = new Wilayah();
            var p = Pemain();
            Assert.IsTrue(w.BolehBangun(p, "lamongan"));
            Assert.IsFalse(w.BolehBangun(p, "tuban"), "belum direbut");
            Assert.IsFalse(w.BolehBangun(p, ""), "laut");
            Assert.IsFalse(w.BolehBangun(p, "tidak_ada"));
            Assert.IsFalse(w.BolehBangun(null, "lamongan"));
            w.Rebut("tuban");
            Assert.IsTrue(w.BolehBangun(p, "tuban"), "sesudah direbut");
        }

        [Test]
        public void PenghuniHanyaBolehMembangunDiDaerahYangBelumDirebut()
        {
            var w = new Wilayah();
            var h = Penghuni();
            Assert.IsFalse(w.BolehBangun(h, "lamongan"));
            Assert.IsTrue(w.BolehBangun(h, "tuban"));
            w.Rebut("tuban");
            Assert.IsFalse(w.BolehBangun(h, "tuban"));
        }

        [Test]
        public void AlasBolehDibangunHanyaBilaSemuaSudutDiDaerahMilik()
        {
            var w = new Wilayah();
            var p = Pemain();
            var lam = Medan.Pusat("lamongan");
            Assert.IsTrue(w.BolehBangunAlas(p, new Rect(lam.x - 2f, lam.z - 2f, 4f, 4f)), "di pusat Lamongan");
            var tuban = Medan.Pusat("tuban");
            Assert.IsFalse(w.BolehBangunAlas(p, new Rect(tuban.x - 2f, tuban.z - 2f, 4f, 4f)), "Tuban belum direbut");
            w.Rebut("tuban");
            Assert.IsTrue(w.BolehBangunAlas(p, new Rect(tuban.x - 2f, tuban.z - 2f, 4f, 4f)), "Tuban sudah direbut");
            // Laut.
            var laut = Medan.DariPeta(new Vector2(10f, 10f));
            Assert.IsFalse(w.BolehBangunAlas(p, new Rect(laut.x - 2f, laut.z - 2f, 4f, 4f)), "laut");
            // Menjorok ke daerah lain: alas besar di titik batas Lamongan/Tuban selalu menyentuh daerah yang belum milik (Gresik).
            var gresik = Medan.Pusat("gresik");
            Assert.IsFalse(w.BolehBangunAlas(p, new Rect(gresik.x - 2f, gresik.z - 2f, 4f, 4f)), "Gresik belum direbut");
            // Alas raksasa yang menutup banyak daerah ditolak.
            Assert.IsFalse(w.BolehBangunAlas(p, new Rect(lam.x - 200f, lam.z - 200f, 400f, 400f)));
        }

        [Test]
        public void HasilAkhirMenyusunTeksStatistik()
        {
            var h = new HasilAkhir { Menang = true, Waktu = 754.9f, UnitHilang = 12, DaerahDikuasai = 38 };
            Assert.AreEqual("12:34", h.WaktuTeks);
            Assert.AreEqual("JAWA TIMUR DIKUASAI", h.Judul);
            var baris = h.Baris();
            Assert.AreEqual(3, baris.Length);
            Assert.AreEqual(("Waktu", "12:34"), baris[0]);
            Assert.AreEqual(("Unit hilang", "12"), baris[1]);
            Assert.AreEqual(("Daerah dikuasai", "38/38"), baris[2]);
            Assert.AreEqual("1:01:01", new HasilAkhir { Waktu = 3661f }.WaktuTeks);
            Assert.AreEqual("00:00", new HasilAkhir { Waktu = -5f }.WaktuTeks);
            Assert.AreEqual("KALAH", new HasilAkhir { Menang = false }.Judul);
        }
    }
}
