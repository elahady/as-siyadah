using System.Collections.Generic;

namespace AsSiyadah.Suara
{
    /// <summary>Nama peristiwa yang dipancarkan modul tampilan (sama dengan Godot: komentar kepala <c>tampilan.gd</c>).</summary>
    public static class NamaPeristiwa
    {
        public const string Pukul = "pukul";
        public const string Tembak = "tembak";
        public const string Meriam = "meriam";
        public const string KenaUnit = "kena_unit";
        public const string KenaBangunan = "kena_bangunan";
        public const string MatiUnit = "mati_unit";
        public const string Runtuh = "runtuh";
        public const string Ledak = "ledak";
        public const string Bangun = "bangun";
        public const string Tebang = "tebang";
        public const string Tambang = "tambang";
        public const string Petik = "petik";
        public const string SelesaiBangun = "selesai_bangun";
        public const string Latih = "latih";
        public const string NuklirLuncur = "nuklir_luncur";
        public const string NuklirLedak = "nuklir_ledak";
    }

    /// <summary>Satu baris pemetaan peristiwa ke bunyi: klip, volume (dB), dan jeda minimum antar bunyi (detik).</summary>
    public readonly struct EntriBunyi
    {
        public readonly string Klip;
        public readonly float Db;
        public readonly float Jeda;

        public EntriBunyi(string klip, float db, float jeda)
        {
            Klip = klip;
            Db = db;
            Jeda = jeda;
        }
    }

    /// <summary>
    /// Data pemetaan dari <c>suara.gd</c>: konstanta <c>PETA</c>, ukuran kolam, jarak redaman, dan volume musik.
    /// Murni data, tanpa UnityEngine.
    /// </summary>
    public static class PetaBunyi
    {
        /// <summary>Jumlah pemutar efek 3D yang bisa berbunyi bersamaan (<c>KOLAM</c>).</summary>
        public const int KolamEfek = 18;
        /// <summary><c>unit_size</c> AudioStreamPlayer3D: jarak penuh, lalu redaman 1/jarak (inverse distance).</summary>
        public const float JarakPenuh = 14f;
        /// <summary><c>max_distance</c>: di luar jarak ini tidak terdengar.</summary>
        public const float JarakMaks = 100f;
        /// <summary><c>VOLUME_MUSIK</c> (dB) saat campuran penuh.</summary>
        public const float VolumeMusikDb = -15f;
        public const float VolumeSireneDb = -8f;
        /// <summary>Detik musik tetap bernuansa tempur setelah peristiwa tempur biasa.</summary>
        public const float SisaPerangBiasa = 8f;
        /// <summary>Detik musik tetap tempur setelah ledakan nuklir.</summary>
        public const float SisaPerangNuklir = 20f;
        /// <summary>Kecepatan peralihan damai/tempur per detik (<c>delta * 0.35</c>).</summary>
        public const float LajuCampur = 0.35f;
        /// <summary>Faktor peredam musik setelah permainan berakhir.</summary>
        public const float PeredamAkhir = 0.35f;
        public const float JedaPilih = 0.1f;

        /// <summary>peristiwa -> (klip, dB, jeda). Persis <c>PETA</c> pada suara.gd.</summary>
        public static readonly IReadOnlyDictionary<string, EntriBunyi> Peta = new Dictionary<string, EntriBunyi>
        {
            { NamaPeristiwa.Pukul, new EntriBunyi("pukul", -6f, 0.06f) },
            { NamaPeristiwa.Tembak, new EntriBunyi("tembak", -7f, 0.07f) },
            { NamaPeristiwa.Meriam, new EntriBunyi("meriam", -2f, 0.2f) },
            { NamaPeristiwa.KenaUnit, new EntriBunyi("kena_unit", -10f, 0.08f) },
            { NamaPeristiwa.KenaBangunan, new EntriBunyi("kena_bangunan", -8f, 0.1f) },
            { NamaPeristiwa.MatiUnit, new EntriBunyi("mati_unit", -6f, 0.1f) },
            { NamaPeristiwa.Runtuh, new EntriBunyi("runtuh", 0f, 0.3f) },
            { NamaPeristiwa.Ledak, new EntriBunyi("ledak", -1f, 0.2f) },
            { NamaPeristiwa.Bangun, new EntriBunyi("bangun", -9f, 0.12f) },
            { NamaPeristiwa.Tebang, new EntriBunyi("tebang", -10f, 0.15f) },
            { NamaPeristiwa.Tambang, new EntriBunyi("tambang", -12f, 0.15f) },
            { NamaPeristiwa.Petik, new EntriBunyi("petik", -14f, 0.2f) },
            { NamaPeristiwa.SelesaiBangun, new EntriBunyi("selesai_bangun", -4f, 0.3f) },
            { NamaPeristiwa.Latih, new EntriBunyi("latih", -4f, 0.15f) },
        };

        /// <summary>Peristiwa tempur yang memperpanjang musik tempur 8 detik.</summary>
        public static bool PeristiwaTempur(string nama)
        {
            switch (nama)
            {
                case NamaPeristiwa.KenaUnit:
                case NamaPeristiwa.KenaBangunan:
                case NamaPeristiwa.Tembak:
                case NamaPeristiwa.Meriam:
                case NamaPeristiwa.Pukul:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Pesan dunia (<c>dunia.pesan</c>) -> bunyi antarmuka (<c>_pesan</c> Godot): "diserang" -> peringatan,
        /// "mendirikan" (bangunan khas rampung) -> khas, pesan lain -> pesan (kecuali yang memuat "nuklir", sudah dibunyikan sirene/ledak).
        /// </summary>
        public static bool BunyiDariPesan(string teks, out string klip, out float db)
        {
            klip = null;
            db = 0f;
            if (string.IsNullOrEmpty(teks))
            {
                return false;
            }
            if (teks.Contains("diserang"))
            {
                klip = "peringatan";
                db = -6f;
                return true;
            }
            if (teks.Contains("mendirikan"))
            {
                klip = "khas";
                db = -3f;
                return true;
            }
            if (!teks.Contains("nuklir"))
            {
                klip = "pesan";
                db = -8f;
                return true;
            }
            return false;
        }
    }
}
