using System;
using System.Collections;
using System.Collections.Generic;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Daftar yang AMAN diubah saat sedang di-iterasi (foreach atau for). Entitas hilang di tengah
    /// perulangan (mis. Kena() membunuh unit) tanpa melempar InvalidOperationException seperti List biasa.
    /// Penghapusan membuat larik baru (salinan-saat-tulis), jadi enumerator yang berjalan tetap melihat
    /// isi lama; yang sudah dihapus dicek lewat <c>Hidup</c>. Penambahan di ekor tidak terlihat enumerator berjalan.
    /// Hanya Dunia yang mengubah isinya (Tambah/Hapus publik untuk uji); modul membaca.
    /// </summary>
    public sealed class DaftarAman<T> : IReadOnlyList<T> where T : class
    {
        private T[] _isi = new T[16];
        private int _jumlah;

        public int Count => _jumlah;

        public T this[int indeks]
        {
            get
            {
                if ((uint)indeks >= (uint)_jumlah) throw new ArgumentOutOfRangeException(nameof(indeks));
                return _isi[indeks];
            }
        }

        public void Tambah(T x)
        {
            if (_jumlah == _isi.Length)
            {
                var baru = new T[_isi.Length * 2];
                Array.Copy(_isi, baru, _jumlah);
                _isi = baru;
            }
            _isi[_jumlah++] = x;
        }

        public bool Hapus(T x)
        {
            int i = Array.IndexOf(_isi, x, 0, _jumlah);
            if (i < 0) return false;
            var baru = new T[_isi.Length];
            Array.Copy(_isi, baru, i);
            Array.Copy(_isi, i + 1, baru, i, _jumlah - i - 1);
            _isi = baru;
            _jumlah--;
            return true;
        }

        public bool Berisi(T x) => Array.IndexOf(_isi, x, 0, _jumlah) >= 0;

        /// <summary>Enumerator struct tanpa alokasi.</summary>
        public Enumerator GetEnumerator() => new Enumerator(_isi, _jumlah);

        IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public struct Enumerator : IEnumerator<T>
        {
            private readonly T[] _larik;
            private readonly int _n;
            private int _i;

            internal Enumerator(T[] larik, int n)
            {
                _larik = larik;
                _n = n;
                _i = -1;
            }

            public T Current => _larik[_i];
            object IEnumerator.Current => Current;
            public bool MoveNext() => ++_i < _n;
            public void Reset() => _i = -1;
            public void Dispose() { }
        }
    }
}
