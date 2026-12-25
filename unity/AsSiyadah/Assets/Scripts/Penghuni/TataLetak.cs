using System;
using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using UnityEngine;

namespace AsSiyadah.Penghuni
{
    /// <summary>
    /// Satu penempatan penghuni: bangunan (titik = pusat alas) atau pasukan (titik = pos jaga). <see cref="Tingkat"/> = tingkat
    /// terendah daerah yang memuat penempatan ini (tingkat T memuat semua penempatan bertingkat ≤ T).
    /// </summary>
    public readonly struct Penempatan
    {
        public readonly string Jenis;
        public readonly Vector3 Titik;
        public readonly bool Bangunan;
        public readonly int Tingkat;

        public Penempatan(string jenis, Vector3 titik, bool bangunan, int tingkat)
        {
            Jenis = jenis; Titik = titik; Bangunan = bangunan; Tingkat = tingkat;
        }

        /// <summary>Alas kotak bangunan di bidang XZ (Rect.y = Z). Pasukan: kotak kosong di titiknya.</summary>
        public Rect Alas => Bangunan ? TataLetak.AlasDari(Jenis, Titik) : new Rect(Titik.x, Titik.z, 0f, 0f);
    }

    /// <summary>Hasil <see cref="TataLetak.Susun"/>: semua penempatan satu daerah pada satu tingkat. Daftar boleh dibaca bebas, jangan diubah.</summary>
    public sealed class HasilTataLetak
    {
        public string Daerah = "";
        public int Tingkat;
        /// <summary>Skala markas 0,2..1 (<see cref="ResepTingkat.Skala"/>).</summary>
        public float Skala = 1f;
        public Vector3 Pusat;
        /// <summary>Jarak terjauh penempatan dari <see cref="Pusat"/> (untuk jarak pandang daerah).</summary>
        public float Jangkauan;
        public readonly List<Penempatan> Bangunan = new List<Penempatan>();
        public readonly List<Penempatan> Pasukan = new List<Penempatan>();

        public int JumlahEntitas => Bangunan.Count + Pasukan.Count;

        public int Hitung(string jenis)
        {
            int n = 0;
            foreach (var p in Bangunan) if (p.Jenis == jenis) n++;
            foreach (var p in Pasukan) if (p.Jenis == jenis) n++;
            return n;
        }
    }

    /// <summary>
    /// Tata letak markas penghuni (LOGIKA MURNI, tanpa adegan; uji EditMode). <see cref="Susun"/> menghasilkan penempatan bangunan dan pasukan
    /// satu daerah pada satu tingkat: balai kota di sekitar <c>Medan.Pusat</c>, rumah/barak/bengkel/menara melingkar (menara terluar
    /// menghadap Lamongan), ruas tembok berbusur dengan gerbang, pasukan berbaris spiral di pos (berat di depan).
    /// Jaminan (diuji untuk 38 daerah x tingkat 1-7): semua titik di dalam poligon daerah dengan jarak ke tepi ≥ <see cref="Margin"/> m
    /// (sudut alas bangunan juga), bangunan tidak bertumpuk (celah ≥ 1 m, tembok rapat boleh), pasukan di luar alas dan saling terpisah,
    /// jumlah tidak turun menurut tingkat (tingkat T = himpunan bagian tingkat T+1), deterministik (benih = hash kunci), ≤ <see cref="BatasEntitas"/>.
    /// Cara kerja: satu rencana maksimal per daerah dihitung SEKALI (disimpan) dengan memasang penempatan berurutan tingkat 1, 2, ... 7;
    /// tiap penempatan diberi tingkat pertama kemunculannya, jadi tingkat rendah tidak pernah tersingkir oleh tingkat tinggi.
    /// </summary>
    public static class TataLetak
    {
        /// <summary>Jarak minimum semua titik dan sudut alas ke tepi poligon daerah (m).</summary>
        public const float Margin = 3f;
        /// <summary>Celah minimum antar bangunan (tembok dengan tembok: 0).</summary>
        public const float CelahBangunan = 1f;
        /// <summary>Anggaran entitas (bangunan + pasukan) satu daerah pada tingkat mana pun.</summary>
        public const int BatasEntitas = 130;
        public const float PisahPasukan = 1.3f;
        public const float PisahBerat = 2.4f;
        private const int MaksPercobaanSpiral = 700;

