using System.Collections;
using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Peradaban;
using AsSiyadah.Tampilan;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace AsSiyadah.Tests.Roziq.PlayMode
{
    /// <summary>
    /// Roziq berprefab Blender di dalam permainan sungguhan (Dunia + modul tampilan + peradaban): model terpasang, berwarna tim,
    /// ukuran, dipilih, nama di atas kepala, animasi, bunyi pukul, bangkai tidak tenggelam; aturan permainan tidak berubah.
    /// </summary>
    public class RoziqIntegrasiTests
    {
        PermainanUji _p;
        Dunia _d;
        ModulTampilan _t;
        readonly List<string> _ev = new List<string>();

        [UnitySetUp]
        public IEnumerator Siapkan()
        {
            ModelPrefab.Pemuat = null;
            _ev.Clear();
            _p = PermainanUji.Mulai(false);
            _d = _p.Dunia;
            yield return PermainanUji.Bingkai(250);
            _t = _d.AmbilModul("tampilan") as ModulTampilan;
            Assert.IsNotNull(_t, "modul tampilan dimuat");
            _t.Peristiwa += (n, pos) => _ev.Add(n);
        }

        [TearDown]
        public void Bersihkan()
        {
            ModelPrefab.Pemuat = null;
            _p?.Selesai();
            _p = null;
        }

        Vector3 TitikAman(float x, float z) => _p.Peta.TitikJalan(new Vector3(x, 0, z));

        static bool Di(Animator a, string nama) => a.GetCurrentAnimatorStateInfo(0).IsName(nama);

        static Bounds Kotak(Transform wujud)
        {
            Bounds? k = null;
            foreach (var r in wujud.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var m = new Mesh();
                r.BakeMesh(m, true);
                foreach (var v in m.vertices)
                {
                    var w = r.transform.TransformPoint(v);
                    if (k == null) k = new Bounds(w, Vector3.zero); else { var b = k.Value; b.Encapsulate(w); k = b; }
                }
                Object.Destroy(m);
            }
            return k.Value;
        }

        Unit Pahlawan()
        {
            var per = _d.AmbilModul("peradaban") as ModulPeradaban;
            Assert.IsNotNull(per, "modul peradaban dimuat");
            Assert.IsNotNull(per.Pahlawan, "Roziq hadir sebagai pahlawan pemain");
            Assert.AreEqual("roziq", per.Pahlawan.Jenis);
            return per.Pahlawan;
        }

        [UnityTest]
        public IEnumerator RoziqSungguhan_MemakaiPrefabBlender_BerwarnaTim_AturanTidakBerubah()
        {
            Assert.IsTrue(ModelPrefab.Ada("roziq"), "Resources/Unit/Roziq.prefab ditemukan untuk jenis 'roziq'");
            var r = _d.BuatUnit("roziq", _d.Pemain, TitikAman(14, 30));
            var m = _d.BuatUnit("roziq", _d.Musuh, TitikAman(18, -20));
            yield return PermainanUji.Bingkai(3);
            var wujud = r.transform.Find("Wujud");
            Assert.IsNotNull(wujud);
            Assert.IsNull(wujud.Find("KakiK"), "bukan model prosedural");
            Assert.IsNull(wujud.Find("LenganK"));
            Assert.AreEqual(0, wujud.GetComponentsInChildren<MeshRenderer>(true).Length, "tidak ada keris/jubah/pita prosedural yang tertinggal (tanpa penambahan ganda)");
            Assert.Greater(wujud.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length, 0, "model berangka");
            Assert.IsNotNull(wujud.GetComponent<PengendaliAnimasi>());
            var warna = wujud.GetComponent<WarnaTim>();
            Assert.AreEqual(1, warna.JumlahSlot, "puncak peci");
            Assert.AreEqual(_d.Pemain.Warna, warna.Warna);
            Assert.AreEqual(_d.Musuh.Warna, m.transform.Find("Wujud").GetComponent<WarnaTim>().Warna, "Roziq lawan berwarna tim lawan");
            Assert.AreNotEqual(_d.Pemain.Warna, _d.Musuh.Warna);
            Assert.AreEqual(ModelPrefab.Ada("roziq") ? 1.22f : 1f, wujud.localScale.x, 1e-3f, "skala pahlawan");

            // aturan permainan tidak berubah oleh model
            Assert.AreEqual(0, r.GetComponentsInChildren<Collider>(true).Length, "tanpa hitbox tampilan");
            Assert.AreEqual(1, r.GetComponents<NavMeshAgent>().Length);
            Assert.AreEqual(Data.Unit["roziq"].Hp, r.HpMaks);
            Assert.AreEqual(Data.Unit["roziq"].Laju, r.LajuMaks);
            Assert.AreEqual(Data.Unit["roziq"].Jangkauan, r.Jangkauan());

            // ukuran dunia: tinggi 1,8 x 1,22, kaki di tanah
            var k = Kotak(wujud);
            float dasar = r.transform.position.y;
            Assert.AreEqual(0f, k.min.y - dasar, 0.06f, "kaki menapak");
            Assert.AreEqual(1.8f * 1.22f, k.size.y, 0.1f, "tinggi pahlawan");
        }

        [UnityTest]
        public IEnumerator RoziqPahlawanAwal_BisaDipilihDenganKlik()
        {
            var h = Pahlawan();
            _p.Kamera.KeTitik(h.transform.position);
            _p.Kamera.Jarak = 20f;
            yield return PermainanUji.Bingkai(5);
            var layar = _p.Kamera.KeLayar(h.transform.position + new Vector3(0f, 0.8f, 0f));
            var titik = new Vector2(layar.x, layar.y);
            _p.Pilihan.Pilih(titik, titik, false);
            Assert.IsTrue(h.Terpilih, "klik di tubuh Roziq memilihnya");
            CollectionAssert.Contains(_p.Pilihan.Terpilih(), h);
            Assert.AreEqual(1, _p.Pilihan.Terpilih().Count);
        }

        [UnityTest]
        public IEnumerator NamaRoziq_DiAtasKepalaModelBaru_DanMengikuti()
        {
            var h = Pahlawan();
            var per = (ModulPeradaban)_d.AmbilModul("peradaban");
            yield return PermainanUji.Bingkai(5);
            var papan = per.PapanNamaPahlawan;
            Assert.IsNotNull(papan, "papan nama Roziq");
            Assert.AreEqual("Roziq", papan.GetComponent<TextMesh>().text);
            var wujud = h.transform.Find("Wujud");
            Assert.IsNotNull(wujud.GetComponent<PengendaliAnimasi>(), "model Blender terpasang");
            float kepala = Kotak(wujud).max.y;
            float papanY = papan.transform.position.y;
            Assert.AreEqual(h.transform.position.y + ModelPrefab.TinggiPapanNama("roziq"), papanY, 0.02f, "tinggi papan = tinggi kepala model baru + jarak");
            Assert.Greater(papanY, kepala + 0.25f, "di atas peci, tidak menimpa kepala (kepala " + kepala + ", papan " + papanY + ")");
            Assert.Less(papanY, kepala + 0.8f, "tidak melayang jauh");

            h.PerintahJalan(TitikAman(h.transform.position.x + 6f, h.transform.position.z));
            yield return PermainanUji.Bingkai(45);
            Assert.AreEqual(h.transform.position.x, papan.transform.position.x, 0.2f, "papan mengikuti Roziq (tertinggal paling banyak satu bingkai: 6,5 m/s = 0,11 m)");
            Assert.AreEqual(h.transform.position.y + ModelPrefab.TinggiPapanNama("roziq"), papan.transform.position.y, 0.05f);
        }

        [UnityTest]
        public IEnumerator RoziqSungguhan_AnimasiDiamJalanSerangDanMatiTidakTenggelam_BerbunyiPukul()
        {
            var u = _d.BuatUnit("roziq", _d.Pemain, TitikAman(-10, 20));
            yield return PermainanUji.Bingkai(10);
            var an = u.transform.Find("Wujud").GetComponent<Animator>();
            Assert.IsTrue(Di(an, "Diam"), "awal: Diam");
            u.PerintahJalan(TitikAman(-10, 2));
            yield return PermainanUji.Bingkai(48);
            Assert.IsTrue(Di(an, "Jalan"), "bergerak: klip Jalan");
            u.Berhenti();
            yield return PermainanUji.Bingkai(48);
            Assert.IsTrue(Di(an, "Diam"), "berhenti: kembali Diam");

            _ev.Clear();
            u.Meta.Atur("siap_pada", 1f);
            bool serang = false;
            for (int i = 0; i < 30 && !serang; i++) { yield return null; serang = Di(an, "Serang"); }
            Assert.IsTrue(serang, "siap_pada berubah: klip Serang");
            CollectionAssert.Contains(_ev, "pukul", "bunyi serangan jarak dekat tetap");
            yield return PermainanUji.Bingkai(60);
            Assert.IsTrue(Di(an, "Diam"), "selesai menyerang: kembali Diam");

            _ev.Clear();
            u.Kena(9999f);
            yield return PermainanUji.Bingkai(2);
            CollectionAssert.Contains(_ev, "mati_unit");
            PengendaliAnimasi bangkai = null;
            foreach (var p in _t.AkarEfek.GetComponentsInChildren<PengendaliAnimasi>()) bangkai = p;
            Assert.IsNotNull(bangkai, "bangkai Roziq ada di Efek");
            Assert.IsTrue(bangkai.SudahMati);
            Assert.AreEqual(_d.Pemain.Warna, bangkai.GetComponent<WarnaTim>().Warna, "bangkai tetap berwarna tim");
            yield return PermainanUji.Bingkai(110);   // klip Mati selesai, belum mulai tenggelam (4,5 s)
            Assert.IsTrue(Di(bangkai.Animator, "Mati"));
            float minY = float.MaxValue;
            foreach (var r in bangkai.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = new Mesh();
                r.BakeMesh(mesh, true);
                foreach (var v in mesh.vertices) minY = Mathf.Min(minY, r.transform.TransformPoint(v).y);
                Object.Destroy(mesh);
            }
            Assert.GreaterOrEqual(minY, -0.12f, "mayat tidak tenggelam ke tanah sebelum waktunya");
            yield return PermainanUji.Bingkai(330);
            Assert.IsTrue(bangkai == null, "bangkai dibersihkan setelah tenggelam");
        }

        [UnityTest]
        public IEnumerator PahlawanBerprefab_MatiLaluKembaliSetelahJeda_DenganModelBaruDanNama()
        {
            var per = (ModulPeradaban)_d.AmbilModul("peradaban");
            var lama = Pahlawan();
            var papanLama = per.PapanNamaPahlawan;
            lama.Kena(99999f);
            yield return PermainanUji.Bingkai(3);
            Assert.IsTrue(papanLama == null, "papan nama ikut lenyap bersama Roziq");
            // 60 detik permainan = 3600 bingkai terlalu panjang: majukan waktu pemulihan lewat refleksi tidak diperlukan; cukup tunggu.
            yield return PermainanUji.Bingkai((int)(ModulPeradaban.JedaPahlawan * 60f) + 120);
            var baru = per.Pahlawan;
            Assert.IsTrue(Entitas.Sah(baru), "Roziq kembali");
            Assert.AreNotSame(lama, baru);
            Assert.IsNotNull(per.PapanNamaPahlawan, "papan nama baru");
            yield return null;
            Assert.IsNotNull(baru.transform.Find("Wujud").GetComponent<PengendaliAnimasi>(), "Roziq yang kembali juga berprefab Blender");
        }
    }
}
