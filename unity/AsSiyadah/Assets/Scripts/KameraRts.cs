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
    /// </summary>
    public sealed class KameraRts : MonoBehaviour
    {
        public const float LajuGeser = 1.0f;    // kali jarak kamera per detik
        public const float LajuPutar = 1.8f;    // radian per detik (sama dengan Godot)
        public const float JarakMin = 12f;
        public const float JarakMaks = 60f;
        public const float Sudut = 52f;         // derajat
        public const float Tepi = 8f;           // piksel layar

        public bool GeserTepi = true;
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

        private void Awake()
        {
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
                // Sumbu kanan kamera = -X rig (kamera menghadap -Z), maju = -Z rig.
                var gerak = transform.rotation * new Vector3(-arah.x, 0f, arah.y).normalized;
                var p = transform.position + gerak * (Jarak * LajuGeser * delta);
                p.x = Mathf.Clamp(p.x, BatasGeser.xMin, BatasGeser.xMax);
                p.z = Mathf.Clamp(p.z, BatasGeser.yMin, BatasGeser.yMax);
                p.y = 0f;
                transform.position = p;
            }
            if (papan != null)
            {
                // Q: putar kamera berlawanan arah jarum jam bila dilihat dari atas; E: sebaliknya.
                if (papan.qKey.isPressed) Yaw -= LajuPutar * Mathf.Rad2Deg * delta;
                if (papan.eKey.isPressed) Yaw += LajuPutar * Mathf.Rad2Deg * delta;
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
            Atur();
        }

        /// <summary>Zoom satu "klik roda": -1 mendekat (jarak x 0,9), +1 menjauh (x 1,1).</summary>
        public void Zoom(int arah)
        {
            Jarak = arah < 0 ? Mathf.Max(JarakMin, Jarak * 0.9f) : Mathf.Min(JarakMaks, Jarak * 1.1f);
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

        private void Atur()
        {
            float sudut = Sudut * Mathf.Deg2Rad;
            var lokal = new Vector3(0f, Mathf.Sin(sudut), Mathf.Cos(sudut)) * Jarak;
            Kamera.transform.localPosition = lokal;
            Kamera.transform.localRotation = Quaternion.LookRotation(-lokal);
            if (OffsetGetar != Vector2.zero)
                Kamera.transform.localPosition += Kamera.transform.localRotation * new Vector3(OffsetGetar.x, OffsetGetar.y, 0f);
        }
    }
}
