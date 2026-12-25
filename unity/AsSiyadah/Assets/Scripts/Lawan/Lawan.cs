using System;
using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kontrak;
using UnityEngine;
using Random = UnityEngine.Random;

namespace AsSiyadah.Lawan
{
    /// <summary>
    /// Tahap 5: lawan komputer (padanan skrip/modul/lawan.gd). Mengumpulkan, membangun, melatih, meriset, lalu menyerang bergelombang.
    /// Memakai modul ekonomi/markas/tempur/peradaban lewat antarmuka kontrak (<c>Dunia.AmbilModul("nama") as IX</c>) bila ada;
    /// bila tidak, punya cadangan sendiri (pasokan, bangun, latih, bangunan khas, jalan biasa).
    /// Angka dan urutan keputusan persis Godot; satu keputusan per <see cref="Selang"/> detik.
    /// </summary>
    [UrutanModul(40)]
    public sealed class Lawan : Modul
    {
        public const double Selang = 1.0;               // detik antar keputusan
        public const int BarisWarga = 8;
        public const double SeranganMin = 180.0;        // serangan pertama tidak pernah lebih cepat dari ini
        public const float JarakBahaya = 20f;           // unit pemain sedekat ini ke bangunan lawan: dihadang
        public const int BatasGelombang = 25;
        public const int BatasKoalisi = 6;              // sekutu paling banyak (38 daerah: tanpa batas jadi tidak seimbang)
        public const int DaerahPerSekutu = 4;           // tiap 4 daerah dikuasai selain Lamongan menambah satu sekutu
        public const double SelangGelombangMin = 40.0;  // jeda antar gelombang tidak pernah lebih pendek dari ini
        public const double BatasBonusPasokan = 3.5;    // kelonggaran bahan per detik per jenis (pangan, kayu, emas)
        public const double PasokanCadangan = 0.8;      // bahan per detik per warga bila tidak ada modul ekonomi

        /// <summary>Bobot memilih bahan (urutan penting untuk seri: pangan, kayu, emas, batu).</summary>
        private static readonly (string bahan, double bobot)[] Bobot =
        {
            ("pangan", 4.0), ("kayu", 3.0), ("emas", 2.5), ("batu", 1.0),
        };

        /// <summary>
        /// Jadwal bangunan khas (landmark) lawan, menurut prioritas: ekonomi dulu (Alun-Alun Kadipaten, kumpul +15%), lalu militer
        /// (Pabrik Baja, serang +15%), lalu Reaktor Nusantara (uranium, jalur rudal nuklir). Yang ke-n didirikan begitu
        /// <see cref="AmbangLandmark"/>(n) terlewati dan tidak ada bangunan khas yang sedang dibangun. Landmark lain tidak dipakai lawan.
        /// </summary>
        public static readonly string[] JadwalLandmark = { "alun_alun", "pabrik_baja", "reaktor" };

        /// <summary>
        /// Detik permainan sebelum lawan mendirikan bangunan khas ke-<paramref name="ke"/> (1..3): 240 - 15 T, 600 - 40 T, 960 - 60 T.
        /// Angkanya sama dengan ambang naik zaman versi empat zaman, supaya kurva kesulitan serupa.
        /// Tetap positif sampai tingkat 7 (135, 320, 540 detik). Nomor lain: tak terhingga.
        /// </summary>
        public static double AmbangLandmark(int ke, int tingkat)
        {
            switch (ke)
            {
                case 1: return 240.0 - 15.0 * tingkat;
                case 2: return 600.0 - 40.0 * tingkat;
                case 3: return 960.0 - 60.0 * tingkat;
                default: return double.PositiveInfinity;
            }
        }

        /// <summary>
        /// Tahap lawan menurut waktu: berapa ambang landmark yang sudah terlewati (0..3). Pengganti zaman versi lama untuk
        /// membuka jenis pasukan dan bahan lawan secara bertahap: penembak dan menara dari tahap 1, bengkel dan minyak dari 2,
        /// uranium dari 3. Murni fungsi waktu dan tingkat, jadi deterministik.
        /// </summary>
        public static int TahapWaktu(double waktu, int tingkat)
        {
            int tahap = 0;
            for (int ke = 1; ke <= JadwalLandmark.Length; ke++)
                if (waktu >= AmbangLandmark(ke, tingkat)) tahap = ke;
            return tahap;
        }

