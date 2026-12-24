using System.Collections.Generic;
using AsSiyadah.Kontrak;
using UnityEngine;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Mewarnai HANYA slot material bernama "WARNA_TIM" pada model (padanan model_glb.gd di Godot,
    /// yang mengganti material itu lewat surface override). Memakai MaterialPropertyBlock per slot,
    /// jadi material aset tidak pernah diubah dan tidak ada salinan material per unit.
    /// Pakai: <c>GetComponent&lt;WarnaTim&gt;().Atur(tim.Warna)</c>.
    /// </summary>
    [DisallowMultipleComponent]
    public class WarnaTim : MonoBehaviour, IWarnaTim
    {
        /// <summary>Awalan nama material yang dianggap slot warna tim (Unity menambah " (Instance)" bila material dikloning).</summary>
        public const string NamaMaterialTim = "WARNA_TIM";

        static readonly int IdBaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int IdColor = Shader.PropertyToID("_Color");

        struct Slot
        {
            public Renderer renderer;
            public int indeks;
        }

        [SerializeField] Color warna = new Color(0.80f, 0.10f, 0.10f, 1f);

        readonly List<Slot> slot = new List<Slot>();
        MaterialPropertyBlock blok;
        bool siap;

        /// <summary>Warna tim saat ini.</summary>
        public Color Warna => warna;

        /// <summary>Jumlah slot WARNA_TIM yang ditemukan (0 bila model belum punya slot itu).</summary>
        public int JumlahSlot
        {
            get { Cari(); return slot.Count; }
        }

        void Awake()
        {
            Cari();
            Terapkan();
        }

        /// <summary>Ganti warna tim dan terapkan ke semua slot WARNA_TIM.</summary>
        public void Atur(Color baru)
        {
            warna = baru;
            Cari();
            Terapkan();
        }

        void Cari()
        {
            if (siap) return;
            siap = true;
            slot.Clear();
            var daftar = GetComponentsInChildren<Renderer>(true);
            var bahan = new List<Material>(4);
            foreach (var r in daftar)
            {
                r.GetSharedMaterials(bahan);
                for (int i = 0; i < bahan.Count; i++)
                {
                    var m = bahan[i];
                    if (m != null && m.name.StartsWith(NamaMaterialTim))
                        slot.Add(new Slot { renderer = r, indeks = i });
                }
            }
            if (blok == null) blok = new MaterialPropertyBlock();
        }

        void Terapkan()
        {
            if (blok == null) return;
            foreach (var s in slot)
            {
                if (s.renderer == null) continue;
                s.renderer.GetPropertyBlock(blok, s.indeks);
                blok.SetColor(IdBaseColor, warna);   // URP Lit
                blok.SetColor(IdColor, warna);       // cadangan untuk shader bawaan lama
                s.renderer.SetPropertyBlock(blok, s.indeks);
            }
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            // Pratinjau di Editor saat warna diubah di Inspector.
            if (!Application.isPlaying) return;
            siap = false;
            Cari();
            Terapkan();
        }
#endif
    }
}
