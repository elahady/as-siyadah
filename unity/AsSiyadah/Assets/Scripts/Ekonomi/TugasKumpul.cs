using System.Collections.Generic;
using AsSiyadah.Inti;
using UnityEngine;

namespace AsSiyadah.Ekonomi
{
    /// <summary>
    /// Warga bolak-balik: ambil dari sumber, setor ke balai kota timnya, kembali (padanan tugas_kumpul.gd).
    /// Nama publik yang dipakai modul lain (tampilan, lawan): <see cref="Muatan"/>, <see cref="Bahan"/>, <see cref="Sumber"/>.
    /// </summary>
    public sealed class TugasKumpul : Tugas
    {
        public const float Laju = 1f;          // bahan per detik, sebelum pengubah "kumpul"
        public const int MuatanMaks = 10;      // kapasitas muatan (Godot: MUATAN)
        public const float JarakAmbil = 1.5f;  // dari tepi sumber
        public const float JarakSetor = 1.5f;  // dari sisi alas balai kota
        public const int BatasCoba = 4;        // gagal mendekat sebanyak ini: ganti sumber

        public Dunia Dunia;
        public SumberDaya Sumber;
        public string Bahan = "";
        public int Muatan;

        private Vector3 _titikSumber = Vector3.zero;
        private bool _menyetor;
        // Godot memakai float 64-bit; porsi dijumlahkan dengan double supaya pembulatan int() sama.
        private double _porsi;
        private bool _diperintah;
        private int _coba;
        private readonly List<SumberDaya> _lewati = new List<SumberDaya>();   // tidak bisa didekati

        public TugasKumpul(Dunia dunia, SumberDaya tujuan)
        {
            Dunia = dunia;
            Sumber = tujuan;
            Bahan = tujuan.Bahan;
            _titikSumber = tujuan.transform.position;
        }

        public override bool Jalankan(Unit u, float delta)
        {
            if (_menyetor)
            {
                Setor(u);
                return true;
            }
            if (!MasihAda(Sumber))
            {
                Sumber = SumberTerdekat();
                LupakanJalan();
                if (Sumber == null)
                {
                    _menyetor = Muatan > 0;   // antar sisa muatan dulu
                    return _menyetor;
                }
                _titikSumber = Sumber.transform.position;
            }
            if (Muatan >= MuatanMaks)
            {
                _menyetor = true;
                LupakanJalan();
            }
            else if (Geo.JarakDatar(u.transform.position, Sumber.transform.position) <= Sumber.Radius + JarakAmbil)
            {
                Tiba(u);
                var hadap = Geo.Datar(Sumber.transform.position - u.transform.position);
                if (hadap.sqrMagnitude > 0.01f) u.transform.rotation = Quaternion.LookRotation(new Vector3(hadap.x, 0f, hadap.z));
                _porsi += (double)Laju * u.Tim.Kali(KunciPengubah.Kumpul) * delta;
                int n = Mathf.Min((int)_porsi, MuatanMaks - Muatan);
                if (n > 0)
                {
                    _porsi -= n;
                    Muatan += Sumber.Ambil(n);
                }
            }
            else
            {
                var arah = Geo.Datar(u.transform.position - Sumber.transform.position).normalized;
                Dekati(u, Sumber.transform.position + arah * (Sumber.Radius + 0.3f));
                if (_coba > BatasCoba)
                {
                    _lewati.Add(Sumber);
                    Sumber = null;
                }
            }
            return true;
        }

        private void Setor(Unit u)
        {
            var balai = BalaiTerdekat(u);
            if (balai == null) return;   // tunggu sampai ada balai kota yang jadi
            var alas = balai.Alas();
            var p = Geo.Xz(u.transform.position);
            var tepi = Geo.Jepit(alas, p);
            if (Vector2.Distance(p, tepi) <= JarakSetor)
            {
                Tiba(u);
                u.Tim.Tambah(Bahan, Muatan);
                Muatan = 0;
                _menyetor = false;
            }
            else
            {
                var dekat = Geo.Jepit(Geo.Tumbuh(alas, 0.6f), p);
                Dekati(u, new Vector3(dekat.x, 0f, dekat.y));
            }
        }

        /// <summary>Perintahkan jalan sekali; ulangi (agak bergeser) bila unit berhenti sebelum sampai.</summary>
        private void Dekati(Unit u, Vector3 tujuan)
        {
            if (_diperintah && u.Berjalan) return;
            if (_diperintah)
            {
                _coba++;
                // Vector3(1, 0, 0).rotated(UP, sudut) = (cos, 0, -sin): rumus putar sumbu Y yang sama di Godot dan Unity.
                double sudut = _coba * 2.4;
                tujuan += new Vector3((float)System.Math.Cos(sudut), 0f, (float)-System.Math.Sin(sudut));
            }
            _diperintah = true;
            u.PerintahJalan(tujuan);
        }

        private void Tiba(Unit u)
        {
            if (u.Berjalan) u.Berhenti();
            LupakanJalan();
        }

        private void LupakanJalan()
        {
            _diperintah = false;
            _coba = 0;
        }

        private static bool MasihAda(SumberDaya s) => s != null && s.Isi > 0;

        private SumberDaya SumberTerdekat()
        {
            SumberDaya hasil = null;
            float terbaik = float.PositiveInfinity;
            foreach (var s in Dunia.DaftarSumber)
            {
                if (s != null && s.Bahan == Bahan && MasihAda(s) && !_lewati.Contains(s))
                {
                    float d = (s.transform.position - _titikSumber).sqrMagnitude;
                    if (d < terbaik)
                    {
                        terbaik = d;
                        hasil = s;
                    }
                }
            }
            return hasil;
        }

        private Bangunan BalaiTerdekat(Unit u)
        {
            Bangunan hasil = null;
            float terbaik = float.PositiveInfinity;
            foreach (var b in Dunia.DaftarBangunan)
            {
                if (b != null && b.Jenis == "balai_kota" && b.Tim == u.Tim && b.Hidup && b.Selesai())
                {
                    float d = (b.transform.position - u.transform.position).sqrMagnitude;
                    if (d < terbaik)
                    {
                        terbaik = d;
                        hasil = b;
                    }
                }
            }
            return hasil;
        }
    }
}
