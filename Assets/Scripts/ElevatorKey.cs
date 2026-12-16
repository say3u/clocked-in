using UnityEngine;
using UnityEngine.AI;

// Put on the lobby release keycard inside the lab (it needs a collider).
// Picking it up makes the monster go crazy and chase you faster.
public class ElevatorKey : Interactable
{
    public float crazySpeed = 4.2f;   // player walks at 2 and sprints at 4.5
    public string message = "Got the lobby release keycard. Get back to the elevators. RUN.";

    public override string Prompt => "Press E to take the keycard";

    public override void Interact(PlayerInteract player)
    {
        PlayerInteract.hasKey = true;
        GameAudio.KeyPickup();
        player.ShowMessage(message);

        var monster = FindAnyObjectByType<MonsterFollow>();
        if (monster != null)
        {
            monster.speed = crazySpeed;
            var agent = monster.GetComponent<NavMeshAgent>();
            if (agent != null)
            {
                agent.speed = crazySpeed;
                agent.acceleration = Mathf.Max(agent.acceleration, 20f);   // reacts faster when turning corners
            }
        }

        Destroy(gameObject);
    }
}
