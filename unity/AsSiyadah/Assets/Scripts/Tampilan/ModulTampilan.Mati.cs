using System;
using System.Collections;
using System.Collections.Generic;
using AsSiyadah.Inti;
using AsSiyadah.Model;
using UnityEngine;
using UnityEngine.Rendering;

namespace AsSiyadah.Tampilan
{
    public sealed partial class ModulTampilan
    {
        private sealed class DataPeluru
        {
            public Transform Simpul;
            public Transform Jejak;
            public Vector3 Lama;
            public Func<float> BacaLuka;
            public bool Berat;
            public ParticleSystem Asap;
        }

        private readonly List<DataPeluru> _peluru = new List<DataPeluru>();
        private readonly HashSet<int> _dilihat = new HashSet<int>();
        private int _jumlahAnak = -1;
        private Mesh _jejakBerat;
        private Mesh _jejakRingan;

        /// <summary>Jumlah peluru yang sedang diberi jejak (uji).</summary>
        public int JumlahPeluru => _peluru.Count;

        // ---------------------------------------------------------------- mati dan runtuh

        private void Hilang(Entitas e)
        {
            if (e == null) return;
            int id = e.GetHashCode();
            if (!_peta.TryGetValue(id, out var w)) return;
            _peta.Remove(id);
            _wujud.Remove(w);
            if (e is Bangunan b) b.Rampung -= BangunanRampung;
            // Dilepas (menyerah): tanpa mayat, ledakan, atau puing; model ikut hilang bersama GameObject entitas.
            if (e.Dilepas) return;
            if (w.Jauh && e is Unit) return;   // unit AI jauh gugur di luar pandangan: tanpa mayat dan efek
            if (e is Unit u) Mayat(u, w);
            else Runtuh((Bangunan)e);
        }

        /// <summary>
        /// Tim entitas berganti (Dunia.AlihkanKepemilikan): buang model lama dan pasang model baru berwarna pemilik baru
        /// (<c>WarnaTampil ?? Tim.Warna</c>). Tanpa efek, mayat, atau suara.
        /// </summary>
        private void Beralih(Entitas e, Tim lama)
        {
            if (e == null || !_peta.TryGetValue(e.GetHashCode(), out var w)) return;
            _peta.Remove(e.GetHashCode());
            _wujud.Remove(w);
            if (e is Bangunan b) b.Rampung -= BangunanRampung;
            if (w.Akar != null) { w.Akar.SetActive(false); Destroy(w.Akar); }
            if (w.Perancah != null) Destroy(w.Perancah);
            if (w.Kebul != null) Destroy(w.Kebul.gameObject);
            _hiasUlang = true;
            try { Hias(e); }
            finally { _hiasUlang = false; }
        }

