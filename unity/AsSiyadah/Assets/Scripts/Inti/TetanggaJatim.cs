// DIBUAT OLEH alat/peta-jatim (buat_peta.py / tetangga.py), jangan disunting tangan.
// Batas wilayah: geoBoundaries ADM2 (sumber BPS), lisensi CC BY 3.0 IGO. https://www.geoboundaries.org/
using System.Collections.Generic;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Daftar tetangga 38 kabupaten/kota Jawa Timur: berbagi garis batas darat, ditambah jembatan Suramadu (bangkalan-surabaya).
    /// Hasil audit: deteksi geometri + tabel koreksi di alat/peta-jatim/tetangga.py. Graf simetris dan terhubung.
    /// </summary>
    public static class TetanggaJatim
    {
        public static readonly IReadOnlyDictionary<string, string[]> Daftar = new Dictionary<string, string[]>
        {
            { "bangkalan", new[] { "sampang", "surabaya" } },
            { "banyuwangi", new[] { "bondowoso", "jember", "situbondo" } },
            { "blitar", new[] { "kediri", "kota_blitar", "malang", "tulungagung" } },
            { "bojonegoro", new[] { "jombang", "lamongan", "madiun", "nganjuk", "ngawi", "tuban" } },
            { "bondowoso", new[] { "banyuwangi", "jember", "probolinggo", "situbondo" } },
            { "gresik", new[] { "lamongan", "mojokerto", "sidoarjo", "surabaya" } },
            { "jember", new[] { "banyuwangi", "bondowoso", "lumajang", "probolinggo" } },
            { "jombang", new[] { "bojonegoro", "kediri", "lamongan", "malang", "mojokerto", "nganjuk" } },
            { "kediri", new[] { "blitar", "jombang", "kota_kediri", "malang", "nganjuk", "tulungagung" } },
            { "kota_batu", new[] { "malang", "mojokerto", "pasuruan" } },
            { "kota_blitar", new[] { "blitar" } },
            { "kota_kediri", new[] { "kediri" } },
            { "kota_madiun", new[] { "madiun", "magetan" } },
            { "kota_malang", new[] { "malang" } },
            { "kota_mojokerto", new[] { "mojokerto" } },
            { "kota_pasuruan", new[] { "pasuruan" } },
            { "kota_probolinggo", new[] { "probolinggo" } },
            { "lamongan", new[] { "bojonegoro", "gresik", "jombang", "mojokerto", "tuban" } },
            { "lumajang", new[] { "jember", "malang", "probolinggo" } },
            { "madiun", new[] { "bojonegoro", "kota_madiun", "magetan", "nganjuk", "ngawi", "ponorogo" } },
            { "magetan", new[] { "kota_madiun", "madiun", "ngawi", "ponorogo" } },
            { "malang", new[] { "blitar", "jombang", "kediri", "kota_batu", "kota_malang", "lumajang", "mojokerto", "pasuruan", "probolinggo" } },
            { "mojokerto", new[] { "gresik", "jombang", "kota_batu", "kota_mojokerto", "lamongan", "malang", "pasuruan", "sidoarjo" } },
            { "nganjuk", new[] { "bojonegoro", "jombang", "kediri", "madiun", "ponorogo", "tulungagung" } },
            { "ngawi", new[] { "bojonegoro", "madiun", "magetan" } },
            { "pacitan", new[] { "ponorogo", "trenggalek" } },
            { "pamekasan", new[] { "sampang", "sumenep" } },
            { "pasuruan", new[] { "kota_batu", "kota_pasuruan", "malang", "mojokerto", "probolinggo", "sidoarjo" } },
            { "ponorogo", new[] { "madiun", "magetan", "nganjuk", "pacitan", "trenggalek", "tulungagung" } },
            { "probolinggo", new[] { "bondowoso", "jember", "kota_probolinggo", "lumajang", "malang", "pasuruan", "situbondo" } },
            { "sampang", new[] { "bangkalan", "pamekasan" } },
            { "sidoarjo", new[] { "gresik", "mojokerto", "pasuruan", "surabaya" } },
            { "situbondo", new[] { "banyuwangi", "bondowoso", "probolinggo" } },
            { "sumenep", new[] { "pamekasan" } },
            { "surabaya", new[] { "bangkalan", "gresik", "sidoarjo" } },
            { "trenggalek", new[] { "pacitan", "ponorogo", "tulungagung" } },
            { "tuban", new[] { "bojonegoro", "lamongan" } },
            { "tulungagung", new[] { "blitar", "kediri", "nganjuk", "ponorogo", "trenggalek" } },
        };

        public static string[] Untuk(string kunci) => Daftar[kunci];
    }
}
