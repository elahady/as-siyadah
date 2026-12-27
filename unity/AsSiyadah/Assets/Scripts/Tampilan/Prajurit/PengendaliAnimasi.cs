using AsSiyadah.Kontrak;
using UnityEngine;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Jembatan kode game ke Animator prajurit (padanan _animasi_glb di skrip/modul/tampilan.gd).
    /// Kode game memanggil lewat kontrak <see cref="IAnimasiWujud"/>: SetLaju(laju gerak unit), Serang(lama), Mati().
    /// Aturan yang disalin dari Godot:
    ///   - prioritas klip: Serang di atas Jalan di atas Diam;
    ///   - Serang selesai dalam LamaSerang = 0,42 s (kecepatan klip = panjang klip / lama);
    ///   - Jalan: kecepatan klip = clamp(laju / 3,2 ; 0,6 ; 2,4);
    ///   - Mati sekali main dan bertahan di bingkai terakhir.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public class PengendaliAnimasi : MonoBehaviour, IAnimasiWujud
    {
        public const float LamaSerang = 0.42f;      // LAMA_SERANG di tampilan.gd
        public const float LajuAcuanJalan = 3.2f;   // laju / 3.2
        public const float KecepatanJalanMin = 0.6f;
        public const float KecepatanJalanMaks = 2.4f;
        /// <summary>Laju di bawah ini dianggap diam.</summary>
        public const float AmbangJalan = 0.05f;

        static readonly int pLaju = Animator.StringToHash("Laju");
        static readonly int pSerang = Animator.StringToHash("Serang");
        static readonly int pMati = Animator.StringToHash("Mati");
        static readonly int pKecJalan = Animator.StringToHash("KecepatanJalan");
        static readonly int pKecSerang = Animator.StringToHash("KecepatanSerang");

        static readonly int pKerja = Animator.StringToHash("Kerja");

        Animator animator;
        GameObject beliung, kapak;
        bool punyaKerja;
        float panjangKlipSerang = LamaSerang;
        bool mati;

        public bool SudahMati => mati;
        public Animator Animator => animator;

        void Awake()
        {
            animator = GetComponent<Animator>();
            CariPanjangKlipSerang();
            foreach (var p in animator.parameters) if (p.nameHash == pKerja) punyaKerja = true;
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Beliung") beliung = t.gameObject;
                else if (t.name == "Kapak") kapak = t.gameObject;
            }
            animator.SetFloat(pKecSerang, panjangKlipSerang / LamaSerang);
            animator.SetFloat(pKecJalan, 1f);
        }

        void CariPanjangKlipSerang()
        {
            panjangKlipSerang = LamaSerang;
            if (animator.runtimeAnimatorController == null) return;
            foreach (var klip in animator.runtimeAnimatorController.animationClips)
            {
                if (klip != null && klip.name == "Serang" && klip.length > 0.0001f)
                {
                    panjangKlipSerang = klip.length;
                    return;
                }
            }
        }

        /// <summary>Laju gerak unit (satuan dunia/detik). 0 = diam.</summary>
        public void SetLaju(float laju)
        {
            if (mati) return;
            animator.SetFloat(pLaju, laju);
            animator.SetFloat(pKecJalan, Mathf.Clamp(laju / LajuAcuanJalan, KecepatanJalanMin, KecepatanJalanMaks));
        }

        /// <summary>Ayunan kerja berulang; alat di tangan hanya tampak selagi bekerja.</summary>
        public void SetKerja(bool kerja, bool pakaiBeliung = false, bool pakaiKapak = false)
        {
            kerja &= !mati;
            if (punyaKerja) animator.SetBool(pKerja, kerja);
            if (beliung != null && beliung.activeSelf != (kerja && pakaiBeliung)) beliung.SetActive(kerja && pakaiBeliung);
            if (kapak != null && kapak.activeSelf != (kerja && pakaiKapak)) kapak.SetActive(kerja && pakaiKapak);
        }

        /// <summary>Mainkan ayunan serang selama LamaSerang (0,42 s); memulai ulang bila dipanggil lagi.</summary>
        public void Serang() { Serang(LamaSerang); }

        /// <summary>Mainkan ayunan serang selama <paramref name="lamaDetik"/> (kontrak IAnimasiWujud; game memakai 0,42).</summary>
        public void Serang(float lamaDetik)
        {
            if (mati) return;
            if (lamaDetik < 0.05f) lamaDetik = LamaSerang;
            animator.SetFloat(pKecSerang, panjangKlipSerang / lamaDetik);
            animator.SetTrigger(pSerang);
        }

        /// <summary>Mainkan animasi mati sekali, lalu bertahan di bingkai terakhir.</summary>
        public void Mati()
        {
            if (mati) return;
            SetKerja(false);
            mati = true;
            animator.ResetTrigger(pSerang);
            animator.SetTrigger(pMati);
        }

        /// <summary>Hidupkan lagi (dipakai bila objek dipakai ulang dari kolam objek).</summary>
        public void Hidupkan()
        {
            mati = false;
            animator.ResetTrigger(pMati);
            animator.ResetTrigger(pSerang);
            animator.SetFloat(pLaju, 0f);
            animator.Play("Diam", 0, Random.value);
        }

        /// <summary>Acak fase klip Diam supaya banyak unit tidak bergerak serempak.</summary>
        public void AcakFase()
        {
            animator.Play("Diam", 0, Random.value);
        }
    }
}
