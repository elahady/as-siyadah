using System.IO;
using AsSiyadah.Uji;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Membangun adegan Assets/Scenes/Uji/UjiBeban.unity (medan datar, matahari + bayangan, kamera strategi seperti game)
    /// dan membangun build Player Windows untuk pengukuran. Dipanggil lewat `unity command script run`.
    /// Kamera: sudut 52 derajat, jarak 30, fov 50 (nilai dari skrip/kamera.gd Godot).
    /// Cahaya: matahari rotasi (-55,-40,0) Godot, warna (1;0,95;0,85), bayangan 75 persen (skrip/utama.gd, tampilan.gd).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class UjiBebanPembangun
    {
        public const string PathAdegan = "Assets/Scenes/Uji/UjiBeban.unity";
        const string PathProfil = "Assets/Scenes/Uji/UjiBebanProfil.asset";
        const string PathTanah = "Assets/Scenes/Uji/UjiTanah.mat";

        public static string BangunAdegan()
        {
            Directory.CreateDirectory("Assets/Scenes/Uji");
            var adegan = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // kamera strategi
            var kam = new GameObject("Kamera");
            var c = kam.AddComponent<Camera>();
            kam.tag = "MainCamera";
            c.fieldOfView = 50f; c.nearClipPlane = 0.1f; c.farClipPlane = 300f;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.55f, 0.70f, 0.85f);
            c.allowHDR = true;
            float sudut = 52f * Mathf.Deg2Rad, jarak = 30f;
            kam.transform.position = new Vector3(0f, Mathf.Sin(sudut), Mathf.Cos(sudut)) * jarak;
            kam.transform.rotation = Quaternion.LookRotation(-kam.transform.position.normalized, Vector3.up);   // menghadap titik (0,0,0), ke arah -Z dan turun 52 derajat
            var dataKam = kam.AddComponent<UniversalAdditionalCameraData>();
            dataKam.renderPostProcessing = true;
            dataKam.antialiasing = AntialiasingMode.None;
            dataKam.renderShadows = true;

            // matahari (arah dihitung dari rotasi Godot (-55,-40,0): arah sinar = (0,369; -0,819; -0,440))
            var mat = new GameObject("Matahari");
            var l = mat.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = new Color(1.0f, 0.95f, 0.85f);
            l.intensity = 1.25f;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.75f;
            mat.transform.rotation = Quaternion.LookRotation(new Vector3(0.369f, -0.819f, -0.440f).normalized);
            mat.AddComponent<UniversalAdditionalLightData>();

            // lingkungan (tanpa skybox: kamera menunduk tidak melihat langit)
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.65f, 0.85f);
            RenderSettings.ambientEquatorColor = new Color(0.60f, 0.65f, 0.72f);
            RenderSettings.ambientGroundColor = new Color(0.33f, 0.40f, 0.28f);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.skybox = null;
            RenderSettings.fog = false;

            // medan datar 200 x 200
            var tanah = GameObject.CreatePrimitive(PrimitiveType.Plane);
            tanah.name = "Medan";
            tanah.transform.localScale = new Vector3(20f, 1f, 20f);
            Object.DestroyImmediate(tanah.GetComponent<MeshCollider>());
            var mTanah = AssetDatabase.LoadAssetAtPath<Material>(PathTanah);
            if (mTanah == null)
            {
                mTanah = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mTanah, PathTanah);
            }
            mTanah.SetColor("_BaseColor", new Color(0.34f, 0.46f, 0.23f));
            mTanah.SetFloat("_Smoothness", 0f);
            mTanah.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mTanah);
            tanah.GetComponent<MeshRenderer>().sharedMaterial = mTanah;

            // pascaproses: tonemapping + bloom ringan (mirip env Godot: filmic + glow)
            var profil = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PathProfil);
            if (profil == null)
            {
                profil = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profil, PathProfil);
            }
            profil.components.Clear();
            var tm = profil.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.ACES);
            var bl = profil.Add<Bloom>(true);
            bl.threshold.Override(1.3f);
            bl.intensity.Override(0.3f);
            bl.scatter.Override(0.6f);
            EditorUtility.SetDirty(profil);
            var vol = new GameObject("Volume").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profil;

            // penguji
            var peng = new GameObject("Penguji").AddComponent<UjiBeban>();
            peng.prefabPrajurit = AssetDatabase.LoadAssetAtPath<GameObject>(PembangunAset.PathPrefab);
            peng.prefabPrajuritRingan = AssetDatabase.LoadAssetAtPath<GameObject>(PembangunAset.PathPrefabRingan);
            peng.kamera = c;

            EditorSceneManager.SaveScene(adegan, PathAdegan);
            AssetDatabase.SaveAssets();
            return "Adegan disimpan: " + PathAdegan;
        }

        /// <summary>Build Player Windows 64 (Mono, tanpa Development) ke folder di luar repo. Pengaturan proyek tidak diubah.</summary>
        public static string BangunPlayer(string folder, bool frameTiming)
        {
            Directory.CreateDirectory(folder);
            bool asliFt = PlayerSettings.enableFrameTimingStats;
            try
            {
                PlayerSettings.enableFrameTimingStats = frameTiming;
                var opsi = new BuildPlayerOptions
                {
                    scenes = new[] { PathAdegan },
                    locationPathName = Path.Combine(folder, "UjiBeban.exe"),
                    target = BuildTarget.StandaloneWindows64,
                    options = BuildOptions.None,
                };
                var r = BuildPipeline.BuildPlayer(opsi);
                return "Build: " + r.summary.result + " ukuran " + (r.summary.totalSize / 1048576) + " MB waktu " + r.summary.totalTime + " error " + r.summary.totalErrors;
            }
            finally
            {
                PlayerSettings.enableFrameTimingStats = asliFt;
                AssetDatabase.SaveAssets();
            }
        }
    }
}
