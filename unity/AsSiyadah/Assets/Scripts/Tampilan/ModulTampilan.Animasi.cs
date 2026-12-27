using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Model;
using UnityEngine;

namespace AsSiyadah.Tampilan
{
    public sealed partial class ModulTampilan
    {
        private readonly Dictionary<int, Material[]> _susunanLapis = new Dictionary<int, Material[]>();

        // ---------------------------------------------------------------- animasi unit

        private void AnimasiUnit(Wujud w, float delta)
        {
            var u = (Unit)w.E;
            var pos = u.transform.position;
            float laju = 0f;
            if (w.PosAda)
            {
                float dx = pos.x - w.PosLama.x, dz = pos.z - w.PosLama.z;
                laju = Mathf.Sqrt(dx * dx + dz * dz) / delta;
            }
            w.PosLama = pos;
            w.PosAda = true;
            // Laju dihaluskan supaya animasi jalan tidak terputus sesaat saat unit saling menghindar.
            w.LajuHalus = Mathf.Lerp(w.LajuHalus, laju, 1f - Mathf.Exp(-delta * 14f));
            laju = w.LajuHalus;
            bool jalan = laju > 0.7f;
            w.Gerak = Mathf.MoveTowards(w.Gerak, jalan ? 1f : 0f, delta * 8f);
            if (jalan) w.Fase += Mathf.Min(laju, 8f) * delta * 2.1f;

            // Tanda serangan dan luka dari modul tempur (meta), tanpa mengubah modulnya.
            float siap = u.Meta.Angka("siap_pada", 0f);
            if (siap != w.SiapLama)
            {
                w.SiapLama = siap;
                if (siap > 0f) MulaiSerang(w);
            }
            CekKena(w);
            if (w.Kilat > 0f)
            {
                w.Kilat -= delta;
                if (w.Kilat <= 0f) LepasLapis(w);
            }
            w.Serang = Mathf.Max(0f, w.Serang - delta);

            var macam = TugasInfo.MacamTugas(u.Tugas);
            bool kerja = false;
            if ((w.Manusia || w.Prefab) && u.Jenis == "warga" && !jalan && !u.Berjalan && u.Tugas != null)
                kerja = macam == TugasInfo.Macam.Kumpul || macam == TugasInfo.Macam.Bangun;
            if (w.Karung != null)
            {
                bool tampil = macam == TugasInfo.Macam.Kumpul && TugasInfo.Muatan(u.Tugas) > 0;
                if (w.Karung.gameObject.activeSelf != tampil) w.Karung.gameObject.SetActive(tampil);
            }

            if (w.Anim != null) w.Anim.SetLaju(jalan ? laju : 0f);
            if (w.Prefab)
            {
                // Klip Kerja baru dimiliki warga; bunyi dan serpih mengikuti irama ayunannya.
                bool ayunKerja = kerja && w.Serang <= 0f;
                {
                    var bahan = ayunKerja && macam == TugasInfo.Macam.Kumpul ? TugasInfo.Bahan(u.Tugas) : "";
                    bool beliung = bahan == "batu" || bahan == "emas" || bahan == "uranium" || bahan == "minyak";
                    bool kapak = bahan == "kayu" || (ayunKerja && macam == TugasInfo.Macam.Bangun);
                    (w.Anim as PengendaliAnimasi)?.SetKerja(ayunKerja, beliung, kapak);
                }
                if (ayunKerja) MajuKerja(w, u, delta);
                else
                {
                    w.Kerja = 0f;   // ayunan berikutnya mulai dari awal, seirama dengan klip
                    w.KerjaN = 0;
                }
                return;
            }

            if (w.Manusia)
            {
                float s = Mathf.Sin(w.Fase);
                float ayun = w.Gerak * 0.8f;
                if (w.KakiK != null) w.KakiK.localRotation = DataModelUnit.PutarX(s * ayun);
                if (w.KakiN != null) w.KakiN.localRotation = DataModelUnit.PutarX(-s * ayun);
                float ayunTangan = w.Gerak * (w.Gaya == "tembak" ? 0.12f : 0.5f);
                float k = w.SudutK - s * ayunTangan * (w.Gaya != "kerja" ? 0.4f : 1f);
                float n = w.SudutN + s * ayunTangan;
                if (w.Serang > 0f)
                {
                    float t = 1f - w.Serang / LamaSerang;
                    if (w.Gaya == "tembak")
                    {
                        k += Mathf.Sin(t * Mathf.PI) * 0.3f;
                        n += Mathf.Sin(t * Mathf.PI) * 0.2f;
                    }
                    else if (t < 0.4f) k = Mathf.Lerp(k, k + 0.9f, t / 0.4f);
                    else if (t < 0.65f) k = Mathf.Lerp(k + 0.9f, k - 1.4f, (t - 0.4f) / 0.25f);
                    else k = Mathf.Lerp(k - 1.4f, k, (t - 0.65f) / 0.35f);
                }
                else if (kerja)
                {
                    MajuKerja(w, u, delta);
                    k = 1.25f + Mathf.Cos(w.Kerja) * 1f;
                }
                if (w.LenganN != null) w.LenganN.localRotation = DataModelUnit.PutarX(n);
                if (w.LenganK != null) w.LenganK.localRotation = DataModelUnit.PutarX(k);
                if (w.Badan != null)
                {
                    var p = w.Badan.localPosition;
                    p.y = Mathf.Abs(s) * 0.035f * w.Gerak;
                    w.Badan.localPosition = p;
                }
            }
            else
            {
                if (w.Badan != null)
                {
                    var p = w.Badan.localPosition;
                    p.y = Mathf.Sin(w.Fase * 3f) * 0.015f * w.Gerak;
                    w.Badan.localPosition = p;
                }
                if (w.Laras != null)
                {
                    float dasar = u.Jenis == "tank" ? -0.3f : 0.2f;
                    float tambah = w.Serang > 0f ? Mathf.Sin((1f - w.Serang / LamaSerang) * Mathf.PI) * 0.3f : 0f;
                    var p = w.Laras.localPosition;
                    p.z = DataModelUnit.Z(dasar + tambah);
                    w.Laras.localPosition = p;
                }
                if (w.RodaK != null && jalan)
                {
                    w.SudutRoda -= laju * delta / 0.55f;
                    var q = DataModelUnit.PutarX(w.SudutRoda);
                    w.RodaK.localRotation = q;
                    if (w.RodaN != null) w.RodaN.localRotation = q;
                }
            }
        }

