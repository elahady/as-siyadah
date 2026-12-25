using System;
using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using AsSiyadah.Kontrak;
using UnityEngine;
using UnityEngine.AI;

namespace AsSiyadah.Peradaban
{
    /// <summary>
    /// Bangunan khas (landmark), riset, teknologi daerah, bonus komoditas, pahlawan, dan rudal nuklir (padanan peradaban.gd).
    /// Dipakai pemain (tombol di balai kota dan landmark) maupun lawan komputer lewat <see cref="IPeradaban"/>:
    /// <c>Dunia.AmbilModul("peradaban") as IPeradaban</c>. Urutan modul 50. Semua angka dan aturan sama dengan Godot.
    /// Tidak butuh modul lain: markas (<see cref="IMarkas"/>) dan tempur (<see cref="ITempur"/>) dipakai bila ada, bila tidak ada jalur cadangan seperti Godot.
    /// </summary>
    [UrutanModul(50, Nama = "peradaban")]
    public sealed partial class ModulPeradaban : Modul, IPeradaban
    {
        public const float BatasRusak = 0.5f;     // Amuk Ranggalawe: darah bangunan di bawah porsi ini
        public const float JedaPalapa = 90f;      // ciri khas "pasukan": dua prajurit tangguh tiap selang ini
        public const float BatasLajuKhas = 5f;    // laju satu bahan dari semua ciri khas bahan yang dijumlahkan (per detik)
        public const float BatasPulihKhas = 4f;   // pulih unit dari semua ciri khas "pulih" yang dijumlahkan (hp per detik)
        public const float JedaPahlawan = 60f;    // Roziq kembali sesudah gugur
        public const float JarakAura = 8f;
        public const float AuraPulih = 2f;        // darah per detik di sekitar Roziq

        private sealed class RisetJalan
        {
            public string Nama;
            public float Sisa;
        }

        private sealed class Rudal
        {
            public Vector3 Titik;
            public float Sisa;
            public GameObject Tanda;
        }

        public event Action<Vector3, float> NuklirLuncur;
        public event Action<Vector3> NuklirJatuh;

        /// <summary>Roziq (pahlawan pemain); null sebelum dipanggil atau sesudah gugur (kembali setelah <see cref="JedaPahlawan"/>).</summary>
        public Unit Pahlawan;

        /// <summary>Papan nama "Roziq" yang mengikuti pahlawan (anak Dunia, bukan anak unit); lenyap saat ia gugur.</summary>
        public GameObject PapanNamaPahlawan { get; private set; }

        private readonly Dictionary<int, RisetJalan> _risetJalan = new Dictionary<int, RisetJalan>();
        private readonly Dictionary<int, float> _jedaNuklir = new Dictionary<int, float>();
        private readonly List<Rudal> _rudal = new List<Rudal>();
        private readonly List<Bangunan> _proyek = new List<Bangunan>();        // landmark yang dibangun tanpa modul markas
        private readonly List<Bangunan> _landmarkJadi = new List<Bangunan>();
        private readonly HashSet<(int, string)> _bonusDiberi = new HashSet<(int, string)>();   // (tim, jenis landmark) yang bonusnya sudah berlaku
        private readonly Dictionary<(int, string), double> _pecahan = new Dictionary<(int, string), double>();
        private readonly HashSet<int> _sudahAmuk = new HashSet<int>();
        private readonly Dictionary<int, float> _waktuPalapa = new Dictionary<int, float>();
        private readonly Dictionary<string, float> _laju = new Dictionary<string, float>();
        private static readonly Dictionary<string, float> BonusAmuk = new Dictionary<string, float> { { "serang", 1.3f } };
        private float _waktuPahlawan;

        // ------------------------------------------------------------------ pasang

