using UnityEngine;

namespace Restory
{
    public static class MaterialUtil
    {
        private static Shader flatShader;
        private static Shader standardShader;

        public static Material Flat(Color color)
        {
            EnsureShaders();
            var m = new Material(flatShader);
            m.SetColor("_Color", color);
            return m;
        }

        public static Material Lit(Color color)
        {
            if (standardShader == null) standardShader = Shader.Find("Standard");
            if (standardShader == null) return Flat(color);
            var m = new Material(standardShader);
            m.color = color;
            m.SetFloat("_Glossiness", 0.12f);
            m.SetFloat("_Metallic", 0f);
            return m;
        }

        public static Material Textured(Texture2D tex, Color tint)
        {
            EnsureShaders();
            var m = new Material(flatShader);
            m.SetTexture("_MainTex", tex);
            m.SetColor("_Color", tint);
            return m;
        }

        private static void EnsureShaders()
        {
            if (flatShader == null)
                flatShader = Resources.Load<Shader>("Shaders/DoubleSidedUnlit");
            if (flatShader == null)
                flatShader = Shader.Find("Restory/DoubleSidedUnlit");
            if (flatShader == null)
                flatShader = Shader.Find("Unlit/Texture");
            if (flatShader == null)
                flatShader = Shader.Find("Standard");
        }
    }
}
