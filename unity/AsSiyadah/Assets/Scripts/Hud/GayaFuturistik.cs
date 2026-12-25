using System.Collections.Generic;
using AsSiyadah.Inti;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AsSiyadah.Tampilan
{
    /// <summary>
    /// Gaya UI futuristik bersama (acuan: <c>docs/referensi-ui/</c>). Satu tempat untuk palet, huruf Rajdhani, sprite bingkai bersudut
    /// dipotong (dibuat dengan kode, 9-irisan, cache satu kali), ikon, dan pembangun siap pakai yang dipakai semua layar.
    /// Dokumentasi API dan ukuran sprite: <c>docs/status-unity/ui-gaya.md</c>. Teks game tetap berbahasa Indonesia.
    /// </summary>
    public static partial class GayaFuturistik
    {
        // ------------------------------------------------------------------ palet (papan gaya)

        public static readonly Color Navy = Hex("0A1128");
        public static readonly Color Grafit = Hex("141A26");
        public static readonly Color Slate = Hex("223042");
        public static readonly Color Cyan = Hex("00E5FF");
        public static readonly Color Amber = Hex("FF9F00");
        public static readonly Color Merah = Hex("FF2B44");
        public static readonly Color Teks = Hex("E8F4F8");
        public static readonly Color Redup = Hex("6B7C88");
        /// <summary>Emas pucat untuk judul (tepi atas judul menu jeda).</summary>
        public static readonly Color JudulEmas = Hex("FFE9B8");

        public static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            return c;
        }

        public static Color DenganAlfa(Color c, float a) => new Color(c.r, c.g, c.b, a);

        // ------------------------------------------------------------------ jenis

        public enum JenisTombol { Grafit, Utama, Bahaya }
        public enum Keadaan { Normal, Sorot, Tekan, Mati }
        public enum JenisPanel { Kaca, Grafit, Tooltip, BilahJudul, Minimap, Kartu }
        public enum Bobot { Reguler, Sedang, SemiTebal, Tebal }
        public enum WarnaBilah { Cyan, Amber, Merah }

        // ------------------------------------------------------------------ huruf

        private static readonly Font[] _huruf = new Font[4];
        private static readonly string[] _namaHuruf = { "Rajdhani-Regular", "Rajdhani-Medium", "Rajdhani-SemiBold", "Rajdhani-Bold" };
        private static Font _cadangan;

        /// <summary>Huruf Rajdhani (dimuat dari Resources, tanpa internet). Bila berkas hilang, huruf bawaan Unity.</summary>
        public static Font Huruf(Bobot bobot = Bobot.Sedang)
        {
            int i = (int)bobot;
            if (_huruf[i] != null) return _huruf[i];
            var f = Resources.Load<Font>("Fonts/" + _namaHuruf[i]);
            if (f == null)
            {
                if (_cadangan == null) _cadangan = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _cadangan;
            }
            _huruf[i] = f;
            return f;
        }

        /// <summary>true bila keempat huruf Rajdhani berhasil dimuat (dipakai uji).</summary>
        public static bool HurufTermuat()
        {
            for (int i = 0; i < 4; i++)
                if (Resources.Load<Font>("Fonts/" + _namaHuruf[i]) == null) return false;
            return true;
        }

        // ------------------------------------------------------------------ sprite (cache)

        private static readonly Dictionary<string, Sprite> _simpan = new Dictionary<string, Sprite>();

        private static Sprite Simpan(string kunci, System.Func<Sprite> buat)
        {
            if (_simpan.TryGetValue(kunci, out var ada) && ada != null) return ada;
            var s = buat();
            _simpan[kunci] = s;
            return s;
        }

        /// <summary>Buang semua sprite cache (uji).</summary>
        public static void KosongkanCache() => _simpan.Clear();

        private static PembuatSprite.Resep Dasar() => new PembuatSprite.Resep
        {
            Garis = 1.2f,
            Potong = new Vector4(5, 5, 5, 5),
            TebalSudut = 2.2f,
        };

        /// <summary>Sprite 9-irisan sebuah tombol. Ukuran irisan: lihat dokumen (≈ 15 satuan); tombol lebih kecil dari 30 satuan dipadatkan.</summary>
        public static Sprite SpriteTombol(JenisTombol jenis, Keadaan keadaan)
        {
            return Simpan("tombol_" + jenis + "_" + keadaan, () => PembuatSprite.Bingkai(ResepTombol(jenis, keadaan), "Tombol" + jenis + keadaan));
        }

        private static PembuatSprite.Resep ResepTombol(JenisTombol jenis, Keadaan k)
        {
            var r = Dasar();
            if (k == Keadaan.Mati)
            {
                r.Isi = new Color(0.07f, 0.08f, 0.10f, 0.75f);
                r.IsiAtas = new Color(0.09f, 0.10f, 0.12f, 0.75f);
                r.Tepi = new Color(0.25f, 0.30f, 0.35f, 0.55f);
                r.Dalam = new Color(0.25f, 0.30f, 0.35f, 0.2f);
                r.JarakDalam = 2.6f;
                return r;
            }
            switch (jenis)
            {
                case JenisTombol.Utama:
                    r.Isi = new Color(0.0f, 0.20f, 0.27f, 0.90f);
                    r.IsiAtas = new Color(0.0f, 0.34f, 0.43f, 0.92f);
                    r.Tepi = DenganAlfa(Cyan, 0.95f);
                    r.Dalam = DenganAlfa(Cyan, 0.22f);
                    r.JarakDalam = 2.6f;
                    r.Glow = DenganAlfa(Cyan, 0.30f);
                    r.LebarGlow = 5f;
                    r.Sudut = Cyan;
                    r.PanjangSudut = 8f;
                    if (k == Keadaan.Sorot)
                    {
                        r.Isi = new Color(0.0f, 0.30f, 0.38f, 0.94f);
                        r.IsiAtas = new Color(0.02f, 0.46f, 0.56f, 0.95f);
                        r.Glow = DenganAlfa(Cyan, 0.55f);
                        r.LebarGlow = 7f;
                        r.Sudut = Color.white;
                    }
                    else if (k == Keadaan.Tekan)
                    {
                        r.Isi = new Color(0.0f, 0.70f, 0.82f, 0.97f);
                        r.IsiAtas = new Color(0.25f, 0.92f, 1.0f, 0.97f);
                        r.Dalam = new Color(1, 1, 1, 0.35f);
                        r.Sudut = Color.white;
                    }
                    break;
                case JenisTombol.Bahaya:
                    r.Isi = new Color(0.26f, 0.04f, 0.08f, 0.90f);
                    r.IsiAtas = new Color(0.36f, 0.06f, 0.11f, 0.92f);
                    r.Tepi = DenganAlfa(Merah, 0.95f);
                    r.Dalam = DenganAlfa(Merah, 0.22f);
                    r.JarakDalam = 2.6f;
                    r.Glow = DenganAlfa(Merah, 0.28f);
                    r.LebarGlow = 5f;
                    r.Sudut = Merah;
                    r.PanjangSudut = 8f;
                    r.Hatch = DenganAlfa(Merah, 0.55f);
                    r.LebarHatch = 3.5f;
                    r.PanjangHatch = 14f;
                    if (k == Keadaan.Sorot)
                    {
                        r.Isi = new Color(0.40f, 0.06f, 0.12f, 0.94f);
                        r.IsiAtas = new Color(0.52f, 0.09f, 0.16f, 0.95f);
                        r.Glow = DenganAlfa(Merah, 0.55f);
                        r.LebarGlow = 7f;
                        r.Sudut = new Color(1f, 0.7f, 0.74f);
                    }
                    else if (k == Keadaan.Tekan)
                    {
                        r.Isi = new Color(0.85f, 0.12f, 0.22f, 0.97f);
                        r.IsiAtas = new Color(1f, 0.30f, 0.40f, 0.97f);
                        r.Sudut = Color.white;
                    }
                    break;
                default:   // Grafit
                    r.Isi = new Color(0.08f, 0.12f, 0.18f, 0.92f);
                    r.IsiAtas = new Color(0.13f, 0.19f, 0.26f, 0.92f);
                    r.Tepi = new Color(0.33f, 0.47f, 0.58f, 0.95f);
                    r.Dalam = new Color(0.33f, 0.47f, 0.58f, 0.28f);
                    r.JarakDalam = 2.6f;
                    r.Sudut = new Color(0.55f, 0.72f, 0.82f, 0.95f);
                    r.PanjangSudut = 7f;
                    if (k == Keadaan.Sorot)
                    {
                        r.Isi = new Color(0.09f, 0.20f, 0.28f, 0.95f);
                        r.IsiAtas = new Color(0.12f, 0.28f, 0.37f, 0.95f);
                        r.Tepi = DenganAlfa(Cyan, 0.95f);
                        r.Dalam = DenganAlfa(Cyan, 0.25f);
                        r.Glow = DenganAlfa(Cyan, 0.40f);
                        r.LebarGlow = 6f;
                        r.Sudut = Cyan;
                        r.PanjangSudut = 8f;
                    }
                    else if (k == Keadaan.Tekan)
                    {
                        r.Isi = new Color(0.0f, 0.70f, 0.82f, 0.97f);
                        r.IsiAtas = new Color(0.25f, 0.92f, 1.0f, 0.97f);
                        r.Tepi = DenganAlfa(Cyan, 1f);
                        r.Dalam = new Color(1, 1, 1, 0.35f);
                        r.Sudut = Color.white;
                    }
                    break;
            }
            return r;
        }

        /// <summary>Sprite 9-irisan panel (kaca, grafit, tooltip, bilah judul, bingkai minimap, kartu ikon).</summary>
        public static Sprite SpritePanel(JenisPanel jenis)
        {
            return Simpan("panel_" + jenis, () => PembuatSprite.Bingkai(ResepPanel(jenis), "Panel" + jenis));
        }

        private static PembuatSprite.Resep ResepPanel(JenisPanel jenis)
        {
            var r = Dasar();
            switch (jenis)
            {
                case JenisPanel.Grafit:
                    r.Isi = new Color(0.07f, 0.09f, 0.14f, 0.92f);
                    r.IsiAtas = new Color(0.09f, 0.12f, 0.18f, 0.92f);
                    r.Tepi = new Color(0.25f, 0.37f, 0.50f, 0.85f);
                    r.Potong = new Vector4(6, 6, 6, 6);
                    break;
                case JenisPanel.Tooltip:
                    r.Isi = new Color(0.04f, 0.08f, 0.15f, 0.96f);
                    r.IsiAtas = new Color(0.07f, 0.12f, 0.21f, 0.96f);
                    r.Tepi = DenganAlfa(Cyan, 0.9f);
                    r.Potong = new Vector4(8, 8, 8, 8);
                    r.Sudut = DenganAlfa(Amber, 1f);
                    r.PanjangSudut = 11f;
                    r.Glow = DenganAlfa(Cyan, 0.18f);
                    r.LebarGlow = 5f;
                    break;
                case JenisPanel.BilahJudul:
                    r.Isi = new Color(0.10f, 0.17f, 0.25f, 0.95f);
                    r.IsiAtas = new Color(0.14f, 0.23f, 0.33f, 0.95f);
                    r.Tepi = DenganAlfa(Cyan, 0.7f);
                    r.Potong = new Vector4(8, 8, 0, 0);
                    r.Sudut = DenganAlfa(Amber, 1f);
                    r.PanjangSudut = 10f;
                    break;
                case JenisPanel.Minimap:
                    r.Isi = new Color(0.03f, 0.06f, 0.11f, 0.96f);
                    r.IsiAtas = new Color(0.05f, 0.09f, 0.15f, 0.96f);
                    r.Tepi = DenganAlfa(Cyan, 0.75f);
                    r.Potong = new Vector4(11, 11, 11, 11);
                    r.Sudut = DenganAlfa(Amber, 1f);
                    r.PanjangSudut = 16f;
                    r.Dalam = DenganAlfa(Cyan, 0.25f);
                    r.JarakDalam = 3.2f;
                    r.Glow = DenganAlfa(Cyan, 0.20f);
                    r.LebarGlow = 6f;
                    break;
                case JenisPanel.Kartu:
                    r.Isi = new Color(0.05f, 0.11f, 0.17f, 0.88f);
                    r.IsiAtas = new Color(0.07f, 0.15f, 0.22f, 0.88f);
                    r.Tepi = new Color(0.22f, 0.42f, 0.52f, 0.9f);
                    r.Potong = new Vector4(5, 5, 5, 5);
                    break;
                default:   // Kaca
                    r.Isi = new Color(0.04f, 0.07f, 0.13f, 0.84f);
                    r.IsiAtas = new Color(0.07f, 0.11f, 0.19f, 0.86f);
                    r.Tepi = DenganAlfa(Cyan, 0.60f);
                    r.Potong = new Vector4(10, 10, 10, 10);
                    r.Sudut = DenganAlfa(Amber, 1f);
                    r.PanjangSudut = 14f;
                    r.TebalSudut = 2.4f;
                    r.Dalam = DenganAlfa(Cyan, 0.16f);
                    r.JarakDalam = 3.2f;
                    r.Glow = DenganAlfa(Cyan, 0.16f);
                    r.LebarGlow = 6f;
                    break;
            }
            return r;
        }

        /// <summary>Sprite kartu ikon (tombol bangun) menurut keadaan; selalu 9-irisan.</summary>
        public static Sprite SpriteKartu(Keadaan keadaan)
        {
            return Simpan("kartu_" + keadaan, () =>
            {
                var r = ResepPanel(JenisPanel.Kartu);
                switch (keadaan)
                {
                    case Keadaan.Sorot:
                        r.Isi = new Color(0.07f, 0.20f, 0.28f, 0.94f);
                        r.IsiAtas = new Color(0.10f, 0.28f, 0.38f, 0.94f);
                        r.Tepi = DenganAlfa(Cyan, 0.95f);
                        r.Glow = DenganAlfa(Cyan, 0.40f);
                        r.LebarGlow = 6f;
                        r.Sudut = Cyan;
                        r.PanjangSudut = 8f;
                        break;
                    case Keadaan.Tekan:
                        r.Isi = new Color(0.0f, 0.45f, 0.55f, 0.96f);
                        r.IsiAtas = new Color(0.1f, 0.6f, 0.7f, 0.96f);
                        r.Tepi = DenganAlfa(Cyan, 1f);
                        r.Sudut = Color.white;
                        r.PanjangSudut = 8f;
                        break;
                    case Keadaan.Mati:
                        r.Isi = new Color(0.07f, 0.08f, 0.10f, 0.80f);
                        r.IsiAtas = new Color(0.09f, 0.10f, 0.12f, 0.80f);
                        r.Tepi = new Color(0.25f, 0.30f, 0.35f, 0.6f);
                        break;
                }
                return PembuatSprite.Bingkai(r, "Kartu" + keadaan);
            });
        }

        /// <summary>Sprite kartu bangun khusus kelompok "Bangunan khas": tepi amber.</summary>
        public static Sprite SpriteKartuKhas(Keadaan keadaan)
        {
            return Simpan("kartukhas_" + keadaan, () =>
            {
                var r = ResepPanel(JenisPanel.Kartu);
                r.Tepi = DenganAlfa(Amber, keadaan == Keadaan.Mati ? 0.4f : 0.85f);
                r.Sudut = DenganAlfa(Amber, keadaan == Keadaan.Mati ? 0.4f : 1f);
                r.PanjangSudut = 8f;
                if (keadaan == Keadaan.Sorot)
                {
                    r.Isi = new Color(0.20f, 0.16f, 0.07f, 0.94f);
                    r.IsiAtas = new Color(0.28f, 0.22f, 0.09f, 0.94f);
                    r.Glow = DenganAlfa(Amber, 0.4f);
                    r.LebarGlow = 6f;
                }
                else if (keadaan == Keadaan.Tekan)
                {
                    r.Isi = new Color(0.55f, 0.36f, 0.0f, 0.96f);
                    r.IsiAtas = new Color(0.75f, 0.5f, 0.05f, 0.96f);
                }
                else if (keadaan == Keadaan.Mati)
                {
                    r.Isi = new Color(0.08f, 0.08f, 0.09f, 0.8f);
                    r.IsiAtas = new Color(0.1f, 0.1f, 0.11f, 0.8f);
                }
                else
                {
                    r.Isi = new Color(0.12f, 0.11f, 0.08f, 0.9f);
                    r.IsiAtas = new Color(0.17f, 0.15f, 0.09f, 0.9f);
                }
                return PembuatSprite.Bingkai(r, "KartuKhas" + keadaan);
            });
        }

        /// <summary>Latar bilah progres (9-irisan, tinggi nyaman 10-16 satuan).</summary>
        public static Sprite SpriteLandasBilah() => Simpan("bilah_landas", () =>
        {
            var r = new PembuatSprite.Resep
            {
                Isi = new Color(0.02f, 0.05f, 0.09f, 0.95f),
                Tepi = new Color(0.2f, 0.45f, 0.55f, 0.9f),
                Garis = 1f,
                Potong = new Vector4(3, 3, 3, 3),
            };
            return PembuatSprite.Bingkai(r, "LandasBilah");
        });

        /// <summary>Isi bilah progres menurut warna.</summary>
        public static Sprite SpriteIsiBilah(WarnaBilah warna) => Simpan("bilah_isi_" + warna, () =>
        {
            var dasar = warna == WarnaBilah.Amber ? Amber : warna == WarnaBilah.Merah ? Merah : Cyan;
            var r = new PembuatSprite.Resep
            {
                Isi = new Color(dasar.r * 0.75f, dasar.g * 0.75f, dasar.b * 0.75f, 0.97f),
                IsiAtas = new Color(Mathf.Lerp(dasar.r, 1f, 0.45f), Mathf.Lerp(dasar.g, 1f, 0.45f), Mathf.Lerp(dasar.b, 1f, 0.45f), 0.97f),
                Potong = new Vector4(2, 2, 2, 2),
            };
            return PembuatSprite.Bingkai(r, "IsiBilah" + warna);
        });

        /// <summary>Garis serong tipis (tile) untuk di atas isi bilah.</summary>
        public static Sprite SpriteSerong() => Simpan("serong", () => PembuatSprite.Serong(new Color(1, 1, 1, 0.22f), "Serong"));

        /// <summary>Cahaya lembut 9-irisan yang meluruh keluar 10 satuan dari tepi elemen.</summary>
        public static Sprite SpriteCahaya(Color warna)
        {
            string k = "cahaya_" + ColorUtility.ToHtmlStringRGBA(warna);
            return Simpan(k, () => PembuatSprite.Cahaya(warna, "Cahaya"));
        }

        /// <summary>Penanda sudut berbentuk L (bracket) 16x16 satuan: sudut kiri-atas; balik dengan skala -1 untuk sudut lain.</summary>
        public static Sprite SpriteSudut() => Simpan("sudut", () =>
        {
            var l = new PembuatSprite.Lukis(64);
            // Lengan 48 texel (12 satuan), tebal 8 texel (2 satuan), sudut kiri-atas (y ke atas).
            l.Kotak(0, 64 - 8, 48, 64, 0, true);
            l.Kotak(0, 64 - 48, 8, 64, 0, true);
            return l.Jadi(Color.white, "Sudut");
        });

        // ------------------------------------------------------------------ ikon

        /// <summary>Ikon bahan (garis dari papan gaya): pangan, kayu, emas, batu, minyak, uranium. null bila tak dikenal.</summary>
        public static Sprite IkonBahan(string bahan) => MuatIkon("bahan-" + bahan);

        /// <summary>
        /// Ikon bangunan menurut kunci <c>Data.Bangunan</c>: rumah, barak, bengkel, menara, tembok dari mockup; bangunan khas (landmark)
        /// memakai satu ikon khas; balai kota ikon garis prosedural. null untuk kunci lain.
        /// </summary>
        public static Sprite IkonBangunan(string jenis)
        {
            if (string.IsNullOrEmpty(jenis)) return null;
            if (jenis == "balai_kota") return IkonBalaiKota();
            if (jenis == "rumah" || jenis == "barak" || jenis == "bengkel" || jenis == "menara" || jenis == "tembok") return MuatIkon("bangunan-" + jenis);
            if (Data.Bangunan.CobaAmbil(jenis, out var d) && d.Landmark) return MuatIkon("bangunan-khas");
            return null;
        }

        private static readonly Dictionary<string, Sprite> _ikon = new Dictionary<string, Sprite>();

        private static Sprite MuatIkon(string nama)
        {
            if (_ikon.TryGetValue(nama, out var ada) && ada != null) return ada;
            var s = Resources.Load<Sprite>("Ikon/" + nama);
            if (s != null) _ikon[nama] = s;
            return s;
        }

        /// <summary>true bila semua ikon dari referensi termuat sebagai Sprite (dipakai uji).</summary>
        public static bool IkonTermuat()
        {
            foreach (var b in Data.Bahan) if (IkonBahan(b) == null) return false;
            foreach (var j in new[] { "rumah", "barak", "bengkel", "menara", "tembok", "alun_alun" }) if (IkonBangunan(j) == null) return false;
            return true;
        }

        /// <summary>Ikon penduduk (dua orang), putih agar bisa diberi warna lewat Image.color.</summary>
        public static Sprite IkonPenduduk() => Simpan("ikon_pop", () =>
        {
            var l = new PembuatSprite.Lukis(64);
            l.Cakram(new Vector2(22, 42), 8f).Garis(new Vector2(12, 20), new Vector2(32, 20), 18f);
            l.Cakram(new Vector2(45, 44), 7f).Garis(new Vector2(37, 24), new Vector2(53, 24), 15f);
            return l.Jadi(Color.white, "Pop");
        });

        /// <summary>Ikon gembok (tombol terkunci), putih agar bisa diberi warna lewat Image.color.</summary>
        public static Sprite IkonGembok() => Simpan("ikon_gembok", () =>
        {
            var l = new PembuatSprite.Lukis(64);
            l.Cincin(new Vector2(32, 38), 11f, 6f);                // busur gembok
            l.Kotak(13, 6, 51, 34, 0, true);                       // badan
            return l.Jadi(Color.white, "Gembok");
        });

        /// <summary>Ikon balai kota: atap segitiga di atas tiga tiang dengan bendera, garis cyan.</summary>
        public static Sprite IkonBalaiKota() => Simpan("ikon_balai", () =>
        {
            var l = new PembuatSprite.Lukis(64);
            l.Garis(new Vector2(8, 12), new Vector2(56, 12), 4f);                                    // alas
            l.Poligon(3.5f, true, new Vector2(10, 24), new Vector2(54, 24), new Vector2(32, 42));    // atap segitiga
            for (int i = 0; i < 3; i++)
            {
                float x = 18 + i * 14;
                l.Garis(new Vector2(x, 12), new Vector2(x, 24), 4f);
            }
            l.Garis(new Vector2(32, 42), new Vector2(32, 56), 3f);                                   // tiang bendera
            l.Poligon(3f, false, new Vector2(32, 56), new Vector2(43, 52), new Vector2(32, 48));
            return l.Jadi(Cyan, "Balai");
        });

        // ------------------------------------------------------------------ pembangun dasar

        private static RectTransform Anak(string nama, Transform induk)
        {
            var go = new GameObject(nama, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(induk, false);
            return rt;
        }

        /// <summary>Regangkan sebuah RectTransform memenuhi induknya (offset 0).</summary>
        public static void Penuhi(RectTransform rt, float lahir = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(lahir, lahir);
            rt.offsetMax = new Vector2(-lahir, -lahir);
        }

        /// <summary>Pasang sprite panel 9-irisan ke sebuah RectTransform (menambah Image bila belum ada). Tidak menerima klik kecuali diminta.</summary>
        public static Image Panel(RectTransform rt, JenisPanel jenis = JenisPanel.Kaca, bool terimaKlik = false)
        {
            var gambar = rt.GetComponent<Image>();
            if (gambar == null) gambar = rt.gameObject.AddComponent<Image>();
            gambar.sprite = SpritePanel(jenis);
            gambar.type = Image.Type.Sliced;
            gambar.color = Color.white;
            gambar.raycastTarget = terimaKlik;
            return gambar;
        }

        /// <summary>Buat panel anak baru di <paramref name="induk"/> berukuran <paramref name="ukuran"/> (jangkar tengah).</summary>
        public static RectTransform BuatPanel(RectTransform induk, string nama, Vector2 ukuran, JenisPanel jenis = JenisPanel.Kaca, bool terimaKlik = true)
        {
            var rt = Anak(nama, induk);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = ukuran;
            Panel(rt, jenis, terimaKlik);
            return rt;
        }

        /// <summary>Label (legacy Text) berhuruf Rajdhani tanpa garis tepi. Tidak menerima klik.</summary>
        public static Text Label(RectTransform induk, string nama, int ukuran = 16, Bobot bobot = Bobot.Sedang, Color? warna = null,
            TextAnchor rata = TextAnchor.UpperLeft)
        {
            var rt = Anak(nama, induk);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Huruf(bobot);
            t.fontSize = ukuran;
            t.color = warna ?? Teks;
            t.alignment = rata;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            return t;
        }

        /// <summary>Terapkan huruf Rajdhani dan tanpa garis tepi pada label yang sudah ada (milik modul lain).</summary>
        public static void GayaiLabel(Text t, Bobot bobot, Color warna, int? ukuran = null, bool hilangkanGaris = true)
        {
            if (t == null) return;
            t.font = Huruf(bobot);
            t.color = warna;
            if (ukuran.HasValue) t.fontSize = ukuran.Value;
            if (hilangkanGaris)
            {
                var garis = t.GetComponent<Outline>();
                if (garis != null) garis.enabled = false;
            }
        }

        /// <summary>
        /// Judul layar: huruf Rajdhani Bold berwarna emas pucat dengan garis amber bertakik di bawahnya (seperti "JEDA" di referensi).
        /// Mengembalikan teksnya; garis ada di anak "GarisJudul".
        /// </summary>
        public static Text Judul(RectTransform induk, string teks, int ukuran = 34, bool garisAmber = true, string nama = "Judul")
        {
            var t = Label(induk, nama, ukuran, Bobot.Tebal, JudulEmas, TextAnchor.MiddleCenter);
            t.text = teks.ToUpperInvariant();
            if (garisAmber)
            {
                var rt = Anak("GarisJudul", t.rectTransform);
                rt.anchorMin = new Vector2(0.5f, 0f);
                rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0, -2);
                rt.sizeDelta = new Vector2(260, 6);
                var tengah = Anak("Tengah", rt);
                tengah.anchorMin = new Vector2(0.18f, 0.5f);
                tengah.anchorMax = new Vector2(0.82f, 0.5f);
                tengah.sizeDelta = new Vector2(0, 2f);
                tengah.offsetMin = new Vector2(0, -1);
                tengah.offsetMax = new Vector2(0, 1);
                var gt = tengah.gameObject.AddComponent<Image>();
                gt.color = DenganAlfa(Amber, 0.95f);
                gt.raycastTarget = false;
                for (int i = 0; i < 2; i++)
                {
                    var sayap = Anak(i == 0 ? "SayapKiri" : "SayapKanan", rt);
                    sayap.anchorMin = new Vector2(i == 0 ? 0f : 0.82f, 0.5f);
                    sayap.anchorMax = new Vector2(i == 0 ? 0.18f : 1f, 0.5f);
                    sayap.offsetMin = new Vector2(0, -0.5f);
                    sayap.offsetMax = new Vector2(0, 0.5f);
                    var gs = sayap.gameObject.AddComponent<Image>();
                    gs.color = DenganAlfa(Amber, 0.55f);
                    gs.raycastTarget = false;
                }
            }
            return t;
        }

        /// <summary>
        /// Tombol bergaya (4 keadaan: normal, sorot, ditekan, mati). <paramref name="ukuran"/> memakai jangkar tengah-atas bila induk ber-layout;
        /// atur sendiri jangkar sesudahnya. Teks huruf Rajdhani SemiBold kapital kecil.
        /// </summary>
        public static Button Tombol(RectTransform induk, string teks, JenisTombol jenis, Vector2 ukuran, UnityAction klik, string nama = "Tombol", int hurufUkuran = 0)
        {
            var rt = Anak(nama, induk);
            rt.sizeDelta = ukuran;
            var gambar = rt.gameObject.AddComponent<Image>();
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = gambar;
            int fs = hurufUkuran > 0 ? hurufUkuran : (ukuran.y >= 46f ? 24 : ukuran.y >= 36f ? 20 : 17);
            var t = Label(rt, "Teks", fs, Bobot.SemiTebal, Teks, TextAnchor.MiddleCenter);
            t.text = teks;
            Penuhi(t.rectTransform);
            t.rectTransform.offsetMin = new Vector2(6, 0);
            t.rectTransform.offsetMax = new Vector2(-6, 0);
            if (klik != null) b.onClick.AddListener(klik);
            TerapkanTombol(b, jenis);
            return b;
        }

        /// <summary>
        /// Terapkan gaya tombol ke Button yang sudah ada (Image sebagai targetGraphic; teks anak dipakai untuk warna keadaan).
        /// Aman dipanggil berulang. Mengembalikan komponen keadaan (null bila tombol bergaya sendiri dengan grafik bukan Image).
        /// </summary>
        public static TombolFuturistik TerapkanTombol(Button b, JenisTombol jenis = JenisTombol.Grafit)
        {
            if (b == null) return null;
            var ada = b.GetComponent<TombolFuturistik>();
            if (ada != null) return ada;
            // Tombol bergaya sendiri (grafik bukan Image, mis. BingkaiSudut milik DialogHasil/DialogKonfirmasi): jangan ditimpa
            // (Graphic kedua tak bisa dipasang di GameObject yang sama).
            var graf = b.targetGraphic != null ? b.targetGraphic : b.GetComponent<Graphic>();
            if (graf != null && !(graf is Image)) return null;
            var gambar = graf as Image;
            if (gambar == null) gambar = b.gameObject.AddComponent<Image>();
            gambar.sprite = SpriteTombol(jenis, Keadaan.Normal);
            gambar.type = Image.Type.Sliced;
            gambar.color = Color.white;
            b.targetGraphic = gambar;
            b.transition = Selectable.Transition.SpriteSwap;
            b.spriteState = new SpriteState
            {
                highlightedSprite = SpriteTombol(jenis, Keadaan.Sorot),
                pressedSprite = SpriteTombol(jenis, Keadaan.Tekan),
                selectedSprite = SpriteTombol(jenis, Keadaan.Normal),
                disabledSprite = SpriteTombol(jenis, Keadaan.Mati),
            };
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            var k = b.gameObject.AddComponent<TombolFuturistik>();
            k.Jenis = jenis;
            foreach (var t in b.GetComponentsInChildren<Text>(true))
            {
                t.font = Huruf(Bobot.SemiTebal);
                var garis = t.GetComponent<Outline>();
                if (garis != null) garis.enabled = false;
            }
            return k;
        }

        /// <summary>Penanda sudut (bracket) di keempat pojok <paramref name="rt"/>, warna <paramref name="warna"/>. Mengembalikan wadahnya ("Sudut").</summary>
        public static RectTransform PasangSudut(RectTransform rt, Color warna, float ukuran = 14f, float jarak = 0f)
        {
            var wadah = Anak("Sudut", rt);
            Penuhi(wadah);
            for (int i = 0; i < 4; i++)
            {
                var s = Anak("S" + i, wadah);
                bool kanan = i == 1 || i == 2, bawah = i >= 2;
                s.anchorMin = s.anchorMax = new Vector2(kanan ? 1f : 0f, bawah ? 0f : 1f);
                s.pivot = new Vector2(0.5f, 0.5f);
                s.sizeDelta = new Vector2(ukuran, ukuran);
                s.anchoredPosition = new Vector2((kanan ? -1f : 1f) * (jarak + ukuran * 0.5f), (bawah ? 1f : -1f) * (jarak + ukuran * 0.5f));
                s.localScale = new Vector3(kanan ? -1f : 1f, bawah ? -1f : 1f, 1f);
                var g = s.gameObject.AddComponent<Image>();
                g.sprite = SpriteSudut();
                g.color = warna;
                g.raycastTarget = false;
            }
            return wadah;
        }

        /// <summary>Cahaya tipis di belakang sebuah elemen (anak pertama), melampaui tepinya sejauh ~10 satuan.</summary>
        public static Image GlowTipis(RectTransform rt, Color warna)
        {
            var g = Anak("Cahaya", rt);
            g.SetAsFirstSibling();
            g.anchorMin = Vector2.zero;
            g.anchorMax = Vector2.one;
            g.offsetMin = new Vector2(-10, -10);
            g.offsetMax = new Vector2(10, 10);
            var im = g.gameObject.AddComponent<Image>();
            im.sprite = SpriteCahaya(warna);
            im.type = Image.Type.Sliced;
            im.raycastTarget = false;
            return im;
        }

        /// <summary>Garis pembatas cyan dengan berlian di tengah dan takik amber (lebar mengikuti induk).</summary>
        public static RectTransform Pembatas(RectTransform induk, string nama = "Pembatas", bool berlian = true)
        {
            var rt = Anak(nama, induk);
            rt.anchorMin = new Vector2(0, 0.5f);
            rt.anchorMax = new Vector2(1, 0.5f);
            rt.sizeDelta = new Vector2(0, 10);
            var garis = Anak("Garis", rt);
            garis.anchorMin = new Vector2(0, 0.5f);
            garis.anchorMax = new Vector2(1, 0.5f);
            garis.offsetMin = new Vector2(0, -0.75f);
            garis.offsetMax = new Vector2(0, 0.75f);
            var gi = garis.gameObject.AddComponent<Image>();
            gi.color = DenganAlfa(Cyan, 0.65f);
            gi.raycastTarget = false;
            if (berlian)
            {
                var b = Anak("Berlian", rt);
                b.anchorMin = b.anchorMax = new Vector2(0.5f, 0.5f);
                b.sizeDelta = new Vector2(7, 7);
                b.localRotation = Quaternion.Euler(0, 0, 45f);
                var bi = b.gameObject.AddComponent<Image>();
                bi.color = Cyan;
                bi.raycastTarget = false;
                for (int i = 0; i < 2; i++)
                {
                    var t = Anak(i == 0 ? "TakikKiri" : "TakikKanan", rt);
                    t.anchorMin = t.anchorMax = new Vector2(0.5f, 0.5f);
                    t.sizeDelta = new Vector2(34, 1.5f);
                    t.anchoredPosition = new Vector2((i == 0 ? -1f : 1f) * 30f, 0);
                    var ti = t.gameObject.AddComponent<Image>();
                    ti.color = DenganAlfa(Amber, 0.9f);
                    ti.raycastTarget = false;
                }
            }
            return rt;
        }

        // ------------------------------------------------------------------ tooltip

        /// <summary>
        /// Format isi tooltip: bila ada baris baru, baris pertama menjadi judul (amber pucat, tebal) dan sisanya teks biasa.
        /// Teks harus dipakai pada Text ber-<c>supportRichText</c>.
        /// </summary>
        public static string FormatTooltip(string teks)
        {
            if (string.IsNullOrEmpty(teks)) return "";
            int i = teks.IndexOf('\n');
            if (i < 0) return teks;
            return "<b><color=#FFD27A>" + teks.Substring(0, i) + "</color></b>" + teks.Substring(i);
        }

        /// <summary>
        /// Tooltip bergaya: panel + teks. Ukuran dihitung dari teks (bungkus pada <paramref name="lebarMaks"/>). Jangkar kiri-bawah induk,
        /// pivot kiri-atas, atur <c>anchoredPosition</c> sendiri. Sembunyi (<c>SetActive(false)</c>) sampai dipanggil <see cref="Tampil"/>.
        /// </summary>
        public sealed class TooltipGaya
        {
            public RectTransform Akar;
            public Text Isi;
            public float LebarMaks = 400f;

            /// <summary>Isi teks dan hitung ukuran; mengembalikan ukuran panel. Belum mengaktifkan.</summary>
            public Vector2 Isikan(string teks)
            {
                Isi.horizontalOverflow = HorizontalWrapMode.Overflow;
                Isi.text = FormatTooltip(teks);
                float lebar = Mathf.Min(Isi.preferredWidth, LebarMaks);
                Isi.horizontalOverflow = HorizontalWrapMode.Wrap;
                var rt = Isi.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
                rt.pivot = new Vector2(0, 1);
                rt.anchoredPosition = new Vector2(12, -8);
                rt.sizeDelta = new Vector2(lebar, 10);
                float tinggi = Mathf.Max(Isi.preferredHeight, Isi.fontSize);
                rt.sizeDelta = new Vector2(lebar, tinggi);
                var ukuran = new Vector2(lebar + 24, tinggi + 16);
                Akar.sizeDelta = ukuran;
                return ukuran;
            }
        }

        public static TooltipGaya Tooltip(RectTransform induk, string nama = "Petunjuk", int hurufUkuran = 15)
        {
            var rt = Anak(nama, induk);
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0, 1);
            Panel(rt, JenisPanel.Tooltip, false);
            var t = Label(rt, "Teks", hurufUkuran, Bobot.Sedang, Teks);
            rt.gameObject.SetActive(false);
            return new TooltipGaya { Akar = rt, Isi = t };
        }

        // ------------------------------------------------------------------ bilah progres

        /// <summary>Bilah progres bergaya (isi bergaris serong). Atur lewat <see cref="BilahGaya.Nilai"/> (0..1).</summary>
        public sealed class BilahGaya
        {
            public RectTransform Akar;
            public RectTransform Isi;
            public Text Teks;
            private float _nilai;

            public float Nilai
            {
                get => _nilai;
                set
                {
                    _nilai = Mathf.Clamp01(value);
                    Isi.anchorMax = new Vector2(_nilai, 1f);
                    Isi.gameObject.SetActive(_nilai > 0.001f);
                }
            }
        }

        /// <summary>Buat bilah progres di <paramref name="induk"/>; <paramref name="teks"/> opsional (di tengah, huruf kecil).</summary>
        public static BilahGaya BilahProgres(RectTransform induk, string nama, float nilai, WarnaBilah warna = WarnaBilah.Cyan, string teks = null)
        {
            var akar = Anak(nama, induk);
            akar.sizeDelta = new Vector2(200, 12);
            var landas = akar.gameObject.AddComponent<Image>();
            landas.sprite = SpriteLandasBilah();
            landas.type = Image.Type.Sliced;
            landas.raycastTarget = false;
            var isi = Anak("Isi", akar);
            isi.anchorMin = Vector2.zero;
            isi.anchorMax = new Vector2(1, 1);
            isi.offsetMin = new Vector2(1.5f, 1.5f);
            isi.offsetMax = new Vector2(-1.5f, -1.5f);
            var ii = isi.gameObject.AddComponent<Image>();
            ii.sprite = SpriteIsiBilah(warna);
            ii.type = Image.Type.Sliced;
            ii.raycastTarget = false;
            var serong = Anak("Serong", isi);
            Penuhi(serong);
            var si = serong.gameObject.AddComponent<Image>();
            si.sprite = SpriteSerong();
            si.type = Image.Type.Tiled;
            si.raycastTarget = false;
            var bilah = new BilahGaya { Akar = akar, Isi = isi };
            if (teks != null)
            {
                bilah.Teks = Label(akar, "Teks", 11, Bobot.SemiTebal, Teks, TextAnchor.MiddleCenter);
                bilah.Teks.text = teks;
                Penuhi(bilah.Teks.rectTransform);
            }
            // isi meregang menurut nilai: jangkar kanan = nilai (offset kanan tetap 0 supaya tepinya tepat)
            bilah.Nilai = nilai;
            return bilah;
        }
    }
}
