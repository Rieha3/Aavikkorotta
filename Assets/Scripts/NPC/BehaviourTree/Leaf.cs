using UnityEngine;

public class Leaf : Node
{
    readonly IStrategy strategy;

    public Leaf(string name, IStrategy strategy, int priority = 0) : base(name, priority)
    {
        this.strategy = strategy;
    }

    public override Node.Status Process() => ProcessStatus();
    public override void Reset() => strategy.Reset();


    private Node.Status ProcessStatus()
    {

        if (Debugger.Instance != null && Debugger.Instance.IsDebugging)
        {
            var objType = strategy.GetType();
            if (objType.Name.Equals("Condition"))
            {

            }
            else
                Debugger.Instance.SetNPCTaskText(name, strategy.GetEntity());

        }
        return strategy.Process();
    }
}
