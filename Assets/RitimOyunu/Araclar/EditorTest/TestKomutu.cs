using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace RitimOyunu.Araclar
{
    [InitializeOnLoad]
    static class TestKomutu
    {
        static readonly TestRunnerApi Api;

        static TestKomutu()
        {
            Api = ScriptableObject.CreateInstance<TestRunnerApi>();
            Api.RegisterCallbacks(new Dinleyici());
            AjanKoprusu.Kaydet("testler", () =>
                Api.Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode })));
        }

        class Dinleyici : ICallbacks
        {
            public void RunStarted(ITestAdaptor testler) => AjanKoprusu.Yaz("TESTLER BAŞLADI");
            public void RunFinished(ITestResultAdaptor s) =>
                AjanKoprusu.Yaz($"TESTLER BİTTİ geçen {s.PassCount}, kalan {s.FailCount}, atlanan {s.SkipCount}, süre {s.Duration:F1} sn");
            public void TestStarted(ITestAdaptor test) { }
            public void TestFinished(ITestResultAdaptor s)
            {
                if (!s.HasChildren && s.TestStatus == TestStatus.Failed)
                    AjanKoprusu.Yaz("TEST KALDI " + s.FullName + ": " + s.Message);
            }
        }
    }
}
