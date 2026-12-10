using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace Restory.EditorTools
{
    /// <summary>
    /// Batch-mode NUnit runner for EditMode tests. Unity's -runTests was not
    /// producing a result file in this project, so we invoke [Test] methods
    /// directly; PlayerPrefs and Resources work normally inside the Editor.
    /// </summary>
    public static class TestRunnerShim
    {
        public static void Run()
        {
            int pass = 0, fail = 0;
            var lines = new System.Collections.Generic.List<string>();

            var asm = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(a => a.GetName().Name == "Restory.EditorTests");
            if (asm == null)
            {
                Debug.LogError("TEST_SHIM_NO_ASSEMBLY");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }

            foreach (var type in asm.GetTypes().OrderBy(t => t.Name))
            {
                var tests = type.GetMethods().Where(m => m.GetCustomAttribute<NUnit.Framework.TestAttribute>() != null).ToArray();
                if (tests.Length == 0) continue;
                var setup = type.GetMethods().FirstOrDefault(m => m.GetCustomAttribute<NUnit.Framework.SetUpAttribute>() != null);
                var teardown = type.GetMethods().FirstOrDefault(m => m.GetCustomAttribute<NUnit.Framework.TearDownAttribute>() != null);

                foreach (var m in tests)
                {
                    object instance = Activator.CreateInstance(type);
                    string name = type.Name + "." + m.Name;
                    try
                    {
                        setup?.Invoke(instance, null);
                        m.Invoke(instance, null);
                        teardown?.Invoke(instance, null);
                        lines.Add("PASS " + name);
                        pass++;
                    }
                    catch (Exception e)
                    {
                        var ex = e is TargetInvocationException tie ? tie.InnerException : e;
                        lines.Add("FAIL " + name + " :: " + ex.GetType().Name + ": " + ex.Message);
                        fail++;
                    }
                }
            }

            lines.Add("TESTS " + pass + "/" + (pass + fail));
            Directory.CreateDirectory("Logs");
            File.WriteAllLines("Logs/editmode-shim.log", lines.ToArray());
            Debug.Log("TEST_SHIM " + pass + "/" + (pass + fail));

            if (Application.isBatchMode) EditorApplication.Exit(fail == 0 ? 0 : 1);
        }
    }
}
