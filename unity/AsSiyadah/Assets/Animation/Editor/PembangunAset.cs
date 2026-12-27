using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Membangun ulang aset karakter dari FBX hasil Blender secara berulang-ulang (idempoten):
    /// setelan impor (klip, skala, rangka), material URP Lit (Seragam + WARNA_TIM), Controller Animator,
    /// dan prefab. Dipakai prajurit (<see cref="Bangun"/>, <see cref="BangunRingan"/>) dan warga
    /// (<see cref="BangunWarga"/>, <see cref="BangunWargaRingan"/>); kontrak klip sama (Diam, Jalan, Serang, Mati).
    /// Dipanggil dari terminal lewat `unity command script run` atau mode batch (<see cref="BangunWargaBatch"/>);
    /// lihat docs/status-unity/prajurit.md dan warga-unity.md.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class PembangunAset
    {
        /// <summary>Semua jalur berkas satu karakter (satu varian model: penuh atau ringan).</summary>
        sealed class Jalur
        {
            public string Fbx, FolderTekstur, FolderMaterial, PathController, PathPrefab;
            public string NamaSeragam, NamaPrefab, NamaAtlas;
            /// <summary>Skala akar prefab (0 = 1). Pahlawan: sama dengan <see cref="Model.ModelUnit.SkalaJenis"/> supaya ukurannya tidak berubah dari model prosedural.</summary>
            public float Skala;
        }

        public const string Fbx = "Assets/Models/Prajurit/prajurit.fbx";
        public const string PathController = "Assets/Animation/PrajuritAnim.controller";
        public const string PathPrefab = "Assets/Resources/Unit/Prajurit.prefab";
        public const string FbxRingan = "Assets/Models/Prajurit/prajurit-ringan.fbx";
        public const string PathPrefabRingan = "Assets/Prefabs/Prajurit/PrajuritRingan.prefab";

        public const string FbxWarga = "Assets/Models/Warga/warga.fbx";
        public const string FbxWargaRingan = "Assets/Models/Warga/warga-ringan.fbx";
        public const string PathControllerWarga = "Assets/Animation/WargaAnim.controller";
        public const string PathControllerWargaRingan = "Assets/Animation/WargaRinganAnim.controller";
        public const string PathPrefabWarga = "Assets/Resources/Unit/Warga.prefab";
        public const string PathPrefabWargaRingan = "Assets/Prefabs/Warga/WargaRingan.prefab";

        public const string FbxRoziq = "Assets/Models/Roziq/roziq.fbx";
        public const string FbxRoziqRingan = "Assets/Models/Roziq/roziq-ringan.fbx";
        public const string PathControllerRoziq = "Assets/Animation/RoziqAnim.controller";
        public const string PathControllerRoziqRingan = "Assets/Animation/RoziqRinganAnim.controller";
        public const string PathPrefabRoziq = "Assets/Resources/Unit/Roziq.prefab";
        public const string PathPrefabRoziqRingan = "Assets/Prefabs/Roziq/RoziqRingan.prefab";

        static readonly Jalur JalurPrajurit = new Jalur
        {
            Fbx = Fbx, FolderTekstur = "Assets/Models/Prajurit/Tekstur", FolderMaterial = "Assets/Materials/Prajurit",
            PathController = PathController, PathPrefab = PathPrefab,
            NamaSeragam = "Seragam", NamaPrefab = "Prajurit", NamaAtlas = "PrajuritAtlas",
        };

        static readonly Jalur JalurPrajuritRingan = new Jalur
        {
            Fbx = FbxRingan, FolderTekstur = "Assets/Models/Prajurit/TeksturRingan", FolderMaterial = "Assets/Materials/Prajurit",
            PathController = "Assets/Animation/PrajuritRinganAnim.controller", PathPrefab = PathPrefabRingan,
            NamaSeragam = "Seragam_Ringan", NamaPrefab = "PrajuritRingan", NamaAtlas = "PrajuritRinganAtlas",
        };

        static readonly Jalur JalurWarga = new Jalur
        {
            Fbx = FbxWarga, FolderTekstur = "Assets/Models/Warga/Tekstur", FolderMaterial = "Assets/Materials/Warga",
            PathController = PathControllerWarga, PathPrefab = PathPrefabWarga,
            NamaSeragam = "Seragam", NamaPrefab = "Warga", NamaAtlas = "WargaAtlas",
        };

        static readonly Jalur JalurWargaRingan = new Jalur
        {
            Fbx = FbxWargaRingan, FolderTekstur = "Assets/Models/Warga/TeksturRingan", FolderMaterial = "Assets/Materials/Warga",
            PathController = PathControllerWargaRingan, PathPrefab = PathPrefabWargaRingan,
            NamaSeragam = "Seragam_Ringan", NamaPrefab = "WargaRingan", NamaAtlas = "WargaRinganAtlas",
        };

        static readonly Jalur JalurRoziq = new Jalur
        {
            Fbx = FbxRoziq, FolderTekstur = "Assets/Models/Roziq/Tekstur", FolderMaterial = "Assets/Materials/Roziq",
            PathController = PathControllerRoziq, PathPrefab = PathPrefabRoziq,
            NamaSeragam = "Seragam", NamaPrefab = "Roziq", NamaAtlas = "RoziqAtlas",
            Skala = Model.ModelUnit.SkalaJenis("roziq"),
        };

        static readonly Jalur JalurRoziqRingan = new Jalur
        {
            Fbx = FbxRoziqRingan, FolderTekstur = "Assets/Models/Roziq/TeksturRingan", FolderMaterial = "Assets/Materials/Roziq",
            PathController = PathControllerRoziqRingan, PathPrefab = PathPrefabRoziqRingan,
            NamaSeragam = "Seragam_Ringan", NamaPrefab = "RoziqRingan", NamaAtlas = "RoziqRinganAtlas",
            Skala = Model.ModelUnit.SkalaJenis("roziq"),
        };

        // jalur yang sedang dibangun (diatur oleh Jalankan)
        static Jalur j = JalurPrajurit;

        // nama take di FBX (nama aksi Blender, diawali nama rangka) -> nama klip di Unity, berulang?, jumlah bingkai yang dibuang di ujung
        static readonly (string take, string nama, bool ulang, int buangAkhir)[] Klip =
        {
            ("Rangka|Diam-loop", "Diam", true, 1),    // bingkai terakhir = bingkai pertama (siklus penuh), dibuang agar tidak tersendat
            ("Rangka|Jalan-loop", "Jalan", true, 1),
            ("Rangka|Serang", "Serang", false, 0),
            ("Rangka|Mati", "Mati", false, 0),
            ("Rangka|Kerja-loop", "Kerja", true, 1),   // hanya warga
        };

        /// <summary>Model ringan prajurit (hasil Blender --segiempat 2400 --gabung): satu mesh, dua submesh, ±4,8 ribu segitiga.</summary>
        public static string BangunRingan() { return Jalankan(JalurPrajuritRingan); }

        public static string Bangun() { return Jalankan(JalurPrajurit); }

        /// <summary>Warga model penuh: Resources/Unit/Warga.prefab (dimuat <see cref="ModelPrefab"/>).</summary>
        public static string BangunWarga() { return Jalankan(JalurWarga); }

        /// <summary>Warga model ringan (satu renderer, ±4,8 ribu segitiga): Prefabs/Warga/WargaRingan.prefab.</summary>
        public static string BangunWargaRingan() { return Jalankan(JalurWargaRingan); }

        /// <summary>Roziq (pahlawan pemain) model penuh: Resources/Unit/Roziq.prefab, skala akar sama dengan data ModelUnit.</summary>
        public static string BangunRoziq() { return Jalankan(JalurRoziq); }

        /// <summary>Roziq model ringan: Prefabs/Roziq/RoziqRingan.prefab.</summary>
        public static string BangunRoziqRingan() { return Jalankan(JalurRoziqRingan); }

        /// <summary>Titik masuk mode batch untuk Roziq (penuh dan ringan).</summary>
        public static void BangunRoziqBatch()
        {
            Debug.Log("[PembangunAset] Roziq penuh:\n" + BangunRoziq());
            Debug.Log("[PembangunAset] Roziq ringan:\n" + BangunRoziqRingan());
        }

        /// <summary>Titik masuk mode batch untuk prajurit (penuh dan ringan); hasilnya harus identik dengan aset yang sudah ada.</summary>
        public static void BangunPrajuritBatch()
        {
            Debug.Log("[PembangunAset] Prajurit penuh:\n" + Bangun());
            Debug.Log("[PembangunAset] Prajurit ringan:\n" + BangunRingan());
        }

        /// <summary>Titik masuk mode batch: `Unity -batchmode -nographics -quit -executeMethod AsSiyadah.Tampilan.PembangunAset.BangunWargaBatch`.</summary>
        public static void BangunWargaBatch()
        {
            Debug.Log("[PembangunAset] Warga penuh:\n" + BangunWarga());
            Debug.Log("[PembangunAset] Warga ringan:\n" + BangunWargaRingan());
        }

        static string Jalankan(Jalur jalur)
        {
            j = jalur;
            var log = new System.Text.StringBuilder();
            Directory.CreateDirectory(j.FolderTekstur);
            Directory.CreateDirectory(j.FolderMaterial);
            Directory.CreateDirectory("Assets/Animation");
            Directory.CreateDirectory(Path.GetDirectoryName(j.PathPrefab));
            Directory.CreateDirectory("Assets/Resources/Unit");

            AssetDatabase.ImportAsset(j.Fbx, ImportAssetOptions.ForceUpdate);
            EkstrakTekstur(log);
            var seragam = BuatMaterial(j.NamaSeragam, log);
            var tim = BuatMaterial("WARNA_TIM", log);
            AturImpor(seragam, tim, log);
            var kontrol = BuatController(log);
            BuatPrefab(kontrol, log);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(j.PathPrefab, ImportAssetOptions.ForceUpdate);
            AssetDatabase.Refresh();
            return log.ToString();
        }

        static void EkstrakTekstur(System.Text.StringBuilder log)
        {
            var tujuan = j.FolderTekstur + "/" + j.NamaAtlas + ".png";
            if (!File.Exists(tujuan))
            {
                // Atlas tertanam di FBX. FBX dari Blender menamai berkasnya "prajurit.fbm" (tanpa ekstensi), jadi ekstrak ke
                // folder sementara, salin byte-nya sebagai PNG biasa, lalu hapus hasil ekstraknya.
                var sementara = Path.GetDirectoryName(j.Fbx).Replace('\\', '/') + "/_ekstrak";
                Directory.CreateDirectory(sementara);
                var imp = (ModelImporter)AssetImporter.GetAtPath(j.Fbx);
                bool ok = imp.ExtractTextures(sementara);
                AssetDatabase.Refresh();
                string sumber = null;
                foreach (var f in Directory.GetFiles(sementara)) if (!f.EndsWith(".meta")) sumber = f;
                log.AppendLine("ExtractTextures: " + ok + " -> " + sumber);
                Directory.CreateDirectory(j.FolderTekstur);
                if (sumber != null) File.Copy(sumber, tujuan, true);
                AssetDatabase.DeleteAsset(sementara);
                AssetDatabase.Refresh();
            }
            var p = tujuan;
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
            ti.mipmapEnabled = true;
            ti.anisoLevel = 4;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.SaveAndReimport();
            log.AppendLine("Tekstur: " + p);
        }

        static Texture2D Atlas()
        {
            foreach (var f in Directory.GetFiles(j.FolderTekstur, "*.png"))
                return AssetDatabase.LoadAssetAtPath<Texture2D>(f.Replace('\\', '/'));
            return null;
        }

        static Material BuatMaterial(string nama, System.Text.StringBuilder log)
        {
            var path = j.FolderMaterial + "/" + nama + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.enableInstancing = true;
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.12f);
            if (nama != "WARNA_TIM")
            {
                m.SetTexture("_BaseMap", Atlas());
                m.SetColor("_BaseColor", Color.white);
            }
            else
            {
                m.SetTexture("_BaseMap", null);
                m.SetColor("_BaseColor", new Color(0.80f, 0.10f, 0.10f, 1f)); // sama dengan WARNA_TIM bawaan Blender; diganti WarnaTim
                m.SetFloat("_Smoothness", 0.08f);
            }
            EditorUtility.SetDirty(m);
            log.AppendLine("Material: " + path);
            return m;
        }

        static void AturImpor(Material seragam, Material tim, System.Text.StringBuilder log)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(j.Fbx);
            imp.globalScale = 1f;
            imp.useFileScale = true;
            imp.importBlendShapes = false;
            imp.importVisibility = false;
            imp.importCameras = false;
            imp.importLights = false;
            imp.isReadable = false;
            imp.meshCompression = ModelImporterMeshCompression.Off;
            imp.optimizeMeshPolygons = true;
            imp.optimizeMeshVertices = true;
            imp.weldVertices = true;
            imp.generateSecondaryUV = false;
            imp.skinWeights = ModelImporterSkinWeights.Standard;   // maksimum 4 pengaruh tulang per titik

            // material eksternal (URP Lit) menggantikan material bawaan FBX
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            imp.materialName = ModelImporterMaterialName.BasedOnMaterialName;
            foreach (var kv in new List<AssetImporter.SourceAssetIdentifier>(imp.GetExternalObjectMap().Keys))
                imp.RemoveRemap(kv);
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Seragam"), seragam);
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "WARNA_TIM"), tim);

            // rangka: Generic (rangka dibuat generik, bukan Humanoid)
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.importAnimation = true;
            imp.animationCompression = ModelImporterAnimationCompression.Optimal;
            imp.optimizeGameObjects = true;   // tulang tidak muncul sebagai GameObject: Animator jauh lebih murah untuk ratusan unit

            var bawaan = imp.defaultClipAnimations;
            var daftar = new List<ModelImporterClipAnimation>();
            foreach (var k in Klip)
            {
                ModelImporterClipAnimation sumber = null;
                foreach (var d in bawaan) if (d.takeName == k.take) sumber = d;
                if (sumber == null)
                {
                    if (k.nama != "Kerja") log.AppendLine("PERINGATAN: take tidak ditemukan: " + k.take);
                    continue;
                }
                sumber.name = k.nama;
                sumber.loopTime = k.ulang;
                sumber.loopPose = false;
                sumber.lastFrame = sumber.lastFrame - k.buangAkhir;
                sumber.lockRootRotation = false;
                sumber.lockRootHeightY = false;
                sumber.lockRootPositionXZ = false;
                daftar.Add(sumber);
                log.AppendLine("Klip " + k.nama + " bingkai " + sumber.firstFrame + "-" + sumber.lastFrame + " berulang=" + k.ulang);
            }
            imp.clipAnimations = daftar.ToArray();
            imp.SaveAndReimport();
        }

        static AnimatorController BuatController(System.Text.StringBuilder log)
        {
            if (File.Exists(j.PathController)) AssetDatabase.DeleteAsset(j.PathController);
            var c = AnimatorController.CreateAnimatorControllerAtPath(j.PathController);
            c.AddParameter("Laju", AnimatorControllerParameterType.Float);
            c.AddParameter("Serang", AnimatorControllerParameterType.Trigger);
            c.AddParameter("Mati", AnimatorControllerParameterType.Trigger);
            c.AddParameter(new AnimatorControllerParameter { name = "KecepatanJalan", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            c.AddParameter(new AnimatorControllerParameter { name = "KecepatanSerang", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });

            var klip = new Dictionary<string, AnimationClip>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(j.Fbx))
                if (o is AnimationClip ac && !ac.name.StartsWith("__preview__")) klip[ac.name] = ac;

            var sm = c.layers[0].stateMachine;
            var diam = sm.AddState("Diam", new Vector3(260, 0));
            var jalan = sm.AddState("Jalan", new Vector3(520, 0));
            var serang = sm.AddState("Serang", new Vector3(390, 120));
            var mati = sm.AddState("Mati", new Vector3(390, -120));
            diam.motion = klip["Diam"];
            jalan.motion = klip["Jalan"];
            serang.motion = klip["Serang"];
            mati.motion = klip["Mati"];
            jalan.speedParameterActive = true; jalan.speedParameter = "KecepatanJalan";
            serang.speedParameterActive = true; serang.speedParameter = "KecepatanSerang";
            sm.defaultState = diam;
            diam.writeDefaultValues = false; jalan.writeDefaultValues = false; serang.writeDefaultValues = false; mati.writeDefaultValues = false;

            const float campur = 0.12f;   // sama dengan blend 0,12 s di tampilan.gd (ap.play(mau, 0.12))
            const float ambang = 0.05f;

            AnimatorStateTransition T(AnimatorState dari, AnimatorState ke, bool keluarWaktu, float waktuKeluar, float lama)
            {
                var t = dari.AddTransition(ke);
                t.hasExitTime = keluarWaktu;
                t.exitTime = waktuKeluar;
                t.hasFixedDuration = true;
                t.duration = lama;
                t.offset = 0f;
                t.interruptionSource = TransitionInterruptionSource.None;
                t.canTransitionToSelf = false;
                return t;
            }

            var t1 = T(diam, jalan, false, 0, campur);
            t1.AddCondition(AnimatorConditionMode.Greater, ambang, "Laju");
            var t2 = T(jalan, diam, false, 0, campur);
            t2.AddCondition(AnimatorConditionMode.Less, ambang, "Laju");

            // Serang dari mana pun kecuali Mati (PengendaliAnimasi juga tidak memicu Serang setelah mati)
            var ts = sm.AddAnyStateTransition(serang);
            ts.hasExitTime = false; ts.hasFixedDuration = true; ts.duration = campur; ts.canTransitionToSelf = true;
            ts.AddCondition(AnimatorConditionMode.If, 0, "Serang");

            // Serang selesai (kecepatan klip diatur agar tepat 0,42 s) lalu kembali ke Jalan atau Diam menurut laju
            var s1 = T(serang, jalan, true, 1f, campur);
            s1.AddCondition(AnimatorConditionMode.Greater, ambang, "Laju");
            var s2 = T(serang, diam, true, 1f, campur);
            s2.AddCondition(AnimatorConditionMode.Less, ambang, "Laju");

            // Kerja (menambang, menebang, membangun): masuk dari Diam, keluar bila selesai atau mulai berjalan.
            if (klip.TryGetValue("Kerja", out var klipKerja))
            {
                c.AddParameter("Kerja", AnimatorControllerParameterType.Bool);
                var kerja = sm.AddState("Kerja", new Vector3(260, 120));
                kerja.motion = klipKerja;
                kerja.writeDefaultValues = false;
                T(diam, kerja, false, 0, campur).AddCondition(AnimatorConditionMode.If, 0, "Kerja");
                T(kerja, jalan, false, 0, campur).AddCondition(AnimatorConditionMode.Greater, ambang, "Laju");
                T(kerja, diam, false, 0, campur).AddCondition(AnimatorConditionMode.IfNot, 0, "Kerja");
            }

            var tm = sm.AddAnyStateTransition(mati);
            tm.hasExitTime = false; tm.hasFixedDuration = true; tm.duration = campur; tm.canTransitionToSelf = false;
            tm.AddCondition(AnimatorConditionMode.If, 0, "Mati");

            EditorUtility.SetDirty(c);
            log.AppendLine("Controller: " + j.PathController + " klip: " + string.Join(",", klip.Keys));
            return c;
        }

        static void BuatPrefab(AnimatorController kontrol, System.Text.StringBuilder log)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(j.Fbx);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            go.name = j.NamaPrefab;
            if (j.Skala > 0f) go.transform.localScale = Vector3.one * j.Skala;
            var an = go.GetComponent<Animator>();
            if (an == null) an = go.AddComponent<Animator>();
            an.runtimeAnimatorController = kontrol;
            an.applyRootMotion = false;
            an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (an.avatar == null)
            {
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(j.Fbx))
                    if (o is Avatar av) an.avatar = av;
            }
            if (go.GetComponent<PengendaliAnimasi>() == null) go.AddComponent<PengendaliAnimasi>();
            if (go.GetComponent<WarnaTim>() == null) go.AddComponent<WarnaTim>();
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.updateWhenOffscreen = false;
                r.skinnedMotionVectors = false;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            }
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                if (t.name == "Beliung" || t.name == "Kapak") t.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(go, j.PathPrefab);
            Object.DestroyImmediate(go);
            log.AppendLine("Prefab: " + j.PathPrefab);
        }
    }
}
