using System;
using System.Collections.Generic;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Kepemilikan 38 daerah di medan Jatim (<c>Dunia.Wilayah</c>, null di arena). Kerangka P0: hanya pembukuan yang deterministik
    /// dan murni (tanpa objek adegan, bisa diuji EditMode). Aturan permainan (balai runtuh, bangunan berpindah, unit menyerah, menang)
    /// diisi paket D di atas kerangka ini.
    /// </summary>
    public sealed class Wilayah
    {
        /// <summary>Jumlah seluruh daerah; <c>Jumlah == Total</c> berarti Jawa Timur dikuasai.</summary>
        public const int Total = 38;

        private readonly HashSet<string> _milik = new HashSet<string>();
        private readonly List<string> _urut = new List<string>();

        /// <summary>Dipancarkan sekali tiap daerah berpindah ke pemain, sesudah <see cref="Dikuasai"/> dan <c>Sesi.Dikuasai</c> diperbarui.</summary>
        public event Action<string> DaerahDirebut;

        /// <summary>Awal: daerah milik pemain. Bawaan = isi <see cref="Sesi.Dikuasai"/> sekarang (Lamongan pada permainan baru).</summary>
        public Wilayah(IEnumerable<string> awal = null)
        {
            foreach (var k in awal ?? Sesi.Dikuasai)
                if (Data.Daerah.Ada(k) && _milik.Add(k)) _urut.Add(k);
        }

        /// <summary>Jumlah daerah milik pemain.</summary>
        public int Jumlah => _urut.Count;

        /// <summary>Daerah milik pemain menurut urutan direbut (awal dulu). Tampilan hidup, jangan diubah.</summary>
        public IReadOnlyCollection<string> Dikuasai => _urut;

        /// <summary>true bila daerah itu milik pemain.</summary>
        public bool Milik(string kunci) => kunci != null && _milik.Contains(kunci);

        /// <summary>
        /// true bila balai kota daerah itu masih disegel. Hanya bos (Kab. Mojokerto, <c>PenyambungDaerah.Bos</c>) yang bisa terkunci:
        /// terkunci selama salah satu daerah di <c>Data.Daerah[bos].Syarat</c> (36) belum milik pemain. Daerah lain, juga kunci
        /// tak dikenal, tidak pernah terkunci.
        /// </summary>
        public bool Terkunci(string kunci)
        {
            if (kunci != PenyambungDaerah.Bos || !Data.Daerah.Ada(kunci)) return false;
            foreach (var s in Data.Daerah[kunci].Syarat)
                if (!_milik.Contains(s)) return true;
            return false;
        }

        /// <summary>Jumlah syarat bos yang belum terpenuhi / total (untuk pesan "kuasai 36 daerah (n/36)"): terpenuhi, lalu total.</summary>
        public void KemajuanSegel(out int terpenuhi, out int total)
        {
            var syarat = Data.Daerah[PenyambungDaerah.Bos].Syarat;
            total = syarat.Count;
            terpenuhi = 0;
            foreach (var s in syarat) if (_milik.Contains(s)) terpenuhi++;
        }

        /// <summary>
        /// Jadikan daerah milik pemain: tambahkan ke <see cref="Dikuasai"/> dan <see cref="Sesi.Dikuasai"/>, lalu pancarkan
        /// <see cref="DaerahDirebut"/>. false (tanpa efek) bila kunci tak dikenal atau sudah milik pemain: tiap daerah direbut sekali.
        /// Tidak memeriksa <see cref="Terkunci"/> (balai bos kebal, jadi tak mungkin runtuh lebih awal; paket D yang memutuskan).
        /// </summary>
        public bool Rebut(string kunci)
        {
            if (kunci == null || !Data.Daerah.Ada(kunci) || !_milik.Add(kunci)) return false;
            _urut.Add(kunci);
            if (!Sesi.Dikuasai.Contains(kunci)) Sesi.Dikuasai.Add(kunci);
            DaerahDirebut?.Invoke(kunci);
            return true;
        }
    }
}
