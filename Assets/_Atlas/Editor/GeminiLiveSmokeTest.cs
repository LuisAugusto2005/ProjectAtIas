using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Atlas.Gemini;
using UnityEditor;
using UnityEngine;

namespace Atlas.EditorTools
{
    public static class GeminiLiveSmokeTest
    {
        private static readonly Stack<IEnumerator> routines = new Stack<IEnumerator>();
        private static AsyncOperation pendingOperation;
        private static GeminiService service;
        private static double deadline;
        private static bool receivedResponse;

        // Explicit batch command only. Ordinary test suites never contact Gemini.
        public static void Run()
        {
            service = GeminiService.EnsureInstance();
            if (!service.IsConfigured) throw new InvalidOperationException("Configure a Gemini API key before running the live smoke test.");
            deadline = EditorApplication.timeSinceStartup + service.requestTimeout + 10;
            routines.Push(service.Chat("Answer the user's request in Brazilian Portuguese. Use one short sentence.",
                "Confirm that the navigator is ready to describe points of interest.", reply => receivedResponse = !string.IsNullOrWhiteSpace(reply)));
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup > deadline) { Finish(false); return; }
                if (pendingOperation != null)
                {
                    if (!pendingOperation.isDone) return;
                    pendingOperation = null;
                }
                while (routines.Count > 0)
                {
                    var routine = routines.Peek();
                    if (!routine.MoveNext()) { routines.Pop(); (routine as IDisposable)?.Dispose(); continue; }
                    if (routine.Current is IEnumerator nested) { routines.Push(nested); continue; }
                    if (routine.Current is AsyncOperation operation) pendingOperation = operation;
                    return;
                }
                Finish(receivedResponse);
            }
            catch (Exception)
            {
                // Do not write exception messages that could contain request details.
                Finish(false);
            }
        }

        private static void Finish(bool passed)
        {
            EditorApplication.update -= Tick;
            while (routines.Count > 0) (routines.Pop() as IDisposable)?.Dispose();
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/gemini-live-smoke.json", "{\"passed\":" + (passed ? "true" : "false") + "}");
            if (service != null) UnityEngine.Object.DestroyImmediate(service.gameObject);
            Debug.Log(passed ? "Gemini live smoke test passed." : "Gemini live smoke test failed. Check API access and configuration.");
            EditorApplication.Exit(passed ? 0 : 1);
        }
    }
}
