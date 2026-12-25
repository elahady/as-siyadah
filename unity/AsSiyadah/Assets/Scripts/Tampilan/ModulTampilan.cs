using System;
using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kontrak;
using AsSiyadah.Model;
using UnityEngine;
using UnityEngine.UI;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Tahap 9: tampilan (padanan skrip/modul/tampilan.gd, tanpa HUD). Mengganti bentuk sederhana dengan model low-poly
    /// (prosedural <see cref="ModelUnit"/>/<see cref="ModelBangunan"/>/<see cref="ModelAlam"/> atau prefab Blender lewat <see cref="ModelPrefab"/>),
    /// menggerakkan unit (jalan, memukul, bekerja), menambah efek (percikan, debu, asap, api, runtuh, ledakan nuklir),
    /// memperindah tanah dan langit. Tidak mengubah aturan main, angka, hitbox, atau navmesh: semua murni visual.
    ///
    /// Peristiwa (<see cref="Peristiwa"/>) didengar modul suara; nama: pukul, tembak, meriam, kena_unit, kena_bangunan, mati_unit,
    /// runtuh, ledak, bangun, tebang, tambang, petik, selesai_bangun, latih, nuklir_luncur, nuklir_ledak.
    ///
    /// Tanda dari modul tempur dibaca lewat Meta entitas (sama dengan Godot): <c>siap_pada</c> (berubah &gt; 0 = serangan baru) dan
    /// <c>kena_pada</c> (berubah = terluka). Animasi berjalan tiap bingkai render (<c>Update</c>) dengan <c>Time.deltaTime</c>: agen navigasi
    /// memindahkan unit tiap bingkai render, bukan tiap langkah fisika, jadi laju yang diukur dari selisih posisi baru benar di sini.
    /// </summary>
    [UrutanModul(60, Nama = "tampilan")]
    public sealed partial class ModulTampilan : Modul
    {
        public const float LamaSerang = 0.42f;
        public const int BatasPartikel = Efek.BatasPartikel;
        public const float SelangSumber = 0.5f;

        /// <summary>Peristiwa tampilan untuk modul suara (nama, posisi dunia).</summary>
        public event Action<string, Vector3> Peristiwa;

        /// <summary>HUD yang tersambung (null bila belum ada). Lihat <see cref="IHud"/> untuk cara menyambung.</summary>
        public IHud Hud { get; private set; }

        /// <summary>Simpul induk semua efek, mayat, dan reruntuhan (anak Dunia), bernama "Efek".</summary>
        public Transform AkarEfek { get; private set; }

        /// <summary>Jumlah unit/bangunan yang sudah bermodel.</summary>
        public int JumlahWujud => _wujud.Count;

        /// <summary>Sisa guncangan kamera (detik; 0 = diam).</summary>
        public float Guncang => _guncang;

        /// <summary>Jumlah letusan partikel yang masih memancar.</summary>
        public int PartikelAktif => _efek != null ? _efek.Aktif() : 0;

        /// <summary>Jumlah pemancar letusan yang dibuat (tidak pernah lebih dari <see cref="BatasPartikel"/>).</summary>
        public int UkuranKolamPartikel => _efek != null ? _efek.UkuranKolam : 0;

        private Efek _efek;
        private readonly List<Wujud> _wujud = new List<Wujud>();
        private readonly Dictionary<int, Wujud> _peta = new Dictionary<int, Wujud>();
        private KameraRts _kamera;
        private float _guncang;
        private IPeradaban _peradaban;
        private Image _putihDasar;
        private float _putihSisa;
        private float _putihLama;
        private bool _terpasang;

        // Cache model (ModelUnit/ModelBangunan/ModelAlam/Rakit) bersifat statis dan dibagi semua instans. Destroy menunda OnDestroy sampai
        // akhir bingkai, jadi modul pertempuran lama bisa dihancurkan SETELAH modul baru memasang model dari cache yang sama (mulai ulang
        // pertempuran dalam satu bingkai): cache hanya dilepas oleh instans terakhir.
        private static int _hidup;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void SetelUlang() => _hidup = 0;

        public override void Pasang()
        {
            _hidup++;
            _kamera = Dunia.Kamera;
            var fx = new GameObject("Efek");
            fx.transform.SetParent(Dunia.transform, false);
            AkarEfek = fx.transform;
            _efek = new Efek(AkarEfek);
            GantiAlam();
            GantiLangit();
            foreach (var e in Dunia.SemuaEntitas()) Hias(e);
            Dunia.EntitasDitambah += Hias;
            Dunia.EntitasHilang += Hilang;
            Dunia.KepemilikanBerubah += Beralih;
            HiasSumber();
            Dunia.Selesai += SaatSelesai;
            var per = Dunia.AmbilModul("peradaban") as IPeradaban;
            if (per != null) SambungPeradaban(per);
            // Padanan hud = Hud.new(); ui.add_child(hud); hud.pasang(dunia, ui, kamera, self): Hud meregang penuh di bawah Ui,
            // lalu KilatPutih nuklir lewat Hud (lihat KilatPutih di bawah).
            var goHud = new GameObject("Hud", typeof(RectTransform));
            goHud.transform.SetParent(Ui, false);
            PasangHud(goHud.AddComponent<Hud>());
            _terpasang = true;
        }

        /// <summary>Sambungkan rudal nuklir ke peradaban (otomatis di Pasang bila modul "peradaban" ada; uji memanggilnya dengan tiruan).</summary>
        public void SambungPeradaban(IPeradaban peradaban)
        {
            if (_peradaban != null)
            {
                _peradaban.NuklirLuncur -= RudalLuncur;
                _peradaban.NuklirJatuh -= RudalJatuh;
            }
            _peradaban = peradaban;
            if (_peradaban != null)
            {
                _peradaban.NuklirLuncur += RudalLuncur;
                _peradaban.NuklirJatuh += RudalJatuh;
            }
        }

        /// <summary>Sambungkan HUD dan panggil <c>Pasang</c>-nya (padanan hud.pasang). Boleh dipanggil kapan saja.</summary>
        public void PasangHud(IHud hud)
        {
            Hud = hud;
            hud?.Pasang(Dunia, Ui, _kamera, this);
        }

        private void OnDestroy()
        {
            if (Dunia != null)
            {
                Dunia.EntitasDitambah -= Hias;
                Dunia.EntitasHilang -= Hilang;
                Dunia.KepemilikanBerubah -= Beralih;
                Dunia.Selesai -= SaatSelesai;
            }
            SambungPeradaban(null);
            if (_terpasang) _hidup--;
            // Padanan _exit_tree: cache model statis dilepas supaya tidak tersisa saat permainan ditutup (hanya bila tak ada instans lain).
            if (_hidup <= 0)
            {
                _hidup = 0;
                ModelUnit.LepasCache();
                ModelBangunan.LepasCache();
                ModelAlam.LepasCache();
                Rakit.BersihkanBahan();
            }
            _efek?.Bersihkan();
            _titikJauh?.Bersihkan();
            _titikJauh = null;
            if (_akarJatim != null) Destroy(_akarJatim.gameObject);
            LepasMesh();
        }

        /// <summary>Pancarkan peristiwa tampilan (dipakai juga oleh uji).</summary>
        public void Pancar(string nama, Vector3 posisi) => Peristiwa?.Invoke(nama, posisi);

        private void SaatSelesai(bool menang)
        {
            foreach (var r in _rudal.Values)
                if (r != null) Destroy(r);
            _rudal.Clear();
        }

        // ---------------------------------------------------------------- tiap bingkai

        private void Update()
        {
            if (!_terpasang) return;
            float delta = Time.deltaTime;
            PerbaruiRincian();
            if (delta > 0f)
            {
                for (int i = _wujud.Count - 1; i >= 0; i--)
                {
                    var w = _wujud[i];
                    if (w.E == null)
                    {
                        _wujud.RemoveAt(i);
                        continue;
                    }
                    if (w.Jauh) continue;   // LOD jauh (medan Jatim): tidak digambar, tidak dianimasikan
                    if (w.E is Unit) AnimasiUnit(w, delta);
                    else AnimasiBangunan(w);
                }
                GerakPeluru();
                _waktuSumber -= delta;
                if (_waktuSumber <= 0f)
                {
                    _waktuSumber = SelangSumber;
                    SesuaikanSumber();
                }
                if (_putihSisa > 0f)
                {
                    _putihSisa = Mathf.Max(0f, _putihSisa - delta);
                    if (_putihDasar != null)
                    {
                        float t = 1f - _putihSisa / Mathf.Max(0.001f, _putihLama);
                        _putihDasar.color = new Color(1f, 1f, 1f, 1f - Pelunak.KuadratKeluar(t));
                        if (_putihSisa <= 0f) _putihDasar.gameObject.SetActive(false);
                    }
                }
            }
            if (_kamera != null)
            {
                if (_guncang > 0f)
                {
                    _guncang = Mathf.Max(0f, _guncang - delta);
                    float k = _guncang * 0.5f;
                    _kamera.OffsetGetar = new Vector2(UnityEngine.Random.Range(-k, k), UnityEngine.Random.Range(-k, k));
                }
                else if (_kamera.OffsetGetar != Vector2.zero)
                {
                    _kamera.OffsetGetar = Vector2.zero;
                }
            }
        }

        private void LateUpdate()
        {
            if (_terpasang) PindaiPeluruBaru();
        }

        /// <summary>Guncangan kamera dengan lama (detik); yang lebih lama menang (padanan _guncang = maxf).</summary>
        public void Getarkan(float lama) => _guncang = Mathf.Max(_guncang, lama);

        /// <summary>Kilat putih layar: lewat HUD bila ada, kalau tidak digambar sendiri.</summary>
        private void KilatPutih(float lama)
        {
            if (Hud != null)
            {
                Hud.KilatPutih(lama);
                return;
            }
            if (_putihDasar == null)
            {
                var go = new GameObject("KilatPutih", typeof(RectTransform));
                var rt = (RectTransform)go.transform;
                rt.SetParent(Ui, false);
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                _putihDasar = go.AddComponent<Image>();
                _putihDasar.raycastTarget = false;
            }
            _putihDasar.gameObject.SetActive(true);
            _putihDasar.transform.SetAsLastSibling();
            _putihDasar.color = Color.white;
            _putihLama = lama;
            _putihSisa = lama;
        }

        /// <summary>true selama kilat putih bawaan (tanpa HUD) masih tampak; untuk uji.</summary>
        public bool KilatBawaanAktif => _putihSisa > 0f;
    }
}