        public override void Pasang()
        {
            Dunia.EntitasDitambah += EntitasBaru;
            Dunia.PenyediaAksi.Add(IsiAksi);
            Dunia.Selesai += SelesaiPertempuran;
            BuatHud();

            var pemain = Dunia.Pemain;
            var lawan = Dunia.Musuh;
            foreach (var daerah in Sesi.Dikuasai)
            {
                var d = Data.Daerah[daerah];
                BeriBonus(pemain, d.Bonus);
                BeriTeknologi(pemain, "khas_" + daerah);
                foreach (var kv in d.Bekal) pemain.Tambah(kv.Key, kv.Value);
            }
            // Medan Jatim: tidak ada satu "daerah lawan" (penghuni 37 daerah berbagi Tim.Musuh); bonus penghuni dan
            // Gajah Mada (garnisun Kab. Mojokerto) diurus paket penghuni, jadi blok lawan dilewati.
            if (!Dunia.Medan)
            {
                BeriBonus(lawan, Data.Daerah[Sesi.DaerahLawan].Bonus);
                BeriTeknologi(lawan, "khas_" + Sesi.DaerahLawan);
            }

            PanggilRoziq();
            if (!Dunia.Medan && Sesi.DaerahLawan == "mojokerto") BuatDekatMarkas("gajah_mada", lawan);
        }

        private void OnDestroy()
        {
            if (Dunia == null) return;
            Dunia.EntitasDitambah -= EntitasBaru;
            Dunia.Selesai -= SelesaiPertempuran;
        }

        // ------------------------------------------------------------------ antarmuka untuk modul lain

        /// <summary>Mulai riset; false bila belum waktunya, tidak mampu, atau masih meriset yang lain.</summary>
        public bool Riset(Tim tim, string nama)
        {
            if (!BisaRiset(tim, nama) || !tim.Bayar(BiayaRiset(tim, nama))) return false;
            _risetJalan[tim.Id] = new RisetJalan { Nama = nama, Sisa = Data.Riset[nama].Waktu };
            return true;
        }

        public bool BisaRiset(Tim tim, string nama)
        {
            return Data.Riset.Ada(nama) && !tim.Teknologi.Contains(nama)
                && !_risetJalan.ContainsKey(tim.Id) && AdaTempatRiset(tim);
        }

        /// <summary>Nama riset yang sedang berjalan untuk tim itu, atau "".</summary>
        public string SedangMeriset(Tim tim) => _risetJalan.TryGetValue(tim.Id, out var r) ? r.Nama : "";

        /// <summary>Tim punya bangunan khas jenis itu (yang masih dibangun ikut dihitung).</summary>
        public bool PunyaLandmark(Tim tim, string jenis) => AturanBangun.PunyaBangunan(Dunia, tim, jenis, false);

        /// <summary>Banyaknya bangunan khas milik tim yang sudah rampung (0 sampai <c>Data.DaftarLandmark.Count</c>).</summary>
        public int JumlahLandmarkJadi(Tim tim) => AturanBangun.JumlahLandmarkJadi(Dunia, tim);

        /// <summary>
        /// Dirikan bangunan khas di titik itu. False bila bukan landmark, tim sudah punya yang sama, atau bahan/tempat tidak cukup.
        /// Bonusnya berlaku begitu rampung (<see cref="LandmarkRampung"/>); tidak ada hubungannya dengan zaman.
        /// </summary>
        public bool DirikanLandmark(Tim tim, string jenis, Vector3 titik)
        {
            if (!Data.Bangunan.Ada(jenis) || !Data.Bangunan[jenis].Landmark || !AturanBangun.Boleh(Dunia, tim, jenis)) return false;
            var warga = WargaTerdekat(tim, titik, 4);
            var markas = Dunia.AmbilModul("markas") as IMarkas;
            if (markas != null) return markas.Dirikan(tim, jenis, titik, warga) != null;
            // Tanpa modul markas: bayar sendiri, bangunan rampung sendiri seiring waktu.
            if (!tim.Bayar(BiayaBangun(tim, jenis))) return false;
            _proyek.Add(Dunia.BuatBangunan(jenis, tim, titik, false));
            return true;
        }

        /// <summary>Dirikan bangunan khas jenis itu di tempat kosong dekat balai kota (dipakai lawan komputer). False bila tak mampu atau tak ada tempat.</summary>
        public bool BangunLandmark(Tim tim, string jenis)
        {
            if (!Data.Bangunan.Ada(jenis) || !Data.Bangunan[jenis].Landmark || !AturanBangun.Boleh(Dunia, tim, jenis)) return false;
            if (!tim.BisaBayar(BiayaBangun(tim, jenis))) return false;
            var titik = CariTempat(tim, jenis);
            return titik != null && DirikanLandmark(tim, jenis, titik.Value);
        }

