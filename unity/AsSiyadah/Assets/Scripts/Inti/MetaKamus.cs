using System.Collections.Generic;

namespace AsSiyadah.Inti
{
    /// <summary>
    /// Kamus meta pada entitas (padanan set_meta / get_meta / has_meta Godot). Angka (float) punya jalur
    /// tanpa kotak (boxing) karena dipakai di jalur panas: "siap_pada", "kena_pada".
    /// <code>
    /// float siap = unit.Meta.Angka("siap_pada", 0f);
    /// unit.Meta.Atur("siap_pada", waktu + jeda);
    /// unit.Meta.Atur("apa_saja", objek); var o = unit.Meta.Ambil&lt;Objek&gt;("apa_saja");
    /// </code>
    /// Kunci angka dan kunci objek dipisah; satu kunci jangan dipakai untuk keduanya.
    /// </summary>
    public sealed class MetaKamus
    {
        private Dictionary<string, float> _angka;
        private Dictionary<string, object> _objek;

        public float Angka(string kunci, float bawaan = 0f)
        {
            if (_angka != null && _angka.TryGetValue(kunci, out var v)) return v;
            return bawaan;
        }

        public void Atur(string kunci, float nilai)
        {
            if (_angka == null) _angka = new Dictionary<string, float>();
            _angka[kunci] = nilai;
        }

        public T Ambil<T>(string kunci, T bawaan = default)
        {
            if (_objek != null && _objek.TryGetValue(kunci, out var v) && v is T t) return t;
            return bawaan;
        }

        public void Atur<T>(string kunci, T nilai) where T : class
        {
            if (_objek == null) _objek = new Dictionary<string, object>();
            _objek[kunci] = nilai;
        }

        public bool Ada(string kunci) =>
            (_angka != null && _angka.ContainsKey(kunci)) || (_objek != null && _objek.ContainsKey(kunci));

        public void Hapus(string kunci)
        {
            _angka?.Remove(kunci);
            _objek?.Remove(kunci);
        }
    }
}
