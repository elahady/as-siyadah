using System;
using System.Collections.Generic;
using AsSiyadah.Inti;
using UnityEngine;

namespace AsSiyadah.Kontrak
{
    /// <summary>Kontrak modul peradaban (padanan peradaban.gd): bangunan khas (landmark), riset, teknologi, bonus, pahlawan, nuklir (tanpa zaman: lihat docs/status-unity/satu-zaman.md).
    /// Pemilik: agent peradaban; boleh menambah anggota.</summary>
    public interface IPeradaban
    {
        /// <summary>Rudal meluncur: titik jatuh dan detik sampai jatuh (sinyal nuklir_luncur).</summary>
        event Action<Vector3, float> NuklirLuncur;

        /// <summary>Rudal jatuh di titik itu (sinyal nuklir_jatuh).</summary>
        event Action<Vector3> NuklirJatuh;

        /// <summary>Tim punya landmark jenis itu (termasuk yang masih dibangun).</summary>
        bool PunyaLandmark(Tim tim, string jenis);
        /// <summary>Dirikan landmark jenis itu di tempat kosong dekat balai kota; false bila tak boleh, tak mampu, atau tak ada tempat.</summary>
        bool BangunLandmark(Tim tim, string jenis);
        bool Riset(Tim tim, string nama);
        bool DirikanLandmark(Tim tim, string jenis, Vector3 titik);
        void BeriTeknologi(Tim tim, string nama);
        bool BisaNuklir(Tim tim);
        bool LuncurkanNuklir(Tim tim, Vector3 titik);
    }
}
