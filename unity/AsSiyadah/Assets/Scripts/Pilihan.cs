using System.Collections.Generic;
using AsSiyadah.Inti;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AsSiyadah
{
    /// <summary>
    /// Memilih unit (klik / kotak seret) dan memberi perintah jalan (klik kanan) (padanan pilihan.gd).
    /// Input System baru (polling di Update). Klik yang jatuh di atas UI (tombol, panel) diabaikan.
    /// Semua operasi juga tersedia sebagai metode publik (untuk uji dan AI): LepasSemua, PilihKotak, PilihKlik, PerintahKanan, PerintahKelompok.
    /// Koordinat layar = piksel Unity (asal kiri bawah).
    /// </summary>
    public sealed class Pilihan : MonoBehaviour
    {
        /// <summary>Ambang seret (satuan kanvas 1600x900; dikali skala kanvas menjadi piksel).</summary>
        public const float BatasSeret = 6f;
        public const float JarakKlik = 24f;
        public const float JarakFormasi = 1.4f;
        public const float JarakSlotMin = 1.2f;

        public KameraRts Kamera;
        public Peta Peta;
        public Dunia Dunia;
        public Bangunan BangunanTerpilih;

        private Vector2 _awal;
        private Vector2 _akhir;
        private bool _menahan;
        private RectTransform _kotak;
        private Image _isi;
        private readonly Image[] _garis = new Image[4];

        /// <summary>Hubungkan akar UI untuk menggambar kotak seret (opsional).</summary>
        public void PasangUi(RectTransform akar)
        {
            var go = new GameObject("KotakPilih", typeof(RectTransform));
            _kotak = go.GetComponent<RectTransform>();
            _kotak.SetParent(akar, false);
            _kotak.anchorMin = Vector2.zero;
            _kotak.anchorMax = Vector2.zero;
            _kotak.pivot = Vector2.zero;
            _isi = go.AddComponent<Image>();
            _isi.color = new Color(0.3f, 1f, 0.4f, 0.12f);
            _isi.raycastTarget = false;
            for (int i = 0; i < 4; i++)
            {
                var g = new GameObject("Garis" + i, typeof(RectTransform));
                g.transform.SetParent(_kotak, false);
                var im = g.AddComponent<Image>();
                im.color = new Color(0.3f, 1f, 0.4f);
                im.raycastTarget = false;
                var rt = (RectTransform)g.transform;
                rt.pivot = Vector2.zero;
                const float T = 1.5f;
                switch (i)
                {
                    case 0: rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 0); rt.offsetMin = Vector2.zero; rt.offsetMax = new Vector2(0, T); break;
                    case 1: rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1); rt.offsetMin = new Vector2(0, -T); rt.offsetMax = Vector2.zero; break;
                    case 2: rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(0, 1); rt.offsetMin = Vector2.zero; rt.offsetMax = new Vector2(T, 0); break;
                    default: rt.anchorMin = new Vector2(1, 0); rt.anchorMax = new Vector2(1, 1); rt.offsetMin = new Vector2(-T, 0); rt.offsetMax = Vector2.zero; break;
                }
                _garis[i] = im;
            }
            _kotak.gameObject.SetActive(false);
        }

        /// <summary>Unit milik pemain (daftar baru tiap dipanggil).</summary>
        public List<Unit> UnitSemua
        {
            get
            {
                var hasil = new List<Unit>();
                var pemain = Dunia.Pemain;
                foreach (var u in Dunia.DaftarUnit)
                    if (u.Hidup && u.Tim == pemain) hasil.Add(u);
                return hasil;
            }
        }

        /// <summary>Unit pemain yang sedang dipilih (daftar baru).</summary>
        public List<Unit> Terpilih()
        {
            var hasil = new List<Unit>();
            var pemain = Dunia.Pemain;
            foreach (var u in Dunia.DaftarUnit)
                if (u.Hidup && u.Tim == pemain && u.Terpilih) hasil.Add(u);
            return hasil;
        }

        /// <summary>Semua yang sedang dipilih (unit, atau satu bangunan).</summary>
        public List<Entitas> EntitasTerpilih()
        {
            var hasil = new List<Entitas>();
            foreach (var u in Terpilih()) hasil.Add(u);
            if (BangunanTerpilih != null && BangunanTerpilih.Hidup) hasil.Add(BangunanTerpilih);
            return hasil;
        }

        public void LepasSemua()
        {
            foreach (var u in Dunia.DaftarUnit)
                if (u.Tim == Dunia.Pemain) u.Terpilih = false;
            if (BangunanTerpilih != null) BangunanTerpilih.Terpilih = false;
            BangunanTerpilih = null;
        }

        // ------------------------------------------------------------------ input

        private void Update()
        {
            var tetikus = Mouse.current;
            if (tetikus == null || Dunia == null) return;
            var papan = Keyboard.current;
            var pos = tetikus.position.ReadValue();

            if (tetikus.leftButton.wasPressedThisFrame && !UiBantu.PenunjukDiAtasUi())
            {
                _menahan = true;
                _awal = _akhir = pos;
            }
            else if (_menahan)
            {
                _akhir = pos;
                if (tetikus.leftButton.wasReleasedThisFrame)
                {
                    _menahan = false;
                    bool shift = papan != null && papan.shiftKey.isPressed;
                    Pilih(_awal, _akhir, shift);
                }
            }
            if (tetikus.rightButton.wasPressedThisFrame && !UiBantu.PenunjukDiAtasUi())
                PerintahKanan(pos);
            if (papan != null && papan.escapeKey.wasPressedThisFrame)
                LepasSemua();
            GambarKotak();
        }

        private void GambarKotak()
        {
            if (_kotak == null) return;
            float skala = UiBantu.SkalaKanvas;
            bool tampil = _menahan && Vector2.Distance(_awal, _akhir) >= BatasSeret * skala;
            if (_kotak.gameObject.activeSelf != tampil) _kotak.gameObject.SetActive(tampil);
            if (!tampil) return;
            var akar = (RectTransform)_kotak.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(akar, _awal, null, out var a);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(akar, _akhir, null, out var b);
            var min = Vector2.Min(a, b);
            var maks = Vector2.Max(a, b);
            _kotak.anchoredPosition = min;
            _kotak.sizeDelta = maks - min;
        }

        /// <summary>Klik kanan di titik layar: penangan modul dulu, kalau tak ada yang menangani, unit berjalan.</summary>
        public void PerintahKanan(Vector2 layar)
        {
            var titik = Kamera.TitikTanah(layar);
            if (titik == null) return;
            PerintahKanan(titik.Value);
        }

        /// <summary>Perintah klik kanan pada titik tanah (dunia).</summary>
        public void PerintahKanan(Vector3 titik)
        {
            var terpilih = Terpilih();
            if (terpilih.Count == 0) return;
            bool ditangani = false;
            var penangan = Dunia.PenanganPerintah;
            for (int i = 0; i < penangan.Count && !ditangani; i++)
                ditangani = penangan[i](terpilih, titik);
            if (!ditangani)
            {
                foreach (var u in terpilih) u.BeriTugas(null);
                PerintahKelompok(titik);
            }
        }

        // ------------------------------------------------------------------ memilih

        /// <summary>Selesaikan sebuah gestur klik/seret (koordinat layar piksel).</summary>
        public void Pilih(Vector2 awal, Vector2 akhir, bool tambah)
        {
            float skala = UiBantu.SkalaKanvas;
            if (!tambah) LepasSemua();
            if (Vector2.Distance(awal, akhir) < BatasSeret * skala)
            {
                Unit kena = null;
                float jarak = JarakKlik * skala;
                var pemain = Dunia.Pemain;
                foreach (var u in Dunia.DaftarUnit)
                {
                    if (!u.Hidup || u.Tim != pemain) continue;
                    float d = Vector2.Distance(DiLayar(u), akhir);
                    if (d < jarak) { jarak = d; kena = u; }
                }
                if (kena != null)
                {
                    kena.Terpilih = tambah ? !kena.Terpilih : true;
                }
                else if (!tambah)
                {
                    var titik = Kamera.TitikTanah(akhir);
                    if (titik != null)
                    {
                        var p = new Vector2(titik.Value.x, titik.Value.z);
                        foreach (var b in Dunia.DaftarBangunan)
                        {
                            if (b.Tim == pemain && b.Hidup && b.Alas().Contains(p))
                            {
                                BangunanTerpilih = b;
                                b.Terpilih = true;
                            }
                        }
                    }
                }
            }
            else
            {
                PilihKotak(awal, akhir);
            }
        }

        /// <summary>Pilih semua unit pemain yang jatuh di dalam kotak layar (menambah ke pilihan yang ada).</summary>
        public void PilihKotak(Vector2 sudutA, Vector2 sudutB)
        {
            var kotak = Rect.MinMaxRect(Mathf.Min(sudutA.x, sudutB.x), Mathf.Min(sudutA.y, sudutB.y),
                Mathf.Max(sudutA.x, sudutB.x), Mathf.Max(sudutA.y, sudutB.y));
            var pemain = Dunia.Pemain;
            foreach (var u in Dunia.DaftarUnit)
            {
                if (!u.Hidup || u.Tim != pemain) continue;
                if (kotak.Contains(DiLayar(u))) u.Terpilih = true;
            }
        }

        private Vector2 DiLayar(Unit u)
        {
            var s = Kamera.KeLayar(u.transform.position + new Vector3(0f, 0.8f, 0f));
            return new Vector2(s.x, s.y);
        }

        // ------------------------------------------------------------------ formasi

        /// <summary>Sebar tujuan dalam barisan menghadap arah gerak, supaya tidak berebut satu titik.</summary>
        public void PerintahKelompok(Vector3 titik)
        {
            var kelompok = Terpilih();
            if (kelompok.Count == 0) return;
            // Klik di batu atau hutan: kumpulkan rombongan di tepi terdekat, jangan terpencar.
            titik = Peta.TitikJalan(titik);
            titik.y = 0f;
            var pusat = Vector3.zero;
            foreach (var u in kelompok) pusat += u.transform.position;
            pusat /= kelompok.Count;
            var maju = titik - pusat;
            maju.y = 0f;
            // Godot: Vector3.FORWARD = (0, 0, -1).
            maju = maju.magnitude > 0.1f ? maju.normalized : new Vector3(0f, 0f, -1f);
            var samping = Vector3.Cross(maju, Vector3.up);

            int n = kelompok.Count;
            int kolom = Mathf.CeilToInt(Mathf.Sqrt(n));
            int baris = Mathf.CeilToInt((float)n / kolom);
            var slot = new List<Vector3>(n);
            for (int i = 0; i < n; i++)
            {
                float x = (i % kolom) - (kolom - 1) / 2f;
                float y = (baris - 1) / 2f - (i / kolom);
                slot.Add(TempatKosong(titik + (samping * x + maju * y) * JarakFormasi, slot));
            }

            // Slot paling depan diisi unit terdekat lebih dulu, agar jalur tidak saling silang.
            var sisa = new List<Unit>(kelompok);
            foreach (var s in slot)
            {
                var relatif = s - titik + pusat;
                var terdekat = sisa[0];
                foreach (var u in sisa)
                {
                    if ((u.transform.position - relatif).sqrMagnitude < (terdekat.transform.position - relatif).sqrMagnitude)
                        terdekat = u;
                }
                sisa.Remove(terdekat);
                terdekat.PerintahJalan(s);
            }
        }

        /// <summary>Titik bisa diinjak terdekat dari "ingin" yang belum ditempati slot lain.</summary>
        private Vector3 TempatKosong(Vector3 ingin, List<Vector3> terpakai)
        {
            for (int cincin = 0; cincin < 8; cincin++)
            {
                int banyak = Mathf.Max(1, cincin * 8);
                for (int i = 0; i < banyak; i++)
                {
                    var geser = Quaternion.AngleAxis(360f * i / banyak, Vector3.up) * new Vector3(JarakSlotMin * cincin, 0f, 0f);
                    var calon = Peta.TitikJalan(ingin + geser);
                    calon.y = 0f;
                    bool bebas = true;
                    foreach (var t in terpakai)
                        if (Vector3.Distance(t, calon) < JarakSlotMin) { bebas = false; break; }
                    if (bebas) return calon;
                }
            }
            return Peta.TitikJalan(ingin);
        }
    }
}
