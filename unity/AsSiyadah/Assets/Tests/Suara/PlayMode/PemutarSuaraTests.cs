using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace AsSiyadah.Suara.Tests
{
    /// <summary>
    /// Uji PlayMode <see cref="PemutarSuara"/>: sumber audio dibuat dan diputar tanpa error (LogAssert gagalkan uji
    /// bila ada error/pengecualian), jeda minimum, batas 18 bunyi bersamaan, jarak maksimum, campuran musik,
    /// sirene, tombol M, dan pemetaan pesan. Waktu diganti jam palsu supaya hasil deterministik.
    /// CATATAN: tidak ada telinga di sini; yang diperiksa hanya logika dan keadaan komponen.
    /// </summary>
    public class PemutarSuaraTests
    {
        private GameObject _go;
        private PemutarSuara _p;
        private double _waktu;

        private const float VolMusik = 0.17782794f; // 10^(-15/20)

        [SetUp]
        public void Siapkan()
        {
            _waktu = 100.0;
            _go = new GameObject("PemutarSuaraUji");
            _p = _go.AddComponent<PemutarSuara>();
            _p.Jam = () => _waktu;
        }

        [TearDown]
        public void Bersihkan()
        {
            if (_go != null) Object.Destroy(_go);
        }

        private IEnumerator TungguMusik()
        {
            float batas = Time.realtimeSinceStartup + 30f;
            while (!_p.MusikSiap && Time.realtimeSinceStartup < batas)
            {
                yield return null;
            }
            Assert.IsTrue(_p.MusikSiap, "musik tidak siap dalam 30 detik");
        }

        [UnityTest]
        public IEnumerator SumberAudioDibuatDanMusikDiputar()
        {
            yield return TungguMusik();
            AudioSource[] semua = _go.GetComponentsInChildren<AudioSource>(true);
            // 18 efek 3D + antarmuka + sirene + 2 musik
            Assert.AreEqual(PetaBunyi.KolamEfek + 4, semua.Length);
            Assert.AreEqual(18, _p.UkuranKolam);
            int tiga = 0;
            foreach (AudioSource s in semua)
            {
                if (s.spatialBlend >= 1f)
                {
                    tiga++;
                    Assert.AreEqual(PetaBunyi.JarakMaks, s.maxDistance);
                    Assert.AreEqual(PetaBunyi.JarakPenuh, s.minDistance);
                }
            }
            Assert.AreEqual(18, tiga);
            AudioSource damai = _go.transform.Find("MusikDamai").GetComponent<AudioSource>();
            AudioSource perang = _go.transform.Find("MusikPerang").GetComponent<AudioSource>();
            Assert.IsTrue(damai.loop && perang.loop);
            Assert.AreEqual(39.68f, damai.clip.length, 0.001f);
            Assert.AreEqual(19.2f, perang.clip.length, 0.001f);
            Assert.AreEqual(16000, damai.clip.frequency);
            Debug.Log($"[Suara] isPlaying musik damai={damai.isPlaying} perang={perang.isPlaying} (bergantung perangkat audio mesin ini)");
        }

        [UnityTest]
        public IEnumerator SemuaPeristiwaDibunyikanTanpaError()
        {
            yield return null;
            foreach (string nama in PetaBunyi.Peta.Keys)
            {
                _waktu += 10.0; // kosongkan kolam dan jeda
                _p.Bunyikan(nama, new Vector3(3f, 0f, 4f));
                Assert.AreEqual(1, _p.HitungBunyi3D[nama], "peristiwa tidak berbunyi: " + nama);
            }
            Assert.AreEqual(14, _p.HitungBunyi3D.Count);
            Assert.AreEqual(14, PetaBunyi.Peta.Count);
            // Posisi sumber mengikuti peristiwa, klip terpasang.
            AudioSource s0 = _go.transform.Find("Efek3D_0").GetComponent<AudioSource>();
            Assert.IsNotNull(s0.clip);
            Assert.AreEqual(new Vector3(3f, 0f, 4f), s0.transform.position);
            Assert.GreaterOrEqual(s0.pitch, 0.93f);
            Assert.LessOrEqual(s0.pitch, 1.07f);
        }

        [UnityTest]
        public IEnumerator NamaTidakDikenalDiabaikan()
        {
            yield return null;
            _p.Bunyikan("tidak_ada", Vector3.zero);
            _p.Bunyikan(null, Vector3.zero);
            Assert.AreEqual(0, _p.HitungBunyi3D.Count);
        }

        [UnityTest]
        public IEnumerator JedaMinimumAntarBunyiDihormati()
        {
            yield return null;
            _p.Bunyikan("pukul", Vector3.zero);
            _p.Bunyikan("pukul", Vector3.zero); // 0 detik: ditolak (jeda 0,06)
            Assert.AreEqual(1, _p.HitungBunyi3D["pukul"]);
            Assert.AreEqual(1, _p.BunyiDitolakJeda);
            _waktu += 0.05;
            _p.Bunyikan("pukul", Vector3.zero); // 0,05 < 0,06
            Assert.AreEqual(2, _p.BunyiDitolakJeda);
            _waktu += 0.02;
            _p.Bunyikan("pukul", Vector3.zero); // 0,07 sejak bunyi pertama
            Assert.AreEqual(2, _p.HitungBunyi3D["pukul"]);
        }

        [UnityTest]
        public IEnumerator PalingBanyakDelapanBelasBunyiBersamaan()
        {
            yield return null;
            var nama = new List<string>(PetaBunyi.Peta.Keys);
            int maks = 0;
            for (int langkah = 0; langkah < 40; langkah++)
            {
                foreach (string n in nama)
                {
                    _p.Bunyikan(n, Vector3.zero);
                    maks = Mathf.Max(maks, _p.JumlahSedangBunyi3D);
                }
                _waktu += 0.31;
            }
            Assert.LessOrEqual(maks, 18);
            Assert.AreEqual(18, maks, "kolam seharusnya sempat penuh");
            Assert.Greater(_p.BunyiDitolakPenuh, 0, "bunyi berlebih seharusnya dibuang seperti Godot");
        }

        [UnityTest]
        public IEnumerator PeristiwaJauhDariPendengarDibuang()
        {
            yield return null;
            var pendengar = new GameObject("Pendengar");
            try
            {
                pendengar.transform.position = Vector3.zero;
                _p.Pendengar = pendengar.transform;
                _p.Bunyikan("ledak", new Vector3(150f, 0f, 0f));
                Assert.AreEqual(1, _p.BunyiDitolakJauh);
                Assert.IsFalse(_p.HitungBunyi3D.ContainsKey("ledak"));
                _waktu += 1.0;
                _p.Bunyikan("ledak", new Vector3(60f, 0f, 0f));
                Assert.AreEqual(1, _p.HitungBunyi3D["ledak"]);
            }
            finally
            {
                Object.Destroy(pendengar);
            }
        }

        [UnityTest]
        public IEnumerator NuklirMenyalakanSireneLaluMematikannya()
        {
            yield return null;
            _p.Bunyikan(NamaPeristiwa.NuklirLuncur, Vector3.zero);
            Assert.IsTrue(_p.SireneMenyala);
            Assert.AreEqual("peringatan", _p.KlipUiTerakhir);
            AudioSource sirene = _go.transform.Find("Sirene").GetComponent<AudioSource>();
            Assert.IsTrue(sirene.loop);
            Assert.AreEqual(Mathf.Pow(10f, -8f / 20f), sirene.volume, 1e-4f);
            _p.Bunyikan(NamaPeristiwa.NuklirLedak, Vector3.zero);
            Assert.IsFalse(_p.SireneMenyala);
            Assert.AreEqual("nuklir_ledak", _p.KlipUiTerakhir);
            _p.SetSirene(true);
            Assert.IsTrue(_p.SireneMenyala);
            _p.SetSirene(false);
            Assert.IsFalse(_p.SireneMenyala);
        }

        [UnityTest]
        public IEnumerator CampuranMusikPeraliHalusDamaiTempur()
        {
            yield return TungguMusik();
            // Kosongkan keadaan awal tanpa menunggu bingkai (Update ikut berjalan, tetapi tak ada tempur).
            _p.Perbarui(0f);
            Assert.AreEqual(0f, _p.CampurTempur, 1e-6f);
            Assert.AreEqual(VolMusik, _p.VolumeDamai, 1e-5f);
            Assert.Less(_p.VolumePerang, 1e-4f);

            _p.SetTempur(true);
            _p.Perbarui(1.0f); // 0,35 per detik
            Assert.AreEqual(0.35f, _p.CampurTempur, 0.02f);
            Assert.Greater(_p.VolumePerang, 0f);
            Assert.Greater(_p.VolumeDamai, _p.VolumePerang * 0.5f);
            _p.Perbarui(3.0f);
            Assert.AreEqual(1f, _p.CampurTempur, 1e-5f);
            Assert.AreEqual(VolMusik, _p.VolumePerang, 1e-5f);
            Assert.Less(_p.VolumeDamai, 1e-4f);

            _p.SetTempur(false);
            _p.Perbarui(3.0f);
            Assert.AreEqual(0f, _p.CampurTempur, 1e-5f);
            Assert.AreEqual(VolMusik, _p.VolumeDamai, 1e-5f);
        }

        [UnityTest]
        public IEnumerator PeristiwaTempurMenahanMusikTempurDelapanDetik()
        {
            yield return TungguMusik();
            _p.Perbarui(0f);
            _p.Bunyikan("tembak", Vector3.zero);
            _p.Perbarui(2.0f);
            Assert.Greater(_p.CampurTempur, 0.6f);
            _p.Perbarui(5.0f); // total 7 detik < 8
            Assert.Greater(_p.CampurTempur, 0.99f);
            _p.Perbarui(2.0f); // lewat 8 detik: mulai kembali ke damai
            Assert.Less(_p.CampurTempur, 0.99f);
            _p.Perbarui(10.0f);
            Assert.AreEqual(0f, _p.CampurTempur, 1e-5f);
        }

        [UnityTest]
        public IEnumerator MusikBisuMenurutStatusDanAkhirPermainanMeredam()
        {
            yield return TungguMusik();
            _p.Perbarui(0f);
            bool? dilaporkan = null;
            string pesan = null;
            _p.MusikBerubah += n => dilaporkan = n;
            _p.PesanStatus += t => pesan = t;
            Assert.IsFalse(_p.Mati);
            _p.AlihkanMusik();
            Assert.IsTrue(_p.Mati);
            Assert.IsTrue(_p.Bisu);
            Assert.AreEqual(false, dilaporkan);
            Assert.AreEqual("Musik mati", pesan);
            _p.Perbarui(0.01f);
            Assert.Less(_p.VolumeDamai, 1e-4f);
            Assert.Less(_p.VolumePerang, 1e-4f);
            _p.AlihkanMusik();
            Assert.AreEqual("Musik nyala", pesan);
            _p.Perbarui(0.01f);
            Assert.AreEqual(VolMusik, _p.VolumeDamai, 1e-4f);
            _p.Akhir(true);
            Assert.IsTrue(_p.Selesai);
            Assert.AreEqual("menang", _p.KlipUiTerakhir);
            _p.Perbarui(0.01f);
            Assert.AreEqual(VolMusik * 0.35f, _p.VolumeDamai, 1e-4f);
            _p.Akhir(false);
            Assert.AreEqual("kalah", _p.KlipUiTerakhir);
        }

        [UnityTest]
        public IEnumerator TombolMMembalikMusikLewatInputSystem()
        {
            yield return null;
            // Di mode batch tak ada jendela Game yang fokus, jadi Input System bawaan membuang event papan ketik.
            var perilakuLama = InputSystem.settings.backgroundBehavior;
#if UNITY_EDITOR
            var perilakuEditorLama = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Keyboard kb = InputSystem.AddDevice<Keyboard>();
            kb.MakeCurrent();
            try
            {
                Assert.IsFalse(_p.Mati);
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.M));
                yield return null;
                yield return null;
                Assert.IsTrue(_p.Mati, "M pertama seharusnya mematikan musik");
                InputSystem.QueueStateEvent(kb, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(kb, new KeyboardState(Key.M));
                yield return null;
                yield return null;
                Assert.IsFalse(_p.Mati, "M kedua seharusnya menyalakan musik");
            }
            finally
            {
                InputSystem.RemoveDevice(kb);
                InputSystem.settings.backgroundBehavior = perilakuLama;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = perilakuEditorLama;
#endif
            }
        }

        [UnityTest]
        public IEnumerator PesanDuniaDipetakanKeBunyiAntarmuka()
        {
            yield return null;
            _p.Pesan("Markas diserang!");
            Assert.AreEqual("peringatan", _p.KlipUiTerakhir);
            _p.Pesan("Tim Anda mendirikan Pabrik Baja.");
            Assert.AreEqual("khas", _p.KlipUiTerakhir);
            _p.Pesan("Bahan tidak cukup");
            Assert.AreEqual("pesan", _p.KlipUiTerakhir);
            _p.BunyikanUi("klik");
            _p.Pesan("Peringatan nuklir!"); // memuat "nuklir": tidak berbunyi sendiri
            Assert.AreEqual("klik", _p.KlipUiTerakhir);
        }

        [UnityTest]
        public IEnumerator PenghubungMeneruskanKePemutar()
        {
            yield return null;
            var h = new PenghubungSuara(_p);
            h.Peristiwa(NamaPeristiwa.Meriam, Vector3.zero);
            Assert.AreEqual(1, _p.HitungBunyi3D["meriam"]);
            h.TombolDitekan();
            Assert.AreEqual("klik", _p.KlipUiTerakhir);
            h.JumlahTerpilih(3);
            Assert.AreEqual("pilih", _p.KlipUiTerakhir);
            h.PerintahDiberikan();
            Assert.AreEqual("perintah", _p.KlipUiTerakhir);
            h.Sirene(true);
            Assert.IsTrue(_p.SireneMenyala);
            h.Sirene(false);
            h.Tempur(true);
            Assert.IsTrue(_p.Tempur);
            h.Selesai(false);
            Assert.AreEqual("kalah", _p.KlipUiTerakhir);
            Assert.AreEqual(16, PenghubungSuara.PeristiwaDikenal().Length);
        }
    }
}
