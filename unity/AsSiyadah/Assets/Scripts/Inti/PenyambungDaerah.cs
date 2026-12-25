using System;
using System.Collections.Generic;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Menyambung isi daerah (<see cref="IsiDaerahJatim"/>) dengan graf tetangga (<see cref="TetanggaJatim"/>) menjadi katalog
    /// <see cref="Data.Daerah"/>, lalu menghitung kolom turunan:
    /// <list type="bullet">
    /// <item><b>Tetangga</b>: dari graf, disimetriskan (a tetangga b berarti b tetangga a); isian di entri diabaikan.</item>
    /// <item><b>Tingkat</b>: jarak (BFS) dari daerah awal lewat Tetangga; awal 0, lainnya min(6, jarak), bos 7.</item>
    /// <item><b>Syarat</b>: hanya bos: semua daerah lain yang bisa dicapai dari awal tanpa melewati bos. Daerah kantong
    /// (hanya bisa dicapai lewat bos) direbut sesudah bos, supaya kampanye tidak buntu.</item>
    /// </list>
    /// Urutan katalog: daerah awal dulu, sisanya menurut urutan isi. Kesalahan data (kunci ganda atau tak dikenal, graf tak terhubung,
    /// ciri khas tak sah) dilempar sebagai <see cref="InvalidOperationException"/> berpesan jelas.
    /// </summary>
    public static class PenyambungDaerah
    {
        public const string Awal = "lamongan";
        public const string Bos = "mojokerto";
        public const int TingkatMaks = 6;     // semua daerah biasa
        public const int TingkatBos = 7;

        /// <summary>Jenis ciri khas yang dikenal <c>ModulPeradaban</c> ("" = hanya teks).</summary>
        public static readonly string[] JenisKhas = { "pangan", "emas", "kayu", "batu", "pulih", "amuk", "pasukan", "perkuat" };

        public static Katalog<DataDaerah> Sambung(IReadOnlyList<DataDaerah> isi, IReadOnlyDictionary<string, string[]> tetangga,
            string awal = Awal, string bos = Bos)
        {
            if (isi == null || isi.Count == 0) throw new InvalidOperationException("Daftar daerah kosong.");
            if (tetangga == null) throw new InvalidOperationException("Graf tetangga tidak ada.");
            var peta = new Dictionary<string, DataDaerah>();
            foreach (var d in isi)
            {
                if (d == null || string.IsNullOrEmpty(d.Kunci)) throw new InvalidOperationException("Ada daerah tanpa kunci.");
                if (peta.ContainsKey(d.Kunci)) throw new InvalidOperationException("Kunci daerah ganda: " + d.Kunci);
                peta.Add(d.Kunci, d);
                PeriksaIsi(d);
            }
            if (!peta.ContainsKey(awal)) throw new InvalidOperationException("Daerah awal tidak ada: " + awal);
            if (!peta.ContainsKey(bos)) throw new InvalidOperationException("Daerah bos tidak ada: " + bos);
            if (awal == bos) throw new InvalidOperationException("Daerah awal dan bos tidak boleh sama: " + awal);

            // Graf tetangga: semua kunci harus dikenal, tiap daerah punya daftar, simetris.
            foreach (var kv in tetangga)
            {
                if (!peta.ContainsKey(kv.Key)) throw new InvalidOperationException("Tetangga memuat kunci tak dikenal: " + kv.Key);
                foreach (var t in kv.Value)
                {
                    if (!peta.ContainsKey(t)) throw new InvalidOperationException("Tetangga " + kv.Key + " memuat kunci tak dikenal: " + t);
                    if (t == kv.Key) throw new InvalidOperationException("Daerah bertetangga dengan dirinya sendiri: " + kv.Key);
                }
            }
            var graf = new Dictionary<string, List<string>>();
            foreach (var d in isi)
            {
                if (!tetangga.TryGetValue(d.Kunci, out var daftar))
                    throw new InvalidOperationException("Daerah tidak punya daftar tetangga: " + d.Kunci);
                graf[d.Kunci] = new List<string>(daftar);
            }
            foreach (var d in isi)
                foreach (var t in tetangga[d.Kunci])
                    if (!graf[t].Contains(d.Kunci)) graf[t].Add(d.Kunci);

            // Jarak dari awal (seluruh graf).
            var jarak = Jelajah(graf, awal, null);
            if (jarak.Count < graf.Count)
            {
                var hilang = new List<string>();
                foreach (var d in isi) if (!jarak.ContainsKey(d.Kunci)) hilang.Add(d.Kunci);
                throw new InvalidOperationException("Graf tetangga tidak terhubung dari " + awal + "; tak terjangkau: " + string.Join(", ", hilang));
            }
            // Jangkauan tanpa melewati bos: penentu Syarat bos.
            var tanpaBos = Jelajah(graf, awal, bos);

            var katalog = new Katalog<DataDaerah>();
            var urutan = new List<DataDaerah> { peta[awal] };
            foreach (var d in isi) if (d.Kunci != awal) urutan.Add(d);
            foreach (var d in urutan)
            {
                d.Tetangga = graf[d.Kunci].ToArray();
                d.Tingkat = d.Kunci == awal ? 0 : d.Kunci == bos ? TingkatBos : Math.Min(TingkatMaks, jarak[d.Kunci]);
                if (d.Kunci == bos)
                {
                    var syarat = new List<string>();
                    foreach (var lain in urutan)
                        if (lain.Kunci != bos && tanpaBos.ContainsKey(lain.Kunci)) syarat.Add(lain.Kunci);
                    d.Syarat = syarat.ToArray();
                }
                else d.Syarat = Data.KosongS;
                katalog.Tambah(d.Kunci, d);
            }
            return katalog;
        }

        /// <summary>BFS dari awal; daerah <paramref name="hindari"/> (bila ada) tidak dimasuki. Hasil: kunci menjadi jarak.</summary>
        public static Dictionary<string, int> Jelajah(IReadOnlyDictionary<string, List<string>> graf, string awal, string hindari)
        {
            var jarak = new Dictionary<string, int> { { awal, 0 } };
            var antre = new Queue<string>();
            antre.Enqueue(awal);
            while (antre.Count > 0)
            {
                var k = antre.Dequeue();
                foreach (var t in graf[k])
                {
                    if (t == hindari || jarak.ContainsKey(t)) continue;
                    jarak[t] = jarak[k] + 1;
                    antre.Enqueue(t);
                }
            }
            return jarak;
        }

        private static void PeriksaIsi(DataDaerah d)
        {
            if (d.Bonus == null) d.Bonus = Data.KosongF;
            if (d.Bekal == null) d.Bekal = Data.KosongI;
            if (d.Khas == null) throw new InvalidOperationException("Daerah tanpa ciri khas: " + d.Kunci);
            string jenis = d.Khas.Jenis ?? "";
            if (jenis == "") return;
            if (Array.IndexOf(JenisKhas, jenis) < 0)
                throw new InvalidOperationException("Jenis ciri khas tak dikenal di " + d.Kunci + ": " + jenis);
            bool perluNilai = jenis == "pangan" || jenis == "emas" || jenis == "kayu" || jenis == "batu" || jenis == "pulih";
            if (perluNilai && d.Khas.Nilai <= 0f)
                throw new InvalidOperationException("Ciri khas " + jenis + " di " + d.Kunci + " butuh Nilai > 0.");
        }
    }
}
