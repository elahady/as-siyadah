namespace AsSiyadah.Suara
{
    /// <summary>
    /// Pembangkit acak PCG32 yang meniru <c>RandomNumberGenerator</c> Godot 4 (seed yang sama menghasilkan
    /// urutan yang sama), supaya derau dan variasi nada musik sintesis identik dengan versi Godot.
    /// Dicocokkan dengan keluaran Godot 4.8: seed 1 -> randf 0.329559088, 0.276594847, 0.509809613.
    /// </summary>
    public sealed class AcakPcg
    {
        private const ulong KenaikanBawaan = 1442695040888963407UL;
        private const ulong Pengali = 6364136223846793005UL;

        private ulong _keadaan;
        private readonly ulong _kenaikan;

        public AcakPcg(ulong benih)
        {
            _kenaikan = (KenaikanBawaan << 1) | 1UL;
            _keadaan = 0;
            Berikutnya();
            _keadaan += benih;
            Berikutnya();
        }

        /// <summary>Bilangan 32 bit tak bertanda (padanan <c>randi()</c>).</summary>
        public uint Berikutnya()
        {
            ulong lama = _keadaan;
            _keadaan = unchecked(lama * Pengali + _kenaikan);
            uint xorGeser = (uint)(((lama >> 18) ^ lama) >> 27);
            int putar = (int)(lama >> 59);
            return (xorGeser >> putar) | (xorGeser << ((-putar) & 31));
        }

        /// <summary>Bilangan pecahan [0,1) 32 bit (padanan <c>randf()</c> Godot 4: eksponen acak + mantis).</summary>
        public float Pecahan()
        {
            uint ekspOffset = Berikutnya();
            if (ekspOffset == 0)
            {
                return 0f;
            }
            uint mantis = Berikutnya() | 0x80000001u;
            int nolDepan = KataNolDepan(ekspOffset);
            // 2^(-32 - nolDepan) dibangun dari bit eksponen double (tepat; System.Math.ScaleB tidak ada di .NET Standard 2.1).
            double skala = System.BitConverter.Int64BitsToDouble((long)(1023 - 32 - nolDepan) << 52);
            return (float)((double)(float)mantis * skala);
        }

        /// <summary>Padanan <c>randf_range(dari, ke)</c>: <c>randf() * (ke - dari) + dari</c> dalam float 32 bit.</summary>
        public float Rentang(float dari, float ke)
        {
            float p = Pecahan();
            float selisih = ke - dari;
            float hasil = p * selisih;
            return hasil + dari;
        }

        private static int KataNolDepan(uint x)
        {
            int n = 0;
            while ((x & 0x80000000u) == 0)
            {
                x <<= 1;
                n++;
            }
            return n;
        }
    }
}
