using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace CodexOverture.Tests
{
    [AttributeUsage(AttributeTargets.Method)]
    internal sealed class TestAttribute : Attribute
    {
    }

    internal static class Assert
    {
        internal static void Equal<T>(T expected, T actual, string what)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new Exception(what + ": expected <" + expected + "> but was <" + actual + ">");
        }

        internal static void True(bool condition, string what)
        {
            if (!condition) throw new Exception(what);
        }

        internal static T Throws<T>(Action action) where T : Exception
        {
            try { action(); }
            catch (T error) { return error; }
            throw new Exception("expected " + typeof(T).Name);
        }
    }

    // Runs every static method marked [Test]; an optional argument filters by name.
    internal static class TestRunner
    {
        [STAThread]
        private static int Main(string[] args)
        {
            string filter = args.Length > 0 ? args[0] : null;
            int passed = 0, failed = 0;
            var flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            foreach (Type type in typeof(TestRunner).Assembly.GetTypes().OrderBy(t => t.FullName))
            {
                foreach (MethodInfo method in type.GetMethods(flags).Where(m => m.IsDefined(typeof(TestAttribute), false)))
                {
                    string name = type.Name + "." + method.Name;
                    if (filter != null && name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;
                    try
                    {
                        method.Invoke(null, null);
                        passed++;
                        Console.WriteLine("PASS " + name);
                    }
                    catch (TargetInvocationException error)
                    {
                        failed++;
                        Console.WriteLine("FAIL " + name + ": " + error.InnerException.Message);
                    }
                }
            }
            Console.WriteLine(passed + " passed, " + failed + " failed");
            // Several tests write files over the 128 MB limit; nothing is kept between runs.
            try { Directory.Delete(TestFiles.Parent, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return failed == 0 && passed > 0 ? 0 : 1;
        }
    }
}
