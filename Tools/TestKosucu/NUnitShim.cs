// NUnit'in yalnız bu projede kullanılan küçük bir taklidi. Unity'de bunun yerine gerçek NUnit kullanılır.
using System;

namespace NUnit.Framework
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class TestFixtureAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class TestAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public sealed class TestCaseAttribute : Attribute
    {
        public object[] Arguments { get; }
        public TestCaseAttribute(params object[] arguments) => Arguments = arguments;
    }

    public sealed class AssertionException : Exception
    {
        public AssertionException(string message) : base(message) { }
    }

    public static class TestContext
    {
        public static void WriteLine(string text) => Console.WriteLine("      " + text);
    }

    public static class Assert
    {
        public static void AreEqual(double expected, double actual, double delta) =>
            Check(Math.Abs(expected - actual) <= delta, $"beklenen {expected} ± {delta}, gelen {actual}");

        public static void AreEqual(object expected, object actual, string message = "")
        {
            bool equal = expected is int || expected is long
                ? Convert.ToInt64(expected) == Convert.ToInt64(actual)
                : Equals(expected, actual);
            Check(equal, $"beklenen {expected}, gelen {actual}. {message}");
        }

        public static void IsTrue(bool condition, string message = "") => Check(condition, "doğru bekleniyordu. " + message);
        public static void IsFalse(bool condition, string message = "") => Check(!condition, "yanlış bekleniyordu. " + message);

        public static void Less(double left, double right) => Check(left < right, $"{left} < {right} olmalıydı");
        public static void Greater(double left, double right) => Check(left > right, $"{left} > {right} olmalıydı");
        public static void LessOrEqual(double left, double right) => Check(left <= right, $"{left} <= {right} olmalıydı");

        public static void Less(double left, double right, string message = "") => Check(left < right, $"{left} < {right} olmalıydı. {message}");
        public static void Greater(double left, double right, string message = "") => Check(left > right, $"{left} > {right} olmalıydı. {message}");

        public static void GreaterOrEqual(double left, double right, string message = "") =>
            Check(left >= right, $"{left} >= {right} olmalıydı. {message}");

        public static void Throws<T>(Action code) where T : Exception
        {
            try { code(); }
            catch (Exception e) when (e.GetType() == typeof(T)) { return; }
            Check(false, typeof(T).Name + " bekleniyordu");
        }

        private static void Check(bool passed, string message)
        {
            if (!passed) throw new AssertionException(message);
        }
    }
}
