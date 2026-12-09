using System;
using UnityEngine;

namespace Restory
{
    public class ParcelProp : MonoBehaviour
    {
        private GameObject root;
        private Interactable interactable;

        public void Build(Action<string> onClick)
        {
            root = new GameObject("Parcel");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(0.86f, 0.803f, 0.30f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(0.18f, 0.075f, 0.13f);
            body.GetComponent<MeshRenderer>().sharedMaterial = MaterialUtil.Lit(new Color(0.52f, 0.33f, 0.18f));

            var tape = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tape.name = "Tape";
            Destroy(tape.GetComponent<Collider>());
            tape.transform.SetParent(root.transform, false);
            tape.transform.localPosition = new Vector3(0f, 0.039f, 0f);
            tape.transform.localScale = new Vector3(0.036f, 0.004f, 0.132f);
            tape.GetComponent<MeshRenderer>().sharedMaterial = MaterialUtil.Lit(new Color(0.78f, 0.68f, 0.45f));

            var label = GameObject.CreatePrimitive(PrimitiveType.Cube);
            label.name = "Label";
            Destroy(label.GetComponent<Collider>());
            label.transform.SetParent(root.transform, false);
            label.transform.localPosition = new Vector3(-0.045f, 0.039f, 0.025f);
            label.transform.localScale = new Vector3(0.06f, 0.003f, 0.045f);
            label.GetComponent<MeshRenderer>().sharedMaterial = MaterialUtil.Lit(new Color(0.92f, 0.90f, 0.82f));

            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.02f, 0f);
            col.size = new Vector3(0.2f, 0.12f, 0.15f);

            interactable = root.AddComponent<Interactable>();
            interactable.id = "parcel";
            interactable.tooltip = "Kiriman";
            interactable.onClick = onClick;

            root.SetActive(false);
        }

        public void Show(bool on)
        {
            if (root != null) root.SetActive(on);
        }

        public bool IsVisible
        {
            get { return root != null && root.activeSelf; }
        }
    }
}
