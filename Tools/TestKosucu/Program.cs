using System;
using System.Globalization;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

/// <summary>[Test] ve [TestCase] işaretli metotları bulup çalıştırır. Hata varsa çıkış kodu 1'dir.</summary>
internal static class Program
{
    private static int Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        int passed = 0, failed = 0;

        foreach (Type type in Assembly.GetExecutingAssembly().GetTypes()
                     .Where(t => t.GetCustomAttribute<TestFixtureAttribute>() != null).OrderBy(t => t.Name))
        foreach (MethodInfo method in type.GetMethods())
        {
            var cases = method.GetCustomAttributes<TestCaseAttribute>().Select(c => c.Arguments).ToList();
            if (method.GetCustomAttribute<TestAttribute>() != null) cases.Add(Array.Empty<object>());

            foreach (object[] arguments in cases)
            {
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
