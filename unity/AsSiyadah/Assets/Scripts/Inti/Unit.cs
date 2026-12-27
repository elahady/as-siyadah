using UnityEngine;
using UnityEngine.AI;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Satu unit: berjalan ke tujuan sambil menghindari rintangan dan unit lain (padanan unit.gd).
    /// Gerak memakai NavMeshAgent (jalur + penghindaran antar unit); aturan henti/macet/kembali sama dengan Godot.
    /// Langkah logika dipanggil oleh <see cref="Dunia"/> 60 kali per detik (<see cref="Langkah"/>), bukan FixedUpdate sendiri.
    /// Model menghadap +Z lokal; <c>transform.rotation</c> mengikuti arah gerak.
    /// </summary>
    public sealed class Unit : Entitas
    {
        public const float JarakSampai = 0.25f;
        public const float BatasMacet = 1.0f;     // detik tanpa kemajuan sebelum dianggap sampai
        public const float JarakKembali = 0.9f;   // terdorong sejauh ini dari tempatnya: jalan balik
        public const float BatasDiam = 3.0f;      // detik nyaris tidak berpindah, di mana pun, sebelum menyerah

        // Pada Godot: prioritas lebih besar = diutamakan (yang diam minggir untuk yang jalan).
        // Unity: angka lebih kecil = lebih penting. Pemetaan 0,4 -> 60 dan 0,6 -> 40.
        public const int PrioritasDiam = 60;
        public const int PrioritasJalan = 40;

        public const float TinggiTembok = 2.0f;
        public const float BonusJangkauan = 4.0f;
        public const float LukaDiTembok = 0.5f;   // pengali luka yang diterima

        public float LajuMaks = 6f;
        public bool Berjalan;
        public Tugas Tugas;
        /// <summary>Ruas tembok yang sedang dinaiki (null = di tanah). Diatur modul markas.</summary>
        public Bangunan DiAtas;

        private Peta _peta;
        private NavMeshAgent _agen;
        private Vector3 _pijakan;              // tempat naik; turun selalu ke sisi itu
        private Vector3 _tujuan;
        private float _jarakTerbaik = float.PositiveInfinity;
        private float _lamaMacet;
        private Vector3 _titikCek;
        private float _lamaDiam;
        private float _lamaHitungUlang;
        private Vector3 _posTinggal = new Vector3(float.PositiveInfinity, 0, 0); // tempat berhenti terakhir; x = INF berarti belum ada
        private float _lamaTergeser;
        private bool _adaPosTinggal;

        public void Pasang(Peta peta, Color warna, string jenisUnit = "prajurit", Tim pemilik = null)
        {
            _peta = peta;
            Jenis = jenisUnit;
            Tim = pemilik;
            var d = Data.Unit[Jenis];
            HpMaks = d.Hp;
            Hp = HpMaks;
            LajuMaks = d.Laju;
            bool berat = Jenis == "tank" || Jenis == "meriam";
            Radius = berat ? 0.9f : 0.4f;

            if (berat)
            {
                Primitif.Tambah(transform, Primitif.Kubus, new Vector3(0, 0.45f, 0), new Vector3(1.2f, 0.7f, 1.6f), warna, "Lambung");
                // Laras menghadap depan (+Z).
                Primitif.Tambah(transform, Primitif.Kubus, new Vector3(0, 0.95f, 0.7f),
                    new Vector3(0.2f, 0.2f, Jenis == "tank" ? 1.4f : 2.0f), new Color(0.2f, 0.2f, 0.2f), "Laras");
            }
            else
            {
                float jari = Jenis != "warga" ? 0.4f : 0.33f;
                float tinggi = Jenis != "warga" ? 1.6f : 1.3f;
                // Kapsul Unity: tinggi 2, jari-jari 0,5. Skala XZ = jari/0,5, Y = tinggi/2.
                Primitif.Tambah(transform, Primitif.Kapsul, new Vector3(0, tinggi * 0.5f, 0),
                    new Vector3(jari * 2f, tinggi * 0.5f, jari * 2f),
                    Jenis != "warga" ? warna : Color.Lerp(warna, Color.white, 0.45f), "Badan");
                // Penanda arah hadap.
                Primitif.Tambah(transform, Primitif.Kubus, new Vector3(0, tinggi * 0.75f, 0.42f),
                    new Vector3(0.25f, 0.2f, Jenis != "penembak" ? 0.3f : 0.8f), new Color(0.95f, 0.85f, 0.6f), "Muka");
            }
            BuatCincin(Mathf.Max(0.6f, Radius));

            _agen = gameObject.AddComponent<NavMeshAgent>();
            _agen.radius = 0.55f;
            _agen.height = 2f;
            _agen.baseOffset = 0f;
            _agen.speed = LajuMaks;
            _agen.acceleration = 200f;           // langsung bergerak/berhenti seperti Godot (kecepatan diatur langsung)
            _agen.angularSpeed = 0f;
            _agen.updateRotation = false;
            _agen.autoBraking = false;
            _agen.stoppingDistance = 0f;
            _agen.autoRepath = true;
            _agen.obstacleAvoidanceType = ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            _agen.avoidancePriority = PrioritasDiam;
            _peta.NavmeshBerubah += SetelahPanggangUlang;
        }

        private void OnDestroy()
        {
            if (_peta != null) _peta.NavmeshBerubah -= SetelahPanggangUlang;
        }

        /// <summary>Ganti pekerjaan; null = tidak ada.</summary>
        public void BeriTugas(Tugas baru) => Tugas = baru;

        /// <summary>Jangkauan serang saat ini, termasuk bonus di atas tembok.</summary>
        public float Jangkauan() => Data.Unit[Jenis].Jangkauan + (DiAtas != null ? BonusJangkauan : 0f);

        public override void Kena(float luka) => base.Kena(luka * (DiAtas != null ? LukaDiTembok : 1f));

        public void Naik(Bangunan tembok)
        {
            Berhenti();
            _pijakan = transform.position;
            DiAtas = tembok;
            _agen.enabled = false;
            _adaPosTinggal = false;
            var p = tembok.transform.position;
            transform.position = new Vector3(p.x, TinggiTembok, p.z);
        }

        public void Turun()
        {
            if (DiAtas == null) return;
            DiAtas = null;
            var titik = _peta.TitikJalan(_pijakan);
            transform.position = new Vector3(titik.x, 0f, titik.z);
            _agen.enabled = true;
            if (_agen.isOnNavMesh) _agen.Warp(transform.position);
            Berhenti();
        }

        public void Berhenti()
        {
            Berjalan = false;
            _agen.avoidancePriority = PrioritasDiam;
            if (_agen.enabled && _agen.isOnNavMesh) _agen.ResetPath();
            _posTinggal = transform.position;
            _adaPosTinggal = true;
            _lamaTergeser = 0f;
        }

        /// <summary>Di atas tembok: perintah jalan biasa membuat turun dulu; tugas (mis. serang) tidak bisa menariknya turun.</summary>
        public void PerintahJalan(Vector3 tujuan)
        {
            if (DiAtas != null)
            {
                if (Tugas != null) return;
                Turun();
            }
            _tujuan = _peta.TitikJalan(tujuan);
            if (_agen.isOnNavMesh) _agen.SetDestination(_tujuan);
            _jarakTerbaik = float.PositiveInfinity;
            _lamaMacet = 0f;
            _titikCek = transform.position;
            _lamaDiam = 0f;
            _agen.avoidancePriority = PrioritasJalan;
            Berjalan = true;
        }

        /// <summary>Tujuan jalan terakhir (padanan target_position).</summary>
        public Vector3 Tujuan() => _tujuan;

        /// <summary>Satu langkah logika (1/60 detik); dipanggil oleh Dunia.FixedUpdate.</summary>
        public void Langkah(float delta)
        {
            if (Tugas != null && !Tugas.Jalankan(this, delta)) Tugas = null;
            if (!Hidup || DiAtas != null) return;
            var pos = transform.position;
            if (Berjalan)
            {
                float sisa = Geo.JarakDatar(_tujuan, pos);
                if (sisa < _jarakTerbaik - 0.2f)
                {
                    _jarakTerbaik = sisa;
                    _lamaMacet = 0f;
                }
                else _lamaMacet += delta;
                if (Vector3.Distance(pos, _titikCek) > 0.6f)
                {
                    _titikCek = pos;
                    _lamaDiam = 0f;
                }
                else _lamaDiam += delta;
                // Tersangkut sebentar: hitung ulang jalur dari tempat sekarang.
                _lamaHitungUlang += delta;
                if (_lamaDiam > 0.5f && _lamaHitungUlang > 0.5f)
                {
                    _lamaHitungUlang = 0f;
                    if (_agen.isOnNavMesh) _agen.SetDestination(_tujuan);
                }
                // Berhenti bila sampai, atau terhalang teman di dekat tujuan.
                if (sisa <= JarakSampai || _lamaDiam > BatasDiam || (_lamaMacet > BatasMacet && sisa < 1.5f))
                    Berhenti();
            }
            else if (_adaPosTinggal)
            {
                if (Vector3.Distance(pos, _posTinggal) > JarakKembali)
                {
                    _lamaTergeser += delta;
                    if (_lamaTergeser > 1.0f) PerintahJalan(_posTinggal);
                }
                else _lamaTergeser = 0f;
            }
        }

        /// <summary>Badan diputar tiap bingkai gambar (bukan 60 Hz) supaya belokan halus di monitor cepat.</summary>
        private void Update()
        {
            if (!Berjalan || !Hidup || DiAtas != null || _agen == null) return;
            var v = _agen.velocity;
            v.y = 0f;
            if (v.sqrMagnitude <= 0.0025f) return;
            float sudut = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
            float porsi = 1f - Mathf.Pow(0.75f, Time.deltaTime * 60f);   // setara 0,25 per 1/60 detik
            transform.rotation = Quaternion.Euler(0f, Mathf.LerpAngle(transform.eulerAngles.y, sudut, porsi), 0f);
        }

        /// <summary>Setelah navmesh dipanggang ulang: unit yang terjebak di dalam rintangan baru dipindahkan ke titik jalan terdekat.</summary>
        private void SetelahPanggangUlang()
        {
            if (DiAtas != null || _agen == null || !_agen.enabled) return;
            if (!_agen.isOnNavMesh)
            {
                var t = _peta.TitikJalan(transform.position);
                transform.position = new Vector3(t.x, 0f, t.z);
                _agen.Warp(transform.position);
                if (Berjalan) _agen.SetDestination(_tujuan);
            }
        }
    }
}
