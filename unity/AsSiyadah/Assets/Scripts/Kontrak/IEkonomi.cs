using AsSiyadah.Inti;

namespace AsSiyadah.Kontrak
{
    /// <summary>Kontrak modul ekonomi (padanan ekonomi.gd). Pemilik: agent ekonomi; boleh menambah anggota, tidak mengubah yang ada.</summary>
    public interface IEkonomi
    {
        /// <summary>Menyuruh unit mengumpulkan dari sumber (padanan suruh_kumpul).</summary>
        void SuruhKumpul(Unit unit, SumberDaya sumber);
    }
}
