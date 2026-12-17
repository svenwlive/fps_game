using UnityEngine;

// One lifetime, one report, even when several colliders touch the player.
public sealed class WaveEnemy : MonoBehaviour
{
    WaveDirector director;
    bool reported;

    public void Initialize(WaveDirector owner) { director = owner; }

    public bool TryContact()
    {
        if (reported) return false;
        reported = true;
        return true;
    }

    public void ReportContact(bool playerSurvived)
    {
        if (director != null) director.EnemyContact(playerSurvived);
    }

    void OnDestroy()
    {
        if (!reported && director != null) director.EnemyDestroyed();
    }
}
