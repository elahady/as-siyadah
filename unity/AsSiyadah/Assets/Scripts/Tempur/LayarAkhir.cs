using System;
using AsSiyadah.Dialog;
using AsSiyadah.Inti;
using UnityEngine;

namespace AsSiyadah.Tempur
{
    /// <summary>
    /// Layar MENANG / KALAH dengan tombol "Main lagi" (padanan _tampilkan_akhir di tempur.gd). Tampilannya memakai <see cref="DialogHasil"/>
    /// (bingkai bersudut futuristik); kelas ini hanya mengurus data, nama akar, dan aksi tombol.
    /// Akar "LayarAkhir" dan dialognya tidak menelan klik di luar kotak (tirai mati), supaya modul peradaban bisa memasang
    /// tombolnya di atas peta. Susunan: <c>LayarAkhir/DialogHasil/Kotak/{Judul, Subjudul, Tabel/Baris_n/{Label,Nilai}, MainLagi, Kembali}</c>.
    /// </summary>
    public static class LayarAkhir
    {
        public const string Nama = "LayarAkhir";
        /// <summary>Jalur anak dari akar <see cref="Nama"/>: kotak dialog (induk judul, tabel, tombol).</summary>
        public const string JalurKotak = DialogHasil.NamaAkar + "/Kotak";
        public const string NamaMainLagi = "MainLagi";
        public const string NamaKembali = "Kembali";

        /// <summary>Arena/kampanye: judul, statistik waktu dan unit hilang (bila <paramref name="hasil"/> ada), dan tombol "Main lagi".</summary>
        public static RectTransform Buat(RectTransform ui, bool menang, bool adaKampanye, HasilAkhir hasil = null)
        {
            var layar = BuatAkar(ui);
            var baris = hasil == null
                ? new (string Label, string Nilai)[0]
                : new[] { Huruf(hasil.Baris()[0]), Huruf(hasil.Baris()[1]) };
            var tombol = new[] { new TombolDialog(NamaMainLagi, "Main lagi", Sesi.KePertempuran, true) };
            DialogHasil.Tampilkan(layar, menang ? DialogHasil.Tema.Menang : DialogHasil.Tema.Kalah, menang ? "MENANG" : "KALAH",
                Subjudul(menang, null), baris, tombol, false);
            return layar;
        }

        // ------------------------------------------------------------------ medan Jatim

        /// <summary>
        /// Layar akhir medan Jatim: judul, statistik (<see cref="HasilAkhir.Baris"/>), tombol "Main lagi" (<paramref name="ulangi"/>) dan,
        /// bila <paramref name="kembali"/> tidak null, tombol "Kembali ke peta" (Jatim memberi <c>Sesi.KeKampanye</c>: peta kampanye = pintasan ke medan Jatim).
        /// </summary>
        public static RectTransform Tampilkan(RectTransform ui, HasilAkhir hasil, Action kembali, Action ulangi)
        {
            var layar = BuatAkar(ui);
            var data = hasil.Baris();
            var baris = new (string Label, string Nilai)[data.Length];
            for (int i = 0; i < data.Length; i++) baris[i] = Huruf(data[i]);
            var tombol = new System.Collections.Generic.List<TombolDialog> { new TombolDialog(NamaMainLagi, "Main lagi", ulangi, true) };
            if (kembali != null) tombol.Add(new TombolDialog(NamaKembali, "Kembali ke peta", kembali));
            DialogHasil.Tampilkan(layar, hasil.Menang ? DialogHasil.Tema.Menang : DialogHasil.Tema.Kalah, hasil.Judul,
                Subjudul(hasil.Menang, hasil), baris, tombol, false);
            return layar;
        }

        private static RectTransform BuatAkar(RectTransform ui)
        {
            var go = new GameObject(Nama, typeof(RectTransform));
            var layar = go.GetComponent<RectTransform>();
            layar.SetParent(ui, false);
            layar.anchorMin = Vector2.zero;
            layar.anchorMax = Vector2.one;
            layar.offsetMin = Vector2.zero;
            layar.offsetMax = Vector2.zero;
            return layar;
        }

        private static (string Label, string Nilai) Huruf((string Label, string Nilai) b) => (b.Label.ToUpperInvariant(), b.Nilai);

        private static string Subjudul(bool menang, HasilAkhir hasil)
        {
            if (!menang) return "MISI GAGAL // PASUKAN HABIS";
            return hasil != null ? "MISI SELESAI // " + hasil.DaerahTotal + " DAERAH" : "MISI SELESAI";
        }
    }
}
