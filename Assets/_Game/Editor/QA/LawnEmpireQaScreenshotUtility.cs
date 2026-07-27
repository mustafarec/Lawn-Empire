using System;
using System.Collections;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LawnEmpire.Editor.QA
{
    public static class LawnEmpireQaScreenshotUtility
    {
        private const int Width = 1080;
        private const int Height = 1920;
        private const int MaximumAttempts = 3;

        private static bool _busy;
        private static string _lastError;

        public static bool Tick(LawnEmpireQaRun run, string fileName, out string completedPath, out string error)
        {
            completedPath = Path.Combine(run.outputDirectory, fileName);
            error = null;

            if (Validate(completedPath, out string validation))
            {
                _busy = false;
                _lastError = null;
                return true;
            }

            if (File.Exists(completedPath))
            {
                File.Delete(completedPath);
                _lastError = validation;
            }

            if (_busy)
            {
                return false;
            }

            if (run.captureAttempts >= MaximumAttempts)
            {
                error = string.IsNullOrWhiteSpace(_lastError)
                    ? $"Screenshot '{fileName}' failed after {MaximumAttempts} attempts."
                    : _lastError;
                return false;
            }

            run.captureAttempts++;
            run.pendingScreenshotPath = completedPath;
            _busy = true;
            GameObject hostObject = new GameObject("__LawnEmpireQaScreenshot")
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            LawnEmpireQaScreenshotHost host = hostObject.AddComponent<LawnEmpireQaScreenshotHost>();
            host.Capture(completedPath, CaptureFinished);
            return false;
        }

        public static bool Validate(string path, out string error)
        {
            error = null;
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                return false;
            }

            FileInfo file = new FileInfo(path);
            if (file.Length <= 0)
            {
                error = $"Screenshot is empty: {path}";
                return false;
            }

            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(path), false))
                {
                    error = $"Screenshot is not a readable image: {path}";
                    return false;
                }

                if (texture.width != Width || texture.height != Height)
                {
                    error = $"Screenshot has {texture.width}x{texture.height}; expected {Width}x{Height}: {path}";
                    return false;
                }

                int visibleSamples = 0;
                for (int y = 1; y <= 7; y++)
                {
                    for (int x = 1; x <= 7; x++)
                    {
                        Color color = texture.GetPixel(texture.width * x / 8, texture.height * y / 8);
                        if (color.a > 0.05f && color.maxColorComponent > 0.02f)
                        {
                            visibleSamples++;
                        }
                    }
                }

                if (visibleSamples == 0)
                {
                    error = $"Screenshot is black or transparent: {path}";
                    return false;
                }

                return true;
            }
            catch (Exception exception)
            {
                error = $"Screenshot validation failed: {exception.Message}";
                return false;
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }

        private static void CaptureFinished(string error)
        {
            _lastError = error;
            _busy = false;
        }
    }

    internal sealed class LawnEmpireQaScreenshotHost : MonoBehaviour
    {
        public void Capture(string path, Action<string> completed)
        {
            StartCoroutine(CaptureAtEndOfFrame(path, completed));
        }

        private IEnumerator CaptureAtEndOfFrame(string path, Action<string> completed)
        {
            string error = null;
            Texture2D texture = null;
            Screen.SetResolution(1080, 1920, false);
            yield return null;
            yield return null;
            yield return new WaitForEndOfFrame();
            try
            {
                texture = ScreenCapture.CaptureScreenshotAsTexture();
                if (texture == null)
                {
                    error = "ScreenCapture.CaptureScreenshotAsTexture returned null.";
                }
                else
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    File.WriteAllBytes(path, texture.EncodeToPNG());
                }
            }
            catch (Exception exception)
            {
                error = exception.ToString();
            }
            finally
            {
                if (texture != null)
                {
                    Object.Destroy(texture);
                }

                completed?.Invoke(error);
                Destroy(gameObject);
            }
        }
    }
}
