using Atlas.Core;
using NUnit.Framework;

public class BurnClockTests
{
    [Test] public void Walking_BurnsOneSecondPerSecond() => Assert.AreEqual(49f, BurnClock.Step(50f, 1f, 3f, false, false), 1e-4f);
    [Test] public void Running_BurnsFaster() => Assert.AreEqual(47f, BurnClock.Step(50f, 1f, 3f, true, false), 1e-4f);
    [Test] public void Paused_ByDialogueOrMinigame_DoesNotBurn() => Assert.AreEqual(50f, BurnClock.Step(50f, 5f, 3f, true, true), 1e-4f);
}
