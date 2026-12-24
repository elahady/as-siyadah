using System.Collections;
using System.Collections.Generic;
using AsSiyadah.Inti;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace AsSiyadah.Tests
{
    /// <summary>
    /// Padanan uji/uji_tahap1.gd: 20 unit berjalan ke seberang tembok, ke tengah hutan, lalu ke dalam batu.
    /// Memeriksa: navmesh siap, semua berhenti, tidak menembus rintangan, tiap unit tiba di slotnya,
    /// jarak terjauh dari tujuan (batas 5/10/8 m seperti Godot), dan tidak bertumpuk (jarak terdekat > 0,5 m).
    /// Seperti catatan Godot, penghindaran tidak selalu sama hasilnya: ulangi beberapa kali bila mengubah gerak.
    /// </summary>
    public class UjiTahap1
    {
        private PermainanUji _p;

        [TearDown]
        public void Bersihkan() => _p?.Selesai();

        [UnityTest, Timeout(900000)]
        public IEnumerator DuaPuluhUnitBerjalanMenghindariRintangan()
        {
            _p = PermainanUji.Mulai(modeUji: true);
            yield return null;
            Assert.IsTrue(_p.Peta.Siap, "navmesh siap");
            var pilihan = _p.Pilihan;
            foreach (var u in pilihan.UnitSemua) u.Terpilih = true;
            Assert.AreEqual(20, pilihan.Terpilih().Count, "20 unit terpilih");

            // Ke seberang tembok, lalu ke tengah hutan, lalu ke dalam batu.
            yield return UjiJalan(new Vector3(0, 0, -16), "seberang tembok", 5f);
            yield return UjiJalan(new Vector3(30, 0, 18), "tengah hutan", 10f);
            yield return UjiJalan(new Vector3(-13, 0, -2.5f), "di dalam batu", 8f);
        }

        private string Rinci()
        {
            var sb = new System.Text.StringBuilder();
            foreach (var u in _p.Dunia.DaftarUnit)
            {
                if (!u.Berjalan) continue;
                var pos = u.transform.position;
                var t = u.Tujuan();
                sb.Append($"[({pos.x:F1},{pos.z:F1}) -> ({t.x:F1},{t.z:F1}) sisa {Geo.JarakDatar(pos, t):F1}] ");
            }
            return sb.ToString();
        }

        private IEnumerator UjiJalan(Vector3 titik, string nama, float toleransi)
        {
            var peta = _p.Peta;
            var pilihan = _p.Pilihan;
            pilihan.PerintahKelompok(titik);
            int menembus = 0;
            int frame = 0;
            int tenang = 0; // bingkai berturut-turut tanpa unit berjalan
            var terakhirJalan = new Dictionary<Unit, int>();
            const int Batas = 60 * 30;
            while (frame < Batas)
            {
                yield return null;
                frame++;
                int bergerak = 0;
                foreach (var u in _p.Dunia.DaftarUnit)
                {
                    if (u.Berjalan) { bergerak++; terakhirJalan[u] = frame; }
                    var p = new Vector2(u.transform.position.x, u.transform.position.z);
                    foreach (var r in peta.Rintangan)
                        if (r.Contains(p)) menembus++;
                }
                tenang = bergerak == 0 ? tenang + 1 : 0;
                if (tenang >= 180) break;
            }
            if (frame >= Batas)
            {
                var sb3 = new System.Text.StringBuilder();
                foreach (var kv in terakhirJalan)
                    if (kv.Value > frame - 400)
                        sb3.Append($"[({kv.Key.transform.position.x:F1},{kv.Key.transform.position.z:F1}) -> ({kv.Key.Tujuan().x:F1},{kv.Key.Tujuan().z:F1}) terakhir berjalan {frame - kv.Value} bingkai lalu] ");
                Assert.Fail($"{nama}: tidak semua berhenti dalam 30 detik. Berjalan sekarang: {Rinci()} Baru-baru ini berjalan: {sb3}");
            }
            Assert.Less(frame, Batas, $"{nama}: semua berhenti ({(frame - tenang) / 60f:F1} detik)");
            {
                var sb2 = new System.Text.StringBuilder();
                var tj = peta.TitikJalan(titik);
                foreach (var u in _p.Dunia.DaftarUnit)
                {
                    var pos = u.transform.position; var t = u.Tujuan();
                    sb2.Append($"({pos.x:F1},{pos.z:F1})>({t.x:F1},{t.z:F1}) d_tujuan={Geo.JarakDatar(pos, t):F1} d_titik={Geo.JarakDatar(pos, tj):F1}; ");
                }
                Debug.Log($"[uji] {nama}: titikJalan=({tj.x:F1},{tj.z:F1}) berhenti {(frame - tenang) / 60f:F1}s :: {sb2}");
            }
            Assert.AreEqual(0, menembus, $"{nama}: tidak menembus rintangan ({menembus} kali)");

            int jauhDariSlot = 0;
            foreach (var u in _p.Dunia.DaftarUnit)
            {
                var s = u.Tujuan() - u.transform.position;
                if (new Vector2(s.x, s.z).magnitude > 2.5f) jauhDariSlot++;
            }
            Assert.AreEqual(0, jauhDariSlot, $"{nama}: tiap unit tiba di tempatnya ({jauhDariSlot} tertinggal)");

            float terjauh = 0f, terdekatAntar = float.PositiveInfinity;
            var tujuanJalan = peta.TitikJalan(titik);
            var daftar = new List<Unit>(_p.Dunia.DaftarUnit);
            foreach (var u in daftar)
            {
                terjauh = Mathf.Max(terjauh, Vector3.Distance(u.transform.position, tujuanJalan));
                foreach (var v in daftar)
                    if (u != v) terdekatAntar = Mathf.Min(terdekatAntar, Vector3.Distance(u.transform.position, v.transform.position));
            }
            Assert.LessOrEqual(terjauh, toleransi, $"{nama}: unit terjauh {terjauh:F1} m dari tujuan");
            Assert.Greater(terdekatAntar, 0.5f, $"{nama}: tidak bertumpuk (jarak terdekat {terdekatAntar:F2} m)");
            Debug.Log($"[uji] {nama}: berhenti dalam {(frame - tenang) / 60f:F1} detik, terjauh {terjauh:F1} m, terdekat antar {terdekatAntar:F2} m");
        }
    }
}