        public Dictionary<string, int> BiayaBangun(Tim tim, string jenis) =>
            KaliBiaya(tim, Data.Bangunan[jenis].Biaya, tim.Kali(KunciPengubah.BiayaBangunan));

        public Dictionary<string, int> BiayaRiset(Tim tim, string nama) =>
            KaliBiaya(tim, Data.Riset[nama].Biaya, 1f);

        /// <summary>Pengali baru; "hp_bangunan" juga diterapkan ke bangunan yang sudah berdiri.</summary>
        public void BeriBonus(Tim tim, IReadOnlyDictionary<string, float> bonus)
        {
            tim.GabungPengubah(bonus);
            float k = bonus.TryGetValue(KunciPengubah.HpBangunan, out var v) ? v : 1f;
            if (k == 1f) return;
            foreach (var b in Dunia.DaftarBangunan)
            {
                if (b.Tim != tim) continue;
                b.HpMaks *= k;
                b.Hp *= k;
            }
        }

        /// <summary>
        /// Termasuk ciri khas daerah ("khas_&lt;daerah&gt;"); perilakunya ditentukan <c>Data.Daerah[daerah].Khas.Jenis</c>, bukan nama daerah.
        /// Aturan penumpukan (satu tim boleh punya banyak ciri khas): "pangan/emas/kayu/batu" dijumlahkan (batas <see cref="BatasLajuKhas"/> per bahan),
        /// "pulih" dijumlahkan (batas <see cref="BatasPulihKhas"/>), "amuk", "pasukan", dan "perkuat" hanya berlaku sekali
        /// berapa pun daerah yang memilikinya.
        /// </summary>
        public void BeriTeknologi(Tim tim, string nama)
        {
            if (tim.Teknologi.Contains(nama)) return;
            bool perkuatPertama = CobaKhas(nama, out var khas) && khas.Jenis == "perkuat" && !PunyaJenisKhas(tim, "perkuat");
            tim.Teknologi.Add(nama);
            if (Data.Riset.CobaAmbil(nama, out var r)) BeriBonus(tim, r.Bonus);
            if (perkuatPertama)
                foreach (var u in Dunia.DaftarUnit)
                    if (u.Tim == tim) Perkuat(u);
            tim.PancarkanBerubah();
        }

        // ------------------------------------------------------------------ ciri khas daerah

        private static Dictionary<string, DataKhas> _khasTeknologi;

        /// <summary>"khas_&lt;daerah&gt;" -> ciri khas daerah itu. Isinya acuan (bukan salinan): jenis dan nilai dibaca tiap dipakai.</summary>
        private static bool CobaKhas(string teknologi, out DataKhas khas)
        {
            khas = null;
            if (!teknologi.StartsWith("khas_", StringComparison.Ordinal)) return false;
            if (_khasTeknologi == null)
            {
                var peta = new Dictionary<string, DataKhas>();
                foreach (var kv in Data.Daerah) peta["khas_" + kv.Key] = kv.Value.Khas;
                _khasTeknologi = peta;
            }
            return _khasTeknologi.TryGetValue(teknologi, out khas);
        }

        /// <summary>Tim punya setidaknya satu ciri khas daerah dengan jenis itu.</summary>
        public bool PunyaJenisKhas(Tim tim, string jenis)
        {
            foreach (var nama in tim.Teknologi)
                if (CobaKhas(nama, out var k) && k.Jenis == jenis) return true;
            return false;
        }

        /// <summary>Jumlah Nilai semua ciri khas dengan jenis itu (tanpa batas atas).</summary>
        public float JumlahNilaiKhas(Tim tim, string jenis)
        {
            float jumlah = 0f;
            foreach (var nama in tim.Teknologi)
                if (CobaKhas(nama, out var k) && k.Jenis == jenis) jumlah += k.Nilai;
            return jumlah;
        }

