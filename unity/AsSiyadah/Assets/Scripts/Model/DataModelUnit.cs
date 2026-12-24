using UnityEngine;

namespace AsSiyadah.Model
{
    /// <summary>
    /// Padanan meta pada simpul "Wujud" di Godot (tipe, gaya, sudut_k, sudut_n), dipasang oleh
    /// ModelUnit.Buat. Sudut disimpan dengan angka SAMA seperti Godot (radian).
    ///
    /// Kontrak arah (penting untuk porting animasi di tampilan.gd): model unit menghadap +Z Unity.
    /// Godot menghadap -Z, jadi geometri dan posisi anak dicerminkan pada sumbu z (z menjadi -z;
    /// ini juga konversi tangan-kanan ke tangan-kiri yang benar, kiri-kanan unit tetap). Akibatnya
    /// putaran terhadap sumbu X terbalik tandanya: pakai PutarX(sudutGodot) untuk setiap
    /// "rotation.x = sudut" di Godot (kaki, lengan, roda, jatuhnya mayat) dan Z(zGodot) untuk setiap
    /// "position.z = ..." (laras). Dengan begitu rumus animasi Godot dipindah tanpa mengubah angka.
    /// </summary>
    public sealed class DataModelUnit : MonoBehaviour
    {
        /// <summary>"manusia" atau "kendaraan".</summary>
        public string Tipe = "manusia";
        /// <summary>"tebas", "tembak", atau "kerja" (pengaturan ayun lengan).</summary>
        public string Gaya = "tebas";
        /// <summary>Sudut awal lengan kanan (LenganK) dalam radian, tanda Godot (positif = ayun ke depan).</summary>
        public float SudutK;
        /// <summary>Sudut awal lengan kiri (LenganN) dalam radian, tanda Godot.</summary>
        public float SudutN;

        public bool Manusia => Tipe == "manusia";

        /// <summary>Arah depan model di ruang lokal Wujud.</summary>
        public static readonly Vector3 ArahDepan = Vector3.forward;

        /// <summary>Putaran terhadap sumbu X yang sama artinya dengan "rotation.x = rad" di Godot (ayun ke depan = positif).</summary>
        public static Quaternion PutarX(float radGodot)
        {
            return Quaternion.Euler(-radGodot * Mathf.Rad2Deg, 0f, 0f);
        }

        /// <summary>Padanan "position.z = zGodot" di Godot (depan Godot -Z menjadi depan Unity +Z).</summary>
        public static float Z(float zGodot)
        {
            return -zGodot;
        }
    }
}
