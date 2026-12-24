using System;
using UnityEngine;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Dasar unit dan bangunan: milik tim, punya darah, bisa mati (padanan entitas.gd).
    /// Kerabat Godot: Node3D -> MonoBehaviour pada GameObject; set_meta/get_meta -> <see cref="Meta"/>.
    /// </summary>
    public abstract class Entitas : MonoBehaviour
    {
        /// <summary>Dipancarkan sekali ketika hp habis, sebelum GameObject dihancurkan (akhir bingkai).</summary>
        public event Action<Entitas> Mati;

        public string Jenis = "";
        public Tim Tim;
        public float Hp = 1f;
        public float HpMaks = 1f;
        /// <summary>Jari-jari badan, untuk jangkauan serang dan klik.</summary>
        public float Radius = 0.5f;
        public bool Hidup = true;

        /// <summary>Padanan meta Godot (mis. "siap_pada", "kena_pada").</summary>
        public readonly MetaKamus Meta = new MetaKamus();

        private bool _terpilih;
        private GameObject _cincin;

        public bool Terpilih
        {
            get => _terpilih;
            set
            {
                _terpilih = value;
                if (_cincin != null) _cincin.SetActive(value);
            }
        }

        /// <summary>Posisi dunia (padanan global_position).</summary>
        public Vector3 Posisi => transform.position;

        /// <summary>true bila objek masih ada dan hidup (padanan is_instance_valid(e) and e.hidup).</summary>
        public static bool Sah(Entitas e) => e != null && e.Hidup;

        public virtual void Kena(float luka)
        {
            if (!Hidup) return;
            Hp -= luka;
            if (Hp <= 0f)
            {
                Hp = 0f;
                Hidup = false;
                Mati?.Invoke(this);
                Destroy(gameObject);
            }
        }

        public void Pulihkan(float jumlah) => Hp = Mathf.Min(HpMaks, Hp + jumlah);

        /// <summary>Jarak di bidang tanah dari titik ke tepi badan.</summary>
        public float JarakDari(Vector3 titik)
        {
            var p = transform.position;
            float dx = p.x - titik.x, dz = p.z - titik.z;
            return Mathf.Max(0f, Mathf.Sqrt(dx * dx + dz * dz) - Radius);
        }

        protected void BuatCincin(float jari)
        {
            var go = Primitif.Tambah(transform, Primitif.Cincin(jari), new Vector3(0, 0.05f, 0), Vector3.one,
                new Color(0.3f, 1f, 0.4f), "Cincin", tanpaCahaya: true, bayangan: false);
            _cincin = go;
            _cincin.SetActive(_terpilih);
        }
    }
}