        private static bool JenisBahan(string jenis) => jenis == "pangan" || jenis == "emas" || jenis == "kayu" || jenis == "batu";

        /// <summary>Detik tersisa sebelum rudal berikutnya boleh diluncurkan.</summary>
        public float JedaNuklir(Tim tim) => _jedaNuklir.TryGetValue(tim.Id, out var j) ? j : 0f;

        public bool BisaNuklir(Tim tim)
        {
            return tim.Teknologi.Contains("nuklir") && JedaNuklir(tim) <= 0f
                && tim.BisaBayar(Data.Nuklir.Biaya) && !Dunia.Berakhir;
        }

        /// <summary>Rudal jatuh setelah jeda peringatan dan melukai SEMUA yang kena, kawan maupun lawan.</summary>
        public bool LuncurkanNuklir(Tim tim, Vector3 titik)
        {
            if (!BisaNuklir(tim)) return false;
            tim.Bayar(Data.Nuklir.Biaya);
            _jedaNuklir[tim.Id] = Data.Nuklir.Jeda;
            titik.y = 0f;
            var tanda = EfekPeradaban.Tambah(Dunia.transform, EfekPeradaban.CincinLebar(Data.Nuklir.Radius - 0.5f, Data.Nuklir.Radius),
                titik + new Vector3(0, 0.3f, 0), Vector3.one, new Color(1f, 0.1f, 0.05f), "TandaNuklir");
            _rudal.Add(new Rudal { Titik = titik, Sisa = Data.Nuklir.Jatuh, Tanda = tanda });
            Dunia.KirimPesan("PERINGATAN! " + tim.Nama + " meluncurkan rudal nuklir!");
            NuklirLuncur?.Invoke(titik, Data.Nuklir.Jatuh);
            return true;
        }

        // ------------------------------------------------------------------ jalannya waktu

        private void FixedUpdate() => Langkah(Time.fixedDeltaTime);

        /// <summary>Satu langkah fisika (padanan _physics_process). Publik supaya uji bisa memajukan waktu tanpa bingkai.</summary>
        public void Langkah(float dt)
        {
            if (Dunia == null || Dunia.Berakhir) return;
            foreach (var t in Dunia.DaftarTim)
            {
                JalankanRiset(t, dt);
                JalankanHasil(t, dt);
                JalankanKhas(t, dt);
                if (_jedaNuklir.TryGetValue(t.Id, out var jeda)) _jedaNuklir[t.Id] = Mathf.Max(0f, jeda - dt);
            }
            JalankanProyek(dt);
            JalankanPahlawan(dt);
            JalankanRudal(dt);
        }

        private void JalankanRiset(Tim t, float dt)
        {
            // Tanpa balai kota atau landmark, riset tertunda.
            if (!_risetJalan.TryGetValue(t.Id, out var r) || !AdaTempatRiset(t)) return;
            r.Sisa -= dt;
            if (r.Sisa > 0f) return;
            _risetJalan.Remove(t.Id);
            BeriTeknologi(t, r.Nama);
            if (t == Dunia.Pemain) Dunia.KirimPesan("Riset selesai: " + Data.Riset[r.Nama].Nama);
        }

        private void JalankanHasil(Tim t, float dt)
        {
            _laju.Clear();
            foreach (var nama in t.Teknologi)
            {
                if (!CobaKhas(nama, out var khas) || !JenisBahan(khas.Jenis)) continue;
                float lama = _laju.TryGetValue(khas.Jenis, out var l) ? l : 0f;
                _laju[khas.Jenis] = Mathf.Min(BatasLajuKhas, lama + khas.Nilai);
            }
            foreach (var nama in t.Teknologi)
                if (Data.Riset.CobaAmbil(nama, out var r)) TambahLaju(_laju, r.Hasil);
            foreach (var b in Dunia.DaftarBangunan)
                if (b.Tim == t && b.Selesai()) TambahLaju(_laju, Data.Bangunan[b.Jenis].Hasil);
            if (_laju.Count == 0) return;
            foreach (var kv in _laju)
            {
                var kunci = (t.Id, kv.Key);
                _pecahan.TryGetValue(kunci, out var lama);
                double total = lama + (double)kv.Value * dt;
                if (total >= 1.0) t.Tambah(kv.Key, (int)total);
                _pecahan[kunci] = total % 1.0;
            }
        }

