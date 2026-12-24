using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Tanah datar, rintangan, dan daerah yang bisa dilalui (padanan peta.gd).
    /// Navmesh dipanggang saat jalan dari daftar <see cref="Rintangan"/> (kotak di bidang XZ, tanpa fisika dan tanpa collider);
    /// bangunan memanggil <see cref="TambahRintangan"/>/<see cref="HapusRintangan"/> sehingga navmesh dipanggang ulang sekali di akhir bingkai.
    /// Memakai NavMesh bawaan Unity (UnityEngine.AI) lewat NavMeshBuilder dan sumber bangun bentuk Box; tanpa paket tambahan.
    /// Awake membangun tanah, batu, hutan dan memanggang pertama kali secara sinkron, jadi <see cref="Siap"/> sudah true begitu Peta dibuat.
    /// </summary>
    public sealed class Peta : MonoBehaviour
    {
        public const float Setengah = 50f;       // peta 100 x 100 meter
        public const float RadiusJalan = 0.5f;   // jari-jari agen navmesh
        public const float JarakPohon = 1.8f;
        public const float TinggiRintangan = 4f; // tinggi kotak rintangan di navmesh
        /// <summary>
        /// Kotak rintangan dibesarkan sedikit (per sisi) saat memanggang. Pohon hutan berjarak celah 0,6 m +- goyangan 0,4 m: celah
        /// maksimum persis 1,0 m = 2 x jari-jari agen, jadi pembulatan voksel bisa membuka kantong di dalam hutan yang tidak dimaksudkan.
        /// </summary>
        public const float PembesaranBakar = 0.06f;

        /// <summary>
        /// Rintangan kotak di bidang XZ: Rect(x, z, lebar, panjang). Catatan: <c>Rect.y</c> = sumbu Z dunia.
        /// Jangan diubah langsung; pakai TambahRintangan/HapusRintangan agar navmesh dipanggang ulang.
        /// </summary>
        /// <summary>
        /// Penambah benih acak hutan. Godot memakai RNG berbenih hash(pusat) yang tidak bisa ditiru di sini, jadi tata letak pohon
        /// berbeda. Titik hutan terdekat dari pusatnya (tempat unit berkumpul saat diperintah ke tengah hutan) bergantung pada tata letak
        /// itu; benih 1 dipilih (hasil pindai 16 benih) agar uji tahap 1 mewakili kasus umum: tepi hutan yang dekat dengan pasukan.
        /// </summary>
        public static int BenihHutan = 1;

        public readonly List<Rect> Rintangan = new List<Rect>();

        /// <summary>Dipancarkan setelah navmesh selesai dipanggang ulang (unit yang terjebak di dalam rintangan baru dipindahkan sendiri).</summary>
        public event Action NavmeshBerubah;

        private NavMeshData _data;
        private NavMeshDataInstance _instans;
        private bool _perluPanggang;
        private bool _sudahPanggang;
        private readonly List<NavMeshBuildSource> _sumber = new List<NavMeshBuildSource>();
        private Transform _visual;

        private void Awake()
        {
            // Godot: time_horizon_agents 0,6 detik (bawaan Unity 2,0): menghindar lebih "pendek" supaya unit diam tidak
            // terus bergeser karena unit yang masih jauh.
            NavMesh.avoidancePredictionTime = 0.6f;
            _visual = new GameObject("Visual").transform;
            _visual.SetParent(transform, false);
            BuatTanah();
            // Tembok panjang bercelah, supaya terlihat unit mencari jalan.
            BuatBatu(new Rect(-22, -4, 18, 3));
            BuatBatu(new Rect(2, -4, 20, 3));
            BuatBatu(new Rect(-32, 14, 5, 5));
            BuatBatu(new Rect(26, -22, 8, 4));
            BuatBatu(new Rect(-12, -24, 4, 10));
            BuatHutan(new Vector2(30, 18), 7f);
            BuatHutan(new Vector2(-34, -20), 6f);
            PanggangSekarang();
        }

        private void OnDestroy()
        {
            if (_instans.valid) NavMesh.RemoveNavMeshData(_instans);
        }

        public void TambahRintangan(Rect r)
        {
            Rintangan.Add(r);
            MintaPanggang();
        }

        public void HapusRintangan(Rect r)
        {
            Rintangan.Remove(r);
            MintaPanggang();
        }

        /// <summary>Panggang sekali di akhir bingkai walau banyak bangunan berubah.</summary>
        private void MintaPanggang() => _perluPanggang = true;

        private void LateUpdate()
        {
            if (_perluPanggang) PanggangSekarang();
        }

        /// <summary>Titik terdekat yang bisa diinjak unit (padanan map_get_closest_point).</summary>
        public Vector3 TitikJalan(Vector3 titik)
        {
            if (NavMesh.SamplePosition(titik, out var kena, 500f, NavMesh.AllAreas))
                return kena.position;
            return titik;
        }

        public bool Siap
        {
            get
            {
                if (!_sudahPanggang) return false;
                var p = new Vector3(10, 0, 10);
                return NavMesh.SamplePosition(p, out var kena, 1f, NavMesh.AllAreas) && Geo.JarakDatar(kena.position, p) < 1f;
            }
        }

        // -------------------------------------------------------------- visual

        private void BuatTanah()
        {
            Primitif.Tambah(_visual, Primitif.Bidang, Vector3.zero, new Vector3(Setengah * 2f / 10f, 1f, Setengah * 2f / 10f),
                new Color(0.42f, 0.55f, 0.27f), "Tanah", bayangan: false);
        }

        private void BuatBatu(Rect r)
        {
            Rintangan.Add(r);
            Primitif.Tambah(_visual, Primitif.Kubus, new Vector3(r.center.x, 1.25f, r.center.y),
                new Vector3(r.width, 2.5f, r.height), new Color(0.55f, 0.53f, 0.5f), "Batu");
        }

        /// <summary>Pohon berjajar rapat: hutan tidak bisa ditembus, unit memutarinya.</summary>
        private void BuatHutan(Vector2 pusat, float radius)
        {
            // Godot memakai RandomNumberGenerator berbenih hash(pusat); Unity tidak bisa menyamai deretnya, jadi
            // tata letak pohon (goyangan +-0,2 m) sedikit berbeda. Tetap sama tiap dijalankan.
            var acak = new System.Random(unchecked((int)(pusat.x * 73856093f) ^ (int)(pusat.y * 19349663f)) + BenihHutan);
            int n = (int)(radius / JarakPohon);
            for (int x = -n; x <= n; x++)
            {
                for (int z = -n; z <= n; z++)
                {
                    var geser = new Vector2(x, z) * JarakPohon;
                    if (geser.magnitude > radius) continue;
                    var goyang = new Vector2((float)(acak.NextDouble() * 0.4 - 0.2), (float)(acak.NextDouble() * 0.4 - 0.2));
                    BuatPohon(pusat + geser + goyang);
                }
            }
        }

        private void BuatPohon(Vector2 titik)
        {
            Rintangan.Add(new Rect(titik - new Vector2(0.6f, 0.6f), new Vector2(1.2f, 1.2f)));
            // Batang: silinder jari-jari atas 0,25 bawah 0,3, tinggi 1,2 (dihampiri silinder lurus jari-jari 0,275).
            Primitif.Tambah(_visual, Primitif.Silinder, new Vector3(titik.x, 0.6f, titik.y), new Vector3(0.55f, 0.6f, 0.55f),
                new Color(0.4f, 0.27f, 0.16f), "Batang");
            // Daun: kerucut jari-jari alas 1,1 tinggi 2,6, 7 sisi.
            Primitif.Tambah(_visual, Primitif.Kerucut(7), new Vector3(titik.x, 2.4f, titik.y), new Vector3(1.1f, 2.6f, 1.1f),
                new Color(0.18f, 0.38f, 0.2f), "Daun");
        }

        // -------------------------------------------------------------- navmesh

        /// <summary>Memanggang navmesh dari daftar rintangan sekarang juga (sinkron). Dipanggil otomatis di akhir bingkai bila rintangan berubah.</summary>
        public void PanggangSekarang()
        {
            _perluPanggang = false;
            var pengaturan = NavMesh.GetSettingsByID(0);
            pengaturan.agentRadius = RadiusJalan;
            pengaturan.agentHeight = 2f;
            pengaturan.overrideVoxelSize = true;
            pengaturan.voxelSize = 0.125f;
            pengaturan.overrideTileSize = true;
            pengaturan.tileSize = 256;
            pengaturan.minRegionArea = 0.5f;

            _sumber.Clear();
            // Tanah: kotak tipis dengan sisi atas di y = 0 (area bisa dilalui).
            _sumber.Add(new NavMeshBuildSource
            {
                shape = NavMeshBuildSourceShape.Box,
                transform = Matrix4x4.TRS(new Vector3(0, -0.5f, 0), Quaternion.identity, Vector3.one),
                size = new Vector3(Setengah * 2f, 1f, Setengah * 2f),
                area = 0,
            });
            // Rintangan: volume pengubah (ModifierBox) area "Not Walkable" (1). Bukan Box geometri biasa: Box biasa meninggalkan
            // "pulau" tanah yang bisa dilalui di dalam rintangan (hanya tepinya yang terkikis), dan TitikJalan bisa memilih pulau itu.
            foreach (var r in Rintangan)
            {
                _sumber.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.ModifierBox,
                    transform = Matrix4x4.TRS(new Vector3(r.center.x, TinggiRintangan * 0.5f - 1f, r.center.y), Quaternion.identity, Vector3.one),
                    size = new Vector3(r.width + 2f * PembesaranBakar, TinggiRintangan, r.height + 2f * PembesaranBakar),
                    area = 1,
                });
            }
            var batas = new Bounds(Vector3.zero, new Vector3(Setengah * 2f + 10f, 20f, Setengah * 2f + 10f));

            if (_data == null)
            {
                _data = NavMeshBuilder.BuildNavMeshData(pengaturan, _sumber, batas, Vector3.zero, Quaternion.identity);
                _instans = NavMesh.AddNavMeshData(_data);
            }
            else
            {
                NavMeshBuilder.UpdateNavMeshData(_data, pengaturan, _sumber, batas);
            }
            _sudahPanggang = true;
            NavmeshBerubah?.Invoke();
        }
    }
}
