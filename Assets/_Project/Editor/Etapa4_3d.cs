using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using LastResort.Core;
using LastResort.Data;
using LastResort.Hud;
using LastResort.Player;
using LastResort.Room;
using LastResort.Style;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastResort.EditorTools
{
    /// <summary>
    /// Entrega 4.3d (fusões). <c>CreateAssets</c> etiqueta as melhorias, cria <c>Dados/AjustesFusoes</c> e os 8 assets de fusão em
    /// <c>Dados/Fusoes</c> e os liga ao catálogo (sem tocar em nenhum número de melhoria existente).
    /// </summary>
    public static partial class Etapa4_3d
    {
        const string DataDir = "Assets/_Project/Dados";
        const string FusionDir = DataDir + "/Fusoes";

        public static void CreateAssets()
        {
            var catalog = Etapa3_2.EnsureUpgrades();
            if (!AssetDatabase.IsValidFolder(FusionDir)) AssetDatabase.CreateFolder(DataDir, "Fusoes");

            foreach (var u in catalog.upgrades)
                if (FusionDefaults.Tags.TryGetValue(u.name, out var tags) && (u.tags == null || u.tags.Length == 0))
                {
                    u.tags = (UpgradeTag[])tags.Clone();
                    EditorUtility.SetDirty(u);
                }

            string tuningPath = DataDir + "/AjustesFusoes.asset";
            var tuning = AssetDatabase.LoadAssetAtPath<FusionTuning>(tuningPath);
            if (tuning == null)
            {
                tuning = ScriptableObject.CreateInstance<FusionTuning>();
                AssetDatabase.CreateAsset(tuning, tuningPath);
            }

            var fusions = new List<UpgradeData>();
            foreach (var entry in FusionDefaults.Fusions)
            {
                string path = FusionDir + "/" + entry.file + ".asset";
                var asset = AssetDatabase.LoadAssetAtPath<UpgradeData>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<UpgradeData>();
                    AssetDatabase.CreateAsset(asset, path);
                }
                var a = catalog.upgrades.First(u => u.name == entry.requiresA);
                var b = catalog.upgrades.First(u => u.name == entry.requiresB);
                FusionDefaults.Fill(asset, entry, a, b, tuning);
                EditorUtility.SetDirty(asset);
                fusions.Add(asset);
            }
            catalog.fusions = fusions.ToArray();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log("[Etapa4_3d] Catálogo: " + catalog.upgrades.Length + " melhorias, " + catalog.fusions.Length + " fusões");
        }
    }
}
