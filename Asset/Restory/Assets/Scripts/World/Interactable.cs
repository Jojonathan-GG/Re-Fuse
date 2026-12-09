using System;
using UnityEngine;

namespace Restory
{
    public class Interactable : MonoBehaviour
    {
        public string id;
        public string tooltip;

        [NonSerialized] public Action<string> onClick;

        public void Click()
        {
            if (onClick != null) onClick(id);
        }
    }
}
