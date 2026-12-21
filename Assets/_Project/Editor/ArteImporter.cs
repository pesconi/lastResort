using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Grava em cada malha dos personagens (UV2) a posição de repouso em metros, na raiz do modelo. O shader <c>LastResort/Pessoa</c>
    /// usa isso para prender o ruído e os olhos ao corpo, qualquer que seja a pose.
    /// </summary>
    public sealed class ArteImporter : AssetPostprocessor
    {
        const int RestChannel = 2;

        public override uint GetVersion() => 1;

        void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith(ArteA1.Folder + "/", StringComparison.Ordinal) || !assetPath.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) return;
            foreach (var skin in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mesh = skin.sharedMesh;
                Matrix4x4 toRoot = root.transform.worldToLocalMatrix * skin.transform.localToWorldMatrix;
                var rest = new List<Vector3>(mesh.vertexCount);
                foreach (var v in mesh.vertices) rest.Add(toRoot.MultiplyPoint3x4(v));
                mesh.SetUVs(RestChannel, rest);
            }
        }
    }
}
