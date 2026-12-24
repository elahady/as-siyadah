using AsSiyadah.Inti;
using UnityEngine;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Antarmuka tipis ke HUD. Modul tampilan hanya memakai ini; kelas sungguhan <see cref="Hud"/> mengimplementasikannya.
    /// Penyambungan: <see cref="ModulTampilan.Pasang"/> membuat GameObject "Hud" (meregang penuh) di bawah <c>Ui</c>, menambahkan
    /// komponen <see cref="Hud"/>, lalu memanggil <see cref="ModulTampilan.PasangHud"/> (yang memanggil <see cref="Pasang"/>).
    /// Uji boleh memberi HUD tiruan lewat <c>tampilan.PasangHud(tiruan)</c> (boleh kapan saja; <see cref="ModulTampilan.Hud"/> dibaca
    /// saat nuklir jatuh). Tanpa HUD (<c>PasangHud(null)</c>), kilat putih nuklir digambar sendiri oleh modul tampilan.
    /// </summary>
    public interface IHud
    {
        /// <summary>Padanan hud.pasang(dunia, ui, kamera, tampilan).</summary>
        void Pasang(Dunia dunia, RectTransform ui, KameraRts kamera, Modul tampilan);

        /// <summary>Padanan hud.kilat_putih(lama): layar putih penuh lalu memudar dalam <paramref name="lama"/> detik.</summary>
        void KilatPutih(float lama);
    }
}
