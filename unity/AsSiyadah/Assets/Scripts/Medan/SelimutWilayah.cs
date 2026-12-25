using System.Collections.Generic;
using AsSiyadah.Kampanye;
using UnityEngine;
using UnityEngine.Rendering;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Selimut wilayah medan Jatim (paket G): memperlihatkan kepemilikan 38 daerah langsung di tanah. Tiap daerah punya dua lapis:
    /// tint pada mesh daratannya (nilai <c>_Milik</c> lewat MaterialPropertyBlock pada <see cref="Peta.RendererDarat"/>) dan pita garis batas
    /// (<see cref="PembangunGaris"/>, shader <c>AsSiyadah/GarisWilayah</c>) yang jernih pada zoom dekat maupun jauh (vektor, bukan tekstur).
    /// Daerah milik pemain biru; selebihnya merah menurut tingkat, bos yang masih disegel abu (warna sama dengan minimap). Saat
    /// <see cref="Wilayah.DaerahDirebut"/> daerah beralih mulus ±<see cref="LamaPindah"/> detik dengan sorotan putih sesaat.
    /// Tidak menyimpan tekstur wilayah: yang digambar ulang hanya dua nilai per daerah, jadi merebut daerah tanpa biaya yang terasa.
    /// </summary>
    public sealed class SelimutWilayah : MonoBehaviour
    {
        public const float LamaPindah = 1.6f;
        public const float LamaKilat = 1.2f;

        private sealed class Isi
        {
            public string Kunci;
            public int Tingkat;
            public MeshRenderer Darat, Garis;
            public MaterialPropertyBlock BlokDarat, BlokGaris;
            public float Milik, Sasaran;   // 0 = lawan, 1 = pemain
            public float Kilat;
            public bool Kotor = true;
        }

        private readonly Dictionary<string, Isi> _isi = new Dictionary<string, Isi>();
        private readonly List<Isi> _berjalan = new List<Isi>();
        private Wilayah _wilayah;
        private Transform _akarGaris;
        private static readonly int IdMilik = Shader.PropertyToID("_Milik");
        private static readonly int IdWarna = Shader.PropertyToID("_Warna");
        private static readonly int IdKilat = Shader.PropertyToID("_Kilat");

        /// <summary>
        /// Pasang selimut pada <paramref name="peta"/> (Jatim). <paramref name="wilayah"/> boleh null (semua daerah dianggap bukan milik pemain
        /// sampai <see cref="Atur"/> dipanggil). <paramref name="induk"/> bawaan = peta. Dikembalikan null di arena.
        /// </summary>
        public static SelimutWilayah Pasang(Peta peta, Wilayah wilayah, Transform induk = null)
        {
            if (peta == null || peta.Bentuk != ModeMedan.Jatim) return null;
            var go = new GameObject("Selimut");
            go.transform.SetParent(induk != null ? induk : peta.transform, false);
            var s = go.AddComponent<SelimutWilayah>();
            s.Bangun(peta, wilayah);
            return s;
        }

        /// <summary>Jumlah daerah yang dikelola (38).</summary>
        public int Jumlah => _isi.Count;

        /// <summary>true bila daerah itu (sasaran) milik pemain di selimut.</summary>
        public bool Milik(string kunci) => _isi.TryGetValue(kunci, out var i) && i.Sasaran >= 1f;

        /// <summary>Kemajuan peralihan visual daerah (0..1); 0 untuk kunci tak dikenal.</summary>
        public float Kemajuan(string kunci) => _isi.TryGetValue(kunci, out var i) ? i.Milik : 0f;

        /// <summary>Sisa sorotan putih sesudah direbut (0..1).</summary>
        public float Kilat(string kunci) => _isi.TryGetValue(kunci, out var i) ? i.Kilat : 0f;

        /// <summary>Renderer pita garis satu daerah (null bila shader garis tidak ada atau kunci tak dikenal).</summary>
        public MeshRenderer RendererGaris(string kunci) => _isi.TryGetValue(kunci, out var i) ? i.Garis : null;

        /// <summary>Jumlah daerah yang sedang beralih (animasi masih berjalan).</summary>
        public int SedangBeralih => _berjalan.Count;

        private void Bangun(Peta peta, Wilayah wilayah)
        {
            _wilayah = wilayah;
            _akarGaris = new GameObject("Garis").transform;
            _akarGaris.SetParent(transform, false);
            var bahanGaris = BahanMedan.Garis;
            foreach (var k in GeometriPeta.Kunci)
            {
                var isi = new Isi
                {
                    Kunci = k,
                    Tingkat = Data.Daerah.Ada(k) ? Data.Daerah[k].Tingkat : 1,
                    Darat = peta.RendererDarat(k),
                    BlokDarat = new MaterialPropertyBlock(),
                    BlokGaris = new MaterialPropertyBlock(),
                };
                if (bahanGaris != null)
                {
                    var go = new GameObject("Garis_" + k);
                    go.transform.SetParent(_akarGaris, false);
                    go.AddComponent<MeshFilter>().sharedMesh = PembangunGaris.MeshGaris(k);
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = bahanGaris;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    isi.Garis = mr;
                }
                bool milik = wilayah != null && wilayah.Milik(k);
                isi.Milik = isi.Sasaran = milik ? 1f : 0f;
                _isi[k] = isi;
                Terapkan(isi);
            }
            if (wilayah != null) wilayah.DaerahDirebut += SaatDirebut;
        }

        private void OnDestroy()
        {
            if (_wilayah != null) _wilayah.DaerahDirebut -= SaatDirebut;
        }

        /// <summary>Atur kepemilikan satu daerah tanpa animasi (uji / pemuatan).</summary>
        public void Atur(string kunci, bool milik)
        {
            if (!_isi.TryGetValue(kunci, out var i)) return;
            i.Milik = i.Sasaran = milik ? 1f : 0f;
            i.Kilat = 0f;
            Terapkan(i);
        }

        private void SaatDirebut(string kunci)
        {
            if (!_isi.TryGetValue(kunci, out var i)) return;
            i.Sasaran = 1f;
            i.Kilat = 1f;
            if (!_berjalan.Contains(i)) _berjalan.Add(i);
        }

        private void Update()
        {
            if (_berjalan.Count == 0) return;
            float dt = Time.deltaTime;
            for (int n = _berjalan.Count - 1; n >= 0; n--)
            {
                var i = _berjalan[n];
                i.Milik = Mathf.MoveTowards(i.Milik, i.Sasaran, dt / LamaPindah);
                i.Kilat = Mathf.Max(0f, i.Kilat - dt / LamaKilat);
                Terapkan(i);
                if (i.Milik == i.Sasaran && i.Kilat <= 0f) _berjalan.RemoveAt(n);
            }
        }

        private Color WarnaGaris(Isi i)
        {
            float k = Mathf.SmoothStep(0f, 1f, i.Milik);
            Color lawan = _wilayah != null && _wilayah.Terkunci(i.Kunci) ? BahanMedan.WarnaDaerahSegel : BahanMedan.WarnaLawan(i.Tingkat);
            lawan.a = 0.62f;
            var milik = Color.Lerp(BahanMedan.WarnaMilikPemain, Color.white, 0.18f);
            milik.a = 0.9f;
            return Color.Lerp(lawan, milik, k);
        }

        private void Terapkan(Isi i)
        {
            float k = Mathf.SmoothStep(0f, 1f, i.Milik);
            if (i.Darat != null)
            {
                i.Darat.GetPropertyBlock(i.BlokDarat);
                i.BlokDarat.SetFloat(IdMilik, k);
                i.Darat.SetPropertyBlock(i.BlokDarat);
            }
            if (i.Garis != null)
            {
                i.Garis.GetPropertyBlock(i.BlokGaris);
                i.BlokGaris.SetColor(IdWarna, WarnaGaris(i));
                i.BlokGaris.SetFloat(IdKilat, Mathf.SmoothStep(0f, 1f, i.Kilat));
                i.Garis.SetPropertyBlock(i.BlokGaris);
            }
        }
    }
}
