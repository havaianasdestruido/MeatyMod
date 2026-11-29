using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace Oink
{
    public static class OinkReflect
    {
        private const BindingFlags InstanceFieldFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        private static readonly object _fieldCacheLock = new object();
        private static readonly Dictionary<Type, Dictionary<string, FieldInfo>> _fieldCache = new Dictionary<Type, Dictionary<string, FieldInfo>>();
        private static readonly Dictionary<Type, Dictionary<string, bool>> _loggedMissingFields = new Dictionary<Type, Dictionary<string, bool>>();
        private static bool _loggedNoScreensField;
        private static bool _loggedNoGameScreen;
        private static object _lastNoScreensManager;
        private static object _lastNoGameScreenManager;

        public static object FindGameScreen(object screenManager)
        {
            try
            {
                if (screenManager == null)
                {
                    return null;
                }

                var field = ResolveField(screenManager.GetType(), "screens");
                if (field == null)
                {
                    LogNoScreensFieldOnce(screenManager);
                    return null;
                }

                var list = field.GetValue(screenManager) as IList;
                if (list == null)
                {
                    LogNoScreensFieldOnce(screenManager);
                    return null;
                }

                for (var i = 0; i < list.Count; i++)
                {
                    var elem = list[i];
                    if (elem != null)
                    {
                        var fullName = elem.GetType().FullName;
                        if (fullName != null && fullName.StartsWith("Blood.BloodnBacon", StringComparison.Ordinal))
                        {
                            _loggedNoScreensField = false;
                            _loggedNoGameScreen = false;
                            _lastNoScreensManager = null;
                            _lastNoGameScreenManager = null;
                            return elem;
                        }
                    }
                }

                LogNoGameScreenOnce(screenManager);
                return null;
            }
            catch (Exception ex)
            {
                OinkEntry.Log("FindGameScreen failed: " + ex.Message);
                return null;
            }
        }

        public static object GetField(object target, string name)
        {
            if (target == null)
            {
                return null;
            }

            try
            {
                var field = ResolveField(target.GetType(), name);
                if (field == null)
                {
                    return null;
                }

                return field.GetValue(target);
            }
            catch
            {
                return null;
            }
        }

        public static void SetField(object target, string name, object value)
        {
            try
            {
                var targetType = target.GetType();
                var field = ResolveField(targetType, name);
                if (field != null)
                {
                    field.SetValue(target, value);
                }
                else
                {
                    LogMissingFieldOnce(targetType, name);
                }
            }
            catch (Exception ex)
            {
                OinkEntry.Log("Failed to set " + name + ": " + ex.Message);
            }
        }

        // Cache FieldInfo per (Type, fieldName) so per-frame updates avoid O(fields) metadata scans on Blood.BloodnBacon.
        private static FieldInfo ResolveField(Type type, string name)
        {
            lock (_fieldCacheLock)
            {
                if (!_fieldCache.TryGetValue(type, out var byName))
                {
                    byName = new Dictionary<string, FieldInfo>(StringComparer.Ordinal);
                    _fieldCache[type] = byName;
                }

                if (!byName.TryGetValue(name, out var field))
                {
                    field = type.GetField(name, InstanceFieldFlags);
                    byName[name] = field;
                }

                return field;
            }
        }

        private static void LogMissingFieldOnce(Type targetType, string name)
        {
            var shouldLog = false;
            lock (_fieldCacheLock)
            {
                if (!_loggedMissingFields.TryGetValue(targetType, out var logged))
                {
                    logged = new Dictionary<string, bool>(StringComparer.Ordinal);
                    _loggedMissingFields[targetType] = logged;
                }

                if (!logged.ContainsKey(name))
                {
                    logged[name] = true;
                    shouldLog = true;
                }
            }

            if (shouldLog)
            {
                OinkEntry.Log("Field not found: " + name);
            }
        }

        private static void LogNoScreensFieldOnce(object screenManager)
        {
            if (!_loggedNoScreensField || !object.ReferenceEquals(_lastNoScreensManager, screenManager))
            {
                _loggedNoScreensField = true;
                _lastNoScreensManager = screenManager;
                _loggedNoGameScreen = false;
                _lastNoGameScreenManager = null;
                OinkEntry.Log("No screens field on ScreenManager.");
            }
        }

        private static void LogNoGameScreenOnce(object screenManager)
        {
            if (!_loggedNoGameScreen || !object.ReferenceEquals(_lastNoGameScreenManager, screenManager))
            {
                _loggedNoGameScreen = true;
                _lastNoGameScreenManager = screenManager;
                _loggedNoScreensField = false;
                _lastNoScreensManager = null;
                OinkEntry.Log("No BloodnBacon screen active.");
            }
        }
    }
}