        /// <summary>Tahap minimal sebelum lawan meriset tiap riset (menjaga kurva lama: riset berat tidak datang terlalu dini). Tidak ada di tabel = tahap 0.</summary>
        public static int TahapRiset(string riset)
        {
            switch (riset)
            {
                case "baja": case "beton": case "medis": return 1;
                case "kilang": case "prefab": return 2;
                case "nuklir": return 3;
                default: return 0;
            }
        }

        /// <summary>Tahap lawan sekarang (lihat <see cref="TahapWaktu"/>).</summary>
        public int Tahap => TahapWaktu(Waktu, Tingkat);
        /// <summary>Jam modul (detik, mulai 0 saat dipasang). Boleh diatur uji untuk melompati waktu (seperti lawan.waktu di Godot).</summary>
        public double Waktu;
        public int Tingkat;
        public int Koalisi;                 // 0 = pemain belum terlalu besar
        public int Gelombang;
        public double SeranganBerikut;

        private readonly List<Unit> _penyerang = new List<Unit>();
        private Dictionary<Unit, string> _bahanWarga = new Dictionary<Unit, string>();   // bahan yang sedang dikumpulkan
        private Dictionary<Unit, string> _bahanWargaBaru = new Dictionary<Unit, string>();
        private readonly Dictionary<string, double> _sisaBahan = new Dictionary<string, double>(); // pecahan pasokan belum genap 1
        private readonly Dictionary<Bangunan, double> _latihLagi = new Dictionary<Bangunan, double>(); // waktu boleh melatih lagi
        private readonly List<Antrean> _antre = new List<Antrean>();  // cadangan tanpa markas
        private bool _menabung;             // bahan disimpan untuk bangunan khas berikutnya
        private double _tunggu;

        private sealed class Antrean
        {
            public Bangunan Asal;
            public string Jenis;
            public double Siap;
        }

        private static double LangkahDetik => Mathf.Approximately(Time.fixedDeltaTime, 1f / 60f) ? 1.0 / 60.0 : Time.fixedDeltaTime;

        public override void Pasang()
        {
            Tingkat = Data.Daerah[Sesi.DaerahLawan].Tingkat;
            Koalisi = HitungKoalisi(Sesi.Dikuasai.Count);
            SeranganBerikut = SeranganPertama(Tingkat, Koalisi);
        }

        /// <summary>Detik sampai serangan pertama: (330 - 25 T) * 0,95^K, tidak pernah kurang dari <see cref="SeranganMin"/> (positif untuk semua T sampai 7).</summary>
        public static double SeranganPertama(int tingkat, int koalisi) => Math.Max(SeranganMin, (330.0 - 25.0 * tingkat) * Math.Pow(0.95, koalisi));

        /// <summary>
        /// Sekutu lawan menurut jumlah daerah dikuasai pemain: (n - 1) / 4, paling banyak <see cref="BatasKoalisi"/>.
        /// 1-4 daerah: 0; 5-8: 1; ... 25 atau lebih: 6. Naik satu per empat daerah, jadi kurvanya halus sampai 38 daerah.
        /// </summary>
        public static int HitungKoalisi(int dikuasai) => Math.Min(BatasKoalisi, Math.Max(0, (dikuasai - 1) / DaerahPerSekutu));

        public int UkuranGelombang() => UkuranGelombangUntuk(Tingkat, Gelombang, Koalisi);

        public static int UkuranGelombangUntuk(int tingkat, int gelombang, int koalisi) => Math.Min(BatasGelombang, 3 + tingkat / 2 + gelombang * 2 + koalisi);

        public double SelangGelombang() => SelangGelombangUntuk(Tingkat, Koalisi);

        /// <summary>max(40, max(60, 130 - 10 T) / (1 + 0,15 K)): lantai 60 untuk T >= 7, lantai akhir 40 supaya koalisi besar tak memadatkan gelombang.</summary>
        public static double SelangGelombangUntuk(int tingkat, int koalisi) => Math.Max(SelangGelombangMin, Math.Max(60.0, 130.0 - 10.0 * tingkat) / (1.0 + 0.15 * koalisi));

