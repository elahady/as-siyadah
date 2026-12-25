using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Menandai kelas turunan <see cref="Modul"/> agar ditemukan otomatis dan dipasang menurut urutan.
    /// Urutan Godot (utama.gd DAFTAR): ekonomi 10, markas 20, tempur 30, lawan 40, peradaban 50, tampilan 60, suara 70.
    /// Nama modul bawaan = nama kelas huruf kecil (kelas Ekonomi -> "ekonomi"); ubah lewat <see cref="Nama"/>.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class UrutanModulAttribute : Attribute
    {
        public int Urutan { get; }
        /// <summary>Nama modul (kunci di Dunia.AmbilModul(nama)); kosong = nama kelas huruf kecil.</summary>
        public string Nama { get; set; }
        /// <summary>true = jangan dipasang otomatis; hanya lewat PenemuModul.PasangSemua(..., termasukEksplisit: true). Untuk modul uji.</summary>
        public bool Eksplisit { get; set; }

        public UrutanModulAttribute(int urutan) { Urutan = urutan; }
    }

    /// <summary>Penangan klik kanan. Kembalikan true bila perintah sudah ditangani (yang pertama menang).</summary>
    public delegate bool PenanganPerintah(IReadOnlyList<Unit> terpilih, Vector3 titik);

    /// <summary>
    /// Pengisi tombol bawah layar. Tambahkan <see cref="Aksi"/> ke <paramref name="hasil"/> (daftar dipakai ulang tiap segar;
    /// jangan disimpan). Dipanggil ±4 kali per detik.
    /// </summary>
    public delegate void PenyediaAksi(IReadOnlyList<Entitas> terpilih, List<Aksi> hasil);

    /// <summary>Satu tombol di panel bawah (padanan Dictionary {"teks","aktif","info","panggil"}).</summary>
    public sealed class Aksi
    {
        public string Teks;
        public bool Aktif = true;
        public string Info = "";
        /// <summary>Penanda kelompok menu ("" = biasa; "Bangunan khas" = landmark). Panel menampilkan kelompok khas dengan warna lain.</summary>
        public string Kelompok = "";
        public Action Panggil;

        public Aksi(string teks, Action panggil, bool aktif = true, string info = "")
        {
            Teks = teks;
            Panggil = panggil;
            Aktif = aktif;
            Info = info;
        }
    }

    /// <summary>
    /// Dasar modul permainan (padanan modul.gd). Subkelas konkret yang bertanda <see cref="UrutanModulAttribute"/>
    /// ditemukan lewat refleksi dan dibuat oleh <see cref="PenemuModul"/> pada saat pertempuran dimulai; TIDAK ADA daftar pusat
    /// yang perlu disunting. Satu GameObject anak per modul; Anda boleh memakai Awake/Update/FixedUpdate/OnDestroy biasa (Dunia dan Ui sudah terisi sejak Awake).
    /// Urutan FixedUpdate: Dunia (langkah semua unit) lebih dulu, lalu modul menurut urutan buat.
    /// Lihat docs/UNITY-ARSITEKTUR.md.
    /// </summary>
    public abstract class Modul : MonoBehaviour
    {
        /// <summary>Dunia pertempuran (daftar isi, tim, peta, titik sambung).</summary>
        public Dunia Dunia { get; private set; }
        /// <summary>Akar UI uGUI (RectTransform di bawah Canvas, ScaleWithScreenSize 1600x900 mode Expand; ultra lebar tidak terpotong).</summary>
        public RectTransform Ui { get; private set; }
        /// <summary>Nama modul di Dunia.AmbilModul(nama).</summary>
        public string NamaModul { get; internal set; }

        internal void Hubungkan(Dunia dunia, RectTransform ui)
        {
            Dunia = dunia;
            Ui = ui;
        }

        /// <summary>
        /// Dipanggil sekali setelah peta, tim, dan bangunan awal ada (padanan pasang()). Dunia dan Ui sudah terisi;
        /// tidak perlu memanggil base.Pasang().
        /// </summary>
        public virtual void Pasang() { }
    }

    /// <summary>Menemukan dan membuat semua modul lewat refleksi (tanpa daftar pusat).</summary>
    public static class PenemuModul
    {
        public sealed class Temuan
        {
            public Type Tipe;
            public int Urutan;
            public string Nama;
            public bool Eksplisit;
        }

        private static List<Temuan> _cache;
        private static int _jumlahRakitan = -1;

        /// <summary>Semua modul konkret bertanda [UrutanModul], terurut menurut urutan lalu nama. Modul "Eksplisit" hanya ikut bila <paramref name="termasukEksplisit"/>.</summary>
        public static IReadOnlyList<Temuan> Temukan(bool termasukEksplisit = false)
        {
            var semua = TemukanSemua();
            if (termasukEksplisit) return semua;
            var hasil = new List<Temuan>();
            foreach (var t in semua) if (!t.Eksplisit) hasil.Add(t);
            return hasil;
        }

        private static List<Temuan> TemukanSemua()
        {
            int jumlahRakitan = AppDomain.CurrentDomain.GetAssemblies().Length;
            if (_cache != null && jumlahRakitan == _jumlahRakitan) return _cache;
            _jumlahRakitan = jumlahRakitan;
            var hasil = new List<Temuan>();
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                string nama = asm.GetName().Name;
                if (nama.StartsWith("System") || nama.StartsWith("Unity") || nama.StartsWith("mscorlib")
                    || nama.StartsWith("netstandard") || nama.StartsWith("nunit") || nama.StartsWith("Microsoft")
                    || nama.StartsWith("Mono.") || nama.StartsWith("Newtonsoft") || nama.StartsWith("ExCSS"))
                    continue;
                Type[] tipe;
                try { tipe = asm.GetTypes(); }
                catch (ReflectionTypeLoadException e) { tipe = Array.FindAll(e.Types, t => t != null); }
                foreach (var t in tipe)
                {
                    if (t.IsAbstract || !typeof(Modul).IsAssignableFrom(t)) continue;
                    var at = t.GetCustomAttribute<UrutanModulAttribute>(false);
                    if (at == null) continue;
                    hasil.Add(new Temuan
                    {
                        Tipe = t,
                        Urutan = at.Urutan,
                        Nama = string.IsNullOrEmpty(at.Nama) ? t.Name.ToLowerInvariant() : at.Nama,
                        Eksplisit = at.Eksplisit,
                    });
                }
            }
            hasil.Sort((a, b) =>
            {
                int c = a.Urutan.CompareTo(b.Urutan);
                return c != 0 ? c : string.CompareOrdinal(a.Nama, b.Nama);
            });
            _cache = hasil;
            return hasil;
        }

        /// <summary>Buat dan pasang semua modul (atau hanya yang lolos <paramref name="saring"/>) sebagai anak <paramref name="induk"/>.</summary>
        public static List<Modul> PasangSemua(Dunia dunia, RectTransform ui, Transform induk,
            Func<Temuan, bool> saring = null, bool termasukEksplisit = false)
        {
            var dibuat = new List<Modul>();
            foreach (var t in Temukan(termasukEksplisit))
            {
                if (saring != null && !saring(t)) continue;
                // Dibuat nonaktif dulu supaya Awake modul baru berjalan setelah Dunia/Ui terisi.
                var go = new GameObject(t.Nama);
                go.SetActive(false);
                go.transform.SetParent(induk, false);
                var m = (Modul)go.AddComponent(t.Tipe);
                m.NamaModul = t.Nama;
                m.Hubungkan(dunia, ui);
                dunia.DaftarkanModul(t.Nama, m);
                go.SetActive(true);
                dibuat.Add(m);
                m.Pasang();
            }
            return dibuat;
        }
    }
}
