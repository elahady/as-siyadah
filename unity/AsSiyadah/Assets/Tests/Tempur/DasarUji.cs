using System;
using System.Collections;
using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Kontrak;
using NUnit.Framework;
using UnityEngine;
using TempurModul = AsSiyadah.Tempur.Tempur;
using LawanModul = AsSiyadah.Lawan.Lawan;

namespace AsSiyadah.Tests
{
    /// <summary>
    /// Harna pertempuran untuk uji tempur dan lawan. Berbeda dari <see cref="PermainanUji"/> hanya pada satu hal:
    /// keadaan Sesi (daerah lawan, daerah dikuasai) bisa diatur SEBELUM dunia dibangun, karena modul lawan membacanya saat dipasang.
    /// Waktu tetap: Time.captureFramerate = 60 (tiap bingkai = 1/60 detik permainan), seperti godot --fixed-fps 60.
    /// </summary>
    public sealed class HarnaPertempuran
    {
        public Utama Utama;
        public Dunia Dunia => Utama.Dunia;
        private float _captureLama;
        private float _fixedLama;

        /// <param name="modeUji">true: 20 prajurit tanpa modul; false: pertempuran penuh dengan semua modul yang ditemukan.</param>
        public static HarnaPertempuran Mulai(bool modeUji, string daerahLawan = "tuban", string[] dikuasai = null, ModeMedan mode = ModeMedan.Arena)
        {
            Sesi.Setel();
            Sesi.ModeUji = modeUji;
            Sesi.DaerahLawan = daerahLawan;
            Sesi.Mode = mode;
            if (dikuasai != null) Sesi.Dikuasai = new List<string>(dikuasai);
            var h = new HarnaPertempuran { _captureLama = Time.captureFramerate, _fixedLama = Time.fixedDeltaTime };
            Time.captureFramerate = 60;
            UnityEngine.Random.InitState(12345);
            var go = new GameObject("UtamaUji");
            h.Utama = go.AddComponent<Utama>();
            h.Utama.Kamera.GeserTepi = false;
            return h;
        }

        public void Selesai()
        {
            if (Utama != null) UnityEngine.Object.Destroy(Utama.gameObject);
            Time.captureFramerate = (int)_captureLama;
            Time.fixedDeltaTime = _fixedLama;
            Sesi.Setel();
        }

        /// <summary>
        /// Isi pertempuran dengan HANYA modul bernama <paramref name="nama"/> (bukan semua modul yang ditemukan): balai kota,
        /// lima warga tiap pihak (seperti Utama.Mulai), lalu modul yang diminta. Harna harus dibuat dengan modeUji: true
        /// (20 prajurit bawaan dibuang dulu). Dipakai uji jalur cadangan lawan dan uji dengan modul tiruan, yang tidak boleh
        /// tercampur modul asli (ekonomi, markas, peradaban) yang kini ada di rakitan.
        /// </summary>
        public IEnumerator IsiPertempuran(params string[] nama)
        {
            yield return null;
            foreach (var u in Dunia.DaftarUnit) u.Kena(99999f);
            yield return null;
            Dunia.BuatBangunan("balai_kota", Dunia.Pemain, new Vector3(0, 0, 36));
            Dunia.BuatBangunan("balai_kota", Dunia.Musuh, new Vector3(0, 0, -38));
            Dunia.Peta.PanggangSekarang();
            for (int i = 0; i < 5; i++)
            {
                Dunia.BuatUnit("warga", Dunia.Pemain, new Vector3(i * 1.6f - 3.2f, 0, 30));
                Dunia.BuatUnit("warga", Dunia.Musuh, new Vector3(i * 1.6f - 3.2f, 0, -32));
            }
            PenemuModul.PasangSemua(Dunia, Utama.UiAkar, Utama.transform, t => Array.IndexOf(nama, t.Nama) >= 0);
        }

        /// <summary>Pasang modul tiruan (bertanda Eksplisit) menurut nama.</summary>
        /// <summary>
        /// Seperti <see cref="PasangTiruan(string)"/> tetapi hanya tipe <typeparamref name="T"/>: ada beberapa tiruan bernama sama
        /// (Tempur dan Peradaban), dan urutan antar-tipe sama-nama tidak tentu (Sort tak stabil), jadi pemanggil yang mengubah tipe wajib memakai ini.
        /// </summary>
        public T PasangTiruan<T>(string nama) where T : Modul
        {
            var hasil = PenemuModul.PasangSemua(Dunia, Utama.UiAkar, Utama.transform, t => t.Eksplisit && t.Nama == nama && t.Tipe == typeof(T), termasukEksplisit: true);
            return hasil.Count > 0 ? (T)hasil[hasil.Count - 1] : null;
        }

        public Modul PasangTiruan(string nama)
        {
            var hasil = PenemuModul.PasangSemua(Dunia, Utama.UiAkar, Utama.transform, t => t.Eksplisit && t.Nama == nama, termasukEksplisit: true);
            return hasil.Count > 0 ? hasil[hasil.Count - 1] : null;
        }
    }

    /// <summary>Tugas yang tak pernah selesai (warga yang sedang "sibuk" menurut modul ekonomi tiruan).</summary>
    public sealed class TugasSibuk : Tugas
    {
        public override bool Jalankan(Unit unit, float delta) => true;
    }

    /// <summary>Dasar uji tempur: dunia uji kosong (tanpa 20 prajurit), dua balai kota jauh di sudut, modul tempur terpasang.</summary>
    public abstract class DasarUjiTempur
    {
        protected HarnaPertempuran H;
        protected Dunia Dunia;
        protected TempurModul Tempur;
        protected Bangunan BalaiPemain;
        protected Bangunan BalaiMusuh;

        [TearDown]
        public void Bersihkan() => H?.Selesai();

        protected IEnumerator Siapkan()
        {
            H = HarnaPertempuran.Mulai(modeUji: true);
            yield return null;
            Dunia = H.Dunia;
            HapusUnit();
            BalaiPemain = Dunia.BuatBangunan("balai_kota", Dunia.Pemain, new Vector3(-40, 0, 40));
            BalaiMusuh = Dunia.BuatBangunan("balai_kota", Dunia.Musuh, new Vector3(40, 0, -40));
            Dunia.Peta.PanggangSekarang();
            var modul = PenemuModul.PasangSemua(Dunia, H.Utama.UiAkar, H.Utama.transform, t => t.Nama == "tempur");
            Assert.AreEqual(1, modul.Count, "modul tempur ditemukan lewat refleksi");
            Tempur = (TempurModul)modul[0];
            yield return Tunggu(1f);
        }

        protected void HapusUnit()
        {
            foreach (var u in Dunia.DaftarUnit) u.Kena(99999f);
        }

        protected static IEnumerator Tunggu(float detik)
        {
            int n = Mathf.RoundToInt(detik * 60f);
            for (int i = 0; i < n; i++) yield return null;
        }

        protected static IEnumerator TungguSampai(Func<bool> syarat, float batas)
        {
            int n = Mathf.RoundToInt(batas * 60f);
            for (int i = 0; i < n; i++)
            {
                if (syarat()) yield break;
                yield return null;
            }
        }

        protected static List<Unit> Kel(params Unit[] unit) => new List<Unit>(unit);
    }
}
