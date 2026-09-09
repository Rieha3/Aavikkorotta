using UnityEngine;

public class Notepad : MonoBehaviour
{
    [TextArea(5, 20)]
    [SerializeField] protected string Notes;
}
