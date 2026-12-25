using System;
using System.Collections.Generic;
using AsSiyadah.Inti;
using UnityEngine;
using TempurModul = AsSiyadah.Tempur.Tempur;

namespace AsSiyadah.Penghuni
{
    /// <summary>
    /// Penghuni AI medan Jatim (paket C): 37 daerah lawan berpenghuni, AI HANYA bertahan. Modul ini dipasang otomatis lewat refleksi
    /// (<c>PenemuModul</c>) dan tidak melakukan apa-apa di arena (<c>Dunia.Medan == false</c>). Pengganti <c>Lawan</c> di Jatim.
    ///
    /// Data dulu: tiap daerah = <see cref="RekamDaerah"/> (penempatan dari <see cref="TataLetak"/>, siapa yang gugur). Entitas hanya ada
    /// bila pemain dekat: pemain atau kamera (zoom dekat) ≤ <see cref="RekamDaerah.JarakBangun"/> m dari tepi poligon membangunkan daerah
    /// (<see cref="Aktifkan"/>, dibuat bertahap ±<see cref="KuotaBuat"/> entitas per bingkai); 30 detik tak ada yang dekat dan tak siaga
    /// meredamnya (<see cref="Redam"/>: <c>Dunia.Lepas</c> semua, darah disimpan). Paling banyak <see cref="BatasAktif"/> daerah aktif bersamaan.
    ///
    /// Perilaku: penjaga diam di pos; aggro bawaan <c>Tempur</c> (±10 m); kembali ke pos bila terdorong >2,5 m (cek tiap detik, <see cref="TugasPulang"/>);
    /// tali kejar 30 m (40 m saat siaga) dan tak keluar poligon >25 m. Siaga 20 detik bila penghuni daerah terluka (event <c>Terluka</c>) atau unit
    /// pemain masuk jarak pandang (30 m dari markas): semua penjaga menganggur membalas (<see cref="TugasBela"/>), sekali per 3 detik.
    /// Penjaga gugur tidak diganti; tidak ada ekonomi, latih, atau serangan keluar.
    ///
    /// Titik sambung paket lain: <c>Dunia.EntitasDitambah</c> dengan <c>e.Daerah == "mojokerto"</c> dan <c>Jenis == "balai_kota"</c> = balai bos
    /// (segel <c>Kebal</c> dipasang paket kepemilikan SETIAP kali daerah bangun); <see cref="Balai"/>; <see cref="Bubarkan"/> dipanggil otomatis
    /// saat <c>Wilayah.DaerahDirebut</c> (entitas yang ada dibiarkan; paket kepemilikan memindahkan bangunan dan melepas pasukan).
    /// </summary>
    [UrutanModul(42, Nama = "penjaga")]
    public sealed class PenjagaDaerah : Modul
    {
        /// <summary>Daerah aktif (membangun atau bangun) paling banyak sekian bersamaan. Bawaan 4; hanya uji beban yang menaikkannya (kembalikan ke 4 sesudahnya: domain reload mati).</summary>
        public static int BatasAktif = 4;
        public const int KuotaBuat = 8;
        public const float SelangPemicu = 0.5f;
        public const float SelangJaga = 1f;
        public const float TidurSetelah = 30f;
        public const float LamaSiaga = 20f;
        public const float SelangBalas = 3f;
        public const float JarakPandang = 30f;
        public const float TaliBiasa = 30f;
        public const float TaliSiaga = 40f;
        public const float JarakTinggalPos = 2.5f;
        public const float BatasLuarPoligon = 25f;
        private const int MaksPemicu = 64;
        private const float JarakCariPenyerang = 80f;

        /// <summary>Daerah mulai dibuat/dibangunkan (kunci).</summary>
        public event Action<string> DaerahBangun;
        /// <summary>Daerah diredam (kunci).</summary>
        public event Action<string> DaerahTidur;

        private readonly Dictionary<string, RekamDaerah> _rekam = new Dictionary<string, RekamDaerah>();
        private readonly List<RekamDaerah> _daftar = new List<RekamDaerah>();
        private readonly List<Vector3> _pemicu = new List<Vector3>(MaksPemicu + 1);
        private readonly List<Unit> _unitPemain = new List<Unit>(160);
        private Action<Entitas, float> _saatTerluka;
        private Action<Entitas> _saatDitambah;
        private Action<string> _saatDirebut;
        private TempurModul _tempur;
        private float _tungguPemicu, _tungguJaga;
        private bool _kameraAda;
        private Vector3 _kameraPos;