        /// <summary>
        /// Daerah yang bersekutu dengan lawan: belum dikuasai pemain dan bukan sasaran; yang bertetangga dengan sasaran didahulukan,
        /// lalu yang bertetangga dengan wilayah pemain (urutan tetangga). Daftar baru.
        /// </summary>
        public static List<string> DaftarSekutu(string sasaran, IEnumerable<string> dikuasai)
        {
            var urut = new List<string>(dikuasai);
            var milik = new HashSet<string>(urut);
            var hasil = new List<string>();
            void Tambah(IEnumerable<string> calon)
            {
                foreach (var k in calon)
                    if (k != sasaran && !milik.Contains(k) && !hasil.Contains(k)) hasil.Add(k);
            }
            Tambah(Data.Daerah[sasaran].Tetangga);
            foreach (var k in urut)
                if (Data.Daerah.Ada(k)) Tambah(Data.Daerah[k].Tetangga);
            if (hasil.Count == 0) Tambah(Data.Daerah.Kunci);   // cadangan: wilayah pemain mengepung sasaran, ambil daerah mana pun yang bebas
            return hasil;
        }

        private void FixedUpdate()
        {
            if (Dunia == null || Dunia.Berakhir) return;
            double dt = LangkahDetik;
            Waktu += dt;
            _tunggu -= dt;
            if (_tunggu > 0.0) return;
            _tunggu += Selang;
            Pasokan();
            AturWarga();
            UrusBangunan();
            BangunKhas();
            Meriset();
            Nuklir();
            Latih();
            LatihCadangan();
            Bertahan();
            Menyerang();
        }

        // ---------------------------------------------------------------- daftar

        private Tim Pihak => Dunia.Musuh;

        private IEkonomi ModulEkonomi => Dunia.AmbilModul("ekonomi") as IEkonomi;
        private IMarkas ModulMarkas => Dunia.AmbilModul("markas") as IMarkas;
        private ITempur TempurModul => Dunia.AmbilModul("tempur") as ITempur;
        private IPeradaban ModulPeradaban => Dunia.AmbilModul("peradaban") as IPeradaban;

        private List<Unit> Warga()
        {
            var hasil = new List<Unit>();
            var t = Pihak;
            foreach (var u in Dunia.DaftarUnit) if (u.Tim == t && u.Jenis == "warga") hasil.Add(u);
            return hasil;
        }

        private List<Unit> Pasukan()
        {
            var hasil = new List<Unit>();
            var t = Pihak;
            foreach (var u in Dunia.DaftarUnit) if (u.Tim == t && u.Jenis != "warga") hasil.Add(u);
            return hasil;
        }

        private List<Bangunan> BangunanMilik(string jenis = "")
        {
            var hasil = new List<Bangunan>();
            var t = Pihak;
            foreach (var b in Dunia.DaftarBangunan) if (b.Tim == t && (jenis == "" || b.Jenis == jenis)) hasil.Add(b);
            return hasil;
        }

        private Vector3 MarkasPusat()
        {
            var balai = BangunanMilik("balai_kota");
            if (balai.Count > 0) return balai[0].Posisi;
            var semua = BangunanMilik();
            return semua.Count > 0 ? semua[0].Posisi : new Vector3(0, 0, -38);
        }

        private static int Bulatkan(double x) => (int)Math.Round(x, MidpointRounding.AwayFromZero);   // roundi Godot

        private Dictionary<string, int> Biaya(string jenis)
        {
            var hasil = new Dictionary<string, int>();
            foreach (var kv in Data.Bangunan[jenis].Biaya)
            {
                float kali = Pihak.Kali(KunciPengubah.BiayaBangunan);
                if (kv.Key == "minyak") kali *= Pihak.Kali(KunciPengubah.BiayaMinyak);
                hasil[kv.Key] = Bulatkan(kv.Value * kali);
            }
            return hasil;
        }

        // ---------------------------------------------------------------- ekonomi

        private void TambahPecahan(string bahan, double jumlah)
        {
            _sisaBahan.TryGetValue(bahan, out double sisa);
            sisa += jumlah;
            int utuh = (int)sisa;
            if (utuh > 0)
            {
                sisa -= utuh;
                Pihak.Tambah(bahan, utuh);
            }
            _sisaBahan[bahan] = sisa;
        }

