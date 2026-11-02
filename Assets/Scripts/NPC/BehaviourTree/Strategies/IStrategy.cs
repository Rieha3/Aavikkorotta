
public interface IStrategy
{
    Node.Status Process();
    void Reset()
    {
        // default behaviour here
    }
}
