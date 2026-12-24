using System.Collections.Generic;
using AsSiyadah.Inti;
using UnityEngine;

namespace AsSiyadah.Kontrak
{
    /// <summary>Kontrak modul markas dan tembok (padanan markas.gd). Pemilik: agent markas; boleh menambah anggota.</summary>
    public interface IMarkas
    {
        /// <summary>tempat_boleh: apakah bangunan jenis ini boleh didirikan di titik itu oleh tim itu.</summary>
        bool TempatBoleh(Tim pemilik, string jenis, Vector3 titik);

        /// <summary>dirikan: bayar, pasang kerangka, perintahkan pekerja membangun. Mengembalikan bangunan atau null bila gagal.</summary>
        Bangunan Dirikan(Tim pemilik, string jenis, Vector3 titik, IReadOnlyList<Unit> pekerja);

        /// <summary>dirikan_tembok: ruas tembok memanjang dari awal ke akhir.</summary>
        IReadOnlyList<Bangunan> DirikanTembok(Tim pemilik, Vector3 awal, Vector3 akhir, IReadOnlyList<Unit> pekerja);

        /// <summary>latih: tambahkan ke antrean latih bangunan itu (bayar). True bila diterima.</summary>
        bool Latih(Bangunan bangunan, string jenisUnit);

        /// <summary>antrean(b).is_empty() di Godot dibalik: true bila antrean latih bangunan itu berisi.</summary>
        bool AdaAntrean(Bangunan bangunan);
    }
}