        /// <summary>Majukan fase kerja (kumpul/bangun) dan bunyikan tiap ayunan penuh.</summary>
        private void MajuKerja(Wujud w, Unit u, float delta)
        {
            w.Kerja += delta * 4.6f;
            int cacah = (int)((w.Kerja + Mathf.PI) / (Mathf.PI * 2f));
            if (cacah == w.KerjaN) return;
            w.KerjaN = cacah;
            BunyiKerja(u);
        }

        private void BunyiKerja(Unit u)
        {
            string tujuan = "bangun";
            if (TugasInfo.MacamTugas(u.Tugas) == TugasInfo.Macam.Kumpul)
            {
                switch (TugasInfo.Bahan(u.Tugas))
                {
                    case "kayu": tujuan = "tebang"; break;
                    case "emas":
                    case "batu":
                    case "uranium":
                    case "minyak": tujuan = "tambang"; break;
                    default: tujuan = "petik"; break;
                }
            }
            var pos = u.transform.position;
            Pancar(tujuan, pos);
            _efek.Letus(pos + u.transform.forward * 0.9f + new Vector3(0, 0.3f, 0), "serpih", 3, 0.5f);
        }

        private void MulaiSerang(Wujud w)
        {
            var u = (Unit)w.E;
            w.Serang = LamaSerang;
            if (w.Anim != null) w.Anim.Serang(LamaSerang);
            var d = Data.Unit[u.Jenis];
            var pos = u.transform.position;
            if (d.Jangkauan <= 3f)
            {
                Pancar("pukul", pos);
                return;
            }
            bool berat = u.Jenis == "tank" || u.Jenis == "meriam";
            var moncong = pos + u.transform.forward * (berat ? 1.6f : 1f) + new Vector3(0, u.Jenis != "tank" ? 1f : 1.1f, 0);
            if (berat)
            {
                _efek.Letus(moncong, "kilat", 10, 1.8f);
                _efek.Letus(moncong, "asap", 5, 0.8f);
                Pancar("meriam", pos);
            }
            else
            {
                _efek.Letus(moncong, "kilat", 4, 0.7f);
                Pancar("tembak", pos);
            }
        }

        private void CekKena(Wujud w)
        {
            float kena = w.E.Meta.Angka("kena_pada", -1f);
            if (kena == w.KenaLama) return;
            w.KenaLama = kena;
            if (kena < 0f) return;
            var pos = w.E.transform.position;
            if (w.E is Unit)
            {
                _efek.Letus(pos + new Vector3(0, 1f, 0), "darah", 6, 0.8f);
                w.Kilat = 0.09f;
                TerapLapis(w, _efek.Kilat);
                Pancar("kena_unit", pos);
            }
            else
            {
                var b = (Bangunan)w.E;
                var geser = new Vector3(UnityEngine.Random.Range(-1f, 1f), 1f + UnityEngine.Random.value * 1.5f, UnityEngine.Random.Range(-1f, 1f)) * b.Ukuran * 0.3f;
                _efek.Letus(pos + geser, "debu", 3, b.Ukuran * 0.25f);
                _efek.Letus(pos + new Vector3(0, 1.5f, 0), "serpih", 3, 0.7f);
                Pancar("kena_bangunan", pos);
            }
        }

