using System;
using System.Collections.Generic;
using UnityEngine;

namespace AsSiyadah.Inti
{
    /// <summary>Sumber bahan di peta: semak, pohon, tambang, sumur minyak (padanan sumber_daya.gd).</summary>
    public sealed class SumberDaya : MonoBehaviour
    {
        public event Action<SumberDaya> Habis;

        public string Bahan = "pangan";
        public int Isi;
        public float Radius = 1f;

        private bool _dihapus;

        private static readonly Dictionary<string, Color> _warna = new Dictionary<string, Color>
        {
            { "pangan", new Color(0.8f, 0.2f, 0.35f) }, { "kayu", new Color(0.1f, 0.3f, 0.12f) },
            { "emas", new Color(0.95f, 0.75f, 0.1f) }, { "batu", new Color(0.7f, 0.7f, 0.72f) },
            { "minyak", new Color(0.05f, 0.05f, 0.05f) }, { "uranium", new Color(0.4f, 1.0f, 0.2f) },
        };

        public Vector3 Posisi => transform.position;

        public void Pasang(string jenisBahan, int jumlah)
        {
            Bahan = jenisBahan;
            Isi = jumlah;
            if (Bahan == "kayu")
            {
                // Kerucut tinggi 2,6, jari-jari alas 1 (Kerucut() berjari-jari 1); 7 sisi.
                Primitif.Tambah(transform, Primitif.Kerucut(7), new Vector3(0, 1.3f, 0), new Vector3(1f, 2.6f, 1f), _warna[Bahan], "Visual");
            }
            else
            {
                // Bola jari-jari Radius, tinggi 1,4 * Radius (gepeng): diameter 2*Radius horizontal, 1,4*Radius vertikal.
                Primitif.Tambah(transform, Primitif.Bola, new Vector3(0, 0.5f, 0),
                    new Vector3(Radius * 2f, Radius * 1.4f, Radius * 2f), _warna[Bahan], "Visual");
            }
        }

        /// <summary>Mengambil paling banyak "jumlah"; mengembalikan yang benar-benar terambil.</summary>
        public int Ambil(int jumlah)
        {
            int dapat = Mathf.Min(jumlah, Isi);
            Isi -= dapat;
            if (Isi <= 0 && !_dihapus)
            {
                _dihapus = true;
                Habis?.Invoke(this);
                Destroy(gameObject);
            }
            return dapat;
        }
    }
}
