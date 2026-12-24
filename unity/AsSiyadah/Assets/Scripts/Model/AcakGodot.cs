using System;
using UnityEngine;

namespace AsSiyadah.Model
{
    /// <summary>
    /// Padanan persis RandomNumberGenerator Godot 4 (PCG32, randf berbasis eksponen) dan fungsi
    /// hash() String Godot (djb2). Dipakai supaya bentuk acak model (batu, tebing, gunung) dan
    /// variasi warna per sisi sama dengan model Godot untuk benih yang sama.
    /// Diverifikasi terhadap keluaran Godot 4.8 (lihat Assets/Tests/Model).
    /// </summary>
    public sealed class AcakGodot
    {
        const ulong IncBawaan = 1442695040888963407UL;
        ulong _keadaan;
        ulong _inc;

        public AcakGodot(long benih = 0)
        {
            Benih(benih);
        }

        public void Benih(long benih)
        {
            unchecked
            {
                _keadaan = 0UL;
                _inc = (IncBawaan << 1) | 1UL;
                Berikut();
                _keadaan += (ulong)benih;
                Berikut();
            }
        }

        /// <summary>Padanan randi() mentah: bilangan 32 bit tanpa tanda.</summary>
        public uint Berikut()
        {
            unchecked
            {
                ulong lama = _keadaan;
                _keadaan = lama * 6364136223846793005UL + _inc;
                uint xorGeser = (uint)(((lama >> 18) ^ lama) >> 27);
                int putar = (int)(lama >> 59);
                return (xorGeser >> putar) | (xorGeser << ((-putar) & 31));
            }
        }

        /// <summary>Padanan randf(): [0,1) dengan eksponen dari satu bilangan dan mantis dari bilangan berikutnya.</summary>
        public float Randf()
        {
            uint eksponen = Berikut();
            if (eksponen == 0u)
                return 0f;
            uint mantis = Berikut() | 0x80000000u;
            int nolDepan = LeadingZeros(eksponen);
            return (float)((double)mantis * Math.Pow(2.0, -32 - nolDepan));
        }

        /// <summary>Padanan randf_range(dari, ke).</summary>
        public float RandfRange(float dari, float ke)
        {
            return Randf() * (ke - dari) + dari;
        }

        static int LeadingZeros(uint x)
        {
            int n = 0;
            for (int i = 31; i >= 0; i--)
            {
                if (((x >> i) & 1u) != 0u)
                    break;
                n++;
            }
            return n;
        }

        /// <summary>Padanan hash(String) di GDScript (djb2, 32 bit tanpa tanda).</summary>
        public static long Hash(string s)
        {
            uint h = 5381u;
            unchecked
            {
                foreach (char c in s)
                    h = (h << 5) + h + c;
            }
            return h;
        }
    }

    /// <summary>Pembantu warna dengan arti yang sama seperti Color Godot.</summary>
    public static class WarnaModel
    {
        /// <summary>Color.lightened(f): campur ke putih.</summary>
        public static Color Terangkan(this Color c, float f)
        {
            return new Color(c.r + (1f - c.r) * f, c.g + (1f - c.g) * f, c.b + (1f - c.b) * f, c.a);
        }

        /// <summary>Color.darkened(f): campur ke hitam.</summary>
        public static Color Gelapkan(this Color c, float f)
        {
            return new Color(c.r * (1f - f), c.g * (1f - f), c.b * (1f - f), c.a);
        }

        /// <summary>Color.lerp tanpa membatasi bobot (seperti Godot).</summary>
        public static Color Campur(this Color a, Color b, float t)
        {
            return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t);
        }

        /// <summary>Color.to_html() Godot: rrggbbaa huruf kecil, pembulatan setengah menjauhi nol.</summary>
        public static string KeHtml(this Color c)
        {
            return Heks(c.r) + Heks(c.g) + Heks(c.b) + Heks(c.a);
        }

        static string Heks(float v)
        {
            float p = (float)(v * 255f);          // paksa ke presisi float32 seperti C++ Godot
            float q = (float)(p + 0.5f);
            int i = (int)Math.Floor(q);
            i = Math.Max(0, Math.Min(255, i));
            return i.ToString("x2");
        }
    }
}
