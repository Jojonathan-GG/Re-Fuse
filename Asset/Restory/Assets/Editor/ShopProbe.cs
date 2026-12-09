using System.Text;
using UnityEditor;
using UnityEngine;

namespace Restory.EditorTools
{
    public static class ShopProbe
    {
        public static void Probe()
        {
            var log = new StringBuilder();
            var path = "Assets/Resources/Models/WorkPlace.fbx";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                log.AppendLine("WORKPLACE_MISSING");
            }
            else
            {
                var inst = Object.Instantiate(prefab);
                inst.transform.position = Vector3.zero;
                inst.transform.rotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one;
                log.AppendLine("WORKPLACE_ROOT scale=" + inst.transform.localScale);
                foreach (var t in inst.GetComponentsInChildren<Transform>(true))
                {
                    var r = t.GetComponent<Renderer>();
                    if (r == null) continue;
                    var b = r.bounds;
                    if (b.size.x < 0.05f && b.size.y < 0.05f && b.size.z < 0.05f) continue;
                    log.AppendLine(string.Format(
                        "MESH {0} parent={1} center=({2:F3},{3:F3},{4:F3}) size=({5:F3},{6:F3},{7:F3})",
                        t.name, t.parent != null ? t.parent.name : "-",
                        b.center.x, b.center.y, b.center.z,
                        b.size.x, b.size.y, b.size.z));
                }
                Object.DestroyImmediate(inst);
            }
            System.IO.File.WriteAllText("Logs/shopprobe.log", log.ToString());
            Debug.Log(log.ToString());
        }

        public static void ProbeV2()
        {
            var log = new StringBuilder();
            string[] names = { "Soda_Can", "Tool_Box", "Plant", "Tip_Jar", "Screw_Tray", "Screwdriver", "Electric_Screwdriver", "Air_Duster", "Thick_Brush" };
            foreach (var name in names)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/ModelsV2/" + name + ".fbx");
                if (prefab == null) { log.AppendLine(name + " MISSING"); continue; }
                var inst = Object.Instantiate(prefab);
                log.AppendLine("ASSET " + name);
                var seen = new System.Collections.Generic.HashSet<Material>();
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
                {
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null || !seen.Add(m)) continue;
                        Color c = m.HasProperty("_Color") ? m.color : Color.magenta;
                        log.AppendLine(string.Format("  MAT {0} shader={1} color=({2:F3},{3:F3},{4:F3},{5:F3})",
                            m.name, m.shader != null ? m.shader.name : "-", c.r, c.g, c.b, c.a));
                    }
                }
                Object.DestroyImmediate(inst);
            }
            System.IO.File.WriteAllText("Logs/v2mats.log", log.ToString());
            Debug.Log(log.ToString());
        }
    }
}
