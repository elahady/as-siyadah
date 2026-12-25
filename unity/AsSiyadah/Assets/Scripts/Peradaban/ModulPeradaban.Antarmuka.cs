using System.Collections.Generic;
using System.Text;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AsSiyadah.Peradaban
{
    /// <summary>Bagian antarmuka pemain: tombol riset dan rudal di balai kota dan landmark, mode penempatan rudal, baris status HUD, akhir pertempuran.</summary>
    public sealed partial class ModulPeradaban
    {
        /// <summary>"" (tidak ada) atau "nuklir" (menentukan titik jatuh rudal). Bangunan khas ditaruh lewat menu bangun markas, bukan di sini.</summary>
        public string ModeTempat
        {
            get => _modeTempat;
            private set
            {
                _modeTempat = value;
                if (_penangkap != null) _penangkap.SetActive(value != "");
            }
        }

        /// <summary>Baris status di kiri atas: jumlah bangunan khas, riset berjalan, status rudal (GameObject bernama "BarisStatus"; HUD menatanya ulang berdasarkan nama).</summary>
        public Text BarisStatus => _label;
        /// <summary>Peringatan rudal di tengah atas (GameObject bernama "PeringatanNuklir").</summary>
        public Text PeringatanNuklir => _peringatan;

        private string _modeTempat = "";
        private Text _label;
        private Text _peringatan;
        private GameObject _penangkap;
        private float _sisaHud;
        private readonly StringBuilder _teks = new StringBuilder(160);

        // ------------------------------------------------------------------ HUD

        private void BuatHud()
        {
            _label = UiBantu.Label(Ui, "BarisStatus", 18);
            UiBantu.Jangkar(_label.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -66), new Vector2(1400, 30));
            _peringatan = UiBantu.Label(Ui, "PeringatanNuklir", 28);
            _peringatan.color = new Color(1f, 0.25f, 0.2f);
            _peringatan.alignment = TextAnchor.UpperCenter;
            UiBantu.Jangkar(_peringatan.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -120), new Vector2(1000, 40));

            // Penangkap klik penuh layar di belakang HUD, hanya aktif selama mode penempatan: klik di dunia jadi milik modul ini
            // dan tidak ikut memilih atau memerintah unit (padanan set_input_as_handled).
            var go = new GameObject("PenangkapTempat", typeof(RectTransform));
            go.transform.SetParent(Ui, false);
            go.transform.SetAsFirstSibling();
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var gambar = go.AddComponent<Image>();
            gambar.color = new Color(0f, 0f, 0f, 1f / 255f);
            gambar.raycastTarget = true;
            gambar.canvasRenderer.cullTransparentMesh = false;
            go.AddComponent<PenangkapKlik>().Pemilik = this;
            _penangkap = go;
            go.SetActive(false);
        }

        private sealed class PenangkapKlik : MonoBehaviour, IPointerDownHandler
        {
            public ModulPeradaban Pemilik;

            public void OnPointerDown(PointerEventData e)
            {
                if (Pemilik == null || Pemilik.ModeTempat == "") return;
                if (e.button == PointerEventData.InputButton.Right) { Pemilik.BatalkanTempat(); return; }
                if (e.button != PointerEventData.InputButton.Left) return;
                var kamera = Pemilik.Dunia.Kamera;
                if (kamera == null) return;
                var titik = kamera.TitikTanah(e.position);
                if (titik != null) Pemilik.Tempatkan(titik.Value);
            }
        }

        private void Update()
        {
            if (Dunia == null || _label == null) return;
            if (_modeTempat != "")
            {
                var papan = Keyboard.current;
                if (papan != null && papan.escapeKey.wasPressedThisFrame) BatalkanTempat();
            }
            _sisaHud -= Time.unscaledDeltaTime;
            if (_sisaHud > 0f) return;
            _sisaHud = 0.1f;
            SegarkanHud();
        }

        /// <summary>Perbarui baris status dan peringatan nuklir sekarang (biasanya otomatis 10 kali per detik).</summary>
        public void SegarkanHud()
        {
            if (Dunia == null || _label == null) return;
            var t = Dunia.Pemain;
            var s = _teks;
            s.Clear();
            s.Append("Bangunan khas ").Append(JumlahLandmarkJadi(t)).Append('/').Append(Data.DaftarLandmark.Count);
            if (_risetJalan.TryGetValue(t.Id, out var r))
            {
                var d = Data.Riset[r.Nama];
                s.Append("   Riset ").Append(d.Nama).Append(' ').Append((int)(100f * (1f - r.Sisa / d.Waktu))).Append('%');
            }
            if (t.Teknologi.Contains("nuklir"))
            {
                float jeda = JedaNuklir(t);
                s.Append("   Nuklir: ");
                if (jeda <= 0f) s.Append("siap");
                else s.Append(Mathf.CeilToInt(jeda)).Append(" detik");
            }
            if (_modeTempat != "") s.Append("   [Klik kiri: tentukan tempat, klik kanan atau Esc: batal]");
            _label.text = s.ToString();

            float sisa = float.PositiveInfinity;
            foreach (var rudal in _rudal) sisa = Mathf.Min(sisa, rudal.Sisa);
            _peringatan.text = float.IsPositiveInfinity(sisa) ? "" : "RUDAL NUKLIR JATUH DALAM " + Mathf.CeilToInt(sisa) + " DETIK";
        }

        // ------------------------------------------------------------------ tombol dan penempatan

        /// <summary>Penyedia tombol bawah layar (padanan _aksi): riset dan rudal untuk satu balai kota atau landmark milik pemain yang terpilih.</summary>
        public void IsiAksi(IReadOnlyList<Entitas> terpilih, List<Aksi> hasil)
        {
            if (terpilih.Count != 1 || !(terpilih[0] is Bangunan b) || Dunia.Berakhir) return;
            var t = Dunia.Pemain;
            if (b.Tim != t || !b.Selesai() || !TempatBisaRiset(b)) return;

            foreach (var kv in Data.Riset)
            {
                string nama = kv.Key;
                var d = kv.Value;
                if (t.Teknologi.Contains(nama) || SedangMeriset(t) == nama) continue;
                var biaya = BiayaRiset(t, nama);
                hasil.Add(new Aksi("Riset:\n" + d.Nama, () => Riset(t, nama), BisaRiset(t, nama) && t.BisaBayar(biaya),
                    d.Nama + "\n" + TeksHadiah(d.Bonus, d.Hasil) + "\nBiaya: " + TeksBiaya(biaya) + ", " + (int)d.Waktu + " detik"));
            }
            if (t.Teknologi.Contains("nuklir"))
            {
                float jeda = JedaNuklir(t);
                hasil.Add(new Aksi(jeda <= 0f ? "Rudal Nuklir" : "Nuklir " + Mathf.CeilToInt(jeda) + " dtk", () => ModeTempat = "nuklir", BisaNuklir(t),
                    "Biaya: " + TeksBiaya(Data.Nuklir.Biaya) + ". Melukai kawan dan lawan di daerah ledakan."));
            }
        }

        public void BatalkanTempat() => ModeTempat = "";

        /// <summary>Klik kiri di mode penempatan: luncurkan rudal di titik itu.</summary>
        public void Tempatkan(Vector3 titik)
        {
            if (_modeTempat == "") return;
            if (_modeTempat == "nuklir")
            {
                LuncurkanNuklir(Dunia.Pemain, titik);
                ModeTempat = "";
            }
        }

        /// <summary>Padanan _teks_biaya: "100 pangan, 50 kayu".</summary>
        public static string TeksBiaya(IReadOnlyDictionary<string, int> biaya)
        {
            var bagian = new List<string>();
            foreach (var kv in biaya) bagian.Add(kv.Value + " " + kv.Key);
            return string.Join(", ", bagian);
        }

        /// <summary>Padanan _teks_hadiah: "Manfaat: laju kumpul +15%, menghasilkan uranium."</summary>
        public static string TeksHadiah(IReadOnlyDictionary<string, float> bonus, IReadOnlyDictionary<string, float> hasil)
        {
            var bagian = new List<string>();
            foreach (var kv in bonus) bagian.Add(ProgresKampanye.NamaPengubah(kv.Key) + " " + ProgresKampanye.Persen(kv.Value));
            foreach (var kv in hasil) bagian.Add("menghasilkan " + kv.Key);
            return "Manfaat: " + string.Join(", ", bagian) + ".";
        }

        // ------------------------------------------------------------------ akhir pertempuran

        /// <summary>
        /// Menang: daerah jadi milik pemain dan disimpan. Menang atau kalah, bisa kembali ke peta lewat tombol
        /// "Kembali ke peta" (tetap bisa diklik walau permainan dijeda: uGUI memakai waktu tak berskala).
        /// </summary>
        private void SelesaiPertempuran(bool pemainMenang)
        {
            ModeTempat = "";
            foreach (var r in _rudal)   // rudal yang masih di udara dibatalkan
                if (r.Tanda != null) Destroy(r.Tanda);
            _rudal.Clear();
            // Medan Jatim: tidak ada layar kampanye. Merebut daerah diurus Wilayah (paket kepemilikan), dan akhir permainan
            // ditangani Tempur.TampilkanAkhir; tak ada "Kembali ke peta".
            if (Dunia.Medan) return;
            if (pemainMenang)
            {
                ProgresKampanye.Rebut(Sesi.DaerahLawan);
                Dunia.KirimPesan(Data.Daerah[Sesi.DaerahLawan].Nama + " kini milikmu!");
            }
            var tombol = BuatTombolKembali();
            tombol.onClick.AddListener(Sesi.KeKampanye);
        }

        private Button BuatTombolKembali()
        {
            var go = new GameObject("TombolKembaliKePeta", typeof(RectTransform));
            go.transform.SetParent(Ui, false);
            UiBantu.Jangkar((RectTransform)go.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -160), new Vector2(240, 56));
            var gambar = go.AddComponent<Image>();
            gambar.color = new Color(0.18f, 0.3f, 0.22f, 0.95f);
            var b = go.AddComponent<Button>();
            b.targetGraphic = gambar;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            var teks = UiBantu.Label((RectTransform)go.transform, "Teks", 24);
            teks.text = "Kembali ke peta";
            teks.alignment = TextAnchor.MiddleCenter;
            teks.rectTransform.anchorMin = Vector2.zero;
            teks.rectTransform.anchorMax = Vector2.one;
            teks.rectTransform.offsetMin = Vector2.zero;
            teks.rectTransform.offsetMax = Vector2.zero;
            return b;
        }
    }
}
