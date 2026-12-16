using UnityEngine;

// How close the monster "feels" to the player, from 0 (far away) to 1 (right on top of you).
// Used by the heartbeat and the camera shake. If a wall is in between, the monster has to be
// a lot closer before you feel it, so you don't get a racing heart through the wall.
public static class MonsterCloseness
{
    // through a wall, the monster counts as this many times farther away
    public const float WallMultiplier = 2.5f;

    public static float Get(Vector3 from, MonsterFollow monster, float range)
    {
        if (!MonsterFollow.HasAppeared) return 0f;   // it isn't there until the power cuts
        float distance = Vector3.Distance(from, monster.transform.position);
        if (IsBehindWall(from, monster)) distance *= WallMultiplier;
        return 1f - Mathf.Clamp01(distance / range);
    }

    public static bool IsBehindWall(Vector3 from, MonsterFollow monster)
    {
        // same layer Brady's monster vision uses for walls
        int walls = LayerMask.GetMask("Obstruction");
        if (walls == 0) return false;

        Vector3 to = monster.transform.position + Vector3.up * 1.2f;
        return Physics.Linecast(from, to, walls, QueryTriggerInteraction.Ignore);
    }
}
