namespace AsSiyadah.Inti
{
    /// <summary>
    /// Aturan siapa boleh mendirikan apa, pengganti syarat zaman (satu zaman saja, lihat docs/KEPUTUSAN-DESAIN.md bagian 1):
    /// (1) bangunan dengan <see cref="DataBangunan.Prasyarat"/> butuh bangunan itu sudah rampung milik tim,
    /// (2) bangunan khas (landmark) paling banyak satu jenis per tim (yang sedang dibangun ikut dihitung).
    /// Bahan dan tempat diperiksa terpisah oleh pemanggil (markas, peradaban, lawan).
    /// </summary>
    public static class AturanBangun
    {
        /// <summary>Kosong bila <paramref name="tim"/> boleh mendirikan <paramref name="jenis"/> sekarang; selain itu alasan singkat untuk pemain.</summary>
        public static string Alasan(Dunia dunia, Tim tim, string jenis)
        {
            var d = Data.Bangunan[jenis];
            if (d.Landmark && PunyaBangunan(dunia, tim, jenis, false)) return "Sudah dimiliki";
            if (d.Prasyarat != "" && !PunyaBangunan(dunia, tim, d.Prasyarat, true))
                return "Perlu " + Data.Bangunan[d.Prasyarat].Nama;
            return "";
        }

        public static bool Boleh(Dunia dunia, Tim tim, string jenis) => Alasan(dunia, tim, jenis) == "";

        /// <summary>Tim punya bangunan hidup dengan jenis itu; <paramref name="harusRampung"/> = yang masih dibangun tidak dihitung.</summary>
        public static bool PunyaBangunan(Dunia dunia, Tim tim, string jenis, bool harusRampung)
        {
            foreach (var b in dunia.DaftarBangunan)
                if (b.Tim == tim && b.Jenis == jenis && b.Hidup && (!harusRampung || b.Selesai())) return true;
            return false;
        }

        /// <summary>Banyaknya bangunan khas milik tim yang sudah rampung.</summary>
        public static int JumlahLandmarkJadi(Dunia dunia, Tim tim)
        {
            int n = 0;
            foreach (var b in dunia.DaftarBangunan)
                if (b.Tim == tim && b.Hidup && b.Selesai() && Data.Bangunan[b.Jenis].Landmark) n++;
            return n;
        }
    }
}
