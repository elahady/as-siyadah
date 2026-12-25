using AsSiyadah.Inti;
using UnityEngine;

namespace AsSiyadah.Penghuni
{
    /// <summary>Jumlah tiap jenis bangunan dan pasukan penghuni sebuah daerah pada satu tingkat (balai kota selalu satu, tidak dihitung di sini).</summary>
    public sealed class Resep
    {
        public int Rumah, Barak, Menara, Bengkel, Tembok;
        public int Prajurit, Penembak, Tank, Meriam, GajahMada;

        public int JumlahBangunan => 1 + Rumah + Barak + Menara + Bengkel + Tembok;
        public int JumlahPasukan => Prajurit + Penembak + Tank + Meriam + GajahMada;

        /// <summary>Jumlah menurut kunci jenis ("rumah", "prajurit", ...); 0 bila bukan jenis resep.</summary>
        public int Jumlah(string jenis)
        {
            switch (jenis)
            {
                case "rumah": return Rumah;
                case "barak": return Barak;
                case "menara": return Menara;
                case "bengkel": return Bengkel;
                case "tembok": return Tembok;
                case "prajurit": return Prajurit;
                case "penembak": return Penembak;
                case "tank": return Tank;
                case "meriam": return Meriam;
                case "gajah_mada": return GajahMada;
                default: return 0;
            }
        }
    }

    /// <summary>
    /// Isi markas penghuni menurut tingkat 1-7 (7 = bos Kab. Mojokerto), murni angka (tanpa adegan). Rumus awal dari
    /// docs/RENCANA-MEDAN-JATIM.md 2.5 (belum dimainkan): rumah 1+T/2; barak 1+(T>=3)+(T>=5); bengkel (T>=2)+(T>=6);
    /// menara min(6,T), bos 8; tembok 0 bila T=1 selain itu min(40, 4(T-1)); prajurit 4+3T; penembak max(0,2T-2);
    /// tank max(0,T-4); meriam max(0,T-5); bos + Gajah Mada.
    /// Daerah kecil (kota 8-20 m): <see cref="Skala"/> mengecilkan bangunan non-balai (dikali s) dan pasukan (dikali 0,5+0,5 s).
    /// Ciri khas daerah (<c>Data.Daerah[k].Khas.Jenis</c>) menambah satu hal tetap: pasukan +2 prajurit, perkuat +2 penembak
    /// (mulai tingkat 2), amuk +1 menara, sisanya (bahan, pulih, teks) +1 rumah. Semua komponen tidak turun menurut tingkat.
    /// </summary>
    public static class ResepTingkat
    {
        public const int TingkatMaks = 7;
        public const string KunciBos = "mojokerto";

        /// <summary>Urutan penempatan bangunan non-balai (menara sebelum bengkel supaya pertahanan didahulukan di daerah sempit).</summary>
        public static readonly string[] JenisBangunan = { "rumah", "barak", "menara", "bengkel", "tembok" };
        public static readonly string[] JenisPasukan = { "prajurit", "penembak", "tank", "meriam", "gajah_mada" };

        /// <summary>Jari-jari pakai markas: <c>min(0,85 x jari daerah, 45)</c> meter.</summary>
        public static float JariPakai(string kunci) => Mathf.Min(0.85f * Medan.Jari(kunci), 45f);

        /// <summary>Skala markas 0,2..1: <c>JariPakai/38</c> (daerah dengan jari-jari ≥ 50 m penuh; kota 8-20 m jadi markas mini).</summary>
        public static float Skala(string kunci) => Mathf.Clamp(JariPakai(kunci) / 38f, 0.2f, 1f);

        public static Resep Ambil(string kunci, int tingkat)
        {
            var r = new Resep();
            int t = Mathf.Clamp(tingkat, 0, TingkatMaks);
            if (t == 0) return r;
            bool bos = kunci == KunciBos;
            float s = Skala(kunci);
            float jp = JariPakai(kunci);

            int rumah = 1 + t / 2;
            int barak = 1 + (t >= 3 ? 1 : 0) + (t >= 5 ? 1 : 0);
            int bengkel = (t >= 2 ? 1 : 0) + (t >= 6 ? 1 : 0);
            int menara = bos && t >= TingkatMaks ? 8 : Mathf.Min(6, t);
            int tembok = t == 1 ? 0 : Mathf.Min(40, 4 * (t - 1));
            int prajurit = 4 + 3 * t;
            int penembak = Mathf.Max(0, 2 * t - 2);
            int tank = Mathf.Max(0, t - 4);
            int meriam = Mathf.Max(0, t - 5);

            if (Data.Daerah.CobaAmbil(kunci, out var d) && d.Khas != null)
            {
                switch (d.Khas.Jenis)
                {
                    case "pasukan": prajurit += 2; break;
                    case "perkuat": if (t >= 2) penembak += 2; break;
                    case "amuk": menara += 1; break;
                    default: rumah += 1; break;
                }
            }

            r.Rumah = Kecil(rumah, s, jp >= 12f ? 1 : 0);
            r.Barak = Kecil(barak, s, jp >= 14f ? 1 : 0);
            r.Menara = Kecil(menara, s, jp >= 9f ? 1 : 0);
            r.Bengkel = Kecil(bengkel, s, 0);
            r.Tembok = Kecil(tembok, s, 0);
            float p = 0.5f + 0.5f * s;
            r.Prajurit = Mathf.RoundToInt(prajurit * p);
            r.Penembak = Mathf.RoundToInt(penembak * p);
            r.Tank = Mathf.RoundToInt(tank * p);
            r.Meriam = Mathf.RoundToInt(meriam * p);
            r.GajahMada = bos && t >= TingkatMaks ? 1 : 0;
            return r;
        }

        private static int Kecil(int dasar, float skala, int minimum) =>
            dasar <= 0 ? 0 : Mathf.Max(minimum, Mathf.RoundToInt(dasar * skala));
    }
}
