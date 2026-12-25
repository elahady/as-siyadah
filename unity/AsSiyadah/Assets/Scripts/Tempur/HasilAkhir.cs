using System;

namespace AsSiyadah.Tempur
{
    /// <summary>
    /// Data statistik layar akhir (medan Jatim), terpisah dari tampilannya supaya <see cref="LayarAkhir"/> mudah ditata ulang.
    /// Murni, tanpa objek adegan.
    /// </summary>
    public sealed class HasilAkhir
    {
        public bool Menang;
        /// <summary>Waktu permainan (detik) sampai berakhir.</summary>
        public float Waktu;
        /// <summary>Unit pemain yang gugur (yang dilepas/menyerah tidak dihitung).</summary>
        public int UnitHilang;
        public int DaerahDikuasai;
        public int DaerahTotal = 38;

        public string Judul => Menang ? "JAWA TIMUR DIKUASAI" : "KALAH";

        /// <summary>"mm:ss", atau "j:mm:ss" bila lebih dari satu jam.</summary>
        public string WaktuTeks
        {
            get
            {
                int detik = Math.Max(0, (int)Waktu);
                int jam = detik / 3600, menit = detik / 60 % 60, sisa = detik % 60;
                return jam > 0 ? jam + ":" + menit.ToString("00") + ":" + sisa.ToString("00")
                               : menit.ToString("00") + ":" + sisa.ToString("00");
            }
        }

        /// <summary>Baris statistik (label, nilai) dalam urutan tampil.</summary>
        public (string Label, string Nilai)[] Baris() => new[]
        {
            ("Waktu", WaktuTeks),
            ("Unit hilang", UnitHilang.ToString()),
            ("Daerah dikuasai", DaerahDikuasai + "/" + DaerahTotal),
        };
    }
}
