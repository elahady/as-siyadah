using System.Collections.Generic;
using AsSiyadah.Inti;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace AsSiyadah.Markas
{
    // Mode menaruh bangunan: pratinjau hijau/merah, klik kiri taruh, klik kanan/Esc batal (padanan "Mode menaruh bangunan" di markas.gd).
    //
    // Di Godot modul menerima input lebih dulu daripada Pilihan (_unhandled_input + set_input_as_handled). Di Unity Pilihan
    // membaca mouse sendiri (polling di Update) dan tidak punya pintu masuk untuk itu, jadi selama mode aktif komponen
    // Pilihan dinonaktifkan (pilihan unit tetap utuh), lalu dinyalakan lagi SATU bingkai setelah mode berakhir supaya klik yang
    // baru dipakai menaruh/membatalkan tidak ikut dibaca sebagai klik pemilihan atau perintah jalan.
    public sealed partial class Markas
    {
        private static readonly Color Hijau = new Color(0.2f, 1f, 0.3f, 0.4f);
        private static readonly Color Merah = new Color(1f, 0.2f, 0.15f, 0.4f);

        private string _mode = "";
        private Vector3? _awalTembok;
        private Vector2 _tetikus;
        private Transform _pratinjau;
        private Material _bahanPratinjau;
        private readonly List<MeshRenderer> _kotak = new List<MeshRenderer>();
        private readonly List<Vector3> _daftarPratinjau = new List<Vector3>();
        private readonly List<Unit> _warga = new List<Unit>();
        private readonly Dictionary<string, int> _biayaPratinjau = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _sisa = new Dictionary<string, int>();
        private int _nyalakanPilihanPada;

        /// <summary>false = abaikan mouse fisik (uji yang mengarahkan pratinjau lewat <see cref="ArahkanTetikus"/> dan <see cref="KlikTaruh"/>).</summary>
        public bool PakaiTetikusFisik = true;

        /// <summary>Jenis bangunan yang sedang ditaruh ("" = tidak sedang menaruh).</summary>
        public string ModeTaruh => _mode;

        /// <summary>Titik awal tembok yang sedang ditarik (null bila belum menekan).</summary>
        public Vector3? AwalTembok => _awalTembok;

        private void PasangTaruh()
        {
            _pratinjau = new GameObject("Pratinjau").transform;
            _pratinjau.SetParent(transform, false);
        }

        private void BersihkanTaruh()
        {
            NyalakanPilihan();
            if (_bahanPratinjau != null) Destroy(_bahanPratinjau);
        }

        // ------------------------------------------------------------------ mode

        public void MulaiTaruh(string jenis)
        {
            _mode = jenis;
            _awalTembok = null;
            if (PakaiTetikusFisik && Mouse.current != null) _tetikus = Mouse.current.position.ReadValue();
            _nyalakanPilihanPada = 0;
            if (Dunia.Pilihan != null) Dunia.Pilihan.enabled = false;
            SegarkanPratinjau();
        }

        public void BatalTaruh()
        {
            _mode = "";
            _awalTembok = null;
            _nyalakanPilihanPada = Time.frameCount + 1;
            SegarkanPratinjau();
        }

        private void NyalakanPilihan()
        {
            _nyalakanPilihanPada = 0;
            if (Dunia != null && Dunia.Pilihan != null) Dunia.Pilihan.enabled = true;
        }

        /// <summary>Titik layar (piksel Unity) yang dipakai pratinjau; Update mengisinya dari mouse.</summary>
        public void ArahkanTetikus(Vector2 layar) => _tetikus = layar;

        private List<Unit> WargaTerpilih()
        {
            _warga.Clear();
            var pemain = Dunia.Pemain;
            foreach (var u in Dunia.DaftarUnit)
                if (u.Hidup && u.Terpilih && u.Jenis == "warga" && u.Tim == pemain) _warga.Add(u);
            return _warga;
        }

        /// <summary>
        /// Satu klik kiri pada titik tanah. <paramref name="ditekan"/> true = tombol turun, false = naik (hanya tembok memakai naik);
        /// <paramref name="lagi"/> = Shift (tetap di mode setelah menaruh).
        /// </summary>
        public void KlikTaruh(Vector3 titik, bool ditekan, bool lagi)
        {
            if (_mode == "") return;
            var pemain = Dunia.Pemain;
            if (_mode == "tembok")
            {
                if (ditekan) _awalTembok = titik;
                else if (_awalTembok != null)
                {
                    if (DirikanTembok(pemain, _awalTembok.Value, titik, WargaTerpilih()).Count == 0)
                        Dunia.KirimPesan("Tembok tidak bisa didirikan di situ");
                    _awalTembok = null;
                    if (!lagi) BatalTaruh();
                }
            }
            else if (ditekan)
            {
                if (Dirikan(pemain, _mode, titik, WargaTerpilih()) == null)
                    Dunia.KirimPesan(AlasanGagal(pemain, _mode, titik));
                else if (!lagi) BatalTaruh();
            }
        }

        /// <summary>Pesan untuk pemain bila taruh gagal: aturan bangun, tempat terhalang, atau bahan kurang.</summary>
        private string AlasanGagal(Tim pemilik, string jenis, Vector3 titik)
        {
            string aturan = AturanBangun.Alasan(Dunia, pemilik, jenis);
            if (aturan != "") return aturan;
            if (TempatBoleh(pemilik, jenis, titik)) return "Bahan tidak cukup";
            return DiLuarDaerahMilik(pemilik, jenis, titik) ? "Hanya boleh membangun di daerah milikmu" : "Tempat terhalang";
        }

        /// <summary>Medan Jatim: alas bangunan jatuh di luar daerah milik tim (untuk pesan gagal taruh).</summary>
        private bool DiLuarDaerahMilik(Tim pemilik, string jenis, Vector3 titik)
        {
            if (!Dunia.Medan || Dunia.Wilayah == null) return false;
            float ukuran = Data.Bangunan[jenis].Ukuran;
            var p = Tempel(jenis, titik);
            return !Dunia.Wilayah.BolehBangunAlas(pemilik, new Rect(p.x - ukuran * 0.5f, p.z - ukuran * 0.5f, ukuran, ukuran));
        }

        private Vector3? TitikTanahDari(Vector2 layar)
        {
            if (Dunia.Kamera == null || Dunia.Kamera.Kamera == null) return null;
            return Dunia.Kamera.TitikTanah(layar);
        }

        // ------------------------------------------------------------------ input

        private void Update()
        {
            if (_nyalakanPilihanPada > 0 && Time.frameCount >= _nyalakanPilihanPada) NyalakanPilihan();
            if (_mode == "" || Dunia == null) return;
            if (WargaTerpilih().Count == 0)
            {
                BatalTaruh();
                return;
            }
            var papan = Keyboard.current;
            var tetikus = PakaiTetikusFisik ? Mouse.current : null;
            if (papan != null && PakaiTetikusFisik && papan.escapeKey.wasPressedThisFrame)
            {
                BatalTaruh();
                return;
            }
            if (tetikus != null)
            {
                _tetikus = tetikus.position.ReadValue();
                bool diUi = UiBantu.PenunjukDiAtasUi();
                if (tetikus.rightButton.wasPressedThisFrame && !diUi)
                {
                    BatalTaruh();
                    return;
                }
                bool shift = papan != null && papan.shiftKey.isPressed;
                if (tetikus.leftButton.wasPressedThisFrame && !diUi)
                {
                    var titik = TitikTanahDari(_tetikus);
                    if (titik != null) KlikTaruh(titik.Value, true, shift);
                }
                else if (tetikus.leftButton.wasReleasedThisFrame)
                {
                    var titik = TitikTanahDari(_tetikus);
                    if (titik != null) KlikTaruh(titik.Value, false, shift);
                }
            }
            if (_mode != "") SegarkanPratinjau();
        }

        // ------------------------------------------------------------------ pratinjau

        private Material BahanPratinjau()
        {
            if (_bahanPratinjau != null) return _bahanPratinjau;
            var m = new Material(Primitif.BahanTanpaCahaya.shader) { name = "AsSiyadah_Pratinjau" };
            // Mode transparan URP Unlit.
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_SrcBlendAlpha")) m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (m.HasProperty("_DstBlendAlpha")) m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)RenderQueue.Transparent;
            _bahanPratinjau = m;
            return m;
        }

        private MeshRenderer BuatKotak()
        {
            var go = new GameObject("Kotak");
            go.transform.SetParent(_pratinjau, false);
            go.AddComponent<MeshFilter>().sharedMesh = Primitif.Kubus;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = BahanPratinjau();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mr;
        }

        /// <summary>Jumlah kotak pratinjau yang sedang tampil (untuk uji).</summary>
        public int JumlahKotakTampil
        {
            get
            {
                int n = 0;
                foreach (var k in _kotak) if (k != null && k.gameObject.activeSelf) n++;
                return n;
            }
        }

        /// <summary>Warna kotak pratinjau ke-i: true bila hijau (bisa ditaruh).</summary>
        public bool KotakHijau(int indeks) => _hijau.Count > indeks && _hijau[indeks];

        private readonly List<bool> _hijau = new List<bool>();

        /// <summary>Kotak bayangan di bawah tetikus: hijau bila bisa ditaruh, merah bila tidak.</summary>
        private void SegarkanPratinjau()
        {
            _daftarPratinjau.Clear();
            if (_mode != "")
            {
                var titik = TitikTanahDari(_tetikus);
                if (titik != null)
                {
                    if (_mode == "tembok" && _awalTembok != null)
                        _daftarPratinjau.AddRange(PetakTembok(_awalTembok.Value, titik.Value));
                    else
                        _daftarPratinjau.Add(Tempel(_mode, titik.Value));
                }
            }
            while (_kotak.Count < _daftarPratinjau.Count) _kotak.Add(BuatKotak());
            _hijau.Clear();
            if (_mode != "")
            {
                _sisa.Clear();
                foreach (var kv in Dunia.Pemain.Stok) _sisa[kv.Key] = kv.Value;
                IsiBiayaBangunan(Dunia.Pemain, _mode, _biayaPratinjau);
            }
            for (int i = 0; i < _kotak.Count; i++)
            {
                var kotak = _kotak[i];
                bool tampil = i < _daftarPratinjau.Count;
                if (kotak.gameObject.activeSelf != tampil) kotak.gameObject.SetActive(tampil);
                if (!tampil) continue;
                float ukuran = Data.Bangunan[_mode].Ukuran;
                kotak.transform.localScale = new Vector3(ukuran, 2f, ukuran);
                kotak.transform.position = _daftarPratinjau[i] + new Vector3(0f, 1f, 0f);
                bool boleh = AturanBangun.Boleh(Dunia, Dunia.Pemain, _mode) && TempatBoleh(Dunia.Pemain, _mode, _daftarPratinjau[i]);
                if (boleh)
                {
                    foreach (var kv in _biayaPratinjau)
                        if (_sisa[kv.Key] < kv.Value) { boleh = false; break; }
                    if (boleh)
                        foreach (var kv in _biayaPratinjau) _sisa[kv.Key] -= kv.Value;
                }
                _hijau.Add(boleh);
                Primitif.Warnai(kotak, boleh ? Hijau : Merah);
            }
        }
    }
}
