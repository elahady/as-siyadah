using AsSiyadah.Inti;

namespace AsSiyadah.Markas
{
    /// <summary>Penembak berjalan ke satu ruas tembok lalu naik ke atasnya (padanan skrip/modul/tugas_naik.gd).</summary>
    public sealed class TugasNaik : Tugas
    {
        private readonly Dunia _dunia;
        private int _percobaan;

        /// <summary>Ruas tembok yang dituju; bisa sudah dihancurkan (cek null).</summary>
        public Bangunan Sasaran { get; }

        public TugasNaik(Bangunan tembok, Dunia dunia)
        {
            Sasaran = tembok;
            _dunia = dunia;
        }

        public override bool Jalankan(Unit unit, float delta)
        {
            if (Sasaran == null || !Sasaran.Hidup)
            {
                unit.Berhenti();
                return false;
            }
            if (unit.DiAtas == Sasaran) return false;
            unit.Turun();
            var alas = Sasaran.Alas();
            var pos = unit.Posisi;
            if (TugasBangun.JarakAlas(alas, pos) <= TugasBangun.Jangkauan)
            {
                foreach (var lain in _dunia.DaftarUnit)
                {
                    if (lain.DiAtas == Sasaran)   // keburu ditempati
                    {
                        unit.Berhenti();
                        return false;
                    }
                }
                unit.Naik(Sasaran);
                return false;
            }
            if (!unit.Berjalan)
            {
                _percobaan++;
                if (_percobaan > TugasBangun.PercobaanMaks) return false;
                unit.PerintahJalan(TugasBangun.TitikTepi(alas, pos, 0.8f, _percobaan - 1));
            }
            return true;
        }
    }
}
