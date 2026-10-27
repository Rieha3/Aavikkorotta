using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using System;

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
