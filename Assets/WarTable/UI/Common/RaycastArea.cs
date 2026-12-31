using UnityEngine;
using UnityEngine.UI;

namespace WarTable.UI
{
    /// <summary>
    /// Invisible area that receives or blocks touches. It draws no geometry, unlike the usual transparent Image,
    /// which still costs fill rate. All decorative graphics keep raycastTarget off.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RaycastArea : Graphic
    {
        public override void SetMaterialDirty() { }
        public override void SetVerticesDirty() { }
        protected override void OnPopulateMesh(VertexHelper vh) => vh.Clear();
    }
}
