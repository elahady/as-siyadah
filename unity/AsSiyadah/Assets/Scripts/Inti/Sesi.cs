using System.Collections.Generic;
using UnityEngine.SceneManagement;

namespace AsSiyadah.Inti
{
    /// <summary>Medan permainan: arena kecil lama (100 x 100 m) atau peta Jawa Timur asli (docs/RENCANA-MEDAN-JATIM.md).</summary>
    public enum ModeMedan
    {
        Arena = 0,
        Jatim = 1,
    }

    /// <summary>
    /// Keadaan yang bertahan antar adegan, kampanye dan pertempuran (padanan sesi.gd). Statis.
    /// Juga tempat nama adegan dan pintasan pindah adegan.
    /// </summary>
    public static class Sesi
    {
        public const string AdeganPertempuran = "Utama";
        public const string AdeganKampanye = "Kampanye";
        public const string AdeganJatim = "Jatim";

        public static string DaerahLawan = "tuban";
        public static List<string> Dikuasai = new List<string> { "lamongan" };
        /// <summary>Mode uji tahap 1: 20 unit, tanpa modul.</summary>
        public static bool ModeUji = false;
        /// <summary>
        /// Medan yang dibangun <see cref="Utama"/>. Bawaan Arena; uji Jatim mengaturnya SEBELUM membuat Utama.
        /// Dikembalikan ke Arena oleh <see cref="Setel"/> (state statis bertahan antar-uji karena domain reload dimatikan).
        /// </summary>
        public static ModeMedan Mode = ModeMedan.Arena;
        /// <summary>
        /// Daerah yang disorot kamera saat adegan Jatim dibuka dari peta kampanye (<see cref="KeJatim"/>); "" = awal biasa di Lamongan.
        /// Dihabiskan <c>Utama</c> sekali pakai dan dikosongkan oleh <see cref="Setel"/>.
        /// </summary>
        public static string FokusJatim = "";

        /// <summary>Kembalikan keadaan awal (dipakai uji agar tidak saling mempengaruhi).</summary>
        public static void Setel()
        {
            DaerahLawan = "tuban";
            Dikuasai = new List<string> { "lamongan" };
            ModeUji = false;
            Mode = ModeMedan.Arena;
            FokusJatim = "";
        }

        /// <summary>Padanan get_tree().change_scene_to_file(kampanye). Waktu dilanjutkan (Time.timeScale = 1).</summary>
        public static void KeKampanye()
        {
            UnityEngine.Time.timeScale = 1f;
            // Pulang dari medan Jatim: kepemilikan Jatim tidak boleh bocor ke progres kampanye (peta kampanye memuat progresnya dari berkas).
            if (Mode == ModeMedan.Jatim) Dikuasai = new List<string> { "lamongan" };
            Mode = ModeMedan.Arena;
            FokusJatim = "";
            SceneManager.LoadScene(AdeganKampanye);
        }

        /// <summary>Arena lama (satu daerah lawan, <see cref="DaerahLawan"/>). Mode dikembalikan ke Arena (bisa datang dari Jatim).</summary>
        public static void KePertempuran()
        {
            UnityEngine.Time.timeScale = 1f;
            Mode = ModeMedan.Arena;
            FokusJatim = "";
            SceneManager.LoadScene(AdeganPertempuran);
        }

        /// <summary>
        /// Pintasan dari peta kampanye ke peta permainan Jatim (adegan Jatim.unity). <paramref name="fokus"/> = kunci daerah yang disorot
        /// kamera saat mulai (kosong atau tak dikenal = awal biasa di Lamongan). Pemain tetap mulai dari Lamongan.
        /// </summary>
        public static void KeJatim(string fokus = "")
        {
            UnityEngine.Time.timeScale = 1f;
            Mode = ModeMedan.Jatim;
            FokusJatim = fokus ?? "";
            SceneManager.LoadScene(AdeganJatim);
        }
    }
}
