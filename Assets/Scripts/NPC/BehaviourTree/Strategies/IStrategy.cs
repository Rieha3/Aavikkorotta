
using System.Xml.Linq;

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
}

