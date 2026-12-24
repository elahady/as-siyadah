using System.Collections.Generic;
using AsSiyadah.Inti;
using UnityEngine;

namespace AsSiyadah.Markas
{
    /// <summary>
    /// Warga membangun (atau memperbaiki) satu per satu bangunan di daftarnya, mulai dari yang terdekat
    /// (padanan skrip/modul/tugas_bangun.gd).
    /// </summary>
    public sealed class TugasBangun : Tugas
    {
        public const float Jangkauan = 1.8f;       // dari tepi alas
        public const float JarakDiri = 0.8f;       // tujuan berdiri, di luar alas
        public const int PercobaanMaks = 8;
        public const float LajuPerbaikan = 0.5f;   // kali laju membangun

        private readonly List<Bangunan> _daftar;   // isinya bisa sudah dihancurkan
        private Bangunan _sasaran;
        private int _percobaan;

        public TugasBangun(IReadOnlyList<Bangunan> daftar)
        {
            _daftar = new List<Bangunan>(daftar);
        }

        public TugasBangun(Bangunan satu)
        {
            _daftar = new List<Bangunan> { satu };
        }

        /// <summary>Bangunan yang sedang dikerjakan sekarang (null bila belum/tak ada).</summary>
        public Bangunan Sasaran => _sasaran;

        /// <summary>true bila unit sedang memegang tugas bangun milik modul markas.</summary>
        public static bool Membangun(Unit unit) => unit != null && unit.Tugas is TugasBangun;

        public static bool PerluDikerjakan(Bangunan b) => b != null && b.Hidup && (!b.Selesai() || b.Hp < b.HpMaks);

        /// <summary>Jarak di bidang tanah dari titik ke alas (0 bila di dalamnya).</summary>
        public static float JarakAlas(Rect alas, Vector3 titik) => Geo.JarakKe(alas, new Vector2(titik.x, titik.z));

        /// <summary>Titik di luar alas ke arah "dari"; "putaran" &gt; 0 mencoba sisi lain.</summary>
        public static Vector3 TitikTepi(Rect alas, Vector3 dari, float jarak, int putaran = 0)
        {
            var tengah = alas.center;
            var arah = new Vector2(dari.x, dari.z) - tengah;
            if (arah.magnitude < 0.01f) arah = new Vector2(0f, 1f);   // Godot Vector2.DOWN
            float sudut = putaran * Mathf.PI / 4f;
            float c = Mathf.Cos(sudut), s = Mathf.Sin(sudut);
            arah = new Vector2(arah.x * c - arah.y * s, arah.x * s + arah.y * c);
            var setengah = alas.size * 0.5f + Vector2.one * jarak;
            float skala = Mathf.Min(setengah.x / Mathf.Max(Mathf.Abs(arah.x), 0.001f),
                setengah.y / Mathf.Max(Mathf.Abs(arah.y), 0.001f));
            var p = tengah + arah * skala;
            return new Vector3(p.x, 0f, p.y);
        }

        public override bool Jalankan(Unit unit, float delta)
        {
            var pos = unit.Posisi;
            if (!PerluDikerjakan(_sasaran))
            {
                _sasaran = Terdekat(unit);
                _percobaan = 0;
                if (_sasaran == null)
                {
                    unit.Berhenti();
                    return false;
                }
                if (JarakAlas(_sasaran.Alas(), pos) > Jangkauan)
                    unit.PerintahJalan(TitikTepi(_sasaran.Alas(), pos, JarakDiri));
            }
            var b = _sasaran;
            var alas = b.Alas();
            bool diDalam = Geo.Tumbuh(alas, -0.05f).Contains(new Vector2(pos.x, pos.z));
            if (!diDalam && JarakAlas(alas, pos) <= Jangkauan)
            {
                if (unit.Berjalan) unit.Berhenti();
                _percobaan = 0;
                float waktu = Data.Bangunan[b.Jenis].Waktu;
                if (b.Selesai()) b.Pulihkan(b.HpMaks * delta * LajuPerbaikan / waktu);
                else b.Bangun(delta / waktu);
            }
            else if (!unit.Berjalan)
            {
                _percobaan++;
                if (_percobaan > PercobaanMaks)   // tidak terjangkau: lewati
                {
                    _daftar.Remove(_sasaran);
                    _sasaran = null;
                }
                else unit.PerintahJalan(TitikTepi(alas, pos, JarakDiri, _percobaan - 1));
            }
            return true;
        }

        private Bangunan Terdekat(Unit unit)
        {
            Bangunan hasil = null;
            float terbaik = float.PositiveInfinity;
            var pos = unit.Posisi;
            for (int i = 0; i < _daftar.Count; i++)
            {
                var b = _daftar[i];
                if (!PerluDikerjakan(b)) continue;
                float d = JarakAlas(b.Alas(), pos);
                if (d < terbaik)
                {
                    terbaik = d;
                    hasil = b;
                }
            }
            return hasil;
        }
    }
}
