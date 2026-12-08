using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpeedRave
{
    public class OnScreenTimer : MonoBehaviour
    {
        private static readonly System.Diagnostics.Stopwatch stopwatch = new System.Diagnostics.Stopwatch();
        public static bool IsRunActive { get; private set; } = false;
        public static bool IsEnded { get; private set; } = false;

        // Splice check: a random per-run ID and load count, drawn near-black around every load.
        // A spliced video shows the ID change or the count skip when a mod raises the brightness.
        public static string RunId { get; private set; } = "";
        public static int LoadCount { get; private set; } = 0;
        private static string spliceCode = "";
        private static float spliceCodeUntil = 0f;
        private const float SpliceCodeHoldSeconds = 1f;
        private GUIStyle spliceStyle;

        private GUIStyle timerStyle;
        private GUIStyle shadowStyle;

        private int lastFontSize = -1;
        private Font lastFont = null;
        private float cachedDigitWidth = 20f;
        private float cachedColonWidth = 10f;
        private float cachedDotWidth = 10f;

        private void Awake()
        {
            timerStyle = new GUIStyle();
            timerStyle.normal.textColor = Color.white;
            timerStyle.alignment = TextAnchor.MiddleCenter;

            shadowStyle = new GUIStyle();
            shadowStyle.normal.textColor = Color.black;
            shadowStyle.alignment = TextAnchor.MiddleCenter;

            spliceStyle = new GUIStyle();
            spliceStyle.alignment = TextAnchor.LowerLeft;

            SceneManager.sceneLoaded += OnSceneLoaded;

            // Self-check: 12.9996 s must read 12.99, not 13.99.
            if (FormatTime(TimeSpan.FromTicks(129996000)) != "00:12.99")
            {
                Debug.LogError("[SpeedRave] Timer formatting is wrong at second boundaries.");
            }
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            string sceneName = scene.name;
            string sceneLower = sceneName.ToLowerInvariant();

            if (sceneName == "Sewer_Start" && mode == LoadSceneMode.Single)
            {
                StartTimer();
            }
            else if (sceneName == "TitleScreen")
            {
                ResetTimer();
            }
            else if (IsEndingScene(sceneLower) && !Plugin.AllEndings.Value)
            {
                // In All Endings mode the autosplitter stops the timer after the last ending
                StopTimer();
            }
        }

        public static bool IsEndingScene(string sceneLower)
        {
            return sceneLower.Contains("ending") ||
                   sceneLower == "winroom1" ||
                   sceneLower == "credits";
        }

        private void Update()
        {
            // Resume when the first frame of gameplay actually executes in the new scene
            if (IsRunActive && !IsEnded && Autosplitter.isLoading && Autosplitter.justLoadedScene)
            {
                Autosplitter.justLoadedScene = false;
                Autosplitter.isLoading = false;
                ResumeTimer();
                spliceCodeUntil = Time.realtimeSinceStartup + SpliceCodeHoldSeconds;
                if (Autosplitter.Instance != null)
                {
                    Autosplitter.Instance.SendUnpauseGameTimeImmediate();
                }
            }
        }

        public static void StartTimer()
        {
            stopwatch.Restart();
            IsRunActive = true;
            IsEnded = false;

            // Guid, not UnityEngine.Random, so Set Seed can't make two attempts share an ID.
            RunId = Guid.NewGuid().ToString("N").Substring(0, 4).ToUpperInvariant();
            LoadCount = 0;
            spliceCode = RunId + "-00-" + FormatTime(TimeSpan.Zero);
            spliceCodeUntil = Time.realtimeSinceStartup + SpliceCodeHoldSeconds;
        }

        public static void MarkLoad()
        {
            if (!IsRunActive || IsEnded) return;
            LoadCount++;
            spliceCode = RunId + "-" + LoadCount.ToString("D2") + "-" + FormatTime(stopwatch.Elapsed);
        }

        public static void PauseTimer()
        {
            stopwatch.Stop();
        }

        public static void ResumeTimer()
        {
            if (IsRunActive && !IsEnded && !stopwatch.IsRunning)
            {
                stopwatch.Start();
            }
        }

        public static void StopTimer()
        {
            if (IsRunActive)
            {
                stopwatch.Stop();
                IsRunActive = false;
                IsEnded = true;
                spliceCodeUntil = Time.realtimeSinceStartup + SpliceCodeHoldSeconds;
            }
        }

        public static void ResetTimer()
        {
            stopwatch.Reset();
            IsRunActive = false;
            IsEnded = false;
            spliceCode = "";
        }

        private void DrawSpliceCheck()
        {
            if (spliceCode.Length == 0) return;

            float h = Screen.height;
            if (IsEnded)
            {
                // Readable on the end screen so mods can compare it with every hidden code.
                spliceStyle.fontSize = Mathf.RoundToInt(h / 40f);
                spliceStyle.normal.textColor = Color.white;
                GUI.Label(new Rect(h * 0.02f, 0f, Screen.width, h * 0.98f), "Run " + RunId + "  Loads " + LoadCount, spliceStyle);
            }

            if (!(IsRunActive && Autosplitter.isLoading) && Time.realtimeSinceStartup >= spliceCodeUntil) return;

            byte shade = (byte)Mathf.Clamp(Plugin.SpliceCheckShade.Value, 0, 255);
            spliceStyle.fontSize = Mathf.RoundToInt(h / 18f);
            spliceStyle.normal.textColor = new Color32(shade, shade, shade, 255);
            GUI.Label(new Rect(h * 0.02f, 0f, Screen.width, h * (IsEnded ? 0.94f : 0.98f)), spliceCode, spliceStyle);
        }

        private void UpdateMetrics(int fontSize, Font font)
        {
            if (fontSize == lastFontSize && font == lastFont) return;

            lastFontSize = fontSize;
            lastFont = font;

            float maxDigit = 0f;
            for (int i = 0; i <= 9; i++)
            {
                float w = timerStyle.CalcSize(new GUIContent(i.ToString())).x;
                if (w > maxDigit) maxDigit = w;
            }

            cachedDigitWidth = Mathf.Ceil(Mathf.Max(maxDigit, fontSize * 0.55f));
            cachedColonWidth = Mathf.Ceil(Mathf.Max(timerStyle.CalcSize(new GUIContent(":")).x * 1.15f, fontSize * 0.3f));
            cachedDotWidth = Mathf.Ceil(Mathf.Max(timerStyle.CalcSize(new GUIContent(".")).x * 1.15f, fontSize * 0.3f));
        }

        private void OnGUI()
        {
            DrawSpliceCheck();

            if (!Plugin.ShowOnScreenTimer.Value) return;

            string currentScene = SceneManager.GetActiveScene().name;
            if (currentScene == "TitleScreen" && !IsRunActive && !IsEnded) return;

            int fontSize = Mathf.RoundToInt(Plugin.TimerFontSize.Value);
            timerStyle.fontSize = fontSize;
            shadowStyle.fontSize = fontSize;

            Font activeFont = InventoryOverlay.GameFont;
            if (activeFont != null)
            {
                timerStyle.font = activeFont;
                shadowStyle.font = activeFont;
            }

            UpdateMetrics(fontSize, activeFont);

            if (IsEnded)
            {
                timerStyle.normal.textColor = new Color(0.2f, 1f, 0.5f);
            }
            else if (Autosplitter.isLoading)
            {
                timerStyle.normal.textColor = new Color(1f, 0.85f, 0.2f);
            }
            else
            {
                timerStyle.normal.textColor = Color.white;
            }

            string formattedTime = FormatTime(stopwatch.Elapsed);

            // Compute fixed total width for the formatted string
            float totalWidth = 0f;
            for (int i = 0; i < formattedTime.Length; i++)
            {
                char c = formattedTime[i];
                totalWidth += (c == ':') ? cachedColonWidth : (c == '.') ? cachedDotWidth : cachedDigitWidth;
            }

            float height = fontSize + 10f;
            float startX = Screen.width - totalWidth - 25f;
            float y = 15f;

            // Render each character in its own fixed slot to eliminate jitter
            float currentX = startX;
            for (int i = 0; i < formattedTime.Length; i++)
            {
                char c = formattedTime[i];
                float slotWidth = (c == ':') ? cachedColonWidth : (c == '.') ? cachedDotWidth : cachedDigitWidth;

                string charStr = GetCharString(c);
                Rect shadowRect = new Rect(currentX + 2, y + 2, slotWidth, height);
                Rect textRect = new Rect(currentX, y, slotWidth, height);

                GUI.Label(shadowRect, charStr, shadowStyle);
                GUI.Label(textRect, charStr, timerStyle);

                currentX += slotWidth;
            }
        }

        private static readonly string[] DigitStrings = new string[] { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };
        private static readonly string ColonString = ":";
        private static readonly string DotString = ".";
        private static readonly string SpaceString = " ";

        private static string GetCharString(char c)
        {
            if (c >= '0' && c <= '9') return DigitStrings[c - '0'];
            if (c == ':') return ColonString;
            if (c == '.') return DotString;
            if (c == ' ') return SpaceString;
            return c.ToString();
        }

        // Every part comes from the same TimeSpan; mixing a rounded TimeSpan with seconds % 1 showed 13.99 between 12.98 and 13.00.
        internal static string FormatTime(TimeSpan ts)
        {
            int hundredths = ts.Milliseconds / 10;
            if (ts.TotalHours >= 1)
            {
                return string.Format("{0}:{1:D2}:{2:D2}.{3:D2}", (int)ts.TotalHours, ts.Minutes, ts.Seconds, hundredths);
            }
            return string.Format("{0:D2}:{1:D2}.{2:D2}", ts.Minutes, ts.Seconds, hundredths);
        }
    }
}
