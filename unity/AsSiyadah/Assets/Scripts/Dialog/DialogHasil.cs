using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AsSiyadah.Dialog
{
    /// <summary>Satu tombol pada <see cref="DialogHasil"/>. Tombol utama berwarna sesuai tema (cyan untuk menang, merah untuk kalah).</summary>
    public sealed class TombolDialog
    {
        public string Nama;
        public string Teks;
        public Action Aksi;
        public bool Utama;

        public TombolDialog(string nama, string teks, Action aksi, bool utama = false)
        {
            Nama = nama; Teks = teks; Aksi = aksi; Utama = utama;
        }
    }

    /// <summary>
    /// Dialog hasil pertempuran bergaya futuristik (referensi menang-kalah): bingkai bersudut dipotong dengan pendar, judul besar
    /// ("MENANG" cyan beraksen amber, "KALAH" merah), subjudul, tabel statistik, dan tombol bertumpuk. Hanya tampilan: data dan aksi
    /// diberikan pemanggil (mis. <c>LayarAkhir</c>). Struktur: akar "DialogHasil" / "Kotak" / "Judul", "Subjudul", "Tabel/Baris_n" (Label, Nilai), tombol bernama.
    /// </summary>
    public static class DialogHasil
    {
        public const string NamaAkar = "DialogHasil";
        public enum Tema { Menang, Kalah }

        private const float Lebar = 560f;
        private const float TinggiBaris = 44f;
        private const float TinggiTombol = 54f;

        /// <summary>
        /// Tampilkan dialog di atas <paramref name="induk"/> dan kembalikan akarnya. <paramref name="tirai"/> = true menggelapkan layar dan
        /// menelan klik ke bawahnya; false membiarkan klik lolos kecuali pada tombol dialog.
        /// </summary>
        public static RectTransform Tampilkan(RectTransform induk, Tema tema, string judul, string subjudul,
            IReadOnlyList<(string Label, string Nilai)> baris, IReadOnlyList<TombolDialog> tombol, bool tirai = true)
        {
            bool menang = tema == Tema.Menang;
            var warna = menang ? GayaLayar.Cyan : GayaLayar.Merah;
            var aksen = menang ? GayaLayar.Amber : GayaLayar.Merah;

            var akar = GayaLayar.Anak(induk, NamaAkar);
            GayaLayar.Meregang(akar);
            var latar = akar.gameObject.AddComponent<Image>();
            latar.color = tirai ? new Color(0.01f, 0.03f, 0.07f, 0.72f) : new Color(0, 0, 0, 0);
            latar.raycastTarget = tirai;

            int nBaris = baris == null ? 0 : baris.Count;
            int nTombol = tombol == null ? 0 : tombol.Count;
            float tinggi = 40f + 86f + 34f + 18f + nBaris * TinggiBaris + 20f + nTombol * (TinggiTombol + 10f) + 22f;

            var kotak = GayaLayar.Anak(akar, "Kotak");
            kotak.anchorMin = kotak.anchorMax = kotak.pivot = new Vector2(0.5f, 0.5f);
            kotak.anchoredPosition = Vector2.zero;
            kotak.sizeDelta = new Vector2(Lebar, tinggi);
            var b = kotak.gameObject.AddComponent<BingkaiSudut>();
            b.Isi = PelukisUi.Alfa(menang ? GayaLayar.Hex(0x0B1A2E) : GayaLayar.Hex(0x240B12), 0.96f);
            b.IsiBawah = PelukisUi.Alfa(menang ? GayaLayar.Hex(0x070F1E) : GayaLayar.Hex(0x16070C), 0.98f);
            b.Tepi = PelukisUi.Alfa(warna, 0.9f);
            b.TebalTepi = 3f;
            b.Pendar = 16f;
            b.AlfaPendar = 0.45f;
            b.Potong = 14f;
            b.PotongSudutBesar = 34f;
            b.Braket = aksen;
            b.BraketPanjang = 34f;
            b.BraketTebal = 3f;
            b.BraketJarak = 14f;
            b.AksenAtas = aksen;
            b.AksenAtasLebar = 0.34f;
            b.AksenAtasTebal = 6f;
            b.AksenSamping = aksen;
            b.AksenSampingPanjang = 0.4f;
            b.Sirkuit = true;
            b.Segarkan();

            float y = 40f;
            var tJudul = GayaLayar.Teks(kotak, "Judul", 68, warna, TextAnchor.MiddleCenter, true);
            tJudul.text = judul;
            // Judul panjang ("JAWA TIMUR DIKUASAI") mengecil supaya muat satu baris di lebar kotak (perkiraan 0,6 em per huruf kapital).
            tJudul.fontSize = Mathf.Clamp(Mathf.FloorToInt((Lebar - 60f) / (Mathf.Max(1, judul.Length) * 0.6f)), 28, 68);
            Letak(tJudul.rectTransform, 30f, y, 30f, 86f);
            var garis = tJudul.gameObject.AddComponent<Shadow>();
            garis.effectColor = PelukisUi.Alfa(warna, 0.35f);
            garis.effectDistance = new Vector2(0f, -3f);
            y += 86f;

            var tSub = GayaLayar.Teks(kotak, "Subjudul", 19, aksen, TextAnchor.MiddleCenter, true);
            tSub.text = subjudul;
            Letak(tSub.rectTransform, 30f, y, 30f, 34f);
            y += 34f + 18f;

            var tabel = GayaLayar.Anak(kotak, "Tabel");
            Letak(tabel, 36f, y, 36f, Mathf.Max(1f, nBaris * TinggiBaris));
            if (nBaris > 0)   // tanpa baris statistik, tak ada bingkai tabel kosong
            {
                var rangka = tabel.gameObject.AddComponent<BingkaiSudut>();
                rangka.Isi = PelukisUi.Alfa(Color.black, 0.28f);
                rangka.IsiBawah = PelukisUi.Alfa(Color.black, 0.34f);
                rangka.Tepi = PelukisUi.Alfa(warna, 0.5f);
                rangka.TebalTepi = 1.5f;
                rangka.Pendar = 0f;
                rangka.Potong = 0f;
                rangka.Braket = warna;
                rangka.BraketPanjang = 12f;
                rangka.BraketTebal = 2f;
                rangka.BraketJarak = 0f;
                rangka.AksenAtasLebar = 0f;
                rangka.Segarkan();
            }
            for (int i = 0; i < nBaris; i++)
            {
                var rb = GayaLayar.Anak(tabel, "Baris_" + i);
                Letak(rb, 0f, i * TinggiBaris, 0f, TinggiBaris);
                if (i > 0)
                {
                    var sekat = GayaLayar.Anak(rb, "Sekat");
                    sekat.anchorMin = new Vector2(0, 1); sekat.anchorMax = new Vector2(1, 1);
                    sekat.pivot = new Vector2(0.5f, 1);
                    sekat.offsetMin = new Vector2(6f, -1.2f); sekat.offsetMax = new Vector2(-6f, 0f);
                    var si = sekat.gameObject.AddComponent<Image>();
                    si.color = PelukisUi.Alfa(warna, 0.22f);
                    si.raycastTarget = false;
                }
                var label = GayaLayar.Teks(rb, "Label", 19, GayaLayar.TeksRedup, TextAnchor.MiddleLeft);
                label.text = baris[i].Label;
                GayaLayar.Meregang(label.rectTransform, 16f, 0f, 190f, 0f);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                var nilai = GayaLayar.Teks(rb, "Nilai", 21, GayaLayar.TeksUtama, TextAnchor.MiddleRight, true);
                nilai.text = baris[i].Nilai;
                GayaLayar.Meregang(nilai.rectTransform, 190f, 0f, 16f, 0f);
                nilai.horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            y += nBaris * TinggiBaris + 20f;

            for (int i = 0; i < nTombol; i++)
            {
                var t = tombol[i];
                var ragam = t.Utama ? (menang ? GayaLayar.Ragam.Cyan : GayaLayar.Ragam.Bahaya) : GayaLayar.Ragam.Netral;
                var bt = GayaLayar.Tombol(kotak, string.IsNullOrEmpty(t.Nama) ? "Tombol_" + i : t.Nama, "[ " + t.Teks.ToUpperInvariant() + " ]", 22, ragam);
                Letak((RectTransform)bt.transform, 36f, y, 36f, TinggiTombol);
                var aksi = t.Aksi;
                bt.onClick.AddListener(() => aksi?.Invoke());
                y += TinggiTombol + 10f;
            }
            AsSiyadah.Inti.UiBantu.PastikanEventSystem();
            return akar;
        }

        /// <summary>Kemudahan: dialog menang atau kalah standar dengan statistik dan dua tombol.</summary>
        public static RectTransform Tampilkan(RectTransform induk, bool menang, IReadOnlyList<(string Label, string Nilai)> baris,
            Action kePeta, Action ulang, bool tirai = true)
        {
            var tombol = new List<TombolDialog>();
            if (kePeta != null) tombol.Add(new TombolDialog("KembaliKePeta", "Kembali ke peta", kePeta, menang));
            if (ulang != null) tombol.Add(new TombolDialog("MainLagi", "Main lagi", ulang, !menang || kePeta == null));
            return Tampilkan(induk, menang ? Tema.Menang : Tema.Kalah, menang ? "MENANG" : "KALAH",
                menang ? "MISI SELESAI // DAERAH DIKUASAI" : "MISI GAGAL // PASUKAN HABIS", baris, tombol, tirai);
        }

        private static void Letak(RectTransform rt, float kiri, float atas, float kanan, float tinggi)
        {
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = new Vector2(kiri, -atas - tinggi);
            rt.offsetMax = new Vector2(-kanan, -atas);
        }
    }
}
