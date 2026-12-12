using UnityEngine;

// Put on any object the player can pick up as a clue. It needs a collider.
public class Clue : MonoBehaviour
{
    [TextArea] public string message = "D0n't stay past midnight";
    public int codePosition = 0;   // which spot in the door code (0 = first digit)
    public int digit = 0;          // the number hidden in the message
}
