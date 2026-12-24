using AsSiyadah.Inti;
using UnityEngine;

namespace AsSiyadah.Tempur
{
    /// <summary>Unit mengejar lalu menyerang satu sasaran (padanan TugasSerang di tempur.gd).</summary>
    public sealed class TugasSerang : Tugas
    {
        public readonly Tempur Tempur;
        public Entitas Target;
        /// <summary>Dimulai sendiri: menyerah bila sasaran kabur jauh.</summary>
        public readonly bool Otomatis;
        private float _tunggu;

        public TugasSerang(Tempur modulTempur, Entitas sasaran, bool sendiri)
        {
            Tempur = modulTempur;
            Target = sasaran;
            Otomatis = sendiri;
        }

        public override bool Jalankan(Unit u, float delta)
        {
            if (Target == null || !Target.Hidup)
            {
                if (u.Berjalan) u.Berhenti();
                return false;
            }
            float capai = Tempur.Jangkauan(u);
            if (capai <= 3f)
            {
                var tembok = Tempur.TembokDari(Target);
                if (tembok != null) Target = tembok;
            }
            float jarak = Tempur.JarakKe(Target, u.Posisi);
            if (jarak - u.Radius <= capai)
            {
                if (u.Berjalan) u.Berhenti();
                // Godot: rotation.y = atan2(-x, -z) (depan = -Z). Unity: depan = +Z.
                var arah = Target.Posisi - u.Posisi;
                u.transform.eulerAngles = new Vector3(0f, Mathf.Atan2(arah.x, arah.z) * Mathf.Rad2Deg, 0f);
                Tempur.PukulUnit(u, Target);
                return true;
            }
            if (Tempur.TembokDari(u) != null)
            {
                if (Otomatis) return false;
                u.Turun();  // diperintah menyerang yang di luar jangkauan
            }
            if (Otomatis && jarak > Mathf.Max(Tempur.JarakKejar, capai + 6f))
            {
                if (u.Berjalan) u.Berhenti();
                return false;
            }
            _tunggu -= delta;
            if (_tunggu <= 0f || !u.Berjalan)
            {
                // Sudah berhenti tapi belum sampai: terhalang teman, cari sisi lain.
                bool sisi = !u.Berjalan && _tunggu > 0f;
                _tunggu = Target is Unit ? 0.6f : 2f;
                u.PerintahJalan(TitikDekat(u, sisi));
            }
            return true;
        }

        private Vector3 TitikDekat(Unit u, bool sisiLain)
        {
            if (Target is Unit) return Target.Posisi;
            var r = Geo.Tumbuh(((Bangunan)Target).Alas(), 0.6f);
            var dari = new Vector2(u.Posisi.x, u.Posisi.z);
            if (sisiLain)
            {
                var pusat = r.center;
                var d = dari - pusat;
                float sudut = Random.Range(-1.8f, 1.8f);
                float c = Mathf.Cos(sudut), s = Mathf.Sin(sudut);
                dari = pusat + new Vector2(d.x * c - d.y * s, d.x * s + d.y * c);
            }
            var p = Geo.Jepit(r, dari);
            return new Vector3(p.x, 0f, p.y);
        }
    }

    /// <summary>Berjalan ke titik sambil menyerang yang ditemui (padanan TugasSerangJalan di tempur.gd).</summary>
    public sealed class TugasSerangJalan : Tugas
    {
        public readonly Tempur Tempur;
        public readonly Vector3 Tujuan;
        private TugasSerang _serang;
        private float _tunggu;
        private int _ulang;

        public TugasSerangJalan(Tempur modulTempur, Vector3 titik)
        {
            Tempur = modulTempur;
            Tujuan = titik;
        }

        public override bool Jalankan(Unit u, float delta)
        {
            if (_serang != null)
            {
                if (_serang.Jalankan(u, delta)) return true;
                _serang = null;
                _ulang = 0;
                u.PerintahJalan(Tujuan);
            }
            _tunggu -= delta;
            if (_tunggu <= 0f)
            {
                _tunggu = Tempur.SelangPindai;
                var m = Tempur.CariUntuk(u);
                if (m != null)
                {
                    _serang = new TugasSerang(Tempur, m, true);
                    return true;
                }
            }
            if (!u.Berjalan)
            {
                if (Vector3.Distance(u.Posisi, Tujuan) < 2.5f || _ulang >= 4) return false;
                _ulang++;
                u.PerintahJalan(Tujuan);
            }
            return true;
        }
    }
}
