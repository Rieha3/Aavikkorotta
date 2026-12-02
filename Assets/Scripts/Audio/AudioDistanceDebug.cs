using UnityEngine;

public class AudioDistanceDebug : MonoBehaviour
{
    public Transform bird;
    private float timer;

    void Update()
    {
        timer += Time.deltaTime;
        if (timer < 1f) return;
        timer = 0f;

        AudioListener listener = FindObjectOfType<AudioListener>();
        if (listener == null) { Debug.Log("Ei AudioListeneriä!"); return; }
        if (bird == null) { Debug.Log("Bird-kenttä tyhjä!"); return; }

        float dist = Vector3.Distance(listener.transform.position, bird.position);
        //Debug.Log($"Etäisyys lintuun: {dist:F1}");
    }
}