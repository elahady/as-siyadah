using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using UnityEngine;

namespace AsSiyadah.Ekonomi
{
    /// <summary>
    /// Pembuatan malas sumber daya medan Jatim. Titik tiap daerah adalah data (<see cref="SebarSumber.Titik"/>, dihitung saat daerah
    /// pertama kali mendekat); GameObject hanya ada untuk daerah yang dekat dengan unit/bangunan pemain atau fokus kamera
    /// (≤ <see cref="SebarSumber.JarakBangun"/>), dan dihancurkan bila semua pemicu menjauh (> <see cref="SebarSumber.JarakTidur"/>)
    /// selama <see cref="SebarSumber.JedaTidur"/> detik. Sisa isi sumber yang sudah dipanen disimpan di data saat diredam, jadi panen
    /// bertahan antar-bangun; yang habis tidak dibuat lagi. Jumlah GameObject dibatasi <see cref="SebarSumber.BatasObjek"/>.
    /// Tanpa alokasi per bingkai (larik dibuat sekali); jarak diperiksa tiap <see cref="SelangPeriksa"/> detik.
    /// Dibuat dan digerakkan oleh modul Ekonomi (bukan MonoBehaviour).
    /// </summary>
    public sealed class PemeliharaSumber
    {
        public const float SelangPeriksa = 0.5f;

        /// <summary>Pemelihara yang sedang berjalan (satu per dunia Jatim); null di arena. Dipakai <see cref="SebarSumber.Aktifkan"/>.</summary>
        public static PemeliharaSumber Saat { get; private set; }

        private readonly Dunia _dunia;
        private readonly string[] _kunci;
        private readonly Dictionary<string, int> _indeks = new Dictionary<string, int>();
        private readonly TitikSumber[][] _titik;   // null = belum dimuat
        private readonly Rect[] _kotak;            // kasar (kotak daerah) sampai dimuat, lalu kotak sumber
        private readonly int[][] _sisa;            // isi tersisa tiap titik; 0 = habis
        private readonly SumberDaya[][] _hidup;    // objek hidup tiap titik (null = tidak ada)
        private readonly bool[][] _pernah;         // true = objek dibuat dan belum diredam (jadi null sesudahnya = habis dipanen)
        private readonly bool[] _aktif;
        private readonly bool[] _tahan;            // diaktifkan paket lain lewat SebarSumber.Aktifkan: tidak diredam oleh jarak
        private readonly float[] _tidurSejak;
        private readonly float[] _jarak;
        private float _jam;
        private float _tunggu;

