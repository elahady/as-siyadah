using System.Collections;
using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kontrak;
using AsSiyadah.Tempur;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using TempurModul = AsSiyadah.Tempur.Tempur;

namespace AsSiyadah.Tests
{
    /// <summary>
    /// Padanan uji/uji_tempur.gd (tahap 4). Godot menjalankannya sebagai satu skenario panjang; di sini tiap bagian
    /// adalah uji sendiri dengan dunia baru (dua balai kota di sudut, tempur terpasang, tanpa modul lain).
    /// </summary>
    public class UjiTempur : DasarUjiTempur
    {
        [UnityTest, Timeout(300000)]
        public IEnumerator SerangJarakDekat_PukulanPertamaSerangKaliPengubah_LaluSasaranMati()
        {
            yield return Siapkan();
            Dunia.Pemain.Pengubah["serang"] = 2f;
            var a = Dunia.BuatUnit("prajurit", Dunia.Pemain, new Vector3(-5, 0, 10));
            var w = Dunia.BuatUnit("warga", Dunia.Musuh, new Vector3(5, 0, 10));
            Tempur.Serang(a, w);
            yield return TungguSampai(() => w != null && w.Hp < w.HpMaks, 6f);
            Assert.IsTrue(w != null && w.Hp == 20f, "pukulan pertama = serang x kali(serang) (hp " + (w != null ? w.Hp : -1f) + ")");
            yield return Tunggu(3f);
            Assert.IsTrue(w == null || !w.Hidup, "sasaran mati");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator SerangOtomatis_PrajuritMenyerangSendiri_WargaTidak()
        {
            yield return Siapkan();
            var p = Dunia.BuatUnit("prajurit", Dunia.Pemain, new Vector3(0, 0, 8));
            var warga = Dunia.BuatUnit("warga", Dunia.Pemain, new Vector3(3, 0, 8));
            var target = Dunia.BuatUnit("warga", Dunia.Musuh, new Vector3(0, 0, 14));
            yield return Tunggu(0.5f);
            Assert.IsNotNull(p.Tugas, "prajurit menyerang sendiri musuh dekat");
            Assert.IsInstanceOf<TugasSerang>(p.Tugas);
            Assert.IsNull(warga.Tugas, "warga tidak menyerang sendiri");
            yield return Tunggu(8f);
            Assert.IsTrue(target == null || !target.Hidup, "musuh dekat mati");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Penembak_MemakaiPeluruDanTidakMajuDalamJangkauan()
        {
            yield return Siapkan();
            var t = Dunia.BuatUnit("penembak", Dunia.Pemain, new Vector3(0, 0, 8));
            var s = Dunia.BuatUnit("warga", Dunia.Musuh, new Vector3(0, 0, 16));
            yield return Tunggu(1f);
            Assert.IsTrue(s != null && s.Hp < s.HpMaks, "penembak melukai dari jauh");
            Assert.Less(Vector3.Distance(t.Posisi, new Vector3(0, 0, 8)), 1.5f, "penembak tidak maju (dalam jangkauan)");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Menara_Menembak()
        {
            yield return Siapkan();
            var menara = Dunia.BuatBangunan("menara", Dunia.Pemain, new Vector3(0, 0, 20));
            var k = Dunia.BuatUnit("warga", Dunia.Musuh, new Vector3(0, 0, 30));
            yield return Tunggu(1f);
            Assert.IsTrue(k != null && k.Hp < k.HpMaks, "menara menembak");
            Assert.Greater(menara.Meta.Angka("siap_pada", 0f), 0f, "menara menandai siap_pada");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Pulih_BelumSebelumJeda_PelanSesudahnya()
        {
            yield return Siapkan();
            var q = Dunia.BuatUnit("prajurit", Dunia.Pemain, new Vector3(0, 0, 10));
            Tempur.BeriLuka(q, 30f, null);
            yield return Tunggu(5f);
            Assert.AreEqual(60f, q.Hp, "belum pulih sebelum jeda");
            yield return Tunggu(10f);
            Assert.Greater(q.Hp, 60f, "pulih pelan setelah lama tak diserang (" + q.Hp + ")");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Meriam_KaliBangunan_LaluBangunanHancur()
        {
            yield return Siapkan();
            var rumah = Dunia.BuatBangunan("rumah", Dunia.Musuh, new Vector3(12, 0, 12));
            var m = Dunia.BuatUnit("meriam", Dunia.Pemain, new Vector3(0, 0, 12));
            Tempur.Serang(m, rumah);
            yield return TungguSampai(() => rumah.Hp < rumah.HpMaks, 3f);
            Assert.AreEqual(300f - 210f, rumah.Hp, "kali_bangunan meriam (" + rumah.Hp + ")");
            yield return Tunggu(7f);
            Assert.IsTrue(rumah == null || !rumah.Hidup, "bangunan hancur");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator KlikKananPadaMusuh_DanSerangJalan()
        {
            yield return Siapkan();
            var r = Dunia.BuatUnit("prajurit", Dunia.Pemain, new Vector3(-20, 0, 8));
            var jauh = Dunia.BuatUnit("warga", Dunia.Musuh, new Vector3(20, 0, 8));
            var kel = Kel(r);
            Assert.IsTrue(Dunia.PenanganPerintah[0](kel, jauh.Posisi), "klik kanan pada musuh ditangani");
            Assert.IsFalse(Dunia.PenanganPerintah[0](kel, new Vector3(0, 0, 25)), "klik tanah dibiarkan");
            r.BeriTugas(null);
            Tempur.SerangJalan(kel, new Vector3(30, 0, 8));
            yield return Tunggu(16f);
            Assert.IsTrue(jauh == null || !jauh.Hidup, "serang jalan menyerang musuh di jalan");
            Assert.Less(Vector3.Distance(r.Posisi, new Vector3(30, 0, 8)), 3.5f, "lalu lanjut ke tujuan");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator SerangJalan_WargaHanyaBerjalan()
        {
            yield return Siapkan();
            var w = Dunia.BuatUnit("warga", Dunia.Pemain, new Vector3(-20, 0, 8));
            var p = Dunia.BuatUnit("prajurit", Dunia.Pemain, new Vector3(-22, 0, 8));
            Tempur.SerangJalan(Kel(w, p), new Vector3(-10, 0, 8));
            Assert.IsNull(w.Tugas, "warga tanpa tugas serang jalan");
            Assert.IsTrue(w.Berjalan, "warga berjalan");
            Assert.IsInstanceOf<TugasSerangJalan>(p.Tugas, "prajurit serang jalan");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TombolSerangJalan_MemakaiModeKlikKananSekali()
        {
            yield return Siapkan();
            var w = Dunia.BuatUnit("warga", Dunia.Pemain, new Vector3(-20, 0, 8));
            var p = Dunia.BuatUnit("prajurit", Dunia.Pemain, new Vector3(-22, 0, 8));
            var hasil = new List<Aksi>();

            foreach (var pa in Dunia.PenyediaAksi) pa(new List<Entitas> { w }, hasil);
            Assert.AreEqual(0, hasil.Count, "warga saja: tak ada tombol Serang Jalan");

            foreach (var pa in Dunia.PenyediaAksi) pa(new List<Entitas> { p }, hasil);
            Assert.AreEqual(1, hasil.Count);
            Assert.AreEqual("Serang Jalan", hasil[0].Teks);
            hasil[0].Panggil();
            hasil.Clear();
            foreach (var pa in Dunia.PenyediaAksi) pa(new List<Entitas> { p }, hasil);
            Assert.AreEqual("Serang Jalan: klik kanan", hasil[0].Teks);

            Assert.IsTrue(Dunia.PenanganPerintah[0](Kel(p), new Vector3(-10, 0, 8)), "klik kanan di tanah ditangani dalam mode serang jalan");
            Assert.IsInstanceOf<TugasSerangJalan>(p.Tugas);
            hasil.Clear();
            foreach (var pa in Dunia.PenyediaAksi) pa(new List<Entitas> { p }, hasil);
            Assert.AreEqual("Serang Jalan", hasil[0].Teks, "mode kembali mati sesudah satu klik");
            yield return null;
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Tembok_JarakDekatTidakMemukulUnitDiAtasnya_MenyerangRuasnya()
        {
            yield return Siapkan();
            var penembak = Dunia.BuatUnit("penembak", Dunia.Musuh, new Vector3(0, 0, 13));
            var tembok = Dunia.BuatBangunan("tembok", Dunia.Musuh, new Vector3(0, 0, 14));
            yield return Tunggu(0.2f);
            penembak.Naik(tembok);
            var pedang = Dunia.BuatUnit("prajurit", Dunia.Pemain, new Vector3(0, 0, 11));
            Tempur.Serang(pedang, penembak);
            yield return Tunggu(3f);
            Assert.IsTrue(penembak != null && penembak.Hp == penembak.HpMaks, "jarak dekat tidak memukul unit di tembok");
            Assert.IsTrue(tembok.Hp < tembok.HpMaks, "jarak dekat beralih menyerang temboknya");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator MenangDanKalah_LayarAkhirDenganMainLagi()
        {
            yield return Siapkan();
            var hasil = new List<bool>();
            Dunia.Selesai += m => hasil.Add(m);
            var sisa = Dunia.BuatUnit("warga", Dunia.Musuh, new Vector3(0, 0, -20));
            BalaiMusuh.Kena(99999f);
            Assert.AreEqual(0, hasil.Count, "belum menang selama masih ada unit musuh");
            Tempur.BeriLuka(sisa, 999f, null);
            CollectionAssert.AreEqual(new[] { true }, hasil, "menang bila unit dan bangunan musuh habis");
            var layar = H.Utama.UiAkar.Find(LayarAkhir.Nama);
            Assert.IsNotNull(layar, "layar akhir tampil");
            Assert.IsNotNull(layar.Find(LayarAkhir.JalurKotak), "layar akhir memakai DialogHasil");
            Assert.AreEqual("MENANG", layar.Find(LayarAkhir.JalurKotak + "/Judul").GetComponent<UnityEngine.UI.Text>().text);
            Assert.AreEqual("[ MAIN LAGI ]", layar.Find(LayarAkhir.JalurKotak + "/MainLagi").GetComponentInChildren<UnityEngine.UI.Text>().text);
            Assert.IsNotNull(layar.Find(LayarAkhir.JalurKotak + "/MainLagi").GetComponent<UnityEngine.UI.Button>());
            Assert.AreEqual("WAKTU", layar.Find(LayarAkhir.JalurKotak + "/Tabel/Baris_0/Label").GetComponent<UnityEngine.UI.Text>().text);
            Assert.AreEqual("UNIT HILANG", layar.Find(LayarAkhir.JalurKotak + "/Tabel/Baris_1/Label").GetComponent<UnityEngine.UI.Text>().text);

            Dunia.Berakhir = false;
            Object.DestroyImmediate(layar.gameObject);
            Dunia.BuatUnit("warga", Dunia.Musuh, new Vector3(0, 0, -20));
            BalaiPemain.Kena(99999f);
            CollectionAssert.AreEqual(new[] { true, false }, hasil, "kalah bila unit dan bangunan pemain habis");
            Assert.AreEqual("KALAH", H.Utama.UiAkar.Find(LayarAkhir.Nama).Find(LayarAkhir.JalurKotak + "/Judul").GetComponent<UnityEngine.UI.Text>().text);
        }

        // ------------------------------------------------------------ meta untuk modul tampilan

        [UnityTest, Timeout(300000)]
        public IEnumerator Meta_SiapPadaDanKenaPada_NamaDanArtiSamaDenganGodot()
        {
            yield return Siapkan();
            var a = Dunia.BuatUnit("prajurit", Dunia.Pemain, new Vector3(-1, 0, 10));
            var w = Dunia.BuatUnit("warga", Dunia.Musuh, new Vector3(1, 0, 10));
            Assert.IsFalse(a.Meta.Ada("siap_pada"), "belum pernah menyerang: meta belum ada (bawaan 0)");
            Assert.IsFalse(w.Meta.Ada("kena_pada"));
            Tempur.Serang(a, w);
            yield return TungguSampai(() => w != null && w.Hp < w.HpMaks, 4f);
            double waktuPukul = Tempur.Waktu;
            Assert.IsTrue(a.Meta.Ada("siap_pada") && w.Meta.Ada("kena_pada"));
            Assert.AreEqual(waktuPukul, w.Meta.Angka("kena_pada", -1f), 0.05, "kena_pada = jam modul tempur saat luka");
            Assert.AreEqual(waktuPukul + 1.2, a.Meta.Angka("siap_pada", 0f), 0.05, "siap_pada = jam + jeda (prajurit 1,2 s)");
            Assert.Greater(a.Meta.Angka("siap_pada", 0f), 0f);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator Kontrak_ITempur_DiaksesLewatDunia()
        {
            yield return Siapkan();
            var itempur = Dunia.AmbilModul("tempur") as ITempur;
            Assert.IsNotNull(itempur, "Dunia.AmbilModul(\"tempur\") as ITempur");
            var p = Dunia.BuatUnit("penembak", Dunia.Pemain, new Vector3(0, 0, 8));
            Assert.AreEqual(10f, itempur.Jangkauan(p));
            var s = Dunia.BuatUnit("warga", Dunia.Musuh, new Vector3(0, 0, 14));
            Assert.AreSame(s, itempur.CariUntuk(p), "musuh terdekat yang layak diserang");
            itempur.BeriLuka(s, 10f, null);
            Assert.AreEqual(30f, s.Hp);
            yield return null;
        }

        // ------------------------------------------------------------ bar darah

        [UnityTest, Timeout(300000)]
        public IEnumerator BarDarah_TampilUntukYangTerlukaAtauTerpilih()
        {
            yield return Siapkan();
            var bar = H.Utama.UiAkar.GetComponentInChildren<BarDarah>();
            Assert.IsNotNull(bar, "bar darah terpasang di UI");
            var u = Dunia.BuatUnit("prajurit", Dunia.Pemain, new Vector3(0, 0, 14));
            yield return Tunggu(0.2f);
            Assert.AreEqual(0, bar.JumlahTampil, "darah penuh dan tak terpilih: tanpa bar");
            Tempur.BeriLuka(u, 30f, null);
            yield return Tunggu(0.2f);
            Assert.AreEqual(1, bar.JumlahTampil, "terluka: satu bar");
            u.Terpilih = true;
            u.Pulihkan(1000f);
            yield return Tunggu(0.2f);
            Assert.AreEqual(1, bar.JumlahTampil, "terpilih: tetap ada bar walau penuh");
        }
    }
}
