namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Tingkat rincian (LOD) penghuni AI medan Jatim menurut jarak kamera (murni, bisa diuji EditMode). Dua tingkat:
    /// dekat (model penuh dan animasi) dan jauh (renderer mati, animasi dilewati; unit diganti titik berwarna, bangunan hilang karena
    /// penanda daerah menggantikannya). Pemain tidak pernah dijauhkan (batas penduduk 100 menjaga biayanya). Histeresis mencegah
    /// bolak-balik di sekitar ambang.
    /// </summary>
    public static class TingkatRincian
    {
        /// <summary>Unit AI lebih jauh dari kamera daripada ini (m) digambar sebagai titik.</summary>
        public const float JarakUnit = 220f;
        /// <summary>Bangunan AI lebih jauh dari ini (m) tidak digambar (penanda daerah dan peta kecil menggantikan).</summary>
        public const float JarakBangunan = 700f;
        /// <summary>Pita histeresis: kembali ke dekat baru bila jarak &lt; ambang x (1 - Histeresis).</summary>
        public const float Histeresis = 0.12f;

        public static float Ambang(bool unit) => unit ? JarakUnit : JarakBangunan;

        /// <summary>true bila entitas pada <paramref name="jarak"/> harus berada di tingkat jauh; <paramref name="sudahJauh"/> = tingkat saat ini.</summary>
        public static bool Jauh(float jarak, bool unit, bool sudahJauh)
        {
            float batas = Ambang(unit);
            return sudahJauh ? jarak > batas * (1f - Histeresis) : jarak > batas;
        }

        /// <summary>Sama dengan <see cref="Jauh"/> tetapi dengan jarak kuadrat (tanpa akar, untuk jalur panas).</summary>
        public static bool JauhKuadrat(float jarak2, bool unit, bool sudahJauh)
        {
            float batas = Ambang(unit);
            if (sudahJauh) batas *= 1f - Histeresis;
            return jarak2 > batas * batas;
        }
    }
}