        private bool EkonomiNyata() => ModulEkonomi != null && Dunia.DaftarSumber.Count > 0;

        private void Pasokan()
        {
            // Kelonggaran sesuai tingkat kesulitan dan besarnya koalisi.
            double bonus = Math.Min(BatasBonusPasokan, 0.3 * Tingkat + 0.4 * Koalisi) * Selang;
            TambahPecahan("pangan", bonus);
            TambahPecahan("kayu", bonus);
            TambahPecahan("emas", bonus);
            if (!EkonomiNyata())
            {
                double total = PasokanCadangan * Warga().Count * Pihak.Kali(KunciPengubah.Kumpul) * Selang;
                foreach (var (bahan, bobot) in Bobot)
                    TambahPecahan(bahan, total * bobot / 10.5);
                if (Tahap >= 2) TambahPecahan("minyak", total * 0.15);
            }
        }

        private void AturWarga()
        {
            if (!EkonomiNyata()) return;
            var ekonomi = ModulEkonomi;
            var t = Pihak;
            // Daftar bahan beserta bobotnya menurut tahap waktu (urutan Godot: pangan, kayu, emas, batu, minyak, uranium).
            int tahap = Tahap;
            int n = Bobot.Length + (tahap >= 2 ? 1 : 0) + (tahap >= 3 ? 1 : 0);
            var bahan = new string[n];
            var bobot = new double[n];
            for (int i = 0; i < Bobot.Length; i++) { bahan[i] = Bobot[i].bahan; bobot[i] = Bobot[i].bobot; }
            int k = Bobot.Length;
            if (tahap >= 2) { bahan[k] = "minyak"; bobot[k++] = 2.0; }
            if (tahap >= 3) { bahan[k] = "uranium"; bobot[k] = 1.0; }

            var jumlah = new Dictionary<string, int>();
            var menganggur = new List<Unit>();
            _bahanWargaBaru.Clear();
            foreach (var u in Warga())
            {
                if (u.Tugas == null && !u.Berjalan) menganggur.Add(u);
                else if (_bahanWarga.TryGetValue(u, out var b))
                {
                    _bahanWargaBaru[u] = b;
                    jumlah.TryGetValue(b, out int c);
                    jumlah[b] = c + 1;
                }
            }
            (_bahanWarga, _bahanWargaBaru) = (_bahanWargaBaru, _bahanWarga);
            var pusat = MarkasPusat();
            foreach (var u in menganggur)
            {
                SumberDaya pilih = null;
                double nilai = double.NegativeInfinity;
                for (int i = 0; i < n; i++)
                {
                    var s = SumberTerdekat(bahan[i], pusat);
                    if (s == null) continue;
                    jumlah.TryGetValue(bahan[i], out int c);
                    double v = bobot[i] / (c + 1.0) - t.Stok[bahan[i]] * 0.001;
                    if (v > nilai)
                    {
                        nilai = v;
                        pilih = s;
                    }
                }
                if (pilih != null)
                {
                    ekonomi.SuruhKumpul(u, pilih);
                    _bahanWarga[u] = pilih.Bahan;
                    jumlah.TryGetValue(pilih.Bahan, out int c);
                    jumlah[pilih.Bahan] = c + 1;
                }
            }
        }

        private SumberDaya SumberTerdekat(string bahan, Vector3 titik)
        {
            SumberDaya hasil = null;
            float terbaik = float.PositiveInfinity;
            foreach (var s in Dunia.DaftarSumber)
            {
                if (s.Bahan == bahan && s.Isi > 0)
                {
                    float d = (s.transform.position - titik).sqrMagnitude;
                    if (d < terbaik)
                    {
                        terbaik = d;
                        hasil = s;
                    }
                }
            }
            return hasil;
        }

        // ---------------------------------------------------------------- bangunan

