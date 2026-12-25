using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kontrak;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace AsSiyadah.Tempur
{
    /// <summary>
    /// Tahap 4: serang, darah, proyektil, menara, pulih, dan menang/kalah (padanan skrip/modul/tempur.gd).
    /// Kontrak untuk modul lain: <see cref="ITempur"/> (Jangkauan, CariUntuk, SerangJalan, BeriLuka) dan
    /// <see cref="Serang"/>. Angka dan urutan persis Godot.
    ///
    /// Meta pada entitas yang dibaca modul tampilan (nama dan semantik sama dengan Godot):
    /// <c>siap_pada</c> = <see cref="Waktu"/> saat serangan berikutnya boleh (diatur tiap pukulan/tembakan; 0 = belum pernah),
    /// <c>kena_pada</c> = <see cref="Waktu"/> saat terakhir terkena luka (belum pernah = tak ada; baca dengan bawaan negatif).
    /// <see cref="Waktu"/> adalah jam modul ini (mulai 0 saat dipasang), bukan Dunia.Waktu; pembanding hanya perlu mendeteksi perubahan nilai.
    /// </summary>
    [UrutanModul(30)]
    public sealed class Tempur : Modul, ITempur
    {
        public const float SelangPindai = 0.3f;
        public const float JarakWaspada = 10f;   // musuh sedekat ini diserang sendiri oleh pasukan
        public const float JarakKejar = 18f;     // serangan otomatis menyerah bila sasaran sejauh ini
        public const float JedaPulih = 10f;      // detik tanpa diserang sebelum mulai pulih
        public const float LajuPulih = 1.5f;     // darah per detik
        public const float LajuPeluru = 35f;

        public const string MetaSiapPada = "siap_pada";
        public const string MetaKenaPada = "kena_pada";

        /// <summary>Jam modul (detik). Double supaya penjumlahan 1/60 tidak menyimpang selama berjam-jam.</summary>
        public double Waktu;

        /// <summary>Unit pemain yang gugur (tidak termasuk yang dilepas/menyerah); untuk statistik layar akhir.</summary>
        public int UnitPemainGugur { get; private set; }

        private bool _modeSerangJalan;
        private float _tungguPindai;
        private float _tungguPulih;
        private float _tungguPeringatan;
        private Aksi _aksiSerangJalan;
        private BarDarah _bar;
        private readonly Stack<Peluru> _kolamPeluru = new Stack<Peluru>();

        /// <summary>Langkah waktu tetap sebagai double (1/60 persis, bukan 0,016666668).</summary>
        internal static double LangkahDetik => Mathf.Approximately(Time.fixedDeltaTime, 1f / 60f) ? 1.0 / 60.0 : Time.fixedDeltaTime;

        public override void Pasang()
        {
            Dunia.PenanganPerintah.Add(Perintah);
            Dunia.PenyediaAksi.Add(SediakanAksi);
            Dunia.EntitasHilang += CekAkhir;
            Dunia.Selesai += TampilkanAkhir;
            var go = new GameObject("BarDarah", typeof(RectTransform));
            go.transform.SetParent(Ui, false);
            go.transform.SetSiblingIndex(0);
            _bar = go.AddComponent<BarDarah>();
            _bar.Pasang(Dunia, Ui);
        }

        private void OnDestroy()
        {
            var dunia = Dunia;
            if (dunia == null) return;
            dunia.EntitasHilang -= CekAkhir;
            dunia.Selesai -= TampilkanAkhir;
        }

        // ---------------------------------------------------------------- kontrak

        /// <summary>Perintahkan unit menyerang satu sasaran.</summary>
        public void Serang(Unit u, Entitas target)
        {
            if (Entitas.Sah(u) && Entitas.Sah(target) && u.Tim != target.Tim)
                u.BeriTugas(new TugasSerang(this, target, false));
        }

        public float Jangkauan(Unit unit) => unit.Jangkauan();

        public Entitas CariUntuk(Unit unit) =>
            CariMusuh(unit.Tim, unit.Posisi, JarakWaspadaUnit(unit), Jangkauan(unit) > 3f);

        /// <summary>Berjalan ke titik sambil menyerang musuh yang ditemui. Warga hanya berjalan.</summary>
        public void SerangJalan(IReadOnlyList<Unit> kelompok, Vector3 titik)
        {
            int kolom = Mathf.CeilToInt(Mathf.Sqrt(kelompok.Count));
            for (int i = 0; i < kelompok.Count; i++)
            {
                var u = kelompok[i];
                u.BeriTugas(null);  // penembak di tembok baru mau turun bila tanpa tugas
                var geser = new Vector3(i % kolom - (kolom - 1) / 2f, 0f, i / kolom - (kolom - 1) / 2f) * 1.5f;
                u.PerintahJalan(titik + geser);
                u.BeriTugas(u.Jenis == "warga" ? null : new TugasSerangJalan(this, u.Tujuan()));
            }
        }

        public void BeriLuka(Entitas target, float luka, Entitas asal)
        {
            if (!Entitas.Sah(target)) return;
            target.Meta.Atur(MetaKenaPada, (float)Waktu);
            Peringatkan(target);
            target.Kena(luka);
            if (!Entitas.Sah(asal) || asal.Tim == target.Tim) return;
            if (target.Hidup && target is Unit sasaran)
                Balas(sasaran, asal);
            // Teman yang menganggur di dekatnya ikut membantu.
            var pos = target.Posisi;
            foreach (var u in Dunia.DaftarUnit)
            {
                if (u != target && u.Tim == target.Tim && u.Jenis != "warga"
                    && Vector3.Distance(u.Posisi, pos) < 8f)
                    Balas(u, asal);
            }
        }

        // ---------------------------------------------------------------- bantuan

        /// <summary>Jarak di bidang tanah dari titik ke tepi sasaran (bangunan dihitung kotak).</summary>
        public static float JarakKe(Entitas e, Vector3 titik)
        {
            if (e is Bangunan b) return Geo.JarakKe(b.Alas(), new Vector2(titik.x, titik.z));
            return e.JarakDari(titik);
        }

        /// <summary>Ruas tembok yang dinaiki sasaran, atau null. Petarung jarak dekat tidak bisa memukul ke atas: mereka harus meruntuhkan ruasnya.</summary>
        public static Bangunan TembokDari(Entitas e) => e is Unit u ? u.DiAtas : null;

        /// <summary>Musuh terdekat dalam jarak; unit didahulukan daripada bangunan.</summary>
        public Entitas CariMusuh(Tim pihak, Vector3 titik, float jarakMaks, bool bisaKeAtas = true)
        {
            Entitas hasil = null;
            float terbaik = jarakMaks;
            foreach (var u in Dunia.DaftarUnit)
            {
                if (u.Hidup && u.Tim != pihak && (bisaKeAtas || TembokDari(u) == null))
                {
                    float d = JarakKe(u, titik);
                    if (d < terbaik) { terbaik = d; hasil = u; }
                }
            }
            if (hasil != null) return hasil;
            foreach (var b in Dunia.DaftarBangunan)
            {
                if (b.Hidup && b.Tim != pihak)
                {
                    float d = JarakKe(b, titik);
                    if (d < terbaik) { terbaik = d; hasil = b; }
                }
            }
            return hasil;
        }

        public float JarakWaspadaUnit(Unit u)
        {
            if (TembokDari(u) != null) return Jangkauan(u);  // yang di tembok tidak mengejar
            return Mathf.Max(JarakWaspada, Jangkauan(u) + 2f);
        }

        private void Balas(Unit u, Entitas penyerang)
        {
            if (u.Tugas == null && !u.Berjalan)
                u.BeriTugas(new TugasSerang(this, penyerang, true));
            else if (u.Tugas is TugasSerang t && t.Otomatis && penyerang is Unit && Entitas.Sah(t.Target) && t.Target is Bangunan)
                u.BeriTugas(new TugasSerang(this, penyerang, true));
        }

        private void Peringatkan(Entitas target)
        {
            if (target.Tim == Dunia.Pemain && _tungguPeringatan <= 0f)
            {
                _tungguPeringatan = 15f;
                Dunia.KirimPesan(target is Bangunan ? "Bangunanmu diserang!" : "Pasukanmu diserang!");
            }
        }

        /// <summary>Satu pukulan atau tembakan bila jedanya sudah lewat. <paramref name="serang"/>, <paramref name="jangkauan"/>, <paramref name="jeda"/>, <paramref name="kaliBangunan"/> dari data penyerang (jangkauan dasar, bukan bonus tembok).</summary>
        internal void Pukul(Entitas penyerang, Entitas target, float serang, float jangkauan, float jeda, float kaliBangunan)
        {
            if (Waktu < penyerang.Meta.Angka(MetaSiapPada, 0f)) return;
            penyerang.Meta.Atur(MetaSiapPada, (float)(Waktu + jeda));
            float luka = serang * penyerang.Tim.Kali(KunciPengubah.Serang);
            if (target is Bangunan) luka *= kaliBangunan;
            if (jangkauan <= 3f)
            {
                BeriLuka(target, luka, penyerang);
                return;
            }
            var p = AmbilPeluru();
            p.Mulai(this, target, penyerang, luka,
                penyerang.Posisi + new Vector3(0f, penyerang is Bangunan ? 5.5f : 1.1f, 0f));
        }

        internal void PukulUnit(Unit u, Entitas target)
        {
            var d = Data.Unit[u.Jenis];
            Pukul(u, target, d.Serang, d.Jangkauan, d.Jeda, d.KaliBangunan);
        }

        private Peluru AmbilPeluru()
        {
            while (_kolamPeluru.Count > 0)
            {
                var p = _kolamPeluru.Pop();
                if (p != null) return p;
            }
            var go = new GameObject("Peluru");
            go.transform.SetParent(Dunia.transform, false);
            return go.AddComponent<Peluru>();
        }

        internal void KembalikanPeluru(Peluru p)
        {
            p.gameObject.SetActive(false);
            _kolamPeluru.Push(p);
        }

        // ---------------------------------------------------------------- tiap langkah

        private void FixedUpdate()
        {
            if (Dunia == null) return;
            float delta = Time.fixedDeltaTime;
            Waktu += LangkahDetik;
            _tungguPeringatan -= delta;
            _tungguPindai -= delta;
            if (_tungguPindai <= 0f)
            {
                _tungguPindai = SelangPindai;
                foreach (var u in Dunia.DaftarUnit)
                {
                    if (u.Hidup && u.Jenis != "warga" && u.Tugas == null && !u.Berjalan)
                    {
                        var m = CariUntuk(u);
                        if (m != null) u.BeriTugas(new TugasSerang(this, m, true));
                    }
                }
            }
            foreach (var b in Dunia.DaftarBangunan)
            {
                if (!b.Hidup || !b.Selesai()) continue;
                var d = Data.Bangunan[b.Jenis];
                if (d.PunyaSerang && Waktu >= b.Meta.Angka(MetaSiapPada, 0f))
                {
                    var m = CariMusuh(b.Tim, b.Posisi, d.Jangkauan);
                    if (m != null) Pukul(b, m, d.Serang, d.Jangkauan, d.Jeda, 1f);
                }
            }
            _tungguPulih -= delta;
            if (_tungguPulih <= 0f)
            {
                _tungguPulih += 1f;
                foreach (var u in Dunia.DaftarUnit)
                {
                    if (u.Jenis != "warga" && u.Hp < u.HpMaks
                        && Waktu - u.Meta.Angka(MetaKenaPada, float.NegativeInfinity) >= JedaPulih)
                        u.Pulihkan(LajuPulih * u.Tim.Kali(KunciPengubah.Pulih));
                }
            }
        }

        // ---------------------------------------------------------------- perintah pemain

        private bool Perintah(IReadOnlyList<Unit> kelompok, Vector3 titik)
        {
            if (kelompok.Count == 0) return false;
            var musuh = MusuhDiklik(kelompok[0].Tim, titik);
            if (musuh != null)
            {
                _modeSerangJalan = false;
                for (int i = 0; i < kelompok.Count; i++) Serang(kelompok[i], musuh);
                return true;
            }
            var papan = Keyboard.current;
            bool ctrl = papan != null && papan.ctrlKey.isPressed;
            if (!(_modeSerangJalan || ctrl)) return false;
            _modeSerangJalan = false;
            var pilihan = Dunia.Pilihan;
            if (pilihan != null && SamaIsi(pilihan.Terpilih(), kelompok))
            {
                foreach (var u in kelompok) u.BeriTugas(null);
                pilihan.PerintahKelompok(titik);
                foreach (var u in kelompok)
                    u.BeriTugas(u.Jenis == "warga" ? null : new TugasSerangJalan(this, u.Tujuan()));
            }
            else SerangJalan(kelompok, titik);
            return true;
        }

        private static bool SamaIsi(List<Unit> a, IReadOnlyList<Unit> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++) if (a[i] != b[i]) return false;
            return true;
        }

        /// <summary>Musuh di bawah kursor: di titik tanah, atau (klik dari tetikus) pada badannya di layar.</summary>
        private Entitas MusuhDiklik(Tim pihak, Vector3 titik)
        {
            var kamera = Dunia.Kamera != null ? Dunia.Kamera.Kamera : null;
            var tetikus = Mouse.current;
            var asalSinar = new Ray();
            Vector2 posTetikus = Vector2.zero;
            bool dariTetikus = false;
            if (kamera != null && tetikus != null)
            {
                posTetikus = tetikus.position.ReadValue();
                asalSinar = kamera.ScreenPointToRay(posTetikus);
                var bidang = new Plane(Vector3.up, 0f);
                if (bidang.Raycast(asalSinar, out float jarak))
                    dariTetikus = Vector3.Distance(asalSinar.GetPoint(jarak), titik) < 0.5f;
            }
            float terbaik = 28f * UiBantu.SkalaKanvas;
            Entitas hasil = null;
            foreach (var u in Dunia.DaftarUnit)
            {
                if (u.Tim == pihak || !u.Hidup) continue;
                if (dariTetikus)
                {
                    var s = kamera.WorldToScreenPoint(u.Posisi + new Vector3(0f, 0.8f, 0f));
                    float d = Vector2.Distance(new Vector2(s.x, s.y), posTetikus);
                    if (d < terbaik) { terbaik = d; hasil = u; }
                }
                if (hasil == null && u.JarakDari(titik) < 0.6f) hasil = u;
            }
            if (hasil != null) return hasil;
            foreach (var b in Dunia.DaftarBangunan)
            {
                if (b.Tim == pihak || !b.Hidup) continue;
                var r = b.Alas();
                if (Geo.Tumbuh(r, 0.5f).Contains(new Vector2(titik.x, titik.z)))
                    return b;
                if (dariTetikus)
                {
                    var kotak = new Bounds(new Vector3(r.x + r.width * 0.5f, 1.5f, r.y + r.height * 0.5f), new Vector3(r.width, 3f, r.height));
                    if (kotak.IntersectRay(asalSinar)) return b;
                }
            }
            return null;
        }

        private void SediakanAksi(IReadOnlyList<Entitas> terpilih, List<Aksi> hasil)
        {
            bool ada = false;
            for (int i = 0; i < terpilih.Count && !ada; i++)
                ada = terpilih[i] is Unit u && u.Jenis != "warga" && u.Tim == Dunia.Pemain;
            if (!ada)
            {
                _modeSerangJalan = false;
                return;
            }
            if (_aksiSerangJalan == null)
                _aksiSerangJalan = new Aksi("Serang Jalan", () => _modeSerangJalan = !_modeSerangJalan, true,
                    "Berjalan sambil menyerang musuh di jalan. Bisa juga Ctrl + klik kanan.");
            _aksiSerangJalan.Teks = _modeSerangJalan ? "Serang Jalan: klik kanan" : "Serang Jalan";
            hasil.Add(_aksiSerangJalan);
        }

        // ---------------------------------------------------------------- menang dan kalah

        private void CekAkhir(Entitas e)
        {
            // Dilepas = menyerah (Dunia.Lepas), bukan gugur: tidak menghitung dan tidak mengakhiri pertempuran.
            if (e.Dilepas) return;
            if (e is Unit && e.Tim == Dunia.Pemain) UnitPemainGugur++;
            // Medan Jatim: penghuni AI satu tim bersama dan bertahan saja; hanya pemain yang bisa kalah
            // (menang = 38 daerah dikuasai, diputuskan paket kepemilikan lewat Dunia.Akhiri(true)).
            if (Dunia.Medan && e.Tim != Dunia.Pemain) return;
            var t = e.Tim;
            foreach (var u in Dunia.DaftarUnit) if (u.Tim == t) return;
            foreach (var b in Dunia.DaftarBangunan) if (b.Tim == t) return;
            Dunia.Akhiri(t != Dunia.Pemain);
        }

        private void TampilkanAkhir(bool menang)
        {
            // Medan Jatim: layar akhir dengan statistik; "Main lagi" memuat ulang Jatim, "Kembali ke peta" pulang ke peta kampanye (pintasan dua arah).
            if (Dunia.Medan)
            {
                var hasil = new HasilAkhir
                {
                    Menang = menang,
                    Waktu = Dunia.Waktu,
                    UnitHilang = UnitPemainGugur,
                    DaerahDikuasai = Dunia.Wilayah != null ? Dunia.Wilayah.Jumlah : Sesi.Dikuasai.Count,
                    DaerahTotal = Wilayah.Total,
                };
                LayarAkhir.Tampilkan(Ui, hasil, Sesi.KeKampanye, UlangiJatim);
                return;
            }
            // Ada peta kampanye: modul peradaban yang mengurus tengah layar.
            bool kampanye = !Dunia.Medan && SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Kampanye.unity") >= 0;
            LayarAkhir.Buat(Ui, menang, kampanye, new HasilAkhir { Menang = menang, Waktu = Dunia.Waktu, UnitHilang = UnitPemainGugur });
        }

        /// <summary>"Main lagi" di Jatim: muat ulang adegan yang sedang berjalan sebagai medan Jatim (<c>Utama</c> membangun dunia baru).</summary>
        private static void UlangiJatim()
        {
            Time.timeScale = 1f;
            Sesi.Mode = ModeMedan.Jatim;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
