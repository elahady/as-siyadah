using System;
using System.Collections.Generic;
using UnityEngine;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Daftar semua isi pertempuran dan titik sambung antar modul (padanan dunia.gd).
    /// Singleton per adegan pertempuran, dibuat oleh <see cref="Utama"/>; modul menerimanya lewat <c>Modul.Dunia</c>.
    /// GameObject Dunia adalah induk semua unit, bangunan, dan sumber (modul boleh menambah anak sendiri).
    /// FixedUpdate Dunia (urutan eksekusi -100, 60 kali per detik) menjalankan langkah semua unit lebih dulu daripada modul.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class Dunia : MonoBehaviour
    {
        // ------------------------------------------------------------ sinyal Godot -> event
        public event Action<Entitas> EntitasDitambah;
        public event Action<Entitas> EntitasHilang;
        /// <summary>Pesan singkat ke pemain (padanan sinyal pesan). Pancarkan lewat <see cref="KirimPesan"/>.</summary>
        public event Action<string> Pesan;
        /// <summary>Pertempuran berakhir; parameter: pemain menang?</summary>
        public event Action<bool> Selesai;

        // ------------------------------------------------------------ isi
        public Peta Peta;
        /// <summary>Kamera RTS dan seleksi; diisi Utama (null pada dunia uji yang tak memakainya).</summary>
        public KameraRts Kamera;
        public Pilihan Pilihan;
        /// <summary>Akar UI uGUI (sama dengan <c>Modul.Ui</c>). Null pada dunia uji tanpa UI.</summary>
        public RectTransform UiAkar;

        /// <summary>Dua tim: indeks <see cref="Tim.Pemain"/> dan <see cref="Tim.Musuh"/>.</summary>
        public Tim[] DaftarTim = new Tim[0];
        public readonly DaftarAman<Unit> DaftarUnit = new DaftarAman<Unit>();
        public readonly DaftarAman<Bangunan> DaftarBangunan = new DaftarAman<Bangunan>();
        public readonly DaftarAman<SumberDaya> DaftarSumber = new DaftarAman<SumberDaya>();
        public bool Berakhir;

        /// <summary>Waktu permainan (detik) = jumlah langkah fisika tetap. Berhenti saat Time.timeScale = 0.</summary>
        public float Waktu { get; private set; }

        // ------------------------------------------------------------ titik sambung
        /// <summary>Klik kanan: yang pertama mengembalikan true menang; bila tak ada, unit berjalan biasa (PerintahKelompok).</summary>
        public readonly List<PenanganPerintah> PenanganPerintah = new List<PenanganPerintah>();
        /// <summary>Tombol bawah layar. Setiap penyedia menambahkan Aksi ke daftar hasil.</summary>
        public readonly List<PenyediaAksi> PenyediaAksi = new List<PenyediaAksi>();

        private readonly Dictionary<string, Modul> _modul = new Dictionary<string, Modul>();

        public Tim Pemain => DaftarTim[Tim.Pemain];
        public Tim Musuh => DaftarTim[Tim.Musuh];

        // ------------------------------------------------------------ modul
        internal void DaftarkanModul(string nama, Modul m) => _modul[nama] = m;

        /// <summary>Modul menurut nama ("tempur"), atau null. Modul yang lebih awal (urutan lebih kecil) sudah terpasang.</summary>
        public Modul AmbilModul(string nama) => _modul.TryGetValue(nama, out var m) ? m : null;

        /// <summary>Modul menurut tipe, atau null.</summary>
        public T AmbilModul<T>() where T : Modul
        {
            foreach (var m in _modul.Values) if (m is T t) return t;
            return null;
        }

        public IReadOnlyDictionary<string, Modul> SemuaModul => _modul;

        // ------------------------------------------------------------ pembuatan isi
        public Unit BuatUnit(string jenis, Tim pemilik, Vector3 titik)
        {
            var go = new GameObject("Unit_" + jenis);
            go.transform.SetParent(transform, false);
            var pos = Peta.Siap ? Peta.TitikJalan(titik) : titik;
            pos.y = 0f;
            go.transform.position = pos;
            var u = go.AddComponent<Unit>();
            u.Pasang(Peta, pemilik.Warna, jenis, pemilik);
            DaftarUnit.Tambah(u);
            pemilik.Pop += Data.Unit[jenis].Pop;
            pemilik.PancarkanBerubah();
            u.Mati += Hilang;
            EntitasDitambah?.Invoke(u);
            return u;
        }

        public Bangunan BuatBangunan(string jenis, Tim pemilik, Vector3 titik, bool sudahJadi = true)
        {
            var go = new GameObject("Bangunan_" + jenis);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(titik.x, 0f, titik.z);
            var b = go.AddComponent<Bangunan>();
            b.Pasang(jenis, pemilik, sudahJadi);
            DaftarBangunan.Tambah(b);
            Peta.TambahRintangan(b.Alas());
            b.Mati += Hilang;
            if (sudahJadi) TambahBatas(b);
            else b.Rampung += TambahBatas;
            EntitasDitambah?.Invoke(b);
            return b;
        }

        public SumberDaya BuatSumber(string bahan, Vector3 titik, int jumlah)
        {
            var go = new GameObject("Sumber_" + bahan);
            go.transform.SetParent(transform, false);
            go.transform.position = titik;
            var s = go.AddComponent<SumberDaya>();
            s.Pasang(bahan, jumlah);
            DaftarSumber.Tambah(s);
            s.Habis += x => DaftarSumber.Hapus(x);
            return s;
        }

        // ------------------------------------------------------------ kueri
        /// <summary>Unit dan bangunan (daftar baru; hindari di jalur panas, pakai DaftarUnit/DaftarBangunan).</summary>
        public List<Entitas> SemuaEntitas()
        {
            var semua = new List<Entitas>(DaftarUnit.Count + DaftarBangunan.Count);
            foreach (var u in DaftarUnit) semua.Add(u);
            foreach (var b in DaftarBangunan) semua.Add(b);
            return semua;
        }

        /// <summary>Entitas musuh (bagi "pihak") terdekat dalam radius, atau null. Tanpa alokasi. Unit lebih dulu diperiksa daripada bangunan (kalau sama jauh, unit menang).</summary>
        public Entitas MusuhTerdekat(Tim pihak, Vector3 titik, float jarakMaks = float.PositiveInfinity)
        {
            Entitas hasil = null;
            float terbaik = jarakMaks;
            foreach (var u in DaftarUnit)
            {
                if (!u.Hidup || u.Tim == pihak) continue;
                float d = u.JarakDari(titik);
                if (d < terbaik) { terbaik = d; hasil = u; }
            }
            foreach (var b in DaftarBangunan)
            {
                if (!b.Hidup || b.Tim == pihak) continue;
                float d = b.JarakDari(titik);
                if (d < terbaik) { terbaik = d; hasil = b; }
            }
            return hasil;
        }

        // ------------------------------------------------------------ alur permainan
        public void KirimPesan(string teks) => Pesan?.Invoke(teks);

        public void Akhiri(bool pemainMenang)
        {
            if (Berakhir) return;
            Berakhir = true;
            Selesai?.Invoke(pemainMenang);
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Waktu += dt;
            foreach (var u in DaftarUnit)
                if (u != null && u.Hidup) u.Langkah(dt);
        }

        private void TambahBatas(Bangunan b)
        {
            b.Tim.PopBatas = Mathf.Min(Data.PopMaks, b.Tim.PopBatas + Data.Bangunan[b.Jenis].Pop);
            b.Tim.PancarkanBerubah();
        }

        private void Hilang(Entitas e)
        {
            if (e is Unit u)
            {
                DaftarUnit.Hapus(u);
                e.Tim.Pop -= Data.Unit[e.Jenis].Pop;
            }
            else
            {
                var b = (Bangunan)e;
                DaftarBangunan.Hapus(b);
                Peta.HapusRintangan(b.Alas());
                if (b.Selesai())
                    b.Tim.PopBatas = Mathf.Max(0, b.Tim.PopBatas - Data.Bangunan[b.Jenis].Pop);
            }
            e.Tim.PancarkanBerubah();
            EntitasHilang?.Invoke(e);
        }
    }
}
