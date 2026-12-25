using System.Collections.Generic;
using System.Text;
using AsSiyadah.Inti;
using AsSiyadah.Kontrak;
using UnityEngine;
using UnityEngine.UI;

namespace AsSiyadah.Ekonomi
{
    /// <summary>
    /// Sumber bahan di peta, pengumpulan oleh warga, dan baris bahan di HUD (padanan ekonomi.gd).
    /// Modul urutan 10 (nama "ekonomi"); modul lain memakainya lewat <see cref="IEkonomi"/>:
    /// <c>Dunia.AmbilModul("ekonomi") as IEkonomi</c>.
    /// </summary>
    [UrutanModul(10)]
    public sealed class Ekonomi : Modul, IEkonomi
    {
        public const float JarakKlik = 0.8f;   // kelonggaran klik di luar badan sumber
        public const float CerminZ = -2.0f;    // titik tengah dua markas (36 dan -38): z' = CerminZ - z

        private sealed class Kelompok
        {
            public readonly string Bahan;
            public readonly int Isi;
            public readonly Vector2[] Titik;
            public Kelompok(string bahan, int isi, params Vector2[] titik) { Bahan = bahan; Isi = isi; Titik = titik; }
        }

        /// <summary>Sisi pemain; sisi musuh dicerminkan. (bahan, isi, titik (x, z)).</summary>
        private static readonly Kelompok[] DekatMarkas =
        {
            new Kelompok("pangan", 150, new Vector2(-10, 37), new Vector2(-12.5f, 37), new Vector2(-10, 39.5f), new Vector2(-12.5f, 39.5f), new Vector2(-15, 38)),
            new Kelompok("kayu", 120, new Vector2(11, 39), new Vector2(13.2f, 39), new Vector2(15.4f, 39), new Vector2(11, 41.2f), new Vector2(13.2f, 41.2f), new Vector2(15.4f, 41.2f), new Vector2(13.2f, 43.4f)),
            new Kelompok("emas", 400, new Vector2(-12, 27), new Vector2(-14.5f, 27), new Vector2(-13, 24.5f)),
            new Kelompok("batu", 300, new Vector2(12, 27), new Vector2(14.5f, 27), new Vector2(13, 24.5f)),
        };

        /// <summary>Tengah peta, juga dicerminkan.</summary>
        private static readonly Kelompok[] Tengah =
        {
            new Kelompok("pangan", 200, new Vector2(-16, 7), new Vector2(-18.5f, 7)),
            new Kelompok("kayu", 200, new Vector2(17, 7), new Vector2(19.5f, 7)),
            new Kelompok("emas", 600, new Vector2(9, 8)),
            new Kelompok("batu", 500, new Vector2(-9, 8)),
            new Kelompok("uranium", 100, new Vector2(0, 7)),
        };

        private static readonly Vector2[] SumurMinyak = { new Vector2(-36, -1), new Vector2(36, -1) };

        private static readonly string[] NamaBahan = BuatNamaBahan();

        private Text _baris;
        private Tim _timPemain;
        private PemeliharaSumber _pemelihara;   // hanya medan Jatim
        private readonly StringBuilder _teks = new StringBuilder(160);

        /// <summary>Label baris bahan (GameObject bernama "BarisBahan"; HUD menatanya ulang lewat nama).</summary>
        public Text Baris => _baris;

        private static string[] BuatNamaBahan()
        {
            var hasil = new string[Data.Bahan.Length];
            for (int i = 0; i < hasil.Length; i++)
            {
                string b = Data.Bahan[i];
                hasil[i] = char.ToUpperInvariant(b[0]) + b.Substring(1);   // capitalize()
            }
            return hasil;
        }

        public override void Pasang()
        {
            LetakkanSumber();
            Dunia.PenanganPerintah.Add(Perintah);

            _baris = UiBantu.Label(Ui, "BarisBahan");
            // Pojok kiri atas, y = 8..36 satuan kanvas (Godot: position (12, 8)).
            UiBantu.Jangkar(_baris.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -8), new Vector2(1400, 28));
            _timPemain = Dunia.Pemain;
            _timPemain.Berubah += Segarkan;
            Segarkan();
        }

        private void OnDestroy()
        {
            if (_timPemain != null) _timPemain.Berubah -= Segarkan;
            if (_pemelihara != null) _pemelihara.Bubarkan();
        }

