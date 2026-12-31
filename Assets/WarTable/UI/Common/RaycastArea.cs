using UnityEngine;
using UnityEngine.UI;

namespace WarTable.UI
{
    /// <summary>Raycast target without geometry. A transparent Image would still cost fill rate.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RaycastArea : Graphic
    {
        public override void SetMaterialDirty() { }
        public override void SetVerticesDirty() { }
        protected override void OnPopulateMesh(VertexHelper vh) => vh.Clear();
    }
}
