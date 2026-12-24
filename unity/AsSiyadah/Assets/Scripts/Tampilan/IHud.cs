using System;
using System.Reflection;
using AsSiyadah.Inti;
using UnityEngine;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Antarmuka tipis ke HUD (dikerjakan agent lain, kelas <c>AsSiyadah.Tampilan.Hud</c>). Modul tampilan hanya memakai ini.
    /// Cara menyambung (salah satu):
    /// 1. Otomatis: bila rakitan memuat kelas <c>AsSiyadah.Tampilan.Hud</c> (MonoBehaviour) dengan metode instans
    ///    <c>Pasang(Dunia, RectTransform, KameraRts, Modul)</c> dan <c>KilatPutih(float)</c>, <see cref="ModulTampilan.Pasang"/>
    ///    menemukannya lewat refleksi, membuat GameObject "Hud" (jangkar meregang penuh) di bawah <c>Ui</c>, lalu memanggil keduanya.
    /// 2. Manual: <c>tampilan.PasangHud(objekIHud)</c> (bisa kapan saja; <see cref="ModulTampilan.Hud"/> dibaca saat nuklir jatuh).
    /// Tanpa HUD, kilat putih nuklir digambar sendiri oleh modul tampilan.
    /// </summary>
    public interface IHud
    {
        /// <summary>Padanan hud.pasang(dunia, ui, kamera, tampilan).</summary>
        void Pasang(Dunia dunia, RectTransform ui, KameraRts kamera, Modul tampilan);

        /// <summary>Padanan hud.kilat_putih(lama): layar putih penuh lalu memudar dalam <paramref name="lama"/> detik.</summary>
        void KilatPutih(float lama);
    }

    /// <summary>Pembungkus <see cref="IHud"/> di atas kelas HUD yang tidak mengenal antarmuka ini (refleksi, sekali cari).</summary>
    internal sealed class HudRefleksi : IHud
    {
        public const string NamaTipe = "AsSiyadah.Tampilan.Hud";

        private readonly Component _objek;
        private readonly MethodInfo _pasang;
        private readonly Action<float> _kilat;

        private HudRefleksi(Component objek, MethodInfo pasang, Action<float> kilat)
        {
            _objek = objek;
            _pasang = pasang;
            _kilat = kilat;
        }

        /// <summary>Cari kelas HUD di rakitan modul tampilan; null bila belum ada.</summary>
        public static Type CariTipe() => typeof(HudRefleksi).Assembly.GetType(NamaTipe, false);

        /// <summary>Buat GameObject HUD di bawah <paramref name="ui"/> dan bungkus; null bila kelas tidak cocok.</summary>
        public static IHud Buat(RectTransform ui)
        {
            var tipe = CariTipe();
            if (tipe == null || !typeof(Component).IsAssignableFrom(tipe)) return null;
            var go = new GameObject("Hud", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(ui, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var komponen = go.AddComponent(tipe);
            if (komponen is IHud langsung) return langsung;
            var pasang = tipe.GetMethod("Pasang", BindingFlags.Public | BindingFlags.Instance, null,
                new[] { typeof(Dunia), typeof(RectTransform), typeof(KameraRts), typeof(Modul) }, null);
            var kilatInfo = tipe.GetMethod("KilatPutih", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(float) }, null);
            if (pasang == null || kilatInfo == null)
            {
                UnityEngine.Object.Destroy(go);
                Debug.LogWarning("Kelas " + NamaTipe + " ada tetapi tidak punya Pasang(Dunia, RectTransform, KameraRts, Modul) dan KilatPutih(float); HUD dilewati.");
                return null;
            }
            var kilat = (Action<float>)Delegate.CreateDelegate(typeof(Action<float>), komponen, kilatInfo);
            return new HudRefleksi(komponen, pasang, kilat);
        }

        public void Pasang(Dunia dunia, RectTransform ui, KameraRts kamera, Modul tampilan) =>
            _pasang.Invoke(_objek, new object[] { dunia, ui, kamera, tampilan });

        public void KilatPutih(float lama) => _kilat(lama);
    }
}
