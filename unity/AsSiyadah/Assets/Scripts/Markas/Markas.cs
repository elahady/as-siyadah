using System;
using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kontrak;
using UnityEngine;

namespace AsSiyadah.Markas
{
    /// <summary>Satu pesanan di antrean latih (padanan {"jenis", "maju", "biaya"} Godot).</summary>
    public sealed class PesananLatih
    {
        public string Jenis;
        /// <summary>Kemajuan 0..1.</summary>
        public float Maju;
        public Dictionary<string, int> Biaya;
    }

    /// <summary>
    /// Markas (tahap 3) dan tembok (tahap 7): mendirikan bangunan, melatih unit, naik tembok (padanan skrip/modul/markas.gd).
    /// Urutan modul 20. Terbagi menjadi tiga berkas (partial): inti (ini), perintah dan tombol, mode menaruh bangunan.
    /// </summary>
    [UrutanModul(20)]
    public sealed partial class Markas : Modul, IMarkas
    {
        public const int AntreanMaks = 10;
        /// <summary>Tembok menempel ke petak ini supaya rapat.</summary>
        public const float UkuranKotak = 2f;
        /// <summary>Porsi HpMaks saat tembok runtuh dan penghuninya jatuh.</summary>
        public const float LukaJatuh = 0.25f;

        private sealed class Usiran
        {
            public Rect Alas;
            public int Bingkai;
        }

        private static readonly List<PesananLatih> _kosong = new List<PesananLatih>();

        private readonly Dictionary<Bangunan, List<PesananLatih>> _antrean = new Dictionary<Bangunan, List<PesananLatih>>();
        private readonly List<Usiran> _usir = new List<Usiran>();   // menunggu navmesh dipanggang ulang
        private readonly List<Bangunan> _kunciSementara = new List<Bangunan>();

        public override void Pasang()
        {
            Dunia.EntitasHilang += Hilang;
            Dunia.KepemilikanBerubah += Beralih;
            Dunia.PenyediaAksi.Add(IsiAksi);
            Dunia.PenanganPerintah.Add(Perintah);
            PasangTaruh();
        }

        private void OnDestroy()
        {
            if (Dunia != null)
            {
                Dunia.EntitasHilang -= Hilang;
                Dunia.KepemilikanBerubah -= Beralih;
            }
            BersihkanTaruh();
        }

        // ------------------------------------------------------------------ pembulatan seperti Godot

        /// <summary>roundi Godot: setengah dibulatkan menjauhi nol.</summary>
        internal static int Bulatkan(double x) => (int)(x < 0 ? -Math.Floor(-x + 0.5) : Math.Floor(x + 0.5));

        /// <summary>Godot menghitung dengan double: pengali float (0,85f) diubah ke double desimal terdekat (0,85) sebelum dikali.</summary>
        private static double Ganda(float f) => (double)(decimal)f;

        // ------------------------------------------------------------------ mendirikan bangunan

        /// <summary>Biaya bangunan untuk tim itu (dasar x pengali biaya_bangunan, dibulatkan).</summary>
        public Dictionary<string, int> BiayaBangunan(Tim pemilik, string jenis)
        {
            var hasil = new Dictionary<string, int>();
            IsiBiayaBangunan(pemilik, jenis, hasil);
            return hasil;
        }

        private void IsiBiayaBangunan(Tim pemilik, string jenis, Dictionary<string, int> hasil)
        {
            hasil.Clear();
            double kali = Ganda(pemilik.Kali(KunciPengubah.BiayaBangunan));
            foreach (var kv in Data.Bangunan[jenis].Biaya)
                hasil[kv.Key] = Bulatkan(kv.Value * kali);
        }

        IReadOnlyDictionary<string, int> IMarkas.BiayaBangunan(Tim pemilik, string jenis) => BiayaBangunan(pemilik, jenis);

        /// <summary>Titik tempat bangunan akan benar-benar berdiri (snap ke petak; tembok 2 m, lainnya 1 m).</summary>
        public Vector3 Tempel(string jenis, Vector3 titik)
        {
            float petak = jenis == "tembok" ? UkuranKotak : 1f;
            return new Vector3(Mathf.Floor(titik.x / petak + 0.5f) * petak, 0f, Mathf.Floor(titik.z / petak + 0.5f) * petak);
        }

