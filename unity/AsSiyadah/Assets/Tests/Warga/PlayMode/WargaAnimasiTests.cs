using System.Collections;
using AsSiyadah.Tampilan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace AsSiyadah.Tests.Warga.PlayMode
{
    /// <summary>
    /// Animasi Warga di Play Mode: Diam, Jalan, Serang, Mati lewat PengendaliAnimasi (kontrak sama dengan prajurit).
    /// </summary>
    public class WargaAnimasiTests
    {
        const string PathPrefab = "Assets/Resources/Unit/Warga.prefab";

        static GameObject Buat()
        {
#if UNITY_EDITOR
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>(PathPrefab);
            return (GameObject)Object.Instantiate(pf);
#else
            return null;
#endif
        }

        static bool Di(Animator a, string nama) => a.GetCurrentAnimatorStateInfo(0).IsName(nama);

        static float TitikTerendah(GameObject go)
        {
            float min = float.MaxValue;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var m = new Mesh();
                r.BakeMesh(m, true);
                var t = r.transform;
                foreach (var v in m.vertices) min = Mathf.Min(min, t.TransformPoint(v).y);
                Object.Destroy(m);
            }
            return min;
        }

        [UnityTest]
        public IEnumerator Laju_MengubahDiamJalan_DanKecepatanKlipDibatasi()
        {
            var go = Buat();
            var pa = go.GetComponent<PengendaliAnimasi>();
            var an = go.GetComponent<Animator>();
            yield return null; yield return null;
            Assert.IsTrue(Di(an, "Diam"), "awal harus Diam");
            pa.SetLaju(5.5f);   // laju warga di Data.Unit
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(Di(an, "Jalan"), "laju 5,5 harus Jalan");
            Assert.AreEqual(5.5f / 3.2f, an.GetFloat("KecepatanJalan"), 1e-3f);
            pa.SetLaju(100f);
            Assert.AreEqual(2.4f, an.GetFloat("KecepatanJalan"), 1e-3f);
            pa.SetLaju(0f);
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(Di(an, "Diam"), "laju 0 kembali ke Diam");
            Object.Destroy(go);
        }

        [UnityTest]
        public IEnumerator Kerja_MengayunDenganAlat_LaluDiam()
        {
            var go = Buat();
            var pa = go.GetComponent<PengendaliAnimasi>();
            var an = go.GetComponent<Animator>();
            var beliung = go.transform.Find("Beliung").gameObject;
            var kapak = go.transform.Find("Kapak").gameObject;
            yield return null; yield return null;
            pa.SetKerja(true, true, false);
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(Di(an, "Kerja"), "harus mengayun");
            Assert.IsTrue(beliung.activeSelf, "beliung tampak saat menambang");
            Assert.IsFalse(kapak.activeSelf);
            pa.SetKerja(false);
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(Di(an, "Diam"), "selesai kerja kembali Diam");
            Assert.IsFalse(beliung.activeSelf);
            Object.Destroy(go);
        }

        [UnityTest]
        public IEnumerator Serang_SelesaiLaluKembaliKeDiam()
        {
            var go = Buat();
            var pa = go.GetComponent<PengendaliAnimasi>();
            var an = go.GetComponent<Animator>();
            yield return null; yield return null;
            pa.Serang();
            bool serang = false;
            float batas = Time.realtimeSinceStartup + 1f;
            while (!serang && Time.realtimeSinceStartup < batas)
            {
                yield return null;
                serang = Di(an, "Serang") || (an.IsInTransition(0) && an.GetNextAnimatorStateInfo(0).IsName("Serang"));
            }
            Assert.IsTrue(serang, "klip Serang dimainkan");
            yield return new WaitForSeconds(PengendaliAnimasi.LamaSerang + 0.4f);
            Assert.IsTrue(Di(an, "Diam"), "selesai menyerang kembali Diam");
            Object.Destroy(go);
        }

        [UnityTest]
        public IEnumerator Mati_SekaliMain_BertahanDanTidakTenggelamKeTanah()
        {
            var go = Buat();
            var pa = go.GetComponent<PengendaliAnimasi>();
            var an = go.GetComponent<Animator>();
            go.transform.position = Vector3.zero;
            yield return null; yield return null;
            pa.Mati();
            pa.SetLaju(5f);    // diabaikan setelah mati
            pa.Serang();
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(Di(an, "Mati"), "klip Mati dimainkan");
            yield return new WaitForSeconds(1.6f);   // klip Mati ±1,1 s
            Assert.IsTrue(Di(an, "Mati"), "bertahan di bingkai terakhir");
            Assert.IsTrue(pa.SudahMati);
            Assert.GreaterOrEqual(TitikTerendah(go), -0.12f, "badan rebah tidak menembus tanah (klip Mati yang lama -0,3 m)");
            Assert.LessOrEqual(TitikTerendah(go), 0.05f, "badan rebah menempel tanah, tidak melayang");
            Object.Destroy(go);
        }

        [UnityTest]
        public IEnumerator Jalan_MenggerakkanTulang_PoseBerbedaDariDiam()
        {
            var go = Buat();
            var pa = go.GetComponent<PengendaliAnimasi>();
            yield return null; yield return null;
            SkinnedMeshRenderer rend = null;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>()) if (!r.name.EndsWith("Tim")) rend = r;
            Assert.IsNotNull(rend, "renderer badan");
            Vector3[] Pose() { var m = new Mesh(); rend.BakeMesh(m, true); var v = m.vertices; Object.Destroy(m); return v; }
            var diam = Pose();
            pa.SetLaju(5f);
            float maks = 0f, jauh = 0f;
            float akhir = Time.time + 1.2f;
            while (Time.time < akhir)
            {
                yield return null;
                var p = Pose();
                float jumlah = 0f;
                for (int k = 0; k < p.Length; k++)
                {
                    float d = (p[k] - diam[k]).magnitude;
                    jumlah += d;
                    jauh = Mathf.Max(jauh, d);
                }
                maks = Mathf.Max(maks, jumlah / p.Length);
            }
            Assert.Greater(maks, 0.01f, "klip Jalan menggeser rata-rata titik kulit lebih dari 1 cm dari pose Diam");
            Assert.Greater(jauh, 0.2f, "kaki dan tangan berayun: titik terjauh bergeser lebih dari 20 cm");
            Object.Destroy(go);
        }
    }
}
