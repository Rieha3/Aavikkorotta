using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Playables;
using UnityEngine.UIElements;
using static UnityEngine.EventSystems.EventTrigger;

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
        if (playerState != EPlayerState.Jumping && playerState != EPlayerState.Falling && playerState != EPlayerState.Hanging && playerState != EPlayerState.Climbing)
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
                agent.SetPath(path);
                //agent.SetDestination(pos);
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
    public static void LerpRotation(Transform entity, Transform targetTransform)
    {
        if (targetTransform == null)
            return;

        Vector3 lookPoint = targetTransform.position;
        Quaternion lookOnLook = Quaternion.LookRotation(lookPoint - entity.transform.position, Vector3.up);
        Quaternion targetRotation = Quaternion.Euler(0, lookOnLook.eulerAngles.y, 0);

        entity.transform.rotation = Quaternion.Slerp(entity.transform.rotation, targetRotation, Time.deltaTime * 15);
    }

    public static Quaternion GetLookRotation(Vector3 startPos, Vector3 targetPos)
    {
        Quaternion lookOnLook = Quaternion.LookRotation(targetPos - startPos, Vector3.up);
        Quaternion targetRotation = Quaternion.Euler(0, lookOnLook.eulerAngles.y, 0);

        return targetRotation;
    }

    public static Vector3 GetRandomPointInCircle(Vector3 pos, float radius)
    {
        Vector2 startPoint = new(pos.x, pos.z);
        Vector2 rnd = startPoint + UnityEngine.Random.insideUnitCircle * radius;
        Vector3 rnd3D = new(rnd.x, pos.y, rnd.y);

        return rnd3D;
    }
    public static float GetAnimatorStateLength(AnimatorStateInfo info)
    {
        return info.length;
    }
}