        /// <summary>Apakah tempatnya kosong (biaya tidak diperiksa).</summary>
        public bool TempatBoleh(Tim pemilik, string jenis, Vector3 titik)
        {
            float ukuran = Data.Bangunan[jenis].Ukuran;
            var p = Tempel(jenis, titik);
            var alas = new Rect(p.x - ukuran * 0.5f, p.z - ukuran * 0.5f, ukuran, ukuran);
            if (Dunia.Medan)
            {
                // Medan Jatim: daratan, dalam batas, tanpa rintangan (Peta.AlasBebas) dan hanya di daerah milik tim (Wilayah.BolehBangunAlas).
                if (!Dunia.Peta.AlasBebas(alas, pemilik)) return false;
                if (Dunia.Wilayah != null && !Dunia.Wilayah.BolehBangunAlas(pemilik, alas)) return false;
            }
            else
            {
                float s = Peta.Setengah;
                if (!(alas.x >= -s && alas.y >= -s && alas.x + alas.width <= s && alas.y + alas.height <= s))
                    return false;
                var rintangan = Dunia.Peta.Rintangan;
                for (int i = 0; i < rintangan.Count; i++)
                    if (Geo.Bersilang(rintangan[i], alas)) return false;
            }
            foreach (var sumber in Dunia.DaftarSumber)
                if (TugasBangun.JarakAlas(alas, sumber.transform.position) < sumber.Radius + 0.3f) return false;
            foreach (var u in Dunia.DaftarUnit)
            {
                if (u.Tim == pemilik) continue;
                var up = u.transform.position;
                if (alas.Contains(new Vector2(up.x, up.z))) return false;
            }
            return true;
        }

        public Bangunan Dirikan(Tim pemilik, string jenis, Vector3 titik, IReadOnlyList<Unit> pekerja)
        {
            var b = Taruh(pemilik, jenis, titik);
            if (b != null) Tugaskan(pekerja, pemilik, new[] { b });
            return b;
        }

        /// <summary>Ruas tembok berurutan dari awal ke akhir; tiap ruas bersisian dengan ruas sebelumnya.</summary>
        public List<Vector3> PetakTembok(Vector3 awal, Vector3 akhir)
        {
            int ax = BulatJauhNol(awal.x / UkuranKotak), az = BulatJauhNol(awal.z / UkuranKotak);
            int zx = BulatJauhNol(akhir.x / UkuranKotak), zz = BulatJauhNol(akhir.z / UkuranKotak);
            int jumlahX = Math.Abs(zx - ax), jumlahZ = Math.Abs(zz - az);
            int arahX = Math.Sign(zx - ax), arahZ = Math.Sign(zz - az);
            int kx = ax, kz = az;
            int x = 0, y = 0;
            var hasil = new List<Vector3>();
            while (true)
            {
                hasil.Add(new Vector3(kx * UkuranKotak, 0f, kz * UkuranKotak));
                if (x >= jumlahX && y >= jumlahZ) break;
                if (y >= jumlahZ || (x < jumlahX && (1 + 2 * x) * jumlahZ < (1 + 2 * y) * jumlahX))
                {
                    kx += arahX;
                    x++;
                }
                else
                {
                    kz += arahZ;
                    y++;
                }
            }
            return hasil;
        }

        /// <summary>Vector2.round Godot: setengah dibulatkan menjauhi nol.</summary>
        private static int BulatJauhNol(float x) => Bulatkan(x);

        /// <summary>Menarik tembok memanjang: ruas yang terhalang dilewati, berhenti bila bahan habis.</summary>
        public List<Bangunan> DirikanTembok(Tim pemilik, Vector3 awal, Vector3 akhir, IReadOnlyList<Unit> pekerja)
        {
            var hasil = new List<Bangunan>();
            foreach (var p in PetakTembok(awal, akhir))
            {
                var b = Taruh(pemilik, "tembok", p);
                if (b != null) hasil.Add(b);
            }
            if (hasil.Count > 0) Tugaskan(pekerja, pemilik, hasil);
            return hasil;
        }

        IReadOnlyList<Bangunan> IMarkas.DirikanTembok(Tim pemilik, Vector3 awal, Vector3 akhir, IReadOnlyList<Unit> pekerja)
            => DirikanTembok(pemilik, awal, akhir, pekerja);

        private Bangunan Taruh(Tim pemilik, string jenis, Vector3 titik)
        {
            if (!AturanBangun.Boleh(Dunia, pemilik, jenis) || !TempatBoleh(pemilik, jenis, titik)) return null;
            if (!pemilik.Bayar(BiayaBangunan(pemilik, jenis))) return null;
            var b = Dunia.BuatBangunan(jenis, pemilik, Tempel(jenis, titik), false);
            _usir.Add(new Usiran { Alas = b.Alas(), Bingkai = 3 });
            return b;
        }

        private static void Tugaskan(IReadOnlyList<Unit> pekerja, Tim pemilik, IReadOnlyList<Bangunan> sasaran)
        {
            if (pekerja == null) return;
            for (int i = 0; i < pekerja.Count; i++)
            {
                var u = pekerja[i];
                if (u != null && u.Hidup && u.Tim == pemilik && u.Jenis == "warga")
                    u.BeriTugas(new TugasBangun(sasaran));
            }
        }

