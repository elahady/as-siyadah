using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using AsSiyadah.Inti;
using UnityEngine;

namespace AsSiyadah.Kampanye
{
    /// <summary>
    /// Aturan dan simpanan progres kampanye (bagian statis kampanye.gd): daerah yang dikuasai, boleh tidaknya
    /// diserang, simpan dan muat. Keadaan yang hidup antar adegan ada di <see cref="Sesi.Dikuasai"/> dan <see cref="Sesi.DaerahLawan"/>.
    /// </summary>
    public static class ProgresKampanye
    {
        [Serializable]
        private sealed class IsiBerkas
        {
            public List<string> dikuasai;
        }

        private static string _berkas;
        private static readonly Regex KunciLarik = new Regex(@"""dikuasai""\s*:\s*\[", RegexOptions.Compiled);

        /// <summary>Berkas simpanan (Godot: user://kampanye.json); uji menggantinya supaya progres asli tidak tertimpa.</summary>
        public static string Berkas
        {
            get => _berkas ?? Path.Combine(Application.persistentDataPath, "kampanye.json");
            set => _berkas = value;
        }

        public static void Simpan()
        {
            try
            {
                var folder = Path.GetDirectoryName(Berkas);
                if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
                File.WriteAllText(Berkas, JsonUtility.ToJson(new IsiBerkas { dikuasai = new List<string>(Sesi.Dikuasai) }));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            {
                Debug.LogWarning("Progres tidak bisa disimpan: " + Berkas + " (" + e.Message + ")");
            }
        }

        /// <summary>Muat progres. Berkas hilang atau rusak: keadaan Sesi dibiarkan. "lamongan" selalu ada; nama tak dikenal dibuang.</summary>
        public static void Muat()
        {
            IsiBerkas isi;
            try
            {
                if (!File.Exists(Berkas)) return;
                string teks = File.ReadAllText(Berkas);
                // JsonUtility mengisi daftar kosong untuk kunci yang hilang; Godot membiarkan keadaan bila "dikuasai" bukan larik.
                if (!KunciLarik.IsMatch(teks)) return;
                isi = JsonUtility.FromJson<IsiBerkas>(teks);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException || e is NotSupportedException)
            {
                return;
            }
            if (isi == null || isi.dikuasai == null) return;
            var daftar = new List<string> { "lamongan" };
            foreach (var nama in isi.dikuasai)
                if (nama != null && Data.Daerah.Ada(nama) && !daftar.Contains(nama)) daftar.Add(nama);
            Sesi.Dikuasai = daftar;
        }

        public static void Rebut(string nama)
        {
            if (Data.Daerah.Ada(nama) && !Sesi.Dikuasai.Contains(nama)) Sesi.Dikuasai.Add(nama);
            Simpan();
        }

        public static void MulaiUlang()
        {
            Sesi.Dikuasai = new List<string> { "lamongan" };
            Simpan();
        }

        /// <summary>Harus bertetangga dengan daerah yang dikuasai, dan syaratnya (bila ada) terpenuhi.</summary>
        public static bool BisaDiserang(string nama)
        {
            if (!Data.Daerah.Ada(nama) || Sesi.Dikuasai.Contains(nama)) return false;
            var d = Data.Daerah[nama];
            foreach (var perlu in d.Syarat)
                if (!Sesi.Dikuasai.Contains(perlu)) return false;
            foreach (var milik in Sesi.Dikuasai)
                if (Contains(Data.Daerah[milik].Tetangga, nama)) return true;
            return false;
        }

        public const string PesanKunciBos = "Kuasai dulu semua daerah lain di Jawa Timur.";

        /// <summary>Status satu kata untuk daftar tetangga dan label peta: "milikmu", "serang", atau "terkunci".</summary>
        public static string StatusSingkat(string nama)
        {
            if (Sesi.Dikuasai.Contains(nama)) return "milikmu";
            return BisaDiserang(nama) ? "serang" : "terkunci";
        }

        /// <summary>
        /// Daerah yang bisa diserang dan paling dekat dengan Lamongan (BFS lewat Tetangga; seri menurut urutan tetangga).
        /// "lamongan" bila tak ada yang bisa diserang (semua sudah dikuasai).
        /// </summary>
        public static string DaerahTerdekat()
        {
            var lihat = new HashSet<string> { PenyambungDaerah.Awal };
            var antre = new Queue<string>();
            antre.Enqueue(PenyambungDaerah.Awal);
            while (antre.Count > 0)
            {
                var k = antre.Dequeue();
                foreach (var t in Data.Daerah[k].Tetangga)
                {
                    if (!lihat.Add(t)) continue;
                    if (BisaDiserang(t)) return t;
                    antre.Enqueue(t);
                }
            }
            return PenyambungDaerah.Awal;
        }

        private static bool Contains(IReadOnlyList<string> daftar, string nama)
        {
            for (int i = 0; i < daftar.Count; i++) if (daftar[i] == nama) return true;
            return false;
        }

        /// <summary>Padanan _teks_bonus: "laju latih +25%, darah bangunan +30%".</summary>
        public static string TeksBonus(IReadOnlyDictionary<string, float> bonus)
        {
            var bagian = new List<string>();
            foreach (var kv in bonus)
                bagian.Add(NamaPengubah(kv.Key) + " " + Persen(kv.Value));
            return string.Join(", ", bagian);
        }

        /// <summary>Nama pengubah untuk pemain (kunci Godot ke teks).</summary>
        public static string NamaPengubah(string kunci)
        {
            switch (kunci)
            {
                case "latih": return "laju latih";
                case "pulih": return "laju pulih";
                case "hp_bangunan": return "darah bangunan";
                case "biaya_bangunan": return "biaya bangunan";
                case "biaya_minyak": return "biaya minyak";
                case "serang": return "serangan";
                case "kumpul": return "laju kumpul";
                default: return kunci;
            }
        }

        /// <summary>"%+d%%" % roundi((pengali - 1) * 100); roundi membulatkan menjauhi nol.</summary>
        public static string Persen(float pengali)
        {
            int n = (int)Math.Round((pengali - 1.0) * 100.0, MidpointRounding.AwayFromZero);
            return (n >= 0 ? "+" : "-") + Math.Abs(n) + "%";
        }
    }
}
