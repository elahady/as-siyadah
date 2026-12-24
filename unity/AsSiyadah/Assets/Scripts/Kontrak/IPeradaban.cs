using System;
using System.Collections.Generic;
using AsSiyadah.Inti;
using UnityEngine;

namespace AsSiyadah.Kontrak
{
    /// <summary>Kontrak modul peradaban (padanan peradaban.gd): zaman, landmark, riset, teknologi, bonus, pahlawan, nuklir.
    /// Pemilik: agent peradaban; boleh menambah anggota.</summary>
    public interface IPeradaban
    {
        /// <summary>Rudal meluncur: titik jatuh dan detik sampai jatuh (sinyal nuklir_luncur).</summary>
        event Action<Vector3, float> NuklirLuncur;

        /// <summary>Rudal jatuh di titik itu (sinyal nuklir_jatuh).</summary>
        event Action<Vector3> NuklirJatuh;

        bool NaikZaman(Tim tim);
        bool LandmarkDibangun(Tim tim);
        bool Riset(Tim tim, string nama);
        bool DirikanLandmark(Tim tim, string jenis, Vector3 titik);
        void BeriTeknologi(Tim tim, string nama);
        bool BisaNuklir(Tim tim);
        bool LuncurkanNuklir(Tim tim, Vector3 titik);
    }
}