        private void UrusBangunan()
        {
            var t = Pihak;
            var belum = BangunanMilik().FindAll(b => !b.Selesai());
            // Bangunan yang pekerjanya mati diberi pekerja lagi.
            foreach (var b in belum)
            {
                bool dikerjakan = false;
                foreach (var u in Warga())
                {
                    if (!Membangun(u)) continue;
                    if (ReferenceEquals(((TugasBangunLawan)u.Tugas).Sasaran, b)) { dikerjakan = true; break; }
                }
                if (!dikerjakan)
                    foreach (var u in Pekerja(2)) u.BeriTugas(TugasBangunUntuk(b));
            }
            if (belum.Count >= 2) return;
            bool Sedang(string jenis) => belum.Exists(b => b.Jenis == jenis);

            if (BangunanMilik("balai_kota").Count == 0)
                Dirikan("balai_kota");
            else if (t.PopBatas < Data.PopMaks && t.PopBatas - t.Pop <= 3 && !Sedang("rumah"))
                Dirikan("rumah");
            else if (BangunanMilik("barak").Count < (Tingkat >= 3 && Waktu > 240.0 ? 2 : 1) && Waktu > 40.0)
                Dirikan("barak");
            else if (Tahap >= 2 && BangunanMilik("bengkel").Count == 0 && AturanBangun.Boleh(Dunia, t, "bengkel"))
                Dirikan("bengkel");
            else if (Tahap >= 1 && Tingkat >= 1 && !Sedang("menara") && AturanBangun.Boleh(Dunia, t, "menara")
                     && BangunanMilik("menara").Count < Math.Min(4, 1 + Tingkat / 2))
                Dirikan("menara");
        }

        /// <summary>
        /// Padanan <c>_membangun(u)</c> Godot (<c>"sasaran" in u.tugas</c>). SENGAJA sama dengan Godot: hanya tugas bangun cadangan
        /// (<see cref="TugasBangunLawan"/> yang <c>Terhitung</c>) yang dianggap sedang membangun. Tugas bangun milik modul markas
        /// TIDAK terdeteksi (di Godot <c>tugas_bangun.gd</c> hanya punya <c>_sasaran</c> privat, jadi pemeriksaan itu selalu salah).
        /// Jangan mendeteksinya lewat properti publik <c>Sasaran</c> milik markas: itu akan memperbaiki bug Godot secara diam-diam.
        /// </summary>
        private static bool Membangun(Unit u) => u.Tugas is TugasBangunLawan t && t.Terhitung;

        /// <summary>
        /// Godot: <c>load(TUGAS_MARKAS).new([b])</c> bila markas ada, dan tugas itu tidak terdeteksi oleh <see cref="Membangun"/>
        /// (bug Godot yang sengaja dipertahankan). Di sini sama: bila markas ada, tugasnya milik markas (<see cref="IMarkas.BuatTugasBangun"/>),
        /// yang tidak dikenali <see cref="Membangun"/>, jadi tiap detik 2 warga ditugasi ulang ke bangunan yang belum rampung.
        /// Bila markas tidak ada (atau tidak menyediakan tugas, mis. tiruan uji): <see cref="TugasBangunLawan"/>, dan hanya yang
        /// ditugaskan tanpa markas yang <c>Terhitung</c>.
        /// </summary>
        private Tugas TugasBangunUntuk(Bangunan b)
        {
            var markas = ModulMarkas;
            if (markas == null) return new TugasBangunLawan(b);
            return markas.BuatTugasBangun(b) ?? new TugasBangunLawan(b) { Terhitung = false };
        }

        private List<Unit> Pekerja(int n)
        {
            var hasil = new List<Unit>();
            foreach (var u in Warga())
            {
                if (hasil.Count >= n) break;
                if (!Membangun(u)) hasil.Add(u);
            }
            return hasil;
        }

        /// <summary>Markas memungut biayanya sendiri; cadangan membayar di sini.</summary>
        private Bangunan Dirikan(string jenis)
        {
            var t = Pihak;
            var biaya = Biaya(jenis);
            var pekerja = Pekerja(3);
            if (pekerja.Count == 0 || !t.BisaBayar(biaya)) return null;
            var titik = CariTempat(jenis);
            if (titik == null) return null;
            var markas = ModulMarkas;
            if (markas != null) return markas.Dirikan(t, jenis, titik.Value, pekerja);
            t.Bayar(biaya);
            var baru = Dunia.BuatBangunan(jenis, t, titik.Value, false);
            foreach (var u in pekerja) u.BeriTugas(new TugasBangunLawan(baru));   // markas == null di sini: Terhitung = true
            return baru;
        }

