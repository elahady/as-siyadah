using System;
using System.Collections.Generic;
using AsSiyadah.Kontrak;
using UnityEngine;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Model unit dari Blender (prefab). Bila ada <c>Resources/Unit/&lt;Jenis&gt;.prefab</c>, modul tampilan memasangnya
    /// menggantikan <c>ModelUnit</c> prosedural untuk jenis itu (padanan model_glb.gd).
    /// Kontrak prefab: menghadap +Z, kaki di y = 0; komponen yang mengimplementasi <see cref="IWarnaTim"/> mewarnai bagian tim;
    /// komponen yang mengimplementasi <see cref="IAnimasiWujud"/> menggerakkan: <c>SetLaju</c> tiap bingkai,
    /// <c>Serang(lama)</c> saat serangan baru, <c>Mati()</c> pada bangkai.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ModelPrefab
    {
        private static Func<string, GameObject> _pemuat = Muat;
        private static readonly Dictionary<string, GameObject> _cache = new Dictionary<string, GameObject>();

        /// <summary>
        /// Pemuat prefab menurut jenis (bawaan: <c>Resources.Load&lt;GameObject&gt;("Unit/" + jenis)</c>). Uji boleh mengganti
        /// dengan prefab tiruan di memori; mengganti membersihkan cache.
        /// </summary>
        public static Func<string, GameObject> Pemuat
        {
            get => _pemuat;
            set
            {
                _pemuat = value ?? Muat;
                _cache.Clear();
            }
        }

        private static GameObject Muat(string jenis)
        {
            var p = Resources.Load<GameObject>("Unit/" + jenis);
            return p != null ? p : Resources.Load<GameObject>("Unit/" + PascalCase(jenis));   // berkas: Prajurit.prefab; jenis: "prajurit"
        }

        /// <summary>"gajah_mada" menjadi "GajahMada" (nama berkas prefab Blender memakai PascalCase).</summary>
        public static string PascalCase(string jenis)
        {
            var sb = new System.Text.StringBuilder(jenis.Length);
            bool besar = true;
            foreach (char c in jenis)
            {
                if (c == '_') { besar = true; continue; }
                sb.Append(besar ? char.ToUpperInvariant(c) : c);
                besar = false;
            }
            return sb.ToString();
        }

        /// <summary>Prefab untuk jenis itu atau null (hasil, termasuk "tidak ada", disimpan supaya tidak mencari berulang).</summary>
        public static GameObject Cari(string jenis)
        {
            if (string.IsNullOrEmpty(jenis)) return null;
            if (!_cache.TryGetValue(jenis, out var p))
            {
                p = _pemuat(jenis);
                _cache[jenis] = p;
            }
            return p;
        }

        public static bool Ada(string jenis) => Cari(jenis) != null;

        /// <summary>Tinggi model manusia dari Blender pada skala 1 (kontrak: 1,80 m, kaki di y = 0).</summary>
        public const float TinggiManusia = 1.8f;

        /// <summary>Jarak papan nama di atas puncak kepala.</summary>
        public const float JarakNamaDiAtasKepala = 0.4f;

        /// <summary>Tinggi papan nama model prosedural pahlawan (puncak peci ±2,12 m pada skala 1,22).</summary>
        public const float TinggiNamaProsedural = 2.6f;

        /// <summary>
        /// Tinggi (dari kaki unit) tempat papan nama melayang untuk jenis ini: model Blender = tinggi kepala
        /// (<see cref="TinggiManusia"/> kali skala jenis dari <c>ModelUnit</c>) ditambah <see cref="JarakNamaDiAtasKepala"/>;
        /// tanpa prefab dipakai tinggi model prosedural.
        /// </summary>
        public static float TinggiPapanNama(string jenis)
        {
            if (!Ada(jenis)) return TinggiNamaProsedural;
            return TinggiManusia * AsSiyadah.Model.ModelUnit.SkalaJenis(jenis) + JarakNamaDiAtasKepala;
        }

        /// <summary>Bersihkan cache (mis. setelah memasang prefab baru saat jalan).</summary>
        public static void Lupakan() => _cache.Clear();

        /// <summary>
        /// Instans baru model bernama "Wujud", sudah diwarnai lewat semua <see cref="IWarnaTim"/>. Induk diatur pemanggil.
        /// Null bila jenis itu tidak punya prefab.
        /// </summary>
        public static GameObject Buat(string jenis, Color warna)
        {
            var prefab = Cari(jenis);
            if (prefab == null) return null;
            var go = UnityEngine.Object.Instantiate(prefab);
            go.name = "Wujud";
            go.SetActive(true);
            var warnaTim = go.GetComponentsInChildren<IWarnaTim>(true);
            for (int i = 0; i < warnaTim.Length; i++) warnaTim[i].Atur(warna);
            return go;
        }

        /// <summary>Pengendali animasi pertama pada instans (atau null bila prefab tak punya).</summary>
        public static IAnimasiWujud Animasi(GameObject wujud)
        {
            var semua = wujud.GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < semua.Length; i++)
                if (semua[i] is IAnimasiWujud a) return a;
            return null;
        }
    }
}
