using System.Linq;
using UnityEngine;

namespace Restory.EditorTools
{
    public static class V2Probe
    {
        public static void Probe()
        {
            var names = new[]
            {
                "Screw_Tray", "Screwdriver", "Electric_Screwdriver", "Air_Duster",
                "Thick_Brush", "Dense_Brush", "Tool_Box", "Plant", "Soda_Can",
                "Notebook", "Tip_Jar", "Scrap_Box", "Daruma"
            };
            foreach (var n in names)
            {
                var prefab = Resources.Load<GameObject>("ModelsV2/" + n);
                if (prefab == null) { Debug.Log("V2 " + n + " MISSING"); continue; }
                var inst = Object.Instantiate(prefab);
                var rs = inst.GetComponentsInChildren<Renderer>(true);
                Bounds b = rs.Length > 0 ? rs[0].bounds : new Bounds(Vector3.zero, Vector3.zero);
                for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                var mats = rs.SelectMany(r => r.sharedMaterials).Where(m => m != null)
                    .Select(m => m.shader != null ? m.shader.name : "null").Distinct();
                Debug.Log(string.Format("V2 {0}: renderers={1} size=({2:F3},{3:F3},{4:F3}) center=({5:F3},{6:F3},{7:F3}) rootScale={8} shaders={9}",
                    n, rs.Length, b.size.x, b.size.y, b.size.z, b.center.x, b.center.y, b.center.z,
                    inst.transform.localScale, string.Join(",", mats.ToArray())));
                Object.DestroyImmediate(inst);
            }
        }
    }
}
