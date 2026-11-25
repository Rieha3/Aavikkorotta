using UnityEngine;
using UnityEngine.AI;

public class FindFriendStrategy : IStrategy
{
    private Civilian civilian;
    public FindFriendStrategy(Civilian civilian)
    {
        this.civilian = civilian;
    }
    public Node.Status Process()
    {

        if(civilian.HasGreetTarget)
        {
            civilian.SetReadyToGreet();
            return Node.Status.Success;
        }

        Collider[] friends = Physics.OverlapSphere(civilian.transform.position, civilian.FindFriendRadius, LayerMask.GetMask("Civilian"));
        if(friends.Length != 0)
        {
            foreach(Collider col in friends)
            {
                if (col.gameObject.name == civilian.gameObject.name)
                    continue;

                if(col.TryGetComponent<Civilian>(out Civilian friend) && !friend.HasGreetTarget && !civilian.HasGreetTarget && friend.IsLookingForFriends)
                {
                    friend.SetFriend(civilian.transform);
                    civilian.SetFriend(friend.transform);
                    civilian.SetReadyToGreet();

                    return Node.Status.Success;
                }
            }
        }
        civilian.SetMeetCooldown();
        civilian.ResetFriend();
        return Node.Status.Failure;
    }
    public GameObject GetEntity()
    {
        return civilian.gameObject;
    }
}
