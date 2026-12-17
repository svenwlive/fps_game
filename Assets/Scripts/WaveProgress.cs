using System;

public enum WaveState { Active, Waiting, Victory, Defeat }

public sealed class WaveProgress
{
    public int WaveNumber { get; private set; }
    public int WaveSize { get; private set; }
    public int RemainingEnemies { get; private set; }
    public WaveState State { get; private set; }
    public float WaitRemaining { get; private set; }
    public float CurrentWaveDuration { get; private set; }
    public float LastWaveDuration { get; private set; }
    public float TotalDuration { get; private set; }

    public static string FormatDuration(float seconds)
    {
        var time = TimeSpan.FromSeconds(Math.Max(0f, seconds));
        return string.Format("{0:00}:{1:00}.{2}", (int)time.TotalMinutes, time.Seconds, time.Milliseconds / 100);
    }

    public WaveProgress(int baselineEnemies)
    {
        if (baselineEnemies < 1) throw new ArgumentOutOfRangeException(nameof(baselineEnemies));
        WaveNumber = 1;
        WaveSize = RemainingEnemies = baselineEnemies;
        State = WaveState.Active;
    }

    public void EnemyKilled()
    {
        if (State != WaveState.Active || RemainingEnemies <= 0) return;
        RemainingEnemies--;
        if (RemainingEnemies != 0) return;
        LastWaveDuration = CurrentWaveDuration;
        if (WaveNumber == 5) State = WaveState.Victory;
        else { State = WaveState.Waiting; WaitRemaining = 5f; }
    }

    public void EnemyContact(bool playerSurvived)
    {
        if (State != WaveState.Active || RemainingEnemies <= 0) return;
        if (!playerSurvived) { RemainingEnemies--; State = WaveState.Defeat; return; }
        EnemyKilled();
    }

    public void PlayerDied()
    {
        if (State == WaveState.Active || State == WaveState.Waiting) State = WaveState.Defeat;
    }

    public void AdvanceTime(float seconds)
    {
        if (seconds <= 0f || State == WaveState.Victory || State == WaveState.Defeat) return;
        TotalDuration += seconds;
        if (State == WaveState.Active) { CurrentWaveDuration += seconds; return; }
        WaitRemaining -= seconds;
        if (WaitRemaining > 0.00001f) return;
        WaveNumber++;
        WaveSize = WaveNumber == 2 ? WaveSize * 2 : WaveSize + 5;
        RemainingEnemies = WaveSize;
        CurrentWaveDuration = 0f;
        WaitRemaining = 0f;
        State = WaveState.Active;
    }
}
