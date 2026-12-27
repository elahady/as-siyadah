using System.Collections.Generic;
using AsSiyadah.Tampilan;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace AsSiyadah.Tests.Warga.EditMode
{
    /// <summary>
    /// Uji aset Warga dari Blender: prefab, Animator, material, WarnaTim, ukuran dunia, jumlah segitiga.
    /// Kontraknya sama dengan prajurit (PrajuritAsetTests); dibangun oleh PembangunAset.BangunWarga().
    /// </summary>
    public class WargaAsetTests
    {
        const string PathPrefab = "Assets/Resources/Unit/Warga.prefab";
        const string PathPrefabRingan = "Assets/Prefabs/Warga/WargaRingan.prefab";
        const string PathController = "Assets/Animation/WargaAnim.controller";
        const string PathControllerRingan = "Assets/Animation/WargaRinganAnim.controller";

        static GameObject Prefab(string path = PathPrefab) => AssetDatabase.LoadAssetAtPath<GameObject>(path);

        static int Segitiga(GameObject go)
        {
            long n = 0;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var m = r.sharedMesh;
                if (m == null) continue;
                for (int i = 0; i < m.subMeshCount; i++) n += m.GetIndexCount(i) / 3;
            }
            return (int)n;
        }

        /// <summary>Kotak dunia semua titik mesh yang sudah dipose (BakeMesh), model berdiri di titik asal.</summary>
        static Bounds Ukur(GameObject go)
        {
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            var kotak = new Bounds();
            bool awal = true;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var m = new Mesh();
                r.BakeMesh(m, true);
                var t = r.transform;
                foreach (var v in m.vertices)
                {
                    var w = t.TransformPoint(v);
                    if (awal) { kotak = new Bounds(w, Vector3.zero); awal = false; }
                    else kotak.Encapsulate(w);
                }
                Object.DestroyImmediate(m);
            }
            return kotak;
        }

        // ------------------------------------------------------------------ prefab dan Animator

        [TestCase(PathPrefab)]
        [TestCase(PathPrefabRingan)]
        public void Prefab_PunyaKomponenYangDiminta(string path)
        {
            var p = Prefab(path);
            Assert.IsNotNull(p, path + " tidak ada");
            Assert.IsNotNull(p.GetComponent<Animator>());
            Assert.IsNotNull(p.GetComponent<PengendaliAnimasi>());
            Assert.IsNotNull(p.GetComponent<WarnaTim>());
            Assert.IsFalse(p.GetComponent<Animator>().applyRootMotion);
            Assert.IsNotNull(p.GetComponent<Animator>().avatar, "rangka Generic punya avatar");
            Assert.AreEqual(0, p.GetComponentsInChildren<Collider>(true).Length, "prefab tidak membawa hitbox");
        }

        [TestCase(PathController)]
        [TestCase(PathControllerRingan)]
        public void Controller_PunyaParameterDanKlipSesuaiKontrak(string path)
        {
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            Assert.IsNotNull(c, path);
            var par = new Dictionary<string, AnimatorControllerParameterType>();
            foreach (var x in c.parameters) par[x.name] = x.type;
            Assert.AreEqual(AnimatorControllerParameterType.Float, par["Laju"]);
            Assert.AreEqual(AnimatorControllerParameterType.Trigger, par["Serang"]);
            Assert.AreEqual(AnimatorControllerParameterType.Trigger, par["Mati"]);
            Assert.AreEqual(AnimatorControllerParameterType.Float, par["KecepatanJalan"]);
            Assert.AreEqual(AnimatorControllerParameterType.Float, par["KecepatanSerang"]);

            var klip = new Dictionary<string, AnimationClip>();
            foreach (var k in c.animationClips) klip[k.name] = k;
            foreach (var n in new[] { "Diam", "Jalan", "Serang", "Mati" }) Assert.IsTrue(klip.ContainsKey(n), "klip " + n + " tidak ada");
            Assert.IsTrue(klip["Diam"].isLooping);
            Assert.IsTrue(klip["Jalan"].isLooping);
            Assert.IsFalse(klip["Serang"].isLooping);
            Assert.IsFalse(klip["Mati"].isLooping);
            foreach (var kv in klip) Assert.Greater(kv.Value.length, 0.2f, "klip " + kv.Key + " tidak kosong");

            var negara = new List<string>();
            foreach (var s in c.layers[0].stateMachine.states) negara.Add(s.state.name);
            CollectionAssert.IsSubsetOf(new[] { "Diam", "Jalan", "Serang", "Mati" }, negara);
            Assert.AreEqual("Diam", c.layers[0].stateMachine.defaultState.name);
        }

        [Test]
        public void Prefab_TerhubungKeControllerYangBenar()
        {
            Assert.AreEqual(PathController, AssetDatabase.GetAssetPath(Prefab().GetComponent<Animator>().runtimeAnimatorController));
            Assert.AreEqual(PathControllerRingan, AssetDatabase.GetAssetPath(Prefab(PathPrefabRingan).GetComponent<Animator>().runtimeAnimatorController));
        }

        // ------------------------------------------------------------------ ukuran dunia

        [TestCase(PathPrefab)]
        [TestCase(PathPrefabRingan)]
        public void Model_Tinggi180_KakiDiNol_JejakSesuaiHitbox(string path)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Prefab(path));
            try
            {
                var k = Ukur(go);
                Assert.AreEqual(0f, k.min.y, 0.03f, "kaki harus di y=0 (tidak melayang atau tenggelam)");
                Assert.AreEqual(1.8f, k.size.y, 0.06f, "tinggi 1,8 m (1 satuan = 1 m); model prosedural lama ±1,7-1,9 m");
                // jejak: radius unit warga 0,4 (diameter 0,8); lengan pose A boleh sedikit melebar, tetapi tidak jauh melewati tubuh
                Assert.Less(k.size.x, 1.0f, "lebar (lengan terbuka) wajar");
                Assert.Less(k.size.z, 0.8f, "tebal badan wajar");
                Assert.AreEqual(0f, k.center.x, 0.1f, "berpusat di sumbu");
                Assert.AreEqual(0f, k.center.z, 0.15f, "berpusat di sumbu");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Model_MenghadapPlusZ()
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Prefab());
            try
            {
                go.transform.position = Vector3.zero;
                go.transform.rotation = Quaternion.identity;
                SkinnedMeshRenderer ransel = null, helm = null;
                foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    if (r.name == "RanselPelatTim") ransel = r;
                    if (r.name == "HelmGarisTim") helm = r;
                }
                Assert.IsNotNull(ransel, "potongan RanselPelatTim");
                Assert.IsNotNull(helm, "potongan HelmGarisTim");
                Assert.Less(ransel.bounds.center.z, -0.05f, "ransel di punggung = sisi -Z (warga menghadap +Z)");
                Assert.Greater(helm.bounds.center.y, 1.6f, "garis tim di puncak helm");
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ------------------------------------------------------------------ beban gambar

        [Test]
        public void JumlahSegitigaDanRenderer_Wajar()
        {
            var penuh = Prefab();
            var ringan = Prefab(PathPrefabRingan);
            int sp = Segitiga(penuh), sr = Segitiga(ringan);
            Assert.That(sp, Is.InRange(8000, 16000), "model penuh ±13,6 ribu segitiga, ada " + sp);
            Assert.That(sr, Is.InRange(2500, 7000), "model ringan ±4,8 ribu segitiga, ada " + sr);
            Assert.Less(sr, sp);
            Assert.LessOrEqual(penuh.GetComponentsInChildren<SkinnedMeshRenderer>().Length, 4, "renderer model penuh yang selalu tampak");
            foreach (var alat in new[] { "Beliung", "Kapak" })
            {
                var t = penuh.transform.Find(alat);
                Assert.IsNotNull(t, "alat kerja " + alat + " tidak ada");
                Assert.IsFalse(t.gameObject.activeSelf, alat + " tersembunyi sampai warga bekerja");
            }
            Assert.AreEqual(1, ringan.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length, "model ringan satu renderer");
        }

        // ------------------------------------------------------------------ material dan warna tim

        [TestCase(PathPrefab, "Seragam")]
        [TestCase(PathPrefabRingan, "Seragam_Ringan")]
        public void Material_WarnaTimTerpisahDanAtlasTerpasang(string path, string namaSeragam)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Prefab(path));
            try
            {
                bool adaSeragam = false, adaTim = false;
                foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                    foreach (var m in r.sharedMaterials)
                    {
                        Assert.IsNotNull(m, "tidak ada slot material kosong");
                        Assert.AreEqual("Universal Render Pipeline/Lit", m.shader.name);
                        Assert.IsTrue(m.enableInstancing);
                        if (m.name == namaSeragam)
                        {
                            adaSeragam = true;
                            Assert.IsNotNull(m.GetTexture("_BaseMap"), "atlas belum terpasang");
                            StringAssert.StartsWith("Assets/Materials/Warga/", AssetDatabase.GetAssetPath(m), "material Warga sendiri, bukan milik Prajurit");
                        }
                        if (m.name == "WARNA_TIM")
                        {
                            adaTim = true;
                            Assert.IsNull(m.GetTexture("_BaseMap"), "WARNA_TIM tidak boleh bertekstur");
                        }
                    }
                Assert.IsTrue(adaSeragam, "material " + namaSeragam);
                Assert.IsTrue(adaTim, "material WARNA_TIM");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void WarnaTim_HanyaMewarnaiSlotWarnaTim_DanBerbedaPerTim()
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Prefab());
            try
            {
                var wt = go.GetComponent<WarnaTim>();
                Assert.AreEqual(2, wt.JumlahSlot, "garis helm dan pelat ransel");
                var blok = new MaterialPropertyBlock();
                foreach (var warna in new[] { new Color(0.1f, 0.3f, 0.9f, 1f), new Color(0.9f, 0.2f, 0.1f, 1f) })
                {
                    wt.Atur(warna);
                    int tim = 0, lain = 0;
                    foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        var bahan = r.sharedMaterials;
                        for (int i = 0; i < bahan.Length; i++)
                        {
                            r.GetPropertyBlock(blok, i);
                            if (bahan[i].name == "WARNA_TIM")
                            {
                                Assert.AreEqual(warna.r, blok.GetColor("_BaseColor").r, 1e-4f);
                                Assert.AreEqual(warna.g, blok.GetColor("_BaseColor").g, 1e-4f);
                                Assert.AreEqual(warna.b, blok.GetColor("_BaseColor").b, 1e-4f);
                                tim++;
                            }
                            else
                            {
                                Assert.IsTrue(blok.isEmpty, "slot " + bahan[i].name + " tidak boleh diwarnai");
                                lain++;
                            }
                        }
                    }
                    Assert.AreEqual(2, tim);
                    Assert.AreEqual(1, lain, "badan (Seragam)");
                }
                var aset = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Warga/WARNA_TIM.mat");
                Assert.AreEqual(0.8f, aset.GetColor("_BaseColor").r, 1e-3f, "material aset tidak berubah");
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ------------------------------------------------------------------ prajurit tidak rusak oleh refaktor pembangun

        [Test]
        public void Prajurit_TetapPunyaAsetSendiriTerpisahDariWarga()
        {
            var prajurit = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Unit/Prajurit.prefab");
            Assert.IsNotNull(prajurit);
            Assert.AreEqual("Assets/Animation/PrajuritAnim.controller",
                AssetDatabase.GetAssetPath(prajurit.GetComponent<Animator>().runtimeAnimatorController));
            Assert.AreNotEqual(AssetDatabase.GetAssetPath(prajurit.GetComponent<Animator>().runtimeAnimatorController),
                AssetDatabase.GetAssetPath(Prefab().GetComponent<Animator>().runtimeAnimatorController));
        }
    }
}