        private static List<Rect> _rintanganAwal;

        // ------------------------------------------------------------------ data publik

        /// <summary>
        /// Alas semua bangunan penghuni 37 daerah pada tingkat daerahnya masing-masing (Lamongan kosong), untuk bake NavMesh awal paket medan.
        /// Dihitung sekali dan disimpan; jangan diubah. Murni data (tanpa adegan).
        /// </summary>
        public static IReadOnlyList<Rect> RintanganAwal()
        {
            if (_rintanganAwal != null) return _rintanganAwal;
            var hasil = new List<Rect>();
            foreach (var kv in Data.Daerah)
            {
                if (kv.Value.Tingkat <= 0) continue;
                foreach (var p in TataLetak.Susun(kv.Key, kv.Value.Tingkat).Bangunan) hasil.Add(p.Alas);
            }
            _rintanganAwal = hasil;
            return hasil;
        }

        public IReadOnlyList<RekamDaerah> Daftar => _daftar;

        public RekamDaerah Rekam(string kunci) => _rekam.TryGetValue(kunci, out var r) ? r : null;

        public bool Aktif(string kunci) => _rekam.TryGetValue(kunci, out var r) && !r.Bubar && r.Status != StatusDaerah.Tidur;

        public int JumlahAktif
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _daftar.Count; i++)
                    if (!_daftar[i].Bubar && _daftar[i].Status != StatusDaerah.Tidur) n++;
                return n;
            }
        }

        /// <summary>Jumlah unit AI hidup di semua daerah aktif (anggaran ±200).</summary>
        public int UnitAktif
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _daftar.Count; i++)
                    if (!_daftar[i].Bubar && _daftar[i].Status != StatusDaerah.Tidur)
                        foreach (var isi in _daftar[i].Pasukan) if (Entitas.Sah(isi.Wujud)) n++;
                return n;
            }
        }

        /// <summary>Balai kota penghuni daerah itu bila daerah bangun dan balainya hidup; selain itu null.</summary>
        public Bangunan Balai(string kunci)
        {
            if (!_rekam.TryGetValue(kunci, out var r)) return null;
            foreach (var isi in r.Bangunan)
                if (isi.Tempat.Jenis == "balai_kota") return Entitas.Sah(isi.Wujud) ? isi.Wujud as Bangunan : null;
            return null;
        }

        // ------------------------------------------------------------------ pemasangan

        public override void Pasang()
        {
            if (!Dunia.Medan)
            {
                enabled = false;   // arena: modul ini diam
                return;
            }
            _tempur = Dunia.AmbilModul<TempurModul>();
            _saatTerluka = SaatTerluka;
            _saatDitambah = SaatDitambah;
            foreach (var kv in Data.Daerah)
            {
                if (kv.Value.Tingkat <= 0 || SudahMilikPemain(kv.Key)) continue;
                var r = new RekamDaerah(kv.Key, kv.Value.Tingkat);
                _rekam[kv.Key] = r;
                _daftar.Add(r);
            }
            Dunia.EntitasDitambah += _saatDitambah;   // lebih awal dari ModulTampilan (urutan 60): warna daerah sudah terpasang saat model dibuat
            if (Dunia.Wilayah != null)
            {
                _saatDirebut = Bubarkan;
                Dunia.Wilayah.DaerahDirebut += _saatDirebut;
            }
        }

        private bool SudahMilikPemain(string kunci) =>
            Dunia.Wilayah != null ? Dunia.Wilayah.Milik(kunci) : Sesi.Dikuasai.Contains(kunci);

        private void OnDestroy()
        {
            var dunia = Dunia;
            if (dunia == null) return;
            if (_saatDitambah != null) dunia.EntitasDitambah -= _saatDitambah;
            if (_saatDirebut != null && dunia.Wilayah != null) dunia.Wilayah.DaerahDirebut -= _saatDirebut;
        }

        private void SaatDitambah(Entitas e)
        {
            if (e.Daerah.Length == 0 || e.WarnaTampil.HasValue || e.Tim != Dunia.Musuh) return;
            if (e is Bangunan && _rekam.TryGetValue(e.Daerah, out var r)) e.WarnaTampil = r.Warna;
        }

        // ------------------------------------------------------------------ API tidur-bangun

        /// <summary>
        /// Bangunkan daerah: entitas dibuat bertahap di bingkai-bingkai berikut. true bila daerah sudah/sedang aktif atau berhasil dimulai;
        /// false bila tak dikenal, sudah dibubarkan, atau sudah ada <see cref="BatasAktif"/> daerah aktif.
        /// </summary>
        public bool Aktifkan(string kunci)
        {
            if (!_rekam.TryGetValue(kunci, out var r) || r.Bubar) return false;
            if (r.Status != StatusDaerah.Tidur) return true;
            if (JumlahAktif >= BatasAktif) return false;
            r.Siapkan();
            r.Status = StatusDaerah.Membangun;
            r.IndeksBuat = 0;
            r.TerakhirDekat = Dunia.Waktu;
            BukaBatch(r);
            DaerahBangun?.Invoke(kunci);
            return true;
        }

        /// <summary>
        /// Tidurkan daerah: darah dan gugur-tidaknya disimpan ke rekaman, semua entitas yang masih hidup dilepas (<c>Dunia.Lepas</c>, tanpa efek
        /// kematian). Aman dipanggil saat daerah belum selesai dibuat.
        /// </summary>
        public void Redam(string kunci)
        {
            if (!_rekam.TryGetValue(kunci, out var r) || r.Bubar || r.Status == StatusDaerah.Tidur) return;
            BukaBatch(r);
            Simpan(r.Bangunan);
            Simpan(r.Pasukan);
            r.Status = StatusDaerah.Tidur;
            r.IndeksBuat = 0;
            r.Penyerang = null;
            TutupBatch(r);
            DaerahTidur?.Invoke(kunci);
        }

        /// <summary>
        /// Lepas daerah dari pengelolaan selamanya (daerah direbut pemain): entitas yang ada dibiarkan di dunia dan tidak pernah dilepas atau
        /// dibuat lagi. Dipanggil otomatis saat <c>Wilayah.DaerahDirebut</c>. Aman dipanggil berulang.
        /// </summary>
        public void Bubarkan(string kunci)
        {
            if (!_rekam.TryGetValue(kunci, out var r) || r.Bubar) return;
            r.Bubar = true;
            r.Penyerang = null;
            TutupBatch(r);
        }

        private void Simpan(List<IsiRekam> isi)
        {
            for (int i = 0; i < isi.Count; i++)
            {
                var x = isi[i];
                if (!x.Dibuat) continue;
                var e = x.Wujud;
                if (e == null || !e.Hidup)
                {
                    x.Gugur = true;
                }
                else
                {
                    x.Hp = e.Hp;
                    Dunia.Lepas(e);
                }
                x.Wujud = null;
                x.Dibuat = false;
            }
        }

        private void BukaBatch(RekamDaerah r)
        {
            if (r.BatchTerbuka) return;
            r.BatchTerbuka = true;
            Dunia.Peta.MulaiBatch();
        }

        private void TutupBatch(RekamDaerah r)
        {
            if (!r.BatchTerbuka) return;
            r.BatchTerbuka = false;
            Dunia.Peta.AkhiriBatch();
        }

        // ------------------------------------------------------------------ pembuatan bertahap

        private void FixedUpdate()
        {
            if (Dunia == null || !Dunia.Medan) return;
            float dt = Time.fixedDeltaTime;
            BuatBertahap();
            _tungguPemicu -= dt;
            if (_tungguPemicu <= 0f)
            {
                _tungguPemicu = SelangPemicu;
                PeriksaPemicu();
            }
            _tungguJaga -= dt;
            if (_tungguJaga <= 0f)
            {
                _tungguJaga = SelangJaga;
                Jaga();
            }
        }

        private void BuatBertahap()
        {
            int sisa = KuotaBuat;
            for (int k = 0; k < _daftar.Count && sisa > 0; k++)
            {
                var r = _daftar[k];
                if (r.Bubar || r.Status != StatusDaerah.Membangun) continue;
                int nb = r.Bangunan.Count, total = nb + r.Pasukan.Count;
                while (sisa > 0 && r.IndeksBuat < total)
                {
                    int i = r.IndeksBuat++;
                    var isi = i < nb ? r.Bangunan[i] : r.Pasukan[i - nb];
                    if (isi.Gugur) continue;
                    Buat(r, isi);
                    sisa--;
                }
                if (r.IndeksBuat >= total)
                {
                    r.Status = StatusDaerah.Bangun;
                    TutupBatch(r);
                }
            }
        }

        private void Buat(RekamDaerah r, IsiRekam isi)
        {
            var p = isi.Tempat;
            Entitas e;
            if (p.Bangunan)
            {
                bool ada = Dunia.Peta.Rintangan.Contains(p.Alas);
                var b = Dunia.BuatBangunan(p.Jenis, Dunia.Musuh, p.Titik, true, r.Kunci, ada);
                e = b;
            }
            else
            {
                e = Dunia.BuatUnit(p.Jenis, Dunia.Musuh, p.Titik, r.Kunci, r.Warna);
            }
            if (isi.Hp > 0f) e.Hp = Mathf.Min(isi.Hp, e.HpMaks);
            e.Terluka += _saatTerluka;
            isi.Wujud = e;
            isi.Dibuat = true;
        }

        // ------------------------------------------------------------------ tidur-bangun otomatis

        private void PeriksaPemicu()
        {
            float waktu = Dunia.Waktu;
            _pemicu.Clear();
            _unitPemain.Clear();
            var pemain = Dunia.Pemain;
            int nUnit = 0;
            foreach (var u in Dunia.DaftarUnit) if (u.Hidup && u.Tim == pemain) nUnit++;
            int langkah = nUnit / MaksPemicu + 1, hitung = 0;
            foreach (var u in Dunia.DaftarUnit)
            {
                if (!u.Hidup || u.Tim != pemain) continue;
                if (_unitPemain.Count < 160) _unitPemain.Add(u);
                if (hitung++ % langkah == 0 && _pemicu.Count < MaksPemicu) _pemicu.Add(u.Posisi);
            }
            foreach (var b in Dunia.DaftarBangunan)
                if (b.Hidup && b.Tim == pemain && _pemicu.Count < MaksPemicu + 8) _pemicu.Add(b.Posisi);
            var kamera = Dunia.Kamera;
            _kameraAda = kamera != null && kamera.Jarak <= 160f;
            if (_kameraAda)
            {
                _kameraPos = kamera.transform.position;
                _pemicu.Add(_kameraPos);
            }

            // 1. Perbarui "terakhir dekat", siagakan daerah aktif yang dimasuki pemain.
            for (int k = 0; k < _daftar.Count; k++)
            {
                var r = _daftar[k];
                if (r.Bubar) continue;
                if (JarakTerdekat(r) <= RekamDaerah.JarakBangun) r.TerakhirDekat = waktu;
                if (r.Status != StatusDaerah.Tidur && r.Siap) PeriksaJarakPandang(r);
            }
            // 2. Redam yang sudah lama tak dekat dan tak siaga.
            for (int k = 0; k < _daftar.Count; k++)
            {
                var r = _daftar[k];
                if (r.Bubar || r.Status == StatusDaerah.Tidur) continue;
                if (waktu - r.TerakhirDekat > TidurSetelah && !r.Siaga(waktu)) Redam(r.Kunci);
            }
            // 3. Bangunkan yang dekat (yang dilihat kamera lebih dulu, lalu terdekat). Bila penuh, redam lebih awal daerah aktif yang
            //    tak dekat lagi; untuk daerah yang dilihat kamera, boleh juga mengorbankan daerah aktif yang hanya dekat unit pemain
            //    dan tak dilihat kamera (mis. tetangga Lamongan), supaya layar tidak berisi daerah kosong.
            while (true)
            {
                RekamDaerah calon = null;
                float terbaik = float.MaxValue;
                bool calonKamera = false;
                for (int k = 0; k < _daftar.Count; k++)
                {
                    var r = _daftar[k];
                    if (r.Bubar || r.Status != StatusDaerah.Tidur) continue;
                    float d = JarakTerdekat(r);
                    if (d > RekamDaerah.JarakBangun) continue;
                    bool kam = DekatKamera(r);
                    float skor = d + (kam ? 0f : 1000f);
                    if (skor < terbaik) { terbaik = skor; calon = r; calonKamera = kam; }
                }
                if (calon == null) break;
                if (JumlahAktif >= BatasAktif)
                {
                    RekamDaerah korban = null;
                    float tertua = float.MaxValue;
                    for (int k = 0; k < _daftar.Count; k++)
                    {
                        var r = _daftar[k];
                        if (r.Bubar || r.Status == StatusDaerah.Tidur || r.Siaga(waktu)) continue;
                        if (JarakTerdekat(r) <= RekamDaerah.JarakBangun) continue;
                        if (r.TerakhirDekat < tertua) { tertua = r.TerakhirDekat; korban = r; }
                    }
                    if (korban == null && calonKamera)
                    {
                        float terjauh = -1f;
                        for (int k = 0; k < _daftar.Count; k++)
                        {
                            var r = _daftar[k];
                            if (r.Bubar || r.Status == StatusDaerah.Tidur || r.Siaga(waktu) || DekatKamera(r)) continue;
                            float d = Geo.JarakDatar(r.Pusat, _kameraPos);
                            if (d > terjauh) { terjauh = d; korban = r; }
                        }
                    }
                    if (korban == null) break;
                    Redam(korban.Kunci);
                }
                if (!Aktifkan(calon.Kunci)) break;
            }
        }

        private bool DekatKamera(RekamDaerah r) => _kameraAda && r.JarakPerkiraan(_kameraPos) <= RekamDaerah.JarakBangun;
        private float JarakTerdekat(RekamDaerah r)
        {
            float terbaik = float.MaxValue;
            for (int i = 0; i < _pemicu.Count; i++)
            {
                float d = r.JarakPerkiraan(_pemicu[i]);
                if (d < terbaik) terbaik = d;
            }
            return terbaik;
        }

        private void PeriksaJarakPandang(RekamDaerah r)
        {
            float batas = r.Jangkauan + JarakPandang;
            Unit terdekat = null;
            float jarak = batas;
            for (int i = 0; i < _unitPemain.Count; i++)
            {
                var u = _unitPemain[i];
                if (!u.Hidup) continue;
                float d = Geo.JarakDatar(u.Posisi, r.Pusat);
                if (d < jarak) { jarak = d; terdekat = u; }
            }
            if (terdekat != null) Siaga(r, terdekat);
        }

        // ------------------------------------------------------------------ siaga dan penjagaan

        private void SaatTerluka(Entitas e, float luka)
        {
            if (e.Daerah.Length == 0 || !_rekam.TryGetValue(e.Daerah, out var r) || r.Bubar) return;
            if (e.Tim != Dunia.Musuh) return;
            Siaga(r, Dunia.MusuhTerdekat(Dunia.Musuh, e.Posisi, JarakCariPenyerang));
        }

        private void Siaga(RekamDaerah r, Entitas penyerang)
        {
            float waktu = Dunia.Waktu;
            r.AlarmSampai = waktu + LamaSiaga;
            r.TerakhirDekat = waktu;
            if (Entitas.Sah(penyerang)) r.Penyerang = penyerang;
        }

        private void Jaga()
        {
            float waktu = Dunia.Waktu;
            for (int k = 0; k < _daftar.Count; k++)
            {
                var r = _daftar[k];
                if (r.Bubar || r.Status == StatusDaerah.Tidur) continue;
                bool siaga = r.Siaga(waktu);
                float tali = siaga ? TaliSiaga : TaliBiasa;
                bool balas = siaga && _tempur != null && Entitas.Sah(r.Penyerang) && waktu >= r.PerintahBerikut;
                if (balas) r.PerintahBerikut = waktu + SelangBalas;
                if (!siaga) r.Penyerang = null;
                foreach (var isi in r.Pasukan)
                {
                    var u = isi.Wujud as Unit;
                    if (u == null || !u.Hidup || u.DiAtas != null) continue;
                    var pos = isi.Tempat.Titik;
                    var tugas = u.Tugas;
                    if (balas && ((tugas == null && !u.Berjalan) || tugas is TugasPulang))
                    {
                        u.BeriTugas(new TugasBela(_tempur, r.Penyerang, pos, tali));
                        continue;
                    }
                    if (tugas is TugasPulang || tugas is TugasBela) continue;
                    float jarak = Geo.JarakDatar(u.Posisi, pos);
                    if (tugas == null)
                    {
                        if (!u.Berjalan && jarak > JarakTinggalPos) u.BeriTugas(new TugasPulang(pos));
                        continue;
                    }
                    // tugas lain (serang otomatis bawaan Tempur): tali kejar dan batas poligon
                    if (jarak > tali || (jarak > 8f && Medan.JarakKeTepi(r.Kunci, u.Posisi) < -BatasLuarPoligon))
                    {
                        if (u.Berjalan) u.Berhenti();
                        u.BeriTugas(new TugasPulang(pos));
                    }
                }
            }
        }
    }
}

