using System.Collections.Generic;
using UnityEngine;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Isi data 38 kabupaten/kota Jawa Timur. Tetangga, Tingkat, dan Syarat sengaja tidak diisi di sini
    /// (disambung di Data.cs dari TetanggaJatim). Urutan = urutan katalog kampanye:
    /// lamongan lebih dulu, lalu lingkar tetangganya, lalu menyebar menurut wilayah budaya
    /// (Arek, Mataraman, Tapal Kuda, Madura), dan Kabupaten Mojokerto (bos akhir) paling belakang.
    /// Penjelasan tiap daerah dan tingkat keyakinan faktanya: docs/DAERAH-JATIM.md.
    /// </summary>
    public static class IsiDaerahJatim
    {
        private static Dictionary<string, int> B(params (string, int)[] isi)
        {
            var d = new Dictionary<string, int>();
            foreach (var (k, v) in isi) d[k] = v;
            return d;
        }

        private static Dictionary<string, float> F(params (string, float)[] isi)
        {
            var d = new Dictionary<string, float>();
            foreach (var (k, v) in isi) d[k] = v;
            return d;
        }

        private static DataKhas K(string nama, string info, string jenis, float nilai = 0.0f)
            => new DataKhas { Nama = nama, Info = info, Jenis = jenis, Nilai = nilai };

        private static DataDaerah D(string kunci, string nama, string komoditas, string cerita,
            (string, float) bonus, Color warna, int minyak, Dictionary<string, int> bekal, DataKhas khas)
            => new DataDaerah
            {
                Kunci = kunci, Nama = nama, Komoditas = komoditas, Cerita = cerita,
                Bonus = F(bonus), Warna = warna, Minyak = minyak, Bekal = bekal, Khas = khas,
            };

        /// <summary>Membuat daftar baru 38 daerah (urutan katalog). Isi Tetangga/Tingkat/Syarat dilakukan penyambung.</summary>
        public static List<DataDaerah> Buat()
        {
            return new List<DataDaerah>
            {
                // ---- Enam daerah awal (dipindah persis dari Data.cs) ----
                D("lamongan", "Lamongan", "Lele dan bandeng", "Joko Tingkir", ("latih", 1.25f), new Color(0.1f, 0.55f, 0.3f), 0, B(),
                    K("Tambak Lele", "Tambak menghasilkan pangan terus-menerus.", "pangan", 0.5f)),
                D("tuban", "Tuban", "Siwalan", "Ranggalawe", ("pulih", 2.0f), new Color(0.15f, 0.35f, 0.75f), 600, B(("pangan", 100), ("kayu", 50)),
                    K("Amuk Ranggalawe", "Begitu bangunannya rusak parah, serangan naik 30%.", "amuk")),
                D("gresik", "Gresik", "Semen", "Nyai Ageng Pinatih", ("hp_bangunan", 1.3f), new Color(0.75f, 0.65f, 0.15f), 600, B(("batu", 150), ("emas", 50)),
                    K("Bandar Dagang", "Pelabuhan dagang menghasilkan emas terus-menerus.", "emas", 1.0f)),
                D("bojonegoro", "Bojonegoro", "Jati", "Angling Dharma", ("biaya_bangunan", 0.8f), new Color(0.5f, 0.3f, 0.12f), 2000, B(("kayu", 150), ("minyak", 100)),
                    K("Aji Angling Dharma", "Pasukan memulihkan diri perlahan.", "pulih", 1.5f)),
                D("jombang", "Jombang", "Tebu", "Kebo Kicak", ("biaya_minyak", 0.75f), new Color(0.35f, 0.65f, 0.2f), 800, B(("pangan", 200)),
                    K("Seruduk Kebo Kicak", "Pasukan lebih cepat dan lebih tahan.", "perkuat")),

                // ---- Arek dan sekitar Surabaya ----
                D("surabaya", "Surabaya", "Pelabuhan dan galangan kapal", "Bung Tomo dan 10 November", ("kumpul", 1.2f), new Color(0.6f, 0.2f, 0.85f), 200, B(("emas", 100), ("batu", 50)),
                    K("Semangat Arek Suroboyo", "Begitu ada bangunan rusak parah, serangan pasukan naik.", "amuk")),
                D("sidoarjo", "Sidoarjo", "Udang dan bandeng", "Candi Pari", ("biaya_minyak", 0.85f), new Color(0.9f, 0.15f, 0.9f), 500, B(("pangan", 100), ("minyak", 50)),
                    K("Tambak Udang", "Tambak udang dan bandeng menghasilkan pangan 0,4 per detik.", "pangan", 0.4f)),
                D("kota_mojokerto", "Kota Mojokerto", "Onde-onde", "Raden Wijaya", ("biaya_bangunan", 0.9f), new Color(0.85f, 0.45f, 0.9f), 0, B(("batu", 100), ("emas", 30)),
                    K("Bata Merah Majapahit", "Tungku bata merah menghasilkan batu 0,4 per detik.", "batu", 0.4f)),

                // ---- Mataraman barat ----
                D("nganjuk", "Nganjuk", "Bawang merah", "Mpu Sindok", ("kumpul", 1.15f), new Color(0.6f, 0.9f, 0.45f), 0, B(("pangan", 150), ("emas", 50)),
                    K("Pasar Bawang Merah", "Perdagangan bawang merah menghasilkan emas 0,4 per detik.", "emas", 0.4f)),
                D("ngawi", "Ngawi", "Padi", "Manusia Trinil", ("hp_bangunan", 1.2f), new Color(0.15f, 0.9f, 0.3f), 0, B(("pangan", 150), ("kayu", 50)),
                    K("Lumbung Padi", "Sawah luas menghasilkan pangan 0,5 per detik.", "pangan", 0.5f)),
                D("magetan", "Magetan", "Kerajinan kulit", "Telaga Sarangan", ("pulih", 1.5f), new Color(0.35f, 0.8f, 0.45f), 0, B(("kayu", 100), ("pangan", 50)),
                    K("Udara Sejuk Sarangan", "Pasukan pulih 0,8 hp per detik berkat udara sejuk Lawu.", "pulih", 0.8f)),
                D("madiun", "Kab. Madiun", "Padi dan jati", "Raden Ronggo Prawirodirdjo", ("biaya_bangunan", 0.85f), new Color(0.15f, 0.9f, 0.65f), 0, B(("kayu", 150), ("pangan", 50)),
                    K("Hutan Jati Madiun", "Hutan jati menghasilkan kayu 0,5 per detik.", "kayu", 0.5f)),
                D("kota_madiun", "Kota Madiun", "Kereta api", "Retno Dumilah", ("serang", 1.1f), new Color(0.4f, 0.85f, 0.7f), 0, B(("batu", 100), ("emas", 100)),
                    K("Pabrik Kereta Api", "Pasukan baru lebih cepat dan lebih tahan berkat rekayasa pabrik kereta.", "perkuat")),
                D("ponorogo", "Ponorogo", "Sate dan topeng Reog", "Warok dan Reog", ("latih", 1.15f), new Color(0.15f, 0.65f, 0.55f), 0, B(("pangan", 100), ("emas", 50)),
                    K("Warok Ponorogo", "Prajurit warok yang tangguh datang berkala.", "pasukan")),
                D("pacitan", "Pacitan", "Hasil laut", "Budaya Pacitan purba", ("hp_bangunan", 1.2f), new Color(0.55f, 0.9f, 0.9f), 0, B(("batu", 150), ("pangan", 50)),
                    K("Karst Gunung Sewu", "Tebing kapur menghasilkan batu 0,5 per detik.", "batu", 0.5f)),

                // ---- Mataraman selatan dan Kediri raya ----
                D("kediri", "Kab. Kediri", "Tebu", "Prabu Jayabaya", ("biaya_bangunan", 0.9f), new Color(0.4f, 0.6f, 0.6f), 0, B(("pangan", 200)),
                    K("Tanah Subur Kelud", "Tanah vulkanik Kelud menghasilkan pangan 0,5 per detik.", "pangan", 0.5f)),
                D("kota_kediri", "Kota Kediri", "Rokok kretek dan tahu", "Dewi Kilisuci", ("kumpul", 1.2f), new Color(0.2f, 0.9f, 0.9f), 0, B(("emas", 150), ("pangan", 50)),
                    K("Pabrik Kretek", "Pabrik kretek menghasilkan emas 0,8 per detik.", "emas", 0.8f)),
                D("tulungagung", "Tulungagung", "Marmer", "Gayatri Rajapatni", ("hp_bangunan", 1.25f), new Color(0.25f, 0.65f, 0.9f), 0, B(("batu", 200), ("emas", 50)),
                    K("Tambang Marmer", "Tambang marmer menghasilkan batu 0,8 per detik.", "batu", 0.8f)),
                D("trenggalek", "Trenggalek", "Cengkih", "Menak Sopal", ("pulih", 1.4f), new Color(0.5f, 0.65f, 0.8f), 0, B(("kayu", 100), ("emas", 50)),
                    K("Hutan Rakyat Trenggalek", "Hutan rakyat menghasilkan kayu 0,4 per detik.", "kayu", 0.4f)),
                D("blitar", "Kab. Blitar", "Telur ayam", "Candi Penataran", ("kumpul", 1.2f), new Color(0.3f, 0.4f, 0.9f), 0, B(("pangan", 200), ("emas", 50)),
                    K("Peternakan Ayam Petelur", "Peternakan ayam petelur menghasilkan pangan 0,6 per detik.", "pangan", 0.6f)),
                D("kota_blitar", "Kota Blitar", "Wisata sejarah", "Bung Karno", ("latih", 1.15f), new Color(0.4f, 0.35f, 0.7f), 0, B(("emas", 100), ("pangan", 50)),
                    K("Ziarah Makam Proklamator", "Peziarah dan wisatawan menghasilkan emas 0,5 per detik.", "emas", 0.5f)),

                // ---- Malang raya dan Pasuruan ----
                D("malang", "Kab. Malang", "Kopi dan tebu", "Ken Arok dan Singasari", ("serang", 1.15f), new Color(0.55f, 0.45f, 0.9f), 0, B(("pangan", 100), ("emas", 100)),
                    K("Kebun Kopi Dampit", "Perkebunan kopi menghasilkan emas 0,5 per detik.", "emas", 0.5f)),
                D("kota_malang", "Kota Malang", "Keripik tempe", "Kerajaan Kanjuruhan", ("latih", 1.2f), new Color(0.7f, 0.45f, 0.7f), 0, B(("emas", 100), ("pangan", 100)),
                    K("Sentra Keripik Tempe", "Sentra keripik tempe menghasilkan pangan 0,4 per detik.", "pangan", 0.4f)),
                D("kota_batu", "Kota Batu", "Apel", "Candi Songgoriti", ("pulih", 1.75f), new Color(0.9f, 0.35f, 0.7f), 0, B(("pangan", 150), ("emas", 50)),
                    K("Sejuknya Kota Batu", "Pasukan pulih 1 hp per detik berkat udara sejuk pegunungan.", "pulih", 1.0f)),
                D("pasuruan", "Kab. Pasuruan", "Kawasan industri", "Candi Jawi", ("biaya_bangunan", 0.9f), new Color(0.6f, 0.25f, 0.55f), 100, B(("emas", 100), ("batu", 100)),
                    K("Kawasan Industri", "Kawasan industri menghasilkan emas 0,7 per detik.", "emas", 0.7f)),
                D("kota_pasuruan", "Kota Pasuruan", "Perdagangan pelabuhan", "Untung Suropati", ("latih", 1.15f), new Color(0.9f, 0.15f, 0.6f), 0, B(("emas", 100), ("pangan", 50)),
                    K("Laskar Surapati", "Prajurit laskar yang tangguh datang berkala.", "pasukan")),

                // ---- Tapal Kuda ----
                D("probolinggo", "Kab. Probolinggo", "Listrik Paiton", "Roro Anteng dan Joko Seger", ("biaya_minyak", 0.8f), new Color(0.75f, 0.4f, 0.15f), 100, B(("pangan", 100), ("batu", 50)),
                    K("Berkah Gunung Bromo", "Pasukan pulih 1,2 hp per detik berkat udara pegunungan Tengger.", "pulih", 1.2f)),
                D("kota_probolinggo", "Kota Probolinggo", "Mangga dan anggur", "Pelabuhan Tanjung Tembaga", ("kumpul", 1.1f), new Color(0.9f, 0.6f, 0.3f), 0, B(("pangan", 150), ("emas", 50)),
                    K("Kebun Mangga dan Anggur", "Kebun mangga dan anggur menghasilkan pangan 0,5 per detik.", "pangan", 0.5f)),
                D("lumajang", "Lumajang", "Pisang", "Arya Wiraraja", ("biaya_bangunan", 0.85f), new Color(0.55f, 0.7f, 0.3f), 0, B(("batu", 150), ("pangan", 100)),
                    K("Pasir Semeru", "Penambangan pasir dan batu Semeru menghasilkan batu 0,6 per detik.", "batu", 0.6f)),
                D("jember", "Jember", "Tembakau", "Legenda Watu Ulo", ("kumpul", 1.15f), new Color(0.9f, 0.8f, 0.4f), 0, B(("emas", 150), ("pangan", 100)),
                    K("Lelang Tembakau", "Lelang tembakau menghasilkan emas 0,8 per detik.", "emas", 0.8f)),
                D("bondowoso", "Bondowoso", "Tape dan kopi", "Megalit Bondowoso", ("hp_bangunan", 1.15f), new Color(0.65f, 0.5f, 0.4f), 0, B(("pangan", 100), ("kayu", 100)),
                    K("Dapur Tape Bondowoso", "Pengolahan tape menghasilkan pangan 0,4 per detik.", "pangan", 0.4f)),
                D("situbondo", "Situbondo", "Tebu", "Taman Nasional Baluran", ("serang", 1.1f), new Color(0.8f, 0.9f, 0.15f), 0, B(("pangan", 100), ("kayu", 100)),
                    K("Hutan Baluran", "Hutan Baluran menghasilkan kayu 0,4 per detik.", "kayu", 0.4f)),
                D("banyuwangi", "Banyuwangi", "Buah naga dan kopi", "Blambangan", ("serang", 1.2f), new Color(0.55f, 0.9f, 0.15f), 0, B(("pangan", 150), ("kayu", 100)),
                    K("Puputan Bayu", "Begitu ada bangunan rusak parah, serangan pasukan naik.", "amuk")),

                // ---- Madura ----
                D("bangkalan", "Bangkalan", "Batik gentongan", "Syaikhona Kholil", ("biaya_minyak", 0.85f), new Color(0.9f, 0.15f, 0.2f), 300, B(("emas", 100), ("pangan", 50), ("minyak", 50)),
                    K("Batik Gentongan", "Perajin batik gentongan menghasilkan emas 0,5 per detik.", "emas", 0.5f)),
                D("sampang", "Sampang", "Garam", "Trunojoyo", ("biaya_minyak", 0.8f), new Color(0.9f, 0.35f, 0.35f), 300, B(("emas", 100), ("pangan", 50), ("minyak", 50)),
                    K("Ladang Garam", "Ladang garam menghasilkan emas 0,5 per detik.", "emas", 0.5f)),
                D("pamekasan", "Pamekasan", "Batik tulis", "Ronggosukowati", ("latih", 1.1f), new Color(0.9f, 0.6f, 0.65f), 100, B(("emas", 100), ("pangan", 100)),
                    K("Karapan Sapi", "Semangat karapan sapi membuat pasukan baru lebih cepat dan lebih tahan.", "perkuat")),
                D("sumenep", "Sumenep", "Keris dan gas alam", "Joko Tole", ("serang", 1.15f), new Color(0.7f, 0.25f, 0.35f), 600, B(("batu", 100), ("emas", 100), ("minyak", 50)),
                    K("Tambang Kapur", "Tambang batu kapur menghasilkan batu 0,5 per detik.", "batu", 0.5f)),

                // ---- Bos akhir ----
                D("mojokerto", "Mojokerto", "Cor kuningan", "Majapahit dan Gajah Mada", ("serang", 1.2f), new Color(0.7f, 0.15f, 0.1f), 1000, B(("emas", 200)),
                    K("Sumpah Palapa", "Pasukan Bhayangkara datang berkala.", "pasukan")),
            };
        }
    }
}
