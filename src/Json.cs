using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web.Script.Serialization;

namespace CodexOverture
{
    internal static class Json
    {
        private static JavaScriptSerializer Create()
        {
            return new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 100 };
        }

        internal static string Write(object value)
        {
            return Create().Serialize(value);
        }

        internal static object Read(string text)
        {
            return Create().DeserializeObject(text);
        }

        internal static IDictionary<string, object> ReadObject(string text)
        {
            var value = Read(text) as IDictionary<string, object>;
            if (value == null) throw new ArgumentException("A JSON object was expected.");
            return value;
        }

        internal static string Str(IDictionary<string, object> source, string key)
        {
            object value;
            return source != null && source.TryGetValue(key, out value) ? value as string : null;
        }

        internal static IDictionary<string, object> Obj(IDictionary<string, object> source, string key)
        {
            object value;
            return source != null && source.TryGetValue(key, out value) ? value as IDictionary<string, object> : null;
        }

        internal static double? Num(IDictionary<string, object> source, string key)
        {
            object value;
            if (source == null || !source.TryGetValue(key, out value) || value == null || value is string || value is bool)
                return null;
            try { return Convert.ToDouble(value, CultureInfo.InvariantCulture); }
            catch (InvalidCastException) { return null; }
            catch (FormatException) { return null; }
        }
    }
}