        public Tugas BuatTugasBangun(Bangunan bangunan) => new TugasBangun(bangunan);

        // ------------------------------------------------------------------ melatih unit

        public Dictionary<string, int> BiayaLatih(Tim pemilik, string jenis)
        {
            var hasil = new Dictionary<string, int>();
            foreach (var kv in Data.Unit[jenis].Biaya) hasil[kv.Key] = kv.Value;
            if (hasil.ContainsKey("minyak"))
                hasil["minyak"] = Bulatkan(hasil["minyak"] * Ganda(pemilik.Kali(KunciPengubah.BiayaMinyak)));
            return hasil;
        }

        IReadOnlyDictionary<string, int> IMarkas.BiayaLatih(Tim pemilik, string jenisUnit) => BiayaLatih(pemilik, jenisUnit);

        /// <summary>Antrean latih bangunan itu (kosong bila tak ada). Jangan diubah dari luar.</summary>
        public IReadOnlyList<PesananLatih> Antrean(Bangunan b)
            => b != null && _antrean.TryGetValue(b, out var daftar) ? daftar : _kosong;

        public bool AdaAntrean(Bangunan bangunan) => Antrean(bangunan).Count > 0;

        /// <summary>Penduduk yang sedang dipesan di semua antrean milik tim.</summary>
        public int PopAntrean(Tim pemilik)
        {
            int jumlah = 0;
            foreach (var kv in _antrean)
            {
                if (kv.Key.Tim != pemilik) continue;
                foreach (var pesanan in kv.Value) jumlah += Data.Unit[pesanan.Jenis].Pop;
            }
            return jumlah;
        }

        public bool Latih(Bangunan b, string jenisUnit)
        {
            if (b == null || !b.Hidup || !b.Selesai()) return false;
            var d = Data.Unit[jenisUnit];
            var pemilik = b.Tim;
            if (d.Asal != b.Jenis || Antrean(b).Count >= AntreanMaks) return false;
            if (pemilik.Pop + PopAntrean(pemilik) + d.Pop > pemilik.PopBatas) return false;
            var biaya = BiayaLatih(pemilik, jenisUnit);
            if (!pemilik.Bayar(biaya)) return false;
            if (!_antrean.TryGetValue(b, out var daftar))
            {
                daftar = new List<PesananLatih>();
                _antrean[b] = daftar;
            }
            daftar.Add(new PesananLatih { Jenis = jenisUnit, Maju = 0f, Biaya = biaya });
            return true;
        }

        /// <summary>Membatalkan pesanan terakhir; biayanya kembali.</summary>
        public void BatalLatih(Bangunan b)
        {
            if (b == null || !_antrean.TryGetValue(b, out var daftar) || daftar.Count == 0) return;
            var pesanan = daftar[daftar.Count - 1];
            daftar.RemoveAt(daftar.Count - 1);
            Kembalikan(b.Tim, pesanan);
            if (daftar.Count == 0) _antrean.Remove(b);
        }

        private static void Kembalikan(Tim pemilik, PesananLatih pesanan)
        {
            foreach (var kv in pesanan.Biaya) pemilik.Tambah(kv.Key, kv.Value);
        }

        /// <summary>"latih" adalah pengali laju: 1,25 berarti 25% lebih cepat.</summary>
        private void MajukanLatihan(float delta)
        {
            if (_antrean.Count == 0) return;
            _kunciSementara.Clear();
            foreach (var kv in _antrean) _kunciSementara.Add(kv.Key);
            foreach (var b in _kunciSementara)
            {
                if (b == null || !_antrean.TryGetValue(b, out var daftar) || daftar.Count == 0) continue;
                var pesanan = daftar[0];
                var d = Data.Unit[pesanan.Jenis];
                pesanan.Maju = Mathf.Min(1f, pesanan.Maju + delta * b.Tim.Kali(KunciPengubah.Latih) / d.Waktu);
                // Rumah hancur di tengah jalan: unit jadi tetap menunggu tempat.
                if (pesanan.Maju >= 1f && b.Tim.Pop + d.Pop <= b.Tim.PopBatas)
                {
                    daftar.RemoveAt(0);
                    if (daftar.Count == 0) _antrean.Remove(b);
                    Dunia.BuatUnit(pesanan.Jenis, b.Tim, TitikKeluar(b));
                }
            }
        }

