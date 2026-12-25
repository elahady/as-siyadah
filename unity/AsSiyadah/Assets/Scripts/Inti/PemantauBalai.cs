using System;
using System.Collections.Generic;
using UnityEngine;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Aturan kepemilikan daerah di medan Jatim (paket D; docs/status-unity/medan-wilayah.md). Modul urutan 45, tidak melakukan
    /// apa-apa di arena (<c>Dunia.Medan</c> false atau <c>Dunia.Wilayah</c> null).
    /// <list type="bullet">
    /// <item><b>Merebut:</b> balai kota penghuni (<c>Tim.Musuh</c>, <c>Daerah != ""</c>) yang runtuh (bukan <c>Dilepas</c>) merebut daerahnya
    /// lewat <c>Wilayah.Rebut</c> (sekali). Akibat tiap daerah direbut: bangunan penghuni di daerah itu yang masih berdiri berpindah ke
    /// pemain (<c>Dunia.AlihkanKepemilikan</c>, darah dihitung ulang dengan pengubah pemain) dan pasukan penghuni di daerah itu menyerah:
    /// <see cref="JedaMenyerah"/> detik kemudian dilepas (<c>Dunia.Lepas</c>, tanpa efek kematian, bukan korban).</item>
    /// <item><b>Segel bos:</b> balai kota Kab. Mojokerto <c>Kebal</c> selama <c>Wilayah.Terkunci</c>; saat 36 daerah terpenuhi segel
    /// dibuka dan pemain diberi tahu. Pemain yang mendekat diberi tahu kemajuan segel (n/36).</item>
    /// <item><b>Menang:</b> <c>Wilayah.Jumlah == 38</c> memanggil <c>Dunia.Akhiri(true)</c>.</item>
    /// </list>
    /// Daerah yang direbut lewat <c>Wilayah.Rebut</c> dari jalur lain (uji, curang) menjalankan akibat yang sama. Entitas penghuni yang
    /// baru dibuat di daerah yang sudah milik pemain (mis. daerah bangun) diperlakukan sama pada langkah fisika berikutnya.
    /// </summary>
    [UrutanModul(45, Nama = "pemantau_balai")]
    public sealed class PemantauBalai : Modul
    {
        public const string JenisBalai = "balai_kota";
        /// <summary>Jarak (m) pemain dari balai bos yang terkunci agar mendapat pesan kemajuan segel.</summary>
        public const float JarakPesanSegel = 30f;
        /// <summary>Jeda (detik) antar pesan segel yang sama.</summary>
        public const float JedaPesanSegel = 30f;

        /// <summary>Detik antara balai runtuh dan pasukan penghuni dilepas. Pasukan yang masih bertempur tetap bertempur selama jeda.</summary>
        public float JedaMenyerah = 5f;

        /// <summary>Bangunan penghuni yang berpindah ke pemain sepanjang permainan.</summary>
        public int BangunanDiambil { get; private set; }
        /// <summary>Unit penghuni yang sudah dilepas karena menyerah (tidak termasuk yang gugur lebih dulu).</summary>
        public int PasukanMenyerah { get; private set; }
        /// <summary>true sesudah segel bos terbuka.</summary>
        public bool SegelTerbuka { get; private set; }

        private struct Menunggu
        {
            public Unit Unit;
            public float Batas;
        }

        private Wilayah _wilayah;
        private Bangunan _balaiBos;
        private readonly List<Menunggu> _menyerah = new List<Menunggu>();
        private readonly List<Entitas> _terlambat = new List<Entitas>();
        private float _tungguPeriksa;
        private float _pesanSegelLagi;

        public override void Pasang()
        {
            _wilayah = Dunia.Wilayah;
            if (!Dunia.Medan || _wilayah == null)
            {
                enabled = false;
                return;
            }
            SegelTerbuka = !_wilayah.Terkunci(PenyambungDaerah.Bos);
            Dunia.EntitasDitambah += Ditambah;
            Dunia.EntitasHilang += Hilang;
            _wilayah.DaerahDirebut += Direbut;
            foreach (var b in Dunia.DaftarBangunan) SegelkanBos(b);
        }

        private void OnDestroy()
        {
            if (_wilayah != null) _wilayah.DaerahDirebut -= Direbut;
            if (Dunia == null) return;
            Dunia.EntitasDitambah -= Ditambah;
            Dunia.EntitasHilang -= Hilang;
        }

        // ------------------------------------------------------------------ peristiwa

        private void Ditambah(Entitas e)
        {
            if (e is Bangunan b) SegelkanBos(b);
            if (e.Tim == Dunia.Musuh && !string.IsNullOrEmpty(e.Daerah) && _wilayah.Milik(e.Daerah))
                _terlambat.Add(e);   // dibuat di daerah yang sudah direbut: diurus di langkah berikutnya (pembuatnya belum selesai)
        }

        private void Hilang(Entitas e)
        {
            if (e.Dilepas) return;   // menyerah atau tidur: bukan keruntuhan
            if (!(e is Bangunan b)) return;
            if (b == _balaiBos) _balaiBos = null;
            if (b.Jenis != JenisBalai || b.Tim != Dunia.Musuh || string.IsNullOrEmpty(b.Daerah)) return;
            _wilayah.Rebut(b.Daerah);   // false bila sudah milik pemain (balai kedua di daerah yang sama): tanpa efek ganda
        }

        private void Direbut(string daerah)
        {
            int bangunan = 0, pasukan = 0;
            foreach (var b in Dunia.DaftarBangunan)
                if (b.Hidup && b.Daerah == daerah && b.Tim == Dunia.Musuh && AmbilAlih(b)) bangunan++;
            foreach (var u in Dunia.DaftarUnit)
                if (u.Hidup && u.Daerah == daerah && u.Tim == Dunia.Musuh && Serahkan(u)) pasukan++;

            string nama = Data.Daerah[daerah].Nama;
            string rincian = bangunan + pasukan > 0
                ? " " + bangunan + " bangunan diambil alih, " + pasukan + " prajurit menyerah."
                : "";
            Dunia.KirimPesan(nama + " kini milikmu!" + rincian + " (" + _wilayah.Jumlah + "/" + Wilayah.Total + ")");

            BukaSegelBila();
            if (_wilayah.Lengkap)
            {
                Dunia.KirimPesan("Seluruh Jawa Timur kini milikmu!");
                Dunia.Akhiri(true);
            }
        }

        // ------------------------------------------------------------------ bangunan berpindah, pasukan menyerah

        /// <summary>
        /// Bangunan penghuni menjadi milik pemain. Dampak (docs/status-unity/medan-wilayah.md): batas penduduk pemain naik menurut jenisnya
        /// (rumah, balai), antrean latih penghuni dibatalkan (Markas), hasil bahan dan serangan menara/barak ikut pemain, darah dihitung ulang
        /// dengan pengubah <c>hp_bangunan</c> pemain (porsi darah sama), <c>Kebal</c> dicabut, sasaran pemain yang sedang menyerangnya dihentikan.
        /// </summary>
        private bool AmbilAlih(Bangunan b)
        {
            float porsi = b.HpMaks > 0f ? b.Hp / b.HpMaks : 1f;
            if (!Dunia.AlihkanKepemilikan(b, Dunia.Pemain)) return false;
            b.Kebal = false;
            b.HpMaks = Data.Bangunan[b.Jenis].Hp * b.Tim.Kali(KunciPengubah.HpBangunan);
            b.Hp = Mathf.Clamp(porsi, 0f, 1f) * b.HpMaks;
            if (b == _balaiBos) _balaiBos = null;
            foreach (var u in Dunia.DaftarUnit)
            {
                if (u.Tim != Dunia.Pemain || !(u.Tugas is AsSiyadah.Tempur.TugasSerang t) || t.Target != b) continue;
                u.BeriTugas(null);
                if (u.Berjalan) u.Berhenti();
            }
            BangunanDiambil++;
            return true;
        }

        private bool Serahkan(Unit u)
        {
            for (int i = 0; i < _menyerah.Count; i++)
                if (_menyerah[i].Unit == u) return false;
            _menyerah.Add(new Menunggu { Unit = u, Batas = Dunia.Waktu + JedaMenyerah });
            return true;
        }

        // ------------------------------------------------------------------ segel bos

        private void SegelkanBos(Bangunan b)
        {
            if (b.Jenis != JenisBalai || b.Daerah != PenyambungDaerah.Bos || b.Tim != Dunia.Musuh) return;
            _balaiBos = b;
            b.Kebal = _wilayah.Terkunci(PenyambungDaerah.Bos);
        }

        private void BukaSegelBila()
        {
            if (SegelTerbuka || _wilayah.Terkunci(PenyambungDaerah.Bos)) return;
            SegelTerbuka = true;
            foreach (var b in Dunia.DaftarBangunan)
                if (b.Jenis == JenisBalai && b.Daerah == PenyambungDaerah.Bos && b.Tim == Dunia.Musuh) b.Kebal = false;
            Dunia.KirimPesan("Segel Kab. Mojokerto terbuka! Balai kota bos kini bisa diserang.");
        }

        /// <summary>Teks pesan segel: "Kab. Mojokerto terkunci: kuasai 36 daerah (n/36)".</summary>
        public string PesanSegel()
        {
            _wilayah.KemajuanSegel(out int terpenuhi, out int total);
            return "Kab. Mojokerto terkunci: kuasai " + total + " daerah (" + terpenuhi + "/" + total + ")";
        }

        // ------------------------------------------------------------------ waktu

        private void FixedUpdate()
        {
            if (Dunia == null || _wilayah == null) return;
            float sekarang = Dunia.Waktu;

            if (_terlambat.Count > 0)
            {
                var daftar = _terlambat.ToArray();
                _terlambat.Clear();
                foreach (var e in daftar)
                {
                    if (e == null || !e.Hidup || e.Tim != Dunia.Musuh) continue;
                    if (e is Bangunan b) AmbilAlih(b);
                    else if (e is Unit u) Serahkan(u);
                }
            }

            for (int i = _menyerah.Count - 1; i >= 0; i--)
            {
                var m = _menyerah[i];
                if (m.Unit == null || !m.Unit.Hidup) { _menyerah.RemoveAt(i); continue; }   // gugur lebih dulu: bukan menyerah
                if (sekarang < m.Batas) continue;
                _menyerah.RemoveAt(i);
                Dunia.Lepas(m.Unit);
                PasukanMenyerah++;
            }

            _tungguPeriksa -= Time.fixedDeltaTime;
            if (_tungguPeriksa > 0f) return;
            _tungguPeriksa = 1f;
            if (SegelTerbuka || _balaiBos == null || !_balaiBos.Hidup || sekarang < _pesanSegelLagi) return;
            foreach (var u in Dunia.DaftarUnit)
            {
                if (!u.Hidup || u.Tim != Dunia.Pemain) continue;
                if (_balaiBos.JarakDari(u.Posisi) > JarakPesanSegel) continue;
                _pesanSegelLagi = sekarang + JedaPesanSegel;
                Dunia.KirimPesan(PesanSegel());
                break;
            }
        }
    }
}
