using System;
using UnityEngine;
using UnityEngine.UI;

namespace AsSiyadah.Dialog
{
    /// <summary>
    /// Dialog tanya-jawab bergaya futuristik (mis. "Serang daerah ini?"): tirai gelap yang menelan klik, kotak bersudut dipotong,
    /// judul kecil, pertanyaan, dua tombol. Struktur: akar (tirai) / "Kotak" / "Judul", "Tanya", "Ya", "Batal". Akar dibuat nonaktif-aktif oleh pemanggil.
    /// </summary>
    public static class DialogKonfirmasi
    {
        public sealed class Hasil
        {
            public GameObject Akar;
            public Text Judul, Tanya;
            public Button Ya, Batal;
        }

        /// <summary>
        /// Buat dialog (aktif). <paramref name="bahaya"/>: tombol Ya berwarna merah (tindakan merusak); jika tidak, amber.
        /// Aksi Ya dan Batal dijalankan sesudah dialog ditutup (<c>SetActive(false)</c>).
        /// </summary>
        public static Hasil Buat(RectTransform induk, string nama, string judul, string pertanyaan, string teksYa, string teksBatal, Action saatYa, Action saatBatal = null, bool bahaya = true)
        {
            var akar = GayaLayar.Anak(induk, nama);
            GayaLayar.Meregang(akar);
            var tirai = akar.gameObject.AddComponent<Image>();
            tirai.color = new Color(0.01f, 0.03f, 0.07f, 0.72f);
            tirai.raycastTarget = true;   // menelan klik ke bawahnya selama dialog tampil

            var kotak = GayaLayar.Anak(akar, "Kotak");
            Tengah(kotak, new Vector2(640f, 270f));
            var bingkai = kotak.gameObject.AddComponent<BingkaiSudut>();
            var warna = bahaya ? GayaLayar.Merah : GayaLayar.Cyan;
            bingkai.Isi = PelukisUi.Alfa(GayaLayar.Hex(0x0D1830), 0.97f);
            bingkai.IsiBawah = PelukisUi.Alfa(GayaLayar.Hex(0x070D1C), 0.98f);
            bingkai.Tepi = PelukisUi.Alfa(warna, 0.85f);
            bingkai.TebalTepi = 2f;
            bingkai.Pendar = 10f;
            bingkai.AlfaPendar = 0.4f;
            bingkai.Potong = 16f;
            bingkai.Braket = GayaLayar.Amber;
            bingkai.BraketPanjang = 28f;
            bingkai.BraketTebal = 3f;
            bingkai.BraketJarak = 6f;
            bingkai.AksenAtasLebar = 0.3f;
            bingkai.AksenAtas = bahaya ? GayaLayar.Merah : GayaLayar.Amber;
            bingkai.Segarkan();

            var hasil = new Hasil { Akar = akar.gameObject };
            hasil.Judul = GayaLayar.Teks(kotak, "Judul", 18, warna, TextAnchor.MiddleCenter, true);
            hasil.Judul.text = judul;
            Letak(hasil.Judul.rectTransform, 24f, 26f, 24f, 28f);

            hasil.Tanya = GayaLayar.Teks(kotak, "Tanya", 24, GayaLayar.TeksUtama, TextAnchor.MiddleCenter);
            hasil.Tanya.text = pertanyaan;
            Letak(hasil.Tanya.rectTransform, 36f, 62f, 36f, 100f);

            hasil.Ya = GayaLayar.Tombol(kotak, "Ya", teksYa, 20, bahaya ? GayaLayar.Ragam.Bahaya : GayaLayar.Ragam.Utama);
            hasil.Batal = GayaLayar.Tombol(kotak, "Batal", teksBatal, 20, GayaLayar.Ragam.Netral);
            TombolBawah(hasil.Ya.GetComponent<RectTransform>(), true);
            TombolBawah(hasil.Batal.GetComponent<RectTransform>(), false);
            hasil.Ya.onClick.AddListener(() => { akar.gameObject.SetActive(false); saatYa?.Invoke(); });
            hasil.Batal.onClick.AddListener(() => { akar.gameObject.SetActive(false); saatBatal?.Invoke(); });
            return hasil;
        }

        private static void Tengah(RectTransform rt, Vector2 ukuran)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = ukuran;
        }

        /// <summary>Letakkan di dalam induk dengan jarak kiri, atas (dari tepi atas), kanan, dan tinggi tetap.</summary>
        private static void Letak(RectTransform rt, float kiri, float atas, float kanan, float tinggi)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = new Vector2(kiri, -atas - tinggi);
            rt.offsetMax = new Vector2(-kanan, -atas);
        }

        private static void TombolBawah(RectTransform rt, bool kiri)
        {
            rt.anchorMin = new Vector2(kiri ? 0f : 0.5f, 0f);
            rt.anchorMax = new Vector2(kiri ? 0.5f : 1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(kiri ? 36f : 12f, 30f);
            rt.offsetMax = new Vector2(kiri ? -12f : -36f, 90f);
        }
    }
}
