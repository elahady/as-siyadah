using System.Collections;
using System.Collections.Generic;
using AsSiyadah.Inti;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AsSiyadah.Tests
{
    /// <summary>Modul tiruan A: urutan 1. Eksplisit = tidak ikut pemasangan otomatis permainan sungguhan (hanya uji ini).</summary>
    [UrutanModul(1, Nama = "uji_a", Eksplisit = true)]
    public sealed class ModulTiruanA : Modul
    {
        public static readonly List<string> Catatan = new List<string>();
        public bool Terpasang;
        public Dunia DuniaSaatPasang;
        public RectTransform UiSaatPasang;
        public int PenangananKlik;
        public int FixedUpdateDipanggil;

        public override void Pasang()
        {
            Terpasang = true;
            DuniaSaatPasang = Dunia;
            UiSaatPasang = Ui;
            Catatan.Add("A");
            Dunia.PenanganPerintah.Add((terpilih, titik) =>
            {
                PenangananKlik++;
                return true;
            });
            Dunia.PenyediaAksi.Add((terpilih, hasil) => hasil.Add(new Aksi("Tombol A", () => { }, true, "info A")));
        }

        private void FixedUpdate() => FixedUpdateDipanggil++;
    }

    /// <summary>Modul tiruan B: urutan 2, nama bawaan dari nama kelas ("moduluji" bila Nama dikosongkan; di sini diberi nama).</summary>
    [UrutanModul(2, Nama = "uji_b", Eksplisit = true)]
    public sealed class ModulTiruanB : Modul
    {
        public ModulTiruanA ModulA;

        public override void Pasang()
        {
            ModulTiruanA.Catatan.Add("B");
            ModulA = Dunia.AmbilModul<ModulTiruanA>();   // modul yang urutannya lebih awal sudah terpasang
        }
    }

    public class UjiModul
    {
        private PermainanUji _p;

        [SetUp]
        public void Siapkan() => ModulTiruanA.Catatan.Clear();

        [TearDown]
        public void Bersihkan() => _p?.Selesai();

        [Test]
        public void ModulDitemukanLewatRefleksiMenurutUrutan()
        {
            var semua = PenemuModul.Temukan(termasukEksplisit: true);
            int a = -1, b = -1;
            for (int i = 0; i < semua.Count; i++)
            {
                if (semua[i].Nama == "uji_a") a = i;
                if (semua[i].Nama == "uji_b") b = i;
            }
            Assert.GreaterOrEqual(a, 0, "ModulTiruanA ditemukan");
            Assert.Greater(b, a, "urutan B setelah A");
            Assert.AreEqual(typeof(ModulTiruanA), semua[a].Tipe);
            foreach (var t in PenemuModul.Temukan())
                Assert.IsFalse(t.Eksplisit, "modul eksplisit tidak ikut pemasangan otomatis");
        }

        [UnityTest]
        public IEnumerator ModulDipasangDenganDuniaDanUi()
        {
            _p = PermainanUji.Mulai(modeUji: true);
            yield return null;
            var pasang = PenemuModul.PasangSemua(_p.Dunia, _p.Utama.UiAkar, _p.Utama.transform,
                t => t.Nama.StartsWith("uji_"), termasukEksplisit: true);
            Assert.AreEqual(2, pasang.Count);
            var a = (ModulTiruanA)pasang[0];
            var b = (ModulTiruanB)pasang[1];
            Assert.IsTrue(a.Terpasang, "Pasang() dipanggil");
            Assert.AreSame(_p.Dunia, a.DuniaSaatPasang, "Dunia terisi");
            Assert.AreSame(_p.Utama.UiAkar, a.UiSaatPasang, "akar UI terisi");
            Assert.AreEqual("A,B", string.Join(",", ModulTiruanA.Catatan), "urutan pasang A lalu B");
            Assert.AreSame(a, b.ModulA, "B melihat A lewat Dunia.AmbilModul");
            Assert.AreSame(a, _p.Dunia.AmbilModul("uji_a"));
            Assert.AreEqual("uji_a", a.NamaModul);

            // Titik sambung: penangan klik kanan dan penyedia aksi.
            var unit = _p.Dunia.DaftarUnit[0];
            unit.Terpilih = true;
            _p.Pilihan.PerintahKanan(new Vector3(0, 0, 0));
            Assert.AreEqual(1, a.PenangananKlik, "PenanganPerintah dipanggil dan menang");
            Assert.IsFalse(unit.Berjalan, "penangan menang: unit tidak berjalan otomatis");
            var hasil = new List<Aksi>();
            foreach (var pa in _p.Dunia.PenyediaAksi) pa(new List<Entitas> { unit }, hasil);
            Assert.AreEqual(1, hasil.Count);
            Assert.AreEqual("Tombol A", hasil[0].Teks);

            // FixedUpdate modul ikut berjalan.
            int awal = a.FixedUpdateDipanggil;
            yield return PermainanUji.Bingkai(10);
            Assert.Greater(a.FixedUpdateDipanggil, awal, "FixedUpdate modul berjalan");
        }

        [UnityTest]
        public IEnumerator PanelTombolBawahMemakaiPenyediaAksi()
        {
            _p = PermainanUji.Mulai(modeUji: true);
            yield return null;
            PenemuModul.PasangSemua(_p.Dunia, _p.Utama.UiAkar, _p.Utama.transform, t => t.Nama == "uji_a", termasukEksplisit: true);
            _p.Utama.SegarkanPanel();
            yield return null;
            Assert.AreEqual(1, _p.Utama.PanelTombol.childCount, "satu tombol dari penyedia aksi");
            Assert.AreEqual("Tombol A", _p.Utama.PanelTombol.GetComponentInChildren<UnityEngine.UI.Text>().text);
        }
    }
}