        /// <summary>Petak kosong di sekitar markas; menara condong ke arah pemain (+z).</summary>
        private Vector3? CariTempat(string jenis)
        {
            float ukuran = Data.Bangunan[jenis].Ukuran;
            var pusat = MarkasPusat();
            float arahAwal = jenis == "menara" ? Mathf.PI * 0.5f : -Mathf.PI * 0.5f;
            var markas = ModulMarkas;
            for (int cincin = jenis != "menara" ? 10 : 14; cincin < 40; cincin += 2)
            {
                for (int i = 0; i < 16; i++)
                {
                    float sudut = arahAwal + Mathf.PI * 2f * ((i + 1) >> 1) / 16f * (i % 2 != 0 ? 1 : -1);
                    var p = pusat + new Vector3(Mathf.Cos(sudut), 0f, Mathf.Sin(sudut)) * cincin;
                    var r = new Rect(p.x - ukuran * 0.5f, p.z - ukuran * 0.5f, ukuran, ukuran);
                    if (PetakKosong(r) && (markas == null || markas.TempatBoleh(Pihak, jenis, p)))
                        return p;
                }
            }
            return null;
        }

        private bool PetakKosong(Rect r)
        {
            float batas = Peta.Setengah - 3f;
            if (r.xMin < -batas || r.yMin < -batas || r.xMax > batas || r.yMax > batas) return false;
            var lega = Geo.Tumbuh(r, 1.5f);
            foreach (var halangan in Dunia.Peta.Rintangan)
                if (lega.Overlaps(halangan)) return false;
            foreach (var s in Dunia.DaftarSumber)
                if (Geo.Tumbuh(r, s.Radius + 1f).Contains(new Vector2(s.transform.position.x, s.transform.position.z)))
                    return false;
            return true;
        }

        // ---------------------------------------------------------------- bangunan khas dan riset

        private int _urutKhas;   // berapa bangunan khas jadwal yang sudah dimulai

        /// <summary>
        /// Pengganti naik zaman: dirikan bangunan khas berikutnya dari <see cref="JadwalLandmark"/> begitu ambangnya terlewati
        /// dan tak ada bangunan khas yang sedang dibangun. Dengan modul peradaban lewat <see cref="IPeradaban.BangunLandmark"/>;
        /// tanpa itu lewat <see cref="Dirikan"/> sendiri. Bahan belum cukup: <c>_menabung</c> (pasukan baru ditahan seperti dulu).
        /// </summary>
        private void BangunKhas()
        {
            var t = Pihak;
            _menabung = false;
            if (_urutKhas >= JadwalLandmark.Length) return;
            if (Waktu < AmbangLandmark(_urutKhas + 1, Tingkat)) return;
            if (BangunanMilik().Exists(b => Data.Bangunan[b.Jenis].Landmark && !b.Selesai())) return;
            string jenis = JadwalLandmark[_urutKhas];
            if (!AturanBangun.Boleh(Dunia, t, jenis)) { _urutKhas++; return; }   // sudah punya (mis. dibangun lewat jalur lain)
            var peradaban = ModulPeradaban;
            bool mulai = peradaban != null ? peradaban.BangunLandmark(t, jenis) : Dirikan(jenis) != null;
            if (mulai) _urutKhas++;
            else _menabung = true;
        }

        private void Meriset()
        {
            var peradaban = ModulPeradaban;
            if (_menabung || Tingkat == 0 || Waktu < 150.0 || peradaban == null) return;
            int tahap = Tahap;
            foreach (var nama in Data.Riset.Kunci)
                if (TahapRiset(nama) <= tahap && peradaban.Riset(Pihak, nama)) return;
        }
        /// <summary>Rudal hanya dipakai lawan yang berat, dan tidak ke dekat bangunannya sendiri.</summary>
        private void Nuklir()
        {
            var peradaban = ModulPeradaban;
            if (Tingkat < 3 || peradaban == null || !peradaban.BisaNuklir(Pihak)) return;
            var titik = Sasaran(MarkasPusat());
            if (titik == null) return;
            foreach (var b in BangunanMilik())
                if (Vector3.Distance(b.Posisi, titik.Value) < 20f) return;
            peradaban.LuncurkanNuklir(Pihak, titik.Value);
        }