        private static readonly Dictionary<string, Rencana> _cache = new Dictionary<string, Rencana>();

        public static Rect AlasDari(string jenis, Vector3 titik)
        {
            float u = Data.Bangunan[jenis].Ukuran;
            return new Rect(titik.x - u * 0.5f, titik.z - u * 0.5f, u, u);
        }

        public static float RadiusUnit(string jenis) => jenis == "tank" || jenis == "meriam" ? 0.9f : 0.4f;

        /// <summary>
        /// Penempatan daerah <paramref name="daerah"/> pada <paramref name="tingkat"/> (0 = kosong, 1..7; lebih dari 7 dibulatkan ke 7).
        /// <paramref name="pakaiCache"/> false menghitung ulang rencana dari nol (untuk uji determinisme).
        /// </summary>
        public static HasilTataLetak Susun(string daerah, int tingkat, bool pakaiCache = true)
        {
            int t = Mathf.Clamp(tingkat, 0, ResepTingkat.TingkatMaks);
            var hasil = new HasilTataLetak { Daerah = daerah, Tingkat = t, Pusat = Medan.Pusat(daerah), Skala = ResepTingkat.Skala(daerah) };
            if (t == 0) return hasil;
            var rencana = Ambil(daerah, pakaiCache);
            float terjauh = 0f;
            foreach (var p in rencana.Bangunan)
                if (p.Tingkat <= t) { hasil.Bangunan.Add(p); terjauh = Mathf.Max(terjauh, Geo.JarakDatar(p.Titik, hasil.Pusat)); }
            foreach (var p in rencana.Pasukan)
                if (p.Tingkat <= t) { hasil.Pasukan.Add(p); terjauh = Mathf.Max(terjauh, Geo.JarakDatar(p.Titik, hasil.Pusat)); }
            hasil.Jangkauan = terjauh;
            return hasil;
        }

        /// <summary>Buang semua rencana tersimpan (uji).</summary>
        public static void KosongkanCache() => _cache.Clear();

        private static Rencana Ambil(string daerah, bool pakaiCache)
        {
            if (pakaiCache && _cache.TryGetValue(daerah, out var ada)) return ada;
            var baru = new Perakit(daerah).Rakit();
            if (pakaiCache) _cache[daerah] = baru;
            return baru;
        }

        private sealed class Rencana
        {
            public readonly List<Penempatan> Bangunan = new List<Penempatan>();
            public readonly List<Penempatan> Pasukan = new List<Penempatan>();
        }

        private static int HashStabil(string s)
        {
            unchecked
            {
                uint h = 2166136261u;
                foreach (char c in s) h = (h ^ c) * 16777619u;
                return (int)(h & 0x7FFFFFFF);
            }
        }

        // ------------------------------------------------------------------ perakit rencana maksimal

        private sealed class Perakit
        {
            private readonly string _kunci;
            private readonly Vector3 _pusat;
            private readonly float _skala;
            private readonly float _jp;
            private readonly float _rCari;
            private readonly System.Random _acak;
            private readonly Vector3 _arah;       // satuan, menuju Lamongan
            private readonly float _arahSudut;
            private readonly Rencana _rencana = new Rencana();
            private readonly List<Rect> _alas = new List<Rect>();
            private readonly List<bool> _tembok = new List<bool>();
            private readonly List<Vector2> _pasukan = new List<Vector2>();
            private readonly List<bool> _berat = new List<bool>();
            private Vector2[] _tepiA, _tepiB;
            private int _nTepi;
            private Vector2[] _grid;               // titik layak bergrid, urut jarak dari pusat
            private float[] _gridJarak;

