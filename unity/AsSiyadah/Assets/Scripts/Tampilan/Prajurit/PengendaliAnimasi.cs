using UnityEngine;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Jembatan kode game ke Animator prajurit (padanan _animasi_glb di skrip/modul/tampilan.gd).
    /// Kode game memanggil: SetLaju(laju gerak unit), Serang(), Mati().
    /// Aturan yang disalin dari Godot:
    ///   - prioritas klip: Serang di atas Jalan di atas Diam;
    ///   - Serang selesai dalam LamaSerang = 0,42 s (kecepatan klip = panjang klip / 0,42);
    ///   - Jalan: kecepatan klip = clamp(laju / 3,2 ; 0,6 ; 2,4);
    ///   - Mati sekali main dan bertahan di bingkai terakhir.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Animator))]
    public class PengendaliAnimasi : MonoBehaviour
    {
        public const float LamaSerang = 0.42f;      // LAMA_SERANG di tampilan.gd
        public const float LajuAcuanJalan = 3.2f;   // laju / 3.2
        public const float KecepatanJalanMin = 0.6f;
        public const float KecepatanJalanMaks = 2.4f;
        /// <summary>Laju di bawah ini dianggap diam (Godot: unit dianggap berjalan bila bergerak).</summary>
        public const float AmbangJalan = 0.05f;

        static readonly int pLaju = Animator.StringToHash("Laju");
        static readonly int pSerang = Animator.StringToHash("Serang");
        static readonly int pMati = Animator.StringToHash("Mati");
        static readonly int pKecJalan = Animator.StringToHash("KecepatanJalan");
        static readonly int pKecSerang = Animator.StringToHash("KecepatanSerang");

        Animator animator;
        float kecepatanSerang = 1f;
        bool mati;

        public bool SudahMati => mati;
        public Animator Animator => animator;

        void Awake()
        {
            animator = GetComponent<Animator>();
            HitungKecepatanSerang();
            animator.SetFloat(pKecSerang, kecepatanSerang);
            animator.SetFloat(pKecJalan, 1f);
        }

        void OnEnable()
        {
            if (animator == null) return;
            mati = false;
        }

        void HitungKecepatanSerang()
        {
            kecepatanSerang = 1f;
            if (animator.runtimeAnimatorController == null) return;
            foreach (var klip in animator.runtimeAnimatorController.animationClips)
            {
                if (klip != null && klip.name == "Serang" && klip.length > 0.0001f)
                {
                    kecepatanSerang = klip.length / LamaSerang;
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

        /// <summary>Mainkan ayunan serang (memulai ulang bila dipanggil lagi).</summary>
        public void Serang()
        {
            if (mati) return;
            animator.SetFloat(pKecSerang, kecepatanSerang);
            animator.SetTrigger(pSerang);
        }

        /// <summary>Mainkan animasi mati sekali, lalu bertahan di bingkai terakhir.</summary>
        public void Mati()
        {
            if (mati) return;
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
