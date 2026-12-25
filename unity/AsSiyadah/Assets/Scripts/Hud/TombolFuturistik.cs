using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Keadaan tombol bergaya (normal, sorot, ditekan, mati) dan warna teksnya. Gambar tombol ditukar oleh <c>Button</c> (SpriteSwap);
    /// komponen ini hanya melacak penunjuk dan mewarnai teks utama (anak Text pertama). Waktu tak berskala tidak diperlukan (tanpa animasi).
    /// Juga penanda bahwa sebuah Button sudah digayai (<see cref="GayaFuturistik.TerapkanTombol"/>).
    /// </summary>
    public sealed class TombolFuturistik : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public GayaFuturistik.JenisTombol Jenis = GayaFuturistik.JenisTombol.Grafit;
        /// <summary>Bila false, warna teks tidak diatur komponen ini (tombol berisi banyak teks sendiri-sendiri, mis. kartu bangun).</summary>
        public bool WarnaiTeks = true;

        private Button _tombol;
        private Text _teks;
        private bool _atas, _tekan;

        public void OnPointerEnter(PointerEventData e) => _atas = true;
        public void OnPointerExit(PointerEventData e) { _atas = false; _tekan = false; }
        public void OnPointerDown(PointerEventData e) => _tekan = true;
        public void OnPointerUp(PointerEventData e) => _tekan = false;
        private void OnDisable() { _atas = false; _tekan = false; }

        /// <summary>Keadaan tampilan sekarang.</summary>
        public GayaFuturistik.Keadaan Saat
        {
            get
            {
                if (_tombol == null) _tombol = GetComponent<Button>();
                if (_tombol != null && !_tombol.interactable) return GayaFuturistik.Keadaan.Mati;
                if (_tekan && _atas) return GayaFuturistik.Keadaan.Tekan;
                return _atas ? GayaFuturistik.Keadaan.Sorot : GayaFuturistik.Keadaan.Normal;
            }
        }

        /// <summary>Warna teks untuk jenis dan keadaan tombol.</summary>
        public static Color WarnaTeksUntuk(GayaFuturistik.JenisTombol jenis, GayaFuturistik.Keadaan k)
        {
            switch (k)
            {
                case GayaFuturistik.Keadaan.Mati: return GayaFuturistik.Redup;
                case GayaFuturistik.Keadaan.Tekan: return GayaFuturistik.Navy;
                case GayaFuturistik.Keadaan.Sorot: return Color.white;
            }
            switch (jenis)
            {
                case GayaFuturistik.JenisTombol.Utama: return new Color(0.55f, 0.96f, 1f);
                case GayaFuturistik.JenisTombol.Bahaya: return new Color(1f, 0.50f, 0.56f);
                default: return GayaFuturistik.Teks;
            }
        }

        private void LateUpdate()
        {
            if (!WarnaiTeks) return;
            if (_teks == null) _teks = GetComponentInChildren<Text>(true);
            if (_teks == null) return;
            _teks.color = WarnaTeksUntuk(Jenis, Saat);
        }
    }
}
