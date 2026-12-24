using UnityEngine;

namespace AsSiyadah.Model
{
    /// <summary>
    /// Lembar uji: menata semua model prosedural berjejer (unit dua tim, bangunan dan landmark,
    /// perancah, alam). Isinya dibangun saat dijalankan (tidak ikut tersimpan di berkas adegan,
    /// jadi adegan ModelLembar.unity kecil dan mesh tidak diserialisasi). Hanya untuk pemeriksaan
    /// tampilan model sementara; bukan bagian permainan.
    /// </summary>
    [ExecuteAlways]
    public sealed class LembarModel : MonoBehaviour
    {
        public const string NamaIsi = "Isi";

        public static readonly Color TimMerah = new Color(0.75f, 0.12f, 0.1f);
        public static readonly Color TimBiru = new Color(0.12f, 0.32f, 0.78f);

        public static readonly string[] JenisUnit = { "warga", "prajurit", "penembak", "tank", "meriam", "roziq", "gajah_mada" };
        public static readonly string[] BarisBangunan1 = { "balai_kota", "rumah", "barak", "bengkel", "tembok", "menara" };
        public static readonly string[] BarisBangunan2 = { "alun_alun", "padepokan", "pelabuhan_industri", "pabrik_baja", "reaktor", "benteng_angkasa" };

        /// <summary>Pusat tiap kelompok di dunia (dipakai pengambil tangkapan layar untuk membidik kamera).</summary>
        public static readonly Vector3 PusatUnit = new Vector3(0f, 0f, 30f);
        public static readonly Vector3 PusatBangunan1 = new Vector3(0f, 0f, 12f);
        public static readonly Vector3 PusatBangunan2 = new Vector3(0f, 0f, -4f);
        public static readonly Vector3 PusatAlam = new Vector3(0f, 0f, -44f);

        void OnEnable()
        {
            Bangun();
        }

        void OnDisable()
        {
            Bersihkan();
        }

        public void Bersihkan()
        {
            var isi = transform.Find(NamaIsi);
            if (isi == null)
                return;
            if (Application.isPlaying)
                Destroy(isi.gameObject);
            else
                DestroyImmediate(isi.gameObject);
        }

        public void Bangun()
        {
            Bersihkan();
            var isi = new GameObject(NamaIsi);
            isi.transform.SetParent(transform, false);
            if (!Application.isPlaying)
                isi.hideFlags = HideFlags.DontSave;

            Tambah(isi, "Luar", ModelAlam.BidangLuar(), Vector3.zero);
            Tambah(isi, "Tanah", ModelAlam.Tanah(), Vector3.zero);

            // Gunung latar seperti di tampilan.gd (y = -1).
            Tambah(isi, "Gunung1", ModelAlam.Gunung(3), new Vector3(-95f, -1f, -135f));
            Tambah(isi, "Gunung2", ModelAlam.Gunung(6), new Vector3(80f, -1f, -150f));

            // Unit: dua tim berdampingan (depan menghadap kamera, +Z).
            for (int i = 0; i < JenisUnit.Length; i++)
            {
                float x = (i - (JenisUnit.Length - 1) * 0.5f) * 3.3f;
                TambahUnit(isi, JenisUnit[i], TimMerah, new Vector3(x - 0.7f, 0f, PusatUnit.z + 1.2f));
                TambahUnit(isi, JenisUnit[i], TimBiru, new Vector3(x + 0.7f, 0f, PusatUnit.z - 1.2f));
            }

            // Bangunan baris 1 (+ rumah berperancah di ujung).
            for (int i = 0; i < BarisBangunan1.Length; i++)
            {
                float x = (i - 3f) * 10f;
                TambahBangunan(isi, BarisBangunan1[i], TimMerah, new Vector3(x, 0f, PusatBangunan1.z));
            }
            {
                var pos = new Vector3(40f - 0f, 0f, PusatBangunan1.z);
                TambahBangunan(isi, "rumah", TimBiru, pos);
                var p = ModelBangunan.BuatPerancah(3f);
                p.transform.SetParent(isi.transform, false);
                p.transform.localPosition = pos;
            }
            // Baris 2: landmark (warna tim biru supaya terlihat dua tim).
            for (int i = 0; i < BarisBangunan2.Length; i++)
            {
                float x = (i - 2.5f) * 11f;
                TambahBangunan(isi, BarisBangunan2[i], TimBiru, new Vector3(x, 0f, PusatBangunan2.z));
            }

            // Alam baris 1: pohon dan sumber bahan.
            const float langkah = 4.6f;
            float xa = -18.5f;
            Tambah(isi, "Pohon0", ModelAlam.Pohon(0), new Vector3(xa, 0f, PusatAlam.z)); xa += langkah;
            Tambah(isi, "Pohon1", ModelAlam.Pohon(1), new Vector3(xa, 0f, PusatAlam.z)); xa += langkah;
            Tambah(isi, "Pohon2", ModelAlam.Pohon(2), new Vector3(xa, 0f, PusatAlam.z)); xa += langkah;
            foreach (var bahan in ModelAlam.Bahan)
            {
                Tambah(isi, "Sumber_" + bahan, ModelAlam.Sumber(bahan), new Vector3(xa, 0f, PusatAlam.z)); xa += langkah;
            }
            // Baris 2: tebing dan hiasan kecil.
            float zb = PusatAlam.z - 6f;
            Tambah(isi, "Tebing", ModelAlam.Tebing(new Rect(-6f, -1.25f, 12f, 2.5f), 100), new Vector3(-16f, 0f, zb));
            Tambah(isi, "BatuKecil", ModelAlam.BatuKecil(), new Vector3(-6f, 0f, zb));
            for (int i = 0; i < 4; i++)
                Tambah(isi, "Rumput" + i, ModelAlam.Rumput(), new Vector3(-2f + i * 0.8f, 0f, zb));
            var warnaBunga = new[] { new Color(0.95f, 0.9f, 0.3f), new Color(0.95f, 0.95f, 0.95f), new Color(0.85f, 0.35f, 0.6f) };
            for (int i = 0; i < warnaBunga.Length; i++)
                Tambah(isi, "Bunga" + i, ModelAlam.Bunga(warnaBunga[i]), new Vector3(3f + i * 0.9f, 0f, zb));
        }

        static void Tambah(GameObject induk, string nama, Mesh mesh, Vector3 pos)
        {
            var go = ModelAlam.Buat(nama, mesh);
            go.transform.SetParent(induk.transform, false);
            go.transform.localPosition = pos;
            Tandai(go);
        }

        static void TambahUnit(GameObject induk, string jenis, Color tim, Vector3 pos)
        {
            var go = ModelUnit.Buat(jenis, tim);
            go.name = "Unit_" + jenis;
            go.transform.SetParent(induk.transform, false);
            go.transform.localPosition = pos;
            Tandai(go);
        }

        static void TambahBangunan(GameObject induk, string jenis, Color tim, Vector3 pos)
        {
            var go = ModelBangunan.Buat(jenis, tim);
            go.name = "Bangunan_" + jenis;
            go.transform.SetParent(induk.transform, false);
            go.transform.localPosition = pos;
            Tandai(go);
        }

        static void Tandai(GameObject go)
        {
            if (!Application.isPlaying)
            {
                foreach (var t in go.GetComponentsInChildren<Transform>(true))
                    t.gameObject.hideFlags = HideFlags.DontSave;
            }
        }
    }
}