        /// <summary>Jumlah GameObject sumber yang hidup karena pemelihara ini.</summary>
        public int ObjekAktif
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _hidup.Length; i++)
                {
                    var h = _hidup[i];
                    if (h == null) continue;
                    for (int j = 0; j < h.Length; j++) if (h[j] != null) n++;
                }
                return n;
            }
        }

        public PemeliharaSumber(Dunia dunia)
        {
            _dunia = dunia;
            int n = Data.Daerah.Jumlah;
            _kunci = new string[n];
            _titik = new TitikSumber[n][];
            _kotak = new Rect[n];
            _sisa = new int[n][];
            _hidup = new SumberDaya[n][];
            _pernah = new bool[n][];
            _aktif = new bool[n];
            _tahan = new bool[n];
            _tidurSejak = new float[n];
            _jarak = new float[n];
            for (int i = 0; i < n; i++)
            {
                _kunci[i] = Data.Daerah.Kunci[i];
                _indeks[_kunci[i]] = i;
                var k = GeometriPeta.Kotak(_kunci[i]);   // koordinat peta (y ke bawah)
                var a = Medan.DariPeta(new Vector2(k.xMin, k.yMax));
                var b = Medan.DariPeta(new Vector2(k.xMax, k.yMin));
                _kotak[i] = Rect.MinMaxRect(a.x, a.z, b.x, b.z);
                _tidurSejak[i] = -1f;
            }
        }

        /// <summary>Mulai: daerah awal pemain langsung hidup, lalu daerah yang sudah dekat.</summary>
        public void Mulai()
        {
            Saat = this;
            Aktifkan(PenyambungDaerah.Awal, false);
            Periksa();
        }

        /// <summary>Dipanggil tiap bingkai oleh modul Ekonomi; bekerja tiap <see cref="SelangPeriksa"/> detik.</summary>
        public void Langkah(float delta)
        {
            _tunggu += delta;
            if (_tunggu < SelangPeriksa) return;
            _jam += _tunggu;
            _tunggu = 0f;
            Periksa();
        }

        public bool Aktif(string daerah) => _indeks.TryGetValue(daerah, out int i) && _aktif[i];

        /// <summary>Jumlah GameObject sumber hidup di satu daerah.</summary>
        public int HidupDi(string daerah)
        {
            if (!_indeks.TryGetValue(daerah, out int i) || _hidup[i] == null) return 0;
            int n = 0;
            foreach (var s in _hidup[i]) if (s != null) n++;
            return n;
        }

        /// <summary>Isi tersisa (data) satu titik; 0 = habis atau daerah belum dimuat.</summary>
        public int Sisa(string daerah, int titik) => _indeks.TryGetValue(daerah, out int i) && _sisa[i] != null ? _sisa[i][titik] : 0;

        public void Aktifkan(string daerah, bool tahan)
        {
            if (!_indeks.TryGetValue(daerah, out int i)) return;
            if (tahan) _tahan[i] = true;
            Bangun(i);
        }

        public void Redam(string daerah)
        {
            if (!_indeks.TryGetValue(daerah, out int i)) return;
            _tahan[i] = false;
            Tidurkan(i);
        }

        /// <summary>Hancurkan semua sumber hidup (akhir dunia) dan lepas pegangan statis.</summary>
        public void Bubarkan()
        {
            for (int i = 0; i < _kunci.Length; i++) Tidurkan(i);
            if (Saat == this) Saat = null;
        }

        // ------------------------------------------------------------ pemeriksaan jarak

        private void Periksa()
        {
            if (_dunia == null) return;
            for (int i = 0; i < _jarak.Length; i++) _jarak[i] = float.MaxValue;
            var pemain = _dunia.Pemain;
            foreach (var u in _dunia.DaftarUnit)
                if (u != null && u.Hidup && u.Tim == pemain) Pemicu(u.transform.position);
            foreach (var b in _dunia.DaftarBangunan)
                if (b != null && b.Hidup && b.Tim == pemain) Pemicu(b.transform.position);
            var kamera = Camera.main;
            if (kamera != null)
            {
                var t = kamera.transform;
                var maju = t.forward;
                if (maju.y < -0.05f)
                {
                    float k = -t.position.y / maju.y;
                    Pemicu(t.position + maju * Mathf.Min(k, 4000f));
                }
            }

            // bangunkan dari yang terdekat; daerah yang membuat batas objek terlampaui dilewati
            while (true)
            {
                int pilih = -1;
                float terdekat = SebarSumber.JarakBangun;
                for (int i = 0; i < _jarak.Length; i++)
                    if (!_aktif[i] && _jarak[i] <= terdekat && !Penuh(i)) { terdekat = _jarak[i]; pilih = i; }
                if (pilih < 0) break;
                Bangun(pilih);
            }

            for (int i = 0; i < _jarak.Length; i++)
            {
                if (!_aktif[i] || _tahan[i]) continue;
                if (_jarak[i] <= SebarSumber.JarakTidur) { _tidurSejak[i] = -1f; continue; }
                if (_tidurSejak[i] < 0f) _tidurSejak[i] = _jam;
                else if (_jam - _tidurSejak[i] >= SebarSumber.JedaTidur) Tidurkan(i);
            }
        }

        private bool Penuh(int i)
        {
            Muat(i);
            if (_titik[i].Length == 0) return true;   // tanpa sumber: tidak ada yang dibangunkan
            int n = 0;
            foreach (int s in _sisa[i]) if (s > 0) n++;
            return ObjekAktif + n > SebarSumber.BatasObjek;
        }

        private void Pemicu(Vector3 p)
        {
            for (int i = 0; i < _jarak.Length; i++)
            {
                float d = SebarSumber.JarakKeKotak(_kotak[i], p);
                if (d > SebarSumber.JarakBangun + SebarSumber.JarakTidur)
                {
                    if (d < _jarak[i]) _jarak[i] = d;
                    continue;
                }
                if (_titik[i] == null && d <= SebarSumber.JarakTidur)
                {
                    Muat(i);   // dekat menurut kotak daerah: hitung titik, lalu ukur ulang ke kotak sumber
                    d = SebarSumber.JarakKeKotak(_kotak[i], p);
                }
                if (d < _jarak[i]) _jarak[i] = d;
            }
        }

        // ------------------------------------------------------------ muat / bangun / tidur

        /// <summary>Hitung titik daerah (sekali) dan siapkan larik sisa/objek.</summary>
        private void Muat(int i)
        {
            if (_titik[i] != null) return;
            var data = SebarSumber.Titik(_kunci[i]);
            var t = new TitikSumber[data.Count];
            for (int j = 0; j < t.Length; j++) t[j] = data[j];
            _titik[i] = t;
            _sisa[i] = new int[t.Length];
            for (int j = 0; j < t.Length; j++) _sisa[i][j] = t[j].Isi;
            _hidup[i] = new SumberDaya[t.Length];
            _pernah[i] = new bool[t.Length];
            if (t.Length > 0) _kotak[i] = SebarSumber.Kotak(_kunci[i]);
        }

        private void Bangun(int i)
        {
            Muat(i);
            _aktif[i] = true;
            _tidurSejak[i] = -1f;
            var titik = _titik[i];
            var rintangan = _dunia.Peta != null ? _dunia.Peta.Rintangan : null;
            for (int j = 0; j < titik.Length; j++)
            {
                if (_pernah[i][j] && _hidup[i][j] == null) _sisa[i][j] = 0;   // sudah dibuat lalu hancur sendiri = habis dipanen
                if (_sisa[i][j] <= 0 || _hidup[i][j] != null) continue;
                var t = titik[j];
                if (rintangan != null && TertutupBangunan(rintangan, t)) continue;   // bangunan berdiri di atasnya: tetap data
                _hidup[i][j] = _dunia.BuatSumber(t.Bahan, t.Posisi, _sisa[i][j]);
                _pernah[i][j] = true;
            }
        }

        private static bool TertutupBangunan(IReadOnlyList<Rect> rintangan, TitikSumber t)
        {
            float r = t.Radius + 0.3f;
            for (int k = 0; k < rintangan.Count; k++)
            {
                var a = rintangan[k];
                if (t.Posisi.x >= a.xMin - r && t.Posisi.x <= a.xMax + r && t.Posisi.z >= a.yMin - r && t.Posisi.z <= a.yMax + r) return true;
            }
            return false;
        }

        private void Tidurkan(int i)
        {
            _aktif[i] = false;
            _tidurSejak[i] = -1f;
            var hidup = _hidup[i];
            if (hidup == null) return;
            for (int j = 0; j < hidup.Length; j++)
            {
                var s = hidup[j];
                if (s == null)
                {
                    // objek yang pernah dibuat lalu hilang sendiri = habis dipanen (SumberDaya.Ambil menghancurkannya)
                    if (_pernah[i][j]) _sisa[i][j] = 0;
                }
                else
                {
                    _sisa[i][j] = Mathf.Max(0, s.Isi);
                    _dunia.DaftarSumber.Hapus(s);
                    Object.Destroy(s.gameObject);
                    hidup[j] = null;
                }
                _pernah[i][j] = false;
            }
        }
    }
}
