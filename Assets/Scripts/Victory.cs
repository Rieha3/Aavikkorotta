using UnityEngine;
using UnityEngine.SceneManagement;

public class Victory : MonoBehaviour
{
    public Guard guard;
    public string sceneToLoad;
    public float countdown = 5;
    private float timer = 0;
    public bool isStarted = false;


    private void FixedUpdate()
    {

        if (guard.GetState() == NPC_State.Dead && !isStarted)
        {
            isStarted = true;
        }
        if(isStarted)
        {
            if(timer < countdown)
            {
                timer += Time.deltaTime;
                return;
            }
            SceneManager.LoadScene(sceneToLoad);
            Destroy(gameObject);
        }
    }
}
