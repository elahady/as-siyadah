using System.Collections.Generic;
using UnityEngine;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// SEMENTARA (agen logika): isi enam daerah lama persis seperti sebelum peta 38 daerah, supaya penyambung di
    /// <see cref="PenyambungDaerah"/> bisa dikerjakan. Agen isi menimpa berkas ini dengan 38 entri. Tetangga, Tingkat, dan Syarat
    /// tidak diisi di sini: ditimpa penyambung.
    /// </summary>
    public static class IsiDaerahJatim
    {
        private static Dictionary<string, int> B(params (string, int)[] isi)
        {
            var d = new Dictionary<string, int>();
            foreach (var (k, v) in isi) d[k] = v;
            return d;
        }

        private static Dictionary<string, float> F(params (string, float)[] isi)
        {
            var d = new Dictionary<string, float>();
            foreach (var (k, v) in isi) d[k] = v;
            return d;
        }

        public static List<DataDaerah> Buat()
        {
            var daftar = new List<DataDaerah>
            {
                new DataDaerah { Kunci = "lamongan", Nama = "Lamongan", Komoditas = "Lele dan bandeng", Cerita = "Joko Tingkir", Bonus = F(("latih", 1.25f)), Warna = new Color(0.1f, 0.55f, 0.3f), Minyak = 0, Bekal = B(), Khas = new DataKhas { Nama = "Tambak Lele", Info = "Tambak menghasilkan pangan terus-menerus.", Jenis = "pangan", Nilai = 0.5f } },
                new DataDaerah { Kunci = "tuban", Nama = "Tuban", Komoditas = "Siwalan", Cerita = "Ranggalawe", Bonus = F(("pulih", 2.0f)), Warna = new Color(0.15f, 0.35f, 0.75f), Minyak = 600, Bekal = B(("pangan", 100), ("kayu", 50)), Khas = new DataKhas { Nama = "Amuk Ranggalawe", Info = "Begitu bangunannya rusak parah, serangan naik 30%.", Jenis = "amuk" } },
                new DataDaerah { Kunci = "gresik", Nama = "Gresik", Komoditas = "Semen", Cerita = "Nyai Ageng Pinatih", Bonus = F(("hp_bangunan", 1.3f)), Warna = new Color(0.75f, 0.65f, 0.15f), Minyak = 600, Bekal = B(("batu", 150), ("emas", 50)), Khas = new DataKhas { Nama = "Bandar Dagang", Info = "Pelabuhan dagang menghasilkan emas terus-menerus.", Jenis = "emas", Nilai = 1.0f } },
                new DataDaerah { Kunci = "bojonegoro", Nama = "Bojonegoro", Komoditas = "Jati", Cerita = "Angling Dharma", Bonus = F(("biaya_bangunan", 0.8f)), Warna = new Color(0.5f, 0.3f, 0.12f), Minyak = 2000, Bekal = B(("kayu", 150), ("minyak", 100)), Khas = new DataKhas { Nama = "Aji Angling Dharma", Info = "Pasukan memulihkan diri perlahan.", Jenis = "pulih", Nilai = 1.5f } },
                new DataDaerah { Kunci = "jombang", Nama = "Jombang", Komoditas = "Tebu", Cerita = "Kebo Kicak", Bonus = F(("biaya_minyak", 0.75f)), Warna = new Color(0.35f, 0.65f, 0.2f), Minyak = 800, Bekal = B(("pangan", 200)), Khas = new DataKhas { Nama = "Seruduk Kebo Kicak", Info = "Pasukan lebih cepat dan lebih tahan.", Jenis = "perkuat" } },
                new DataDaerah { Kunci = "mojokerto", Nama = "Mojokerto", Komoditas = "Cor kuningan", Cerita = "Majapahit dan Gajah Mada", Bonus = F(("serang", 1.2f)), Warna = new Color(0.7f, 0.15f, 0.1f), Minyak = 1000, Bekal = B(("emas", 200)), Khas = new DataKhas { Nama = "Sumpah Palapa", Info = "Pasukan Bhayangkara datang berkala.", Jenis = "pasukan" } },
            };
            // Pengisi sementara 32 daerah lain (cuma supaya graf tetangga lengkap): TIDAK untuk dimainkan.
            var ada = new HashSet<string>();
            foreach (var d in daftar) ada.Add(d.Kunci);
            foreach (var kunci in new List<string>(TetanggaJatim.Daftar.Keys))
            {
                if (ada.Contains(kunci)) continue;
                daftar.Add(new DataDaerah { Kunci = kunci, Nama = kunci.Replace('_', ' '), Komoditas = "-", Cerita = "-", Bonus = F(("latih", 1.05f)), Warna = new Color(0.5f, 0.5f, 0.5f), Minyak = 0, Bekal = B(), Khas = new DataKhas { Nama = "-", Info = "-" } });
            }
            return daftar;
        }
    }
}
