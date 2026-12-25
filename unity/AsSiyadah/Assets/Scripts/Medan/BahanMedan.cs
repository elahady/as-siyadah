using AsSiyadah.Model;
using UnityEngine;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Bahan tampilan medan Jatim (paket G): tanah, laut, dan garis batas. Dibuat sekali dari shader <c>Resources/AsSiyadah/*</c>
    /// (tanpa mengubah daftar shader terlampir proyek) dan dibagi semua <see cref="Peta"/>; dibuat ulang bila dihancurkan Unity.
    /// Bila shader tidak ditemukan, tanah/laut memakai bahan model biasa (tetap berwarna per titik) dan garis tidak digambar.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class BahanMedan
    {
        public const string ShaderTanah = "AsSiyadah/TanahJatim";
        public const string ShaderLaut = "AsSiyadah/LautJatim";
        public const string ShaderGaris = "AsSiyadah/GarisWilayah";

        private static Material _tanah, _laut, _garis;

        private static Material Buat(string namaShader, string nama)
        {
            var sh = Shader.Find(namaShader);
            if (sh == null) return null;
            return new Material(sh) { name = nama, hideFlags = HideFlags.DontUnloadUnusedAsset };
        }

        private static void PasangPantai(Material m)
        {
            m.SetTexture("_PetaPantai", JarakPantai.Tekstur);
            m.SetFloat("_KodePantai", JarakPantai.TeksturCadangan ? 1f : 0f);
        }

        /// <summary>Bahan tanah (satu bahan, tint kepemilikan lewat <c>_Milik</c> per renderer). Cadangan: bahan model biasa.</summary>
        public static Material Tanah
        {
            get
            {
                if (_tanah == null)
                {
                    _tanah = Buat(ShaderTanah, "TanahJatim");
                    if (_tanah == null) return Rakit.Bahan(Rakit.Biasa);
                    PasangPantai(_tanah);
                    _tanah.SetColor("_WarnaMilik", WarnaMilikPemain);
                }
                return _tanah;
            }
        }

        public static Material Laut
        {
            get
            {
                if (_laut == null)
                {
                    _laut = Buat(ShaderLaut, "LautJatim");
                    if (_laut == null) return Rakit.Bahan(Rakit.Biasa);
                    PasangPantai(_laut);
                }
                return _laut;
            }
        }

        /// <summary>Bahan pita garis batas; null bila shader tidak ada.</summary>
        public static Material Garis
        {
            get
            {
                if (_garis == null)
                {
                    _garis = Buat(ShaderGaris, "GarisWilayah");
                    if (_garis != null) PasangPantai(_garis);
                }
                return _garis;
            }
        }

        /// <summary>Biru milik pemain (sama dengan minimap Jatim, supaya peta dan dunia sepakat).</summary>
        public static readonly Color WarnaMilikPemain = new Color32(58, 120, 235, 255);
        public static readonly Color WarnaDaerahLawanTerang = new Color32(176, 46, 42, 255);   // tingkat 1
        public static readonly Color WarnaDaerahLawanGelap = new Color32(96, 14, 24, 255);     // tingkat 7
        public static readonly Color WarnaDaerahSegel = new Color32(92, 94, 104, 255);

        /// <summary>Warna daerah bukan milik pemain menurut tingkat (1..7): merah terang ke merah gelap, seperti minimap.</summary>
        public static Color WarnaLawan(int tingkat) => Color.Lerp(WarnaDaerahLawanTerang, WarnaDaerahLawanGelap, Mathf.Clamp01((tingkat - 1) / 6f));

        /// <summary>Lepas bahan runtime (dipakai uji agar tidak tersisa antar-uji).</summary>
        public static void Lepas()
        {
            foreach (var m in new[] { _tanah, _laut, _garis })
                if (m != null) Object.Destroy(m);
            _tanah = _laut = _garis = null;
        }
    }
}
