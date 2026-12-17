using System;

static class Test
{
    static int failures;
    static float Value(WaveProgress p, string name)
    {
        var property = typeof(WaveProgress).GetProperty(name);
        if (property == null) throw new Exception("Missing timing property: " + name);
        return (float)property.GetValue(p);
    }
    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    static void Equal(float actual, float expected) { Check(Math.Abs(actual - expected) < 0.0001f, $"expected {expected}, got {actual}"); }
    static void Run(string name, Action test) { try { test(); Console.WriteLine("PASS " + name); } catch (Exception e) { failures++; Console.WriteLine("FAIL " + name + ": " + e.Message); } }
    static void Main()
    {
        Run("completed wave duration is recorded", () => {
            var p = new WaveProgress(1); p.AdvanceTime(2.5f); p.EnemyKilled();
            Equal(Value(p, "LastWaveDuration"), 2.5f);
        });
        Run("countdown is total time but not active wave time", () => {
            var p = new WaveProgress(1); p.AdvanceTime(2); p.EnemyKilled(); p.AdvanceTime(3);
            Equal(Value(p, "LastWaveDuration"), 2); Equal(Value(p, "TotalDuration"), 5); Equal(Value(p, "CurrentWaveDuration"), 2);
            p.AdvanceTime(2); Check(p.State == WaveState.Active && p.WaveNumber == 2, "second wave did not start");
            Equal(Value(p, "CurrentWaveDuration"), 0); p.AdvanceTime(1); Equal(Value(p, "CurrentWaveDuration"), 1); Equal(Value(p, "TotalDuration"), 8);
        });
        Run("victory freezes final times", () => {
            var p = new WaveProgress(1);
            for (int wave = 1; wave <= 5; wave++) {
                p.AdvanceTime(wave); int count = p.RemainingEnemies;
                for (int i = 0; i < count; i++) p.EnemyKilled();
                if (wave < 5) p.AdvanceTime(5);
            }
            Check(p.State == WaveState.Victory, "expected victory"); Equal(Value(p, "LastWaveDuration"), 5); Equal(Value(p, "TotalDuration"), 35);
            p.AdvanceTime(100); Equal(Value(p, "TotalDuration"), 35);
        });
        Run("fatal last contact is defeat and freezes time", () => {
            var p = new WaveProgress(1); p.AdvanceTime(2); p.EnemyContact(false); p.AdvanceTime(5);
            Check(p.State == WaveState.Defeat, "fatal contact must defeat"); Equal(Value(p, "LastWaveDuration"), 0); Equal(Value(p, "TotalDuration"), 2);
        });
        Run("pause, death during wait and restart", () => {
            var p = new WaveProgress(1); p.AdvanceTime(0); p.AdvanceTime(-1); Equal(Value(p, "TotalDuration"), 0);
            p.AdvanceTime(1); p.EnemyKilled(); p.AdvanceTime(2); p.PlayerDied(); p.AdvanceTime(9);
            Check(p.State == WaveState.Defeat, "death during wait"); Equal(Value(p, "TotalDuration"), 3);
            var restart = new WaveProgress(1); Equal(Value(restart, "TotalDuration"), 0); Equal(Value(restart, "LastWaveDuration"), 0);
        });
        Run("duration format shows minutes and seconds", () => {
            var method = typeof(WaveProgress).GetMethod("FormatDuration");
            Check(method != null, "missing duration formatter");
            Check((string)method.Invoke(null, new object[] { 125.9f }) == "02:05.9", "wrong formatted duration");
        });
        Environment.ExitCode = failures == 0 ? 0 : 1;
    }
}
