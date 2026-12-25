using System;
using System.Collections;
using System.Collections.Generic;
using AsSiyadah.Kampanye;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Bagian Peta untuk medan Jatim (paket A): tanah dari bentuk 38 daerah, laut, Jembatan Suramadu, indeks spasial rintangan,
    /// dan NavMesh satu <see cref="NavMeshData"/> seluruh peta.
    ///
    /// Keputusan NavMesh (spike S1, docs/status-unity/medan-peta.md): beberapa NavMeshData bersebelahan TIDAK saling tersambung
    /// (jalur lintas sel selalu PathPartial, juga bila tumpang tindih), sedangkan satu NavMeshData seluruh peta diperbarui INKREMENTAL:
    /// <c>UpdateNavMeshData</c> dengan batas penuh dan sumber lengkap hanya membangun ulang ubin yang berubah (±4-6 ms untuk satu
    /// bangunan, 0 ms bila tak ada yang berubah). Yang menghapus ubin lain hanyalah pembaruan dengan BATAS kecil; jadi batas selalu penuh.
    /// </summary>
    public sealed partial class Peta
    {
        /// <summary>Lebar sel indeks spasial rintangan (m).</summary>
        private const float SelIndeks = 32f;

        private bool _awalSelesai;
        private bool _awalBerjalan;
        private bool _jembatanTerbuka = true;
        private GameObject _jembatanVisual;
        private Transform _akarDarat;
        private readonly Dictionary<string, MeshRenderer> _renderDarat = new Dictionary<string, MeshRenderer>();
        private readonly Dictionary<int, List<Rect>> _indeks = new Dictionary<int, List<Rect>>();

        /// <summary>Induk renderer daratan (anak <c>Visual</c>), satu anak per daerah bernama "Darat_&lt;kunci&gt;". Null di arena.</summary>
        public Transform AkarDarat => _akarDarat;

        /// <summary>Renderer mesh daratan satu daerah (untuk selimut wilayah/tampilan); null bila tak ada.</summary>
        public MeshRenderer RendererDarat(string kunci) => _renderDarat.TryGetValue(kunci, out var r) ? r : null;

        /// <summary>
        /// Jembatan Suramadu terbuka (bawaan true). Menutupnya menyembunyikan dek dan memanggang ulang: Madura terputus dari Jawa.
        /// Hanya Jatim; di arena tidak berpengaruh.
        /// </summary>
        public bool JembatanTerbuka
        {
            get => _jembatanTerbuka;
            set
            {
                if (_jembatanTerbuka == value) return;
                _jembatanTerbuka = value;
                if (_jembatanVisual != null) _jembatanVisual.SetActive(value);
                if (Bentuk != ModeMedan.Jatim) return;
                PembangunTanah.GeometriJembatan(out var pusat, out _, out float panjang);
                MintaPanggang(new Rect(pusat.x - panjang * 0.5f, pusat.z - panjang * 0.5f, panjang, panjang));
            }
        }

        // ------------------------------------------------------------------ tanah

        private void BuatTanahJatim()
        {
            _akarDarat = new GameObject("Darat").transform;
            _akarDarat.SetParent(_visual, false);
            var bahan = BahanMedan.Tanah;   // shader TanahJatim (paket G); cadangan: bahan model biasa
            foreach (var k in GeometriPeta.Kunci)
            {
                var go = new GameObject("Darat_" + k);
                go.transform.SetParent(_akarDarat, false);
                go.AddComponent<MeshFilter>().sharedMesh = PembangunTanah.MeshDaerah(k);
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = bahan;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                _renderDarat[k] = mr;
            }
            Pasang("Laut", PembangunTanah.MeshLaut(), BahanMedan.Laut);
            _jembatanVisual = Pasang("Suramadu", PembangunTanah.MeshJembatan(), PembangunTanah.Bahan);
            _jembatanVisual.SetActive(_jembatanTerbuka);
        }

        private GameObject Pasang(string nama, Mesh mesh, Material bahan)
        {
            var go = new GameObject(nama);
            go.transform.SetParent(_visual, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = bahan;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        // ------------------------------------------------------------------ indeks rintangan dan AlasBebas

        private static int KunciSel(int ix, int iz) => (iz << 12) | ix;

        private static void RentangSel(Rect r, out int x0, out int z0, out int x1, out int z1)
        {
            var b = Medan.Batas;
            x0 = Mathf.Max(0, Mathf.FloorToInt((r.xMin - b.xMin) / SelIndeks));
            z0 = Mathf.Max(0, Mathf.FloorToInt((r.yMin - b.yMin) / SelIndeks));
            x1 = Mathf.Min(4095, Mathf.FloorToInt((r.xMax - b.xMin) / SelIndeks));
            z1 = Mathf.Min(4095, Mathf.FloorToInt((r.yMax - b.yMin) / SelIndeks));
        }

        private void IndeksTambah(Rect r)
        {
            RentangSel(r, out int x0, out int z0, out int x1, out int z1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    int k = KunciSel(x, z);
                    if (!_indeks.TryGetValue(k, out var daftar)) _indeks[k] = daftar = new List<Rect>(4);
                    daftar.Add(r);
                }
        }

        private void IndeksHapus(Rect r)
        {
            RentangSel(r, out int x0, out int z0, out int x1, out int z1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    if (_indeks.TryGetValue(KunciSel(x, z), out var daftar)) daftar.Remove(r);
        }

        private bool AlasBebasJatim(Rect alas)
        {
            var b = Medan.Batas;
            if (alas.xMin < b.xMin || alas.yMin < b.yMin || alas.xMax > b.xMax || alas.yMax > b.yMax) return false;
            if (!Medan.Daratan(Geo.DariXz(alas.center)) || !Medan.Daratan(Geo.DariXz(alas.min)) || !Medan.Daratan(Geo.DariXz(alas.max))
                || !Medan.Daratan(Geo.DariXz(new Vector2(alas.xMin, alas.yMax))) || !Medan.Daratan(Geo.DariXz(new Vector2(alas.xMax, alas.yMin))))
                return false;
            RentangSel(alas, out int x0, out int z0, out int x1, out int z1);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                    if (_indeks.TryGetValue(KunciSel(x, z), out var daftar))
                        for (int i = 0; i < daftar.Count; i++)
                            if (Geo.Bersilang(daftar[i], alas)) return false;
            return true;
        }

        // ------------------------------------------------------------------ NavMesh

        private static NavMeshBuildSettings PengaturanJatim()
        {
            var p = NavMesh.GetSettingsByID(0);
            p.agentRadius = RadiusJalan;
            p.agentHeight = 2f;
            p.overrideVoxelSize = true;
            p.voxelSize = VoksJatim;
            p.overrideTileSize = true;
            p.tileSize = UbinJatim;
            p.minRegionArea = 0.5f;
            return p;
        }

        /// <summary>Batas bake: SELALU seluruh peta (pembaruan dengan batas kecil menghapus ubin di luarnya) ditambah pinggir 5 m.</summary>
        private static Bounds BatasNavmeshJatim()
        {
            var d = Geo.Tumbuh(Medan.Batas, 5f);
            return new Bounds(new Vector3(d.center.x, 0f, d.center.y), new Vector3(d.width, 20f, d.height));
        }

        /// <summary>Semua sumber bake: mesh daratan, dek Suramadu (bila terbuka), dan satu ModifierBox "tak bisa dilalui" per rintangan.</summary>
        private List<NavMeshBuildSource> KumpulkanSumberJatim()
        {
            var daftar = new List<NavMeshBuildSource>(GeometriPeta.Kunci.Count + 1 + Rintangan.Count);
            foreach (var k in GeometriPeta.Kunci)
                daftar.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Mesh,
                    sourceObject = PembangunTanah.MeshDaerah(k),
                    transform = Matrix4x4.identity,
                    area = 0,
                });
            if (_jembatanTerbuka)
            {
                PembangunTanah.GeometriJembatan(out var pusat, out var putar, out float panjang);
                daftar.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Box,
                    transform = Matrix4x4.TRS(new Vector3(pusat.x, -0.5f, pusat.z), putar, Vector3.one),
                    size = new Vector3(PembangunTanah.LebarJembatan, 1f, panjang),
                    area = 0,
                });
            }
            for (int i = 0; i < Rintangan.Count; i++)
            {
                var r = Rintangan[i];
                daftar.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.ModifierBox,
                    transform = Matrix4x4.TRS(new Vector3(r.center.x, TinggiRintangan * 0.5f - 1f, r.center.y), Quaternion.identity, Vector3.one),
                    size = new Vector3(r.width + 2f * PembesaranBakar, TinggiRintangan, r.height + 2f * PembesaranBakar),
                    area = 1,
                });
            }
            return daftar;
        }

        /// <summary>
        /// Bake awal Jatim, tidak memblokir: data dibangun di utas latar (<c>UpdateNavMeshDataAsync</c>), pemanggil (layar muat) menerima
        /// kemajuan 0..1 tiap bingkai. Rintangan yang sudah didaftarkan sebelum ini ikut dibake tanpa biaya tambahan. Selesai ⇒ <see cref="Siap"/>.
        /// Di mode Arena tidak melakukan apa-apa. Jangan campur dengan <see cref="PanggangAwalSinkron"/>.
        /// </summary>
        public IEnumerator PanggangAwal(Action<float> kemajuan)
        {
            if (Bentuk != ModeMedan.Jatim || _awalSelesai || _awalBerjalan) { kemajuan?.Invoke(1f); yield break; }
            _awalBerjalan = true;
            kemajuan?.Invoke(0f);
            yield return null;   // satu bingkai supaya layar muat sempat tampil
            var pengaturan = PengaturanJatim();
            var sumber = KumpulkanSumberJatim();
            _adaKotor = false;
            _perluPanggang = false;
            _data = new NavMeshData(pengaturan.agentTypeID);
            _instans = NavMesh.AddNavMeshData(_data);
            var op = NavMeshBuilder.UpdateNavMeshDataAsync(_data, pengaturan, sumber, BatasNavmeshJatim());
            while (!op.isDone)
            {
                kemajuan?.Invoke(Mathf.Clamp01(op.progress) * 0.98f);
                yield return null;
            }
            SelesaiAwal();
            kemajuan?.Invoke(1f);
        }

        /// <summary>Bake awal sinkron (uji, mode uji, pembuatan lewat kode): memblokir ±0,2 detik. Aman dipanggil berulang.</summary>
        public void PanggangAwalSinkron()
        {
            if (Bentuk != ModeMedan.Jatim || _awalSelesai || _awalBerjalan) return;
            var pengaturan = PengaturanJatim();
            _adaKotor = false;
            _perluPanggang = false;
            _data = NavMeshBuilder.BuildNavMeshData(pengaturan, KumpulkanSumberJatim(), BatasNavmeshJatim(), Vector3.zero, Quaternion.identity);
            _instans = NavMesh.AddNavMeshData(_data);
            SelesaiAwal();
        }

        private void SelesaiAwal()
        {
            _awalBerjalan = false;
            _awalSelesai = true;
            _sudahPanggang = true;
            var lam = Medan.Pusat(PenyambungDaerah.Awal);
            if (!NavMesh.SamplePosition(lam, out _, 2f, NavMesh.AllAreas))
                Debug.LogWarning("[Peta] bake awal selesai tetapi Lamongan tidak di NavMesh");
            NavmeshBerubah?.Invoke();
            // Rintangan yang didaftarkan selagi bake berjalan: perbarui sekali lagi (bila ada kelompok terbuka, nanti di LateUpdate).
            if (_adaKotor && _batch == 0) PanggangJatim();
        }

        /// <summary>
        /// Pembaruan sinkron berikutnya: batas penuh, sumber lengkap; Unity hanya membangun ulang ubin yang berubah (±4-6 ms/bangunan).
        /// Sebelum bake awal: melakukan bake awal sinkron. Tanpa perubahan: tidak melakukan apa-apa.
        /// </summary>
        private void PanggangJatim()
        {
            if (_awalBerjalan) return;   // hasil bake awal sudah memuat rintangan saat itu; sisanya dibereskan di SelesaiAwal
            if (!_awalSelesai) { PanggangAwalSinkron(); return; }
            _perluPanggang = false;
            if (!_adaKotor) return;
            _adaKotor = false;
            NavMeshBuilder.UpdateNavMeshData(_data, PengaturanJatim(), KumpulkanSumberJatim(), BatasNavmeshJatim());
            NavmeshBerubah?.Invoke();
        }

        private void LepasJatim()
        {
            if (_data == null || Bentuk != ModeMedan.Jatim) return;
            if (Application.isPlaying) Destroy(_data); else DestroyImmediate(_data);
            _data = null;
        }
    }
}
