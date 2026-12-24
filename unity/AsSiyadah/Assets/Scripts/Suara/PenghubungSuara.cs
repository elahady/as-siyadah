using System;
using UnityEngine;

namespace AsSiyadah.Suara
{
    /// <summary>
    /// Kelas penghubung tipis antara dunia permainan dan <see cref="PemutarSuara"/> (BELUM dihubungkan ke Dunia).
    /// Agent tampilan/HUD cukup membuat satu <c>PenghubungSuara</c> dan menyambungkan event-event berikut.
    ///
    /// Pemetaan sinyal Godot ke metode di sini (semua nama peristiwa ada di <see cref="NamaPeristiwa"/>; tabel
    /// peristiwa -> klip, dB, jeda ada di <see cref="PetaBunyi.Peta"/>):
    /// <list type="table">
    /// <item><term><c>tampilan.peristiwa(nama, posisi)</c></term><description><see cref="Peristiwa"/>: <c>tampilan.Peristiwa += penghubung.Peristiwa;</c>
    ///   (pukul, tembak, meriam, kena_unit, kena_bangunan, mati_unit, runtuh, ledak, bangun, tebang, tambang, petik,
    ///   selesai_bangun, latih; <c>nuklir_luncur</c> menyalakan sirene dan peringatan, <c>nuklir_ledak</c> mematikan sirene dan
    ///   membunyikan ledakan nuklir)</description></item>
    /// <item><term><c>dunia.pesan(teks)</c></term><description><see cref="Pesan"/></description></item>
    /// <item><term><c>dunia.selesai(menang)</c></term><description><see cref="Selesai"/></description></item>
    /// <item><term><c>BaseButton.pressed</c></term><description><see cref="TombolDitekan"/> (klik)</description></item>
    /// <item><term>jumlah unit terpilih berubah</term><description><see cref="JumlahTerpilih"/> ("pilih" saat bertambah)</description></item>
    /// <item><term>klik kanan dengan unit terpilih</term><description><see cref="PerintahDiberikan"/></description></item>
    /// <item><term>status pertempuran dari HUD/Dunia (opsional)</term><description><see cref="Tempur"/>, <see cref="Sirene"/></description></item>
    /// <item><term>HUD menampilkan status musik</term><description><c>Pemutar.Mati</c> / <c>Pemutar.Bisu</c>, event <c>MusikBerubah</c>/<c>PesanStatus</c></description></item>
    /// </list>
    /// Contoh: <code>var suara = new PenghubungSuara(pemutar); tampilan.Peristiwa += suara.Peristiwa; dunia.Pesan += suara.Pesan; dunia.Selesai += suara.Selesai;</code>
    /// </summary>
    public sealed class PenghubungSuara
    {
        public PemutarSuara Pemutar { get; }

        public PenghubungSuara(PemutarSuara pemutar)
        {
            Pemutar = pemutar ?? throw new ArgumentNullException(nameof(pemutar));
        }

        /// <summary>Cocok untuk <c>event Action&lt;string, Vector3&gt; Peristiwa</c> modul tampilan.</summary>
        public void Peristiwa(string nama, Vector3 posisi) => Pemutar.Bunyikan(nama, posisi);

        /// <summary>Cocok untuk <c>event Action&lt;string&gt; Pesan</c> dunia.</summary>
        public void Pesan(string teks) => Pemutar.Pesan(teks);

        /// <summary>Cocok untuk <c>event Action&lt;bool&gt; Selesai</c> dunia (argumen: pemain menang).</summary>
        public void Selesai(bool menang) => Pemutar.Akhir(menang);

        public void TombolDitekan() => Pemutar.BunyiTombol();

        public void JumlahTerpilih(int jumlah) => Pemutar.JumlahTerpilih(jumlah);

        public void PerintahDiberikan() => Pemutar.PerintahDiberikan();

        public void Tempur(bool aktif) => Pemutar.SetTempur(aktif);

        public void Sirene(bool aktif) => Pemutar.SetSirene(aktif);

        /// <summary>Semua nama peristiwa yang dibunyikan <see cref="Peristiwa"/> lewat pemetaan (14 nama) ditambah dua nuklir.</summary>
        public static string[] PeristiwaDikenal()
        {
            var daftar = new System.Collections.Generic.List<string>(PetaBunyi.Peta.Keys)
            {
                NamaPeristiwa.NuklirLuncur,
                NamaPeristiwa.NuklirLedak,
            };
            return daftar.ToArray();
        }
    }
}
