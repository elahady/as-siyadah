using AsSiyadah.Inti;
using UnityEngine;

namespace AsSiyadah.Tempur
{
    /// <summary>
    /// Peluru penembak, meriam, tank, dan menara (padanan kelas Peluru di tempur.gd). Dipakai ulang lewat kolam di <see cref="Tempur"/>.
    /// Mengejar posisi sasaran (+1 m); kena = luka lewat <see cref="Tempur.BeriLuka"/>; sasaran sudah mati = lenyap tanpa luka.
    /// </summary>
    public sealed class Peluru : MonoBehaviour
    {
        private Tempur _tempur;
        private Entitas _target;
        private Entitas _penyerang;
        private float _luka;
        private Vector3 _tuju;
        private bool _punyaVisual;

        public void Mulai(Tempur tempur, Entitas target, Entitas penyerang, float luka, Vector3 posisi)
        {
            _tempur = tempur;
            _target = target;
            _penyerang = penyerang;
            _luka = luka;
            _tuju = Vector3.zero;
            transform.position = posisi;
            if (!_punyaVisual)
            {
                _punyaVisual = true;
                // Bola jari-jari 0,15 (diameter 0,3), kuning tanpa cahaya.
                Primitif.Tambah(transform, Primitif.Bola, Vector3.zero, Vector3.one * 0.3f,
                    new Color(1f, 0.85f, 0.3f), "Visual", tanpaCahaya: true, bayangan: false);
            }
            gameObject.SetActive(true);
        }

        private void FixedUpdate()
        {
            if (_tempur == null) { Destroy(gameObject); return; }
            bool masih = _target != null && _target.Hidup;
            if (masih) _tuju = _target.Posisi + new Vector3(0f, 1f, 0f);
            float langkah = Tempur.LajuPeluru * Time.fixedDeltaTime;
            var pos = transform.position;
            if (Vector3.Distance(pos, _tuju) > langkah)
            {
                transform.position = Vector3.MoveTowards(pos, _tuju, langkah);
                return;
            }
            if (masih && (_penyerang == null || _penyerang.Tim != _target.Tim))   // sasaran sudah berpindah ke tim penembak (bangunan direbut): batal
            {
                Entitas asal = _penyerang != null ? _penyerang : null;
                _tempur.BeriLuka(_target, _luka, asal);
            }
            _target = null;
            _penyerang = null;
            _tempur.KembalikanPeluru(this);
        }
    }
}
