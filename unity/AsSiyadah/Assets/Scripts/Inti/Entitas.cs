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

        /// <summary>
        /// Dipancarkan di <see cref="Kena"/> sesudah luka diterapkan (juga bila luka itu mematikan, sebelum <see cref="Mati"/>).
        /// Parameter: entitas dan luka yang diterapkan. Tidak dipancarkan saat <see cref="Kebal"/> atau sudah mati. Tanpa alokasi per panggilan.
        /// </summary>
        public event Action<Entitas, float> Terluka;

        public string Jenis = "";
        public Tim Tim;
        public float Hp = 1f;
        public float HpMaks = 1f;
        /// <summary>Jari-jari badan, untuk jangkauan serang dan klik.</summary>
        public float Radius = 0.5f;
        public bool Hidup = true;
        /// <summary>
        /// Kunci daerah asal penghuni AI di medan Jatim ("" bila bukan penghuni, selalu "" di arena).
        /// Diisi saat dibuat (<see cref="Dunia.BuatUnit"/>/<see cref="Dunia.BuatBangunan"/>); tidak berubah bila kepemilikan berpindah.
        /// </summary>
        public string Daerah = "";
        /// <summary>Warna tampil menggantikan <c>Tim.Warna</c> (null = pakai warna tim). Dibersihkan oleh <see cref="Dunia.AlihkanKepemilikan"/>.</summary>
        public Color? WarnaTampil;
        /// <summary>true = <see cref="Kena"/> tidak berefek sama sekali (segel bos Kab. Mojokerto).</summary>
        public bool Kebal;
        /// <summary>
        /// true sejak <see cref="Dunia.Lepas"/>: entitas dicabut dari dunia tanpa mati (menyerah). Sudah true ketika
        /// <c>Dunia.EntitasHilang</c> dipancarkan; pelanggan tidak boleh memberi efek kematian atau menghitungnya sebagai gugur.
        /// </summary>
        public bool Dilepas { get; internal set; }

        /// <summary>Warna yang dipakai Tampilan dan HUD: <c>WarnaTampil ?? Tim.Warna</c>.</summary>
        public Color WarnaPakai => WarnaTampil ?? Tim.Warna;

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
            if (!Hidup || Kebal) return;
            Hp -= luka;
            Terluka?.Invoke(this, luka);
            if (Hp <= 0f)
            {
                Hp = 0f;
                Hidup = false;
                Mati?.Invoke(this);
                Destroy(gameObject);
            }
        }

        /// <summary>Tandai dicabut dari dunia tanpa kematian (dipakai <see cref="Dunia.Lepas"/>): tak hidup lagi, GameObject dihancurkan akhir bingkai.</summary>
        internal void Lepaskan()
        {
            Dilepas = true;
            Hidup = false;
        }

        /// <summary>Dipakai <see cref="Dunia.AlihkanKepemilikan"/>.</summary>
        internal void GantiTim(Tim baru)
        {
            Tim = baru;
            WarnaTampil = null;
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
