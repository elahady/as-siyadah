using System.Collections.Generic;
using System.Text;
using AsSiyadah.Inti;
using AsSiyadah.Kampanye;
using UnityEngine;

namespace AsSiyadah.Markas
{
    // Perintah klik kanan dan tombol bawah (padanan bagian "Perintah klik kanan dan tombol" di markas.gd).
    public sealed partial class Markas
    {
        private readonly List<Unit> _diTembok = new List<Unit>();
        private readonly StringBuilder _teks = new StringBuilder();

        /// <summary>Klik kanan di bangunan sendiri: warga membangun/memperbaiki, penembak naik tembok.</summary>
        private bool Perintah(IReadOnlyList<Unit> terpilih, Vector3 titik)
        {
            Bangunan sasaran = null;
            var xz = new Vector2(titik.x, titik.z);
            var pemain = Dunia.Pemain;
            foreach (var b in Dunia.DaftarBangunan)
                if (b.Tim == pemain && b.Alas().Contains(xz)) sasaran = b;
            if (sasaran == null) return false;

            bool bisaNaik = sasaran.Jenis == "tembok" && sasaran.Selesai();
            var lain = new List<Unit>();
            bool ditangani = false;
            foreach (var u in terpilih)
            {
                if (u.Jenis == "warga" && TugasBangun.PerluDikerjakan(sasaran))
                {
                    u.BeriTugas(new TugasBangun(sasaran));
                    ditangani = true;
                    continue;
                }
                if (u.Jenis == "penembak" && bisaNaik)
                {
                    if (u.DiAtas == sasaran)
                    {
                        ditangani = true;
                        continue;
                    }
                    u.BeriTugas(null);
                    var ruas = RuasKosong(u.Tim, titik, 8f);
                    if (ruas != null && Naik(u, ruas))
                    {
                        ditangani = true;
                        continue;
                    }
                }
                lain.Add(u);
            }
            if (ditangani)
            {
                foreach (var u in lain)
                {
                    u.BeriTugas(null);
                    u.PerintahJalan(titik);
                }
            }
            return ditangani;
        }

        private void IsiAksi(IReadOnlyList<Entitas> terpilih, List<Aksi> hasil)
        {
            var pemain = Dunia.Pemain;
            bool adaWarga = false;
            _diTembok.Clear();
            Bangunan bangunan = null;
            foreach (var e in terpilih)
            {
                if (e.Tim != pemain) continue;
                if (e is Bangunan b) bangunan = b;
                else if (e.Jenis == "warga") adaWarga = true;
                else if (e is Unit u && u.DiAtas != null) _diTembok.Add(u);
            }
            if (adaWarga)
            {
                // Bangunan biasa dulu, lalu kelompok "Bangunan khas" (landmark, satu per tim).
                TambahMenuBangun(pemain, hasil, false);
                TambahMenuBangun(pemain, hasil, true);
            }
            if (_diTembok.Count > 0)
            {
                var daftar = new List<Unit>(_diTembok);
                hasil.Add(new Aksi("Turun", () =>
                {
                    foreach (var u in daftar)
                        if (u != null) Turun(u);
                }, true, "Turun dari tembok"));
            }
            if (bangunan != null) IsiAksiBangunan(bangunan, hasil);
        }

        public const string KelompokKhas = "Bangunan khas";

        private void TambahMenuBangun(Tim pemain, List<Aksi> hasil, bool khas)
        {
            foreach (var kv in Data.Bangunan)
            {
                string jenis = kv.Key;
                var d = kv.Value;
                if (d.Landmark != khas) continue;
                var biaya = BiayaBangunan(pemain, jenis);
                string aturan = AturanBangun.Alasan(Dunia, pemain, jenis);
                string info = "Klik kiri: taruh (Shift: taruh lagi). Klik kanan: batal";
                if (jenis == "tembok") info = "Tarik untuk memanjangkan. Klik kanan: batal";
                if (khas) info = d.Nama + ": bangunan khas, satu per tim. " + TeksManfaat(d) + " " + info;
                if (aturan != "") info = aturan;
                var aksi = new Aksi(d.Nama + "\n" + TeksBiaya(biaya), () => MulaiTaruh(jenis),
                    aturan == "" && pemain.BisaBayar(biaya), info);
                if (khas) aksi.Kelompok = KelompokKhas;
                hasil.Add(aksi);
            }
        }

        private static string TeksManfaat(DataBangunan d)
        {
            var bagian = new List<string>();
            foreach (var kv in d.Bonus) bagian.Add(ProgresKampanye.NamaPengubah(kv.Key) + " " + ProgresKampanye.Persen(kv.Value));
            foreach (var kv in d.Hasil) bagian.Add("menghasilkan " + kv.Key);
            return "Manfaat: " + string.Join(", ", bagian) + ".";
        }

        private void IsiAksiBangunan(Bangunan b, List<Aksi> hasil)
        {
            if (!b.Selesai())
            {
                hasil.Add(new Aksi("Dibangun " + (int)(b.Kemajuan * 100f) + "%", null, false,
                    "Pilih warga lalu klik kanan bangunan ini"));
                return;
            }
            var pemilik = b.Tim;
            foreach (var kv in Data.Unit)
            {
                string jenis = kv.Key;
                var d = kv.Value;
                if (d.Asal != b.Jenis) continue;
                var biaya = BiayaLatih(pemilik, jenis);
                string info = "";
                if (pemilik.Pop + PopAntrean(pemilik) + d.Pop > pemilik.PopBatas) info = "Penduduk penuh: dirikan rumah";
                hasil.Add(new Aksi("Latih " + d.Nama + "\n" + TeksBiaya(biaya), () =>
                {
                    if (b != null) Latih(b, jenis);
                }, info == "" && pemilik.BisaBayar(biaya) && Antrean(b).Count < AntreanMaks, info));
            }
            var antre = Antrean(b);
            if (antre.Count > 0)
            {
                string nama = Data.Unit[antre[0].Jenis].Nama;
                hasil.Add(new Aksi("Batal (" + antre.Count + " antre)\n" + nama + " " + (int)(antre[0].Maju * 100f) + "%",
                    () =>
                    {
                        if (b != null) BatalLatih(b);
                    }, true, "Batalkan pesanan terakhir"));
            }
        }

        private string TeksBiaya(Dictionary<string, int> biaya)
        {
            _teks.Clear();
            foreach (var kv in biaya)
            {
                if (_teks.Length > 0) _teks.Append(", ");
                _teks.Append(kv.Value).Append(' ').Append(kv.Key);
            }
            return _teks.ToString();
        }
    }
}