        /// <summary>Suruh warga mengumpulkan dari sumber ini. Unit lain diabaikan.</summary>
        public void SuruhKumpul(Unit unit, SumberDaya sumber)
        {
            if (unit == null || unit.Jenis != "warga" || sumber == null || sumber.Isi <= 0) return;
            var tugas = new TugasKumpul(Dunia, sumber);
            var lama = unit.Tugas as TugasKumpul;
            if (lama != null && lama.Bahan == sumber.Bahan)
                tugas.Muatan = lama.Muatan;
            unit.BeriTugas(tugas);
        }

        /// <summary>Sumber yang kena klik di titik tanah ini, atau null.</summary>
        public SumberDaya SumberDi(Vector3 titik)
        {
            SumberDaya hasil = null;
            float terbaik = float.PositiveInfinity;
            foreach (var s in Dunia.DaftarSumber)
            {
                if (s == null) continue;
                var p = s.transform.position;
                float dx = titik.x - p.x, dz = titik.z - p.z;
                float d = Mathf.Sqrt(dx * dx + dz * dz);
                if (d <= s.Radius + JarakKlik && d < terbaik)
                {
                    terbaik = d;
                    hasil = s;
                }
            }
            return hasil;
        }

        /// <summary>Klik kanan: warga mengumpulkan, unit lain di rombongan tetap berjalan ke sana.</summary>
        private bool Perintah(IReadOnlyList<Unit> kelompok, Vector3 titik)
        {
            var s = SumberDi(titik);
            if (s == null || Dunia.MusuhTerdekat(Dunia.Pemain, titik, 0.6f) != null)
                return false;   // musuh di atas sumber: biar modul tempur yang menangani
            bool adaWarga = false;
            for (int i = 0; i < kelompok.Count; i++)
                if (kelompok[i].Jenis == "warga") { adaWarga = true; break; }
            if (!adaWarga) return false;
            int lain = 0;
            for (int i = 0; i < kelompok.Count; i++)
            {
                var u = kelompok[i];
                if (u.Jenis == "warga")
                {
                    SuruhKumpul(u, s);
                }
                else
                {
                    u.BeriTugas(null);
                    u.PerintahJalan(titik + new Vector3((lain % 4) - 1.5f, 0f, 1.5f + lain / 4) * 1.4f);
                    lain++;
                }
            }
            return true;
        }

        private void LetakkanSumber()
        {
            if (Dunia.Medan)
            {
                LetakkanSumberJatim();
                return;
            }
            foreach (var daftar in new[] { DekatMarkas, Tengah })
                foreach (var k in daftar)
                    foreach (var p in k.Titik)
                    {
                        Dunia.BuatSumber(k.Bahan, new Vector3(p.x, 0f, p.y), k.Isi);
                        Dunia.BuatSumber(k.Bahan, new Vector3(p.x, 0f, CerminZ - p.y), k.Isi);
                    }
            // Cadangan minyak daerah lawan dibagi rata ke sumur-sumur.
            int minyak = Data.Daerah[Sesi.DaerahLawan].Minyak;
            if (minyak > 0)
                foreach (var p in SumurMinyak)
                    Dunia.BuatSumber("minyak", new Vector3(p.x, 0f, p.y), minyak / SumurMinyak.Length);
        }

        /// <summary>
        /// Medan Jatim: sumber daya tiap daerah (data deterministik di <see cref="SebarSumber"/>), dibuat malas oleh
        /// <see cref="PemeliharaSumber"/>: Lamongan (gugus awal di sekitar balai kota) langsung hidup, daerah lain bangun saat
        /// unit/bangunan pemain atau kamera mendekat dan tidur saat menjauh. Tidak memakai <c>Sesi.DaerahLawan</c> dan cermin Z arena.
        /// </summary>
        private void LetakkanSumberJatim()
        {
            _pemelihara = new PemeliharaSumber(Dunia);
            _pemelihara.Mulai();
        }

        private void Update()
        {
            if (_pemelihara != null) _pemelihara.Langkah(Time.deltaTime);
        }

        private void Segarkan()
        {
            if (_baris == null) return;
            var tim = _timPemain;
            _teks.Length = 0;
            for (int i = 0; i < Data.Bahan.Length; i++)
            {
                if (i > 0) _teks.Append("     ");
                _teks.Append(NamaBahan[i]).Append(' ').Append(tim.Stok[Data.Bahan[i]]);
            }
            _teks.Append("     Penduduk ").Append(tim.Pop).Append('/').Append(tim.PopBatas);
            _baris.text = _teks.ToString();
        }
    }
}
