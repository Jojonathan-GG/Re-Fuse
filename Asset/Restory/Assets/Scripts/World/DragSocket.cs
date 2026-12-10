using UnityEngine;

namespace Restory
{
    public class PartHandle : MonoBehaviour
    {
        public string partId;
    }

    public class DragSocket : MonoBehaviour
    {
        public string partId;
        public Vector3 Point { get { return transform.position; } }
    }
}
