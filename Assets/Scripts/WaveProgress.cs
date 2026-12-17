using System;

public enum WaveState { Active, Waiting, Victory, Defeat }

public sealed class WaveProgress
{
    public int WaveNumber { get; private set; }
    public int WaveSize { get; private set; }
    public int RemainingEnemies { get; private set; }
    public WaveState State { get; private set; }
    public float WaitRemaining { get; private set; }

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
        if (State != WaveState.Waiting || seconds <= 0f) return;
        WaitRemaining -= seconds;
        if (WaitRemaining > 0.00001f) return;
        WaveNumber++;
        WaveSize = WaveNumber == 2 ? WaveSize * 2 : WaveSize + 5;
        RemainingEnemies = WaveSize;
        WaitRemaining = 0f;
        State = WaveState.Active;
    }
}
