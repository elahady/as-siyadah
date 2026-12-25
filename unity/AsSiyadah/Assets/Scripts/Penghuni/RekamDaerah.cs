using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using UnityEngine;

namespace AsSiyadah.Penghuni
{
    public enum StatusDaerah
    {
        /// <summary>Hanya rekaman data; tidak ada GameObject sama sekali.</summary>
        Tidur = 0,
        /// <summary>Sedang dibuat bertahap (±8 entitas per bingkai).</summary>
        Membangun = 1,
        /// <summary>Semua penghuni yang masih hidup sudah ada di dunia.</summary>
        Bangun = 2,
    }

    /// <summary>Satu penghuni dalam rekaman: tempatnya, apakah sudah gugur, sisa darahnya, dan wujud hidupnya (null saat tidur).</summary>
    public sealed class IsiRekam
    {
        public Penempatan Tempat;
        /// <summary>Sudah gugur (tidak diganti dan tidak dibuat lagi saat daerah bangun).</summary>
        public bool Gugur;
        /// <summary>Darah saat terakhir tidur; ≤ 0 = penuh.</summary>
        public float Hp = -1f;
        public Entitas Wujud;
        /// <summary>true bila wujudnya pernah dibuat pada tidur-bangun ini (membedakan gugur dari belum dibuat).</summary>
        public bool Dibuat;
    }

    /// <summary>
    /// Keadaan satu daerah penghuni sebagai DATA (tanpa GameObject): penempatan dari <see cref="TataLetak"/> pada tingkat daerahnya,
    /// siapa yang sudah gugur, dan status tidur-bangun. Entitas hanya dibuat <see cref="PenjagaDaerah"/> saat pemain dekat.
    /// </summary>
    public sealed class RekamDaerah
    {
        /// <summary>Jarak (m) dari tepi poligon daerah di mana pemain atau kamera membangunkan daerah.</summary>
        public const float JarakBangun = 110f;

        public readonly string Kunci;
        public readonly int Tingkat;
        public readonly Color Warna;
        public readonly Vector3 Pusat;
        public float Jangkauan { get; private set; }
        public bool Siap { get; private set; }
        /// <summary>true selama kelompok perubahan rintangan (<c>Peta.MulaiBatch</c>) milik pembuatan/peredaman daerah ini terbuka.</summary>
        public bool BatchTerbuka;
        public readonly List<IsiRekam> Bangunan = new List<IsiRekam>();
        public readonly List<IsiRekam> Pasukan = new List<IsiRekam>();
        /// <summary>Titik di sepanjang tepi (jarak ≤ 15 m, dunia) untuk perkiraan jarak ke poligon tanpa memindai semua ruas.</summary>
        public readonly Vector2[] TitikTepi;
        /// <summary>Kotak pembatas daerah di dunia (Rect.y = Z) ditambah <see cref="JarakBangun"/>.</summary>
        public readonly Rect KotakBangun;

        public StatusDaerah Status;
        /// <summary>true = daerah sudah direbut/dilepas dari pengelolaan: entitas yang ada dibiarkan, tak pernah dibuat/dilepas lagi.</summary>
        public bool Bubar;
        /// <summary>Waktu dunia terakhir pemain/kamera dekat (detik).</summary>
        public float TerakhirDekat;
        /// <summary>Waktu dunia sampai alarm padam (0 = tidak siaga).</summary>
        public float AlarmSampai;
        /// <summary>Waktu dunia paling cepat perintah balas berikutnya.</summary>
        public float PerintahBerikut;
        public Entitas Penyerang;
        /// <summary>Kemajuan pembuatan bertahap: indeks gabungan (bangunan dulu, lalu pasukan).</summary>
        public int IndeksBuat;

        public bool Siaga(float waktu) => waktu < AlarmSampai;

        public int JumlahHidup
        {
            get
            {
                int n = 0;
                foreach (var i in Bangunan) if (!i.Gugur) n++;
                foreach (var i in Pasukan) if (!i.Gugur) n++;
                return n;
            }
        }

        public int JumlahDunia
        {
            get
            {
                int n = 0;
                foreach (var i in Bangunan) if (Entitas.Sah(i.Wujud)) n++;
                foreach (var i in Pasukan) if (Entitas.Sah(i.Wujud)) n++;
                return n;
            }
        }

        /// <summary>Isi daftar penghuni dari <see cref="TataLetak"/> (sekali; ditunda sampai daerah pertama kali dibutuhkan).</summary>
        public void Siapkan()
        {
            if (Siap) return;
            Siap = true;
            var tata = TataLetak.Susun(Kunci, Tingkat);
            Jangkauan = tata.Jangkauan;
            foreach (var p in tata.Bangunan) Bangunan.Add(new IsiRekam { Tempat = p });
            foreach (var p in tata.Pasukan) Pasukan.Add(new IsiRekam { Tempat = p });
        }

        public RekamDaerah(string kunci, int tingkat)
        {
            Kunci = kunci;
            Tingkat = tingkat;
            Warna = Data.Daerah[kunci].Warna;
            Pusat = Medan.Pusat(kunci);

            var titik = new List<Vector2>();
            float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
            foreach (var cincin in GeometriPeta.Cincin[kunci])
            {
                for (int i = 0; i < cincin.Length; i++)
                {
                    var a = Medan.DariPeta(cincin[i]);
                    var b = Medan.DariPeta(cincin[(i + 1) % cincin.Length]);
                    x0 = Mathf.Min(x0, a.x); x1 = Mathf.Max(x1, a.x); z0 = Mathf.Min(z0, a.z); z1 = Mathf.Max(z1, a.z);
                    float panjang = Vector3.Distance(a, b);
                    int n = Mathf.Max(1, Mathf.CeilToInt(panjang / 15f));
                    for (int k = 0; k < n; k++) titik.Add(Geo.Xz(Vector3.Lerp(a, b, (float)k / n)));
                }
            }
            TitikTepi = titik.ToArray();
            KotakBangun = Rect.MinMaxRect(x0 - JarakBangun, z0 - JarakBangun, x1 + JarakBangun, z1 + JarakBangun);
        }

        /// <summary>
        /// Perkiraan jarak (m) dari titik ke daerah: 0 bila di dalam, selain itu jarak ke titik tepi terdekat dikurangi 7,5 m
        /// (galat pencuplikan). Tanpa alokasi. Sangat besar bila di luar <see cref="KotakBangun"/>.
        /// </summary>
        public float JarakPerkiraan(Vector3 titik)
        {
            if (titik.x < KotakBangun.xMin || titik.x > KotakBangun.xMax || titik.z < KotakBangun.yMin || titik.z > KotakBangun.yMax)
                return float.MaxValue;
            if (Medan.DaerahDi(titik) == Kunci) return 0f;
            float terdekat = float.MaxValue;
            for (int i = 0; i < TitikTepi.Length; i++)
            {
                float dx = TitikTepi[i].x - titik.x, dz = TitikTepi[i].y - titik.z;
                float d = dx * dx + dz * dz;
                if (d < terdekat) terdekat = d;
            }
            return Mathf.Max(0f, Mathf.Sqrt(terdekat) - 7.5f);
        }
    }
}
