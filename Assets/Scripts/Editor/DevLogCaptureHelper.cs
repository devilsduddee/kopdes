using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace Apocalypse62.EditorTools
{
    /// <summary>
    /// Helper untuk mengambil screenshot proses per langkah ke DevLog/.
    /// Memprioritaskan capture full window Unity Editor (Win32 PrintWindow),
    /// dan otomatis fallback ke render Camera.main jika window sedang minimized/tidak tersedia.
    /// </summary>
    public static class DevLogCaptureHelper
    {
        private const uint PW_RENDERFULLCONTENT = 2;
        private const int DIB_RGB_COLORS = 0;

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct BITMAPINFOHEADER
        {
            public uint biSize;
            public int biWidth;
            public int biHeight;
            public ushort biPlanes;
            public ushort biBitCount;
            public uint biCompression;
            public uint biSizeImage;
            public int biXPelsPerMeter;
            public int biYPelsPerMeter;
            public uint biClrUsed;
            public uint biClrImportant;
        }

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, uint nFlags);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int nWidth, int nHeight);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern int GetDIBits(
            IntPtr hdc, IntPtr hbmp, uint uStartScan, uint cScanLines,
            byte[] lpvBits, ref BITMAPINFOHEADER lpbi, uint uUsage);

        public static bool CaptureStep(string outputPath, bool focusGameView = false, bool focusSceneView = false)
        {
            if (focusGameView) EditorApplication.ExecuteMenuItem("Window/General/Game");
            else if (focusSceneView) EditorApplication.ExecuteMenuItem("Window/General/Scene");
            UnityEditorInternal.InternalEditorUtility.RepaintAllViews();
            Canvas.ForceUpdateCanvases();
            foreach (TextMeshProUGUI tmp in Object.FindObjectsOfType<TextMeshProUGUI>())
            {
                tmp.ForceMeshUpdate(true);
            }

            if (TryCaptureUnityWindow(outputPath))
            {
                Debug.Log("[+62 Apocalypse] Full Unity Window captured -> " + outputPath);
                return true;
            }

            Debug.LogWarning("[+62 Apocalypse] Unity window tidak tersedia/minimized, fallback Camera capture -> " + outputPath);
            return CaptureCameraFallback(outputPath);
        }

        private static bool TryCaptureUnityWindow(string outputPath)
        {
            IntPtr hwnd = FindUnityEditorWindowHandle();
            if (hwnd == IntPtr.Zero || IsIconic(hwnd)) return false;
            if (!GetWindowRect(hwnd, out RECT rect)) return false;

            int width = rect.Right - rect.Left;
            int height = rect.Bottom - rect.Top;
            if (width < 600 || height < 400) return false;

            IntPtr screenDc = GetDC(IntPtr.Zero);
            IntPtr memDc = CreateCompatibleDC(screenDc);
            IntPtr hBitmap = CreateCompatibleBitmap(screenDc, width, height);
            IntPtr oldObj = SelectObject(memDc, hBitmap);

            bool printed = PrintWindow(hwnd, memDc, PW_RENDERFULLCONTENT);
            byte[] pixels = new byte[width * height * 4];

            if (printed)
            {
                BITMAPINFOHEADER bmi = new BITMAPINFOHEADER
                {
                    biSize = (uint)Marshal.SizeOf(typeof(BITMAPINFOHEADER)),
                    biWidth = width,
                    biHeight = height,
                    biPlanes = 1,
                    biBitCount = 32,
                    biCompression = 0
                };
                GetDIBits(memDc, hBitmap, 0, (uint)height, pixels, ref bmi, DIB_RGB_COLORS);
            }

            SelectObject(memDc, oldObj);
            DeleteObject(hBitmap);
            DeleteDC(memDc);
            ReleaseDC(IntPtr.Zero, screenDc);

            if (!printed || IsMostlyUniformOrBlack(pixels, width, height)) return false;

            Color32[] colors = new Color32[width * height];
            for (int i = 0; i < colors.Length; i++)
            {
                int bIdx = i * 4;
                colors[i] = new Color32(pixels[bIdx + 2], pixels[bIdx + 1], pixels[bIdx], 255);
            }

            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.SetPixels32(colors);
            tex.Apply();
            SavePng(outputPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return true;
        }

        private static bool IsMostlyUniformOrBlack(byte[] bgra, int width, int height)
        {
            int total = width * height;
            int step = Math.Max(1, total / 300);
            int nonBlack = 0;
            for (int i = 0; i < total; i += step)
            {
                int idx = i * 4;
                if (bgra[idx] > 10 || bgra[idx + 1] > 10 || bgra[idx + 2] > 10) nonBlack++;
            }
            return nonBlack < 15;
        }

        private static IntPtr FindUnityEditorWindowHandle()
        {
            uint currentPid = (uint)Process.GetCurrentProcess().Id;
            IntPtr found = IntPtr.Zero;
            int bestArea = 0;

            EnumWindows((hWnd, lParam) =>
            {
                if (!IsWindowVisible(hWnd)) return true;
                GetWindowThreadProcessId(hWnd, out uint pid);
                if (pid != currentPid) return true;

                StringBuilder sb = new StringBuilder(256);
                GetWindowText(hWnd, sb, sb.Capacity);
                if (sb.Length == 0) return true;

                if (!GetWindowRect(hWnd, out RECT r)) return true;
                int area = (r.Right - r.Left) * (r.Bottom - r.Top);
                if (area > bestArea)
                {
                    bestArea = area;
                    found = hWnd;
                }
                return true;
            }, IntPtr.Zero);

            return found;
        }

        private static bool CaptureCameraFallback(string outputPath, int width = 1920, int height = 1080)
        {
            Camera cam = Camera.main;
            if (cam == null) return false;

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

            SavePng(outputPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            return true;
        }

        private static void SavePng(string outputPath, byte[] png)
        {
            string dir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.WriteAllBytes(outputPath, png);
        }
    }
}
