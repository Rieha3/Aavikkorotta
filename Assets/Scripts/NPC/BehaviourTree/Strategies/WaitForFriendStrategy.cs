using UnityEngine;

public class WaitForFriendStrategy : IStrategy
{
    private Civilian civilian;
    private float waitTime = 3f;
    private float timer = 0;

    public WaitForFriendStrategy(Civilian civilian)
    {
        this.civilian = civilian;
    }
    public Node.Status Process()
    {
        if(civilian.GreetTarget == null)
        {
            timer = 0;
            civilian.ResetFriend();
            civilian.ResetReadyToGreet();
            return Node.Status.Failure;
        }

        if(civilian.GreetTarget.TryGetComponent<Civilian>(out Civilian friend) && friend.ReadyToGreet)
        {
            timer = 0;
            civilian.SetReadyToGreet();
            return Node.Status.Success;
        }
        if (timer < waitTime)
        {
            timer += Time.deltaTime;
            return Node.Status.Running;
        }
        timer = 0;
        civilian.ResetFriend();
        civilian.ResetReadyToGreet();
        return Node.Status.Failure;
    }
    public GameObject GetEntity()
    {
        return civilian.gameObject;
    }
}
