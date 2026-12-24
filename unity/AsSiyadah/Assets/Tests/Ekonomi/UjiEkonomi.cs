using System.Collections;
using System.Collections.Generic;
using AsSiyadah.Ekonomi;
using AsSiyadah.Inti;
using AsSiyadah.Kontrak;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace AsSiyadah.Tests
{
    /// <summary>
    /// Padanan uji/uji_ekonomi.gd. Seperti Godot: mode uji (tanpa modul lain), lalu hanya modul ekonomi yang dipasang.
    /// Tiap uji membangun dunia baru (Godot memakai satu dunia berurutan; hasilnya tidak saling bergantung).
    /// </summary>
    public class UjiEkonomi
    {
        private PermainanUji _p;
        private Dunia _dunia;
        private Ekonomi.Ekonomi _eko;
        private Bangunan _balai;

        [UnitySetUp]
        public IEnumerator Siapkan()
        {
            _p = PermainanUji.Mulai(modeUji: true);
            _dunia = _p.Dunia;
            yield return null;
            Bubarkan();
            _balai = _dunia.BuatBangunan("balai_kota", _dunia.Pemain, new Vector3(0, 0, 36));
            _dunia.BuatBangunan("balai_kota", _dunia.Musuh, new Vector3(0, 0, -38));
            var pasang = PenemuModul.PasangSemua(_dunia, _p.Utama.UiAkar, _p.Utama.transform, t => t.Nama == "ekonomi");
            Assert.AreEqual(1, pasang.Count, "tepat satu modul ekonomi ditemukan");
            _eko = (Ekonomi.Ekonomi)pasang[0];
            _p.Peta.PanggangSekarang();
            yield return Tunggu(0.2f);
        }

        [TearDown]
        public void Bersihkan() => _p?.Selesai();

        [UnityTest]
        public IEnumerator DimuatOtomatisOlehUtama()
        {
            // Godot: utama.tscn tanpa mode uji memuat modul ekonomi. Di sini: pertempuran penuh dengan semua modul yang ditemukan.
            _p.Selesai();
            yield return null;
            _p = PermainanUji.Mulai(modeUji: false);
            yield return Tunggu(1f);
            var modul = _p.Dunia.AmbilModul("ekonomi");
            Assert.IsNotNull(modul, "modul ekonomi dimuat Utama");
            Assert.IsInstanceOf<IEkonomi>(modul, "modul ekonomi mengimplementasikan IEkonomi");
            Assert.AreEqual("ekonomi", modul.NamaModul);
            Assert.IsInstanceOf<Ekonomi.Ekonomi>(modul);
        }

        [Test]
        public void SumberDiletakkanBebasRintangan()
        {
            var peta = _p.Peta;
            int terhalang = 0;
            foreach (var s in _dunia.DaftarSumber)
            {
                var t = peta.TitikJalan(s.transform.position);
                var titik = new Vector2(s.transform.position.x, s.transform.position.z);
                bool diBatu = false;
                foreach (var r in peta.Rintangan)
                    if (Geo.Tumbuh(r, s.Radius).Contains(titik)) { diBatu = true; break; }
                if (diBatu || Geo.JarakDatar(t, s.transform.position) > 0.5f)
                {
                    terhalang++;
                    Debug.Log($"terhalang: {s.Bahan} {s.transform.position}");
                }
            }
            Assert.AreEqual(0, terhalang, $"{_dunia.DaftarSumber.Count} sumber bebas rintangan");

            foreach (float z in new[] { 36f, -38f })
                foreach (var bahan in new[] { "pangan", "kayu", "emas", "batu" })
                {
                    bool ada = false;
                    foreach (var s in _dunia.DaftarSumber)
                        if (s.Bahan == bahan && Vector3.Distance(s.transform.position, new Vector3(0, 0, z)) < 20f) { ada = true; break; }
                    Assert.IsTrue(ada, $"{bahan} ada di dekat markas z={z}");
                }
            int minyak = 0;
            bool uranium = false;
            foreach (var s in _dunia.DaftarSumber)
            {
                if (s.Bahan == "minyak") minyak += s.Isi;
                if (s.Bahan == "uranium") uranium = true;
            }
            Assert.AreEqual(Data.Daerah[Sesi.DaerahLawan].Minyak, minyak, "minyak sesuai daerah lawan");
            Assert.IsTrue(uranium, "uranium ada di tengah");
        }

        [Test]
        public void JumlahDanIsiSumberSamaDenganGodot()
        {
            // Setiap titik menghasilkan dua sumber (sisi pemain dan cerminnya); dihitung per bahan.
            var jumlah = new Dictionary<string, int>();
            var isi = new Dictionary<string, int>();
            foreach (var s in _dunia.DaftarSumber)
            {
                jumlah[s.Bahan] = jumlah.GetValueOrDefault(s.Bahan) + 1;
                isi[s.Bahan] = isi.GetValueOrDefault(s.Bahan) + s.Isi;
            }
            Assert.AreEqual(2 * (5 + 2), jumlah["pangan"]);
            Assert.AreEqual(2 * (7 + 2), jumlah["kayu"]);
            Assert.AreEqual(2 * (3 + 1), jumlah["emas"]);
            Assert.AreEqual(2 * (3 + 1), jumlah["batu"]);
            Assert.AreEqual(2, jumlah["uranium"]);
            Assert.AreEqual(2 * (5 * 150 + 2 * 200), isi["pangan"]);
            Assert.AreEqual(2 * (7 * 120 + 200 * 2), isi["kayu"]);
            Assert.AreEqual(2 * (3 * 400 + 600), isi["emas"]);
            Assert.AreEqual(2 * (3 * 300 + 500), isi["batu"]);
            // Cermin: setiap sumber sisi pemain punya pasangan di z' = -2 - z.
            foreach (var s in _dunia.DaftarSumber)
            {
                var p = s.transform.position;
                if (s.Bahan == "minyak") continue;
                bool pasangan = false;
                foreach (var t in _dunia.DaftarSumber)
                    if (t != s && t.Bahan == s.Bahan && Mathf.Abs(t.transform.position.x - p.x) < 1e-4f
                        && Mathf.Abs(t.transform.position.z - (Ekonomi.Ekonomi.CerminZ - p.z)) < 1e-4f) { pasangan = true; break; }
                Assert.IsTrue(pasangan, $"{s.Bahan} {p} punya pasangan cermin");
            }
        }

        /// <summary>Empat bahan dan kedua tim: stok bertambah, warga bolak-balik sendiri.</summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator WargaMenyetorBahanKeDuaTim()
        {
            var warga = new List<Unit>();
            var bahan = new[] { "pangan", "kayu", "emas", "batu" };
            var awal = new Dictionary<string, int>[2];
            foreach (var tim in _dunia.DaftarTim)
            {
                float z = tim.Id == Tim.Pemain ? 30f : -32f;
                var markas = new Vector3(0, 0, tim.Id == Tim.Pemain ? 36f : -38f);
                awal[tim.Id] = new Dictionary<string, int>(tim.Stok);
                for (int i = 0; i < bahan.Length * 2; i++)
                {
                    var w = _dunia.BuatUnit("warga", tim, new Vector3(i * 1.2f - 4.2f, 0, z));
                    warga.Add(w);
                    _eko.SuruhKumpul(w, Terdekat(bahan[i % 4], markas));
                }
            }
            yield return Tunggu(90f);
            foreach (var tim in _dunia.DaftarTim)
                foreach (var b in bahan)
                {
                    int tambah = tim.Stok[b] - awal[tim.Id][b];
                    // dua warga, 90 detik: minimal dua kali setor per warga
                    Assert.GreaterOrEqual(tambah, 40, $"{tim.Nama}: stok {b} bertambah {tambah}");
                }
            foreach (var w in warga) Assert.IsInstanceOf<TugasKumpul>(w.Tugas, "semua warga masih bekerja");
            var p = _dunia.Pemain;
            var teks = _eko.Baris.text;
            Assert.IsTrue(teks.Contains($"Pangan {p.Stok["pangan"]}") && teks.Contains($"Penduduk {p.Pop}/{p.PopBatas}"), "HUD: " + teks);
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator SumberHabisWargaPindahLaluBerhenti()
        {
            var s = Terdekat("pangan", new Vector3(-10, 0, 36));
            s.Isi = 4;
            var w = _dunia.BuatUnit("warga", _dunia.Pemain, new Vector3(-6, 0, 34));
            _eko.SuruhKumpul(w, s);
            int awal = _dunia.Pemain.Stok["pangan"];
            yield return Tunggu(40f);
            var t = w.Tugas as TugasKumpul;
            Assert.IsTrue(s == null, "sumber yang habis hilang");
            Assert.IsNotNull(t);
            Assert.IsTrue(t.Sumber != null && t.Sumber.Bahan == "pangan", "warga pindah ke sumber pangan lain");
            Assert.GreaterOrEqual(_dunia.Pemain.Stok["pangan"] - awal, 10, $"setoran berlanjut setelah pindah (+{_dunia.Pemain.Stok["pangan"] - awal})");

            // Semua sumber sejenis habis: muatan terakhir diantar, lalu berhenti bekerja.
            var tersisa = t.Sumber;
            foreach (var x in Salin(_dunia.DaftarSumber))
                if (x.Bahan == "pangan" && x != tersisa) x.Ambil(x.Isi);
            tersisa.Isi = 3;
            awal = _dunia.Pemain.Stok["pangan"];
            int muatan = t.Muatan;
            yield return Tunggu(40f);
            Assert.IsNull(w.Tugas, "tanpa sumber sejenis, tugas selesai");
            int disetor = _dunia.Pemain.Stok["pangan"] - awal;
            Assert.AreEqual(muatan + 3, disetor, $"seluruh sisa disetor ({disetor} dari {muatan + 3})");
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator PengubahKumpulMengalikanLaju()
        {
            var hasil = new List<int>();
            foreach (float pengali in new[] { 1f, 2f })
            {
                _dunia.Pemain.Pengubah[KunciPengubah.Kumpul] = pengali;
                var s = Terdekat("emas", new Vector3(-12, 0, 27));
                var w = _dunia.BuatUnit("warga", _dunia.Pemain, s.transform.position + new Vector3(1.6f, 0, 0));
                _eko.SuruhKumpul(w, s);
                yield return Tunggu(4f);
                hasil.Add(((TugasKumpul)w.Tugas).Muatan);
                Bubarkan();
                yield return null;
            }
            _dunia.Pemain.Pengubah.Remove(KunciPengubah.Kumpul);
            Assert.IsTrue(hasil[0] >= 3 && hasil[1] >= hasil[0] * 2 - 1, $"pengubah kumpul: {hasil[0]} lalu {hasil[1]} dalam 4 detik");
        }

        [UnityTest]
        public IEnumerator KlikKananDiSumber()
        {
            var w = _dunia.BuatUnit("warga", _dunia.Pemain, new Vector3(4, 0, 30));
            var p = _dunia.BuatUnit("prajurit", _dunia.Pemain, new Vector3(6, 0, 30));
            var s = Terdekat("batu", new Vector3(12, 0, 27));
            var kelompok = new List<Unit> { w, p };
            var tentara = new List<Unit> { p };
            var perintah = _dunia.PenanganPerintah[0];
            Assert.IsFalse(perintah(kelompok, new Vector3(0, 0, 20)), "klik tanah kosong tidak diambil");
            Assert.IsFalse(perintah(tentara, s.transform.position), "prajurit saja: jalan biasa");
            Assert.IsTrue(perintah(kelompok, s.transform.position + new Vector3(0.5f, 0, 0.5f)), "klik sumber dengan warga diambil");
            Assert.IsTrue(w.Tugas is TugasKumpul && p.Tugas == null && p.Berjalan, "warga mengumpulkan, prajurit berjalan");
            yield return Tunggu(1f);
        }

        [UnityTest]
        public IEnumerator KlikKananDenganMusuhDiAtasSumberDiserahkan()
        {
            var w = _dunia.BuatUnit("warga", _dunia.Pemain, new Vector3(4, 0, 30));
            var s = Terdekat("batu", new Vector3(12, 0, 27));
            _dunia.BuatUnit("prajurit", _dunia.Musuh, s.transform.position + new Vector3(0.2f, 0, 0));
            yield return null;
            var perintah = _dunia.PenanganPerintah[0];
            Assert.IsFalse(perintah(new List<Unit> { w }, s.transform.position), "musuh di atas sumber: modul tempur yang menangani");
            Assert.IsNull(w.Tugas);
        }

        [Test]
        public void SuruhKumpulMengabaikanUnitLainDanSumberKosong()
        {
            var p = _dunia.BuatUnit("prajurit", _dunia.Pemain, new Vector3(4, 0, 30));
            var w = _dunia.BuatUnit("warga", _dunia.Pemain, new Vector3(2, 0, 30));
            var s = Terdekat("batu", new Vector3(12, 0, 27));
            _eko.SuruhKumpul(p, s);
            Assert.IsNull(p.Tugas, "prajurit tidak mengumpulkan");
            int isiLama = s.Isi;
            s.Isi = 0;
            _eko.SuruhKumpul(w, s);
            Assert.IsNull(w.Tugas, "sumber kosong diabaikan");
            s.Isi = isiLama;

            // Ganti ke sumber sejenis: muatan dipertahankan; beda bahan: muatan dibuang.
            _eko.SuruhKumpul(w, s);
            var lama = (TugasKumpul)w.Tugas;
            lama.Muatan = 7;
            var s2 = Terdekat("batu", new Vector3(14.5f, 0, 27));
            _eko.SuruhKumpul(w, s2);
            Assert.AreEqual(7, ((TugasKumpul)w.Tugas).Muatan, "muatan batu dibawa ke sumber batu lain");
            _eko.SuruhKumpul(w, Terdekat("emas", new Vector3(-12, 0, 27)));
            Assert.AreEqual(0, ((TugasKumpul)w.Tugas).Muatan, "beda bahan: mulai dari nol");
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator TanpaBalaiKotaMuatanDitahan()
        {
            _balai.Kena(99999);
            var s = Terdekat("batu", new Vector3(12, 0, 27));
            var w = _dunia.BuatUnit("warga", _dunia.Pemain, s.transform.position + new Vector3(-1.6f, 0, 0));
            _eko.SuruhKumpul(w, s);
            int awal = _dunia.Pemain.Stok["batu"];
            yield return Tunggu(20f);
            Assert.IsTrue(_dunia.Pemain.Stok["batu"] == awal && ((TugasKumpul)w.Tugas).Muatan == 10, "tanpa balai kota: muatan ditahan");
            _dunia.BuatBangunan("balai_kota", _dunia.Pemain, new Vector3(0, 0, 36));
            _p.Peta.PanggangSekarang();
            yield return Tunggu(20f);
            Assert.GreaterOrEqual(_dunia.Pemain.Stok["batu"], awal + 10, "balai kota baru: muatan disetor");
        }

        [UnityTest]
        public IEnumerator BarisBahanDiPojokKiriAtas()
        {
            yield return null;
            var rt = _p.Utama.UiAkar.Find("BarisBahan") as RectTransform;
            Assert.IsNotNull(rt, "GameObject bernama BarisBahan langsung di bawah akar UI");
            var teks = rt.GetComponent<Text>();
            Assert.IsFalse(teks.raycastTarget, "tidak menelan klik");
            Assert.AreEqual(new Vector2(0, 1), rt.anchorMin);
            Assert.AreEqual(new Vector2(0, 1), rt.anchorMax);
            Assert.AreEqual(12f, rt.anchoredPosition.x, 1e-3f);
            float atas = -rt.anchoredPosition.y, bawah = atas + rt.sizeDelta.y;   // jarak dari tepi atas kanvas
            Assert.GreaterOrEqual(atas, 0f);
            Assert.LessOrEqual(bawah, 36f, "y = 0..36 dari atas");
            var p = _dunia.Pemain;
            Assert.AreEqual($"Pangan {p.Stok["pangan"]}     Kayu {p.Stok["kayu"]}     Emas {p.Stok["emas"]}     Batu {p.Stok["batu"]}     Minyak {p.Stok["minyak"]}     Uranium {p.Stok["uranium"]}     Penduduk {p.Pop}/{p.PopBatas}", teks.text);
            _dunia.Pemain.Tambah("emas", 25);
            Assert.IsTrue(teks.text.Contains($"Emas {p.Stok["emas"]}"), "label menyegarkan diri saat tim berubah");
        }

        // ------------------------------------------------------------------ bantuan

        private SumberDaya Terdekat(string bahan, Vector3 titik)
        {
            SumberDaya hasil = null;
            foreach (var s in _dunia.DaftarSumber)
                if (s.Bahan == bahan && (hasil == null || Vector3.Distance(s.transform.position, titik) < Vector3.Distance(hasil.transform.position, titik)))
                    hasil = s;
            return hasil;
        }

        private static List<SumberDaya> Salin(DaftarAman<SumberDaya> d)
        {
            var l = new List<SumberDaya>();
            foreach (var x in d) l.Add(x);
            return l;
        }

        private void Bubarkan()
        {
            var daftar = new List<Unit>();
            foreach (var u in _dunia.DaftarUnit) daftar.Add(u);
            foreach (var u in daftar) u.Kena(9999);
        }

        private static IEnumerator Tunggu(float detik) => PermainanUji.Bingkai(Mathf.RoundToInt(detik * 60f));
    }
}
