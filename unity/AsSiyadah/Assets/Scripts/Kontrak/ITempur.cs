using System.Collections.Generic;
using AsSiyadah.Inti;
using UnityEngine;

namespace AsSiyadah.Kontrak
{
    /// <summary>Kontrak modul tempur (padanan tempur.gd). Pemilik: agent tempur; boleh menambah anggota.</summary>
    public interface ITempur
    {
        /// <summary>jangkauan(u): jangkauan serang unit sekarang (markas menambahnya untuk yang di atas tembok).</summary>
        float Jangkauan(Unit unit);

        /// <summary>cari_untuk(u): musuh terdekat yang layak diserang unit itu, atau null.</summary>
        Entitas CariUntuk(Unit unit);

        /// <summary>serang_jalan(kelompok, titik): kelompok berjalan ke titik sambil menyerang yang ditemui.</summary>
        void SerangJalan(IReadOnlyList<Unit> kelompok, Vector3 titik);

        /// <summary>beri_luka(target, luka, asal): luka ke entitas (asal boleh null). Dipakai peradaban untuk nuklir.</summary>
        void BeriLuka(Entitas target, float luka, Entitas asal);
    }
}