        // ---------------------------------------------------------------- latih

        private void Latih()
        {
            var t = Pihak;
            int targetWarga = Math.Min(16, BarisWarga + Tingkat * 2);
            var markas = ModulMarkas;
            // Sedang menabung dan sudah punya penjaga: tahan pasukan baru.
            bool tahan = _menabung && Pasukan().Count >= 4;
            foreach (var b in BangunanMilik())
            {
                if (!b.Selesai()) continue;
                if (_latihLagi.TryGetValue(b, out double lagi) && Waktu < lagi) continue;
                if (markas != null && markas.AdaAntrean(b)) continue;
                string jenis = "";
                if (b.Jenis == "balai_kota" && Warga().Count < targetWarga)
                    jenis = "warga";
                else if (tahan)
                    continue;
                else if (b.Jenis == "barak" && Pasukan().Count < UkuranGelombang() + 4)
                {
                    jenis = "prajurit";
                    if (Tahap >= 1 && Random.value < 0.45f)
                        jenis = "penembak";
                }
                else if (b.Jenis == "bengkel" && Pasukan().Count < UkuranGelombang() + 4)
                    jenis = t.Stok["minyak"] >= Data.Unit["tank"].Biaya["minyak"] ? "tank" : "meriam";
                if (jenis != "" && LatihSatu(b, jenis))
                {
                    if (markas == null)
                        _latihLagi[b] = Waktu + Data.Unit[jenis].Waktu / t.Kali(KunciPengubah.Latih);
                }
            }
        }

        private bool LatihSatu(Bangunan b, string jenis)
        {
            var t = Pihak;
            var d = Data.Unit[jenis];
            if (t.Pop + d.Pop > t.PopBatas) return false;
            var markas = ModulMarkas;
            if (markas != null) return markas.Latih(b, jenis);
            if (!t.Bayar(d.Biaya)) return false;
            _antre.Add(new Antrean { Asal = b, Jenis = jenis, Siap = Waktu + d.Waktu / t.Kali(KunciPengubah.Latih) });
            return true;
        }

        private void LatihCadangan()
        {
            var salinan = _antre.ToArray();
            foreach (var a in salinan)
            {
                if (Waktu < a.Siap) continue;
                _antre.Remove(a);
                if (a.Asal != null && a.Asal.Hidup)
                {
                    var b = a.Asal;
                    Dunia.BuatUnit(a.Jenis, Pihak, b.Posisi + new Vector3(Random.Range(-2f, 2f), 0f, b.Ukuran * 0.5f + 1.5f));
                }
            }
        }

        // ---------------------------------------------------------------- perang

        private void PerintahSerang(List<Unit> kelompok, Vector3 titik)
        {
            var tempur = TempurModul;
            if (tempur != null) tempur.SerangJalan(kelompok, titik);
            else foreach (var u in kelompok) u.PerintahJalan(titik);
        }

        private Vector3? Sasaran(Vector3 dari)
        {
            Vector3? hasil = null;
            float terbaik = float.PositiveInfinity;
            foreach (var b in Dunia.DaftarBangunan)
            {
                if (b.Tim != Dunia.Pemain) continue;
                float d = Vector3.Distance(b.Posisi, dari);
                if (d < terbaik) { terbaik = d; hasil = b.Posisi; }
            }
            if (hasil == null)
            {
                foreach (var u in Dunia.DaftarUnit)
                {
                    if (u.Tim != Dunia.Pemain) continue;
                    float d = Vector3.Distance(u.Posisi, dari);
                    if (d < terbaik) { terbaik = d; hasil = u.Posisi; }
                }
            }
            return hasil;
        }

        private void Bertahan()
        {
            var milik = BangunanMilik();
            foreach (var musuh in Dunia.DaftarUnit)
            {
                if (musuh.Tim != Dunia.Pemain) continue;
                bool dekat = false;
                foreach (var b in milik)
                    if (Vector3.Distance(b.Posisi, musuh.Posisi) < JarakBahaya) { dekat = true; break; }
                if (dekat)
                {
                    var jaga = Pasukan().FindAll(u => u.Tugas == null && !u.Berjalan);
                    if (jaga.Count > 0) PerintahSerang(jaga, musuh.Posisi);
                    return;
                }
            }
        }

