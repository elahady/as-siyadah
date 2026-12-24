using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using AsSiyadah.Inti;
using UnityEngine;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Peluru yang dibuat modul tempur sebagai anak <c>Dunia.transform</c>. Modul tampilan memberinya jejak cahaya (dan asap bila
    /// berat). Godot mengenalinya lewat <c>"luka" in n and "penyerang" in n</c>; di sini cukup mengimplementasi antarmuka ini
    /// ATAU memiliki anggota (publik atau privat) bernama <c>Luka</c>/<c>_luka</c> (angka) dan <c>Penyerang</c>/<c>_penyerang</c> pada salah satu komponen (dikenali lewat refleksi; peluru modul tempur memakai bidang privat <c>_luka</c> dan <c>_penyerang</c>).
    /// </summary>
    public interface IPeluru
    {
        float Luka { get; }
        Entitas Penyerang { get; }
    }

    /// <summary>Pengenal peluru: antarmuka dulu, lalu anggota bernama Luka + Penyerang (hasil per tipe disimpan).</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class PengenalPeluru
    {
        private sealed class Isi
        {
            public bool Peluru;
            public Func<Component, float> Luka;
        }

        private static readonly Dictionary<Type, Isi> _cache = new Dictionary<Type, Isi>();
        private static readonly List<MonoBehaviour> _sementara = new List<MonoBehaviour>();

        /// <summary>true bila benda ini peluru; <paramref name="luka"/> terisi dan <paramref name="baca"/> membaca luka terbaru (peluru dikolamkan: luka berubah tiap tembakan).</summary>
        public static bool Kenali(GameObject go, out float luka, out Func<float> baca)
        {
            luka = 0f;
            baca = null;
            _sementara.Clear();
            go.GetComponents(_sementara);
            for (int i = 0; i < _sementara.Count; i++)
            {
                var c = _sementara[i];
                if (c == null) continue;
                if (c is IPeluru p)
                {
                    luka = p.Luka;
                    baca = () => p.Luka;
                    return true;
                }
                var isi = Ambil(c.GetType());
                if (isi.Peluru)
                {
                    luka = isi.Luka != null ? isi.Luka(c) : 0f;
                    var komponen = c;
                    var bacaLuka = isi.Luka;
                    baca = () => komponen != null && bacaLuka != null ? bacaLuka(komponen) : 0f;
                    return true;
                }
            }
            return false;
        }

        private static Isi Ambil(Type tipe)
        {
            if (_cache.TryGetValue(tipe, out var isi)) return isi;
            isi = new Isi();
            const BindingFlags semua = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            MemberInfo luka = (MemberInfo)tipe.GetProperty("Luka", semua) ?? tipe.GetField("Luka", semua) ?? tipe.GetField("_luka", semua);
            MemberInfo penyerang = (MemberInfo)tipe.GetProperty("Penyerang", semua) ?? tipe.GetField("Penyerang", semua) ?? tipe.GetField("_penyerang", semua);
            if (luka != null && penyerang != null)
            {
                isi.Peluru = true;
                try
                {
                    var p = Expression.Parameter(typeof(Component), "c");
                    var nilai = Expression.MakeMemberAccess(Expression.Convert(p, tipe), luka);
                    isi.Luka = Expression.Lambda<Func<Component, float>>(Expression.Convert(nilai, typeof(float)), p).Compile();
                }
                catch (Exception)
                {
                    var l = luka;
                    isi.Luka = c => Convert.ToSingle(l is PropertyInfo pi ? pi.GetValue(c) : ((FieldInfo)l).GetValue(c));
                }
            }
            _cache[tipe] = isi;
            return isi;
        }
    }
}