            // sudut awal tiap kategori (rad), dari benih
            private readonly Dictionary<string, double> _sudutAwal = new Dictionary<string, double>();
            private readonly Dictionary<string, int> _urut = new Dictionary<string, int>();
            private int _spiralBiasa, _spiralBerat;

            public Perakit(string kunci)
            {
                _kunci = kunci;
                _pusat = Medan.Pusat(kunci);
                _skala = ResepTingkat.Skala(kunci);
                _jp = ResepTingkat.JariPakai(kunci);
                _rCari = Mathf.Min(60f, Medan.Jari(kunci) * 1.5f + 10f);
                _acak = new System.Random(HashStabil(kunci));
                var ke = Medan.Pusat(PenyambungDaerah.Awal) - _pusat;
                ke.y = 0f;
                if (ke.sqrMagnitude < 1f) ke = Vector3.forward;
                _arah = ke.normalized;
                _arahSudut = Mathf.Atan2(_arah.z, _arah.x);
                foreach (var j in ResepTingkat.JenisBangunan) _sudutAwal[j] = _acak.NextDouble() * Math.PI * 2.0;
                SiapkanTepi();
            }

            // ---- jarak ke tepi lokal (hanya ruas dekat pusat; sama artinya dengan Medan.JarakKeTepi di dalam jangkauan cari)

            private void SiapkanTepi()
            {
                float batas = _rCari + Margin + 4f;
                var kotak = new Rect(_pusat.x - batas, _pusat.z - batas, batas * 2f, batas * 2f);
                var a = new List<Vector2>();
                var b = new List<Vector2>();
                foreach (var cincin in GeometriPeta.Cincin[_kunci])
                {
                    for (int i = 0, j = cincin.Length - 1; i < cincin.Length; j = i++)
                    {
                        var p = Medan.DariPeta(cincin[j]);
                        var q = Medan.DariPeta(cincin[i]);
                        float x0 = Mathf.Min(p.x, q.x), x1 = Mathf.Max(p.x, q.x), z0 = Mathf.Min(p.z, q.z), z1 = Mathf.Max(p.z, q.z);
                        if (x1 < kotak.xMin || x0 > kotak.xMax || z1 < kotak.yMin || z0 > kotak.yMax) continue;
                        a.Add(new Vector2(p.x, p.z));
                        b.Add(new Vector2(q.x, q.z));
                    }
                }
                _tepiA = a.ToArray();
                _tepiB = b.ToArray();
                _nTepi = _tepiA.Length;
            }

            private float JarakTepi(float x, float z)
            {
                float terdekat = float.MaxValue;
                var p = new Vector2(x, z);
                for (int i = 0; i < _nTepi; i++)
                {
                    var ab = _tepiB[i] - _tepiA[i];
                    float p2 = ab.sqrMagnitude;
                    float t = p2 <= 0f ? 0f : Mathf.Clamp01(Vector2.Dot(p - _tepiA[i], ab) / p2);
                    float d = (p - (_tepiA[i] + ab * t)).sqrMagnitude;
                    if (d < terdekat) terdekat = d;
                }
                return terdekat == float.MaxValue ? float.MaxValue : Mathf.Sqrt(terdekat);
            }

            /// <summary>Titik di dalam daerah, ≥ margin dari tepi, dan tidak lebih jauh dari jangkauan cari dari pusat.</summary>
            private bool Dalam(float x, float z)
            {
                float dx = x - _pusat.x, dz = z - _pusat.z;
                if (dx * dx + dz * dz > _rCari * _rCari) return false;
                if (JarakTepi(x, z) < Margin) return false;
                return Medan.DaerahDi(new Vector3(x, 0f, z)) == _kunci;
            }

