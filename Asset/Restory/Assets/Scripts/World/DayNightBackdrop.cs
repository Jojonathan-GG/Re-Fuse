using UnityEngine;
using UnityEngine.Rendering;

namespace Restory
{
    /// <summary>
    /// Drives the Built-in CityBackdrop shader and shop lighting from the
    /// game's 24-hour clock. Kept as a plain class so it can be unit tested.
    /// </summary>
    public class DayNightBackdrop
    {
        private MaterialPropertyBlock block;

        public void Apply(float hour24, Renderer backdrop, Light sun)
        {
            if (block == null) block = new MaterialPropertyBlock();
            if (backdrop != null)
            {
                backdrop.GetPropertyBlock(block);
                block.SetFloat("_DayToDusk", DayNightCurve.DayToDusk(hour24));
                block.SetFloat("_Night", DayNightCurve.Night(hour24));
                block.SetFloat("_Brightness", DayNightCurve.Brightness(hour24));
                backdrop.SetPropertyBlock(block);
            }

            if (sun != null)
            {
                float night = DayNightCurve.Night(hour24);
                sun.color = Color.Lerp(new Color(1f, 0.96f, 0.88f), new Color(0.35f, 0.42f, 0.75f), night);
                sun.intensity = Mathf.Lerp(1.15f, 0.18f, night);
            }

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(
                new Color(0.36f, 0.33f, 0.29f),
                new Color(0.10f, 0.12f, 0.22f),
                DayNightCurve.Night(hour24));
        }
    }
}
