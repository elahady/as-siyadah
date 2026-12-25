using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AsSiyadah.Dialog
{
    /// <summary>
    /// Mengatur rupa <see cref="BingkaiSudut"/> sebuah tombol menurut keadaan: normal, sorot, tekan, mati (mengikuti <c>Button.interactable</c>).
    /// Gaya menurut papan gaya referensi: normal = isi gelap bertepi redup, sorot = tepi menyala dan braket, tekan = isi terang.
    /// </summary>
    public sealed class PenggayaTombol : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public GayaLayar.Ragam Ragam = GayaLayar.Ragam.Netral;

        private bool _sorot, _tekan;
        private bool? _aktifTerakhir;
        private BingkaiSudut _bingkai;
        private Button _tombol;
        private Text _teks;

        private void Awake() => Ambil();

        private void Ambil()
        {
            if (_bingkai == null) _bingkai = GetComponent<BingkaiSudut>();
            if (_tombol == null) _tombol = GetComponent<Button>();
            if (_teks == null) _teks = GetComponentInChildren<Text>();
        }

        private void Update()
        {
            Ambil();
            if (_tombol != null && _aktifTerakhir != _tombol.interactable) Terapkan();
        }

        public void OnPointerEnter(PointerEventData e) { _sorot = true; Terapkan(); }
        public void OnPointerExit(PointerEventData e) { _sorot = false; _tekan = false; Terapkan(); }
        public void OnPointerDown(PointerEventData e) { _tekan = true; Terapkan(); }
        public void OnPointerUp(PointerEventData e) { _tekan = false; Terapkan(); }

        public void Terapkan()
        {
            Ambil();
            if (_bingkai == null) return;
            bool aktif = _tombol == null || _tombol.interactable;
            _aktifTerakhir = aktif;
            bool sorot = aktif && _sorot, tekan = aktif && _tekan;

            Color dasar, terang, tepi, teks;
            switch (Ragam)
            {
                case GayaLayar.Ragam.Utama:
                    dasar = GayaLayar.Hex(0xC97800); terang = GayaLayar.Hex(0xFFB62E); tepi = GayaLayar.Hex(0xFFC24A); teks = GayaLayar.Hex(0x1A1000);
                    break;
                case GayaLayar.Ragam.Cyan:
                    dasar = GayaLayar.Hex(0x0A3B4A); terang = GayaLayar.Hex(0x15788E); tepi = GayaLayar.Cyan; teks = GayaLayar.Cyan;
                    break;
                case GayaLayar.Ragam.Bahaya:
                    dasar = GayaLayar.Hex(0x3A0F18); terang = GayaLayar.Hex(0x7A1C2C); tepi = GayaLayar.Merah; teks = GayaLayar.Hex(0xFF6B7D);
                    break;
                default:
                    dasar = GayaLayar.Hex(0x1B2433); terang = GayaLayar.Hex(0x2E4057); tepi = GayaLayar.Hex(0x4A607A); teks = GayaLayar.TeksUtama;
                    break;
            }
            if (!aktif)
            {
                dasar = GayaLayar.Hex(0x161C27); terang = dasar; tepi = GayaLayar.Hex(0x2C3848); teks = GayaLayar.Hex(0x5C6B7A);
            }
            var isi = tekan ? terang : sorot ? Color.Lerp(dasar, terang, 0.55f) : dasar;
            if (Ragam == GayaLayar.Ragam.Utama && aktif && !tekan && !sorot) isi = Color.Lerp(dasar, terang, 0.7f);
            _bingkai.Isi = isi;
            _bingkai.IsiBawah = Color.Lerp(isi, Color.black, aktif ? 0.28f : 0.1f);
            _bingkai.Tepi = tepi;
            _bingkai.TebalTepi = sorot || tekan ? 2.5f : 1.6f;
            _bingkai.Potong = 9f;
            _bingkai.Pendar = aktif ? (sorot || tekan ? 9f : (Ragam == GayaLayar.Ragam.Utama ? 8f : 4f)) : 0f;
            _bingkai.AlfaPendar = sorot || tekan ? 0.55f : 0.3f;
            _bingkai.BraketPanjang = sorot || tekan ? 14f : 0f;
            _bingkai.BraketTebal = 2f;
            _bingkai.BraketJarak = 3f;
            _bingkai.Braket = Ragam == GayaLayar.Ragam.Utama ? Color.white : tepi;
            _bingkai.AksenAtasLebar = 0f;
            _bingkai.Segarkan();
            if (_teks != null) _teks.color = teks;
        }
    }
}