            /// <summary>Seluruh keliling alas (jarak titik ≤ 1 m) dan pusatnya layak.</summary>
            private bool AlasLayak(Rect r)
            {
                int nx = Mathf.Max(1, Mathf.CeilToInt(r.width)), nz = Mathf.Max(1, Mathf.CeilToInt(r.height));
                for (int i = 0; i <= nx; i++)
                {
                    float x = r.xMin + r.width * i / nx;
                    if (!Dalam(x, r.yMin) || !Dalam(x, r.yMax)) return false;
                }
                for (int k = 1; k < nz; k++)
                {
                    float z = r.yMin + r.height * k / nz;
                    if (!Dalam(r.xMin, z) || !Dalam(r.xMax, z)) return false;
                }
                return Dalam(r.center.x, r.center.y);
            }

            private bool BangunanBebas(Rect alas, bool tembok)
            {
                for (int i = 0; i < _alas.Count; i++)
                {
                    float celah = tembok && _tembok[i] ? 0f : CelahBangunan;
                    if (celah <= 0f)
                    {
                        if (alas.Overlaps(_alas[i])) return false;
                    }
                    else if (Geo.Tumbuh(alas, celah * 0.5f).Overlaps(Geo.Tumbuh(_alas[i], celah * 0.5f))) return false;
                }
                // pasukan yang sudah ada tidak boleh berada di dalam alas (+ ruang gerak)
                for (int i = 0; i < _pasukan.Count; i++)
                {
                    float m = (_berat[i] ? 0.9f : 0.4f) + 0.6f;
                    if (Geo.Tumbuh(alas, m).Contains(_pasukan[i])) return false;
                }
                return true;
            }

            private bool PasukanBebas(Vector2 p, bool berat)
            {
                float m = (berat ? 0.9f : 0.4f) + 0.6f;
                for (int i = 0; i < _alas.Count; i++)
                    if (Geo.Tumbuh(_alas[i], m).Contains(p)) return false;
                for (int i = 0; i < _pasukan.Count; i++)
                {
                    float pisah = berat || _berat[i] ? PisahBerat : PisahPasukan;
                    if ((p - _pasukan[i]).sqrMagnitude < pisah * pisah) return false;
                }
                return true;
            }

            // ---- grid cadangan

            private void SiapkanGrid()
            {
                if (_grid != null) return;
                var titik = new List<Vector2>();
                float langkah = 1.5f;
                int n = Mathf.CeilToInt(_rCari / langkah);
                for (int i = -n; i <= n; i++)
                    for (int j = -n; j <= n; j++)
                    {
                        float x = _pusat.x + i * langkah, z = _pusat.z + j * langkah;
                        if (Dalam(x, z)) titik.Add(new Vector2(x, z));
                    }
                titik.Sort((a, b) =>
                {
                    float da = (a - Geo.Xz(_pusat)).sqrMagnitude, db = (b - Geo.Xz(_pusat)).sqrMagnitude;
                    int c = da.CompareTo(db);
                    if (c != 0) return c;
                    c = a.x.CompareTo(b.x);
                    return c != 0 ? c : a.y.CompareTo(b.y);
                });
                _grid = titik.ToArray();
                _gridJarak = new float[_grid.Length];
                for (int i = 0; i < _grid.Length; i++) _gridJarak[i] = (_grid[i] - Geo.Xz(_pusat)).magnitude;
            }

            // ---- pemasangan

            private bool CobaBangunan(string jenis, float x, float z, int tingkat)
            {
                var titik = new Vector3(x, 0f, z);
                var alas = AlasDari(jenis, titik);
                bool tembok = jenis == "tembok";
                if (!AlasLayak(alas) || !BangunanBebas(alas, tembok)) return false;
                _alas.Add(alas);
                _tembok.Add(tembok);
                _rencana.Bangunan.Add(new Penempatan(jenis, titik, true, tingkat));
                return true;
            }

            /// <summary>Titik pada cincin: sudut (rad) dari sumbu +X ke +Z, jari-jari.</summary>
            private Vector2 Cincin(double sudut, float jari) =>
                new Vector2(_pusat.x + (float)Math.Cos(sudut) * jari, _pusat.z + (float)Math.Sin(sudut) * jari);

