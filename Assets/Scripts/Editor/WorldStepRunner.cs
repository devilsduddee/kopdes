using System.IO;
using UnityEditor;
using UnityEngine;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Menjalankan 4 langkah pembuatan World Sandbox secara bertahap (1x otomatis)
    /// dan meng-capture screenshot hasil tiap langkah ke folder DevLog/.
    /// </summary>
    [InitializeOnLoad]
    public static class WorldStepRunner
    {
        private const string FinalShotPath = "DevLog/04-world-step4-pencahayaan-fog.png";

        private static int _stage;
        private static int _waitTicks;
        private static bool _running;

        static WorldStepRunner()
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(FinalShotPath)) return;

            _stage = 0;
            _waitTicks = 5;
            _running = true;
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            if (!_running)
            {
                EditorApplication.update -= Tick;
                return;
            }

            if (_waitTicks > 0)
            {
                _waitTicks--;
                return;
            }

            switch (_stage)
            {
                case 0:
                    WorldSetupWizard.Step1_SetupTagsAndScene();
                    _stage = 1;
                    _waitTicks = 3;
                    break;
                case 1:
                    CaptureCameraToPng("DevLog/01-world-step1-scene-awal.png");
                    _stage = 2;
                    _waitTicks = 3;
                    break;
                case 2:
                    WorldSetupWizard.Step2_CreateGround();
                    _stage = 3;
                    _waitTicks = 3;
                    break;
                case 3:
                    CaptureCameraToPng("DevLog/02-world-step2-tanah-100x100.png");
                    _stage = 4;
                    _waitTicks = 3;
                    break;
                case 4:
                    WorldSetupWizard.Step3_CreateBoundariesAndMarkers();
                    _stage = 5;
                    _waitTicks = 3;
                    break;
                case 5:
                    CaptureCameraToPng("DevLog/03-world-step3-pagar-marker.png");
                    _stage = 6;
                    _waitTicks = 3;
                    break;
                case 6:
                    WorldSetupWizard.Step4_SetupDuskLightingAndFog();
                    _stage = 7;
                    _waitTicks = 3;
                    break;
                case 7:
                    CaptureCameraToPng(FinalShotPath);
                    _running = false;
                    EditorApplication.update -= Tick;
                    Debug.Log("[+62 Apocalypse] Seluruh 4 langkah World & 4 screenshot DevLog/ selesai di-capture.");
                    break;
            }
        }

        private static void CaptureCameraToPng(string outputPath, int width = 1280, int height = 720)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                Debug.LogWarning("[+62 Apocalypse] Camera.main tidak ditemukan untuk capture: " + outputPath);
                return;
            }

            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture prevActive = RenderTexture.active;
            RenderTexture prevTarget = cam.targetTexture;

            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();

            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            Object.DestroyImmediate(rt);

            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            string dir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllBytes(outputPath, png);
        }
    }
}
