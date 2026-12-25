using UnityEngine;
using UnityEngine.UI;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Layar muat sederhana medan Jatim: latar gelap penuh, judul, keterangan tahap, bilah kemajuan dan persen. Kanvas sendiri
    /// (urutan tampil tertinggi) di atas HUD, menelan klik selama memuat. Bukan MonoBehaviour: dibuat dan ditutup oleh <see cref="Utama"/>.
    /// </summary>
    public sealed class LayarMuat
    {
        private const float LebarBilah = 640f, TinggiBilah = 10f;
        private static readonly Color WarnaLatar = new Color(0.03f, 0.05f, 0.08f, 1f);
        private static readonly Color WarnaBilahLatar = new Color(1f, 1f, 1f, 0.12f);
        private static readonly Color WarnaBilah = new Color(0.35f, 0.85f, 1f, 1f);

        private readonly GameObject _akar;
        private readonly Text _tahap;
        private readonly Text _persen;
        private readonly RectTransform _isi;

        public bool Terbuka => _akar != null && _akar.activeSelf;

        /// <summary>Kemajuan yang terakhir ditampilkan (0..1).</summary>
        public float Kemajuan { get; private set; }

        private LayarMuat(GameObject akar, Text tahap, Text persen, RectTransform isi)
        {
            _akar = akar; _tahap = tahap; _persen = persen; _isi = isi;
        }

        public static LayarMuat Buat(Transform induk, string judul = "AS-SIYADAH", string tahap = "Memuat Jawa Timur")
        {
            var go = new GameObject("LayarMuat");
            go.transform.SetParent(induk, false);
            var kanvas = go.AddComponent<Canvas>();
            kanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            kanvas.sortingOrder = 5000;
            var skala = go.AddComponent<CanvasScaler>();
            skala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            skala.referenceResolution = new Vector2(UiBantu.LebarAcuan, UiBantu.TinggiAcuan);
            skala.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();

            var latar = Kotak(go.transform, "Latar", WarnaLatar);
            Regang(latar);
            latar.GetComponent<Image>().raycastTarget = true;

            var tengah = new GameObject("Isi", typeof(RectTransform)).GetComponent<RectTransform>();
            tengah.SetParent(go.transform, false);
            UiBantu.Jangkar(tengah, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(LebarBilah, 200f));

            var tJudul = UiBantu.Label(tengah, "Judul", 64);
            tJudul.text = judul;
            tJudul.alignment = TextAnchor.MiddleCenter;
            UiBantu.Jangkar(tJudul.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(LebarBilah, 90f));

            var tTahap = UiBantu.Label(tengah, "Tahap", 22);
            tTahap.text = tahap;
            tTahap.alignment = TextAnchor.MiddleCenter;
            tTahap.color = new Color(0.8f, 0.9f, 1f, 0.9f);
            UiBantu.Jangkar(tTahap.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(LebarBilah, 30f));

            var bilahLatar = Kotak(tengah, "BilahLatar", WarnaBilahLatar);
            UiBantu.Jangkar(bilahLatar, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(LebarBilah, TinggiBilah));
            var isi = Kotak(bilahLatar, "Isi", WarnaBilah);
            isi.anchorMin = Vector2.zero; isi.anchorMax = new Vector2(0f, 1f);
            isi.pivot = new Vector2(0f, 0.5f);
            isi.offsetMin = Vector2.zero; isi.offsetMax = Vector2.zero;
            isi.sizeDelta = new Vector2(0f, 0f);

            var tPersen = UiBantu.Label(tengah, "Persen", 18);
            tPersen.alignment = TextAnchor.MiddleCenter;
            tPersen.color = new Color(1f, 1f, 1f, 0.7f);
            UiBantu.Jangkar(tPersen.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(200f, 24f));

            var layar = new LayarMuat(go, tTahap, tPersen, isi);
            layar.Atur(0f, tahap);
            return layar;
        }

        private static RectTransform Kotak(Transform induk, string nama, Color warna)
        {
            var go = new GameObject(nama, typeof(RectTransform));
            go.transform.SetParent(induk, false);
            var gambar = go.AddComponent<Image>();
            gambar.color = warna;
            gambar.raycastTarget = false;
            return go.GetComponent<RectTransform>();
        }

        private static void Regang(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        /// <summary>Atur kemajuan (0..1) dan, bila diberikan, keterangan tahap.</summary>
        public void Atur(float kemajuan, string tahap = null)
        {
            Kemajuan = Mathf.Clamp01(kemajuan);
            if (_isi != null) _isi.sizeDelta = new Vector2(LebarBilah * Kemajuan, 0f);
            if (_persen != null) _persen.text = Mathf.RoundToInt(Kemajuan * 100f) + "%";
            if (tahap != null && _tahap != null) _tahap.text = tahap;
        }

        public void Tutup()
        {
            if (_akar != null) Object.Destroy(_akar);
        }
    }
}
