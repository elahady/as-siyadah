using AsSiyadah.Dialog;
using UnityEngine;
using UnityEngine.UI;

namespace AsSiyadah.Kampanye
{
    /// <summary>
    /// Latar layar kampanye: navy gelap dengan grid halus (garis tebal tiap empat petak), bingkai tipis dengan braket di empat pojok
    /// dan beberapa tanda silang. Meregang penuh, tidak menerima klik; kanvas ultra lebar hanya memperbanyak petak grid.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class LatarKampanye : MaskableGraphic
    {
        public const float Petak = 48f;

        protected override void Awake()
        {
            if (GetComponent<CanvasRenderer>() == null) gameObject.AddComponent<CanvasRenderer>();
            base.Awake();
            raycastTarget = false;
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = rectTransform.rect;
            if (r.width <= 1f || r.height <= 1f) return;
            var atas = new Color(0.047f, 0.082f, 0.17f, 1f);
            var bawah = new Color(0.03f, 0.05f, 0.11f, 1f);
            int k = vh.currentVertCount;
            vh.AddVert(new Vector3(r.xMin, r.yMin), bawah, Vector2.zero);
            vh.AddVert(new Vector3(r.xMin, r.yMax), atas, Vector2.zero);
            vh.AddVert(new Vector3(r.xMax, r.yMax), atas, Vector2.zero);
            vh.AddVert(new Vector3(r.xMax, r.yMin), bawah, Vector2.zero);
            vh.AddTriangle(k, k + 1, k + 2);
            vh.AddTriangle(k, k + 2, k + 3);

            var halus = new Color(0.18f, 0.84f, 0.91f, 0.045f);
            var tebal = new Color(0.18f, 0.84f, 0.91f, 0.085f);
            int nx = 0;
            for (float x = r.xMin; x <= r.xMax + 0.1f; x += Petak, nx++)
                PelukisUi.Garis(vh, new Vector2(x, r.yMin), new Vector2(x, r.yMax), nx % 4 == 0 ? 1.3f : 1f, nx % 4 == 0 ? tebal : halus);
            int ny = 0;
            for (float y = r.yMin; y <= r.yMax + 0.1f; y += Petak, ny++)
                PelukisUi.Garis(vh, new Vector2(r.xMin, y), new Vector2(r.xMax, y), ny % 4 == 0 ? 1.3f : 1f, ny % 4 == 0 ? tebal : halus);

            // Bingkai layar: garis tipis dan braket sudut.
            var bingkai = new Rect(r.xMin + 18f, r.yMin + 18f, r.width - 36f, r.height - 36f);
            var garis = new Color(0.18f, 0.84f, 0.91f, 0.16f);
            PelukisUi.Pita(vh, new[]
            {
                new Vector2(bingkai.xMin, bingkai.yMin), new Vector2(bingkai.xMin, bingkai.yMax),
                new Vector2(bingkai.xMax, bingkai.yMax), new Vector2(bingkai.xMax, bingkai.yMin),
            }, true, 1.2f, garis, garis);
            PelukisUi.BraketSudut(vh, bingkai, 34f, 3f, new Color(0.18f, 0.84f, 0.91f, 0.55f));

            // Tanda silang kecil sebagai hiasan (tetap di tempat relatif terhadap tepi).
            var silang = new Color(0.18f, 0.84f, 0.91f, 0.35f);
            foreach (var p in new[]
            {
                new Vector2(r.xMax - 36f, r.yMax - 36f), new Vector2(r.xMin + 36f, r.yMin + 36f),
                new Vector2(r.xMin + r.width * 0.55f, r.yMax - 26f), new Vector2(r.xMin + 36f, r.center.y),
            })
            {
                PelukisUi.Garis(vh, p + new Vector2(-6f, 0f), p + new Vector2(6f, 0f), 1.2f, silang);
                PelukisUi.Garis(vh, p + new Vector2(0f, -6f), p + new Vector2(0f, 6f), 1.2f, silang);
            }
        }
    }
}
