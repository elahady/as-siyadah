using System.Collections.Generic;
using AsSiyadah.Inti;
using UnityEngine;
using UnityEngine.UI;

namespace AsSiyadah.Tempur
{
    /// <summary>
    /// Bar darah di atas unit dan bangunan yang terluka atau terpilih (padanan _gambar_bar di tempur.gd).
    /// uGUI sederhana: kolam elemen dipakai ulang, tanpa alokasi per bingkai. Tampilan indah urusan modul tampilan.
    /// </summary>
    public sealed class BarDarah : MonoBehaviour
    {
        private sealed class Bar
        {
            public RectTransform Akar;
            public RectTransform Isi;
            public Image GambarIsi;
        }

        private static readonly Color Latar = new Color(0f, 0f, 0f, 0.7f);
        private static readonly Color HijauKawan = new Color(0.3f, 0.9f, 0.3f);
        private static readonly Color MerahLawan = new Color(0.95f, 0.3f, 0.2f);

        private Dunia _dunia;
        private RectTransform _akarUi;
        private readonly List<Bar> _kolam = new List<Bar>();
        private int _dipakai;

        public void Pasang(Dunia dunia, RectTransform akarUi)
        {
            _dunia = dunia;
            _akarUi = akarUi;
            var rt = (RectTransform)transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private void LateUpdate()
        {
            if (_dunia == null || _dunia.Kamera == null || _dunia.Kamera.Kamera == null) return;
            var kamera = _dunia.Kamera.Kamera;
            float skala = _akarUi.lossyScale.x;
            if (skala <= 0f) return;
            _dipakai = 0;
            foreach (var u in _dunia.DaftarUnit) Gambar(u, kamera, skala, false);
            foreach (var b in _dunia.DaftarBangunan) Gambar(b, kamera, skala, true);
            for (int i = _dipakai; i < _kolam.Count; i++)
                if (_kolam[i].Akar.gameObject.activeSelf) _kolam[i].Akar.gameObject.SetActive(false);
        }

        private void Gambar(Entitas e, Camera kamera, float skala, bool bangunan)
        {
            if (e == null || !e.Hidup || (e.Hp >= e.HpMaks && !e.Terpilih)) return;
            float tinggi = 2f;
            if (bangunan) tinggi = e.Jenis == "menara" || e.Jenis == "balai_kota" ? 7f : 4f;
            var layar = kamera.WorldToScreenPoint(e.Posisi + new Vector3(0f, tinggi, 0f));
            if (layar.z < 0f) return;  // di belakang kamera
            float lebar = bangunan ? 70f : 30f;
            var bar = Ambil();
            // Piksel layar -> satuan kanvas. Elemen berjangkar kiri bawah, pivot kiri atas.
            float x = layar.x / skala - lebar * 0.5f;
            float y = layar.y / skala;
            bar.Akar.anchoredPosition = new Vector2(x - 1f, y + 1f);
            bar.Akar.sizeDelta = new Vector2(lebar + 2f, 6f);
            bar.Isi.sizeDelta = new Vector2(lebar * Mathf.Clamp01(e.Hp / e.HpMaks), 4f);
            bar.GambarIsi.color = e.Tim == _dunia.Pemain ? HijauKawan : MerahLawan;
        }

        private Bar Ambil()
        {
            if (_dipakai < _kolam.Count)
            {
                var b = _kolam[_dipakai++];
                if (!b.Akar.gameObject.activeSelf) b.Akar.gameObject.SetActive(true);
                return b;
            }
            var bar = new Bar();
            var go = new GameObject("Bar", typeof(RectTransform));
            bar.Akar = go.GetComponent<RectTransform>();
            bar.Akar.SetParent(transform, false);
            bar.Akar.anchorMin = bar.Akar.anchorMax = Vector2.zero;
            bar.Akar.pivot = new Vector2(0f, 1f);
            var latar = go.AddComponent<Image>();
            latar.color = Latar;
            latar.raycastTarget = false;
            var isi = new GameObject("Isi", typeof(RectTransform));
            bar.Isi = isi.GetComponent<RectTransform>();
            bar.Isi.SetParent(bar.Akar, false);
            bar.Isi.anchorMin = bar.Isi.anchorMax = new Vector2(0f, 1f);
            bar.Isi.pivot = new Vector2(0f, 1f);
            bar.Isi.anchoredPosition = new Vector2(1f, -1f);
            bar.GambarIsi = isi.AddComponent<Image>();
            bar.GambarIsi.raycastTarget = false;
            _kolam.Add(bar);
            _dipakai++;
            return bar;
        }

        /// <summary>Jumlah bar yang tampil bingkai terakhir (untuk uji).</summary>
        public int JumlahTampil => _dipakai;
    }
}
