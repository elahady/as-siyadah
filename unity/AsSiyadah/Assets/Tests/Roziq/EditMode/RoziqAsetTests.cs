using System.Collections.Generic;
using AsSiyadah.Model;
using AsSiyadah.Tampilan;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace AsSiyadah.Tests.Roziq.EditMode
{
    /// <summary>
    /// Uji aset Roziq (pahlawan pemain) dari Blender: prefab, Animator, material, WarnaTim, ukuran dunia, pemuatan lewat ModelPrefab,
    /// tinggi papan nama. Kontraknya sama dengan Warga dan Prajurit; dibangun oleh PembangunAset.BangunRoziq().
    /// Ukuran: model 1,8 m dikalikan skala pahlawan ModelUnit.SkalaJenis("roziq") (1,22), sama dengan model prosedural lama.
    /// </summary>
    public class RoziqAsetTests
    {
        const string PathPrefab = "Assets/Resources/Unit/Roziq.prefab";
        const string PathPrefabRingan = "Assets/Prefabs/Roziq/RoziqRingan.prefab";
        const string PathController = "Assets/Animation/RoziqAnim.controller";
        const string PathControllerRingan = "Assets/Animation/RoziqRinganAnim.controller";

        static float Skala => ModelUnit.SkalaJenis("roziq");

        static GameObject Prefab(string path = PathPrefab) => AssetDatabase.LoadAssetAtPath<GameObject>(path);

        [SetUp]
        public void Siapkan() => ModelPrefab.Pemuat = null;

        [TearDown]
        public void Bersihkan() => ModelPrefab.Pemuat = null;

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

        /// <summary>Semua titik mesh (pose bawaan) dalam koordinat dunia, model berdiri di titik asal.</summary>
        static List<Vector3> Titik(GameObject go)
        {
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            var hasil = new List<Vector3>();
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var m = new Mesh();
                r.BakeMesh(m, true);
                var t = r.transform;
                foreach (var v in m.vertices) hasil.Add(t.TransformPoint(v));
                Object.DestroyImmediate(m);
            }
            return hasil;
        }

        static Bounds Ukur(GameObject go)
        {
            var titik = Titik(go);
            var kotak = new Bounds(titik[0], Vector3.zero);
            foreach (var p in titik) kotak.Encapsulate(p);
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
            Assert.AreEqual("Diam", c.layers[0].stateMachine.defaultState.name, "Diam adalah state awal, bukan pose bawaan rangka");
        }

        [Test]
        public void Prefab_TerhubungKeControllerYangBenar()
        {
            Assert.AreEqual(PathController, AssetDatabase.GetAssetPath(Prefab().GetComponent<Animator>().runtimeAnimatorController));
            Assert.AreEqual(PathControllerRingan, AssetDatabase.GetAssetPath(Prefab(PathPrefabRingan).GetComponent<Animator>().runtimeAnimatorController));
        }

        // ------------------------------------------------------------------ ukuran dunia

        [Test]
        public void Skala_SamaDenganDataModelUnit_PahlawanLebihBesar()
        {
            Assert.Greater(Skala, 1.2f, "Roziq pahlawan: lebih besar daripada unit biasa");
            foreach (var path in new[] { PathPrefab, PathPrefabRingan })
                Assert.AreEqual(Skala, Prefab(path).transform.localScale.x, 1e-4f, path + ": skala akar prefab mengikuti ModelUnit");
        }

        [TestCase(PathPrefab)]
        [TestCase(PathPrefabRingan)]
        public void Model_TinggiPahlawan_KakiDiNol_JejakWajar(string path)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Prefab(path));
            try
            {
                var k = Ukur(go);
                Assert.AreEqual(0f, k.min.y, 0.04f, "kaki harus di y=0 (tidak melayang atau tenggelam)");
                Assert.AreEqual(1.8f * Skala, k.size.y, 0.1f, "tinggi 1,8 m x skala pahlawan (model prosedural lama: ±1,74 x 1,22)");
                Assert.Less(k.size.x, 1.0f * Skala, "lebar (lengan pose A) wajar");
                Assert.Less(k.size.z, 0.8f * Skala, "tebal badan wajar (tas selempang menjorok)");
                Assert.AreEqual(0f, k.center.x, 0.12f, "berpusat di sumbu");
                Assert.AreEqual(0f, k.center.z, 0.18f, "berpusat di sumbu");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Model_MenghadapPlusZ()
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Prefab());
            try
            {
                var titik = Titik(go);
                // ujung sepatu menjorok ke depan: pada kaki (y < 0,1) sebaran z ke depan lebih besar daripada ke belakang
                // dari pusat betis (y 0,3 sampai 0,5).
                float zBetis = 0f; int nb = 0;
                foreach (var p in titik) if (p.y > 0.3f * Skala && p.y < 0.5f * Skala) { zBetis += p.z; nb++; }
                Assert.Greater(nb, 20);
                zBetis /= nb;
                float depan = float.MinValue, belakang = float.MaxValue;
                foreach (var p in titik) if (p.y < 0.08f * Skala) { depan = Mathf.Max(depan, p.z); belakang = Mathf.Min(belakang, p.z); }
                Assert.Greater(depan - zBetis, zBetis - belakang, "ujung sepatu di sisi +Z (model menghadap +Z); depan=" + depan + " belakang=" + belakang + " betis=" + zBetis);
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
            Assert.That(sp, Is.InRange(8000, 16000), "model penuh ±13,7 ribu segitiga, ada " + sp);
            Assert.That(sr, Is.InRange(2500, 7000), "model ringan ±4,9 ribu segitiga, ada " + sr);
            Assert.Less(sr, sp);
            Assert.LessOrEqual(penuh.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length, 4, "renderer model penuh");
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
                            StringAssert.StartsWith("Assets/Materials/Roziq/", AssetDatabase.GetAssetPath(m), "material Roziq sendiri, bukan milik Warga/Prajurit");
                        }
                        if (m.name == "WARNA_TIM")
                        {
                            adaTim = true;
                            Assert.IsNull(m.GetTexture("_BaseMap"), "WARNA_TIM tidak boleh bertekstur");
                            StringAssert.StartsWith("Assets/Materials/Roziq/", AssetDatabase.GetAssetPath(m));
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
                Assert.AreEqual(1, wt.JumlahSlot, "puncak peci");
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
                    Assert.AreEqual(1, tim);
                    Assert.AreEqual(1, lain, "badan (Seragam)");
                }
                var aset = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Roziq/WARNA_TIM.mat");
                Assert.AreEqual(0.8f, aset.GetColor("_BaseColor").r, 1e-3f, "material aset tidak berubah");
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ------------------------------------------------------------------ pemuatan lewat ModelPrefab dan papan nama

        [Test]
        public void ModelPrefab_MemuatRoziqDariResources_BerwarnaTim_BerskalaPahlawan()
        {
            Assert.IsTrue(ModelPrefab.Ada("roziq"), "Resources/Unit/Roziq.prefab dimuat untuk jenis 'roziq'");
            var hijau = new Color(0.1f, 0.8f, 0.2f, 1f);
            var wujud = ModelPrefab.Buat("roziq", hijau);
            try
            {
                Assert.IsNotNull(wujud);
                Assert.AreEqual("Wujud", wujud.name);
                Assert.AreEqual(Skala, wujud.transform.localScale.x, 1e-4f);
                Assert.AreEqual(hijau, wujud.GetComponent<WarnaTim>().Warna, "warna tim diterapkan saat dibuat");
                Assert.IsNotNull(ModelPrefab.Animasi(wujud), "pengendali animasi ditemukan");
            }
            finally { Object.DestroyImmediate(wujud); }
        }

        [Test]
        public void TinggiPapanNama_DiAtasKepalaModelBaru_DanCadanganProsedural()
        {
            float tinggi = ModelPrefab.TinggiPapanNama("roziq");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Prefab());
            try
            {
                float kepala = Ukur(go).max.y;
                Assert.Greater(tinggi, kepala + 0.25f, "papan nama di atas kepala, tidak menimpa peci (kepala " + kepala + ", papan " + tinggi + ")");
                Assert.Less(tinggi, kepala + 0.8f, "papan nama tidak terlalu tinggi melayang");
            }
            finally { Object.DestroyImmediate(go); }

            ModelPrefab.Pemuat = _ => null;   // tanpa prefab: tinggi model prosedural lama
            Assert.AreEqual(ModelPrefab.TinggiNamaProsedural, ModelPrefab.TinggiPapanNama("roziq"), 1e-4f);
            Assert.AreEqual(2.6f, ModelPrefab.TinggiNamaProsedural, 1e-4f, "nilai lama 2,6 tidak berubah");
        }

        [Test]
        public void ModelProsedural_TetapAdaSebagaiCadangan()
        {
            ModelPrefab.Pemuat = _ => null;
            var m = ModelUnit.Buat("roziq", Color.red);
            try
            {
                Assert.IsNotNull(m);
                Assert.AreEqual(Skala, m.transform.localScale.x, 1e-4f);
            }
            finally { Object.DestroyImmediate(m); }
        }
    }
}
