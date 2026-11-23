using System;
using UnityEngine;

public class Zipline : MonoBehaviour
{
    [SerializeField] public Zipline targetZip; // targetted zipline that player will slide towards
    [SerializeField] public float zipSpeed; // speed of the zipline. Tune in the editor
    [SerializeField] public float zipScale = 0.2f;

    [SerializeField] public float arrivalThreshold; // how close to the end of the zipline transform player can slide before dropping off. Tune in the editor
    // try using a very small value such as 0.5 or something

    public Transform ZipTransform; // calls for the ZipTransform empty gameobject that is set on the zipline pole

    private bool isZiplining = false; // bool for checking whether or not player is ziplining
    private GameObject localZip; // game object that will be created to move along a zipline with the player

    [SerializeField] private PlayerStateEventChannelSO ChangePlayerState;

    public void Awake()
    {
        
    }

    public void Update()
    {
        if (!isZiplining || localZip == null) return; // if not ziplining or localZip is null, return from the update loop

        // adding force to localZip
        localZip.GetComponent<Rigidbody>().AddForce((targetZip.ZipTransform.position - ZipTransform.position).normalized * zipSpeed * Time.deltaTime, ForceMode.Acceleration);


        if (Vector3.Distance(localZip.transform.position, targetZip.transform.position) <= arrivalThreshold) // when localZip reaches arrivalThreshold, ziplining ends
        {
            EndZipline(); // calls the EndZipline method
        }
    }

    public void StartZipline(GameObject player)
    {
        if (isZiplining) return; // return from the StartZipLine method

        localZip = GameObject.CreatePrimitive(PrimitiveType.Sphere); // creates the localZip sphere gameobject
        localZip.transform.position = ZipTransform.position; // sets localZip to the position of the zipline
        localZip.transform.localScale = new Vector3(zipScale, zipScale, zipScale); // sets the scale of the sphere to match the zipline
        localZip.AddComponent<Rigidbody>().useGravity = false; // localZip sphere doesn't use gravity
        localZip.GetComponent<Collider>().isTrigger = true; // localZip sphere is trigger
        
        localZip.GetComponent<MeshRenderer>().enabled = false;    // Hides the sphere that spawns when player starts ziplining

        player.GetComponent<PlayerController>().enabled = false; // disable player controls for the zipline duration
        player.transform.parent = localZip.transform; // setting player parent to localZip transform so that player will follow along the movement of the localZip
        isZiplining = true; // setting ziplining to true
    }
    
    private void EndZipline()
    {
        if (!isZiplining) return; // if not zipping, return from the zipline method



        GameObject player = localZip.transform.GetChild(0).gameObject;
        player.GetComponent<PlayerController>().enabled = true; // enabling player controls again
        player.transform.parent = null;
        player.transform.position = targetZip.transform.position;
        Destroy(localZip); // getting rid of localZip after the zipline so it doesn't remain in the scene when not needed
        localZip = null;
        isZiplining = false; // setting this to false when zipline ride ends

        ChangePlayerState.RaiseEvent(EPlayerState.Falling);
        Debug.Log("Zipline end");
    }
}
