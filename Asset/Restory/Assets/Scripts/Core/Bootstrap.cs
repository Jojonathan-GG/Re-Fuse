using UnityEngine;
using UnityEngine.EventSystems;

namespace Restory
{
    public class Bootstrap : MonoBehaviour
    {
        private void Awake()
        {
            Application.targetFrameRate = 60;
            Application.runInBackground = true;

            if (Object.FindFirstObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            var go = new GameObject("Game");
            var director = go.AddComponent<GameDirector>();
            director.Build();

            if (HasArg("-autotest"))
            {
                var test = go.AddComponent<AutoTest>();
                test.director = director;
                test.Begin();
            }
        }

        private static bool HasArg(string name)
        {
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++)
                if (args[i] == name) return true;
            return false;
        }
    }
}
