#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace AsSiyadah.Model.EditorTools
{
    /// <summary>
    /// Alat Editor untuk model prosedural: membuat material bersama, membangun adegan uji
    /// Assets/Scenes/Uji/ModelLembar.unity, dan mengambil tangkapan layar tanpa jendela Game.
    /// Dipanggil dari menu AsSiyadah/Model atau lewat `unity command script eval`.
    /// </summary>
    public static class LembarModelEditor
    {
        public const string JalurAdegan = "Assets/Scenes/Uji/ModelLembar.unity";
        const string FolderBahan = "Assets/Materials/Model/Resources/AsSiyadah";
        static readonly string[] NamaBahan = { "Model_Biasa", "Model_Kilap", "Model_Cahaya" };

        [MenuItem("AsSiyadah/Model/Buat Material Bersama")]
        public static void BuatMaterial()
        {
            Directory.CreateDirectory(FolderBahan);
            var shader = Shader.Find("AsSiyadah/VertexColorLit");
            for (int mode = 0; mode < 3; mode++)
            {
                string jalur = FolderBahan + "/" + NamaBahan[mode] + ".mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(jalur);
                if (m == null)
                {
                    m = new Material(shader);
                    AssetDatabase.CreateAsset(m, jalur);
                }
                m.shader = shader;
                Rakit.TerapkanSetelan(m, mode);
                EditorUtility.SetDirty(m);
            }
            AssetDatabase.SaveAssets();
            Rakit.BersihkanBahan();
        }

        [MenuItem("AsSiyadah/Model/Buat Adegan Lembar")]
        public static void BuatAdegan()
        {
            var adegan = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var lembar = new GameObject("LembarModel");
            lembar.AddComponent<LembarModel>();

            var cahaya = new GameObject("Matahari");
            var l = cahaya.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = new Color(1f, 0.96f, 0.88f);
            l.intensity = 1.1f;
            l.shadows = LightShadows.Soft;
            cahaya.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
            cahaya.AddComponent<UniversalAdditionalLightData>();

            var kam = new GameObject("Kamera");
            kam.tag = "MainCamera";
            var c = kam.AddComponent<Camera>();
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.62f, 0.78f, 0.92f);
            c.fieldOfView = 35f;
            c.nearClipPlane = 0.3f;
            c.farClipPlane = 600f;
            kam.AddComponent<UniversalAdditionalCameraData>();
            kam.transform.position = new Vector3(0f, 40f, 78f);
            kam.transform.LookAt(new Vector3(0f, 0f, 8f));

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.66f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.52f, 0.5f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.26f, 0.22f);
            RenderSettings.fog = false;

            Directory.CreateDirectory(Path.GetDirectoryName(JalurAdegan));
            EditorSceneManager.SaveScene(adegan, JalurAdegan);
        }

        /// <summary>
        /// Render kamera adegan aktif ke PNG. fokus = titik yang dibidik, jarak dan sudut (derajat dari
        /// sumbu z ke atas) menentukan posisi kamera. Jarak bayangan dinaikkan sementara supaya
        /// seluruh lembar berbayang, lalu dikembalikan.
        /// </summary>
        public static string Tangkap(string jalur, float fokusX, float fokusY, float fokusZ, float jarak, float sudutAtas, float fov = 30f, int lebar = 1920, int tinggi = 1080)
        {
            var kam = Camera.main;
            if (kam == null)
                return "tidak ada kamera utama";
            var lembar = Object.FindAnyObjectByType<LembarModel>();
            if (lembar != null && lembar.transform.Find(LembarModel.NamaIsi) == null)
                lembar.Bangun();

            var fokus = new Vector3(fokusX, fokusY, fokusZ);
            float rad = sudutAtas * Mathf.Deg2Rad;
            kam.transform.position = fokus + new Vector3(0f, Mathf.Sin(rad), Mathf.Cos(rad)) * jarak;
            kam.transform.LookAt(fokus);
            kam.fieldOfView = fov;

            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            float jarakLama = 0f;
            if (urp != null)
            {
                jarakLama = urp.shadowDistance;
                urp.shadowDistance = Mathf.Max(jarakLama, jarak * 2.2f);
            }
            var rt = RenderTexture.GetTemporary(lebar, tinggi, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var lama = kam.targetTexture;
            var aktif = RenderTexture.active;
            try
            {
                kam.targetTexture = rt;
                kam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(lebar, tinggi, TextureFormat.RGB24, false, false);
                tex.ReadPixels(new Rect(0, 0, lebar, tinggi), 0, 0);
                tex.Apply();
                string folder = Path.GetDirectoryName(jalur);
                if (!string.IsNullOrEmpty(folder))
                    Directory.CreateDirectory(folder);
                File.WriteAllBytes(jalur, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
            }
            finally
            {
                kam.targetTexture = lama;
                RenderTexture.active = aktif;
                RenderTexture.ReleaseTemporary(rt);
                if (urp != null)
                    urp.shadowDistance = jarakLama;
            }
            return "ok " + Path.GetFullPath(jalur);
        }

        /// <summary>
        /// Membuat semua tangkapan layar untuk docs/grafis: lembar gabungan 2x2 (ikhtisar, unit, bangunan, alam)
        /// ke gabungan, serta dua gambar dekat (unit dan bangunan) berukuran penuh.
        /// </summary>
        public static string BuatGambar(string folderKeluar, string berkasGabungan)
        {
            var lembar = Object.FindAnyObjectByType<LembarModel>();
            if (lembar == null)
                return "adegan ModelLembar belum dibuka";
            lembar.Bangun();
            string tmp = Path.Combine(Path.GetTempPath(), "lembar-model");
            Directory.CreateDirectory(tmp);
            var sel = new[]
            {
                Tangkap(Path.Combine(tmp, "a.png"), 0f, 0f, -6f, 135f, 52f, 32f, 1280, 720),
                Tangkap(Path.Combine(tmp, "b.png"), 0f, 0.9f, 30f, 30f, 16f, 30f, 1280, 720),
                Tangkap(Path.Combine(tmp, "c.png"), 5f, 2f, 4f, 78f, 30f, 30f, 1280, 720),
                Tangkap(Path.Combine(tmp, "d.png"), 0f, 1.5f, -46f, 44f, 28f, 30f, 1280, 720),
            };
            Directory.CreateDirectory(folderKeluar);
            var hasil = Gabung(new[] { "a", "b", "c", "d" }, tmp, Path.Combine(folderKeluar, berkasGabungan), 1280, 720);
            Tangkap(Path.Combine(folderKeluar, "unity-model-prosedural-unit.png"), 0f, 0.9f, 30f, 28f, 14f, 30f, 1920, 1080);
            Tangkap(Path.Combine(folderKeluar, "unity-model-prosedural-bangunan.png"), 5f, 2f, 4f, 72f, 30f, 30f, 1920, 1080);
            Tangkap(Path.Combine(folderKeluar, "unity-model-prosedural-alam.png"), 0f, 1.2f, -46f, 36f, 24f, 30f, 1920, 1080);
            return hasil + " | " + string.Join(" ", sel);
        }

        static string Gabung(string[] nama, string tmp, string keluar, int w, int h)
        {
            var hasil = new Texture2D(w * 2, h * 2, TextureFormat.RGB24, false, false);
            for (int i = 0; i < 4; i++)
            {
                var t = new Texture2D(2, 2, TextureFormat.RGB24, false, false);
                t.LoadImage(File.ReadAllBytes(Path.Combine(tmp, nama[i] + ".png")));
                int kol = i % 2;
                int baris = 1 - i / 2; // piksel (0,0) di kiri bawah
                hasil.SetPixels(kol * w, baris * h, w, h, t.GetPixels());
                Object.DestroyImmediate(t);
            }
            hasil.Apply();
            File.WriteAllBytes(keluar, hasil.EncodeToPNG());
            Object.DestroyImmediate(hasil);
            return "gabungan " + keluar;
        }
    }
}
#endif