        // ---------------------------------------------------------------- lapisan warna (padanan material_overlay)

        private Material[] Susunan(Material m, int jumlah)
        {
            int kunci = m.GetHashCode() * 31 + jumlah;
            if (!_susunanLapis.TryGetValue(kunci, out var arr))
            {
                arr = new Material[jumlah];
                for (int i = 0; i < jumlah; i++) arr[i] = m;
                _susunanLapis[kunci] = arr;
            }
            return arr;
        }

        private void TerapLapis(Wujud w, Material lapis)
        {
            if (lapis == null) return;
            if (!w.Berlapis)
            {
                w.Asli = new Material[w.Meshes.Count][];
                for (int i = 0; i < w.Meshes.Count; i++)
                    w.Asli[i] = w.Meshes[i] != null ? w.Meshes[i].sharedMaterials : null;
                w.Berlapis = true;
            }
            for (int i = 0; i < w.Meshes.Count; i++)
            {
                var r = w.Meshes[i];
                if (r == null || w.Asli[i] == null || w.Asli[i].Length == 0) continue;
                r.sharedMaterials = Susunan(lapis, w.Asli[i].Length);
            }
        }

        private void LepasLapis(Wujud w)
        {
            if (!w.Berlapis) return;
            for (int i = 0; i < w.Meshes.Count; i++)
            {
                var r = w.Meshes[i];
                if (r != null && w.Asli[i] != null) r.sharedMaterials = w.Asli[i];
            }
            w.Asli = null;
            w.Berlapis = false;
        }

        /// <summary>Lapisi semua mesh sebuah benda selamanya (bangkai kendaraan).</summary>
        private void LapisiSelamanya(GameObject go, Material lapis)
        {
            if (lapis == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer)) continue;
                int n = r.sharedMaterials.Length;
                if (n > 0) r.sharedMaterials = Susunan(lapis, n);
            }
        }

        /// <summary>true bila entitas sedang berlapis kilat putih (uji).</summary>
        public bool SedangBerkilat(Entitas e) => AmbilWujud(e) != null && AmbilWujud(e).Berlapis;

        // ---------------------------------------------------------------- animasi bangunan

        private void AnimasiBangunan(Wujud w)
        {
            var b = (Bangunan)w.E;
            float siap = b.Meta.Angka("siap_pada", 0f);
            if (siap != w.SiapLama)
            {
                w.SiapLama = siap;
                if (siap > 0f)
                {
                    _efek.Letus(b.transform.position + new Vector3(0, 5.2f, 0), "kilat", 3, 0.7f);
                    Pancar("tembak", b.transform.position);
                }
            }
            CekKena(w);
            if (b.Selesai() && w.Perancah != null)
            {
                Destroy(w.Perancah);
                w.Perancah = null;
            }
            // Rusak parah: berasap, lalu berapi.
            float porsi = b.Hp / Mathf.Max(1f, b.HpMaks);
            if (porsi < 0.5f && w.Asap == null)
            {
                var k = new Efek.Konf
                {
                    Jenis = "asap", Jumlah = 6, Umur = 2.4f, KecMin = 0.6f, KecMaks = 1.2f, Gravitasi = new Vector3(0.2f, 0.9f, 0f),
                    SkalaMin = 0.8f, SkalaMaks = 1.5f, Tumbuh = true, Sebar = 15f,
                };
                w.Asap = _efek.BuatPemancar("asap", k.Jumlah, k.Umur, b.transform);
                _efek.Atur(w.Asap, k);
                w.Asap.transform.localPosition = new Vector3(b.Ukuran * 0.15f, 2.2f, 0f);
                w.Asap.Play();
            }
            if (porsi < 0.25f && w.Api == null)
            {
                var k = new Efek.Konf
                {
                    Jenis = "api", Jumlah = 8, Umur = 0.9f, KecMin = 0.6f, KecMaks = 1.4f, Gravitasi = new Vector3(0f, 2f, 0f),
                    SkalaMin = 0.8f, SkalaMaks = 1.4f, Tumbuh = false, Sebar = 20f,
                };
                w.Api = _efek.BuatPemancar("api", k.Jumlah, k.Umur, b.transform);
                _efek.Atur(w.Api, k);
                w.Api.transform.localPosition = new Vector3(-b.Ukuran * 0.2f, 1.6f, b.Ukuran * 0.15f);
                w.Api.Play();
            }
            if (porsi >= 0.5f && w.Asap != null)   // diperbaiki
            {
                Destroy(w.Asap.gameObject);
                w.Asap = null;
                if (w.Api != null)
                {
                    Destroy(w.Api.gameObject);
                    w.Api = null;
                }
            }
        }
    }
}
