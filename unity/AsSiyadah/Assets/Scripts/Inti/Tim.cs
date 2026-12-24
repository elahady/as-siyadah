using System;
using System.Collections.Generic;
using UnityEngine;

namespace AsSiyadah.Inti
{
    /// <summary>Nama kunci pengubah (pengali) di <see cref="Tim.Pengubah"/>. Modul yang memakai angkanya wajib mengalikan <c>tim.Kali(kunci)</c>.</summary>
    public static class KunciPengubah
    {
        public const string Latih = "latih";                    // laju latih
        public const string Pulih = "pulih";                    // laju pulih
        public const string HpBangunan = "hp_bangunan";
        public const string BiayaBangunan = "biaya_bangunan";
        public const string BiayaMinyak = "biaya_minyak";
        public const string Serang = "serang";
        public const string Kumpul = "kumpul";                  // laju kumpul
    }

    /// <summary>Satu pihak yang bermain: stok bahan, penduduk, pengubah, teknologi (padanan tim.gd).</summary>
    public sealed class Tim
    {
        public const int Pemain = 0;
        public const int Musuh = 1;

        public readonly int Id;
        public readonly string Nama;
        public readonly Color Warna;

        /// <summary>Stok bahan (kunci = <see cref="Data.Bahan"/>). Ubah lewat <see cref="Bayar"/>/<see cref="Tambah"/>; bila mengubah langsung, panggil <see cref="PancarkanBerubah"/>.</summary>
        public readonly Dictionary<string, int> Stok = new Dictionary<string, int>
        {
            { "pangan", 200 }, { "kayu", 200 }, { "emas", 100 }, { "batu", 0 }, { "minyak", 0 }, { "uranium", 0 },
        };

        public int Zaman = 1;
        /// <summary>Godot: teknologi (nama -> true). Di sini himpunan nama.</summary>
        public readonly HashSet<string> Teknologi = new HashSet<string>();
        public int Pop;
        public int PopBatas;
        /// <summary>Pengali; kunci yang tidak ada bernilai 1.</summary>
        public readonly Dictionary<string, float> Pengubah = new Dictionary<string, float>();

        /// <summary>Godot: sinyal berubah. Dipancarkan setiap stok/pop/pengubah berubah lewat metode Tim.</summary>
        public event Action Berubah;

        public Tim(int id, string nama, Color warna)
        {
            Id = id;
            Nama = nama;
            Warna = warna;
        }

        public void PancarkanBerubah() => Berubah?.Invoke();

        public float Kali(string kunci) => Pengubah.TryGetValue(kunci, out var v) ? v : 1f;

        public void GabungPengubah(IReadOnlyDictionary<string, float> baru)
        {
            foreach (var kv in baru)
                Pengubah[kv.Key] = Kali(kv.Key) * kv.Value;
            Berubah?.Invoke();
        }

        public bool BisaBayar(IReadOnlyDictionary<string, int> biaya)
        {
            foreach (var kv in biaya)
                if (Stok[kv.Key] < kv.Value) return false;
            return true;
        }

        /// <summary>Mengurangi stok bila cukup; mengembalikan false bila tidak.</summary>
        public bool Bayar(IReadOnlyDictionary<string, int> biaya)
        {
            if (!BisaBayar(biaya)) return false;
            foreach (var kv in biaya)
                Stok[kv.Key] -= kv.Value;
            Berubah?.Invoke();
            return true;
        }

        public void Tambah(string bahan, int jumlah)
        {
            Stok[bahan] += jumlah;
            Berubah?.Invoke();
        }
    }
}
