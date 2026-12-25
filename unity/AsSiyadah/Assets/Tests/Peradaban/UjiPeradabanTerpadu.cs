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
    /// <summary>
    /// Uji gabungan: modul peradaban bersama modul ekonomi, markas, tempur, dan lawan ASLI (bukan tiruan di PermainanPeradaban.cs).
    /// Bangunan khas (landmark) membayar tepat sekali lewat markas asli, warga membangun lewat TugasBangun asli, HUD bahan ekonomi mengikuti,
    /// bonus riset mengalikan laju kumpul ekonomi, nuklir melukai lewat tempur asli, dan lawan komputer mendirikan landmark lewat peradaban.
    /// </summary>
    public class UjiPeradabanTerpadu
    {
        private static readonly string[] Dasar = { "peradaban", "tampilan", "ekonomi", "markas" };
        private static readonly string[] DenganTempur = { "peradaban", "tampilan", "ekonomi", "markas", "tempur" };
        private static readonly string[] DenganLawan = { "peradaban", "tampilan", "ekonomi", "markas", "lawan" };
        private static readonly string[] Lamongan = { "lamongan" };

        private PermainanPeradaban _p;
        private string _berkas;

        [SetUp]
        public void Siapkan()
        {
            _berkas = Path.Combine(Application.temporaryCachePath, "uji_terpadu_" + System.Guid.NewGuid().ToString("N") + ".json");
            ProgresKampanye.Berkas = _berkas;
        }

        [TearDown]
        public void Bersihkan()
        {
            _p?.Selesai();
            _p = null;
            ProgresKampanye.Berkas = null;
            if (File.Exists(_berkas)) File.Delete(_berkas);
        }

        private int Pekerja(string namaTugas)
        {
            int n = 0;
            foreach (var u in _p.Dunia.DaftarUnit)
                if (u.Tim == _p.Saya && u.Jenis == "warga" && u.Tugas != null && u.Tugas.GetType().Name == namaTugas) n++;
            return n;
        }

        private SumberDaya Terdekat(string bahan, Vector3 titik)
        {
            SumberDaya hasil = null;
            foreach (var s in _p.Dunia.DaftarSumber)
                if (s.Bahan == bahan && (hasil == null || Vector3.Distance(s.transform.position, titik) < Vector3.Distance(hasil.transform.position, titik)))
                    hasil = s;
            return hasil;
        }

        // ------------------------------------------------------------------ bangunan khas: ekonomi + markas asli

        [UnityTest, Timeout(900000)]
        public IEnumerator LandmarkMembayarSekaliLewatMarkasAsliDanWargaMembangunnya()
        {
            _p = PermainanPeradaban.Mulai(Lamongan, "tuban", true, Dasar);
            yield return null;
            var dunia = _p.Dunia;
            var per = _p.Per;
            var saya = _p.Saya;
            Assert.IsNotNull(dunia.AmbilModul("markas"), "modul markas asli");
            Assert.IsNotInstanceOf<MarkasTiruan>(dunia.AmbilModul("markas"));
            Assert.AreEqual("AsSiyadah.Markas.Markas", dunia.AmbilModul("markas").GetType().FullName);
            Assert.AreEqual("AsSiyadah.Ekonomi.Ekonomi", dunia.AmbilModul("ekonomi").GetType().FullName);
            Assert.IsInstanceOf<IMarkas>(dunia.AmbilModul("markas"));
            Assert.IsInstanceOf<IEkonomi>(dunia.AmbilModul("ekonomi"));

            PermainanPeradaban.Isi(saya);
            var sebelum = new Dictionary<string, int>(saya.Stok);
            var kaliSebelum = new Dictionary<string, float>();
            foreach (var kv in saya.Pengubah) kaliSebelum[kv.Key] = kv.Value;

            Assert.IsTrue(per.BangunLandmark(saya, "alun_alun"), "Alun-Alun mulai dibangun");
            var proyek = _p.ProyekBelumJadi(saya);
            Assert.IsNotNull(proyek, "kerangka landmark berdiri");
            Assert.AreEqual("alun_alun", proyek.Jenis);
            var biaya = per.BiayaBangun(saya, proyek.Jenis);
            foreach (var bahan in Data.Bahan)
            {
                biaya.TryGetValue(bahan, out int harga);
                Assert.AreEqual(sebelum[bahan] - harga, saya.Stok[bahan], "bayar tepat sekali (markas asli), bahan " + bahan);
            }
            Assert.IsTrue(per.PunyaLandmark(saya, "alun_alun"));
            Assert.IsFalse(per.BangunLandmark(saya, "alun_alun"), "tidak dua Alun-Alun");

            // HUD bahan milik ekonomi asli mengikuti stok yang baru.
            var baris = PermainanPeradaban.CariAnak(_p.Utama.UiAkar, "BarisBahan");
            Assert.IsNotNull(baris, "baris bahan ekonomi");
            StringAssert.Contains("Pangan " + saya.Stok["pangan"], baris.GetComponent<Text>().text);

            // Markas asli menyuruh warga terdekat (paling banyak empat) membangun.
            int pekerja = Pekerja("TugasBangun");
            Assert.That(pekerja, Is.InRange(1, 4), "warga ditugasi membangun landmark (" + pekerja + ")");

            yield return _p.Tunggu(10f);
            Assert.AreEqual(0, per.JumlahLandmarkJadi(saya), "belum rampung");
            Assert.AreEqual(kaliSebelum.TryGetValue("kumpul", out var k0) ? k0 : 1f, saya.Kali("kumpul"), 1e-5f, "bonus baru berlaku setelah rampung");
            Assert.Greater(proyek.Kemajuan, 0f, "warga sungguh membangun");

            float akhir = dunia.Waktu + 180f;
            while (dunia.Waktu < akhir && !proyek.Selesai()) yield return null;
            Assert.AreEqual(1, per.JumlahLandmarkJadi(saya), "warga menyelesaikan landmark");
            Assert.IsTrue(proyek.Selesai());
            yield return _p.Tunggu(2f);
            foreach (var kv in Data.Bangunan[proyek.Jenis].Bonus)
            {
                float lama = kaliSebelum.TryGetValue(kv.Key, out var v) ? v : 1f;
                Assert.AreEqual(lama * kv.Value, saya.Kali(kv.Key), 1e-4f, "bonus landmark " + kv.Key);
            }
            Assert.AreEqual(0, Pekerja("TugasBangun"), "warga bebas lagi setelah rampung");
        }

        [UnityTest]
        public IEnumerator BahanPasTerbayarHabisDanKurangDitolakTanpaMemotongBahan()
        {
            _p = PermainanPeradaban.Mulai(Lamongan, "tuban", true, Dasar);
            yield return null;
            var per = _p.Per;
            var saya = _p.Saya;

            // Kurang satu emas: ditolak, tidak ada yang dipotong, tidak ada kerangka.
            PermainanPeradaban.Kosongkan(saya);
            saya.Stok["pangan"] = 400;
            saya.Stok["emas"] = 199;
            Assert.IsFalse(per.BangunLandmark(saya, "alun_alun"));
            Assert.AreEqual(400, saya.Stok["pangan"]);
            Assert.AreEqual(199, saya.Stok["emas"]);
            Assert.IsNull(_p.ProyekBelumJadi(saya));

            // Pas: terbayar habis.
            saya.Stok["emas"] = 200;
            Assert.IsTrue(per.BangunLandmark(saya, "alun_alun"));
            Assert.AreEqual(0, saya.Stok["pangan"]);
            Assert.AreEqual(0, saya.Stok["emas"]);
            Assert.IsNotNull(_p.ProyekBelumJadi(saya));
        }

        [UnityTest]
        public IEnumerator MarkasAsliMenolakTempatTerhalangTanpaMemotongBahan()
        {
            _p = PermainanPeradaban.Mulai(Lamongan, "tuban", true, Dasar);
            yield return null;
            var per = _p.Per;
            var saya = _p.Saya;
            PermainanPeradaban.Isi(saya);
            var sebelum = new Dictionary<string, int>(saya.Stok);
            var balai = _p.BalaiKota(saya);
            Assert.IsFalse(per.DirikanLandmark(saya, "alun_alun", balai.transform.position), "di atas balai kota sendiri");
            Assert.IsFalse(per.DirikanLandmark(saya, "rumah", balai.transform.position + new Vector3(15, 0, 0)), "bukan landmark");
            Assert.IsNull(_p.ProyekBelumJadi(saya));
            foreach (var bahan in Data.Bahan) Assert.AreEqual(sebelum[bahan], saya.Stok[bahan], "tidak ada bahan terpotong: " + bahan);

        }

        // ------------------------------------------------------------------ riset + ekonomi asli

        [UnityTest, Timeout(900000)]
        public IEnumerator RisetIrigasiMembayarDanMempercepatKumpulEkonomiAsli()
        {
            _p = PermainanPeradaban.Mulai(Lamongan, "tuban", true, Dasar);
            yield return null;
            var dunia = _p.Dunia;
            var per = _p.Per;
            var saya = _p.Saya;
            var eko = (IEkonomi)dunia.AmbilModul("ekonomi");
            PermainanPeradaban.Isi(saya);
            var s = Terdekat("emas", new Vector3(-12, 0, 27));
            s.Isi = 100000;

            // Tanpa bonus: warga baru mengumpulkan 8 detik.
            var w0 = dunia.BuatUnit("warga", saya, s.transform.position + new Vector3(1.6f, 0, 0));
            eko.SuruhKumpul(w0, s);
            yield return _p.Tunggu(8f);
            int tanpa = ((AsSiyadah.Ekonomi.TugasKumpul)w0.Tugas).Muatan;
            w0.Kena(9999);
            yield return null;

            int pangan = saya.Stok["pangan"], kayu = saya.Stok["kayu"];
            Assert.IsTrue(per.Riset(saya, "irigasi"));
            Assert.AreEqual(pangan - 100, saya.Stok["pangan"], "biaya riset terbayar (pangan)");
            Assert.AreEqual(kayu - 100, saya.Stok["kayu"], "biaya riset terbayar (kayu)");
            StringAssert.Contains("Pangan " + saya.Stok["pangan"], PermainanPeradaban.CariAnak(_p.Utama.UiAkar, "BarisBahan").GetComponent<Text>().text);
            yield return _p.Tunggu(31f);
            Assert.IsTrue(saya.Teknologi.Contains("irigasi"));
            Assert.AreEqual(1.15f, saya.Kali("kumpul"), 1e-5f);

            var w1 = dunia.BuatUnit("warga", saya, s.transform.position + new Vector3(1.6f, 0, 0));
            eko.SuruhKumpul(w1, s);
            yield return _p.Tunggu(8f);
            int dengan = ((AsSiyadah.Ekonomi.TugasKumpul)w1.Tugas).Muatan;
            Assert.Greater(dengan, tanpa, $"irigasi mempercepat kumpul: {tanpa} lalu {dengan} dalam 8 detik");
            Assert.LessOrEqual(dengan, tanpa + 2, $"selisih wajar (pengali 1,15): {tanpa} lalu {dengan}");
        }

        // ------------------------------------------------------------------ nuklir + tempur asli

        [UnityTest, Timeout(900000)]
        public IEnumerator NuklirMelukaLewatTempurAsliKawanMaupunLawan()
        {
            _p = PermainanPeradaban.Mulai(Lamongan, "tuban", true, DenganTempur);
            yield return null;
            var dunia = _p.Dunia;
            var per = _p.Per;
            var saya = _p.Saya;
            var lawan = _p.Lawan;
            Assert.AreEqual("AsSiyadah.Tempur.Tempur", dunia.AmbilModul("tempur").GetType().FullName);
            per.BeriTeknologi(saya, "nuklir");
            PermainanPeradaban.Isi(saya);

            var titik = new Vector3(0, 0, 0);
            // Bangunan, bukan unit: tempur asli membuat unit dua pihak saling serang selama 10 detik peringatan.
            var kawan = dunia.BuatBangunan("rumah", saya, new Vector3(5, 0, 0));
            var musuh = dunia.BuatBangunan("rumah", lawan, new Vector3(-5, 0, 0));
            var jauh = dunia.BuatBangunan("rumah", lawan, new Vector3(35, 0, -5));   // jauh dari Roziq (tempur asli membuatnya menyerang bangunan lawan di dekatnya)
            float hpJauh = jauh.Hp;
            float hpKawan = kawan.Hp;
            Assert.IsTrue(per.LuncurkanNuklir(saya, titik));
            yield return _p.Tunggu(Data.Nuklir.Jatuh - 1f);
            Assert.AreEqual(hpKawan, kawan.Hp, "belum meledak selama peringatan");
            yield return _p.Tunggu(2.5f);
            Assert.IsFalse(Entitas.Sah(kawan), "rumah kawan di dekat pusat ikut hancur (luka 943)");
            Assert.IsFalse(Entitas.Sah(musuh), "rumah lawan di dekat pusat hancur");
            Assert.IsTrue(Entitas.Sah(jauh) && jauh.Hp == hpJauh, "di luar radius tidak terluka (hidup=" + Entitas.Sah(jauh) + ", hp=" + (jauh != null ? jauh.Hp : -1) + " dari " + hpJauh + ")");
        }

        // ------------------------------------------------------------------ akhir pertempuran: layar tempur asli + tombol peradaban

        [UnityTest]
        public IEnumerator TombolKembaliKePetaTerjangkauKlikDiAtasLayarAkhirTempurAsli()
        {
            _p = PermainanPeradaban.Mulai(Lamongan, "tuban", true, DenganTempur);
            yield return null;
            var dunia = _p.Dunia;
            dunia.Akhiri(true);
            yield return null;
            Assert.Contains("tuban", Sesi.Dikuasai, "daerah direbut");
            var layar = PermainanPeradaban.CariAnak(_p.Utama.UiAkar, "LayarAkhir");
            var tombol = PermainanPeradaban.CariAnak(_p.Utama.UiAkar, "TombolKembaliKePeta");
            Assert.IsNotNull(layar, "layar MENANG milik tempur asli");
            Assert.IsNotNull(tombol, "tombol Kembali ke peta milik peradaban");
            Assert.IsNotNull(UnityEngine.EventSystems.EventSystem.current, "EventSystem ada");
            var rt = (RectTransform)tombol;
            var layarTitik = RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(rt.rect.center));
            var data = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = layarTitik };
            var hasil = new List<UnityEngine.EventSystems.RaycastResult>();
            UnityEngine.EventSystems.EventSystem.current.RaycastAll(data, hasil);
            Assert.Greater(hasil.Count, 0, "ada yang terkena sinar di " + layarTitik);
            Assert.IsTrue(hasil[0].gameObject == tombol.gameObject || hasil[0].gameObject.transform.IsChildOf(tombol),
                "yang paling atas di tombol adalah tombol itu sendiri, bukan " + hasil[0].gameObject.name);
        }

        // ------------------------------------------------------------------ lawan komputer asli

        [UnityTest, Timeout(1800000)]
        public IEnumerator LawanAsliMendirikanLandmarkLewatPeradabanDanMarkasAsli()
        {
            _p = PermainanPeradaban.Mulai(Lamongan, "tuban", true, DenganLawan);
            yield return null;
            var dunia = _p.Dunia;
            var per = _p.Per;
            var lawan = _p.Lawan;
            Assert.AreEqual("AsSiyadah.Lawan.Lawan", dunia.AmbilModul("lawan").GetType().FullName);
            PermainanPeradaban.Isi(lawan);

            // Tuban (tingkat 1): lawan mulai mendirikan landmark pertama (Alun-Alun) setelah 225 detik; landmark 60 detik.
            float akhir = dunia.Waktu + 420f;
            bool mulai = false;
            while (dunia.Waktu < akhir && per.JumlahLandmarkJadi(lawan) < 1)
            {
                if (!mulai && per.PunyaLandmark(lawan, "alun_alun")) mulai = true;
                // Jaga bahan tetap cukup supaya yang diuji adalah alurnya, bukan ekonomi lawan.
                if (dunia.Waktu % 30f < 0.05f) PermainanPeradaban.Isi(lawan);
                yield return null;
            }
            Assert.IsTrue(mulai || per.JumlahLandmarkJadi(lawan) >= 1, "lawan memulai Alun-Alun lewat peradaban");
            Assert.AreEqual(1, per.JumlahLandmarkJadi(lawan), "landmark lawan rampung dibangun wargnya lewat markas asli");
        }
    }
}
