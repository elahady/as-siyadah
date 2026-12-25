using System.Collections;
using System.Collections.Generic;
using System.IO;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using AsSiyadah.Tempur;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace AsSiyadah.Tests.MedanUji
{
    /// <summary>
    /// Keputusan pemilik (25 Desember 2026): layar peta kampanye dipertahankan sebagai pintasan ke peta permainan Jatim.
    /// Uji ini menjalankan alurnya dari adegan Kampanye.unity: tombol "BUKA DI PETA JATIM" memuat Jatim.unity (kamera di daerah terpilih),
    /// layar akhir Jatim punya tombol "Kembali ke peta" yang pulang ke peta kampanye tanpa membocorkan kepemilikan Jatim ke progres kampanye,
    /// dan tombol "SERANG DAERAH" sesudahnya tetap membuka arena lama (bukan Jatim).
    /// </summary>
    public sealed class UjiPintasanKampanye
    {
        private string _berkas;

        [SetUp]
        public void Siapkan()
        {
            Sesi.Setel();
            _berkas = Path.Combine(Application.temporaryCachePath, "uji_pintasan_" + System.Guid.NewGuid().ToString("N") + ".json");
            ProgresKampanye.Berkas = _berkas;   // jangan sentuh progres asli
        }

        [TearDown]
        public void Bersihkan()
        {
            if (Utama.Saat != null) Object.Destroy(Utama.Saat.gameObject);
            foreach (var pemicu in Object.FindObjectsByType<PemicuKampanye>()) Object.Destroy(pemicu.gameObject);
            foreach (var akar in SceneManager.GetActiveScene().GetRootGameObjects()) Object.Destroy(akar);
            ProgresKampanye.Berkas = null;
            if (File.Exists(_berkas)) File.Delete(_berkas);
            Sesi.Setel();
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
        }

        private static IEnumerator TungguJatimSiap()
        {
            yield return null;
            yield return null;
            int bingkai = 0;
            while ((Utama.Saat == null || Utama.Saat.Memuat) && bingkai < 6000) { bingkai++; yield return null; }
            Assert.IsNotNull(Utama.Saat, "adegan Jatim terbangun");
            Assert.IsFalse(Utama.Saat.Memuat, "selesai memuat");
            yield return PermainanUji.Bingkai(5);
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator PetaKampanyeMemuatJatimLaluKembaliKePetaDanArenaTetapBisa()
        {
            Time.captureFramerate = 60;
            yield return SceneManager.LoadSceneAsync(Sesi.AdeganKampanye);
            yield return PermainanUji.Bingkai(3);
            string sasaran = ProgresKampanye.DaerahTerdekat();
            var tombol = GameObject.Find("TombolJatim");
            Assert.IsNotNull(tombol, "layar kampanye punya tombol pintasan ke peta Jatim");
            Assert.AreEqual("BUKA DI PETA JATIM", tombol.GetComponentInChildren<Text>().text);
            Assert.IsTrue(tombol.GetComponent<Button>().interactable);

            // ---- kampanye -> Jatim
            tombol.GetComponent<Button>().onClick.Invoke();
            yield return TungguJatimSiap();
            Assert.AreEqual(ModeMedan.Jatim, Sesi.Mode);
            var dunia = Utama.Saat.Dunia;
            Assert.IsTrue(dunia.Medan, "yang dimuat adalah medan Jatim, bukan arena");
            Assert.IsNotNull(dunia.Wilayah);
            Assert.AreEqual(1, dunia.Wilayah.Jumlah);
            Assert.Less(Vector3.Distance(Geo.Datar(dunia.Kamera.transform.position), Medan.Pusat(sasaran)), 5f, "kamera menyorot daerah yang dipilih di peta kampanye");
            Assert.AreEqual("", Sesi.FokusJatim, "fokus sekali pakai");
            Assert.IsTrue(dunia.Wilayah.Milik("lamongan"), "pemain tetap mulai dari Lamongan");

            // ---- selesai di Jatim -> layar akhir -> kembali ke peta
            dunia.Wilayah.Rebut("gresik");   // kepemilikan Jatim (juga masuk Sesi.Dikuasai) tak boleh bocor ke kampanye
            Assert.Contains("gresik", Sesi.Dikuasai);
            dunia.Akhiri(true);
            yield return PermainanUji.Bingkai(3);
            var ui = Utama.Saat.UiAkar;
            var kembali = ui.Find("LayarAkhir/" + LayarAkhir.JalurKotak + "/Kembali");
            Assert.IsNotNull(kembali, "layar akhir Jatim punya tombol Kembali ke peta");
            Assert.AreEqual("KEMBALI KE PETA", kembali.GetComponentInChildren<Text>().text.Trim('[',']',' '));
            Assert.IsNotNull(ui.Find("LayarAkhir/" + LayarAkhir.JalurKotak + "/MainLagi"), "Main lagi tetap ada");
            kembali.GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return PermainanUji.Bingkai(3);
            Assert.IsNull(Utama.Saat, "kembali ke adegan kampanye");
            Assert.IsNotNull(GameObject.Find("PetaDaerah"), "peta kampanye tampil lagi");
            Assert.AreEqual(ModeMedan.Arena, Sesi.Mode);
            CollectionAssert.AreEqual(new[] { "lamongan" }, Sesi.Dikuasai, "kepemilikan Jatim tidak bocor ke progres kampanye");

            // ---- peta kampanye masih memulai arena lama
            var serang = GameObject.Find("TombolSerang");
            Assert.IsNotNull(serang);
            Assert.IsTrue(serang.GetComponent<Button>().interactable);
            serang.GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return PermainanUji.Bingkai(10);
            Assert.IsNotNull(Utama.Saat);
            Assert.IsFalse(Utama.Saat.Dunia.Medan, "Serang Daerah tetap membuka arena, bukan Jatim");
            Assert.IsNull(Utama.Saat.Dunia.Wilayah);
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator TombolPetaDiHudJatimKembaliKeKampanye()
        {
            Time.captureFramerate = 60;
            Sesi.KeJatim("");   // dari kode: sama dengan tombol pintasan tanpa fokus
            yield return TungguJatimSiap();
            Assert.AreEqual(ModeMedan.Jatim, Sesi.Mode);
            Assert.Less(Vector3.Distance(Geo.Datar(Utama.Saat.Dunia.Kamera.transform.position), Medan.Pusat("lamongan")), 30f, "tanpa fokus: awal di Lamongan");
            var hud = Object.FindAnyObjectByType<AsSiyadah.Tampilan.Hud>();
            Assert.IsNotNull(hud);
            Assert.IsNotNull(hud.TombolPeta);
            hud.KlikPeta();   // klik pertama: konfirmasi
            hud.KlikPeta();   // klik kedua: kembali ke peta kampanye
            yield return null;
            yield return PermainanUji.Bingkai(3);
            Assert.IsNull(Utama.Saat, "kembali ke peta kampanye");
            Assert.IsNotNull(GameObject.Find("PetaDaerah"));
            Assert.AreEqual(ModeMedan.Arena, Sesi.Mode);
        }
    }
}
