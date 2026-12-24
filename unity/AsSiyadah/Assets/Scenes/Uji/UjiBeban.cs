using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using AsSiyadah.Tampilan;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace AsSiyadah.Uji
{
    /// <summary>
    /// Uji beban: N prajurit beranimasi (berdiri, berjalan acak, menyerang bergantian) di medan datar dengan
    /// kamera strategi seperti game (sudut 52, jarak 30, fov 50). Mengukur FPS dan waktu bingkai.
    /// Mode otomatis dipicu argumen baris perintah (-uji) atau bidang <see cref="otomatis"/>:
    ///   -uji                      jalankan matriks uji lalu keluar
    ///   -uji-hasil &lt;berkas&gt;       keluaran JSON per baris (default Application.persistentDataPath/uji-beban.jsonl)
    ///   -uji-n 50,100,200,400     daftar jumlah unit
    ///   -uji-res 1920x1080,...    daftar resolusi (di Player: Screen.SetResolution; di Editor: RenderTexture sebesar itu)
    ///   -uji-varian a,b+c         daftar varian optimasi (lihat <see cref="TerapkanVarian"/>)
    ///   -uji-durasi 10 -uji-panas 3   detik ukur dan pemanasan
    ///   -uji-foto &lt;folder&gt;        simpan tangkapan layar tiap pengukuran
    ///   -uji-maks 400             jumlah maksimum unit yang dibuat (naikkan bila -uji-n lebih besar)
    ///   -uji-layar                di Editor: ukur lewat jendela Game (bukan RenderTexture)
    ///   -uji-model penuh|ringan   prefab yang dipakai (ringan = mesh digabung dan segitiga lebih sedikit)
    /// </summary>
    [DisallowMultipleComponent]
    public class UjiBeban : MonoBehaviour
    {
        public GameObject prefabPrajurit;
        public GameObject prefabPrajuritRingan;   // opsional: model hasil gabung mesh / segitiga lebih sedikit
        public Camera kamera;
        public bool otomatis;
        public int[] jumlahUji = { 50, 100, 200, 400 };
        public Vector2Int[] resolusiUji = { new Vector2Int(1920, 1080), new Vector2Int(3440, 1440) };
        public string[] varianUji = { "dasar" };
        public float durasiUkur = 10f;
        public float durasiPanas = 3f;
        public Vector2 luasMedan = new Vector2(60f, 34f);   // lebar (x) dan dalam (z) tempat unit bergerak
        public int jumlahJumlah = 400;
        public int benih = 12345;

        // --- konstanta perilaku (mirip game) ---
        const float LajuJalan = 3.2f;
        const float JedaSerang = 0.9f;

        struct Unit
        {
            public Transform tr;
            public PengendaliAnimasi pa;
            public Animator an;
            public Vector3 sasaran;
            public float sisa;
            public float serangBerikut;
            public byte mode;       // 0 diam, 1 jalan, 2 serang
            public byte tingkat;    // tingkat animasi menurut jarak (varian anim-berjenjang)
            public float tertunda;  // waktu terkumpul sejak Update animasi terakhir
        }

        Unit[] unit;
        GameObject[] objek;
        SkinnedMeshRenderer[][] rendererUnit;
        int aktif;
        System.Random acak;
        string berkasHasil;
        string folderFoto;
        RenderTexture rtUji;
        bool animBerjenjang;
        bool layarEditor;   // -uji-layar: di Editor ukur lewat jendela Game apa adanya (bukan RenderTexture)
        float[] sampel = new float[40000];
        int jumlahSampel;
        bool merekam;

        // nilai asli pengaturan URP yang diubah varian; dipulihkan setelah uji
        UniversalRenderPipelineAsset urp;
        int asliCascade; float asliJarak; bool asliLembut; int asliResolusi; Light matahari; LightShadows asliBayanganCahaya;

        // FrameTimingManager (cpu/gpu); hanya terisi bila Player Setting "Frame Timing Stats" aktif
        FrameTiming[] ft = new FrameTiming[1];
        double jumlahCpu, jumlahMain, jumlahRender, jumlahGpu; int cacahFt;

        void Start()
        {
            var args = Environment.GetCommandLineArgs();
#if UNITY_EDITOR
            // di Editor argumen diteruskan lewat SessionState (selamat dari domain reload): "uji-args" = daftar argumen dipisah spasi
            var tambahan = UnityEditor.SessionState.GetString("uji-args", "");
            if (tambahan.Length > 0) args = tambahan.Split(' ', StringSplitOptions.RemoveEmptyEntries);
#endif
            bool dariArg = Array.IndexOf(args, "-uji") >= 0;
            if (dariArg) otomatis = true;
            string Arg(string nama, string bawaan)
            {
                int i = Array.IndexOf(args, nama);
                return i >= 0 && i + 1 < args.Length ? args[i + 1] : bawaan;
            }
            berkasHasil = Arg("-uji-hasil", Path.Combine(Application.persistentDataPath, "uji-beban.jsonl"));
            folderFoto = Arg("-uji-foto", null);
            durasiUkur = float.Parse(Arg("-uji-durasi", durasiUkur.ToString(CultureInfo.InvariantCulture)), CultureInfo.InvariantCulture);
            durasiPanas = float.Parse(Arg("-uji-panas", durasiPanas.ToString(CultureInfo.InvariantCulture)), CultureInfo.InvariantCulture);
            var n = Arg("-uji-n", null);
            if (n != null) jumlahUji = Array.ConvertAll(n.Split(','), int.Parse);
            var r = Arg("-uji-res", null);
            if (r != null)
            {
                var l = new List<Vector2Int>();
                foreach (var s in r.Split(','))
                {
                    var p = s.Split('x');
                    l.Add(new Vector2Int(int.Parse(p[0]), int.Parse(p[1])));
                }
                resolusiUji = l.ToArray();
            }
            var v = Arg("-uji-varian", null);
            if (v != null) varianUji = v.Split(',');

            if (Arg("-uji-model", "penuh") == "ringan" && prefabPrajuritRingan != null) prefabPrajurit = prefabPrajuritRingan;
            layarEditor = Array.IndexOf(args, "-uji-layar") >= 0;
            jumlahJumlah = int.Parse(Arg("-uji-maks", jumlahJumlah.ToString()));
            Application.targetFrameRate = -1;
            QualitySettings.vSyncCount = 0;
            urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                asliCascade = urp.shadowCascadeCount; asliJarak = urp.shadowDistance;
                asliLembut = urp.supportsSoftShadows; asliResolusi = urp.mainLightShadowmapResolution;
            }
            matahari = FindAnyObjectByType<Light>();
            if (matahari != null) asliBayanganCahaya = matahari.shadows;
            BuatUnit();
            if (otomatis) StartCoroutine(JalankanMatriks());
            else SetAktif(Mathf.Min(200, jumlahJumlah));
        }

        // ------------------------------------------------------------------ unit

        void BuatUnit()
        {
            acak = new System.Random(benih);
            unit = new Unit[jumlahJumlah];
            objek = new GameObject[jumlahJumlah];
            rendererUnit = new SkinnedMeshRenderer[jumlahJumlah][];
            var induk = new GameObject("Pasukan").transform;
            var warna = new[] { new Color(0.80f, 0.10f, 0.10f), new Color(0.15f, 0.30f, 0.85f) };
            for (int i = 0; i < jumlahJumlah; i++)
            {
                var pf = prefabPrajurit;
                var go = Instantiate(pf, induk);
                go.name = "Prajurit_" + i;
                var pos = TitikAcak();
                go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, (float)acak.NextDouble() * 360f, 0));
                go.GetComponent<WarnaTim>().Atur(warna[i & 1]);
                objek[i] = go;
                unit[i].tr = go.transform;
                unit[i].pa = go.GetComponent<PengendaliAnimasi>();
                unit[i].an = go.GetComponent<Animator>();
                rendererUnit[i] = go.GetComponentsInChildren<SkinnedMeshRenderer>();
                unit[i].pa.AcakFase();
                PilihMode(ref unit[i]);
                go.SetActive(false);
            }
        }

        Vector3 TitikAcak()
        {
            return new Vector3(((float)acak.NextDouble() - 0.5f) * luasMedan.x, 0f, ((float)acak.NextDouble() - 0.5f) * luasMedan.y);
        }

        void PilihMode(ref Unit u)
        {
            double d = acak.NextDouble();
            if (d < 0.30)
            {
                u.mode = 0; u.sisa = 1.5f + (float)acak.NextDouble() * 2.5f;
                if (u.pa != null && u.pa.isActiveAndEnabled) u.pa.SetLaju(0f);
            }
            else if (d < 0.70)
            {
                u.mode = 1; u.sisa = 2f + (float)acak.NextDouble() * 3f;
                u.sasaran = TitikAcak();
                if (u.pa != null && u.pa.isActiveAndEnabled) u.pa.SetLaju(LajuJalan);
            }
            else
            {
                u.mode = 2; u.sisa = 1.2f + (float)acak.NextDouble() * 2f; u.serangBerikut = 0f;
                if (u.pa != null && u.pa.isActiveAndEnabled) u.pa.SetLaju(0f);
                if (u.tr != null) u.tr.rotation = Quaternion.Euler(0, (float)acak.NextDouble() * 360f, 0);
            }
        }

        void SetAktif(int n)
        {
            n = Mathf.Min(n, jumlahJumlah);
            for (int i = 0; i < jumlahJumlah; i++)
            {
                bool hidup = i < n;
                if (objek[i].activeSelf != hidup) objek[i].SetActive(hidup);
                if (hidup)
                {
                    unit[i].pa.AcakFase();
                    PilihMode(ref unit[i]);
                }
            }
            aktif = n;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < aktif; i++)
            {
                ref var u = ref unit[i];
                u.sisa -= dt;
                if (u.sisa <= 0f) PilihMode(ref u);
                switch (u.mode)
                {
                    case 1:
                        {
                            var ke = u.sasaran - u.tr.position;
                            ke.y = 0f;
                            float jarak = ke.magnitude;
                            if (jarak < 0.2f) { u.sisa = 0f; break; }
                            var arah = ke / jarak;
                            u.tr.position += arah * (LajuJalan * dt);
                            var tujuan = Quaternion.LookRotation(arah, Vector3.up);
                            u.tr.rotation = Quaternion.RotateTowards(u.tr.rotation, tujuan, 540f * dt);
                            break;
                        }
                    case 2:
                        u.serangBerikut -= dt;
                        if (u.serangBerikut <= 0f) { u.pa.Serang(); u.serangBerikut = JedaSerang; }
                        break;
                }
            }
            if (animBerjenjang) AnimasiBerjenjang(dt);
            if (merekam) Rekam();
        }

        // ------------------------------------------------------------------ varian: animasi berfrekuensi lebih rendah untuk unit jauh

        float waktuTingkat;
        int bingkaiAnim;
        void AnimasiBerjenjang(float dt)
        {
            waktuTingkat -= dt;
            var kp = kamera.transform.position;
            if (waktuTingkat <= 0f)
            {
                waktuTingkat = 0.5f;
                for (int i = 0; i < aktif; i++)
                {
                    float d = (unit[i].tr.position - kp).magnitude;
                    unit[i].tingkat = (byte)(d < 26f ? 1 : d < 36f ? 2 : 4);
                }
            }
            bingkaiAnim++;
            for (int i = 0; i < aktif; i++)
            {
                ref var u = ref unit[i];
                u.tertunda += dt;
                if (((bingkaiAnim + i) % u.tingkat) == 0)
                {
                    u.an.Update(u.tertunda);
                    u.tertunda = 0f;
                }
            }
        }

        void AturAnimBerjenjang(bool nyala)
        {
            animBerjenjang = nyala;
            for (int i = 0; i < jumlahJumlah; i++)
            {
                if (unit[i].an == null) continue;
                unit[i].an.enabled = !nyala;
                unit[i].tingkat = 1; unit[i].tertunda = 0f;
            }
        }

        // ------------------------------------------------------------------ varian

        /// <summary>
        /// Token (digabung dengan '+'):
        ///   dasar               pengaturan proyek apa adanya (kualitas PC: 4 kaskade, 50 m, bayangan lembut)
        ///   bayangan-ringan     2 kaskade, jarak 35 m, bayangan keras, peta 1024
        ///   tanpa-bayangan-unit unit tidak melempar bayangan (tetap menerima)
        ///   anim-berjenjang     Animator unit jauh diperbarui tiap 2 atau 4 bingkai (Animator.Update manual)
        ///   anim-jarak-culling  Animator.cullingMode = CullCompletely (hanya berarti bila ada unit di luar layar)
        ///   skin-2tulang        QualitySettings.skinWeights = 2
        ///   tanpa-pascaproses   matikan Volume (tonemapping + bloom)
        /// </summary>
        void TerapkanVarian(string varian)
        {
            // reset ke dasar
            if (urp != null)
            {
                urp.shadowCascadeCount = asliCascade; urp.shadowDistance = asliJarak;
                urp.mainLightShadowmapResolution = asliResolusi;
            }
            if (matahari != null) matahari.shadows = asliBayanganCahaya;
            QualitySettings.skinWeights = SkinWeights.FourBones;
            AturAnimBerjenjang(false);
            for (int i = 0; i < jumlahJumlah; i++)
            {
                if (unit[i].an != null) unit[i].an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                foreach (var r in rendererUnit[i]) r.shadowCastingMode = ShadowCastingMode.On;
            }
            foreach (var v in FindObjectsByType<Volume>()) v.enabled = true;

            foreach (var t in varian.Split('+'))
            {
                switch (t)
                {
                    case "dasar": break;
                    case "bayangan-ringan":
                        if (urp != null) { urp.shadowCascadeCount = 2; urp.shadowDistance = 35f; urp.mainLightShadowmapResolution = 1024; }
                        if (matahari != null) matahari.shadows = LightShadows.Hard;
                        break;
                    case "tanpa-bayangan-unit":
                        for (int i = 0; i < jumlahJumlah; i++) foreach (var r in rendererUnit[i]) r.shadowCastingMode = ShadowCastingMode.Off;
                        break;
                    case "anim-berjenjang": AturAnimBerjenjang(true); break;
                    case "anim-jarak-culling":
                        for (int i = 0; i < jumlahJumlah; i++) unit[i].an.cullingMode = AnimatorCullingMode.CullCompletely;
                        break;
                    case "skin-2tulang": QualitySettings.skinWeights = SkinWeights.TwoBones; break;
                    case "tanpa-pascaproses":
                        foreach (var v in FindObjectsByType<Volume>()) v.enabled = false;
                        break;
                    default: Debug.LogWarning("Varian tidak dikenal: " + t); break;
                }
            }
        }

        void PulihkanUrp()
        {
            if (urp == null) return;
            urp.shadowCascadeCount = asliCascade; urp.shadowDistance = asliJarak;
            urp.mainLightShadowmapResolution = asliResolusi;
            if (matahari != null) matahari.shadows = asliBayanganCahaya;
        }

        void OnDestroy() { PulihkanUrp(); }

        // ------------------------------------------------------------------ matriks uji

        IEnumerator JalankanMatriks()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(berkasHasil)));
            if (folderFoto != null) Directory.CreateDirectory(folderFoto);
            Tulis(Info());
            yield return null;
            foreach (var varian in varianUji)
            {
                TerapkanVarian(varian);
                foreach (var res in resolusiUji)
                {
                    yield return AturResolusi(res);
                    foreach (var n in jumlahUji)
                    {
                        SetAktif(n);
                        yield return new WaitForSecondsRealtime(durasiPanas);
                        MulaiRekam();
                        yield return new WaitForSecondsRealtime(durasiUkur);
                        var hasil = AkhiriRekam(varian, n, res);
                        Tulis(hasil);
                        Debug.Log("UJI " + hasil);
                        if (folderFoto != null)
                        {
                            yield return null;
                            Foto(Path.Combine(folderFoto, $"{varian}_{res.x}x{res.y}_{n}.png"));
                        }
                    }
                }
            }
            SetAktif(0);
            PulihkanUrp();
            Tulis("{\"selesai\":true}");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        IEnumerator AturResolusi(Vector2Int res)
        {
#if UNITY_EDITOR
            // Editor: render ke RenderTexture sebesar resolusi uji (jendela Game tidak bisa diatur dari kode)
            if (layarEditor) { yield return new WaitForSecondsRealtime(0.5f); yield break; }
            if (rtUji != null) { kamera.targetTexture = null; rtUji.Release(); Destroy(rtUji); }
            rtUji = new RenderTexture(res.x, res.y, 24, RenderTextureFormat.Default) { name = "RT-uji" };
            kamera.targetTexture = rtUji;
            yield return new WaitForSecondsRealtime(0.5f);
#else
            var native = Screen.mainWindowDisplayInfo;
            var mode = (res.x == native.width && res.y == native.height) ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            Screen.SetResolution(res.x, res.y, mode);
            yield return new WaitForSecondsRealtime(2.0f);
            Debug.Log("Resolusi diminta " + res + " mode " + mode + " nyata " + Screen.width + "x" + Screen.height);
#endif
        }

        void MulaiRekam()
        {
            jumlahSampel = 0; merekam = true;
            jumlahCpu = jumlahMain = jumlahRender = jumlahGpu = 0; cacahFt = 0;
        }

        void Rekam()
        {
            if (jumlahSampel < sampel.Length) sampel[jumlahSampel++] = Time.unscaledDeltaTime;
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, ft) > 0 && ft[0].cpuFrameTime > 0)
            {
                jumlahCpu += ft[0].cpuFrameTime; jumlahMain += ft[0].cpuMainThreadFrameTime;
                jumlahRender += ft[0].cpuRenderThreadFrameTime; jumlahGpu += ft[0].gpuFrameTime; cacahFt++;
            }
        }

        string AkhiriRekam(string varian, int n, Vector2Int res)
        {
            merekam = false;
            int m = jumlahSampel;
            double total = 0;
            var salinan = new float[m];
            for (int i = 0; i < m; i++) { total += sampel[i]; salinan[i] = sampel[i]; }
            Array.Sort(salinan);
            double rata = total / m;
            float p99 = salinan[Mathf.Min(m - 1, (int)(m * 0.99))];
            float maks = salinan[m - 1];
            var sb = new StringBuilder("{");
            sb.Append($"\"varian\":\"{varian}\",\"n\":{n},\"res\":\"{res.x}x{res.y}\",\"layarNyata\":\"{Screen.width}x{Screen.height}\",");
            sb.Append($"\"bingkai\":{m},\"detik\":{total.ToString("F2", CultureInfo.InvariantCulture)},");
            sb.Append($"\"fps\":{(m / total).ToString("F1", CultureInfo.InvariantCulture)},\"msRata\":{(rata * 1000).ToString("F2", CultureInfo.InvariantCulture)},");
            sb.Append($"\"msP99\":{(p99 * 1000).ToString("F2", CultureInfo.InvariantCulture)},\"msMaks\":{(maks * 1000).ToString("F2", CultureInfo.InvariantCulture)},");
            if (cacahFt > 0)
                sb.Append($"\"cpuMs\":{(jumlahCpu / cacahFt).ToString("F2", CultureInfo.InvariantCulture)},\"cpuMainMs\":{(jumlahMain / cacahFt).ToString("F2", CultureInfo.InvariantCulture)},\"cpuRenderMs\":{(jumlahRender / cacahFt).ToString("F2", CultureInfo.InvariantCulture)},\"gpuMs\":{(jumlahGpu / cacahFt).ToString("F2", CultureInfo.InvariantCulture)},");
            sb.Append($"\"waktuUtc\":\"{DateTime.UtcNow:HH:mm:ss}\"}}");
            return sb.ToString();
        }

        string Info()
        {
            var sb = new StringBuilder("{\"info\":true,");
            sb.Append($"\"unity\":\"{Application.unityVersion}\",\"editor\":{(Application.isEditor ? "true" : "false")},");
            sb.Append($"\"gpu\":\"{SystemInfo.graphicsDeviceName}\",\"api\":\"{SystemInfo.graphicsDeviceType}\",\"vramMB\":{SystemInfo.graphicsMemorySize},");
            sb.Append($"\"cpu\":\"{SystemInfo.processorType}\",\"utas\":{SystemInfo.processorCount},");
            sb.Append($"\"kualitas\":\"{QualitySettings.names[QualitySettings.GetQualityLevel()]}\",\"rp\":\"{(urp != null ? urp.name : "-")}\",");
            if (urp != null) sb.Append($"\"kaskade\":{urp.shadowCascadeCount},\"jarakBayangan\":{urp.shadowDistance},\"bayanganLembut\":{(urp.supportsSoftShadows ? "true" : "false")},\"petaBayangan\":{urp.mainLightShadowmapResolution},\"msaa\":{urp.msaaSampleCount},\"srpBatcher\":{(urp.useSRPBatcher ? "true" : "false")},");
            sb.Append($"\"skinWeights\":\"{QualitySettings.skinWeights}\",\"refreshHz\":{Screen.currentResolution.refreshRateRatio.value.ToString("F1", CultureInfo.InvariantCulture)},");
            sb.Append($"\"frameTiming\":{(FrameTimingManager.IsFeatureEnabled() ? "true" : "false")},\"utc\":\"{DateTime.UtcNow:O}\"}}");
            return sb.ToString();
        }

        void Tulis(string baris)
        {
            File.AppendAllText(berkasHasil, baris + "\n");
        }

        /// <summary>Tangkapan layar dari kamera game (dirender ulang ke RenderTexture 1920x1080 bila kamera menuju layar).</summary>
        public void Foto(string jalur)
        {
            var asli = kamera.targetTexture;
            int w = asli != null ? asli.width : Screen.width, h = asli != null ? asli.height : Screen.height;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.Default);
            kamera.targetTexture = rt;
            kamera.Render();
            kamera.targetTexture = asli;
            var aktifLama = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = aktifLama;
            File.WriteAllBytes(jalur, tex.EncodeToPNG());
            Destroy(tex); rt.Release(); Destroy(rt);
        }

        // dipakai skrip bantu Editor (tangkapan layar tanpa Play Mode otomatis)
        public void AturAktif(int n) { SetAktif(n); }
        public void AturVarian(string v) { TerapkanVarian(v); }
    }
}
