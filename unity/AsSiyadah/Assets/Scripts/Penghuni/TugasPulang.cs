using AsSiyadah.Inti;
using AsSiyadah.Tempur;
using UnityEngine;
using TempurModul = AsSiyadah.Tempur.Tempur;

namespace AsSiyadah.Penghuni
{
    /// <summary>
    /// Perilaku bertahan: kembali ke pos jaga lalu berhenti. Selesai (false) bila sudah dalam <see cref="JarakSampai"/> dari pos
    /// atau tak bisa maju setelah beberapa percobaan (terhalang teman). Selama tugas ini berjalan unit tidak membuka serangan sendiri.
    /// </summary>
    public sealed class TugasPulang : Tugas
    {
        public const float JarakSampai = 1.5f;
        private const int MaksUlang = 6;
        public readonly Vector3 Pos;
        private int _ulang;

        public TugasPulang(Vector3 pos) { Pos = pos; }

        public override bool Jalankan(Unit u, float delta)
        {
            if (Geo.JarakDatar(u.Posisi, Pos) <= JarakSampai)
            {
                if (u.Berjalan) u.Berhenti();
                return false;
            }
            if (!u.Berjalan)
            {
                if (_ulang >= MaksUlang) return false;
                _ulang++;
                u.PerintahJalan(Pos);
            }
            return true;
        }
    }

    /// <summary>
    /// Membalas penyerang: mengejar dan memukul satu sasaran (memakai <see cref="TugasSerang"/> tanpa batas kejar sendiri), tetapi
    /// berhenti bila sasaran mati/dilepas atau unit lebih dari <see cref="Tali"/> dari pos. Penjaga lalu kembali ke pos (<see cref="TugasPulang"/>).
    /// </summary>
    public sealed class TugasBela : Tugas
    {
        public readonly Entitas Sasaran;
        public readonly Vector3 Pos;
        public readonly float Tali;
        private readonly TugasSerang _serang;

        public TugasBela(TempurModul tempur, Entitas sasaran, Vector3 pos, float tali)
        {
            Sasaran = sasaran;
            Pos = pos;
            Tali = tali;
            _serang = new TugasSerang(tempur, sasaran, false);
        }

        public override bool Jalankan(Unit u, float delta)
        {
            if (!Entitas.Sah(Sasaran)) return false;
            if (Geo.JarakDatar(u.Posisi, Pos) > Tali)
            {
                if (u.Berjalan) u.Berhenti();
                return false;
            }
            return _serang.Jalankan(u, delta);
        }
    }
}
