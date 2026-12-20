// Thudland — palette tint options for foam blocks (own file so Unity can serialise it on prefabs).
using UnityEngine;

namespace Vibeskill.Thudland
{
    /// <summary>Random palette tint for foam blocks (materials set by the editor builder).</summary>
    public sealed class Tint : MonoBehaviour
    {
        public Material[] options;
        public int Apply(int index)
        {
            if (options == null || options.Length == 0) return 0;
            if (index < 0 || index >= options.Length) index = Random.Range(0, options.Length);
            foreach (var r in GetComponentsInChildren<Renderer>()) r.sharedMaterial = options[index];
            return index;
        }
    }
}
