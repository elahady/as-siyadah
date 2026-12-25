using AsSiyadah.Inti;
using UnityEngine;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Bagian LOD jarak medan Jatim (paket G): penghuni AI yang jauh dari kamera tidak digambar dan tidak dianimasikan
    /// (<see cref="TingkatRincian"/>); unit AI jauh diganti titik berwarna berinstans (<see cref="PenandaUnitJauh"/>), bangunan AI jauh
    /// disembunyikan (penanda daerah menggantikan). Hanya pada <c>Dunia.Medan</c>; arena dan entitas pemain tidak pernah berubah.
    /// </summary>
    public sealed partial class ModulTampilan
    {
        /// <summary>Hidupkan LOD jarak (bawaan true). Uji kinerja mematikannya untuk membandingkan. Dibaca tiap bingkai.</summary>
        public static bool RincianJarak = true;

        private PenandaUnitJauh _titikJauh;
        private int _unitJauh, _bangunanJauh;
        private Vector3 _posKamera;

        /// <summary>Jumlah unit AI yang sedang di tingkat jauh (digambar sebagai titik).</summary>
        public int UnitJauh => _unitJauh;

        /// <summary>Jumlah bangunan AI yang sedang di tingkat jauh (tidak digambar).</summary>
        public int BangunanJauh => _bangunanJauh;

        /// <summary>Wujud (model terpasang) untuk uji lintas rakitan (daftar renderer lewat <c>Meshes</c>).</summary>
        public UjiWujud AmbilWujudUji(Entitas e)
        {
            var w = AmbilWujud(e);
            return w == null ? null : new UjiWujud(w.Meshes);
        }

        /// <summary>Pembungkus baca-saja daftar renderer sebuah wujud (untuk uji).</summary>
        public sealed class UjiWujud
        {
            public readonly System.Collections.Generic.IReadOnlyList<Renderer> Meshes;
            internal UjiWujud(System.Collections.Generic.IReadOnlyList<Renderer> m) { Meshes = m; }
        }

        /// <summary>true bila entitas ini sedang di tingkat jauh (untuk uji).</summary>
        public bool SedangJauh(Entitas e) => AmbilWujud(e) != null && AmbilWujud(e).Jauh;

        /// <summary>
        /// Perbarui tingkat rincian semua wujud menurut jarak ke kamera, isi daftar titik unit jauh, dan gambar titiknya.
        /// Dipanggil tiap bingkai dari <c>Update</c> (juga saat jeda, supaya titik tetap tampak). Murah: satu jarak kuadrat per wujud.
        /// </summary>
        private void PerbaruiRincian()
        {
            if (_titikJauh == null) _titikJauh = new PenandaUnitJauh();
            _titikJauh.Mulai();
            _unitJauh = 0;
            _bangunanJauh = 0;
            bool aktif = RincianJarak && Dunia.Medan && _kamera != null && _kamera.Kamera != null;
            if (aktif) _posKamera = _kamera.Kamera.transform.position;
            var pemain = Dunia.Pemain;
            for (int i = 0; i < _wujud.Count; i++)
            {
                var w = _wujud[i];
                if (w.E == null) continue;
                bool unit = w.E is Unit;
                bool jauh = false;
                if (aktif && w.E.Tim != pemain)
                {
                    var d = w.E.transform.position - _posKamera;
                    jauh = TingkatRincian.JauhKuadrat(d.sqrMagnitude, unit, w.Jauh);
                }
                if (jauh != w.Jauh) TerapkanRincian(w, jauh);
                if (!w.Jauh) continue;
                if (unit)
                {
                    _unitJauh++;
                    float jarak = Vector3.Distance(w.E.transform.position, _posKamera);
                    _titikJauh.Tambah(w.E.WarnaPakai, w.E.transform.position, Mathf.Clamp(jarak * 0.006f, 0.8f, 8f));
                }
                else _bangunanJauh++;
            }
            _titikJauh.Gambar();
        }

        /// <summary>Entitas baru yang sudah jauh langsung tersembunyi (tanpa satu bingkai tampil sebelum <see cref="PerbaruiRincian"/>).</summary>
        private void AturRincianAwal(Entitas e)
        {
            if (!RincianJarak || !Dunia.Medan || _kamera == null || _kamera.Kamera == null) return;
            if (e == null || e.Tim == Dunia.Pemain || !_peta.TryGetValue(e.GetHashCode(), out var w)) return;
            var d = e.transform.position - _kamera.Kamera.transform.position;
            if (TingkatRincian.JauhKuadrat(d.sqrMagnitude, e is Unit, false)) TerapkanRincian(w, true);
        }

        private void TerapkanRincian(Wujud w, bool jauh)
        {
            w.Jauh = jauh;
            for (int i = 0; i < w.Meshes.Count; i++)
                if (w.Meshes[i] != null) w.Meshes[i].enabled = !jauh;
            if (w.Akar != null)
            {
                var animator = w.Akar.GetComponentsInChildren<Animator>(true);
                for (int i = 0; i < animator.Length; i++)
                    animator[i].cullingMode = jauh ? AnimatorCullingMode.CullCompletely : AnimatorCullingMode.AlwaysAnimate;
            }
            if (w.Kebul != null) w.Kebul.gameObject.SetActive(!jauh);
            if (w.Asap != null) w.Asap.gameObject.SetActive(!jauh);
            if (w.Api != null) w.Api.gameObject.SetActive(!jauh);
            if (w.Perancah != null) w.Perancah.SetActive(!jauh);
            if (jauh) LepasLapis(w);
            w.PosAda = false;   // laju dihitung ulang dari nol saat kembali dekat (tanpa lonjakan animasi)
        }
    }
}
