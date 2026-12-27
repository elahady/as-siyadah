using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kontrak;
using AsSiyadah.Model;
using UnityEngine;

namespace AsSiyadah.Tampilan
{
    public sealed partial class ModulTampilan
    {
        /// <summary>Keadaan tampilan satu unit atau bangunan (padanan kelas Wujud di tampilan.gd).</summary>
        internal sealed class Wujud
        {
            public Entitas E;
            public GameObject Akar;
            public readonly List<Renderer> Meshes = new List<Renderer>();
            public bool Manusia;
            public Transform Badan, KakiK, KakiN, LenganK, LenganN, Karung, Laras, RodaK, RodaN;
            public string Gaya = "tebas";
            public float SudutK, SudutN;
            public float LajuHalus, Fase, Gerak, Serang, SiapLama, KenaLama = -1f;
            public Vector3 PosLama;
            public bool PosAda;
            public float Kerja;
            public int KerjaN;
            public float Kilat;
            public float SudutRoda;
            public ParticleSystem Asap, Api, Kebul;
            public GameObject Perancah;
            public IAnimasiWujud Anim;
            public bool Prefab;
            public Material[][] Asli;
            public bool Berlapis;
            /// <summary>Tingkat rincian jauh (LOD, medan Jatim): renderer mati, animasi dilewati.</summary>
            public bool Jauh;
        }

        /// <summary>Wujud (model terpasang) milik entitas, atau null; untuk uji.</summary>
        internal Wujud AmbilWujud(Entitas e) => e != null && _peta.TryGetValue(e.GetHashCode(), out var w) ? w : null;

        /// <summary>Model yang terpasang pada entitas (simpul "Wujud" pada unit, "Model" pada bangunan), atau null; untuk uji.</summary>
        public GameObject ModelDari(Entitas e) => AmbilWujud(e)?.Akar;

        /// <summary>true selama model dipasang ulang karena kepemilikan berpindah (tanpa bunyi "latih").</summary>
        private bool _hiasUlang;

        private void Hias(Entitas e)
        {
            if (e == null || _peta.ContainsKey(e.GetHashCode())) return;
            if (e is Unit u) HiasUnit(u);
            else if (e is Bangunan b) HiasBangunan(b);
            AturRincianAwal(e);
        }

        private static void BuangBentukLama(Transform induk, params string[] kecuali)
        {
            for (int i = induk.childCount - 1; i >= 0; i--)
            {
                var c = induk.GetChild(i);
                if (System.Array.IndexOf(kecuali, c.name) >= 0) continue;
                if (c.GetComponent<MeshRenderer>() == null) continue;
                c.gameObject.SetActive(false);
                Destroy(c.gameObject);
            }
        }

        /// <summary>Kumpulkan renderer mesh (bukan partikel) milik model, termasuk yang nonaktif (karung).</summary>
        private static void KumpulMesh(Wujud w)
        {
            var semua = w.Akar.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < semua.Length; i++)
                if (semua[i] is MeshRenderer || semua[i] is SkinnedMeshRenderer) w.Meshes.Add(semua[i]);
        }

        private void Daftarkan(Wujud w)
        {
            _wujud.Add(w);
            _peta[w.E.GetHashCode()] = w;
        }

        private void HiasUnit(Unit u)
        {
            BuangBentukLama(u.transform, "Cincin", "Wujud");
            var w = new Wujud { E = u };
            var prefab = ModelPrefab.Buat(u.Jenis, u.WarnaPakai);
            if (prefab != null)
            {
                prefab.transform.SetParent(u.transform, false);
                w.Akar = prefab;
                w.Prefab = true;
                w.Anim = ModelPrefab.Animasi(prefab);
                (w.Anim as PengendaliAnimasi)?.AcakFase();   // padanan ap.seek(randf() * panjang): unit banyak tidak bergerak serempak
            }
            else
            {
                var akar = ModelUnit.Buat(u.Jenis, u.WarnaPakai);
                akar.transform.SetParent(u.transform, false);
                w.Akar = akar;
                var data = akar.GetComponent<DataModelUnit>();
                w.Manusia = data.Manusia;
                w.Gaya = data.Gaya;
                w.SudutK = data.SudutK;
                w.SudutN = data.SudutN;
                var t = akar.transform;
                w.Badan = t.Find("Badan");
                w.KakiK = t.Find("KakiK");
                w.KakiN = t.Find("KakiN");
                w.LenganK = t.Find("LenganK");
                w.LenganN = t.Find("LenganN");
                w.Karung = t.Find("Karung");
                w.Laras = t.Find("Laras");
                w.RodaK = t.Find("RodaK");
                w.RodaN = t.Find("RodaN");
                if (w.Karung != null) w.Karung.gameObject.SetActive(false);
            }
            KumpulMesh(w);
            w.Fase = UnityEngine.Random.value * Mathf.PI * 2f;
            Daftarkan(w);
            if (!_hiasUlang && u.Tim == Dunia.Pemain && Dunia.Waktu > 4f && !Dunia.Berakhir && u.Jenis != "roziq" && u.Jenis != "gajah_mada")
                Pancar("latih", u.transform.position);
        }

        private void HiasBangunan(Bangunan b)
        {
            var badan = b.transform.Find("Badan");
            if (badan != null) BuangBentukLama(badan);
            var induk = badan != null ? badan : b.transform;
            var w = new Wujud { E = b };
            w.Akar = ModelBangunan.Buat(b.Jenis, b.WarnaPakai);
            w.Akar.transform.SetParent(induk, false);
            KumpulMesh(w);
            Daftarkan(w);
            if (!b.Selesai())
            {
                var p = ModelBangunan.BuatPerancah(b.Ukuran);
                p.transform.SetParent(b.transform, false);
                w.Perancah = p;
                b.Rampung += BangunanRampung;
            }
            else
            {
                PasangKebul(b, w);
            }
        }

        private void BangunanRampung(Bangunan b)
        {
            if (b == null) return;
            b.Rampung -= BangunanRampung;
            var w = AmbilWujud(b);
            if (w == null) return;
            if (w.Perancah != null)
            {
                Destroy(w.Perancah);
                w.Perancah = null;
            }
            _efek.Letus(b.transform.position + new Vector3(0, 0.5f, 0), "debu", 14, b.Ukuran * 0.4f);
            Pancar("selesai_bangun", b.transform.position);
            PasangKebul(b, w);
        }

        /// <summary>Asap cerobong untuk bangunan industri yang sudah jadi.</summary>
        private void PasangKebul(Bangunan b, Wujud w)
        {
            if (!ModelBangunan.Berasap(b.Jenis) || w.Kebul != null) return;
            bool uap = b.Jenis != "bengkel" && b.Jenis != "pabrik_baja";
            var k = new Efek.Konf
            {
                Jenis = uap ? "uap" : "asap",
                Jumlah = 7,
                Umur = 3f,
                Sekali = false,
                KecMin = 0.8f,
                KecMaks = 1.4f,
                Gravitasi = new Vector3(0.3f, 0.8f, 0f),
                SkalaMin = uap ? 1.6f : 0.9f,
                SkalaMaks = uap ? 2.6f : 1.6f,
                Tumbuh = true,
                Sebar = 12f,
            };
            var p = _efek.BuatPemancar(k.Jenis, k.Jumlah, k.Umur, b.transform);
            _efek.Atur(p, k);
            p.transform.localPosition = ModelBangunan.PosisiAsap(b.Jenis) ?? Vector3.zero;
            p.Play();
            w.Kebul = p;
        }
    }
}
