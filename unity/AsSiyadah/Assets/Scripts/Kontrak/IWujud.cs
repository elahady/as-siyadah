using UnityEngine;

namespace AsSiyadah.Kontrak
{
    /// <summary>Dipasang pada prefab unit dari Blender (Assets/Resources/Unit/&lt;Jenis&gt;.prefab). Modul tampilan hanya memakai antarmuka ini.</summary>
    public interface IAnimasiWujud
    {
        /// <summary>Laju gerak dunia (meter per detik); 0 = diam. Menentukan Diam/Jalan dan kecepatan klip Jalan.</summary>
        void SetLaju(float laju);

        /// <summary>Mulai satu serangan (klip Serang, selesai sekitar 0,42 detik).</summary>
        void Serang(float lamaDetik);

        /// <summary>Mulai animasi mati (klip Mati, sekali main, tahan bingkai akhir).</summary>
        void Mati();
    }

    /// <summary>Mewarnai bagian bermaterial WARNA_TIM pada wujud.</summary>
    public interface IWarnaTim
    {
        void Atur(Color warna);
    }
}
