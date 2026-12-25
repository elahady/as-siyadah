using System;
using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kontrak;
using UnityEngine;

namespace AsSiyadah.Tests
{
    // Modul tiruan yang mengimplementasikan antarmuka kontrak. "Eksplisit": tidak ikut pemasangan otomatis permainan sungguhan;
    // dipasang uji lewat HarnaPertempuran.PasangTiruan(nama). Nama modul sama dengan modul asli supaya lawan menemukannya
    // lewat Dunia.AmbilModul("ekonomi") as IEkonomi dan seterusnya.

    [UrutanModul(10, Nama = "ekonomi", Eksplisit = true)]
    public sealed class EkonomiTiruan : Modul, IEkonomi
    {
        public readonly List<(Unit unit, string bahan)> Panggilan = new List<(Unit, string)>();

        public void SuruhKumpul(Unit unit, SumberDaya sumber)
        {
            Panggilan.Add((unit, sumber.Bahan));
            unit.BeriTugas(new TugasSibuk());   // warga yang sedang mengumpulkan = punya tugas
        }
    }

    [UrutanModul(20, Nama = "markas", Eksplisit = true)]
    public sealed class MarkasTiruan : Modul, IMarkas
    {
        public readonly List<string> Didirikan = new List<string>();
        public readonly List<(Bangunan bangunan, string jenis)> Dilatih = new List<(Bangunan, string)>();
        public bool Antre;
        public bool Izin = true;

        public bool TempatBoleh(Tim pemilik, string jenis, Vector3 titik) => Izin;

        public Bangunan Dirikan(Tim pemilik, string jenis, Vector3 titik, IReadOnlyList<Unit> pekerja)
        {
            Didirikan.Add(jenis);
            return null;
        }

        public IReadOnlyList<Bangunan> DirikanTembok(Tim pemilik, Vector3 awal, Vector3 akhir, IReadOnlyList<Unit> pekerja) => null;

        public bool Latih(Bangunan bangunan, string jenisUnit)
        {
            Dilatih.Add((bangunan, jenisUnit));
            return true;
        }

        public bool AdaAntrean(Bangunan bangunan) => Antre;

        // Anggota tambahan IMarkas (ditambah agent markas): tiruan ini tidak memakainya.
        public void BatalLatih(Bangunan bangunan) { }
        public int PopAntrean(Tim pemilik) => 0;
        public IReadOnlyDictionary<string, int> BiayaBangunan(Tim pemilik, string jenis) => new Dictionary<string, int>();
        public IReadOnlyDictionary<string, int> BiayaLatih(Tim pemilik, string jenisUnit) => new Dictionary<string, int>();
        public Tugas BuatTugasBangun(Bangunan bangunan) => null;
        public bool Naik(Unit penembak, Bangunan tembok) => false;
        public void Turun(Unit unit) { }
        public Unit Penghuni(Bangunan tembok) => null;
    }

    [UrutanModul(30, Nama = "tempur", Eksplisit = true)]
    public sealed class TempurTiruan : Modul, ITempur
    {
        public readonly List<(int jumlah, Vector3 titik)> SerangJalanDipanggil = new List<(int, Vector3)>();

        public float Jangkauan(Unit unit) => 0f;
        public Entitas CariUntuk(Unit unit) => null;
        public void BeriLuka(Entitas target, float luka, Entitas asal) { }

        public void SerangJalan(IReadOnlyList<Unit> kelompok, Vector3 titik)
        {
            SerangJalanDipanggil.Add((kelompok.Count, titik));
            foreach (var u in kelompok) u.PerintahJalan(titik);
        }
    }

    [UrutanModul(50, Nama = "peradaban", Eksplisit = true)]
    public sealed class PeradabanTiruan : Modul, IPeradaban
    {
        public event Action<Vector3, float> NuklirLuncur;
        public event Action<Vector3> NuklirJatuh;

        public bool LandmarkAda;
        public bool BangunBerhasil;
        public bool RisetBerhasil = true;
        public bool NuklirSiap;
        public readonly List<string> BangunDipanggil = new List<string>();   // jenis landmark yang diminta lawan
        public readonly List<string> RisetDipanggil = new List<string>();
        public readonly List<Vector3> NuklirDiluncurkan = new List<Vector3>();

        public bool PunyaLandmark(Tim tim, string jenis) => LandmarkAda;
        public bool BangunLandmark(Tim tim, string jenis) { BangunDipanggil.Add(jenis); return BangunBerhasil; }
        public bool Riset(Tim tim, string nama) { RisetDipanggil.Add(nama); return RisetBerhasil; }
        public bool DirikanLandmark(Tim tim, string jenis, Vector3 titik) => false;
        public void BeriTeknologi(Tim tim, string nama) { }
        public bool BisaNuklir(Tim tim) => NuklirSiap;

        public bool LuncurkanNuklir(Tim tim, Vector3 titik)
        {
            NuklirDiluncurkan.Add(titik);
            NuklirLuncur?.Invoke(titik, 10f);
            return true;
        }
    }
}
