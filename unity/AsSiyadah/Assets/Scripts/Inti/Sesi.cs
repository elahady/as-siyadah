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

        public static string DaerahLawan = "tuban";
        public static List<string> Dikuasai = new List<string> { "lamongan" };
        /// <summary>Mode uji tahap 1: 20 unit, tanpa modul.</summary>
        public static bool ModeUji = false;
        /// <summary>
        /// Medan yang dibangun <see cref="Utama"/>. Bawaan Arena; uji Jatim mengaturnya SEBELUM membuat Utama.
        /// Dikembalikan ke Arena oleh <see cref="Setel"/> (state statis bertahan antar-uji karena domain reload dimatikan).
        /// </summary>
        public static ModeMedan Mode = ModeMedan.Arena;

        /// <summary>Kembalikan keadaan awal (dipakai uji agar tidak saling mempengaruhi).</summary>
        public static void Setel()
        {
            DaerahLawan = "tuban";
            Dikuasai = new List<string> { "lamongan" };
            ModeUji = false;
            Mode = ModeMedan.Arena;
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
