using System.Collections.Generic;
using UnityEngine.SceneManagement;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Keadaan yang bertahan antar adegan, kampanye dan pertempuran (padanan sesi.gd). Statis.
    /// Juga tempat nama adegan dan pintasan pindah adegan.
    /// </summary>
    public static class Sesi
    {
        public const string AdeganPertempuran = "Utama";
        public const string AdeganKampanye = "Kampanye";

        public static string DaerahLawan = "tuban";
        public static List<string> Dikuasai = new List<string> { "lamongan" };
        /// <summary>Mode uji tahap 1: 20 unit, tanpa modul.</summary>
        public static bool ModeUji = false;

        /// <summary>Kembalikan keadaan awal (dipakai uji agar tidak saling mempengaruhi).</summary>
        public static void Setel()
        {
            DaerahLawan = "tuban";
            Dikuasai = new List<string> { "lamongan" };
            ModeUji = false;
        }

        /// <summary>Padanan get_tree().change_scene_to_file(kampanye). Waktu dilanjutkan (Time.timeScale = 1).</summary>
        public static void KeKampanye()
        {
            UnityEngine.Time.timeScale = 1f;
            SceneManager.LoadScene(AdeganKampanye);
        }

        public static void KePertempuran()
        {
            UnityEngine.Time.timeScale = 1f;
            SceneManager.LoadScene(AdeganPertempuran);
        }
    }
}