        private GameObject Tempatkan(GameObject go, Vector3 pos, float yaw)
        {
            go.transform.SetParent(AkarEfek, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            return go;
        }

        private void Mayat(Unit u, Wujud w)
        {
            var pos = u.transform.position;
            float yaw = u.transform.eulerAngles.y;
            if (w.Prefab)
            {
                var m = ModelPrefab.Buat(u.Jenis, u.WarnaPakai);
                if (m == null) return;
                Tempatkan(m, pos, yaw);
                Pancar("mati_unit", pos);
                _efek.Letus(pos + new Vector3(0, 0.9f, 0), "darah", 10, 1f);
                ModelPrefab.Animasi(m)?.Mati();
                StartCoroutine(Tenggelamkan(m, 4.5f, -0.8f, 1.2f));
                return;
            }
            var mayat = ModelUnit.Buat(u.Jenis, u.WarnaPakai);
            Tempatkan(mayat, pos, yaw);
            if (w.Manusia)
            {
                Pancar("mati_unit", pos);
                _efek.Letus(pos + new Vector3(0, 0.9f, 0), "darah", 10, 1f);
                float sisi = UnityEngine.Random.value < 0.5f ? 1f : -1f;
                StartCoroutine(JatuhManusia(mayat, pos, yaw, sisi));
            }
            else
            {
                Pancar("ledak", pos);
                _efek.Letus(pos + new Vector3(0, 0.6f, 0), "api", 20, 2.2f);
                _efek.Letus(pos + new Vector3(0, 0.8f, 0), "asap", 14, 2.2f);
                _efek.Letus(pos + new Vector3(0, 0.6f, 0), "serpih", 14, 1.6f);
                LapisiSelamanya(mayat, _efek.Kelabu);
                var k = new Efek.Konf
                {
                    Jenis = "asap", Jumlah = 5, Umur = 2f, KecMin = 0.6f, KecMaks = 1.1f, Gravitasi = new Vector3(0.2f, 0.8f, 0f),
                    Tumbuh = true, Sebar = 15f,
                };
                var asap = _efek.BuatPemancar("asap", k.Jumlah, k.Umur, mayat.transform);
                _efek.Atur(asap, k);
                asap.transform.localPosition = new Vector3(0, 1f, 0);
                asap.Play();
                StartCoroutine(RuntuhKendaraan(mayat, pos));
            }
        }

        private IEnumerator JatuhManusia(GameObject mayat, Vector3 pos, float yaw, float sisi)
        {
            var tf = mayat.transform;
            yield return Pelunak.Jalan(0.35f, null, t =>
            {
                if (tf == null) return;
                float rx = Pelunak.KuadratMasuk(t) * Mathf.PI * 0.5f * 0.97f;
                // Godot memutar simpul bergeometri-z-terbalik; di sini sumbu X dibalik tandanya (lihat DataModelUnit.PutarX).
                tf.rotation = Quaternion.Euler(-rx * Mathf.Rad2Deg, yaw, sisi * 0.25f * t * Mathf.Rad2Deg);
                tf.position = new Vector3(pos.x, Mathf.Lerp(pos.y, 0.12f, t), pos.z);
            });
            yield return Tenggelamkan(mayat, 3.5f, -0.8f, 1.2f);
        }

        private IEnumerator RuntuhKendaraan(GameObject mayat, Vector3 pos)
        {
            var tf = mayat.transform;
            yield return Pelunak.Jalan(0.25f, Pelunak.KuadratKeluar, t => { if (tf != null) tf.position = new Vector3(pos.x, pos.y + 0.25f * t, pos.z); });
            yield return Pelunak.Jalan(0.25f, null, t => { if (tf != null) tf.position = new Vector3(pos.x, pos.y + 0.25f * (1f - t), pos.z); });
            yield return Tenggelamkan(mayat, 6f, -1.2f, 1.5f);
        }

        /// <summary>Tunggu <paramref name="tunggu"/> detik, turunkan ke y = <paramref name="yAkhir"/> selama <paramref name="lama"/>, lalu hapus.</summary>
        private IEnumerator Tenggelamkan(GameObject go, float tunggu, float yAkhir, float lama)
        {
            yield return Pelunak.Tunggu(tunggu);
            if (go == null) yield break;
            float y0 = go.transform.position.y;
            yield return Pelunak.Jalan(lama, null, t =>
            {
                if (go == null) return;
                var p = go.transform.position;
                go.transform.position = new Vector3(p.x, Mathf.Lerp(y0, yAkhir, t), p.z);
            });
            if (go != null) Destroy(go);
        }

        private void Runtuh(Bangunan b)
        {
            var pos = b.transform.position;
            var puing = new GameObject("Puing");
            puing.transform.SetParent(AkarEfek, false);
            puing.transform.position = pos;
            var model = ModelBangunan.Buat(b.Jenis, b.WarnaPakai);
            model.transform.SetParent(puing.transform, false);
            Pancar("runtuh", pos);
            float luas = b.Ukuran;
            _efek.Letus(pos + new Vector3(0, 1f, 0), "debu", 26, luas * 0.5f);
            _efek.Letus(pos + new Vector3(0, 2f, 0), "debu", 16, luas * 0.4f);
            _efek.Letus(pos + new Vector3(0, 1f, 0), "serpih", 24, luas * 0.5f);
            _efek.Letus(pos + new Vector3(0, 1f, 0), "asap", 10, luas * 0.5f);
            Getarkan(0.25f + Mathf.Min(0.4f, luas * 0.05f));
            // Reruntuhan: tumpukan balok tersisa setelah bangunan ambruk.
            var sisa = new Rakit((int)(pos.x * 13f + pos.z));
            var acak = new AcakGodot((int)(pos.x * 31f + pos.z * 17f));
            int jumlah = (int)(luas * 2.5f);
            for (int i = 0; i < jumlah; i++)
            {
                var p = new Vector3(acak.RandfRange(-0.45f, 0.45f), 0f, acak.RandfRange(-0.45f, 0.45f)) * luas;
                var ukuran = new Vector3(acak.RandfRange(0.3f, 0.9f), acak.RandfRange(0.15f, 0.5f), acak.RandfRange(0.3f, 0.9f));
                var warna = new Color(0.45f, 0.4f, 0.35f).Campur(b.WarnaPakai, acak.Randf() * 0.3f);
                var rot = new Vector3(acak.Randf() * 0.3f, acak.Randf() * Mathf.PI * 2f, acak.Randf() * 0.3f);
                sisa.Kotak(p, ukuran, warna, rot);
            }
            var meshSisa = sisa.KeMesh("reruntuhan");
            _meshSendiri.Add(meshSisa);
            var tumpukan = new GameObject("Tumpukan");
            tumpukan.transform.SetParent(puing.transform, false);
            Rakit.Pasang(tumpukan, meshSisa);
            tumpukan.transform.localScale = new Vector3(1f, 0.01f, 1f);
            float miring = acak.RandfRange(-0.08f, 0.08f);
            StartCoroutine(RuntuhBangunan(puing, model.transform, tumpukan.transform, meshSisa, pos, miring));
        }

        private IEnumerator RuntuhBangunan(GameObject puing, Transform model, Transform tumpukan, Mesh meshSisa, Vector3 pos, float miring)
        {
            yield return Pelunak.Jalan(1.1f, null, t =>
            {
                if (model == null) return;
                float u = Pelunak.PantulKeluar(t);
                model.localScale = new Vector3(1f, Mathf.Lerp(1f, 0.08f, u), 1f);
                model.localRotation = Quaternion.Euler(0f, 0f, miring * t * Mathf.Rad2Deg);
                model.localPosition = new Vector3(0f, -0.2f * t, 0f);
                if (tumpukan != null) tumpukan.localScale = new Vector3(1f, Mathf.Lerp(0.01f, 1f, Mathf.Min(1f, t / 0.9f * 1.1f)), 1f);
            });
            yield return Pelunak.Tunggu(9f);
            if (puing != null)
                yield return Pelunak.Jalan(2f, null, t => { if (puing != null) puing.transform.position = new Vector3(pos.x, pos.y - 1f * t, pos.z); });
            if (puing != null) Destroy(puing);
            _meshSendiri.Remove(meshSisa);
            if (meshSisa != null) Destroy(meshSisa);
        }

        // ---------------------------------------------------------------- peluru

        private void PindaiPeluruBaru()
        {
            var t = Dunia.transform;
            int n = t.childCount;
            if (n == _jumlahAnak) return;
            _jumlahAnak = n;
            for (int i = 0; i < n; i++)
            {
                var c = t.GetChild(i);
                if (!_dilihat.Add(c.gameObject.GetHashCode())) continue;
                if (c == AkarEfek || c.GetComponent<Entitas>() != null || c.GetComponent<SumberDaya>() != null) continue;
                if (PengenalPeluru.Kenali(c.gameObject, out float luka, out var baca)) HiasPeluru(c, luka, baca);
            }
            if (_dilihat.Count > 4096)
            {
                _dilihat.Clear();
                for (int i = 0; i < n; i++) _dilihat.Add(t.GetChild(i).gameObject.GetHashCode());
            }
        }

        private Mesh MeshJejak(bool berat)
        {
            if (berat)
            {
                if (_jejakBerat != null) return _jejakBerat;
                var r = new Rakit(5) { Mode = Rakit.Cahaya };
                r.Bola(Vector3.zero, 0.28f, new Color(1f, 0.65f, 0.2f), 6, 3);
                r.SilinderAntara(new Vector3(0, 0, 0.1f), new Vector3(0, 0, 1.6f), 0.2f, 0f, 5, new Color(1f, 0.45f, 0.1f));
                _jejakBerat = r.KeMesh("jejak_berat");
                _meshSendiri.Add(_jejakBerat);
                return _jejakBerat;
            }
            if (_jejakRingan != null) return _jejakRingan;
            var q = new Rakit(5) { Mode = Rakit.Cahaya };
            q.SilinderAntara(new Vector3(0, 0, 0f), new Vector3(0, 0, 0.9f), 0.06f, 0f, 4, new Color(1f, 0.85f, 0.35f));
            q.Bola(Vector3.zero, 0.09f, new Color(1f, 0.97f, 0.8f), 4, 3);
            _jejakRingan = q.KeMesh("jejak_ringan");
            _meshSendiri.Add(_jejakRingan);
            return _jejakRingan;
        }

        private void HiasPeluru(Transform n, float luka, Func<float> baca)
        {
            for (int i = n.childCount - 1; i >= 0; i--)
            {
                var c = n.GetChild(i);
                if (c.GetComponent<MeshRenderer>() != null)
                {
                    c.gameObject.SetActive(false);
                    Destroy(c.gameObject);
                }
            }
            bool berat = luka > 24f;
            var jejak = new GameObject("Jejak");
            jejak.transform.SetParent(n, false);
            var mr = Rakit.Pasang(jejak, MeshJejak(berat));
            mr.shadowCastingMode = ShadowCastingMode.Off;
            var d = new DataPeluru { Simpul = n, Jejak = jejak.transform, Lama = n.position, BacaLuka = baca, Berat = berat };
            if (berat) d.Asap = BuatAsapPeluru(n);
            _peluru.Add(d);
        }

        private ParticleSystem BuatAsapPeluru(Transform n)
        {
            var k = new Efek.Konf
            {
                Jenis = "asap", Jumlah = 14, Umur = 0.9f, KecMin = 0f, KecMaks = 0.3f, Gravitasi = new Vector3(0, 0.3f, 0),
                SkalaMin = 0.5f, SkalaMaks = 0.9f, Tumbuh = true, Sebar = 180f, RadiusEmisi = 0.01f,
            };
            var asap = _efek.BuatPemancar("asap", k.Jumlah, k.Umur, n);
            _efek.Atur(asap, k);
            asap.Play();
            return asap;
        }

        /// <summary>Peluru modul tempur dikolamkan dan dipakai ulang oleh unit berbeda: jenis jejak (ringan/berat) mengikuti luka tembakan sekarang.</summary>
        private void SesuaikanJenisPeluru(DataPeluru d)
        {
            if (d.BacaLuka == null || !d.Simpul.gameObject.activeInHierarchy) return;
            bool berat = d.BacaLuka() > 24f;
            if (berat == d.Berat) return;
            d.Berat = berat;
            if (d.Jejak != null)
            {
                var f = d.Jejak.GetComponent<MeshFilter>();
                if (f != null) f.sharedMesh = MeshJejak(berat);
            }
            if (berat)
            {
                if (d.Asap == null) d.Asap = BuatAsapPeluru(d.Simpul);
                else d.Asap.gameObject.SetActive(true);
            }
            else if (d.Asap != null)
            {
                d.Asap.gameObject.SetActive(false);
            }
        }

        private void GerakPeluru()
        {
            for (int i = _peluru.Count - 1; i >= 0; i--)
            {
                var d = _peluru[i];
                if (d.Simpul == null)
                {
                    _peluru.RemoveAt(i);
                    continue;
                }
                SesuaikanJenisPeluru(d);
                var arah = d.Simpul.position - d.Lama;
                d.Lama = d.Simpul.position;
                // Jejak memanjang ke +Z lokal (belakang peluru, koordinat Godot): hadapkan +Z berlawanan arah terbang.
                if (arah.sqrMagnitude > 0.000001f && d.Jejak != null)
                    d.Jejak.rotation = Quaternion.LookRotation(-arah.normalized, Vector3.up);
            }
        }
    }
}
