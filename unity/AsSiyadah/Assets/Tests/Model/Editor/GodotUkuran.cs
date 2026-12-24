// DIHASILKAN dari ukuran model Godot 4.8 (skrip/modul/model_*.gd lewat skrip headless): jangan disunting tangan.
// Warna tim uji: Color(0.7, 0.1, 0.1). Koordinat Godot apa adanya (unit: depan = -Z, belum dicerminkan).
using System.Collections.Generic;

namespace AsSiyadah.Model.Tests
{
    public sealed class Ukur
    {
        public readonly float MinX, MinY, MinZ, MaksX, MaksY, MaksZ;
        public readonly int[] Titik;

        public Ukur(float minX, float minY, float minZ, float maksX, float maksY, float maksZ, int[] titik)
        {
            MinX = minX; MinY = minY; MinZ = minZ; MaksX = maksX; MaksY = maksY; MaksZ = maksZ; Titik = titik;
        }
    }

    public sealed class UkurUnit
    {
        public float Skala;
        public string Tipe, Gaya;
        public float SudutK, SudutN;
        public Ukur Gabungan;
        public Dictionary<string, UkurAnak> Anak = new Dictionary<string, UkurAnak>();
    }

    public sealed class UkurAnak
    {
        public float PosX, PosY, PosZ;
        public int[] Titik;
    }

    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GodotUkuran
    {
        public static readonly Dictionary<string, UkurUnit> Unit = new Dictionary<string, UkurUnit>
        {
            { "gajah_mada", new UkurUnit {
                Skala = 1.32f, Tipe = "manusia", Gaya = "tebas", SudutK = 1.0f, SudutN = 0.0f,
                Gabungan = new Ukur(-0.44f, -1.1f, -0.22f, 0.44f, 1.88f, 0.22f, new int[0]),
                Anak =
                {
                    { "Badan", new UkurAnak { PosX = 0.0f, PosY = 0.0f, PosZ = 0.0f, Titik = new[] { 354, 228 } } },
                    { "KakiK", new UkurAnak { PosX = 0.12f, PosY = 0.75f, PosZ = 0.0f, Titik = new[] { 72 } } },
                    { "KakiN", new UkurAnak { PosX = -0.12f, PosY = 0.75f, PosZ = 0.0f, Titik = new[] { 72 } } },
                    { "LenganK", new UkurAnak { PosX = 0.32f, PosY = 1.3f, PosZ = 0.0f, Titik = new[] { 132, 54 } } },
                    { "LenganN", new UkurAnak { PosX = -0.32f, PosY = 1.3f, PosZ = 0.0f, Titik = new[] { 96 } } },
                },
            } },
            { "meriam", new UkurUnit {
                Skala = 1.0f, Tipe = "kendaraan", Gaya = "tebas", SudutK = 0.0f, SudutN = 0.0f,
                Gabungan = new Ukur(-0.73f, -0.04619f, -1.43726f, 0.73f, 1.363f, 1.35f, new int[0]),
                Anak =
                {
                    { "Badan", new UkurAnak { PosX = 0.0f, PosY = 0.0f, PosZ = 0.0f, Titik = new[] { 204 } } },
                    { "Laras", new UkurAnak { PosX = 0.0f, PosY = 0.78f, PosZ = 0.2f, Titik = new[] { 228 } } },
                    { "RodaK", new UkurAnak { PosX = 0.65f, PosY = 0.55f, PosZ = 0.1f, Titik = new[] { 492 } } },
                    { "RodaN", new UkurAnak { PosX = -0.65f, PosY = 0.55f, PosZ = 0.1f, Titik = new[] { 492 } } },
                },
            } },
            { "penembak", new UkurUnit {
                Skala = 1.0f, Tipe = "manusia", Gaya = "tembak", SudutK = 1.35f, SudutN = 1.15f,
                Gabungan = new Ukur(-0.385f, -0.25f, -0.195f, 0.385f, 1.72f, 0.27f, new int[0]),
                Anak =
                {
                    { "Badan", new UkurAnak { PosX = 0.0f, PosY = 0.0f, PosZ = 0.0f, Titik = new[] { 465 } } },
                    { "KakiK", new UkurAnak { PosX = 0.12f, PosY = 0.75f, PosZ = 0.0f, Titik = new[] { 72 } } },
                    { "KakiN", new UkurAnak { PosX = -0.12f, PosY = 0.75f, PosZ = 0.0f, Titik = new[] { 72 } } },
                    { "LenganK", new UkurAnak { PosX = 0.32f, PosY = 1.3f, PosZ = 0.0f, Titik = new[] { 132, 36 } } },
                    { "LenganN", new UkurAnak { PosX = -0.32f, PosY = 1.3f, PosZ = 0.0f, Titik = new[] { 96 } } },
                },
            } },
            { "prajurit", new UkurUnit {
                Skala = 1.0f, Tipe = "manusia", Gaya = "tebas", SudutK = 1.9f, SudutN = 0.0f,
                Gabungan = new Ukur(-0.47f, -0.2f, -0.3f, 0.44f, 1.72f, 0.2f, new int[0]),
                Anak =
                {
                    { "Badan", new UkurAnak { PosX = 0.0f, PosY = 0.0f, PosZ = 0.0f, Titik = new[] { 465 } } },
                    { "KakiK", new UkurAnak { PosX = 0.12f, PosY = 0.75f, PosZ = 0.0f, Titik = new[] { 72 } } },
                    { "KakiN", new UkurAnak { PosX = -0.12f, PosY = 0.75f, PosZ = 0.0f, Titik = new[] { 72 } } },
                    { "LenganK", new UkurAnak { PosX = 0.32f, PosY = 1.3f, PosZ = 0.0f, Titik = new[] { 132, 72 } } },
                    { "LenganN", new UkurAnak { PosX = -0.32f, PosY = 1.3f, PosZ = 0.0f, Titik = new[] { 132, 36 } } },
                },
            } },
            { "roziq", new UkurUnit {
                Skala = 1.22f, Tipe = "manusia", Gaya = "tebas", SudutK = 1.7f, SudutN = 0.0f,
                Gabungan = new Ukur(-0.385f, -0.05f, -0.205f, 0.42f, 1.74f, 0.19f, new int[0]),
                Anak =
                {
                    { "Badan", new UkurAnak { PosX = 0.0f, PosY = 0.0f, PosZ = 0.0f, Titik = new[] { 372, 72 } } },
                    { "KakiK", new UkurAnak { PosX = 0.12f, PosY = 0.75f, PosZ = 0.0f, Titik = new[] { 72 } } },
                    { "KakiN", new UkurAnak { PosX = -0.12f, PosY = 0.75f, PosZ = 0.0f, Titik = new[] { 72 } } },
                    { "LenganK", new UkurAnak { PosX = 0.32f, PosY = 1.3f, PosZ = 0.0f, Titik = new[] { 96, 72 } } },
                    { "LenganN", new UkurAnak { PosX = -0.32f, PosY = 1.3f, PosZ = 0.0f, Titik = new[] { 96 } } },
                },
            } },
            { "tank", new UkurUnit {
                Skala = 1.0f, Tipe = "kendaraan", Gaya = "tebas", SudutK = 0.0f, SudutN = 0.0f,
                Gabungan = new Ukur(-0.9f, 0.0f, -2.0f, 0.9f, 1.5f, 1.05f, new int[0]),
                Anak =
                {
                    { "Badan", new UkurAnak { PosX = 0.0f, PosY = 0.0f, PosZ = 0.0f, Titik = new[] { 1224, 36 } } },
                    { "Laras", new UkurAnak { PosX = 0.0f, PosY = 0.88f, PosZ = -0.3f, Titik = new[] { 144 } } },
                },
            } },
            { "warga", new UkurUnit {
                Skala = 1.0f, Tipe = "manusia", Gaya = "kerja", SudutK = 0.35f, SudutN = 0.0f,
                Gabungan = new Ukur(-0.4f, -0.02f, -0.4f, 0.4f, 1.77f, 0.46628f, new int[0]),
                Anak =
                {
                    { "Badan", new UkurAnak { PosX = 0.0f, PosY = 0.0f, PosZ = 0.0f, Titik = new[] { 330 } } },
                    { "KakiK", new UkurAnak { PosX = 0.12f, PosY = 0.75f, PosZ = 0.0f, Titik = new[] { 72 } } },
                    { "KakiN", new UkurAnak { PosX = -0.12f, PosY = 0.75f, PosZ = 0.0f, Titik = new[] { 72 } } },
                    { "Karung", new UkurAnak { PosX = 0.0f, PosY = 0.95f, PosZ = 0.3f, Titik = new[] { 156 } } },
                    { "LenganK", new UkurAnak { PosX = 0.32f, PosY = 1.3f, PosZ = 0.0f, Titik = new[] { 132, 36 } } },
                    { "LenganN", new UkurAnak { PosX = -0.32f, PosY = 1.3f, PosZ = 0.0f, Titik = new[] { 96 } } },
                },
            } },
        };

        public static readonly Dictionary<string, Ukur> Bangunan = new Dictionary<string, Ukur>
        {
            { "alun_alun", new Ukur(-3.07242f, 0.0f, -3.2f, 3.19282f, 5.28f, 3.1f, new[] { 1164, 228 }) },
            { "balai_kota", new Ukur(-3.0f, 0.0f, -3.1f, 3.0f, 8.16f, 3.06f, new[] { 1128, 36, 228 }) },
            { "barak", new Ukur(-2.4f, 0.0f, -2.45f, 2.4f, 3.1f, 2.4f, new[] { 876, 54, 72 }) },
            { "bengkel", new Ukur(-2.4f, 0.0f, -2.4f, 2.4f, 4.92f, 2.4f, new[] { 618, 372 }) },
            { "benteng_angkasa", new Ukur(-3.5f, 0.0f, -3.5f, 3.5f, 7.63f, 3.5f, new[] { 66, 1230, 324 }) },
            { "menara", new Ukur(-1.5f, 0.0f, -1.5f, 1.5f, 6.0f, 1.5f, new[] { 756, 72 }) },
            { "pabrik_baja", new Ukur(-3.0f, 0.0f, -3.0f, 3.0f, 6.11f, 3.0f, new[] { 768, 600, 288 }) },
            { "padepokan", new Ukur(-3.0f, 0.0f, -3.0f, 3.0f, 6.46f, 3.0f, new[] { 1050, 144 }) },
            { "pelabuhan_industri", new Ukur(-3.02355f, 0.0f, -3.2f, 3.0f, 4.93f, 3.0f, new[] { 528, 60 }) },
            { "reaktor", new Ukur(-3.8f, 0.0f, -3.5f, 3.7f, 6.3f, 3.5f, new[] { 954, 120, 216 }) },
            { "rumah", new Ukur(-1.55f, 0.0f, -1.5f, 1.55f, 2.8f, 1.55f, new[] { 276, 72 }) },
            { "tembok", new Ukur(-1.02f, 0.0f, -1.02f, 1.02f, 2.28f, 1.02f, new[] { 288 }) },
        };

        public static readonly Dictionary<string, Ukur> Perancah = new Dictionary<string, Ukur>
        {
            { "3", new Ukur(-1.66f, 0.0f, -1.66f, 1.66f, 3.2f, 1.66f, new[] { 648 }) },
            { "5", new Ukur(-2.66f, 0.0f, -2.66f, 2.66f, 3.2f, 2.66f, new[] { 648 }) },
            { "7", new Ukur(-3.66f, 0.0f, -3.66f, 3.66f, 3.2f, 3.66f, new[] { 648 }) },
        };

        public static readonly Dictionary<string, Ukur> Alam = new Dictionary<string, Ukur>
        {
            { "batu_kecil", new Ukur(-0.24163f, -0.11351f, -0.2178f, 0.44075f, 0.35351f, 0.25212f, new[] { 144 }) },
            { "bunga", new Ukur(-0.06589f, 0.0f, -0.06928f, 0.06928f, 0.4f, 0.06589f, new[] { 84 }) },
            { "gunung1", new Ukur(-40.22707f, 0.0f, -37.1754f, 40.22707f, 29.2503f, 41.26158f, new[] { 144 }) },
            { "gunung2", new Ukur(-55.06913f, 0.0f, -50.89153f, 55.06913f, 37.46341f, 56.48534f, new[] { 144 }) },
            { "gunung3", new Ukur(-51.0075f, 0.0f, -47.13802f, 51.0075f, 32.9888f, 52.31926f, new[] { 144 }) },
            { "gunung4", new Ukur(-57.60164f, 0.0f, -53.23192f, 57.60164f, 41.80389f, 59.08297f, new[] { 144 }) },
            { "gunung5", new Ukur(-54.70076f, 0.0f, -50.55111f, 54.70076f, 34.33707f, 56.10749f, new[] { 144 }) },
            { "gunung6", new Ukur(-69.3046f, 0.0f, -64.04708f, 69.3046f, 41.99687f, 71.08689f, new[] { 144 }) },
            { "gunung7", new Ukur(-48.59845f, 0.0f, -44.91172f, 48.59845f, 31.49315f, 49.84825f, new[] { 144 }) },
            { "pohon0", new Ukur(-1.12117f, 0.0f, -1.15f, 1.19282f, 3.9f, 1.03611f, new[] { 330 }) },
            { "pohon0_terang", new Ukur(-1.12117f, 0.0f, -1.15f, 1.19282f, 3.9f, 1.03611f, new[] { 330 }) },
            { "pohon1", new Ukur(-1.16991f, 0.0f, -1.08116f, 1.16991f, 4.3f, 1.2f, new[] { 168 }) },
            { "pohon1_terang", new Ukur(-1.16991f, 0.0f, -1.08116f, 1.16991f, 4.3f, 1.2f, new[] { 168 }) },
            { "pohon2", new Ukur(-1.33721f, -0.01807f, -1.51571f, 1.43753f, 3.68f, 1.51571f, new[] { 696 }) },
            { "pohon2_terang", new Ukur(-1.33721f, -0.01807f, -1.51571f, 1.43753f, 3.68f, 1.51571f, new[] { 696 }) },
            { "rumput", new Ukur(-0.14584f, -0.01695f, -0.14955f, 0.22362f, 0.55456f, 0.18358f, new[] { 45 }) },
            { "semak", new Ukur(-0.88301f, -0.1f, -0.82337f, 0.93301f, 0.94f, 0.71826f, new[] { 702 }) },
            { "sumber_batu", new Ukur(-0.99848f, -0.23747f, -1.19073f, 1.13504f, 1.13747f, 1.0515f, new[] { 288 }) },
            { "sumber_emas", new Ukur(-0.98393f, -0.21851f, -0.92274f, 1.09357f, 1.36671f, 0.92558f, new[] { 216, 144 }) },
            { "sumber_kayu", new Ukur(-1.12117f, 0.0f, -1.15f, 1.19282f, 3.9f, 1.03611f, new[] { 330 }) },
            { "sumber_minyak", new Ukur(-1.23637f, 0.0f, -1.3f, 1.29248f, 2.85f, 1.3f, new[] { 612, 108 }) },
            { "sumber_pangan", new Ukur(-0.88301f, -0.1f, -0.82337f, 0.93301f, 0.94f, 0.71826f, new[] { 702 }) },
            { "sumber_uranium", new Ukur(-0.98393f, -0.21851f, -0.92274f, 1.09357f, 1.36671f, 0.92558f, new[] { 216, 144 }) },
            { "tanah", new Ukur(-55.0f, 0.0f, -55.0f, 55.0f, 1e-05f, 55.0f, new[] { 11616 }) },
            { "tebing_100", new Ukur(-5.97029f, -0.90217f, -1.2691f, 6.04985f, 1.958f, 1.2691f, new[] { 648 }) },
        };

    }
}
