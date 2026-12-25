using System.Collections;
using AsSiyadah.Tampilan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace AsSiyadah.Tests.Roziq.PlayMode
{
    /// <summary>
    /// Animasi Roziq di Play Mode: Diam, Jalan, Serang, Mati lewat PengendaliAnimasi (kontrak sama dengan Warga/Prajurit),
    /// dan pemeriksaan pose: klip Diam TIDAK berpose-T (lengan terentang mendatar) di bingkai manapun.
    /// </summary>
    public class RoziqAnimasiTests
    {
        const string PathPrefab = "Assets/Resources/Unit/Roziq.prefab";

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

        /// <summary>
        /// Ukuran lengan pada pose saat ini (model berdiri di titik asal, tanpa putaran), dalam satuan tinggi badan:
        /// jangkauan samping tangan = |x| terbesar semua titik; tinggi tangan = y titik itu; sudut lengan dari garis tegak lurus
        /// ke bawah, dihitung dari bahu (y = 0,80 tinggi, |x| = 0,12 tinggi) ke titik terjauh. Pose-T = sudut ±90 derajat.
        /// </summary>
        struct UkuranLengan { public float Jangkau, TinggiTangan, Sudut, Tinggi; public override string ToString() => $"jangkau={Jangkau:F3} tinggiTangan={TinggiTangan:F3} sudut={Sudut:F1} tinggi={Tinggi:F3}"; }

        static UkuranLengan UkurLengan(GameObject go)
        {
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            float maksY = float.MinValue, minY = float.MaxValue;
            float bx = 0f, by = 0f;
            var semua = new System.Collections.Generic.List<Vector3>();
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var m = new Mesh();
                r.BakeMesh(m, true);
                var t = r.transform;
                foreach (var v in m.vertices)
                {
                    var p = t.TransformPoint(v);
                    semua.Add(p);
                    maksY = Mathf.Max(maksY, p.y);
                    minY = Mathf.Min(minY, p.y);
                }
                Object.Destroy(m);
            }
            float tinggi = maksY - minY;
            foreach (var p in semua)
            {
                // abaikan kepala dan tas: hanya titik di antara 0,25 dan 0,85 tinggi yang dapat menjadi ujung tangan
                float rel = (p.y - minY) / tinggi;
                if (rel < 0.25f || rel > 0.85f) continue;
                if (Mathf.Abs(p.x) > Mathf.Abs(bx)) { bx = p.x; by = p.y; }
            }
            float bahuY = minY + 0.80f * tinggi, bahuX = 0.12f * tinggi * Mathf.Sign(bx);
            float sudut = Mathf.Atan2(Mathf.Abs(bx - bahuX), bahuY - by) * Mathf.Rad2Deg;
            return new UkuranLengan { Jangkau = Mathf.Abs(bx) / tinggi, TinggiTangan = (by - minY) / tinggi, Sudut = sudut, Tinggi = tinggi };
        }

        [UnityTest]
        public IEnumerator Laju_MengubahDiamJalan_DanKecepatanKlipDibatasi()
        {
            var go = Buat();
            var pa = go.GetComponent<PengendaliAnimasi>();
            var an = go.GetComponent<Animator>();
            yield return null; yield return null;
            Assert.IsTrue(Di(an, "Diam"), "awal harus Diam");
            pa.SetLaju(6.5f);   // laju roziq di Data.Unit
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(Di(an, "Jalan"), "laju 6,5 harus Jalan");
            Assert.AreEqual(6.5f / 3.2f, an.GetFloat("KecepatanJalan"), 1e-3f);
            pa.SetLaju(100f);
            Assert.AreEqual(2.4f, an.GetFloat("KecepatanJalan"), 1e-3f);
            pa.SetLaju(0f);
            yield return new WaitForSeconds(0.4f);
            Assert.IsTrue(Di(an, "Diam"), "laju 0 kembali ke Diam");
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
            float rendah = TitikTerendah(go);
            Debug.Log("[Roziq] titik terendah saat mati: " + rendah);
            Assert.GreaterOrEqual(rendah, -0.12f, "badan rebah tidak menembus tanah (klip Mati yang lama -0,3 m)");
            Assert.LessOrEqual(rendah, 0.08f, "badan rebah menempel tanah, tidak melayang");
            Object.Destroy(go);
        }

        [UnityTest]
        public IEnumerator Jalan_MenggerakkanTulang_PoseBerbedaDariDiam()
        {
            var go = Buat();
            var pa = go.GetComponent<PengendaliAnimasi>();
            yield return null; yield return null;
            SkinnedMeshRenderer rend = null;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>()) rend = r;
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

        // ------------------------------------------------------------------ pose-T

        // Pose-T = lengan mendatar (sudut dari garis tegak sekitar 90 derajat, tangan setinggi bahu, jangkauan sekitar setengah tinggi badan).
        // Batas: pose A lembar acuan (lengan menjauh sedikit dari badan) boleh, pose-T tidak.
        const float SudutMaks = 50f;
        const float TinggiTanganMaks = 0.70f;   // tangan di bawah pinggang-dada, bukan setinggi bahu (0,80)
        const float JangkauMaks = 0.40f;        // T-pose: ±0,5 tinggi badan atau lebih

        static void PeriksaBukanPoseT(UkuranLengan u, string kapan)
        {
            Debug.Log("[Roziq] pose " + kapan + ": " + u);
            Assert.Less(u.Sudut, SudutMaks, kapan + ": lengan tidak terentang mendatar (" + u + ")");
            Assert.Less(u.TinggiTangan, TinggiTanganMaks, kapan + ": tangan tidak setinggi bahu (" + u + ")");
            Assert.Less(u.Jangkau, JangkauMaks, kapan + ": rentang lengan wajar (" + u + ")");
        }

        [UnityTest]
        public IEnumerator Diam_BukanPoseT_SaatDiinstansBelumDiperbarui_DanDiSemuaBingkaiKlip()
        {
            var go = Buat();
            var an = go.GetComponent<Animator>();
            // 1. sebelum Animator sempat memperbarui apa pun (yang terlihat bila satu bingkai dirender sebelum pembaruan pertama)
            PeriksaBukanPoseT(UkurLengan(go), "instans baru (pose bawaan rangka)");
            yield return null; yield return null;
            Assert.IsTrue(Di(an, "Diam"), "state awal Animator adalah Diam");
            PeriksaBukanPoseT(UkurLengan(go), "Diam setelah dua bingkai");

            // 2. seluruh siklus Diam (awal, tengah, akhir, sambungan loop)
            an.speed = 0f;
            float maksSudut = 0f, minSudut = float.MaxValue;
            for (int i = 0; i <= 12; i++)
            {
                float t = (i % 12) / 12f;
                an.Play("Diam", 0, t);
                an.Update(0f);
                var u = UkurLengan(go);
                maksSudut = Mathf.Max(maksSudut, u.Sudut);
                minSudut = Mathf.Min(minSudut, u.Sudut);
                PeriksaBukanPoseT(u, "Diam t=" + t.ToString("F2"));
            }
            Debug.Log("[Roziq] sudut lengan di klip Diam: " + minSudut.ToString("F1") + " sampai " + maksSudut.ToString("F1") + " derajat");
            Assert.Less(maksSudut - minSudut, 8f, "klip Diam hanya bernapas (tidak mengayun lengan)");

            // 3. AcakFase (dipakai tampilan saat unit dibuat) pada beberapa fase acak
            an.speed = 1f;
            var pa = go.GetComponent<PengendaliAnimasi>();
            for (int i = 0; i < 6; i++)
            {
                pa.AcakFase();
                yield return null;
                PeriksaBukanPoseT(UkurLengan(go), "AcakFase #" + i);
            }
            Object.Destroy(go);
        }

        [UnityTest]
        public IEnumerator PoseDiam_SamaDenganPoseBawaanRangka_BukanPoseTersendiri()
        {
            var go = Buat();
            var bawaan = UkurLengan(go);
            yield return null; yield return null;
            var diam = UkurLengan(go);
            Debug.Log("[Roziq] bawaan: " + bawaan + " | Diam: " + diam);
            Assert.AreEqual(bawaan.Sudut, diam.Sudut, 8f, "klip Diam bukan pose lain: hanya napas kecil di atas pose bawaan");
            Assert.AreEqual(bawaan.Tinggi, diam.Tinggi, 0.05f * bawaan.Tinggi);
            Object.Destroy(go);
        }

        [UnityTest]
        public IEnumerator Serang_Dan_Jalan_TidakBerposeT()
        {
            var go = Buat();
            var pa = go.GetComponent<PengendaliAnimasi>();
            var an = go.GetComponent<Animator>();
            yield return null; yield return null;
            an.speed = 0f;
            for (int i = 0; i <= 10; i++)
            {
                an.Play("Jalan", 0, i / 10f);
                an.Update(0f);
                PeriksaBukanPoseT(UkurLengan(go), "Jalan t=" + (i / 10f).ToString("F1"));
            }
            for (int i = 0; i <= 10; i++)
            {
                an.Play("Serang", 0, i / 10f);
                an.Update(0f);
                PeriksaBukanPoseT(UkurLengan(go), "Serang t=" + (i / 10f).ToString("F1"));
            }
            an.speed = 1f;
            Assert.IsNotNull(pa);
            Object.Destroy(go);
        }
        /// <summary>Pembanding: pembangun aset dipakai bersama, jadi Warga dan Prajurit harus punya pose Diam yang sama jenisnya (pose A, bukan pose-T).</summary>
        [UnityTest]
        public IEnumerator PoseDiam_ModelBlenderLain_JugaPoseA_BukanPoseT(
            [ValueSource(nameof(PrefabLain))] string path)
        {
#if UNITY_EDITOR
            var go = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            var an = go.GetComponent<Animator>();
            yield return null; yield return null;
            Assert.IsTrue(Di(an, "Diam"), path + ": state awal Diam");
            an.speed = 0f;
            for (int i = 0; i < 6; i++)
            {
                an.Play("Diam", 0, i / 6f);
                an.Update(0f);
                PeriksaBukanPoseT(UkurLengan(go), path + " Diam t=" + (i / 6f).ToString("F2"));
            }
            Object.Destroy(go);
#else
            yield break;
#endif
        }

        static readonly string[] PrefabLain =
        {
            "Assets/Resources/Unit/Warga.prefab",
            "Assets/Resources/Unit/Prajurit.prefab",
        };
    }
}
