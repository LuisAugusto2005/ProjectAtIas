using System.Collections;
using Atlas.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class PauseMenuTests
{
    [UnityTest]
    public IEnumerator OpenStopsTime_CloseRestoresIt()
    {
        var go = new GameObject("Pause Menu");
        var menu = go.AddComponent<PauseMenuController>();
        yield return null;

        menu.Open();
        Assert.IsTrue(menu.IsOpen);
        Assert.AreEqual(0f, Time.timeScale);
        yield return null;

        menu.Close();
        Assert.IsFalse(menu.IsOpen);
        Assert.AreEqual(1f, Time.timeScale);
        Object.Destroy(go);
    }
}
