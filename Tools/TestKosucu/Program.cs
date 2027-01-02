using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

/// <summary>[Test] ve [TestCase] işaretli metotları bulup çalıştırır. Hata varsa çıkış kodu 1'dir.
/// "--parca 2/4" yalnız dörtte birini çalıştırır: parçalar aynı anda ayrı süreçlerde koşabilir.</summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        int passed = 0, failed = 0, part = 0, parts = 1, number = 0;
        int at = Array.IndexOf(args, "--parca");
        if (at >= 0)
        {
            string[] text = args[at + 1].Split('/');
            part = int.Parse(text[0]) - 1;
            parts = int.Parse(text[1]);
            if (parts < 1 || part < 0 || part >= parts) throw new ArgumentException("Parça 1/n ile n/n arasında olmalı.");
        }

        foreach (Type type in Assembly.GetExecutingAssembly().GetTypes()
                     .Where(t => t.GetCustomAttribute<TestFixtureAttribute>() != null).OrderBy(t => t.Name))
        foreach (MethodInfo method in type.GetMethods())
        {
            var cases = method.GetCustomAttributes<TestCaseAttribute>().Select(c => c.Arguments).ToList();
            if (method.GetCustomAttribute<TestAttribute>() != null) cases.Add(Array.Empty<object>());

            foreach (object[] arguments in cases)
            {
                if (number++ % parts != part) continue;
                string name = $"{type.Name}.{method.Name}({string.Join(", ", arguments)})";
                try
                {
                    method.Invoke(Activator.CreateInstance(type), arguments);
                    Console.WriteLine("GEÇTİ " + name);
                    passed++;
                }
                catch (Exception e)
                {
                    Console.WriteLine($"KALDI {name}\n      {(e.InnerException ?? e).Message}");
                    failed++;
                }
            }
        }

        Console.WriteLine($"\nToplam {passed + failed}, geçen {passed}, kalan {failed}");
        return failed == 0 && passed > 0 ? 0 : 1;
    }
}
