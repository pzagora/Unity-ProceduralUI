using UnityEngine.UIElements;

namespace ProceduralUI.Editor
{
    /// <summary>
    /// Adds UI under a color field of the Procedural Image, UI Gradient or shadow inspector, for example to drive the color
    /// from another system. Implementations are discovered automatically and need a public parameterless constructor.
    /// </summary>
    public interface IColorSlotExtension
    {
        VisualElement CreateSlot(ColorSlotContext context);
    }
}