        private static void TambahLaju(Dictionary<string, float> laju, IReadOnlyDictionary<string, float> hasil)
        {
            if (hasil.Count == 0) return;
            if (hasil is Dictionary<string, float> kamus)   // jalur tanpa alokasi
            {
                foreach (var kv in kamus)
                    laju[kv.Key] = (laju.TryGetValue(kv.Key, out var lama) ? lama : 0f) + kv.Value;
                return;
            }
            foreach (var kv in hasil)
                laju[kv.Key] = (laju.TryGetValue(kv.Key, out var lama) ? lama : 0f) + kv.Value;
        }

        private void JalankanKhas(Tim t, float dt)
        {
            bool amuk = false, pasukan = false;
            float pulih = 0f;
            foreach (var nama in t.Teknologi)
            {
                if (!CobaKhas(nama, out var khas)) continue;
                switch (khas.Jenis)
                {
                    case "amuk": amuk = true; break;
                    case "pasukan": pasukan = true; break;
                    case "pulih": pulih += khas.Nilai; break;
                }
            }
            if (amuk && !_sudahAmuk.Contains(t.Id))
            {
                bool rusak = false;
                foreach (var b in Dunia.DaftarBangunan)
                    if (b.Tim == t && b.Selesai() && b.Hp < b.HpMaks * BatasRusak) { rusak = true; break; }
                if (rusak)
                {
                    _sudahAmuk.Add(t.Id);
                    t.GabungPengubah(BonusAmuk);
                    Dunia.KirimPesan("Amuk Ranggalawe! Serangan " + t.Nama + " menguat.");
                }
            }
            if (pulih > 0f)
            {
                float laju = Mathf.Min(BatasPulihKhas, pulih);
                foreach (var u in Dunia.DaftarUnit)
                    if (u.Tim == t) u.Pulihkan(laju * dt);
            }
            if (pasukan)
            {
                float waktu = (_waktuPalapa.TryGetValue(t.Id, out var w) ? w : JedaPalapa) - dt;
                if (waktu <= 0f)
                {
                    waktu = JedaPalapa;
                    for (int i = 0; i < 2; i++)
                    {
                        if (t.Pop >= t.PopBatas) continue;
                        var u = BuatDekatMarkas("prajurit", t);
                        if (u == null) continue;
                        u.HpMaks *= 1.4f;
                        u.Hp = u.HpMaks;
                    }
                }
                _waktuPalapa[t.Id] = waktu;
            }
        }

        private void JalankanProyek(float dt)
        {
            for (int i = _proyek.Count - 1; i >= 0; i--)
            {
                var b = _proyek[i];
                if (b == null || !b.Hidup || b.Selesai()) _proyek.RemoveAt(i);
                else b.Bangun(dt / Data.Bangunan[b.Jenis].Waktu);
            }
        }

        private void JalankanPahlawan(float dt)
        {
            if (Entitas.Sah(Pahlawan))
            {
                var pos = Pahlawan.transform.position;
                float pulih = AuraPulih * Pahlawan.Tim.Kali(KunciPengubah.Pulih) * dt;
                foreach (var u in Dunia.DaftarUnit)
                    if (u.Tim == Pahlawan.Tim && Vector3.Distance(u.transform.position, pos) <= JarakAura) u.Pulihkan(pulih);
                return;
            }
            _waktuPahlawan -= dt;
            if (_waktuPahlawan <= 0f) PanggilRoziq();
        }

        private void JalankanRudal(float dt)
        {
            for (int i = _rudal.Count - 1; i >= 0; i--)
            {
                var r = _rudal[i];
                r.Sisa -= dt;
                if (r.Sisa > 0f) continue;
                _rudal.RemoveAt(i);
                if (r.Tanda != null) Destroy(r.Tanda);
                Ledakkan(r.Titik);
            }
        }

