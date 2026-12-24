using System.Collections.Generic;
using AsSiyadah.Tampilan;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace AsSiyadah.Tests.Prajurit.EditMode
{
    /// <summary>
    /// Uji aset dan pengendali animasi prajurit. Padanan perilaku Godot: tampilan.gd (_animasi_glb, LAMA_SERANG = 0,42)
    /// dan model_glb.gd (hanya material WARNA_TIM yang diwarnai).
    /// </summary>
    public class PrajuritAsetTests
    {
        const string PathPrefab = "Assets/Prefabs/Prajurit/Prajurit.prefab";
        const string PathController = "Assets/Animation/PrajuritAnim.controller";

        static GameObject Prefab() => AssetDatabase.LoadAssetAtPath<GameObject>(PathPrefab);

        // ------------------------------------------------------------------ aset (EditMode, tidak butuh Play)

        [Test]
        public void Prefab_PunyaKomponenYangDiminta()
        {
            var p = Prefab();
            Assert.IsNotNull(p, "Prajurit.prefab tidak ada");
            Assert.IsNotNull(p.GetComponent<Animator>());
            Assert.IsNotNull(p.GetComponent<PengendaliAnimasi>());
            Assert.IsNotNull(p.GetComponent<WarnaTim>());
            Assert.IsFalse(p.GetComponent<Animator>().applyRootMotion);
        }

        [Test]
        public void Controller_PunyaParameterDanKlipSesuaiGodot()
        {
            var c = p_Controller();
            var nama = new Dictionary<string, AnimatorControllerParameterType>();
            foreach (var par in c.parameters) nama[par.name] = par.type;
            Assert.AreEqual(AnimatorControllerParameterType.Float, nama["Laju"]);
            Assert.AreEqual(AnimatorControllerParameterType.Trigger, nama["Serang"]);
            Assert.AreEqual(AnimatorControllerParameterType.Trigger, nama["Mati"]);

            var klip = new Dictionary<string, AnimationClip>();
            foreach (var k in c.animationClips) klip[k.name] = k;
            foreach (var n in new[] { "Diam", "Jalan", "Serang", "Mati" }) Assert.IsTrue(klip.ContainsKey(n), "klip " + n + " tidak ada");
            Assert.IsTrue(klip["Diam"].isLooping, "Diam harus berulang");
            Assert.IsTrue(klip["Jalan"].isLooping, "Jalan harus berulang");
            Assert.IsFalse(klip["Serang"].isLooping, "Serang sekali main");
            Assert.IsFalse(klip["Mati"].isLooping, "Mati sekali main");
        }

        static AnimatorController p_Controller() => AssetDatabase.LoadAssetAtPath<AnimatorController>(PathController);

        [Test]
        public void Model_Tinggi180_KakiDiNol_MenghadapPlusZ()
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Prefab());
            try
            {
                go.transform.position = Vector3.zero;
                go.transform.rotation = Quaternion.identity;
                float minY = float.MaxValue, maxY = float.MinValue;
                var tim = new List<SkinnedMeshRenderer>();
                SkinnedMeshRenderer badan = null;
                foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var m = new Mesh();
                    r.BakeMesh(m, true);
                    var t = r.transform;
                    foreach (var v in m.vertices)
                    {
                        var w = t.TransformPoint(v);
                        if (w.y < minY) minY = w.y;
                        if (w.y > maxY) maxY = w.y;
                    }
                    Object.DestroyImmediate(m);
                    if (r.name == "EmblemTim") tim.Add(r);
                    if (r.name == "RanselPelatTim") tim.Add(r);
                    if (r.name == "Prajurit") badan = r;
                }
                Assert.AreEqual(0f, minY, 0.03f, "kaki harus di y=0");
                Assert.AreEqual(1.8f, maxY - minY, 0.05f, "tinggi 1,8 m (skala 1 satuan = 1 m)");
                // dada (EmblemTim) di depan badan = +Z; ransel di belakang = -Z
                var emblem = tim.Find(r => r.name == "EmblemTim");
                var ransel = tim.Find(r => r.name == "RanselPelatTim");
                Assert.Greater(emblem.bounds.center.z, 0.05f, "dada harus di sisi +Z");
                Assert.Less(ransel.bounds.center.z, -0.05f, "ransel harus di sisi -Z");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Material_WarnaTimTerpisahDanAtlasTerpasang()
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Prefab());
            try
            {
                bool adaSeragam = false, adaTim = false;
                foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                    foreach (var m in r.sharedMaterials)
                    {
                        Assert.AreEqual("Universal Render Pipeline/Lit", m.shader.name);
                        if (m.name == "Seragam") { adaSeragam = true; Assert.IsNotNull(m.GetTexture("_BaseMap"), "atlas belum terpasang"); }
                        if (m.name == "WARNA_TIM") { adaTim = true; Assert.IsNull(m.GetTexture("_BaseMap"), "WARNA_TIM tidak boleh bertekstur"); }
                    }
                Assert.IsTrue(adaSeragam && adaTim);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void WarnaTim_HanyaMewarnaiSlotWarnaTim()
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Prefab());
            try
            {
                var wt = go.GetComponent<WarnaTim>();
                Assert.AreEqual(3, wt.JumlahSlot, "helm, emblem, ransel");
                var biru = new Color(0.1f, 0.3f, 0.9f, 1f);
                wt.Atur(biru);
                var blok = new MaterialPropertyBlock();
                int tim = 0, lain = 0;
                foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    var bahan = r.sharedMaterials;
                    for (int i = 0; i < bahan.Length; i++)
                    {
                        r.GetPropertyBlock(blok, i);
                        if (bahan[i].name == "WARNA_TIM")
                        {
                            Assert.AreEqual(biru.b, blok.GetColor("_BaseColor").b, 1e-4f);
                            Assert.AreEqual(biru.r, blok.GetColor("_BaseColor").r, 1e-4f);
                            tim++;
                        }
                        else
                        {
                            Assert.IsTrue(blok.isEmpty, "slot " + bahan[i].name + " tidak boleh diwarnai");
                            lain++;
                        }
                    }
                }
                Assert.AreEqual(3, tim);
                Assert.AreEqual(1, lain);
                // material aset tetap tidak berubah
                var aset = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Prajurit/WARNA_TIM.mat");
                Assert.AreEqual(0.8f, aset.GetColor("_BaseColor").r, 1e-3f);
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
