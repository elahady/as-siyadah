using AsSiyadah.Inti;
using NUnit.Framework;
using UnityEngine;

namespace AsSiyadah.Tests
{
    /// <summary>Menu jeda: buka menjeda waktu, tutup memulihkannya, dan tidak dibuat otomatis di mode batch.</summary>
    public class UjiMenuJeda
    {
        private MenuJeda _menu;

        [TearDown]
        public void Bersihkan()
        {
            Time.timeScale = 1f;
            if (_menu != null) Object.DestroyImmediate(_menu.gameObject);
            _menu = null;
        }

        [Test]
        public void BukaMenjedaWaktuDanTutupMemulihkan()
        {
            Time.timeScale = 1f;
            _menu = MenuJeda.Buat();
            Assert.IsFalse(MenuJeda.Terbuka);
            _menu.Buka();
            Assert.IsTrue(MenuJeda.Terbuka);
            Assert.AreEqual(0f, Time.timeScale);
            _menu.Tutup();
            Assert.IsFalse(MenuJeda.Terbuka);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void BukaDuaKaliTidakMerusakSkalaWaktu()
        {
            Time.timeScale = 1f;
            _menu = MenuJeda.Buat();
            _menu.Buka();
            _menu.Buka();
            _menu.Tutup();
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void TidakDibuatOtomatisDiModeBatch()
        {
            if (!Application.isBatchMode) Assert.Ignore("Hanya berlaku di mode batch.");
            Layar.Pasang();
            Assert.IsNull(Object.FindAnyObjectByType<MenuJeda>());
        }
    }
}