        private void Ledakkan(Vector3 titik)
        {
            NuklirJatuh?.Invoke(titik);
            float radius = Data.Nuklir.Radius;
            var tempur = Dunia.AmbilModul("tempur") as ITempur;
            foreach (var e in Dunia.SemuaEntitas())
            {
                if (e == null || !e.Hidup) continue;
                float jarak = e.JarakDari(titik);
                if (jarak > radius) continue;
                float luka = Data.Nuklir.Luka * (1f - 0.6f * jarak / radius);
                if (tempur != null) tempur.BeriLuka(e, luka, null);
                else e.Kena(luka);
            }
            var api = EfekPeradaban.Tambah(Dunia.transform, Primitif.Bola, titik, Vector3.one * 2f, new Color(1f, 0.7f, 0.2f, 0.85f), "ApiNuklir");
            StartCoroutine(EfekPeradaban.AnimasiApi(api, radius));
        }

        // ------------------------------------------------------------------ unit dan bangunan baru

        private void EntitasBaru(Entitas e)
        {
            if (e is Unit unit)
            {
                if (PunyaJenisKhas(unit.Tim, "perkuat")) Perkuat(unit);
                return;
            }
            var b = (Bangunan)e;
            if (!Data.Bangunan[b.Jenis].Landmark) return;
            EfekPeradaban.HiasLandmark(b);
            if (b.Selesai()) LandmarkRampung(b);
            else b.Rampung += LandmarkRampung;
        }

        /// <summary>
        /// Bangunan khas rampung: bonusnya berlaku (sekali per tim per jenis; bangunan yang runtuh lalu didirikan lagi tidak melipatgandakannya).
        /// Tidak ada naik zaman: hanya bonus dan pesan.
        /// </summary>
        private void LandmarkRampung(Bangunan b)
        {
            if (_landmarkJadi.Contains(b)) return;
            _landmarkJadi.Add(b);
            var d = Data.Bangunan[b.Jenis];
            if (_bonusDiberi.Add((b.Tim.Id, b.Jenis))) BeriBonus(b.Tim, d.Bonus);
            b.Tim.PancarkanBerubah();
            Dunia.KirimPesan(b.Tim.Nama + " mendirikan " + d.Nama + ".");
        }

        /// <summary>Seruduk Kebo Kicak: lebih cepat dan lebih tahan.</summary>
        private static void Perkuat(Unit u)
        {
            u.LajuMaks *= 1.2f;
            var agen = u.GetComponent<NavMeshAgent>();
            if (agen != null) agen.speed = u.LajuMaks;
            u.HpMaks *= 1.15f;
            u.Hp *= 1.15f;
        }

        private void PanggilRoziq()
        {
            Pahlawan = BuatDekatMarkas("roziq", Dunia.Pemain);
            if (Pahlawan == null) return;
            _waktuPahlawan = JedaPahlawan;
            PapanNamaPahlawan = EfekPeradaban.PapanNama(Dunia.transform, Pahlawan.transform, "Roziq", new Color(1f, 0.85f, 0.3f), Tampilan.ModelPrefab.TinggiPapanNama("roziq"),
                () => Dunia != null && Dunia.Kamera != null ? Dunia.Kamera.Kamera : null);
            Pahlawan.Mati += _ =>
            {
                _waktuPahlawan = JedaPahlawan;
                Dunia.KirimPesan("Roziq terluka parah. Ia kembali dalam " + (int)JedaPahlawan + " detik.");
            };
        }

        /// <summary>Null bila tim sudah tidak punya balai kota.</summary>
        private Unit BuatDekatMarkas(string jenis, Tim tim)
        {
            foreach (var b in Dunia.DaftarBangunan)
            {
                if (b.Tim != tim || b.Jenis != "balai_kota" || !b.Selesai() || !b.Hidup) continue;
                var p = b.transform.position;
                float arah = p.z != 0f ? -Mathf.Sign(p.z) : 1f;
                return Dunia.BuatUnit(jenis, tim, p + new Vector3(4f, 0f, arah * 5f));
            }
            return null;
        }

        // ------------------------------------------------------------------ tempat

