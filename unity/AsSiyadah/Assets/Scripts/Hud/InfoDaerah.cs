using AsSiyadah.Inti;
using UnityEngine;
using UnityEngine.UI;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Label kecil nama daerah di bawah titik yang dilihat kamera (<c>Medan.DaerahDi</c> dari rig = titik tengah pandangan), lengkap dengan
    /// status: "milikmu", "lawan tingkat N", atau "terkunci (n/36)" untuk bos yang masih disegel. Diletakkan tepat di atas area minimap
    /// (anak RectTransform-nya, jadi ikut bila minimap dipindah dan tidak bentrok dengan bilah atas maupun tombol bawah).
    /// Diperbarui 4 kali per detik; teks hanya dibuat ulang bila daerah atau statusnya berubah (tanpa alokasi saat tetap).
    /// </summary>
    public sealed class InfoDaerah : MonoBehaviour
    {
        public const float Jeda = 0.25f;

        private static readonly Color WarnaMilik = new Color(0.62f, 0.8f, 1f);
        private static readonly Color WarnaLawan = new Color(1f, 0.62f, 0.58f);
        private static readonly Color WarnaTerkunci = new Color(0.8f, 0.8f, 0.84f);
        private static readonly Color WarnaLaut = new Color(0.75f, 0.85f, 0.95f);

        public Dunia Dunia { get; private set; }
        public KameraRts Kamera { get; private set; }
        public Text Teks { get; private set; }
        /// <summary>Kunci daerah yang sedang ditampilkan ("" = laut/luar peta).</summary>
        public string KunciSaatIni { get; private set; } = "";

        private float _sisa;
        private string _kunciTeks = null;
        private int _statusTeks = -1;

        /// <summary>Buat label sebagai anak <paramref name="minimap"/>, menempel di atas tepi atasnya, rata kanan.</summary>
        public static InfoDaerah Pasang(RectTransform minimap, Dunia dunia, KameraRts kamera)
        {
            var teks = UiBantu.Label(minimap, "InfoDaerah", 16);
            teks.alignment = TextAnchor.LowerRight;
            teks.horizontalOverflow = HorizontalWrapMode.Overflow;
            teks.verticalOverflow = VerticalWrapMode.Overflow;
            teks.raycastTarget = false;
            var rt = teks.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(1, 1);
            rt.pivot = new Vector2(1, 0);
            rt.anchoredPosition = new Vector2(0, 4 + Hud.LapikBingkaiMinimap);   // di atas bingkai bergaya
            rt.sizeDelta = new Vector2(360, 24);
            var info = teks.gameObject.AddComponent<InfoDaerah>();
            info.Dunia = dunia;
            info.Kamera = kamera;
            info.Teks = teks;
            info.Segarkan();
            return info;
        }

        private void Update()
        {
            _sisa -= Time.unscaledDeltaTime;
            if (_sisa > 0f) return;
            _sisa = Jeda;
            Segarkan();
        }

        /// <summary>Baca daerah di bawah titik tengah pandangan dan perbarui label. Publik agar uji bisa memaksa satu langkah.</summary>
        public void Segarkan()
        {
            if (Kamera == null || Teks == null) return;
            string kunci = Medan.DaerahDi(Kamera.transform.position);
            KunciSaatIni = kunci;
            var wilayah = Dunia != null ? Dunia.Wilayah : null;
            int status;   // 0 laut, 1 milik, 2 lawan, 3 terkunci; dikodekan bersama tingkat/kemajuan supaya teks dibuat ulang hanya bila berubah
            int rinci = 0;
            if (kunci.Length == 0) status = 0;
            else if (wilayah != null ? wilayah.Milik(kunci) : Sesi.Dikuasai.Contains(kunci)) status = 1;
            else if (wilayah != null && wilayah.Terkunci(kunci))
            {
                status = 3;
                wilayah.KemajuanSegel(out rinci, out _);
            }
            else
            {
                status = 2;
                rinci = Data.Daerah.CobaAmbil(kunci, out var d) ? d.Tingkat : 0;
            }
            int kode = status * 1000 + rinci;
            if (kode == _statusTeks && kunci == _kunciTeks) return;
            _statusTeks = kode;
            _kunciTeks = kunci;
            Teks.text = Susun(kunci, status, rinci, wilayah);
            Teks.color = status == 1 ? WarnaMilik : status == 2 ? WarnaLawan : status == 3 ? WarnaTerkunci : WarnaLaut;
        }

        private static string Susun(string kunci, int status, int rinci, Wilayah wilayah)
        {
            if (status == 0) return "Laut";
            string nama = Data.Daerah.CobaAmbil(kunci, out var d) && !string.IsNullOrEmpty(d.Nama) ? d.Nama : kunci;
            switch (status)
            {
                case 1: return nama + " (milikmu)";
                case 3:
                    int total = 0;
                    if (wilayah != null) wilayah.KemajuanSegel(out _, out total);
                    return nama + " (terkunci " + rinci + "/" + total + ")";
                default: return nama + " (lawan tingkat " + rinci + ")";
            }
        }
    }
}
