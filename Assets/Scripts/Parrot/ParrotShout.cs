using UnityEngine;

public class ParrotShout : MonoBehaviour
{
    public AudioSource audioSource;
    public AudioClip audioClip;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            if(audioClip != null)
            {
                audioSource.clip = audioClip;
            }
            audioSource.Play();
        }
    }

}
