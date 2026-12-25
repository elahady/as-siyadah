using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;

namespace AsSiyadah.Tests
{
    /// <summary>Pembantu uji untuk 38 daerah: memilih daerah menurut tingkat dan menyusun rantai penaklukan yang sah.</summary>
    public static class DaerahUji
    {
        /// <summary>Daerah pertama (urutan katalog) bertingkat tepat <paramref name="tingkat"/>; null bila tidak ada.</summary>
        public static string DenganTingkat(int tingkat)
        {
            foreach (var kv in Data.Daerah) if (kv.Value.Tingkat == tingkat) return kv.Key;
            return null;
        }

        /// <summary>
        /// Rantai penaklukan sah sepanjang <paramref name="jumlah"/> daerah (termasuk Lamongan): tiap daerah baru bisa diserang
        /// dari daerah sebelumnya, urutan dari yang terdekat ke Lamongan. <paramref name="kecuali"/> tidak dimasukkan.
        /// Sesi.Dikuasai dikembalikan seperti semula.
        /// </summary>
        public static List<string> Rantai(int jumlah, string kecuali = null)
        {
            var semula = Sesi.Dikuasai;
            try
            {
                var milik = new List<string> { "lamongan" };
                Sesi.Dikuasai = milik;
                while (milik.Count < jumlah)
                {
                    string berikut = null;
                    foreach (var kunci in Data.Daerah.Kunci)
                        if (kunci != kecuali && ProgresKampanye.BisaDiserang(kunci)) { berikut = kunci; break; }
                    if (berikut == null) break;
                    milik.Add(berikut);
                }
                return new List<string>(milik);
            }
            finally { Sesi.Dikuasai = semula; }
        }
    }
}
