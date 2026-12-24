using System.Collections;
using AsSiyadah.Tampilan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace AsSiyadah.Tests.Prajurit.PlayMode
{
    /// <summary>
    /// Perilaku PengendaliAnimasi di Play Mode (Animator hanya berjalan saat Play).
    /// Padanan _animasi_glb di skrip/modul/tampilan.gd (LAMA_SERANG = 0,42; kecepatan jalan = clamp(laju/3,2; 0,6; 2,4)).
    /// </summary>
    public class PrajuritAnimasiTests
    {
        const string PathPrefab = "Assets/Prefabs/Prajurit/Prajurit.prefab";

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

        [UnityTest]
        public IEnumerator Laju_MengubahDiamJalan_DanKecepatanKlipMengikutiLaju()
        {
            var go = Buat();
            var pa = go.GetComponent<PengendaliAnimasi>();
            var an = go.GetComponent<Animator>();
            yield return null; yield return null;
            Assert.IsTrue(Di(an, "Diam"), "awal harus Diam");

            pa.SetLaju(3.2f);
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(Di(an, "Jalan"), "laju 3,2 harus Jalan");
            Assert.AreEqual(1f, an.GetFloat("KecepatanJalan"), 1e-3f);

            pa.SetLaju(6.4f);
            Assert.AreEqual(2f, an.GetFloat("KecepatanJalan"), 1e-3f);
            pa.SetLaju(100f);
            Assert.AreEqual(2.4f, an.GetFloat("KecepatanJalan"), 1e-3f, "dibatasi 2,4 seperti clampf di Godot");
            pa.SetLaju(0.5f);
            Assert.AreEqual(0.6f, an.GetFloat("KecepatanJalan"), 1e-3f, "dibatasi 0,6");

            pa.SetLaju(0f);
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(Di(an, "Diam"), "laju 0 kembali ke Diam");
            Object.Destroy(go);
        }

        [UnityTest]
        public IEnumerator Serang_SelesaiDalamKira2_042Detik_LaluKembali()
        {
            var go = Buat();
            var pa = go.GetComponent<PengendaliAnimasi>();
            var an = go.GetComponent<Animator>();
            yield return null; yield return null;
            pa.Serang();
            float t = 0f, mulaiSerang = -1f, akhirSerang = -1f;
            while (t < 2f)
            {
                yield return null;
                t += Time.deltaTime;
                bool serang = Di(an, "Serang");
                if (serang && mulaiSerang < 0) mulaiSerang = t;
                if (mulaiSerang >= 0 && !serang && !an.IsInTransition(0) && Di(an, "Diam")) { akhirSerang = t; break; }
            }
            Assert.GreaterOrEqual(mulaiSerang, 0f, "tidak pernah masuk Serang");
            Assert.Greater(akhirSerang, 0f, "tidak pernah kembali ke Diam");
            float lama = akhirSerang - mulaiSerang;
            // 0,42 s klip + 0,12 s campur keluar (diukur dari masuknya state Serang)
            Assert.AreEqual(PengendaliAnimasi.LamaSerang + 0.12f, lama, 0.15f, "durasi serang " + lama);
            Object.Destroy(go);
        }

        [UnityTest]
        public IEnumerator Serang_SaatBerjalan_KembaliKeJalan()
        {
            var go = Buat();
            var pa = go.GetComponent<PengendaliAnimasi>();
            var an = go.GetComponent<Animator>();
            pa.SetLaju(3.2f);
            yield return new WaitForSeconds(0.4f);
            pa.Serang();
            yield return new WaitForSeconds(0.25f);
            Assert.IsTrue(Di(an, "Serang"));
            yield return new WaitForSeconds(0.6f);
            Assert.IsTrue(Di(an, "Jalan"), "setelah serang kembali ke Jalan karena laju masih > 0");
            Object.Destroy(go);
        }

        [UnityTest]
        public IEnumerator Mati_SekaliMainDanBertahan()
        {
            var go = Buat();
            var pa = go.GetComponent<PengendaliAnimasi>();
            var an = go.GetComponent<Animator>();
            pa.SetLaju(3.2f);
            yield return new WaitForSeconds(0.3f);
            pa.Mati();
            yield return new WaitForSeconds(0.3f);
            Assert.IsTrue(Di(an, "Mati"));
            yield return new WaitForSeconds(2.0f);
            Assert.IsTrue(Di(an, "Mati"), "Mati tidak boleh berpindah keluar");
            Assert.GreaterOrEqual(an.GetCurrentAnimatorStateInfo(0).normalizedTime, 1f, "klip Mati harus sudah selesai");
            pa.Serang(); pa.SetLaju(5f);
            yield return new WaitForSeconds(0.5f);
            Assert.IsTrue(Di(an, "Mati"), "setelah mati panggilan lain diabaikan");
            Assert.IsTrue(pa.SudahMati);
            Object.Destroy(go);
        }
    }
}
