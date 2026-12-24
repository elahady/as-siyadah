using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace AsSiyadah.Model.Tests
{
    /// <summary>
    /// Uji EditMode model prosedural (padanan bagian model di uji/uji_tampilan.gd). Angka acuan
    /// (batas, jumlah titik per permukaan, sudut) diukur dari model Godot 4.8 dan ada di GodotUkuran.cs.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class ModelTests
    {
        static readonly Color WarnaUji = new Color(0.7f, 0.1f, 0.1f);
        const float Toleransi = 0.002f;

        // Padanan Data.BANGUNAN[jenis].ukuran di skrip/inti/data.gd.
        static readonly Dictionary<string, float> UkuranData = new Dictionary<string, float>
        {
            { "balai_kota", 6f }, { "rumah", 3f }, { "barak", 5f }, { "bengkel", 5f }, { "tembok", 2f }, { "menara", 3f },
            { "alun_alun", 6f }, { "padepokan", 6f }, { "pelabuhan_industri", 6f }, { "pabrik_baja", 6f },
            { "reaktor", 7f }, { "benteng_angkasa", 7f },
        };

        [TearDown]
        public void Bersihkan()
        {
            ModelUnit.LepasCache();
            ModelBangunan.LepasCache();
            ModelAlam.LepasCache();
        }

        // ------------------------------------------------------------ pembantu

        static Bounds Gabung(GameObject akar)
        {
            bool ada = false;
            var b = new Bounds();
            foreach (var mf in akar.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null || mf.sharedMesh.vertexCount == 0)
                    continue;
                var m = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = m.center + Vector3.Scale(m.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = akar.transform.InverseTransformPoint(mf.transform.TransformPoint(c));
                    if (!ada)
                    {
                        b = new Bounds(p, Vector3.zero);
                        ada = true;
                    }
                    else
                    {
                        b.Encapsulate(p);
                    }
                }
            }
            Assert.IsTrue(ada, "tidak ada mesh sama sekali");
            return b;
        }

        static void CekMesh(Mesh m, string nama)
        {
            Assert.Greater(m.vertexCount, 0, nama + ": mesh kosong");
            var v = m.vertices;
            var n = m.normals;
            var c = m.colors;
            Assert.AreEqual(v.Length, n.Length, nama + ": jumlah normal");
            Assert.AreEqual(v.Length, c.Length, nama + ": jumlah warna");
            for (int i = 0; i < v.Length; i++)
            {
                Assert.IsFalse(float.IsNaN(v[i].x + v[i].y + v[i].z) || float.IsInfinity(v[i].x + v[i].y + v[i].z), nama + ": titik NaN/Inf di " + i);
                Assert.IsFalse(float.IsNaN(n[i].x + n[i].y + n[i].z), nama + ": normal NaN di " + i);
                Assert.IsFalse(float.IsNaN(c[i].r + c[i].g + c[i].b + c[i].a), nama + ": warna NaN di " + i);
                Assert.AreEqual(1f, n[i].magnitude, 0.01f, nama + ": normal tidak satuan di " + i);
            }
            var b = m.bounds;
            Assert.IsFalse(float.IsNaN(b.size.x + b.size.y + b.size.z), nama + ": bounds NaN");
            Assert.Greater(b.size.magnitude, 0.01f, nama + ": bounds nol");
        }

        /// <summary>Urutan segitiga Unity: (b-a)x(c-a) searah normal luar (searah jarum jam dari depan).</summary>
        static void CekWinding(Mesh m, string nama, bool izinkanSatuSisi = false)
        {
            var v = m.vertices;
            var n = m.normals;
            int salah = 0;
            int total = 0;
            for (int s = 0; s < m.subMeshCount; s++)
            {
                var t = m.GetTriangles(s);
                for (int i = 0; i < t.Length; i += 3)
                {
                    var k = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                    total++;
                    if (Vector3.Dot(k, n[t[i]]) <= 0f)
                        salah++;
                }
            }
            Assert.Greater(total, 0, nama);
            Assert.AreEqual(0, salah, nama + ": segitiga dengan urutan terbalik dari normalnya");
        }

        static void CekUkur(Bounds b, Ukur u, string nama, bool cerminZ = false, float skala = 1f)
        {
            float minZ = cerminZ ? -u.MaksZ : u.MinZ;
            float maksZ = cerminZ ? -u.MinZ : u.MaksZ;
            float t = Toleransi * Mathf.Max(1f, skala);
            Assert.AreEqual(u.MinX * skala, b.min.x, t, nama + " minX");
            Assert.AreEqual(u.MinY * skala, b.min.y, t, nama + " minY");
            Assert.AreEqual(minZ * skala, b.min.z, t, nama + " minZ");
            Assert.AreEqual(u.MaksX * skala, b.max.x, t, nama + " maksX");
            Assert.AreEqual(u.MaksY * skala, b.max.y, t, nama + " maksY");
            Assert.AreEqual(maksZ * skala, b.max.z, t, nama + " maksZ");
        }

        static int[] TitikPerSubmesh(Mesh m)
        {
            var hasil = new int[m.subMeshCount];
            for (int i = 0; i < hasil.Length; i++)
                hasil[i] = (int)m.GetIndexCount(i);
            return hasil;
        }

        // ------------------------------------------------------------ acak dan hash Godot

        [Test]
        public void AcakGodot_SamaDenganGodot()
        {
            // Nilai dari Godot 4.8: a.seed = N; a.randi() x4.
            var raw = new Dictionary<int, uint[]>
            {
                { 7, new uint[] { 1352667803, 3706616521, 2188350268, 3036842621 } },
                { 11, new uint[] { 3351202525, 1402821896, 1385530632, 1371404858 } },
                { 100, new uint[] { 3329429944, 2359849213, 3066982925, 1934819020 } },
                { 21, new uint[] { 3467381425, 2013908676, 1486163934, 2026083769 } },
            };
            foreach (var kv in raw)
            {
                var a = new AcakGodot(kv.Key);
                foreach (var e in kv.Value)
                    Assert.AreEqual(e, a.Berikut(), "randi benih " + kv.Key);
            }
            // randf() dan randf_range(-0.05, 0.05).
            var randf = new Dictionary<int, float[]>
            {
                { 7, new[] { 0.431506962f, 0.707069993f, 0.900402844f, 0.670574307f } },
                { 11, new[] { 0.826619923f, 0.409652531f, 0.295134485f, 0.020639274f } },
                { 100, new[] { 0.549445212f, 0.950485170f, 0.453265667f, 0.189700425f } },
                { 21, new[] { 0.968899667f, 0.485867202f, 0.632683337f, 0.770705223f } },
            };
            foreach (var kv in randf)
            {
                var a = new AcakGodot(kv.Key);
                foreach (var e in kv.Value)
                    Assert.AreEqual(e, a.Randf(), 1e-6f, "randf benih " + kv.Key);
            }
            var r = new AcakGodot(7);
            Assert.AreEqual(-0.006849304f, r.RandfRange(-0.05f, 0.05f), 1e-6f);
            Assert.AreEqual(0.020707000f, r.RandfRange(-0.05f, 0.05f), 1e-6f);
        }

        [Test]
        public void HashGodot_DanHtml_SamaDenganGodot()
        {
            Assert.AreEqual(273673858L, AcakGodot.Hash("rumah"));
            Assert.AreEqual(3076024652L, AcakGodot.Hash("balai_kota"));
            Assert.AreEqual(500600199L, AcakGodot.Hash("tembok"));
            Assert.AreEqual("807361ff", new Color(0.5f, 0.45f, 0.38f).KeHtml());
            Assert.AreEqual("383d38ff", new Color(0.22f, 0.24f, 0.22f).KeHtml());
            Assert.AreEqual("b31a1aff", WarnaUji.KeHtml());
            Assert.AreEqual(487216682L, AcakGodot.Hash("807361ff"));
            Assert.AreEqual(3786644126L, AcakGodot.Hash("383d38ff"));
        }

        // ------------------------------------------------------------ unit

        [Test]
        public void Unit_SemuaJenis_NamaAnakDanMetaSamaDenganGodot()
        {
            Assert.AreEqual(7, GodotUkuran.Unit.Count);
            foreach (var kv in GodotUkuran.Unit)
            {
                var go = ModelUnit.Buat(kv.Key, WarnaUji);
                try
                {
                    Assert.AreEqual("Wujud", go.name);
                    var meta = go.GetComponent<DataModelUnit>();
                    Assert.IsNotNull(meta, kv.Key);
                    Assert.AreEqual(kv.Value.Tipe, meta.Tipe, kv.Key);
                    Assert.AreEqual(kv.Value.Gaya, meta.Gaya, kv.Key);
                    Assert.AreEqual(kv.Value.SudutK, meta.SudutK, 1e-4f, kv.Key + " sudut_k");
                    Assert.AreEqual(kv.Value.SudutN, meta.SudutN, 1e-4f, kv.Key + " sudut_n");
                    Assert.AreEqual(kv.Value.Skala, go.transform.localScale.x, 1e-4f, kv.Key + " skala");
                    Assert.AreEqual(kv.Value.Anak.Count, go.transform.childCount, kv.Key + " jumlah anak");
                    foreach (var ak in kv.Value.Anak)
                    {
                        var anak = go.transform.Find(ak.Key);
                        Assert.IsNotNull(anak, kv.Key + " anak " + ak.Key);
                        // Posisi sama dengan Godot; hanya z yang dicerminkan (depan +Z).
                        Assert.AreEqual(ak.Value.PosX, anak.localPosition.x, 1e-4f, kv.Key + "/" + ak.Key + " x");
                        Assert.AreEqual(ak.Value.PosY, anak.localPosition.y, 1e-4f, kv.Key + "/" + ak.Key + " y");
                        Assert.AreEqual(-ak.Value.PosZ, anak.localPosition.z, 1e-4f, kv.Key + "/" + ak.Key + " z");
                        var mf = anak.GetComponent<MeshFilter>();
                        Assert.IsNotNull(mf, kv.Key + "/" + ak.Key + " mesh");
                        CollectionAssert.AreEqual(ak.Value.Titik, TitikPerSubmesh(mf.sharedMesh), kv.Key + "/" + ak.Key + " titik per permukaan");
                        var mr = anak.GetComponent<MeshRenderer>();
                        Assert.AreEqual(mf.sharedMesh.subMeshCount, mr.sharedMaterials.Length, kv.Key + "/" + ak.Key + " bahan");
                        foreach (var bahan in mr.sharedMaterials)
                            Assert.IsNotNull(bahan);
                    }
                    if (kv.Value.Tipe == "manusia")
                        foreach (var nama in new[] { "Badan", "KakiK", "KakiN", "LenganK", "LenganN" })
                            Assert.IsNotNull(go.transform.Find(nama), kv.Key + " wajib " + nama);
                    else
                        Assert.IsNotNull(go.transform.Find("Laras"), kv.Key + " wajib Laras");
                    Assert.AreEqual(kv.Key == "warga", go.transform.Find("Karung") != null, "hanya warga punya Karung");
                    Assert.AreEqual(kv.Key == "meriam", go.transform.Find("RodaK") != null && go.transform.Find("RodaN") != null, "hanya meriam punya roda");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(go);
                }
            }
        }

        [Test]
        public void Unit_SemuaJenis_UkuranSamaDenganGodot_TanpaNaN_WindingBenar()
        {
            foreach (var kv in GodotUkuran.Unit)
            {
                var go = ModelUnit.Buat(kv.Key, WarnaUji);
                try
                {
                    var skala = go.transform.localScale.x;
                    // Batas dihitung di ruang lokal Wujud (tanpa skala): bandingkan dengan Godot pra-skala.
                    var b = Gabung(go);
                    CekUkur(b, kv.Value.Gabungan, kv.Key, true);
                    foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                    {
                        CekMesh(mf.sharedMesh, kv.Key + "/" + mf.name);
                        CekWinding(mf.sharedMesh, kv.Key + "/" + mf.name);
                    }
                    Assert.Greater(skala, 0.5f);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(go);
                }
            }
        }

        [Test]
        public void Unit_TinggiManusiaSekitar170cm_PahlawanLebihBesar()
        {
            foreach (var jenis in new[] { "warga", "prajurit", "penembak" })
            {
                var go = ModelUnit.Buat(jenis, WarnaUji);
                var tinggi = Gabung(go).max.y * go.transform.localScale.y;
                Assert.That(tinggi, Is.InRange(1.65f, 1.85f), jenis + " tinggi " + tinggi);
                UnityEngine.Object.DestroyImmediate(go);
            }
            var roziq = ModelUnit.Buat("roziq", WarnaUji);
            var gm = ModelUnit.Buat("gajah_mada", WarnaUji);
            var prajurit = ModelUnit.Buat("prajurit", WarnaUji);
            Assert.AreEqual(1.22f, roziq.transform.localScale.x, 1e-4f);
            Assert.AreEqual(1.32f, gm.transform.localScale.x, 1e-4f);
            Assert.Greater(Gabung(roziq).max.y * 1.22f, Gabung(prajurit).max.y * 1.1f, "Roziq lebih tinggi daripada prajurit");
            Assert.Greater(Gabung(gm).max.y * 1.32f, Gabung(roziq).max.y * 1.22f, "Gajah Mada lebih tinggi daripada Roziq");
            UnityEngine.Object.DestroyImmediate(roziq);
            UnityEngine.Object.DestroyImmediate(gm);
            UnityEngine.Object.DestroyImmediate(prajurit);
        }

        [Test]
        public void Unit_MenghadapPlusZ()
        {
            // Godot: laras tank, mulut meriam, dan kacamata penembak di sisi -Z. Unity: +Z.
            var tank = ModelUnit.Buat("tank", WarnaUji);
            var laras = tank.transform.Find("Laras").GetComponent<MeshFilter>().sharedMesh.bounds;
            Assert.Greater(tank.transform.Find("Laras").localPosition.z + laras.max.z, 1.5f, "ujung laras tank di +Z");
            Assert.Less(tank.transform.Find("Laras").localPosition.z + laras.min.z, 0.4f);
            var meriam = ModelUnit.Buat("meriam", WarnaUji);
            var l2 = meriam.transform.Find("Laras").GetComponent<MeshFilter>().sharedMesh.bounds;
            Assert.Greater(meriam.transform.Find("Laras").localPosition.z + l2.max.z, 1f, "mulut meriam di +Z");
            // Penembak: titik berwarna kacamata (biru) harus di z positif.
            var penembak = ModelUnit.Buat("penembak", WarnaUji);
            var badan = penembak.transform.Find("Badan").GetComponent<MeshFilter>().sharedMesh;
            var v = badan.vertices;
            var c = badan.colors;
            float zSum = 0f;
            int n = 0;
            for (int i = 0; i < v.Length; i++)
            {
                if (c[i].b > 0.45f && c[i].r < 0.2f)
                {
                    zSum += v[i].z;
                    n++;
                }
            }
            Assert.Greater(n, 0, "kacamata ditemukan");
            Assert.Greater(zSum / n, 0.1f, "kacamata di depan (+Z)");
            UnityEngine.Object.DestroyImmediate(tank);
            UnityEngine.Object.DestroyImmediate(meriam);
            UnityEngine.Object.DestroyImmediate(penembak);
        }

        [Test]
        public void Unit_JenisTakDikenal_TidakMelempar()
        {
            foreach (var jenis in new[] { "tidak_ada", "", null, "Warga" })
            {
                GameObject go = null;
                Assert.DoesNotThrow(() => go = ModelUnit.Buat(jenis, WarnaUji), "jenis " + (jenis ?? "null"));
                Assert.AreEqual("Wujud", go.name);
                Assert.AreEqual("manusia", go.GetComponent<DataModelUnit>().Tipe);
                Assert.IsNotNull(go.transform.Find("Badan"));
                Assert.Greater(Gabung(go).size.y, 1f);
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Unit_CachePerJenisDanWarna_MeshDipakaiBersama()
        {
            var a = ModelUnit.Buat("prajurit", WarnaUji);
            var b = ModelUnit.Buat("prajurit", WarnaUji);
            var c = ModelUnit.Buat("prajurit", new Color(0.1f, 0.2f, 0.8f));
            var ma = a.transform.Find("Badan").GetComponent<MeshFilter>().sharedMesh;
            Assert.AreSame(ma, b.transform.Find("Badan").GetComponent<MeshFilter>().sharedMesh, "warna sama: mesh sama");
            Assert.AreNotSame(ma, c.transform.Find("Badan").GetComponent<MeshFilter>().sharedMesh, "warna lain: mesh lain");
            Assert.AreNotSame(a, b);
            UnityEngine.Object.DestroyImmediate(a);
            UnityEngine.Object.DestroyImmediate(b);
            UnityEngine.Object.DestroyImmediate(c);
        }

        [Test]
        public void Unit_WarnaTimMasukKeTitik()
        {
            var merah = ModelUnit.Buat("tank", new Color(0.9f, 0.05f, 0.05f));
            var biru = ModelUnit.Buat("tank", new Color(0.05f, 0.05f, 0.9f));
            float RataR(GameObject g)
            {
                var c = g.transform.Find("Badan").GetComponent<MeshFilter>().sharedMesh.colors;
                float s = 0;
                foreach (var x in c)
                    s += x.r - x.b;
                return s / c.Length;
            }
            Assert.Greater(RataR(merah), RataR(biru) + 0.01f);
            UnityEngine.Object.DestroyImmediate(merah);
            UnityEngine.Object.DestroyImmediate(biru);
        }

        [Test]
        public void DataModelUnit_PutarXDanZ()
        {
            // Godot: lengan di -Y diputar +rad pada sumbu X mengayun ke depan (-Z Godot) = +Z di model ini.
            var q = DataModelUnit.PutarX(Mathf.PI * 0.5f);
            var ujung = q * new Vector3(0f, -1f, 0f);
            Assert.AreEqual(1f, ujung.z, 1e-4f, "ayun positif ke depan (+Z)");
            Assert.AreEqual(0.3f, DataModelUnit.Z(-0.3f), 1e-6f);
        }

        // ------------------------------------------------------------ bangunan

        [Test]
        public void Bangunan_SemuaJenis_UkuranSamaDenganGodot_Dan_SesuaiDataUkuran()
        {
            Assert.AreEqual(12, GodotUkuran.Bangunan.Count);
            foreach (var kv in GodotUkuran.Bangunan)
            {
                Assert.IsTrue(ModelBangunan.PunyaModelKhusus(kv.Key), kv.Key + " terdaftar");
                var mesh = ModelBangunan.AmbilMesh(kv.Key, WarnaUji);
                CekMesh(mesh, kv.Key);
                CekWinding(mesh, kv.Key);
                var b = mesh.bounds;
                var u = kv.Value;
                Assert.AreEqual(u.MinX, b.min.x, Toleransi, kv.Key + " minX");
                Assert.AreEqual(u.MinY, b.min.y, Toleransi, kv.Key + " minY");
                Assert.AreEqual(u.MinZ, b.min.z, Toleransi, kv.Key + " minZ");
                Assert.AreEqual(u.MaksX, b.max.x, Toleransi, kv.Key + " maksX");
                Assert.AreEqual(u.MaksY, b.max.y, Toleransi, kv.Key + " maksY");
                Assert.AreEqual(u.MaksZ, b.max.z, Toleransi, kv.Key + " maksZ");
                CollectionAssert.AreEqual(u.Titik, TitikPerSubmesh(mesh), kv.Key + " titik per permukaan");
                // Alas sesuai "ukuran" di Data (sisi alas, meter): dalam rentang 0,9 - 1,15 kali.
                float sisi = Mathf.Max(b.size.x, b.size.z);
                float ukuran = UkuranData[kv.Key];
                Assert.That(sisi, Is.InRange(ukuran * 0.9f, ukuran * 1.15f), kv.Key + " alas " + sisi + " vs ukuran " + ukuran);
                Assert.AreEqual(0f, b.min.y, 0.05f, kv.Key + " berdiri di tanah");
            }
        }

        [Test]
        public void Bangunan_PintuMenghadapPlusZ_Dan_BuatMemberiGameObjectModel()
        {
            var go = ModelBangunan.Buat("rumah", WarnaUji);
            Assert.AreEqual("Model", go.name);
            var mf = go.GetComponent<MeshFilter>();
            Assert.IsNotNull(mf);
            Assert.AreEqual(mf.sharedMesh.subMeshCount, go.GetComponent<MeshRenderer>().sharedMaterials.Length);
            // Pintu kayu tua (0.33,0.21,0.12) di z=1.15..1.22: ada titik berwarna kayu tua dengan z > 1.1.
            var v = mf.sharedMesh.vertices;
            var c = mf.sharedMesh.colors;
            bool pintu = false;
            for (int i = 0; i < v.Length; i++)
                if (v[i].z > 1.1f && Mathf.Abs(c[i].r - 0.33f) < 0.05f && Mathf.Abs(c[i].g - 0.21f) < 0.05f)
                    pintu = true;
            Assert.IsTrue(pintu, "pintu di +Z");
            UnityEngine.Object.DestroyImmediate(go);
        }

        [Test]
        public void Bangunan_Perancah_SamaDenganGodot()
        {
            foreach (var kv in new Dictionary<string, float> { { "3", 3f }, { "5", 5f }, { "7", 7f } })
            {
                var m = ModelBangunan.Perancah(kv.Value);
                CekMesh(m, "perancah" + kv.Key);
                var u = GodotUkuran.Perancah[kv.Key];
                Assert.AreEqual(u.MinX, m.bounds.min.x, Toleransi);
                Assert.AreEqual(u.MaksX, m.bounds.max.x, Toleransi);
                Assert.AreEqual(u.MaksY, m.bounds.max.y, Toleransi);
                Assert.AreEqual(u.MaksZ, m.bounds.max.z, Toleransi);
                CollectionAssert.AreEqual(u.Titik, TitikPerSubmesh(m));
                Assert.AreSame(m, ModelBangunan.Perancah(kv.Value), "dipakai bersama per ukuran");
            }
            var go = ModelBangunan.BuatPerancah(4f);
            Assert.AreEqual("Perancah", go.name);
            UnityEngine.Object.DestroyImmediate(go);
        }

        [Test]
        public void Bangunan_Asap_PosisiDiDalamModel()
        {
            foreach (var jenis in ModelBangunan.JenisBerasap)
            {
                Assert.IsTrue(ModelBangunan.Berasap(jenis));
                var p = ModelBangunan.PosisiAsap(jenis);
                Assert.IsTrue(p.HasValue, jenis);
                var b = ModelBangunan.AmbilMesh(jenis, WarnaUji).bounds;
                Assert.That(p.Value.x, Is.InRange(b.min.x, b.max.x), jenis);
                Assert.That(p.Value.z, Is.InRange(b.min.z, b.max.z), jenis);
                Assert.GreaterOrEqual(p.Value.y, b.max.y * 0.7f, jenis + ": asap di puncak cerobong");
                Assert.LessOrEqual(p.Value.y, b.max.y + 0.8f, jenis);
            }
            Assert.IsFalse(ModelBangunan.Berasap("rumah"));
            Assert.IsNull(ModelBangunan.PosisiAsap("rumah"));
            Assert.AreEqual(6.3f, ModelBangunan.Tinggi("reaktor", WarnaUji), Toleransi);
        }

        [Test]
        public void Bangunan_JenisTakDikenal_KotakCadangan_TidakMelempar()
        {
            foreach (var jenis in new[] { "tidak_ada", "", null })
            {
                Mesh m = null;
                Assert.DoesNotThrow(() => m = ModelBangunan.AmbilMesh(jenis, WarnaUji));
                CekMesh(m, "cadangan");
                Assert.AreEqual(2f, m.bounds.size.x, Toleransi);
                Assert.AreEqual(2f, m.bounds.size.y, Toleransi);
                Assert.AreEqual(2f, m.bounds.size.z, Toleransi);
            }
        }

        [Test]
        public void Bangunan_CachePerJenisDanWarna()
        {
            var a = ModelBangunan.AmbilMesh("barak", WarnaUji);
            Assert.AreSame(a, ModelBangunan.AmbilMesh("barak", WarnaUji));
            Assert.AreNotSame(a, ModelBangunan.AmbilMesh("barak", Color.blue));
        }

        // ------------------------------------------------------------ alam

        [Test]
        public void Alam_MeshSamaDenganGodot()
        {
            var peta = new Dictionary<string, Func<Mesh>>
            {
                { "pohon0", () => ModelAlam.Pohon(0) },
                { "pohon1", () => ModelAlam.Pohon(1) },
                { "pohon2", () => ModelAlam.Pohon(2) },
                { "pohon0_terang", () => ModelAlam.Pohon(0, true) },
                { "pohon1_terang", () => ModelAlam.Pohon(1, true) },
                { "pohon2_terang", () => ModelAlam.Pohon(2, true) },
                { "semak", ModelAlam.Semak },
                { "sumber_pangan", () => ModelAlam.Sumber("pangan") },
                { "sumber_kayu", () => ModelAlam.Sumber("kayu") },
                { "sumber_emas", () => ModelAlam.Sumber("emas") },
                { "sumber_batu", () => ModelAlam.Sumber("batu") },
                { "sumber_minyak", () => ModelAlam.Sumber("minyak") },
                { "sumber_uranium", () => ModelAlam.Sumber("uranium") },
                { "rumput", ModelAlam.Rumput },
                { "bunga", () => ModelAlam.Bunga(new Color(0.95f, 0.9f, 0.3f)) },
                { "batu_kecil", ModelAlam.BatuKecil },
                { "tebing_100", () => ModelAlam.Tebing(new Rect(-10f, 5f, 12f, 2.5f), 100) },
            };
            for (int i = 1; i <= 7; i++)
            {
                int benih = i;
                peta["gunung" + i] = () => ModelAlam.Gunung(benih);
            }
            foreach (var kv in peta)
            {
                var m = kv.Value();
                CekMesh(m, kv.Key);
                CekWinding(m, kv.Key);
                var u = GodotUkuran.Alam[kv.Key];
                var b = m.bounds;
                float t = kv.Key.StartsWith("gunung") ? 0.05f : Toleransi;
                Assert.AreEqual(u.MinX, b.min.x, t, kv.Key + " minX");
                Assert.AreEqual(u.MinY, b.min.y, t, kv.Key + " minY");
                Assert.AreEqual(u.MinZ, b.min.z, t, kv.Key + " minZ");
                Assert.AreEqual(u.MaksX, b.max.x, t, kv.Key + " maksX");
                Assert.AreEqual(u.MaksY, b.max.y, t, kv.Key + " maksY");
                Assert.AreEqual(u.MaksZ, b.max.z, t, kv.Key + " maksZ");
                CollectionAssert.AreEqual(u.Titik, TitikPerSubmesh(m), kv.Key + " titik per permukaan");
            }
        }

        [Test]
        public void Alam_SumberTakDikenal_PakaiSemak()
        {
            Assert.AreSame(ModelAlam.Semak(), ModelAlam.Sumber("tidak_ada"));
            Assert.AreSame(ModelAlam.Semak(), ModelAlam.Sumber(null));
            foreach (var bahan in ModelAlam.Bahan)
                Assert.Greater(ModelAlam.Sumber(bahan).subMeshCount, 0, bahan);
        }

        [Test]
        public void Alam_Tanah_110mSatuPermukaan_NormalKeAtas()
        {
            var m = ModelAlam.Tanah();
            Assert.AreEqual(1, m.subMeshCount);
            Assert.AreEqual(11616, m.vertexCount);
            Assert.AreEqual(-55f, m.bounds.min.x, 1e-3f);
            Assert.AreEqual(55f, m.bounds.max.z, 1e-3f);
            Assert.AreEqual(0f, m.bounds.size.y, 1e-3f);
            CekMesh(m, "tanah");
            CekWinding(m, "tanah");
            foreach (var n in m.normals)
                Assert.AreEqual(1f, n.y, 1e-4f);
            // Warna wajar: hijau dominan di tengah rumput, tidak ada warna di luar 0..1.
            foreach (var c in m.colors)
            {
                Assert.That(c.r, Is.InRange(0f, 1f));
                Assert.That(c.g, Is.InRange(0.2f, 1f), "tanah tidak gelap/aneh");
            }
            Assert.AreEqual(1, Rakit.BahanUntuk(m).Length);
        }

        [Test]
        public void Alam_WarnaTanah_HalamanMarkasLebihCoklat()
        {
            var bising = new BisingTanah(5, 0.045f);
            var markas = ModelAlam.WarnaTanah(0f, 36f, bising);
            var padang = ModelAlam.WarnaTanah(30f, 20f, bising);
            Assert.Greater(markas.r - markas.g, padang.r - padang.g, "markas lebih berwarna tanah daripada padang");
            // Bising: nilai berada di -1..1 dan bervariasi.
            float lo = 9f, hi = -9f;
            for (int i = 0; i < 400; i++)
            {
                float n = bising.Ambil(i * 3.7f, i * 1.9f);
                lo = Mathf.Min(lo, n);
                hi = Mathf.Max(hi, n);
            }
            Assert.That(lo, Is.GreaterThanOrEqualTo(-1f));
            Assert.That(hi, Is.LessThanOrEqualTo(1f));
            Assert.Greater(hi - lo, 0.5f, "bising bervariasi");
        }

        // ------------------------------------------------------------ bahan dan shader

        [Test]
        public void Bahan_TigaMode_ShaderBenarTanpaGalat()
        {
            for (int mode = 0; mode < 3; mode++)
            {
                var m = Rakit.Bahan(mode);
                Assert.IsNotNull(m);
                Assert.IsNotNull(m.shader);
                Assert.AreEqual("AsSiyadah/VertexColorLit", m.shader.name);
                Assert.IsTrue(m.shader.isSupported, "shader didukung");
                Assert.AreEqual(mode == Rakit.Cahaya ? 1f : 0f, m.GetFloat("_Unlit"));
                Assert.AreEqual(mode == Rakit.Kilap ? 0.7f : 0f, m.GetFloat("_Metallic"), 1e-4f);
                Assert.AreSame(m, Rakit.Bahan(mode), "bahan dibagi (cache)");
            }
            var shader = Shader.Find("AsSiyadah/VertexColorLit");
            int galat = 0;
            string pesan = "";
            foreach (var msg in ShaderUtil.GetShaderMessages(shader))
            {
                if (msg.severity.ToString() == "Error")
                {
                    galat++;
                    pesan += msg.message + " @" + msg.line + "; ";
                }
            }
            Assert.AreEqual(0, galat, "galat shader: " + pesan);
        }

        [Test]
        public void Shader_SrpBatcherKompatibel()
        {
            var shader = Shader.Find("AsSiyadah/VertexColorLit");
            MethodInfo metode = null;
            foreach (var mi in typeof(ShaderUtil).GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public))
            {
                if (mi.Name == "GetSRPBatcherCompatibilityCode")
                    metode = mi;
            }
            if (metode == null)
                Assert.Inconclusive("ShaderUtil.GetSRPBatcherCompatibilityCode tidak ada di versi Editor ini");
            var param = metode.GetParameters();
            UnityEngine.Debug.Log("GetSRPBatcherCompatibilityCode(" + string.Join(", ", Array.ConvertAll(param, x => x.ParameterType.Name + " " + x.Name)) + ")");
            // Pass 0 = ForwardLit; kode 0 = kompatibel.
            var args = param.Length == 2 ? new object[] { shader, 0 } : new object[] { shader, 0, 0 };
            var kode = (int)metode.Invoke(null, args);
            Assert.AreEqual(0, kode, "ForwardLit kompatibel SRP Batcher (kode " + kode + ")");
        }

        [Test]
        public void Rakit_BentukDasar_Menghasilkan_BatasDanWarnaBenar()
        {
            var r = new Rakit(1);
            r.Kotak(new Vector3(0f, 0f, 0f), new Vector3(2f, 4f, 6f), Color.red);
            var m = r.KeMesh();
            Assert.AreEqual(36, m.vertexCount, "kotak: 12 segitiga");
            Assert.AreEqual(2f, m.bounds.size.x, 1e-4f);
            Assert.AreEqual(4f, m.bounds.size.y, 1e-4f);
            Assert.AreEqual(6f, m.bounds.size.z, 1e-4f);
            Assert.AreEqual(2f, m.bounds.center.y, 1e-4f, "pos = tengah alas");
            CekWinding(m, "kotak");
            foreach (var c in m.colors)
                Assert.AreEqual(1f, c.r, 0.06f);
            var bola = new Rakit(2);
            bola.Bola(new Vector3(1f, 2f, 3f), 1f, Color.white, 8, 4);
            var mb = bola.KeMesh();
            Assert.AreEqual(1f, mb.bounds.center.x, 0.05f);
            Assert.AreEqual(2f, mb.bounds.center.y, 0.05f);
            Assert.AreEqual(2f, mb.bounds.size.y, 0.01f, "bola: pos = pusat, tinggi = 2 jari");
            var kosong = new Rakit(3);
            Assert.IsTrue(kosong.Kosong());
            Assert.AreEqual(0, kosong.KeMesh().subMeshCount);
        }

        [Test]
        public void Cache_BertahanSetelahUnloadUnusedAssets_SepertiPindahAdegan()
        {
            // Pemuatan adegan (mode Single) memanggil UnloadUnusedAssets; cache statis tidak boleh jadi mesh mati.
            var unit = ModelUnit.Buat("tank", WarnaUji);
            var meshUnit = unit.transform.Find("Badan").GetComponent<MeshFilter>().sharedMesh;
            var meshBangunan = ModelBangunan.AmbilMesh("rumah", WarnaUji);
            var meshAlam = ModelAlam.Pohon(0);
            var tanah = ModelAlam.Tanah();
            UnityEngine.Object.DestroyImmediate(unit);
            EditorUtility.UnloadUnusedAssetsImmediate();
            Assert.IsTrue(meshUnit != null, "mesh unit");
            Assert.IsTrue(meshBangunan != null, "mesh bangunan");
            Assert.IsTrue(meshAlam != null, "mesh alam");
            Assert.IsTrue(tanah != null, "tanah");
            Assert.IsTrue(Rakit.Bahan(Rakit.Biasa) != null, "bahan");
            var lagi = ModelUnit.Buat("tank", WarnaUji);
            Assert.AreSame(meshUnit, lagi.transform.Find("Badan").GetComponent<MeshFilter>().sharedMesh);
            UnityEngine.Object.DestroyImmediate(lagi);
        }

        [Test]
        public void Rakit_ModeMenjadiSubmeshTerpisah()
        {
            var r = new Rakit(1);
            r.Kotak(Vector3.zero, Vector3.one, Color.white);
            r.Mode = Rakit.Cahaya;
            r.Kotak(Vector3.zero, Vector3.one, Color.white);
            r.Mode = Rakit.Kilap;
            r.Kotak(Vector3.zero, Vector3.one, Color.white);
            var m = r.KeMesh();
            Assert.AreEqual(3, m.subMeshCount);
            var bahan = Rakit.BahanUntuk(m);
            Assert.AreSame(Rakit.Bahan(Rakit.Biasa), bahan[0]);
            Assert.AreSame(Rakit.Bahan(Rakit.Kilap), bahan[1]);
            Assert.AreSame(Rakit.Bahan(Rakit.Cahaya), bahan[2]);
        }
    }
}