        /// <summary>Di depan bangunan (sisi yang menghadap tengah peta), atau sisi lain bila terhalang.</summary>
        public Vector3 TitikKeluar(Bangunan b)
        {
            var alas = b.Alas();
            var p = b.transform.position;
            var depan = new Vector3(p.x, 0f, p.z - Mathf.Sign(p.z + 0.01f) * 10f);
            for (int i = 0; i < 8; i++)
            {
                var calon = TugasBangun.TitikTepi(alas, depan, 1f, i);
                if (Vector3.Distance(Dunia.Peta.TitikJalan(calon), calon) < 1f) return calon;
            }
            return TugasBangun.TitikTepi(alas, depan, 1f);
        }

        /// <summary>
        /// Bangunan berpindah tangan (Dunia.AlihkanKepemilikan): antrean latih milik tim lama dibatalkan dan biayanya dikembalikan
        /// ke tim lama (bukan unit gratis bagi pemilik baru); penembak tim lama turun dari ruas tembok tanpa luka.
        /// </summary>
        private void Beralih(Entitas e, Tim lama)
        {
            if (!(e is Bangunan b)) return;
            if (_antrean.TryGetValue(b, out var daftar))
            {
                foreach (var pesanan in daftar) Kembalikan(lama, pesanan);
                _antrean.Remove(b);
            }
            foreach (var u in Dunia.DaftarUnit)
                if (u != null && u.DiAtas == b && u.Tim != b.Tim) u.Turun();
        }

        private void Hilang(Entitas e)
        {
            if (!(e is Bangunan b)) return;
            if (_antrean.TryGetValue(b, out var daftar))
            {
                foreach (var pesanan in daftar) Kembalikan(b.Tim, pesanan);
                _antrean.Remove(b);
            }
            foreach (var u in Dunia.DaftarUnit)
            {
                if (u == null || u.DiAtas != b) continue;
                u.Turun();
                // Bangunan dilepas (bukan runtuh): penembak turun dengan selamat, tanpa luka jatuh.
                if (!e.Dilepas) u.Kena(u.HpMaks * LukaJatuh);
            }
        }

        // ------------------------------------------------------------------ naik tembok

        public Unit Penghuni(Bangunan tembok)
        {
            foreach (var u in Dunia.DaftarUnit)
                if (u.DiAtas == tembok) return u;
            return null;
        }

        /// <summary>Menyuruh penembak berjalan ke tembok sendiri lalu naik. Berlaku juga untuk komputer.</summary>
        public bool Naik(Unit u, Bangunan tembok)
        {
            if (u == null || !u.Hidup || u.Jenis != "penembak") return false;
            if (tembok == null || !tembok.Hidup || tembok.Jenis != "tembok" || !tembok.Selesai()
                || tembok.Tim != u.Tim || Penghuni(tembok) != null) return false;
            u.BeriTugas(new TugasNaik(tembok, Dunia));
            return true;
        }

        public void Turun(Unit u)
        {
            if (u == null || !u.Hidup) return;
            u.BeriTugas(null);
            u.Turun();
        }

        private readonly HashSet<Bangunan> _dipakai = new HashSet<Bangunan>();

        /// <summary>Ruas kosong yang belum dituju siapa pun, terdekat dari titik.</summary>
        private Bangunan RuasKosong(Tim pemilik, Vector3 titik, float jarakMaks)
        {
            _dipakai.Clear();
            foreach (var u in Dunia.DaftarUnit)
            {
                if (u.DiAtas != null) _dipakai.Add(u.DiAtas);
                else if (u.Tugas is TugasNaik naik && naik.Sasaran != null) _dipakai.Add(naik.Sasaran);
            }
            Bangunan hasil = null;
            float terbaik = jarakMaks;
            foreach (var b in Dunia.DaftarBangunan)
            {
                if (b.Tim != pemilik || b.Jenis != "tembok" || !b.Selesai() || _dipakai.Contains(b)) continue;
                float d = TugasBangun.JarakAlas(b.Alas(), titik);
                if (d < terbaik)
                {
                    terbaik = d;
                    hasil = b;
                }
            }
            return hasil;
        }

        // ------------------------------------------------------------------ tiap langkah fisika

        private void FixedUpdate()
        {
            if (Dunia == null || Dunia.Berakhir) return;
            MajukanLatihan(Time.fixedDeltaTime);
            for (int i = _usir.Count - 1; i >= 0; i--)
            {
                _usir[i].Bingkai--;
                if (_usir[i].Bingkai <= 0)
                {
                    Keluarkan(_usir[i].Alas);
                    _usir.RemoveAt(i);
                }
            }
        }

        /// <summary>Unit yang tertimpa alas bangunan baru disuruh keluar.</summary>
        private void Keluarkan(Rect alas)
        {
            foreach (var u in Dunia.DaftarUnit)
            {
                var p = u.transform.position;
                if (u.Hidup && u.DiAtas == null && alas.Contains(new Vector2(p.x, p.z)))
                    u.PerintahJalan(TugasBangun.TitikTepi(alas, p, 0.8f));
            }
        }
    }
}
