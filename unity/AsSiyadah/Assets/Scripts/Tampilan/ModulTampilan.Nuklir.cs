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
        private readonly Dictionary<string, GameObject> _rudal = new Dictionary<string, GameObject>();

        private static string KunciTitik(Vector3 titik) => titik.ToString("F3");

        /// <summary>Rudal yang sedang melayang (uji).</summary>
        public int JumlahRudal => _rudal.Count;

        /// <summary>Rudal meluncur dari ketinggian 170 m dan menukik ke titik jatuh dalam <paramref name="detik"/> (padanan _rudal_luncur).</summary>
        public void RudalLuncur(Vector3 titik, float detik)
        {
            Pancar("nuklir_luncur", titik);
            var r = new Rakit(8);
            r.Silinder(Vector3.zero, 0.55f, 0.55f, 5f, 8, new Color(0.92f, 0.92f, 0.9f));
            r.Silinder(new Vector3(0, 5f, 0), 0.55f, 0f, 1.8f, 8, new Color(0.85f, 0.15f, 0.1f));
            r.Silinder(new Vector3(0, 2f, 0), 0.58f, 0.58f, 0.5f, 8, new Color(0.15f, 0.15f, 0.17f));
            for (int i = 0; i < 4; i++)
            {
                float a = Mathf.PI * 2f * i / 4f;
                r.Kotak(new Vector3(Mathf.Sin(a) * 0.6f, 0, Mathf.Cos(a) * 0.6f), new Vector3(0.1f, 1.4f, 0.7f), new Color(0.3f, 0.3f, 0.33f), new Vector3(0, a, 0));
            }
            r.Mode = Rakit.Cahaya;
            r.Silinder(new Vector3(0, -1.6f, 0), 0f, 0.4f, 1.6f, 7, new Color(1f, 0.65f, 0.15f));
            var mesh = r.KeMesh("rudal");
            _meshSendiri.Add(mesh);
            var go = new GameObject("Rudal");
            go.transform.SetParent(AkarEfek, false);
            var mr = Rakit.Pasang(go, mesh);
            mr.shadowCastingMode = ShadowCastingMode.Off;
            go.transform.rotation = Quaternion.Euler(180f, 0f, 0f);   // menukik: ujung merah ke bawah
            go.transform.position = titik + new Vector3(0, 170f, 0);
            go.transform.localScale = Vector3.one * 1.6f;
            var k = new Efek.Konf
            {
                Jenis = "asap", Jumlah = 40, Umur = 2.2f, KecMin = 0f, KecMaks = 1f, Gravitasi = Vector3.zero,
                SkalaMin = 2f, SkalaMaks = 3.5f, Tumbuh = false, Sebar = 180f, RadiusEmisi = 0.01f,
            };
            var jejak = _efek.BuatPemancar("api", k.Jumlah, k.Umur, go.transform);
            _efek.Atur(jejak, k);
            jejak.transform.localPosition = new Vector3(0, 2f, 0);
            jejak.Play();
            _rudal[KunciTitik(titik)] = go;
            StartCoroutine(Menukik(go, titik, detik));
        }

        private IEnumerator Menukik(GameObject go, Vector3 titik, float detik)
        {
            float y0 = titik.y + 170f;
            yield return Pelunak.Jalan(detik, Pelunak.KuadratMasuk, t =>
            {
                if (go == null) return;
                var p = go.transform.position;
                go.transform.position = new Vector3(p.x, Mathf.Lerp(y0, 2f, t), p.z);
            });
        }

        /// <summary>Rudal jatuh: bola api, gelombang kejut, awan jamur, bekas ledakan, guncangan, kilat putih (padanan _rudal_jatuh).</summary>
        public void RudalJatuh(Vector3 titik)
        {
            string kunci = KunciTitik(titik);
            if (_rudal.TryGetValue(kunci, out var rudal))
            {
                _rudal.Remove(kunci);
                if (rudal != null) Destroy(rudal);
            }
            float radius = Data.Nuklir.Radius;
            Pancar("nuklir_ledak", titik);
            _guncang = 1.6f;
            KilatPutih(1f);

            // Bola api.
            var bolaR = new Rakit(81);
            bolaR.Bola(Vector3.zero, 1f, new Color(1f, 0.75f, 0.25f), 10, 6);
            var api = BuatMeshEfek("BolaApi", bolaR.KeMesh("bola_api"), titik + new Vector3(0, 1f, 0), out var bahanApi, out var meshApi);
            api.transform.localScale = Vector3.one * 0.5f;
            StartCoroutine(Waktu(2f, t =>
            {
                if (api == null) return;
                api.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, radius * 0.9f, Pelunak.KubikKeluar(Mathf.Clamp01(t / 0.7f)));
                Alfa(bahanApi, 1f - Mathf.Clamp01((t - 0.4f) / 1.6f));
            }, () => Selesaikan(api, bahanApi, meshApi)));

            // Gelombang kejut.
            var cincinR = new Rakit(82);
            cincinR.Silinder(Vector3.zero, 1f, 1f, 0.5f, 18, new Color(1f, 0.95f, 0.85f, 0.9f), Vector3.zero, false);
            var cincin = BuatMeshEfek("GelombangKejut", cincinR.KeMesh("cincin_kejut"), titik + new Vector3(0, 0.4f, 0), out var bahanCincin, out var meshCincin);
            cincin.transform.localScale = Vector3.one * 0.5f;
            StartCoroutine(Waktu(1.4f, t =>
            {
                if (cincin == null) return;
                cincin.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, radius * 1.5f, Pelunak.KuadratKeluar(Mathf.Clamp01(t / 1.4f)));
                Alfa(bahanCincin, 1f - Mathf.Clamp01(t / 1.4f));
            }, () => Selesaikan(cincin, bahanCincin, meshCincin)));

            // Awan jamur.
            var jamurR = new Rakit(83);
            jamurR.Silinder(Vector3.zero, 3.2f, 1.6f, 9f, 9, new Color(0.95f, 0.5f, 0.15f));
            jamurR.Silinder(new Vector3(0, 9f, 0), 1.6f, 1.4f, 4f, 9, new Color(0.5f, 0.3f, 0.2f));
            jamurR.Bola(new Vector3(0, 14.5f, 0), 6f, new Color(0.9f, 0.42f, 0.12f), 10, 5, new Vector3(1.3f, 0.7f, 1.3f));
            jamurR.Bola(new Vector3(0, 16.3f, 0), 4.2f, new Color(0.35f, 0.22f, 0.18f), 9, 4, new Vector3(1.2f, 0.6f, 1.2f));
            var jamur = BuatMeshEfek("AwanJamur", jamurR.KeMesh("awan_jamur"), titik, out var bahanJamur, out var meshJamur);
            jamur.transform.localScale = Vector3.one * 0.15f;
            StartCoroutine(Waktu(12.5f, t =>
            {
                if (jamur == null) return;
                jamur.transform.localScale = Vector3.one * Mathf.Lerp(0.15f, radius / 14f, Pelunak.KubikKeluar(Mathf.Clamp01(t / 4.5f)));
                Alfa(bahanJamur, 1f - Mathf.Clamp01((t - 7.5f) / 5f));
            }, () => Selesaikan(jamur, bahanJamur, meshJamur)));

            // Bekas ledakan.
            var bekasR = new Rakit(84) { Jitter = 0f };
            bekasR.Silinder(Vector3.zero, radius * 0.75f, radius * 0.75f, 0.02f, 14, new Color(0.08f, 0.06f, 0.05f, 0.6f));
            var bekas = BuatMeshEfek("BekasLedakan", bekasR.KeMesh("bekas"), titik + new Vector3(0, 0.04f, 0), out var bahanBekas, out var meshBekas);
            StartCoroutine(Waktu(60f, t =>
            {
                if (bekas == null) return;
                Alfa(bahanBekas, 1f - Mathf.Clamp01((t - 40f) / 20f));
            }, () => Selesaikan(bekas, bahanBekas, meshBekas)));

            for (int i = 0; i < 3; i++)
            {
                _efek.Letus(titik + new Vector3(0, 1f + i * 2f, 0), "api", 30, radius * 0.25f);
                _efek.Letus(titik + new Vector3(0, 2f + i * 3f, 0), "asap", 24, radius * 0.3f);
            }
            _efek.Letus(titik + new Vector3(0, 1f, 0), "debu", 40, radius * 0.4f);
            _efek.Letus(titik + new Vector3(0, 1f, 0), "serpih", 40, radius * 0.5f);
        }

        private GameObject BuatMeshEfek(string nama, Mesh mesh, Vector3 titik, out Material bahan, out Mesh meshKembali)
        {
            _meshSendiri.Add(mesh);
            meshKembali = mesh;
            var go = new GameObject(nama);
            go.transform.SetParent(AkarEfek, false);
            go.transform.position = titik;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            bahan = _efek.BahanMeshEfek(nama);
            mr.sharedMaterial = bahan;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        private static void Alfa(Material m, float a)
        {
            if (m != null) m.SetColor("_Color", new Color(1f, 1f, 1f, Mathf.Clamp01(a)));
        }

        private void Selesaikan(GameObject go, Material bahan, Mesh mesh)
        {
            if (go != null) Destroy(go);
            if (bahan != null) Destroy(bahan);
            _meshSendiri.Remove(mesh);
            if (mesh != null) Destroy(mesh);
        }

        /// <summary>Jalankan <paramref name="tiap"/>(detik berlalu) selama <paramref name="total"/> detik permainan, lalu <paramref name="akhir"/>.</summary>
        private static IEnumerator Waktu(float total, System.Action<float> tiap, System.Action akhir)
        {
            float t = 0f;
            while (t < total)
            {
                tiap(t);
                yield return null;
                t += Time.deltaTime;
            }
            tiap(total);
            akhir();
        }
    }
}
