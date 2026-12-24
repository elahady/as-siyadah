using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AsSiyadah.Inti;
using AsSiyadah.Kontrak;
using AsSiyadah.Peradaban;
using UnityEngine;

namespace AsSiyadah.Tests
{
    /// <summary>
    /// Pertempuran penuh untuk uji peradaban: daerah yang dikuasai dan lawan bisa ditentukan (PermainanUji.Mulai selalu mengembalikan Sesi ke bawaan),
    /// waktu tetap 1/60 detik per bingkai (Time.captureFramerate = 60), modul selain peradaban dimatikan seperti uji Godot.
    /// </summary>
    public sealed class PermainanPeradaban
    {
        public Utama Utama;
        private int _captureLama;
        private float _fixedLama;

        public Dunia Dunia => Utama.Dunia;
        public ModulPeradaban Per =>(ModulPeradaban)Utama.Dunia.AmbilModul("peradaban");
        public Tim Saya => Dunia.Pemain;
        public Tim Lawan => Dunia.Musuh;

        /// <summary>Modul yang dibiarkan hidup walau yang lain disingkirkan: peradaban (yang diuji) dan tampilan (efek, HUD; tanpa aturan permainan).</summary>
        public static readonly string[] ModulTetap = { "peradaban", "tampilan" };

        private static readonly FieldInfo KamusModul = typeof(Dunia).GetField("_modul", BindingFlags.NonPublic | BindingFlags.Instance);

        /// <param name="modulTetap">Modul yang tetap hidup bila <paramref name="matikanModulLain"/>; bawaan <see cref="ModulTetap"/>.</param>
        public static PermainanPeradaban Mulai(string[] dikuasai, string lawan, bool matikanModulLain = true, string[] modulTetap = null)
        {
            Sesi.Setel();
            Sesi.Dikuasai = new List<string>(dikuasai);
            Sesi.DaerahLawan = lawan;
            var p = new PermainanPeradaban { _captureLama = Time.captureFramerate, _fixedLama = Time.fixedDeltaTime };
            Time.captureFramerate = 60;
            var go = new GameObject("UtamaUji");
            p.Utama = go.AddComponent<Utama>();
            p.Utama.Kamera.GeserTepi = false;
            if (matikanModulLain) p.Singkirkan(modulTetap ?? ModulTetap);
            return p;
        }

        /// <summary>
        /// Singkirkan modul selain <paramref name="tetap"/> sepenuhnya (dihancurkan DAN dilepas dari Dunia.AmbilModul), padanan Godot
        /// yang hanya memuat modul peradaban: tanpa itu AmbilModul("markas") tetap mengembalikan modul asli yang dimatikan.
        /// </summary>
        public void Singkirkan(string[] tetap)
        {
            var kamus = (Dictionary<string, Inti.Modul>)KamusModul.GetValue(Dunia);
            foreach (var m in Utama.ModulTerpasang.ToList())
            {
                if (m == null || tetap.Contains(m.NamaModul)) continue;
                kamus.Remove(m.NamaModul);
                Object.DestroyImmediate(m.gameObject);
            }
        }

        /// <summary>Cari anak (sedalam apa pun) menurut nama; HUD memindahkan label peradaban ke dalam bilahnya.</summary>
        public static Transform CariAnak(Transform akar, string nama)
        {
            foreach (var t in akar.GetComponentsInChildren<Transform>(true))
                if (t.name == nama) return t;
            return null;
        }

        public void Selesai()
        {
            if (Utama != null) Object.Destroy(Utama.gameObject);
            Time.captureFramerate = _captureLama;
            Time.fixedDeltaTime = _fixedLama;
            Time.timeScale = 1f;
            Sesi.Setel();
        }

        /// <summary>Tunggu sejumlah detik WAKTU PERMAINAN (jumlah langkah fisika tetap), bukan bingkai.</summary>
        public IEnumerator Tunggu(float detik)
        {
            float akhir = Dunia.Waktu + detik;
            while (Dunia != null && Dunia.Waktu < akhir) yield return null;
        }

        public static void Isi(Tim t)
        {
            foreach (var bahan in Data.Bahan) t.Stok[bahan] = 5000;
        }

        public static void Kosongkan(Tim t)
        {
            foreach (var bahan in Data.Bahan) t.Stok[bahan] = 0;
        }

        public Bangunan BalaiKota(Tim t)
        {
            foreach (var b in Dunia.DaftarBangunan)
                if (b.Tim == t && b.Jenis == "balai_kota") return b;
            return null;
        }

        public Bangunan ProyekBelumJadi(Tim t)
        {
            foreach (var b in Dunia.DaftarBangunan)
                if (b.Tim == t && !b.Selesai()) return b;
            return null;
        }
    }

    /// <summary>Modul markas tiruan (urutan 20, nama "markas"): mencatat panggilan Dirikan dan membuat kerangka bangunan seperti markas sungguhan.</summary>
    [UrutanModul(20, Nama = "markas", Eksplisit = true)]
    public sealed class MarkasTiruan : Inti.Modul, IMarkas
    {
        public int JumlahDirikan;
        public string JenisTerakhir;
        public int JumlahPekerja;

        public bool TempatBoleh(Tim pemilik, string jenis, Vector3 titik) => true;

        public Bangunan Dirikan(Tim pemilik, string jenis, Vector3 titik, IReadOnlyList<Unit> pekerja)
        {
            JumlahDirikan++;
            JenisTerakhir = jenis;
            JumlahPekerja = pekerja.Count;
            return Dunia.BuatBangunan(jenis, pemilik, titik, false);
        }

        public IReadOnlyList<Bangunan> DirikanTembok(Tim pemilik, Vector3 awal, Vector3 akhir, IReadOnlyList<Unit> pekerja) => new Bangunan[0];
        public bool Latih(Bangunan bangunan, string jenisUnit) => false;
        public bool AdaAntrean(Bangunan bangunan) => false;

        // Anggota tambahan IMarkas (ditambah agent markas): tiruan ini tidak memakainya.
        public void BatalLatih(Bangunan bangunan) { }
        public int PopAntrean(Tim pemilik) => 0;
        public IReadOnlyDictionary<string, int> BiayaBangunan(Tim pemilik, string jenis) => new Dictionary<string, int>();
        public IReadOnlyDictionary<string, int> BiayaLatih(Tim pemilik, string jenisUnit) => new Dictionary<string, int>();
        public Tugas BuatTugasBangun(Bangunan bangunan) => null;
        public bool Naik(Unit penembak, Bangunan tembok) => false;
        public void Turun(Unit unit) { }
        public Unit Penghuni(Bangunan tembok) => null;
    }

    /// <summary>Modul tempur tiruan (urutan 30, nama "tempur"): mencatat luka tanpa menerapkannya.</summary>
    [UrutanModul(30, Nama = "tempur", Eksplisit = true)]
    public sealed class TempurTiruan : Inti.Modul, ITempur
    {
        public readonly List<(Entitas target, float luka)> Luka = new List<(Entitas, float)>();

        public float Jangkauan(Unit unit) => 1f;
        public Entitas CariUntuk(Unit unit) => null;
        public void SerangJalan(IReadOnlyList<Unit> kelompok, Vector3 titik) { }
        public void BeriLuka(Entitas target, float luka, Entitas asal) => Luka.Add((target, luka));
    }
}