        private void Menyerang()
        {
            _penyerang.RemoveAll(u => u == null || !u.Hidup);
            // Penyerang yang sudah menganggur diarahkan ke sasaran berikutnya.
            var menganggur = _penyerang.FindAll(u => u.Tugas == null && !u.Berjalan);
            if (menganggur.Count > 0)
            {
                var sasaran = Sasaran(menganggur[0].Posisi);
                if (sasaran != null) PerintahSerang(menganggur, sasaran.Value);
            }

            if (Waktu < SeranganBerikut) return;
            var siap = Pasukan().FindAll(u => !_penyerang.Contains(u));
            bool cukup = siap.Count + 2 * Koalisi >= UkuranGelombang();
            if (!cukup && (Waktu < SeranganBerikut + 60.0 || siap.Count + 2 * Koalisi < 2))
                return;
            siap.AddRange(BantuanSekutu());
            var titik = Sasaran(MarkasPusat());
            if (titik == null) return;
            Gelombang++;
            SeranganBerikut = Waktu + SelangGelombang();
            _penyerang.AddRange(siap);
            PerintahSerang(siap, titik.Value);
            Dunia.KirimPesan($"{Pihak.Nama} menyerang! (gelombang {Gelombang})");
        }

        /// <summary>Pemain terlalu besar: daerah lain mengirim pasukan dari tepi peta lawan.</summary>
        private List<Unit> BantuanSekutu()
        {
            var hasil = new List<Unit>();
            if (Koalisi <= 0) return hasil;
            int jumlah = Math.Min(12, Koalisi * 2);
            for (int i = 0; i < jumlah; i++)
            {
                string jenis = i % 3 == 2 ? "penembak" : "prajurit";
                if (Koalisi >= 3 && i % 5 == 4) jenis = "tank";
                hasil.Add(Dunia.BuatUnit(jenis, Pihak, new Vector3((i % 6) * 2f - 5f, 0f, -46f + Mathf.Floor(i / 6f) * 2f)));
            }
            var sekutu = new List<string>();
            foreach (var k in DaftarSekutu(Sesi.DaerahLawan, Sesi.Dikuasai)) sekutu.Add(Data.Daerah[k].Nama);
            string siapa = sekutu.Count > 0 ? string.Join(" dan ", sekutu.GetRange(0, Math.Min(2, sekutu.Count))) : "Koalisi";
            Dunia.KirimPesan($"{siapa} bersekutu dengan {Pihak.Nama} melawanmu!");
            return hasil;
        }
    }

    /// <summary>Cadangan bila tidak ada modul markas (padanan kelas TugasBangun di lawan.gd).</summary>
    public sealed class TugasBangunLawan : Tugas
    {
        public Bangunan Sasaran;
        /// <summary>Dihitung sebagai "sedang membangun" oleh Lawan. false bila ditugaskan sementara modul markas ada (meniru Godot, lihat Lawan.Membangun).</summary>
        public bool Terhitung = true;
        private float _tunggu;

        public TugasBangunLawan(Bangunan b) { Sasaran = b; }

        public override bool Jalankan(Unit u, float delta)
        {
            if (Sasaran == null || !Sasaran.Hidup || Sasaran.Selesai()) return false;
            var r = Sasaran.Alas();
            var p = new Vector2(u.Posisi.x, u.Posisi.z);
            if (Vector2.Distance(p, Geo.Jepit(r, p)) <= 1.6f)
            {
                if (u.Berjalan) u.Berhenti();
                Sasaran.Bangun(delta / Data.Bangunan[Sasaran.Jenis].Waktu);
                return true;
            }
            _tunggu -= delta;
            if (_tunggu <= 0f || !u.Berjalan)
            {
                _tunggu = 3f;
                var luar = Geo.Tumbuh(r, 0.8f);
                var dekat = Geo.Jepit(luar, p);
                u.PerintahJalan(new Vector3(dekat.x, 0f, dekat.y));
            }
            return true;
        }
    }
}