            private void PasangBangunanCincin(string jenis, int tingkat, int urut, float jariCincin, double sudutAsal, double langkahSudut)
            {
                double sudut = sudutAsal + urut * langkahSudut;
                float[] kali = { 1f, 0.85f, 1.2f, 0.7f, 1.4f, 0.55f };
                double[] geser = { 0, 0.26, -0.26, 0.52, -0.52, 0.8, -0.8 };
                foreach (var g in geser)
                    foreach (var k in kali)
                    {
                        var p = Cincin(sudut + g, jariCincin * _skala * k);
                        if (CobaBangunan(jenis, p.x, p.y, tingkat)) return;
                    }
                // cadangan: titik grid yang jaraknya paling dekat dengan jari-jari cincin
                SiapkanGrid();
                float sasaran = jariCincin * _skala;
                int terbaik = -1;
                float nilaiTerbaik = float.MaxValue;
                for (int i = 0; i < _grid.Length; i++)
                {
                    float nilai = Mathf.Abs(_gridJarak[i] - sasaran);
                    if (nilai >= nilaiTerbaik) continue;
                    var alas = AlasDari(jenis, new Vector3(_grid[i].x, 0f, _grid[i].y));
                    if (!AlasLayak(alas) || !BangunanBebas(alas, jenis == "tembok")) continue;
                    nilaiTerbaik = nilai;
                    terbaik = i;
                }
                if (terbaik >= 0) CobaBangunan(jenis, _grid[terbaik].x, _grid[terbaik].y, tingkat);
            }

            private void PasangTembok(int urut, int tingkat)
            {
                // empat busur di diagonal; busur tumbuh simetris ke kedua sisi; celah di arah mata angin = gerbang
                int busur = urut % 4, j = urut / 4;
                float jari = 31f * _skala;
                double tengah = Math.PI * 0.25 + busur * Math.PI * 0.5 + _arahSudut * 0.0;
                int langkah = (j + 1) / 2 * (j % 2 == 1 ? 1 : -1);
                double sudut = tengah + langkah * (2.0 / jari);
                var p = Cincin(sudut, jari);
                // rapat ke kisi 2 m (pusat di bilangan ganjil) supaya ruas berimpit tanpa tumpang tindih
                float x = Mathf.Floor(p.x / 2f) * 2f + 1f, z = Mathf.Floor(p.y / 2f) * 2f + 1f;
                CobaBangunan("tembok", x, z, tingkat);
            }

            private void PasangBalai()
            {
                if (CobaBangunan("balai_kota", _pusat.x, _pusat.z, 1)) return;
                SiapkanGrid();
                for (int i = 0; i < _grid.Length; i++)
                    if (CobaBangunan("balai_kota", _grid[i].x, _grid[i].y, 1)) return;
            }

            private void PasangMenara(int urut, int tingkat)
            {
                double[] derajat = { 0, 50, -50, 100, -100, 180, 150, -150, 25, -25 };
                double sudut = _arahSudut + derajat[urut % derajat.Length] * Math.PI / 180.0;
                float[] kali = { 1f, 0.9f, 1.1f, 0.75f, 1.25f, 0.6f };
                double[] geser = { 0, 0.15, -0.15, 0.3, -0.3 };
                foreach (var g in geser)
                    foreach (var k in kali)
                    {
                        var p = Cincin(sudut + g, 26f * _skala * k);
                        if (CobaBangunan("menara", p.x, p.y, tingkat)) return;
                    }
                SiapkanGrid();
                float sasaran = 26f * _skala;
                int terbaik = -1;
                float nilaiTerbaik = float.MaxValue;
                for (int i = 0; i < _grid.Length; i++)
                {
                    // cenderung ke arah Lamongan
                    var dari = _grid[i] - Geo.Xz(_pusat);
                    float arahan = dari.sqrMagnitude > 0.01f ? -Vector2.Dot(dari.normalized, new Vector2(_arah.x, _arah.z)) : 0f;
                    float nilai = Mathf.Abs(_gridJarak[i] - sasaran) + arahan * 4f;
                    if (nilai >= nilaiTerbaik) continue;
                    var alas = AlasDari("menara", new Vector3(_grid[i].x, 0f, _grid[i].y));
                    if (!AlasLayak(alas) || !BangunanBebas(alas, false)) continue;
                    nilaiTerbaik = nilai;
                    terbaik = i;
                }
                if (terbaik >= 0) CobaBangunan("menara", _grid[terbaik].x, _grid[terbaik].y, tingkat);
            }

