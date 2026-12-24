using System;
using UnityEngine;

namespace AsSiyadah.Inti
{
    /// <summary>Bangunan. "Kemajuan" 0..1; baru berfungsi setelah selesai (padanan bangunan.gd).</summary>
    public sealed class Bangunan : Entitas
    {
        /// <summary>Dipancarkan sekali saat kemajuan mencapai 1.</summary>
        public event Action<Bangunan> Rampung;

        public float Kemajuan = 1f;
        public float Ukuran = 3f;

        private Transform _badan;

        public bool Selesai() => Kemajuan >= 1f;

        public void Pasang(string jenisBangunan, Tim timPemilik, bool sudahJadi)
        {
            Jenis = jenisBangunan;
            Tim = timPemilik;
            var d = Data.Bangunan[Jenis];
            Ukuran = d.Ukuran;
            Radius = Ukuran * 0.5f;
            HpMaks = d.Hp * Tim.Kali(KunciPengubah.HpBangunan);
            Kemajuan = sudahJadi ? 1f : 0f;
            Hp = sudahJadi ? HpMaks : HpMaks * 0.1f;

            _badan = new GameObject("Badan").transform;
            _badan.SetParent(transform, false);
            float tinggi = Jenis != "menara" ? 2.0f : 5.0f;
            Primitif.Tambah(_badan, Primitif.Kubus, new Vector3(0, tinggi * 0.5f, 0), new Vector3(Ukuran, tinggi, Ukuran),
                Color.Lerp(Tim.Warna, new Color(0.75f, 0.7f, 0.6f), 0.55f), "Dinding");
            if (Jenis != "tembok")
            {
                float tinggiAtap = Jenis != "balai_kota" ? 1.6f : 3.0f;
                // Limas 4 sisi (kerucut 4 segmen diputar 45 derajat), jari-jari alas = ukuran * 0,68.
                var atap = Primitif.Tambah(_badan, Primitif.Kerucut(4), new Vector3(0, tinggi + tinggiAtap * 0.5f, 0),
                    new Vector3(Ukuran * 0.68f, tinggiAtap, Ukuran * 0.68f), Tim.Warna, "Atap");
                atap.transform.localRotation = Quaternion.Euler(0, 45f, 0);
            }
            BuatCincin(Radius * 1.35f);
            AturTinggi();
        }

        /// <summary>Menambah kemajuan pembangunan (0..1).</summary>
        public void Bangun(float porsi)
        {
            if (Selesai()) return;
            Kemajuan = Mathf.Min(1f, Kemajuan + porsi);
            Pulihkan(HpMaks * 0.9f * porsi);
            AturTinggi();
            if (Selesai()) Rampung?.Invoke(this);
        }

        private void AturTinggi()
        {
            if (_badan != null)
                _badan.localScale = new Vector3(1f, Mathf.Lerp(0.15f, 1f, Kemajuan), 1f);
        }

        /// <summary>Alas di bidang XZ untuk rintangan navmesh. Rect(x, y=z, lebar, panjang); dalam Unity <c>Rect.y</c> berarti sumbu Z dunia.</summary>
        public Rect Alas()
        {
            var p = transform.position;
            return new Rect(p.x - Ukuran * 0.5f, p.z - Ukuran * 0.5f, Ukuran, Ukuran);
        }
    }
}
