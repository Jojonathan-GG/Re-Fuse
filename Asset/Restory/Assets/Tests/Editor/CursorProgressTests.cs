using System.Reflection;
using NUnit.Framework;
using Restory;
using UnityEngine;
using UnityEngine.UI;

public class CursorProgressTests
{
    [Test]
    public void cursor_progress_fill_stays_inside_its_bar()
    {
        var go = new GameObject("BenchUI_Test");
        try
        {
            var ui = go.AddComponent<BenchUI>();
            ui.Build(null, null);
            ui.Show();
            ui.ShowCursorProgress(0.5f, "Melepas baut");

            var t = typeof(BenchUI);
            var bar = (RectTransform)t.GetField("cursorBar", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(ui);
            var fill = (Image)t.GetField("cursorFill", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(ui);
            Assert.IsTrue(bar.gameObject.activeSelf);
            Assert.IsNotNull(fill);

            // The fill must use the bar's interior horizontally and keep the
            // whole yellow area inside the dark panel at any progress value.
            Assert.AreEqual(Image.Type.Filled, fill.type);
            Assert.AreEqual(0.5f, fill.fillAmount, 0.001f);
            Assert.AreEqual(0f, fill.rectTransform.anchorMin.x, 0.0001f);
            Assert.AreEqual(1f, fill.rectTransform.anchorMax.x, 0.0001f);
            Assert.GreaterOrEqual(fill.rectTransform.offsetMin.x, 0f);
            Assert.LessOrEqual(fill.rectTransform.offsetMax.x, 0f);

            ui.ShowCursorProgress(0f, "x");
            Assert.AreEqual(0f, fill.fillAmount, 0.001f);
            ui.ShowCursorProgress(1f, "x");
            Assert.AreEqual(1f, fill.fillAmount, 0.001f);
        }
        finally
        {
            Object.DestroyImmediate(go);
        }
    }
}
