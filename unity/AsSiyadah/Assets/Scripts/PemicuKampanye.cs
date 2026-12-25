using System;
using System.Reflection;
using AsSiyadah.Dialog;
using AsSiyadah.Inti;
using UnityEngine;
using UnityEngine.UI;

namespace AsSiyadah
{
    /// <summary>
    /// Kontrak layar kampanye. Agent peradaban/kampanye membuat kelas konkret yang mengimplementasikan antarmuka ini
    /// (ditemukan lewat refleksi, tanpa menyunting berkas fondasi). Bangun() menyusun layar kampanye di bawah
    /// <paramref name="akar"/> (dunia 3D/objek biasa) dan <paramref name="ui"/> (akar UI uGUI 1600x900 Expand).
    /// Memulai pertempuran: <c>Sesi.KePertempuran()</c>; kembali dari pertempuran: <c>Sesi.KeKampanye()</c>.
    /// </summary>
    public interface IPenyusunKampanye
    {
        void Bangun(Transform akar, RectTransform ui);
    }

    /// <summary>
    /// Pemicu bootstrap adegan Kampanye.unity (adegan hanya berisi komponen ini). Mencari implementasi
    /// <see cref="IPenyusunKampanye"/>; bila belum ada, menampilkan penanda tempat dengan tombol "Mulai pertempuran".
    /// </summary>
    public sealed class PemicuKampanye : MonoBehaviour
    {
        private void Awake()
        {
            Time.timeScale = 1f;
            Time.fixedDeltaTime = 1f / 60f;
            Layar.Pasang();
            var kamera = new GameObject("Kamera");
            kamera.transform.SetParent(transform, false);
            var k = kamera.AddComponent<Camera>();
            k.clearFlags = CameraClearFlags.SolidColor;
            k.backgroundColor = new Color(0.039f, 0.067f, 0.157f);
            kamera.tag = "MainCamera";
            kamera.AddComponent<AudioListener>();

            var ui = UiBantu.BuatKanvas(transform, out _);
            var penyusun = Temukan();
            if (penyusun != null)
            {
                penyusun.Bangun(transform, ui);
                return;
            }
            Penanda(ui);
        }

        private static IPenyusunKampanye Temukan()
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                string nama = asm.GetName().Name;
                if (nama.StartsWith("System") || nama.StartsWith("Unity") || nama.StartsWith("mscorlib") || nama.StartsWith("nunit")) continue;
                Type[] tipe;
                try { tipe = asm.GetTypes(); }
                catch (ReflectionTypeLoadException e) { tipe = Array.FindAll(e.Types, t => t != null); }
                foreach (var t in tipe)
                    if (!t.IsAbstract && !t.IsInterface && typeof(IPenyusunKampanye).IsAssignableFrom(t))
                        return (IPenyusunKampanye)Activator.CreateInstance(t);
            }
            return null;
        }

        private static void Penanda(RectTransform ui)
        {
            var judul = UiBantu.Label(ui, "Judul", 40);
            judul.text = "As-Siyadah";
            judul.alignment = TextAnchor.MiddleCenter;
            UiBantu.Jangkar(judul.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 80), new Vector2(900, 60));
            var ket = UiBantu.Label(ui, "Keterangan", 22);
            ket.text = "Peta kampanye belum dipindahkan dari Godot (tempat ini diisi agent peradaban).";
            ket.alignment = TextAnchor.MiddleCenter;
            UiBantu.Jangkar(ket.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 20), new Vector2(1200, 40));

            var tombol = GayaLayar.Tombol(ui, "TombolMulai", "MULAI PERTEMPURAN", 24, GayaLayar.Ragam.Utama);
            UiBantu.Jangkar((RectTransform)tombol.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(340, 64));
            tombol.onClick.AddListener(Sesi.KePertempuran);
        }
    }
}
