using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AsSiyadah.EditorTools
{
    /// <summary>
    /// Membuat ulang adegan Utama.unity dan Kampanye.unity (masing-masing hanya berisi pemicu bootstrap),
    /// mendaftarkannya di Build Settings, dan menyetel pengaturan proyek yang dibutuhkan fondasi
    /// (Fixed Timestep 1/60 seperti Godot, jendela bawaan 1600x900, layar penuh bawaan).
    /// Menu: As-Siyadah > Buat Adegan dan Pengaturan Proyek. Dari terminal:
    /// <c>unity command script run --file ... --entry</c> atau <c>-executeMethod AsSiyadah.EditorTools.PembuatAdegan.Buat</c>.
    /// Idempoten: aman dijalankan ulang.
    /// </summary>
    public static class PembuatAdegan
    {
        public const string JalurUtama = "Assets/Scenes/Utama.unity";
        public const string JalurKampanye = "Assets/Scenes/Kampanye.unity";

        [MenuItem("As-Siyadah/Buat Adegan dan Pengaturan Proyek")]
        public static void Buat()
        {
            Directory.CreateDirectory("Assets/Scenes");

            var utama = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Utama").AddComponent<Utama>();
            EditorSceneManager.SaveScene(utama, JalurUtama);

            var kampanye = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Kampanye").AddComponent<PemicuKampanye>();
            EditorSceneManager.SaveScene(kampanye, JalurKampanye);

            // Kampanye lebih dulu (seperti run/main_scene Godot), lalu pertempuran.
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(JalurKampanye, true),
                new EditorBuildSettingsScene(JalurUtama, true),
            };

            // Fixed Timestep 1/60 (Godot physics 60 Hz).
            var waktu = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset");
            if (waktu.Length > 0)
            {
                var so = new SerializedObject(waktu[0]);
                var p = so.FindProperty("Fixed Timestep");
                if (p != null)
                {
                    p.floatValue = 1f / 60f;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            PlayerSettings.productName = "As-Siyadah";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[PembuatAdegan] Adegan Utama dan Kampanye dibuat; Build Settings dan pengaturan proyek disetel.");
        }

        /// <summary>Untuk -executeMethod / script run (mengembalikan 1).</summary>
        public static int BuatDanKembali()
        {
            Buat();
            return 1;
        }
    }
}
