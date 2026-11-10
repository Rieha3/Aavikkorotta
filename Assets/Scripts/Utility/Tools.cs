using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Playables;
using UnityEngine.UIElements;

public static class Tools
{
    public static bool IsInLayerMask(GameObject obj, LayerMask mask) => (mask.value & (1 << obj.layer)) != 0;
    public static bool IsInLayerMask(int layer, LayerMask mask) => (mask.value & (1 << layer)) != 0;



    public static float Lerper(float currentLerpTime, float perc, float valueToLerpFrom, float valueToLerpTo)
    {
        currentLerpTime += Time.deltaTime;

        perc = currentLerpTime;

        float lerpValue = Mathf.Lerp(valueToLerpFrom, -valueToLerpTo, perc);

        return lerpValue;
    }
    public static Vector3 SmoothSlope(Transform playerTransform, CharacterController cc, EPlayerState playerState, LayerMask walkLayers, float smoothingDistance)
    {
        if (playerState != EPlayerState.Jumping && playerState != EPlayerState.Falling)
        {
            Vector3 rayDir = Vector3.zero;
            RaycastHit hit = new();
            if (playerState == EPlayerState.Crouching || playerState == EPlayerState.Sliding || playerState == EPlayerState.Rolling)
            {
                rayDir = Vector3.up;
            }
            else
            {
                rayDir = Vector3.up;
            }

            if (Physics.Raycast(playerTransform.position + rayDir, -rayDir, out hit, 1f + smoothingDistance, walkLayers))
            {
                float distance = hit.distance - 1f;
                return -Vector3.up * distance;
            }
        }
        return Vector3.zero;
    }
    public static void SetMoveDestination(NavMeshAgent agent, Vector3 pos)
    {
        NavMeshPath path = new NavMeshPath();
        if (agent.CalculatePath(pos, path))
        {
            if (path.status == NavMeshPathStatus.PathPartial)
            {
                agent.SetDestination(path.corners[path.corners.Length - 1]);
            }
            else
            {
                agent.SetDestination(pos);
            }
        }
    }

    public static bool RandomChanceSuccess(float percent)
    {
        float rnd = UnityEngine.Random.Range(0, 100);

        if(rnd > percent)
        {
            return false;
        }
        else
            return true;
    }
    public static float GetAnimatorStateLength(AnimatorStateInfo info)
    {
        return info.length;
    }
}
public class Lerp
{
    private float maxLerpTime = 1;
    private float currentLerpTime = 0;

    public Lerp()
    {

    }



    public float LerpFloatSmooth(float valueToLerpFrom, float valueToLerpTo, float speed)
    {
        currentLerpTime += Time.deltaTime * speed;
        
        float perc = currentLerpTime / maxLerpTime;
        perc = currentLerpTime;

        if (currentLerpTime > maxLerpTime)
        {
            currentLerpTime = maxLerpTime;
        }

        //lerp!
        perc = perc * perc * (3f - 2f * perc);

        float lerpedValue = Mathf.Lerp(valueToLerpFrom, valueToLerpTo, perc);

        return lerpedValue;
    }
    public void ResetLerp()
    {
        currentLerpTime = 0;
    }
}

public class Countdown
{
    public float time;

    public Countdown(float time)
    {
        this.time = time;
    }

    public bool Count()
    {
        time -= Time.deltaTime;

        if (time <= 0)
            return true;

        return false;
    }
}
