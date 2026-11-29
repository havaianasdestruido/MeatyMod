using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace Oink
{
    public static class OinkEntry
    {
        private static bool _injected;
        private static Game _game;
        private static object _screenManager;
        private static OinkConfig _config;
        private static OinkHook _hook;
        private static bool _enabled = true;
        private static Dictionary<Keys, bool> _lastKeys = new Dictionary<Keys, bool>();
        private static bool _hadScreen;
        private static bool _loggedMissingScreenManager;
        private static bool _hasCachedToggleKey;
        private static string _cachedToggleKeyRaw;
        private static Keys _cachedToggleKey = Keys.O;
        private static bool _hasCachedPigSkin;
        private static string _cachedPigSkinRaw;
        private static bool _cachedPigSkin = true;
        private static bool _hasCachedSpeed;
        private static string _cachedSpeedRaw;
        private static float _cachedSpeed = 1.35f;

        public static void Inject(Game game)
        {
            if (_injected)
            {
                return;
            }

            _game = game;
            _config = OinkConfig.Load();
            FindScreenManager(game);

            if (_screenManager != null && ParseBool(_config.Enabled, true))
            {
                _enabled = true;
            }

            if (!game.Components.Contains(_hook))
            {
                _hook = new OinkHook(game);
                game.Components.Add(_hook);
            }

            _injected = true;
            Log("Oink injected.");
        }

        public static Game Game => _game;
        public static object ScreenManager => _screenManager;
        public static OinkConfig Config => _config;
        public static bool Enabled => _enabled;

        public static void Update()
        {
            if (!_injected || _config == null)
            {
                return;
            }

            var toggleKey = GetToggleKey(_config.ToggleKey);
            bool now = IsKeyDown(toggleKey);
            bool was = _lastKeys.TryGetValue(toggleKey, out bool w) && w;
            _lastKeys[toggleKey] = now;

            if (now && !was)
            {
                SetEnabled(!_enabled);
            }

            if (_screenManager == null)
            {
                FindScreenManager(_game);
            }

            object gameScreen = _screenManager == null ? null : OinkReflect.FindGameScreen(_screenManager);
            bool hasScreen = gameScreen != null;
            if (hasScreen != _hadScreen)
            {
                _hadScreen = hasScreen;
                Log(hasScreen ? "Game screen found: " + gameScreen.GetType().FullName : "Game screen lost (null).");
            }
            if (_enabled)
            {
                if (GetPigSkin(_config.PigSkin))
                {
                    OinkSkin.Apply(_game, gameScreen, _config);
                }
                OinkSpeed.Apply(gameScreen, GetSpeedMultiplier(_config.SpeedMultiplier));
            }
            else
            {
                OinkSkin.Restore(gameScreen);
            }
        }

        public static void SetEnabled(bool value)
        {
            _enabled = value;
            Log("Oink " + (value ? "enabled." : "disabled."));
        }

        private static void FindScreenManager(Game game)
        {
            try
            {
                var components = game.Components;
                for (var i = 0; i < components.Count; i++)
                {
                    var c = components[i];
                    if (c != null && string.Equals(c.GetType().FullName, "Blood.ScreenManager", StringComparison.Ordinal))
                    {
                        _screenManager = c;
                        _loggedMissingScreenManager = false;
                        return;
                    }
                }
                if (!_loggedMissingScreenManager)
                {
                    _loggedMissingScreenManager = true;
                    Log("ScreenManager not found in Components.");
                }
            }
            catch (Exception ex)
            {
                Log("FindScreenManager failed: " + ex.Message);
            }
        }

        private static Keys GetToggleKey(string raw)
        {
            if (!_hasCachedToggleKey || !string.Equals(raw, _cachedToggleKeyRaw, StringComparison.Ordinal))
            {
                _cachedToggleKeyRaw = raw;
                _cachedToggleKey = ParseKey(raw, Keys.O);
                _hasCachedToggleKey = true;
            }
            return _cachedToggleKey;
        }

        private static bool GetPigSkin(string raw)
        {
            if (!_hasCachedPigSkin || !string.Equals(raw, _cachedPigSkinRaw, StringComparison.Ordinal))
            {
                _cachedPigSkinRaw = raw;
                _cachedPigSkin = ParseBool(raw, true);
                _hasCachedPigSkin = true;
            }
            return _cachedPigSkin;
        }

        private static float GetSpeedMultiplier(string raw)
        {
            if (!_hasCachedSpeed || !string.Equals(raw, _cachedSpeedRaw, StringComparison.Ordinal))
            {
                _cachedSpeedRaw = raw;
                _cachedSpeed = ParseFloat(raw, 1.35f);
                _hasCachedSpeed = true;
            }
            return _cachedSpeed;
        }

        private static bool IsKeyDown(Keys key)
        {
            try
            {
                return Keyboard.GetState().IsKeyDown(key);
            }
            catch
            {
                return false;
            }
        }

        private static Keys ParseKey(string s, Keys fallback)
        {
            try
            {
                return (Keys)Enum.Parse(typeof(Keys), s, ignoreCase: true);
            }
            catch
            {
                return fallback;
            }
        }

        private static bool ParseBool(string s, bool fallback)
        {
            bool value;
            if (bool.TryParse(s, out value))
            {
                return value;
            }
            return fallback;
        }

        private static float ParseFloat(string s, float fallback)
        {
            float value;
            if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
            {
                return value;
            }
            return fallback;
        }

        public static void Log(string message)
        {
            try
            {
                string dir = AppDomain.CurrentDomain.BaseDirectory;
                File.AppendAllText(Path.Combine(dir, "oink.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + message + Environment.NewLine);
            }
            catch
            {
            }
        }
    }
}
