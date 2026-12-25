using System;
using AsSiyadah.Inti;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AsSiyadah.Tempur
{
    /// <summary>
    /// Layar MENANG / KALAH dengan tombol "Main lagi" (padanan _tampilkan_akhir di tempur.gd). uGUI sederhana.
    /// Akar tidak menelan klik (hanya tombol yang menerima), supaya modul peradaban bisa memasang tombolnya di atas peta.
    /// </summary>
    public static class LayarAkhir
    {
        public const string Nama = "LayarAkhir";

        public static RectTransform Buat(RectTransform ui, bool menang, bool adaKampanye)
        {
            var go = new GameObject(Nama, typeof(RectTransform));
            var layar = go.GetComponent<RectTransform>();
            layar.SetParent(ui, false);
            layar.anchorMin = Vector2.zero;
            layar.anchorMax = Vector2.one;
            layar.offsetMin = Vector2.zero;
            layar.offsetMax = Vector2.zero;

            // Judul: tepi atas di 30% dari atas layar (di bawah tombol "Kembali ke peta" milik peradaban).
            var judul = UiBantu.Label(layar, "Judul", 72);
            judul.text = menang ? "MENANG" : "KALAH";
            judul.color = menang ? new Color(1f, 0.85f, 0.25f) : new Color(1f, 0.35f, 0.3f);
            judul.alignment = TextAnchor.UpperCenter;
            var garis = judul.GetComponent<Outline>();
            garis.effectDistance = new Vector2(6f, -6f);
            UiBantu.Jangkar(judul.rectTransform, new Vector2(0.5f, 0.7f), new Vector2(0.5f, 0.7f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(700f, 100f));

            // Tombol: tepi atas di 90% (ada kampanye) atau 55% dari atas.
            float jangkarY = adaKampanye ? 0.1f : 0.45f;
            var tombolGo = new GameObject("MainLagi", typeof(RectTransform));
            var rt = tombolGo.GetComponent<RectTransform>();
            rt.SetParent(layar, false);
            UiBantu.Jangkar(rt, new Vector2(0.5f, jangkarY), new Vector2(0.5f, jangkarY), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(200f, 60f));
            var gambar = tombolGo.AddComponent<Image>();
            gambar.color = new Color(0.18f, 0.2f, 0.24f, 0.95f);
            var tombol = tombolGo.AddComponent<Button>();
            tombol.targetGraphic = gambar;
            tombol.navigation = new Navigation { mode = Navigation.Mode.None };
            var teksGo = new GameObject("Teks", typeof(RectTransform));
            teksGo.transform.SetParent(rt, false);
            var teks = teksGo.AddComponent<Text>();
            teks.font = UiBantu.FontBawaan;
            teks.fontSize = 24;
            teks.text = "Main lagi";
            teks.alignment = TextAnchor.MiddleCenter;
            teks.color = Color.white;
            teks.raycastTarget = false;
            var tr = teks.rectTransform;
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = Vector2.zero;
            tr.offsetMax = Vector2.zero;
            tombol.onClick.AddListener(Sesi.KePertempuran);
            UiBantu.PastikanEventSystem();
            return layar;
        }

        // ------------------------------------------------------------------ medan Jatim

        /// <summary>
        /// Layar akhir medan Jatim: judul, statistik (<see cref="HasilAkhir.Baris"/>), tombol "Main lagi" (<paramref name="ulangi"/>) dan,
        /// bila <paramref name="kembali"/> tidak null, tombol "Kembali" (Jatim memberi null: tidak ada peta kampanye). Tata letak sengaja
        /// sederhana (data dan tampilan dipisah: yang berubah saat penataan ulang hanya metode ini). Akar tidak menelan klik.
        /// </summary>
        public static RectTransform Tampilkan(RectTransform ui, HasilAkhir hasil, Action kembali, Action ulangi)
        {
            var go = new GameObject(Nama, typeof(RectTransform));
            var layar = go.GetComponent<RectTransform>();
            layar.SetParent(ui, false);
            layar.anchorMin = Vector2.zero;
            layar.anchorMax = Vector2.one;
            layar.offsetMin = Vector2.zero;
            layar.offsetMax = Vector2.zero;

            var judul = UiBantu.Label(layar, "Judul", 64);
            judul.text = hasil.Judul;
            judul.color = hasil.Menang ? new Color(1f, 0.85f, 0.25f) : new Color(1f, 0.35f, 0.3f);
            judul.alignment = TextAnchor.UpperCenter;
            judul.GetComponent<Outline>().effectDistance = new Vector2(5f, -5f);
            UiBantu.Jangkar(judul.rectTransform, new Vector2(0.5f, 0.75f), new Vector2(0.5f, 0.75f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1200f, 90f));

            var baris = hasil.Baris();
            for (int i = 0; i < baris.Length; i++)
            {
                var teks = UiBantu.Label(layar, "Statistik" + i, 28);
                teks.text = baris[i].Label + ": " + baris[i].Nilai;
                teks.alignment = TextAnchor.UpperCenter;
                UiBantu.Jangkar(teks.rectTransform, new Vector2(0.5f, 0.75f), new Vector2(0.5f, 0.75f), new Vector2(0.5f, 1f), new Vector2(0f, -110f - i * 40f), new Vector2(700f, 36f));
            }

            float y = 0.75f;
            float dasar = -110f - baris.Length * 40f - 30f;
            BuatTombol(layar, "MainLagi", "Main lagi", new Vector2(0f, dasar), y, ulangi);
            if (kembali != null) BuatTombol(layar, "Kembali", "Kembali", new Vector2(0f, dasar - 76f), y, kembali);
            UiBantu.PastikanEventSystem();
            return layar;
        }

        private static void BuatTombol(RectTransform induk, string nama, string teks, Vector2 posisi, float jangkarY, Action aksi)
        {
            var go = new GameObject(nama, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(induk, false);
            UiBantu.Jangkar(rt, new Vector2(0.5f, jangkarY), new Vector2(0.5f, jangkarY), new Vector2(0.5f, 1f), posisi, new Vector2(240f, 60f));
            var gambar = go.AddComponent<Image>();
            gambar.color = new Color(0.18f, 0.2f, 0.24f, 0.95f);
            var tombol = go.AddComponent<Button>();
            tombol.targetGraphic = gambar;
            tombol.navigation = new Navigation { mode = Navigation.Mode.None };
            var label = UiBantu.Label(rt, "Teks", 24);
            label.text = teks;
            label.alignment = TextAnchor.MiddleCenter;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
            if (aksi != null) tombol.onClick.AddListener(() => aksi());
        }
    }
}