        /// <summary>Padanan tempat_kosong: di dalam peta, tidak menabrak rintangan, tidak menimpa sumber daya.</summary>
        public bool TempatKosong(string jenis, Vector3 titik)
        {
            float ukuran = Data.Bangunan[jenis].Ukuran;
            var alas = Geo.Tumbuh(new Rect(titik.x - ukuran * 0.5f, titik.z - ukuran * 0.5f, ukuran, ukuran), 1f);
            if (Dunia.Medan)
            {
                // Medan Jatim: daratan, dalam batas, tanpa rintangan (Peta.AlasBebas), dan hanya di daerah milik pemain.
                if (!Dunia.Peta.AlasBebas(alas, Dunia.Pemain)) return false;
                if (Dunia.Wilayah != null && !Dunia.Wilayah.BolehBangunAlas(Dunia.Pemain, alas)) return false;
            }
            else
            {
                float s = Peta.Setengah;
                if (alas.xMin < -s || alas.yMin < -s || alas.xMax > s || alas.yMax > s) return false;
                foreach (var r in Dunia.Peta.Rintangan)
                    if (r.Overlaps(alas)) return false;
            }
            foreach (var sd in Dunia.DaftarSumber)
            {
                var p = sd.transform.position;
                if (Geo.Tumbuh(alas, sd.Radius).Contains(new Vector2(p.x, p.z))) return false;
            }
            return true;
        }

        private Vector3? CariTempat(Tim tim, string jenis)
        {
            foreach (var pusat in Dunia.DaftarBangunan)
            {
                if (pusat.Tim != tim || pusat.Jenis != "balai_kota") continue;
                var p = pusat.transform.position;
                foreach (float jari in new[] { 11f, 15f, 19f, 24f })
                {
                    for (int i = 0; i < 12; i++)
                    {
                        float sudut = 2f * Mathf.PI * i / 12f;
                        // Godot: Vector3(jari, 0, 0).rotated(UP, sudut) = (jari cos, 0, -jari sin).
                        var titik = p + new Vector3(jari * Mathf.Cos(sudut), 0f, -jari * Mathf.Sin(sudut));
                        if (TempatKosong(jenis, titik)) return titik;
                    }
                }
            }
            return null;
        }

        private List<Unit> WargaTerdekat(Tim tim, Vector3 titik, int banyak)
        {
            var warga = new List<Unit>();
            foreach (var u in Dunia.DaftarUnit)
                if (u.Tim == tim && u.Jenis == "warga") warga.Add(u);
            // Yang menganggur didahulukan, lalu yang terdekat.
            warga.Sort((a, b) =>
            {
                bool ma = a.Tugas == null, mb = b.Tugas == null;
                if (ma != mb) return ma ? -1 : 1;
                return (a.transform.position - titik).sqrMagnitude.CompareTo((b.transform.position - titik).sqrMagnitude);
            });
            if (warga.Count > banyak) warga.RemoveRange(banyak, warga.Count - banyak);
            return warga;
        }

        // ------------------------------------------------------------------ pembantu

        private bool AdaTempatRiset(Tim tim)
        {
            foreach (var b in Dunia.DaftarBangunan)
                if (b.Tim == tim && b.Hidup && b.Selesai() && TempatBisaRiset(b)) return true;
            return false;
        }

        private static bool TempatBisaRiset(Bangunan b) => b.Jenis == "balai_kota" || Data.Bangunan[b.Jenis].Landmark;

        private static Dictionary<string, int> KaliBiaya(Tim tim, IReadOnlyDictionary<string, int> biaya, float kali)
        {
            var hasil = new Dictionary<string, int>();
            foreach (var kv in biaya)
            {
                double k = kali * (kv.Key == "minyak" ? tim.Kali(KunciPengubah.BiayaMinyak) : 1f);
                hasil[kv.Key] = (int)Math.Round(kv.Value * k, MidpointRounding.AwayFromZero);
            }
            return hasil;
        }

        private static void Kocok<T>(List<T> daftar)
        {
            for (int i = daftar.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                var x = daftar[i]; daftar[i] = daftar[j]; daftar[j] = x;
            }
        }
    }
}
