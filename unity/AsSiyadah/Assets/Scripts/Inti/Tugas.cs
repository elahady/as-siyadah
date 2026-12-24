namespace AsSiyadah.Inti
{
    /// <summary>
    /// Pekerjaan berkelanjutan sebuah unit (kumpul, bangun, serang). Padanan tugas.gd.
    /// Beri dengan <c>unit.BeriTugas(t)</c>; turunannya memakai <c>unit.PerintahJalan()</c> untuk bergerak.
    /// </summary>
    public abstract class Tugas
    {
        /// <summary>Dipanggil tiap langkah fisika (1/60 detik) oleh Unit. Kembalikan false bila tugas selesai.</summary>
        public abstract bool Jalankan(Unit unit, float delta);
    }
}
