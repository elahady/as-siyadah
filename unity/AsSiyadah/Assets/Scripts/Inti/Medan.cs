using AsSiyadah.Kampanye;
using UnityEngine;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Medan Jawa Timur asli: konversi antara koordinat peta (<see cref="GeometriPeta"/>: 2000 x 1103,3, x ke kanan, y ke bawah)
    /// dan koordinat dunia (1 satuan peta = 1 meter; utara = +Z, timur = +X). Statis murni (tanpa objek adegan), bisa diuji EditMode.
    /// <c>dunia.x = peta.x - 1000</c>, <c>dunia.z = 551,65 - peta.y</c>, <c>dunia.y = 0</c>.
    /// </summary>
    public static class Medan
    {
        public const float Lebar = 2000f, Tinggi = 1103.3f;
        /// <summary>Pergeseran asal: x peta - <see cref="GeserX"/> = x dunia; <see cref="GeserZ"/> - y peta = z dunia.</summary>
        public const float GeserX = 1000f, GeserZ = 551.65f;

        /// <summary>Titik peta (x, y ke bawah) ke titik dunia di tanah (y = 0).</summary>
        public static Vector3 DariPeta(Vector2 p) => new Vector3(p.x - GeserX, 0f, GeserZ - p.y);

        /// <summary>Titik dunia ke titik peta (kebalikan <see cref="DariPeta"/>; y dunia diabaikan).</summary>
        public static Vector2 KePeta(Vector3 w) => new Vector2(w.x + GeserX, GeserZ - w.z);

        /// <summary>Batas seluruh peta di bidang XZ: <c>Rect(x, z, lebar, panjang)</c> (Rect.y = sumbu Z dunia).</summary>
        public static Rect Batas => new Rect(-GeserX, -GeserZ, Lebar, Tinggi);

        /// <summary>true bila titik dunia berada di daratan salah satu dari 38 daerah (laut dan luar peta = false).</summary>
        public static bool Daratan(Vector3 w) => DaerahDi(w).Length > 0;

        /// <summary>Kunci daerah di titik dunia, "" bila laut atau di luar peta. Murah (grid pencarian), aman dipanggil sering.</summary>
        public static string DaerahDi(Vector3 w) => GeometriPeta.DaerahTitik(KePeta(w));

        /// <summary>Titik terdalam daerah (letak balai kota penghuni) di dunia.</summary>
        public static Vector3 Pusat(string kunci) => DariPeta(GeometriPeta.Pusat(kunci));

        /// <summary>Jari-jari lingkaran terbesar yang muat di dalam daerah, dalam meter dunia.</summary>
        public static float Jari(string kunci) => GeometriPeta.Jari(kunci);

        /// <summary>
        /// Jarak bertanda (meter) dari titik dunia ke tepi daerah (garis luar dan lubang enklaf):
        /// positif di dalam daerah itu, negatif di luar. Tidak untuk jalur panas.
        /// </summary>
        public static float JarakKeTepi(string kunci, Vector3 w) => GeometriPeta.JarakKeTepi(kunci, KePeta(w));

        /// <summary>
        /// Ujung Jembatan Suramadu di pantai Bangkalan (barat laut Surabaya) dan di pantai Surabaya, di dunia.
        /// Celah laut di antaranya ±13,4 m; paket medan membangun jembatan yang menyambungnya.
        /// </summary>
        public static readonly Vector3 SuramaduBangkalan = new Vector3(984.3f - GeserX, 0f, GeserZ - 229.6f);
        public static readonly Vector3 SuramaduSurabaya = new Vector3(989.1f - GeserX, 0f, GeserZ - 242.1f);
    }
}
