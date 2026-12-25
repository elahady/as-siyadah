using System;
using System.Collections.Generic;
using UnityEngine;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Kepemilikan 38 daerah di medan Jatim (<c>Dunia.Wilayah</c>, null di arena): pembukuan yang deterministik dan murni
    /// (tanpa objek adegan, bisa diuji EditMode) ditambah aturan tempat membangun. Aturan yang menyentuh adegan (balai runtuh,
    /// bangunan berpindah, pasukan menyerah, segel bos, menang) ada di <see cref="PemantauBalai"/>.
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

        /// <summary>true bila semua 38 daerah milik pemain (Jawa Timur dikuasai = menang).</summary>
        public bool Lengkap => _urut.Count >= Total;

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

        // ------------------------------------------------------------------ tempat membangun

        /// <summary>
        /// Boleh tidaknya <paramref name="tim"/> mendirikan bangunan di <paramref name="daerah"/>. Pemain hanya di daerah yang sudah
        /// miliknya; tim lain (penghuni) hanya di daerah yang belum direbut pemain. Daerah kosong ("" = laut/luar peta) selalu false.
        /// </summary>
        public bool BolehBangun(Tim tim, string daerah)
        {
            if (tim == null || string.IsNullOrEmpty(daerah) || !Data.Daerah.Ada(daerah)) return false;
            return tim.Id == Tim.Pemain ? _milik.Contains(daerah) : !_milik.Contains(daerah);
        }

        /// <summary>
        /// Seperti <see cref="BolehBangun(Tim, string)"/> untuk alas di bidang tanah dunia (<c>Rect.y</c> = Z): pusat dan keempat sudut
        /// alas semuanya harus jatuh di daerah yang boleh. Alas yang menjorok ke daerah lawan atau ke laut ditolak.
        /// </summary>
        public bool BolehBangunAlas(Tim tim, Rect alas)
        {
            var titik = new[]
            {
                new Vector3(alas.center.x, 0f, alas.center.y),
                new Vector3(alas.xMin, 0f, alas.yMin), new Vector3(alas.xMax, 0f, alas.yMin),
                new Vector3(alas.xMin, 0f, alas.yMax), new Vector3(alas.xMax, 0f, alas.yMax),
            };
            foreach (var t in titik)
                if (!BolehBangun(tim, Medan.DaerahDi(t))) return false;
            return true;
        }
    }
}
