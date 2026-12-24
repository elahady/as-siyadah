using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AsSiyadah.Suara
{
    /// <summary>
    /// Port <c>skrip/modul/suara.gd</c> sebagai MonoBehaviour mandiri (belum bergantung pada Dunia/Modul):
    /// kolam 18 AudioSource 3D untuk efek (redaman jarak, jeda minimum antar bunyi, volume per peristiwa, nada acak
    /// 0,93-1,07), satu pemutar antarmuka, sirene nuklir berulang, dan dua musik berulang (damai dan tempur) yang
    /// dicampur halus menurut pertempuran. Tombol M mematikan atau menyalakan musik.
    ///
    /// Cara pakai: pasang pada satu GameObject, lalu sambungkan event tampilan <c>Peristiwa(string, Vector3)</c> ke
    /// <see cref="Bunyikan"/> (lihat <see cref="PenghubungSuara"/>). Untuk konteks lain: <see cref="Pesan"/>,
    /// <see cref="Akhir"/>, <see cref="SetTempur"/>, <see cref="SetSirene"/>, <see cref="JumlahTerpilih"/>,
    /// <see cref="PerintahDiberikan"/>, <see cref="BunyiTombol"/>.
    ///
    /// Perbedaan dari Godot (disengaja): (1) peristiwa 3D di luar jarak maksimum (100) dibuang, bukan diputar
    /// sunyi; (2) <c>AudioSource.volume</c> Unity dibatasi 1, jadi bunyi antarmuka +2 dB (ledakan nuklir) menjadi 0 dB;
    /// (3) redaman memakai rolloff logaritmik Unity (min 14, maks 100), mendekati 1/jarak milik Godot.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PemutarSuara : MonoBehaviour
    {
        [Tooltip("Mulai membangkitkan musik di benang lain begitu Start() berjalan.")]
        [SerializeField] private bool musikOtomatis = true;

        /// <summary>Transform pendengar (kamera). Bila kosong dicari AudioListener di adegan (sekali per 2 detik).</summary>
        public Transform Pendengar;

        /// <summary>Sumber waktu detik; bisa diganti untuk uji. Bawaan: waktu nyata (tak terpengaruh Time.timeScale).</summary>
        public Func<double> Jam = () => Time.unscaledTimeAsDouble;

        /// <summary>Musik menyala. Tombol M membaliknya.</summary>
        public bool MusikNyala { get; private set; } = true;
        /// <summary>Bacaan untuk HUD: musik dimatikan.</summary>
        public bool Mati => !MusikNyala;
        /// <summary>Sama dengan <see cref="Mati"/> (nama alternatif untuk HUD).</summary>
        public bool Bisu => !MusikNyala;

        /// <summary>Dipancarkan saat musik dinyalakan/dimatikan (argumen: MusikNyala).</summary>
        public event Action<bool> MusikBerubah;
        /// <summary>Teks status seperti pesan Godot ("Musik nyala"/"Musik mati") untuk ditampilkan HUD.</summary>
        public event Action<string> PesanStatus;

        public bool Tempur => _tempur;
        public bool SireneMenyala { get; private set; }
        public bool Selesai { get; private set; }
        public bool MusikSiap { get; private set; }
        /// <summary>0 = damai penuh, 1 = tempur penuh.</summary>
        public float CampurTempur => _campur;
        /// <summary>Volume linear AudioSource musik damai/tempur saat ini (setelah campuran, M, dan akhir permainan).</summary>
        public float VolumeDamai { get; private set; }
        public float VolumePerang { get; private set; }
        public int UkuranKolam => _kolam.Length;
        public int JumlahSedangBunyi3D
        {
            get
            {
                double sekarang = Jam();
                int n = 0;
                for (int i = 0; i < _kolam.Length; i++)
                {
                    if (sekarang < _akhirPutar[i]) n++;
                }
                return n;
            }
        }
        public string KlipUiTerakhir { get; private set; }
        public int BunyiDitolakJeda { get; private set; }
        public int BunyiDitolakPenuh { get; private set; }
        public int BunyiDitolakJauh { get; private set; }
        public IReadOnlyDictionary<string, int> HitungBunyi3D => _hitung;

        private Dictionary<string, AudioClip> _klip;
        private AudioSource[] _kolam;
        private double[] _akhirPutar;
        private AudioSource _ui;
        private AudioSource _sirene;
        private AudioSource _damai;
        private AudioSource _perang;
        private AudioClip _klipDamai;
        private AudioClip _klipPerang;
        private Task<Gelombang[]> _tugasMusik;
        private readonly Dictionary<string, double> _terakhir = new Dictionary<string, double>();
        private readonly Dictionary<string, int> _hitung = new Dictionary<string, int>();
        private float _sisaPerang;
        private float _campur;
        private bool _tempur;
        private int _pilihLama;
        private double _terakhirPilih = -10;
        private double _cariPendengarBerikut;

        private void Awake()
        {
            _klip = new Dictionary<string, AudioClip>(Sintesis.NamaEfek.Length);
            foreach (string nama in Sintesis.NamaEfek)
            {
                _klip[nama] = Sintesis.BuatKlip(Sintesis.Efek(nama));
            }

            _kolam = new AudioSource[PetaBunyi.KolamEfek];
            _akhirPutar = new double[PetaBunyi.KolamEfek];
            for (int i = 0; i < _kolam.Length; i++)
            {
                AudioSource p = BuatSumber("Efek3D_" + i);
                p.spatialBlend = 1f;
                p.rolloffMode = AudioRolloffMode.Logarithmic;
                p.minDistance = PetaBunyi.JarakPenuh;
                p.maxDistance = PetaBunyi.JarakMaks;
                p.dopplerLevel = 0f;
                p.spread = 0f;
                _kolam[i] = p;
            }

            _ui = BuatSumber("Antarmuka");
            _sirene = BuatSumber("Sirene");
            _sirene.clip = _klip["sirene"];
            _sirene.loop = true;
            _sirene.volume = DbKeLinear(PetaBunyi.VolumeSireneDb);
        }

        private void Start()
        {
            if (musikOtomatis)
            {
                MulaiMusik();
            }
        }

        private void OnDestroy()
        {
            if (_klip != null)
            {
                foreach (AudioClip k in _klip.Values)
                {
                    if (k != null) Destroy(k);
                }
            }
            if (_klipDamai != null) Destroy(_klipDamai);
            if (_klipPerang != null) Destroy(_klipPerang);
        }

        private AudioSource BuatSumber(string nama)
        {
            var go = new GameObject(nama);
            go.transform.SetParent(transform, false);
            AudioSource s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = false;
            s.spatialBlend = 0f;
            return s;
        }

        // ------------------------------------------------------------ musik

        /// <summary>
        /// Membangkitkan kedua musik di benang lain (permainan tidak tersendat), lalu memutarnya begitu siap
        /// (diperiksa tiap bingkai). Aman dipanggil berulang.
        /// </summary>
        public void MulaiMusik()
        {
            if (_tugasMusik != null)
            {
                return;
            }
            _tugasMusik = Task.Run(() => new[] { Sintesis.MusikDamai(), Sintesis.MusikPerang() });
        }

        private void PeriksaMusikSiap()
        {
            if (_tugasMusik == null || MusikSiap || !_tugasMusik.IsCompleted)
            {
                return;
            }
            MusikSiap = true;
            if (_tugasMusik.IsFaulted)
            {
                Debug.LogError("Sintesis musik gagal: " + _tugasMusik.Exception);
                return;
            }
            Gelombang[] hasil = _tugasMusik.Result;
            _klipDamai = Sintesis.BuatKlip(hasil[0]);
            _klipPerang = Sintesis.BuatKlip(hasil[1]);
            _damai = PutarMusik(_klipDamai, "MusikDamai");
            _perang = PutarMusik(_klipPerang, "MusikPerang");
        }

        private AudioSource PutarMusik(AudioClip klip, string nama)
        {
            AudioSource s = BuatSumber(nama);
            s.clip = klip;
            s.loop = true;
            s.volume = 0f;
            s.Play();
            return s;
        }

        // ------------------------------------------------------------ pemutaran efek

        /// <summary>
        /// Membunyikan peristiwa permainan (nama sama dengan sinyal <c>peristiwa</c> Godot) pada posisi dunia.
        /// Nama yang tidak dikenal diabaikan. Peristiwa tempur memperpanjang musik tempur 8 detik.
        /// </summary>
        public void Bunyikan(string nama, Vector3 posisi)
        {
            if (nama == NamaPeristiwa.NuklirLuncur)
            {
                SetSirene(true);
                BunyikanUi("peringatan", -4f);
                return;
            }
            if (nama == NamaPeristiwa.NuklirLedak)
            {
                SetSirene(false);
                BunyikanUi("nuklir_ledak", 2f);
                _sisaPerang = PetaBunyi.SisaPerangNuklir;
                return;
            }
            if (PetaBunyi.PeristiwaTempur(nama))
            {
                _sisaPerang = PetaBunyi.SisaPerangBiasa;
            }
            if (nama == null || !PetaBunyi.Peta.TryGetValue(nama, out EntriBunyi entri))
            {
                return;
            }
            double sekarang = Jam();
            if (_terakhir.TryGetValue(nama, out double terakhir) && sekarang - terakhir < entri.Jeda)
            {
                BunyiDitolakJeda++;
                return;
            }
            _terakhir[nama] = sekarang;
            if (TerlaluJauh(posisi))
            {
                BunyiDitolakJauh++;
                return;
            }
            if (Putar3D(entri.Klip, posisi, entri.Db, sekarang))
            {
                _hitung.TryGetValue(nama, out int n);
                _hitung[nama] = n + 1;
            }
            else
            {
                BunyiDitolakPenuh++;
            }
        }

        private bool Putar3D(string klip, Vector3 posisi, float db, double sekarang)
        {
            if (!_klip.TryGetValue(klip, out AudioClip ac))
            {
                return false;
            }
            for (int i = 0; i < _kolam.Length; i++)
            {
                if (sekarang < _akhirPutar[i])
                {
                    continue;
                }
                AudioSource p = _kolam[i];
                float nada = UnityEngine.Random.Range(0.93f, 1.07f);
                p.transform.position = posisi;
                p.clip = ac;
                p.volume = DbKeLinear(db);
                p.pitch = nada;
                p.Play();
                _akhirPutar[i] = sekarang + ac.length / nada;
                return true;
            }
            return false; // kolam penuh: bunyi dibuang seperti Godot
        }

        private bool TerlaluJauh(Vector3 posisi)
        {
            Transform p = Pendengar;
            if (p == null)
            {
                double sekarang = Jam();
                if (sekarang >= _cariPendengarBerikut)
                {
                    _cariPendengarBerikut = sekarang + 2.0;
                    AudioListener l = FindFirstObjectByType<AudioListener>();
                    if (l != null)
                    {
                        Pendengar = l.transform;
                    }
                }
                p = Pendengar;
            }
            if (p == null)
            {
                return false;
            }
            return (posisi - p.position).sqrMagnitude > PetaBunyi.JarakMaks * PetaBunyi.JarakMaks;
        }

        // ------------------------------------------------------------ antarmuka

        /// <summary>Bunyi antarmuka non-posisi (klik, pilih, perintah, peringatan, pesan, zaman, menang, kalah, ...).
        /// Satu pemutar: bunyi baru memotong yang lama, seperti Godot.</summary>
        public void BunyikanUi(string klip, float db = -6f)
        {
            if (_klip == null || !_klip.TryGetValue(klip, out AudioClip ac))
            {
                return;
            }
            _ui.clip = ac;
            _ui.volume = DbKeLinear(db);
            _ui.Play();
            KlipUiTerakhir = klip;
        }

        /// <summary>Padanan <c>dunia.pesan</c>: bunyi peringatan/zaman/pesan menurut isi teks.</summary>
        public void Pesan(string teks)
        {
            if (PetaBunyi.BunyiDariPesan(teks, out string klip, out float db))
            {
                BunyikanUi(klip, db);
            }
        }

        /// <summary>Padanan <c>dunia.selesai(menang)</c>: hentikan sirene, bunyi menang/kalah, redam musik.</summary>
        public void Akhir(bool menang)
        {
            Selesai = true;
            SetSirene(false);
            BunyikanUi(menang ? "menang" : "kalah", -2f);
        }

        /// <summary>Padanan sinyal <c>pressed</c> tombol UI: klik -8 dB.</summary>
        public void BunyiTombol()
        {
            BunyikanUi("klik", -8f);
        }

        /// <summary>Panggil tiap jumlah entitas terpilih berubah; berbunyi "pilih" saat bertambah (maks. 10 kali per detik).</summary>
        public void JumlahTerpilih(int jumlah)
        {
            double sekarang = Jam();
            if (jumlah > _pilihLama && sekarang - _terakhirPilih >= PetaBunyi.JedaPilih)
            {
                _terakhirPilih = sekarang;
                BunyikanUi("pilih", -9f);
            }
            _pilihLama = jumlah;
        }

        /// <summary>Klik kanan memberi perintah saat ada unit terpilih: bunyi "perintah".</summary>
        public void PerintahDiberikan()
        {
            BunyikanUi("perintah", -9f);
        }

        // ------------------------------------------------------------ kendali

        /// <summary>
        /// Memaksa musik bernuansa tempur (true) atau mengembalikannya ke otomatis (false). Dalam mode otomatis
        /// peristiwa tempur lewat <see cref="Bunyikan"/> menahan nuansa tempur 8 detik (20 detik setelah nuklir).
        /// Peralihan halus, 0,35 per detik.
        /// </summary>
        public void SetTempur(bool aktif)
        {
            _tempur = aktif;
        }

        /// <summary>Menyalakan atau mematikan sirene peringatan nuklir (berulang mulus).</summary>
        public void SetSirene(bool aktif)
        {
            if (aktif == SireneMenyala)
            {
                return;
            }
            SireneMenyala = aktif;
            if (aktif)
            {
                _sirene.Play();
            }
            else
            {
                _sirene.Stop();
            }
        }

        /// <summary>Membalik status musik (sama dengan menekan M) dan memberi tahu HUD.</summary>
        public void AlihkanMusik()
        {
            SetMusikNyala(!MusikNyala);
        }

        public void SetMusikNyala(bool nyala)
        {
            if (MusikNyala == nyala)
            {
                return;
            }
            MusikNyala = nyala;
            MusikBerubah?.Invoke(nyala);
            PesanStatus?.Invoke(nyala ? "Musik nyala" : "Musik mati");
        }

        // ------------------------------------------------------------ tiap bingkai

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb != null && kb.mKey.wasPressedThisFrame)
            {
                AlihkanMusik();
            }
            Perbarui(Time.deltaTime);
        }

        /// <summary>Satu langkah logika waktu (campuran musik). Dipanggil Update; terbuka untuk uji.</summary>
        public void Perbarui(float delta)
        {
            PeriksaMusikSiap();
            if (_damai == null)
            {
                return;
            }
            _sisaPerang = Mathf.Max(0f, _sisaPerang - delta);
            float sasaran = (_tempur || _sisaPerang > 0f) ? 1f : 0f;
            _campur = Mathf.MoveTowards(_campur, sasaran, delta * PetaBunyi.LajuCampur);
            float induk = MusikNyala ? 1f : 0f;
            if (Selesai)
            {
                induk *= PetaBunyi.PeredamAkhir;
            }
            VolumeDamai = VolumeMusik((1f - _campur) * induk);
            VolumePerang = VolumeMusik(_campur * induk);
            _damai.volume = VolumeDamai;
            _perang.volume = VolumePerang;
        }

        // ------------------------------------------------------------ alat

        /// <summary>Padanan <c>_db()</c> Godot: VOLUME_MUSIK + linear_to_db(max(linear, 0.0001)), lalu ke linear.</summary>
        private static float VolumeMusik(float linear)
        {
            return DbKeLinear(PetaBunyi.VolumeMusikDb) * Mathf.Max(linear, 0.0001f);
        }

        /// <summary>dB ke linear, dibatasi 1 (batas AudioSource.volume).</summary>
        public static float DbKeLinear(float db)
        {
            return Mathf.Min(1f, Mathf.Pow(10f, db / 20f));
        }
    }
}
