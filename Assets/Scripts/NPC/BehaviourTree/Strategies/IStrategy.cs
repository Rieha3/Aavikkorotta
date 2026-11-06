
using System.Xml.Linq;
using UnityEngine;

public interface IStrategy
{
    Node.Status Process();
    void Reset()
    {
        // default behaviour here
    }
    void Debug(string name)
    {

    }
    public abstract GameObject GetEntity();

}

