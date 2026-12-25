using AsSiyadah.Inti;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AsSiyadah
{
    /// <summary>
    /// Kamera RTS (padanan kamera.gd): geser (WASD/panah/tepi layar), putar (Q/E), zoom (roda mouse).
    /// Transform ini adalah "rig" di titik tanah yang dilihat; kamera sungguhan anak rig, berada di sisi +Z (pada yaw 0)
    /// menghadap -Z, miring 52 derajat. Posisi rig dibatasi dalam peta (+-50 m).
    /// Input: Input System baru (polling). Properti publik dapat diatur modul/uji (mis. GeserTepi = false saat uji).
    /// <para>Mode medan Jatim (<see cref="Luas"/>, otomatis bila <c>Sesi.Mode == Jatim</c>): zoom sampai <see cref="JarakMaksJatim"/> (±1500 m),
    /// sudut naik dari 52 ke 75 derajat saat menjauh, near/far clip ikut jarak (presisi kedalaman), batas geser menyempit ke tengah peta
    /// saat zoom jauh, dan Tab melompat ke "peta penuh". Perilaku arena tidak berubah sama sekali.</para>
    /// </summary>
    public sealed class KameraRts : MonoBehaviour
    {
        public const float LajuGeser = 1.0f;    // kali jarak kamera per detik
        public const float LajuPutar = 1.8f;    // radian per detik (sama dengan Godot)
        public const float JarakMin = 12f;
        public const float JarakMaks = 60f;     // arena
        public const float Sudut = 52f;         // derajat (arena, dan Jatim saat dekat)
        public const float Tepi = 8f;           // piksel layar

        /// <summary>Jarak zoom terjauh pada medan Jatim (tinggi pandang ±1450 m pada sudut 75 derajat).</summary>
        public const float JarakMaksJatim = 1500f;
        /// <summary>Sudut pandang (derajat) Jatim pada zoom terjauh.</summary>
        public const float SudutJauh = 75f;
        private const float JarakSudutAwal = 60f, JarakSudutAkhir = 1000f;
        private const float SisaGeserJauh = 0.35f;   // bagian setengah-bentang peta yang masih boleh digeser pada zoom terjauh

        public bool GeserTepi = true;
        /// <summary>Mode medan lebar (Jatim). Bawaan menurut <c>Sesi.Mode</c> saat kamera dibuat; uji boleh mengubahnya.</summary>
        public bool Luas;
        /// <summary>
        /// Batas posisi rig di bidang XZ (Rect.y = sumbu Z). Bawaan arena ±50 m persis lama; <see cref="Utama"/> mengisinya dari
        /// <c>Peta.BatasKamera</c> (Jatim: batas peta + 60 m).
        /// </summary>
        public Rect BatasGeser = new Rect(-Peta.Setengah, -Peta.Setengah, Peta.Setengah * 2f, Peta.Setengah * 2f);
        /// <summary>Kamera Unity sungguhan (anak rig).</summary>
        public Camera Kamera;
        public float Jarak = 32f;
        /// <summary>Goyangan layar (modul tampilan): geseran kamera dalam meter menurut sumbu kanan/atas kamera. Atur tiap bingkai.</summary>
        public Vector2 OffsetGetar;
        /// <summary>Arah rig (derajat, putar sumbu Y). 0 = kamera di sisi +Z menghadap -Z.</summary>
        public float Yaw
        {
            get => transform.eulerAngles.y;
            set => transform.rotation = Quaternion.Euler(0f, value, 0f);
        }

        private float _jarakSebelumPenuh;
        private Vector3 _posisiSebelumPenuh;
        private bool _petaPenuh;

        /// <summary>Jarak zoom terjauh yang berlaku sekarang (arena 60, Jatim 1500).</summary>
        public float JarakMaksSaatIni => Luas ? JarakMaksJatim : JarakMaks;
        /// <summary>Sudut pandang (derajat) yang berlaku sekarang: tetap 52 di arena, naik menurut jarak di Jatim.</summary>
        public float SudutSaatIni => Luas ? SudutUntukJarak(Jarak) : Sudut;
        /// <summary>True selama kamera berada di "peta penuh" (Tab).</summary>
        public bool PetaPenuhAktif => _petaPenuh;

        /// <summary>Sudut pandang Jatim: 52 derajat sampai jarak 60 m, lalu naik mulus ke 75 derajat pada ±1000 m ke atas.</summary>
        public static float SudutUntukJarak(float jarak)
        {
            float t = Mathf.Clamp01(Mathf.InverseLerp(JarakSudutAwal, JarakSudutAkhir, jarak));
            t = t * t * (3f - 2f * t);
            return Mathf.Lerp(Sudut, SudutJauh, t);
        }

        /// <summary>Jarak dekat kamera (near) Jatim: 0,3 m sampai jarak 150 m, naik ke 3 m pada 1500 m (rasio far/near terjaga, tanpa z-fighting).</summary>
        public static float NearUntukJarak(float jarak) => Mathf.Clamp(jarak * 0.002f, 0.3f, 3f);

        /// <summary>Jarak jauh kamera (far) Jatim: melewati titik tanah terjauh di layar (±1,3 x jarak pada sudut curam), maks 4000 m.</summary>
        public static float FarUntukJarak(float jarak) => Mathf.Clamp(jarak * 2f + 300f, 400f, 4000f);

        /// <summary>
        /// Batas posisi rig yang berlaku pada jarak tertentu. Arena: <paramref name="batas"/> apa adanya. Jatim: menyempit ke tengah peta
        /// (sampai 35% setengah-bentang pada zoom terjauh, mulai dari 300 m) karena pada zoom jauh seluruh peta sudah masuk layar
        /// dan menggeser ke tepi hanya menampilkan laut kosong.
        /// </summary>
        public static Rect BatasEfektif(Rect batas, float jarak, bool luas)
        {
            if (!luas) return batas;
            float t = Mathf.Clamp01(Mathf.InverseLerp(300f, JarakMaksJatim, jarak));
            float sisa = Mathf.Lerp(1f, SisaGeserJauh, t);
            var tengah = batas.center;
            var setengah = batas.size * (0.5f * sisa);
            return new Rect(tengah - setengah, setengah * 2f);
        }

        /// <summary>Jarak zoom yang memuat seluruh peta Jatim di layar (menurut rasio kamera), dijepit ke <see cref="JarakMaksJatim"/>.</summary>
        public static float JarakPetaPenuh(float rasio)
        {
            float tanSetengah = Mathf.Tan(25f * Mathf.Deg2Rad);   // FOV vertikal 50
            float perluLebar = Medan.Lebar / (2f * tanSetengah * Mathf.Max(rasio, 0.5f));
            float perluTinggi = Medan.Tinggi / (2f * tanSetengah);
            return Mathf.Min(Mathf.Max(perluLebar, perluTinggi) * 1.08f, JarakMaksJatim);
        }

        /// <summary>Titik tanah ke posisi rig yang sah (dijepit ke batas efektif pada jarak sekarang). Tinggi selalu 0.</summary>
        public Vector3 Jepit(Vector3 titik)
        {
            var b = BatasEfektif(BatasGeser, Jarak, Luas);
            return new Vector3(Mathf.Clamp(titik.x, b.xMin, b.xMax), 0f, Mathf.Clamp(titik.z, b.yMin, b.yMax));
        }

        /// <summary>Pindahkan rig ke titik tanah (dijepit ke batas). Dipakai minimap; membatalkan status peta penuh.</summary>
        public void KeTitik(Vector3 titik)
        {
            transform.position = Jepit(titik);
            _petaPenuh = false;
        }

        /// <summary>Peta penuh (Tab): lompat ke jarak yang memuat seluruh Jatim di tengah peta; panggilan kedua kembali ke jarak dan posisi semula. Hanya Jatim.</summary>
        public void PetaPenuh()
        {
            if (!Luas) return;
            if (_petaPenuh)
            {
                Jarak = _jarakSebelumPenuh;
                transform.position = Jepit(_posisiSebelumPenuh);
                _petaPenuh = false;
            }
            else
            {
                _jarakSebelumPenuh = Jarak;
                _posisiSebelumPenuh = transform.position;
                Jarak = JarakPetaPenuh(Kamera != null ? Kamera.aspect : 16f / 9f);
                var tengah = new Vector3(BatasGeser.center.x, 0f, BatasGeser.center.y);
                transform.position = Jepit(tengah);
                _petaPenuh = true;
                Atur();
                // Rumus datar meleset pada sudut pandang miring (tepi dekat tampak lebih lebar): jauhkan sedikit-sedikit sampai empat pojok masuk layar.
                for (int i = 0; i < 40 && Jarak < JarakMaksJatim && !SeluruhPetaDiLayar(); i++)
                {
                    Jarak = Mathf.Min(Jarak * 1.03f, JarakMaksJatim);
                    transform.position = Jepit(tengah);
                    Atur();
                }
            }
            Atur();
        }

        /// <summary>Keempat pojok peta Jatim berada di depan kamera dan di dalam layar.</summary>
        private bool SeluruhPetaDiLayar()
        {
            var b = Medan.Batas;
            for (int i = 0; i < 4; i++)
            {
                var pojok = new Vector3((i & 1) == 0 ? b.xMin : b.xMax, 0f, (i & 2) == 0 ? b.yMin : b.yMax);
                var v = Kamera.WorldToViewportPoint(pojok);
                if (v.z <= 0f || v.x < 0f || v.x > 1f || v.y < 0f || v.y > 1f) return false;
            }
            return true;
        }

        private void Awake()
        {
            Luas = Sesi.Mode == ModeMedan.Jatim;
            var go = new GameObject("Kamera");
            go.tag = "MainCamera";
            go.transform.SetParent(transform, false);
            Kamera = go.AddComponent<Camera>();
            Kamera.fieldOfView = 50f;
            Kamera.nearClipPlane = 0.3f;
            Kamera.farClipPlane = 400f;
            Kamera.clearFlags = CameraClearFlags.SolidColor;
            Kamera.backgroundColor = new Color(0.55f, 0.7f, 0.85f);
            go.AddComponent<AudioListener>();
            Atur();
        }

        private void Update()
        {
            var papan = Keyboard.current;
            var tetikus = Mouse.current;
            float delta = Time.deltaTime;
            Vector2 arah = Vector2.zero;
            if (papan != null)
            {
                if (papan.aKey.isPressed || papan.leftArrowKey.isPressed) arah.x -= 1;
                if (papan.dKey.isPressed || papan.rightArrowKey.isPressed) arah.x += 1;
                if (papan.wKey.isPressed || papan.upArrowKey.isPressed) arah.y -= 1;
                if (papan.sKey.isPressed || papan.downArrowKey.isPressed) arah.y += 1;
            }
            if (GeserTepi && tetikus != null && Application.isFocused && !Application.isBatchMode)
            {
                var t = tetikus.position.ReadValue();
                float lebar = Screen.width, tinggi = Screen.height;
                if (t.x >= 0 && t.y >= 0 && t.x <= lebar && t.y <= tinggi)
                {
                    if (t.x < Tepi) arah.x -= 1;
                    else if (t.x > lebar - Tepi) arah.x += 1;
                    // Layar Unity berasal dari kiri bawah: tepi atas = "maju" (y -1).
                    if (t.y > tinggi - Tepi) arah.y -= 1;
                    else if (t.y < Tepi) arah.y += 1;
                }
            }
            if (arah != Vector2.zero)
            {
                // Sumbu kanan kamera = -X rig (kamera menghadap -Z), maju = -Z rig. Laju sebanding jarak: zoom jauh = geser cepat.
                var gerak = transform.rotation * new Vector3(-arah.x, 0f, arah.y).normalized;
                var p = transform.position + gerak * (Jarak * LajuGeser * delta);
                var b = BatasEfektif(BatasGeser, Jarak, Luas);
                p.x = Mathf.Clamp(p.x, b.xMin, b.xMax);
                p.z = Mathf.Clamp(p.z, b.yMin, b.yMax);
                p.y = 0f;
                transform.position = p;
                _petaPenuh = false;
            }
            if (papan != null)
            {
                // Q: putar kamera berlawanan arah jarum jam bila dilihat dari atas; E: sebaliknya.
                if (papan.qKey.isPressed) Yaw -= LajuPutar * Mathf.Rad2Deg * delta;
                if (papan.eKey.isPressed) Yaw += LajuPutar * Mathf.Rad2Deg * delta;
                if (Luas && papan.tabKey.wasPressedThisFrame) PetaPenuh();
            }
            if (tetikus != null && !UiBantu.PenunjukDiAtasUi())
            {
                float roda = tetikus.scroll.ReadValue().y;
                if (roda > 0.01f) Zoom(-1);
                else if (roda < -0.01f) Zoom(1);
            }
        }

        private void LateUpdate()
        {
            if (Luas) transform.position = Jepit(transform.position);   // jarak berubah (zoom/uji): posisi ikut dijepit
            Atur();
        }

        /// <summary>
        /// Zoom satu "klik roda": -1 mendekat, +1 menjauh. Arena: jarak x 0,9 / x 1,1 (12..60 m). Jatim: x 1/1,15 / x 1,15 (12..1500 m,
        /// ±26 klik dari dekat sampai peta penuh); posisi rig ikut dijepit ke batas efektif pada jarak baru.
        /// </summary>
        public void Zoom(int arah)
        {
            if (Luas)
            {
                Jarak = arah < 0 ? Mathf.Max(JarakMin, Jarak / 1.15f) : Mathf.Min(JarakMaksJatim, Jarak * 1.15f);
                _petaPenuh = false;
                transform.position = Jepit(transform.position);
            }
            else Jarak = arah < 0 ? Mathf.Max(JarakMin, Jarak * 0.9f) : Mathf.Min(JarakMaks, Jarak * 1.1f);
            Atur();
        }

        /// <summary>Titik tanah (y = 0) di bawah koordinat layar (piksel, asal kiri bawah), atau null bila sinar tidak mengenai tanah.</summary>
        public Vector3? TitikTanah(Vector2 layar)
        {
            var sinar = Kamera.ScreenPointToRay(layar);
            var bidang = new Plane(Vector3.up, 0f);
            if (bidang.Raycast(sinar, out float jarak))
                return sinar.GetPoint(jarak);
            return null;
        }

        /// <summary>Koordinat layar (piksel, asal kiri bawah) dari titik dunia; z negatif = di belakang kamera.</summary>
        public Vector3 KeLayar(Vector3 titik) => Kamera.WorldToScreenPoint(titik);

        /// <summary>Terapkan <see cref="Jarak"/>, sudut, near/far ke kamera sekarang juga (biasanya dikerjakan LateUpdate; uji render memanggilnya langsung).</summary>
        public void Terapkan() => Atur();

        private void Atur()
        {
            if (Luas)
            {
                Kamera.nearClipPlane = NearUntukJarak(Jarak);
                Kamera.farClipPlane = FarUntukJarak(Jarak);
            }
            float sudut = SudutSaatIni * Mathf.Deg2Rad;
            var lokal = new Vector3(0f, Mathf.Sin(sudut), Mathf.Cos(sudut)) * Jarak;
            Kamera.transform.localPosition = lokal;
            Kamera.transform.localRotation = Quaternion.LookRotation(-lokal);
            if (OffsetGetar != Vector2.zero)
                Kamera.transform.localPosition += Kamera.transform.localRotation * new Vector3(OffsetGetar.x, OffsetGetar.y, 0f);
        }
    }
}
