using System.Collections.Generic;
using UnityEngine;

namespace Marble.View
{
    /// <summary>把 Ink 的內容畫到場景裡的一張動態網格。</summary>
    public sealed class InkSheet
    {
        public readonly Ink Ink; readonly Mesh mesh; readonly List<Color> tint = new List<Color>(); readonly GameObject go;
        /// <summary>top 為真時永遠畫在最上面，否則會被前面的立體物件擋住。</summary>
        public InkSheet(string name, Transform parent, Art art, bool top, int queue, Ink ink = null)
        {
            Ink = ink ?? new Ink(); go = new GameObject(name); go.transform.SetParent(parent, false); mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.MarkDynamic(); go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); var m = art.Glow(Color.white); m.renderQueue = queue; if (top) m.SetFloat("_ZTest", (float)UnityEngine.Rendering.CompareFunction.Always); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        }
        public void Show(bool on) { if (go.activeSelf != on) go.SetActive(on); }
        public void Upload()
        {
            mesh.Clear(); if (Ink.V.Count == 0) return; tint.Clear(); bool lin = QualitySettings.activeColorSpace == ColorSpace.Linear; foreach (var c in Ink.C) tint.Add(lin ? c.linear : c); mesh.SetVertices(Ink.V); mesh.SetColors(tint); mesh.SetTriangles(Ink.I, 0);
        }
    }
}