            private void PasangPasukan(string jenis, int tingkat)
            {
                bool berat = jenis == "tank" || jenis == "meriam" || jenis == "gajah_mada";
                bool depan = jenis == "tank" || jenis == "meriam" || jenis == "gajah_mada";
                for (int uji = 0; uji < MaksPercobaanSpiral; uji++)
                {
                    int i = depan ? _spiralBerat++ : _spiralBiasa++;
                    double sudut = i * 2.39996323 + (depan ? 0.7 : 0.0);
                    float jari, tengahX, tengahZ;
                    if (depan)
                    {
                        // barisan berat di depan balai (arah Lamongan)
                        float geser = (6f + 8f * _skala);
                        tengahX = _pusat.x + _arah.x * geser;
                        tengahZ = _pusat.z + _arah.z * geser;
                        jari = 3.0f * Mathf.Sqrt(i);
                    }
                    else
                    {
                        tengahX = _pusat.x;
                        tengahZ = _pusat.z;
                        jari = (4.8f + 1.6f * Mathf.Sqrt(i)) * Mathf.Max(0.55f, _skala);
                    }
                    var p = new Vector2(tengahX + (float)Math.Cos(sudut) * jari, tengahZ + (float)Math.Sin(sudut) * jari);
                    if (!Dalam(p.x, p.y) || !PasukanBebas(p, berat)) continue;
                    _pasukan.Add(p);
                    _berat.Add(berat);
                    _rencana.Pasukan.Add(new Penempatan(jenis, new Vector3(p.x, 0f, p.y), false, tingkat));
                    return;
                }
                // gagal (daerah sempit): penempatan dilewati; jumlah tidak pernah menurun menurut tingkat karena tingkat lain pun dilewati sama
            }

            public Rencana Rakit()
            {
                PasangBalai();
                var sebelum = new Resep();
                for (int t = 1; t <= ResepTingkat.TingkatMaks; t++)
                {
                    var resep = ResepTingkat.Ambil(_kunci, t);
                    foreach (var jenis in ResepTingkat.JenisBangunan)
                    {
                        int tambah = resep.Jumlah(jenis) - sebelum.Jumlah(jenis);
                        for (int k = 0; k < tambah; k++)
                        {
                            int urut = Urut(jenis);
                            switch (jenis)
                            {
                                case "rumah": PasangBangunanCincin(jenis, t, urut, 11f, _sudutAwal[jenis], 2.39996323); break;
                                case "barak": PasangBangunanCincin(jenis, t, urut, 15f, _sudutAwal[jenis], 2.39996323); break;
                                case "bengkel": PasangBangunanCincin(jenis, t, urut, 20f, _sudutAwal[jenis], 2.39996323); break;
                                case "menara": PasangMenara(urut, t); break;
                                case "tembok": PasangTembok(urut, t); break;
                            }
                        }
                    }
                    foreach (var jenis in ResepTingkat.JenisPasukan)
                    {
                        int tambah = resep.Jumlah(jenis) - sebelum.Jumlah(jenis);
                        for (int k = 0; k < tambah; k++) PasangPasukan(jenis, t);
                    }
                    sebelum = resep;
                }
                return _rencana;
            }

            private int Urut(string jenis)
            {
                _urut.TryGetValue(jenis, out int n);
                _urut[jenis] = n + 1;
                return n;
            }
        }
    }
}
