using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Bantuan membuat UI uGUI dari kode. Kanvas: Screen Space Overlay, CanvasScaler ScaleWithScreenSize 1600x900 mode Expand.
    /// Mode Expand mempertahankan skala = min(lebar/1600, tinggi/900) dan MEMPERLUAS kanvas pada sumbu lainnya, sehingga layar
    /// ultra lebar mendapat kanvas lebih lebar (elemen berjangkar tepi tidak terpotong), padanan stretch "expand" Godot.
    /// </summary>
    public static class UiBantu
    {
        public const float LebarAcuan = 1600f;
        public const float TinggiAcuan = 900f;

        private static Font _font;

        /// <summary>Huruf bawaan Unity (dipakai untuk uGUI Text).</summary>
        public static Font FontBawaan
        {
            get
            {
                if (_font == null) _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _font;
            }
        }

        /// <summary>Skala kanvas terhadap piksel layar (satuan kanvas * skala = piksel).</summary>
        public static float SkalaKanvas => Mathf.Min(Screen.width / LebarAcuan, Screen.height / TinggiAcuan);

        /// <summary>Buat Canvas + EventSystem (bila belum ada) dan kembalikan akar UI (RectTransform meregang penuh).</summary>
        public static RectTransform BuatKanvas(Transform induk, out Canvas kanvas)
        {
            var go = new GameObject("UI");
            go.transform.SetParent(induk, false);
            kanvas = go.AddComponent<Canvas>();
            kanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            kanvas.sortingOrder = 0;
            var skala = go.AddComponent<CanvasScaler>();
            skala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            skala.referenceResolution = new Vector2(LebarAcuan, TinggiAcuan);
            skala.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            go.AddComponent<GraphicRaycaster>();

            var akar = new GameObject("Akar", typeof(RectTransform)).GetComponent<RectTransform>();
            akar.SetParent(go.transform, false);
            akar.anchorMin = Vector2.zero;
            akar.anchorMax = Vector2.one;
            akar.pivot = Vector2.zero;
            akar.offsetMin = Vector2.zero;
            akar.offsetMax = Vector2.zero;
            PastikanEventSystem();
            return akar;
        }

        public static void PastikanEventSystem()
        {
            if (EventSystem.current != null || Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            var modul = go.AddComponent<InputSystemUIInputModule>();
            modul.AssignDefaultActions();
        }

        /// <summary>true bila penunjuk mouse berada di atas elemen UI yang menerima klik (Graphic dengan raycastTarget).</summary>
        public static bool PenunjukDiAtasUi()
        {
            var es = EventSystem.current;
            return es != null && es.IsPointerOverGameObject();
        }

        /// <summary>Label dengan garis tepi hitam (padanan outline_size 6). Tidak menerima klik.</summary>
        public static Text Label(RectTransform induk, string nama, int ukuranHuruf = 18)
        {
            var go = new GameObject(nama, typeof(RectTransform));
            go.transform.SetParent(induk, false);
            var t = go.AddComponent<Text>();
            t.font = FontBawaan;
            t.fontSize = ukuranHuruf;
            t.color = Color.white;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var garis = go.AddComponent<Outline>();
            garis.effectColor = Color.black;
            garis.effectDistance = new Vector2(1.5f, -1.5f);
            return t;
        }

        /// <summary>Atur jangkar dan posisi sebuah RectTransform (kiri atas = (0,1) dst.).</summary>
        public static void Jangkar(RectTransform rt, Vector2 jangkarMin, Vector2 jangkarMaks, Vector2 pivot, Vector2 posisi, Vector2 ukuran)
        {
            rt.anchorMin = jangkarMin;
            rt.anchorMax = jangkarMaks;
            rt.pivot = pivot;
            rt.anchoredPosition = posisi;
            rt.sizeDelta = ukuran;
        }
    }
}
