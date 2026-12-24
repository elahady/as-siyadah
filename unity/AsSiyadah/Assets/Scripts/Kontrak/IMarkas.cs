using System.Collections.Generic;
using AsSiyadah.Inti;
using UnityEngine;

namespace AsSiyadah.Kontrak
{
    /// <summary>
    /// Kontrak modul markas dan tembok (padanan markas.gd). Pemilik: agent markas; boleh menambah anggota.
    /// Diperoleh dari modul lain lewat <c>Dunia.AmbilModul("markas") as IMarkas</c> (nama kelas modulnya AsSiyadah.Markas.Markas;
    /// jangan menulis <c>using AsSiyadah.Markas</c> lalu <c>Markas</c> di namespace AsSiyadah.*, simpang dengan nama namespace).
    /// </summary>
    public interface IMarkas
    {
        /// <summary>tempat_boleh: apakah bangunan jenis ini boleh didirikan di titik itu oleh tim itu.</summary>
        bool TempatBoleh(Tim pemilik, string jenis, Vector3 titik);

        /// <summary>dirikan: bayar, pasang kerangka, perintahkan pekerja membangun. Mengembalikan bangunan atau null bila gagal.</summary>
        Bangunan Dirikan(Tim pemilik, string jenis, Vector3 titik, IReadOnlyList<Unit> pekerja);

        /// <summary>dirikan_tembok: ruas tembok memanjang dari awal ke akhir.</summary>
        IReadOnlyList<Bangunan> DirikanTembok(Tim pemilik, Vector3 awal, Vector3 akhir, IReadOnlyList<Unit> pekerja);

        /// <summary>latih: tambahkan ke antrean latih bangunan itu (bayar). True bila diterima.</summary>
        bool Latih(Bangunan bangunan, string jenisUnit);

        /// <summary>antrean(b).is_empty() di Godot dibalik: true bila antrean latih bangunan itu berisi.</summary>
        bool AdaAntrean(Bangunan bangunan);

        // ------------------------------------------------------------------ tambahan (dipakai lawan/tampilan/peradaban)

        /// <summary>batal_latih: batalkan pesanan terakhir, biayanya kembali.</summary>
        void BatalLatih(Bangunan bangunan);

        /// <summary>pop_antrean: penduduk yang sedang dipesan di semua antrean milik tim.</summary>
        int PopAntrean(Tim pemilik);

        /// <summary>biaya_bangunan: biaya dasar dikali <c>Tim.Kali("biaya_bangunan")</c>, dibulatkan seperti roundi Godot.</summary>
        IReadOnlyDictionary<string, int> BiayaBangunan(Tim pemilik, string jenis);

        /// <summary>biaya_latih: biaya dasar; minyak dikali <c>Tim.Kali("biaya_minyak")</c>.</summary>
        IReadOnlyDictionary<string, int> BiayaLatih(Tim pemilik, string jenisUnit);

        /// <summary>
        /// Tugas bangun milik markas untuk satu bangunan (warga membangun/memperbaiki; padanan load(TUGAS_MARKAS).new([b])).
        /// Tugas yang dihasilkan bertipe <c>AsSiyadah.Markas.TugasBangun</c> (properti <c>Sasaran</c>).
        /// </summary>
        Tugas BuatTugasBangun(Bangunan bangunan);

        /// <summary>naik: suruh penembak berjalan ke tembok sendiri lalu naik (berlaku juga untuk komputer). False bila tak memenuhi syarat.</summary>
        bool Naik(Unit penembak, Bangunan tembok);

        /// <summary>turun: lepaskan tugas dan turunkan unit dari tembok.</summary>
        void Turun(Unit unit);

        /// <summary>penghuni: penembak yang sedang di atas ruas tembok itu, atau null.</summary>
        Unit Penghuni(Bangunan tembok);
    }
}
