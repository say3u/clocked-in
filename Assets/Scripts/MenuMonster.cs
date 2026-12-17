using System.Collections;
using UnityEngine;

// Main menu: the monster is only there when the light flickers.
// Most of the time the spot is empty. Every so often the red light stutters, the monster
// shows up for a moment, and when the light settles it's gone again, sometimes a little closer.
public class MenuMonster : MonoBehaviour
{
    public GameObject monster;
    public Light flickerLight;

    [Header("Timing (seconds)")]
    public float minWait = 3f;
    public float maxWait = 7f;
    public float firstWait = 2f;

    [Header("Getting closer")]
    public Vector3 nearestOffset = new Vector3(-0.1f, 0f, -0.3f);   // how far it can creep toward the camera
    public int stepsToNearest = 4;                                   // appearances before it's at its closest
    [Range(0f, 1f)] public float chanceToStepCloser = 0.5f;

    float baseIntensity;
    Vector3 farPosition;
    int step;

    void Start()
    {
        if (monster == null || flickerLight == null) { enabled = false; return; }
        baseIntensity = flickerLight.intensity;
        farPosition = monster.transform.position;
        monster.SetActive(false);
        StartCoroutine(Loop());
    }

    IEnumerator Loop()
    {
        yield return new WaitForSecondsRealtime(firstWait);
        while (true)
        {
            yield return Flicker();
            yield return new WaitForSecondsRealtime(Random.Range(minWait, maxWait));
        }
    }

    IEnumerator Flicker()
    {
        if (step < stepsToNearest && Random.value < chanceToStepCloser) step++;
        monster.transform.position = farPosition + nearestOffset * (step / (float)Mathf.Max(1, stepsToNearest));

        int flashes = Random.Range(3, 7);
        int showOn = Random.Range(1, flashes);   // the monster is there for two or three flashes in a row
        for (int i = 0; i < flashes; i++)
        {
            flickerLight.intensity = 0f;
            monster.SetActive(false);
            yield return new WaitForSecondsRealtime(Random.Range(0.04f, 0.12f));

            flickerLight.intensity = baseIntensity * Random.Range(0.6f, 1.4f);
            monster.SetActive(i >= showOn - 1 && i <= showOn + (Random.value < 0.5f ? 1 : 0));
            yield return new WaitForSecondsRealtime(Random.Range(0.05f, 0.18f));
        }

        flickerLight.intensity = baseIntensity;
        monster.SetActive(false);
    }

    void OnDisable()
    {
        if (flickerLight != null && baseIntensity > 0f) flickerLight.intensity = baseIntensity;
    }
}
