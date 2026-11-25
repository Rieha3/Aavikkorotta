using System.Collections.Generic;
using UnityEngine;


// When a scene starts, puts the player at the arrival point whose label matches SceneTravel.ArrivalId,
// and makes it the respawn point. No match (or started from the Editor) = player stays where placed.
public class SceneArrival : MonoBehaviour
{
    [System.Serializable]
    public class Arrival
    {
        public string id;          // must match SceneChanger's Arrival Id exactly
        public Transform point;    // empty GameObject; blue arrow = facing direction
    }

    [Header("Wire in Inspector")]
    [SerializeField] private CharacterController player;
    [SerializeField] private List<Arrival> arrivals = new();

    [Header("Broadcasting Events")]
    [Tooltip("Same Checkpoint Reached channel PlayerRespawn listens to.")]
    [SerializeField] private TransformEventChannelSO checkpointReachedEvent;

    private void Start()
    {
        string id = SceneTravel.ArrivalId;
        SceneTravel.ArrivalId = null; // use once, so the next Play in the Editor starts normally

        if (string.IsNullOrEmpty(id))
            return;

        foreach (Arrival arrival in arrivals)
        {
            if (arrival.id != id)
                continue;

            // An enabled CharacterController overrides transform moves, so switch it off for the teleport.
            player.enabled = false;
            player.transform.SetPositionAndRotation(arrival.point.position, arrival.point.rotation);
            player.enabled = true;

            // Respawn here from now on, using the same path as a Checkpoint.
            if (checkpointReachedEvent != null)
                checkpointReachedEvent.RaiseEvent(arrival.point);
            return;
        }

        Debug.LogWarning($"SceneArrival: no arrival point called \"{id}\" in this scene.", this);
    }
}