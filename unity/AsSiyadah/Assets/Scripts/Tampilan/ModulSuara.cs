using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Suara;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Modul suara (urutan 70, padanan skrip/modul/suara.gd): menyambungkan peristiwa tampilan, pesan dunia, akhir permainan,
    /// klik tombol, pilihan unit, dan perintah klik kanan ke <see cref="PenghubungSuara"/> dan <see cref="PemutarSuara"/>.
    /// Sintesis, kolam bunyi 3D, musik, dan tombol M ada di <see cref="PemutarSuara"/> (lihat docs/status-unity/suara.md).
    /// </summary>
    [UrutanModul(70, Nama = "suara")]
    public sealed class ModulSuara : Modul
    {
        public const float SelangPilih = 0.1f;
        public const float SelangTombol = 0.25f;

        public PemutarSuara Pemutar { get; private set; }
        public PenghubungSuara Penghubung { get; private set; }

        /// <summary>Jumlah tombol uGUI yang sudah tersambung ke bunyi klik (untuk uji).</summary>
        public int JumlahTombolTersambung => _tombolTersambung.Count;

        private ModulTampilan _tampilan;
        private readonly HashSet<int> _tombolTersambung = new HashSet<int>();
        private readonly List<Button> _tombol = new List<Button>();
        private float _waktuPilih;
        private float _waktuTombol;

        public override void Pasang()
        {
            var go = new GameObject("Pemutar");
            go.transform.SetParent(transform, false);
            Pemutar = go.AddComponent<PemutarSuara>();
            var kamera = Dunia.Kamera;
            if (kamera != null && kamera.Kamera != null) Pemutar.Pendengar = kamera.Kamera.transform;
            Penghubung = new PenghubungSuara(Pemutar);

            _tampilan = Dunia.AmbilModul("tampilan") as ModulTampilan;
            if (_tampilan != null) _tampilan.Peristiwa += Penghubung.Peristiwa;
            Dunia.Pesan += Penghubung.Pesan;
            Dunia.Selesai += Penghubung.Selesai;
            // Tombol M (di dalam pemutar) mengabarkan "Musik nyala/mati" lewat pesan dunia, seperti Godot.
            Pemutar.PesanStatus += Dunia.KirimPesan;
            SambungTombol();
        }

        private void OnDestroy()
        {
            if (Penghubung == null) return;
            if (_tampilan != null) _tampilan.Peristiwa -= Penghubung.Peristiwa;
            if (Dunia != null)
            {
                Dunia.Pesan -= Penghubung.Pesan;
                Dunia.Selesai -= Penghubung.Selesai;
            }
            if (Pemutar != null && Dunia != null) Pemutar.PesanStatus -= Dunia.KirimPesan;
        }

        /// <summary>Tombol uGUI di bawah Ui yang belum tersambung diberi bunyi klik (padanan node_added + BaseButton.pressed).</summary>
        private void SambungTombol()
        {
            Ui.GetComponentsInChildren(true, _tombol);
            for (int i = 0; i < _tombol.Count; i++)
            {
                var t = _tombol[i];
                if (t == null || !_tombolTersambung.Add(t.GetHashCode())) continue;
                t.onClick.AddListener(Penghubung.TombolDitekan);
            }
        }

        private void Update()
        {
            if (Penghubung == null) return;
            float delta = Time.unscaledDeltaTime;
            _waktuTombol -= delta;
            if (_waktuTombol <= 0f)
            {
                _waktuTombol = SelangTombol;
                SambungTombol();
            }
            _waktuPilih -= delta;
            if (_waktuPilih <= 0f)
            {
                _waktuPilih = SelangPilih;
                var pilihan = Dunia.Pilihan;
                if (pilihan != null) Penghubung.JumlahTerpilih(pilihan.EntitasTerpilih().Count);
            }
            var tetikus = Mouse.current;
            if (tetikus != null && tetikus.rightButton.wasPressedThisFrame && !UiBantu.PenunjukDiAtasUi())
            {
                var pilihan = Dunia.Pilihan;
                if (pilihan != null && pilihan.Terpilih().Count > 0) Penghubung.PerintahDiberikan();
            }
        }
    }
}
