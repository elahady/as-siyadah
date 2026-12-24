using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using AsSiyadah.Inti;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Mengenali tugas kerja unit tanpa bergantung pada kelas modul lain (ekonomi/markas dikerjakan agent lain di rakitan yang sama).
    /// Pengenalan menurut NAMA kelas, seperti Godot memeriksa skrip tugas (<c>u.tugas is TugasKumpul</c>, <c>tugas_bangun.gd</c>):
    /// kelas <c>TugasKumpul</c> (dengan anggota <c>Muatan</c> int dan <c>Bahan</c> string) dan kelas <c>TugasBangun</c>.
    /// Pembaca anggota dibuat sekali per tipe (ekspresi terkompilasi), jadi pembacaan di jalur panas tanpa alokasi.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class TugasInfo
    {
        public enum Macam { Lain, Kumpul, Bangun }

        private sealed class Isi
        {
            public Macam Macam;
            public Func<Tugas, int> Muatan;
            public Func<Tugas, string> Bahan;
        }

        private static readonly Dictionary<Type, Isi> _cache = new Dictionary<Type, Isi>();

        public static Macam MacamTugas(Tugas t) => t == null ? Macam.Lain : Ambil(t).Macam;

        /// <summary>Muatan yang dibawa tugas kumpul (0 untuk tugas lain atau bila tipe tak punya anggota Muatan).</summary>
        public static int Muatan(Tugas t)
        {
            if (t == null) return 0;
            var i = Ambil(t);
            return i.Macam == Macam.Kumpul && i.Muatan != null ? i.Muatan(t) : 0;
        }

        /// <summary>Bahan yang dikumpulkan ("kayu", ...), atau "" bila bukan tugas kumpul.</summary>
        public static string Bahan(Tugas t)
        {
            if (t == null) return "";
            var i = Ambil(t);
            return i.Macam == Macam.Kumpul && i.Bahan != null ? (i.Bahan(t) ?? "") : "";
        }

        private static Isi Ambil(Tugas t)
        {
            var tipe = t.GetType();
            if (_cache.TryGetValue(tipe, out var isi)) return isi;
            isi = new Isi();
            // Subkelas pun dikenali (nama kelas dasar sepanjang rantai pewarisan).
            for (var k = tipe; k != null && k != typeof(object) && isi.Macam == Macam.Lain; k = k.BaseType)
            {
                if (k.Name == "TugasKumpul") isi.Macam = Macam.Kumpul;
                else if (k.Name == "TugasBangun") isi.Macam = Macam.Bangun;
            }
            if (isi.Macam == Macam.Kumpul)
            {
                isi.Muatan = Pembaca<int>(tipe, "Muatan", "muatan", "_muatan");
                isi.Bahan = Pembaca<string>(tipe, "Bahan", "bahan", "_bahan");
            }
            _cache[tipe] = isi;
            return isi;
        }

        private static Func<Tugas, T> Pembaca<T>(Type tipe, params string[] nama)
        {
            const BindingFlags semua = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            foreach (var n in nama)
            {
                MemberInfo anggota = (MemberInfo)tipe.GetProperty(n, semua) ?? tipe.GetField(n, semua);
                if (anggota == null) continue;
                try
                {
                    var p = Expression.Parameter(typeof(Tugas), "t");
                    var isi = Expression.MakeMemberAccess(Expression.Convert(p, tipe), anggota);
                    return Expression.Lambda<Func<Tugas, T>>(Expression.Convert(isi, typeof(T)), p).Compile();
                }
                catch (Exception)
                {
                    var a = anggota;
                    return t => (T)(a is PropertyInfo pi ? pi.GetValue(t) : ((FieldInfo)a).GetValue(t));
                }
            }
            return null;
        }
    }
}
