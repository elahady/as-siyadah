using UnityEngine;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Bantuan geometri bidang tanah (XZ). Konvensi: Vector2(x, z) untuk titik di bidang tanah; Rect(x, z, lebar, panjang)
    /// di mana <c>Rect.y</c> adalah sumbu Z dunia (Godot: Rect2(x, z, lebar, panjang)).
    /// </summary>
    public static class Geo
    {
        /// <summary>Vector3 dengan y = 0 (padanan _datar()).</summary>
        public static Vector3 Datar(Vector3 v) => new Vector3(v.x, 0f, v.z);

        /// <summary>Titik tanah (x, z) sebagai Vector2.</summary>
        public static Vector2 Xz(Vector3 v) => new Vector2(v.x, v.z);

        public static Vector3 DariXz(Vector2 v, float y = 0f) => new Vector3(v.x, y, v.y);

        /// <summary>Panjang vektor di bidang tanah.</summary>
        public static float PanjangDatar(Vector3 v) => Mathf.Sqrt(v.x * v.x + v.z * v.z);

        public static float JarakDatar(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x, dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        /// <summary>Padanan Rect2.grow(jumlah) (negatif = menyusut).</summary>
        public static Rect Tumbuh(Rect r, float jumlah) =>
            new Rect(r.x - jumlah, r.y - jumlah, r.width + 2f * jumlah, r.height + 2f * jumlah);

        /// <summary>Padanan Vector2.clamp(r.position, r.end).</summary>
        public static Vector2 Jepit(Rect r, Vector2 p) =>
            new Vector2(Mathf.Clamp(p.x, r.xMin, r.xMax), Mathf.Clamp(p.y, r.yMin, r.yMax));

        /// <summary>Jarak titik ke kotak (0 bila di dalam).</summary>
        public static float JarakKe(Rect r, Vector2 p) => Vector2.Distance(p, Jepit(r, p));

        /// <summary>Padanan Rect2.intersects (sisi bersentuhan tidak dihitung bersilang).</summary>
        public static bool Bersilang(Rect a, Rect b) => a.Overlaps(b);
    }
}
