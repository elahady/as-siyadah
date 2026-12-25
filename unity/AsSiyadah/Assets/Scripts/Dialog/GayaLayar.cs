using AsSiyadah.Inti;
using UnityEngine;
using UnityEngine.UI;

namespace AsSiyadah.Dialog
{
    /// <summary>
    /// Lapisan gaya tipis milik paket layar (peta kampanye dan dialog): palet papan gaya dan pembuat teks, bingkai, tombol, pembatas.
    /// Sementara, mudah diganti dengan fondasi <c>GayaFuturistik</c> milik paket HUD (semua pemanggil lewat kelas ini).
    /// </summary>
    public static class GayaLayar
    {
        public static readonly Color Navy = Hex(0x0A1128);
        public static readonly Color Grafit = Hex(0x141A26);
        public static readonly Color Slate = Hex(0x223042);
        public static readonly Color Cyan = Hex(0x00E5FF);
        public static readonly Color Amber = Hex(0xFF9F00);
        public static readonly Color Merah = Hex(0xFF2B44);
        public static readonly Color TeksUtama = Hex(0xE8F4F8);
        public static readonly Color TeksRedup = Hex(0x7F93A3);

        public static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);

        public enum Ragam { Utama, Cyan, Netral, Bahaya }

        public static RectTransform Anak(Transform induk, string nama)
        {
            var go = new GameObject(nama, typeof(RectTransform));
            go.transform.SetParent(induk, false);
            return (RectTransform)go.transform;
        }

        public static void Meregang(RectTransform rt, float kiri = 0f, float bawah = 0f, float kanan = 0f, float atas = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(kiri, bawah);
            rt.offsetMax = new Vector2(-kanan, -atas);
        }

        /// <summary>Teks tanpa garis tepi hitam (latar sudah gelap). Tidak menerima klik.</summary>
        public static Text Teks(RectTransform induk, string nama, int huruf, Color warna, TextAnchor rata = TextAnchor.UpperLeft, bool tebal = false)
        {
            var go = new GameObject(nama, typeof(RectTransform));
            go.transform.SetParent(induk, false);
            var t = go.AddComponent<Text>();
            t.font = UiBantu.FontBawaan;
            t.fontSize = huruf;
            t.color = warna;
            t.fontStyle = tebal ? FontStyle.Bold : FontStyle.Normal;
            t.alignment = rata;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static BingkaiSudut Bingkai(RectTransform induk, string nama)
        {
            var rt = Anak(induk, nama);
            Meregang(rt);
            return rt.gameObject.AddComponent<BingkaiSudut>();
        }

        /// <summary>Panel kartu utama: isi gelap, tepi cyan berpendar, braket sudut cyan.</summary>
        public static void GayaKartu(BingkaiSudut b)
        {
            b.Isi = PelukisUi.Alfa(Hex(0x0D1830), 0.94f);
            b.IsiBawah = PelukisUi.Alfa(Hex(0x080F20), 0.97f);
            b.Tepi = PelukisUi.Alfa(Cyan, 0.55f);
            b.TebalTepi = 1.5f;
            b.Pendar = 8f;
            b.AlfaPendar = 0.28f;
            b.Potong = 10f;
            b.Braket = Cyan;
            b.BraketPanjang = 26f;
            b.BraketTebal = 3f;
            b.BraketJarak = 0f;
            b.AksenAtasLebar = 0f;
            b.Segarkan();
        }

        /// <summary>Garis pembatas tipis cyan memudar di kedua ujung.</summary>
        public static Image Pembatas(RectTransform induk, string nama, float x0, float x1, float yDariAtas)
        {
            var rt = Anak(induk, nama);
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(0.5f, 1);
            rt.offsetMin = new Vector2(x0, -yDariAtas - 1.5f);
            rt.offsetMax = new Vector2(-x1, -yDariAtas);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = PelukisUi.Alfa(Cyan, 0.28f);
            img.raycastTarget = false;
            return img;
        }

        /// <summary>
        /// Tombol bergaya: bingkai bersudut yang berubah menurut keadaan (normal, sorot, tekan, mati) lewat <see cref="PenggayaTombol"/>.
        /// Ukuran dan letak diatur pemanggil lewat RectTransform yang dikembalikan di <c>Button.transform</c>.
        /// </summary>
        public static Button Tombol(RectTransform induk, string nama, string teks, int huruf, Ragam ragam)
        {
            var rt = Anak(induk, nama);
            var bingkai = rt.gameObject.AddComponent<BingkaiSudut>();
            bingkai.raycastTarget = true;   // area tombol menerima klik
            var tombol = rt.gameObject.AddComponent<Button>();
            tombol.targetGraphic = bingkai;
            tombol.transition = Selectable.Transition.None;
            tombol.navigation = new Navigation { mode = Navigation.Mode.None };
            var label = Teks(rt, "Teks", huruf, TeksUtama, TextAnchor.MiddleCenter, true);
            Meregang(label.rectTransform, 8f, 0f, 8f, 0f);
            label.text = teks;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            var gaya = rt.gameObject.AddComponent<PenggayaTombol>();
            gaya.Ragam = ragam;
            gaya.Terapkan();
            return tombol;
        }
    }
}
