using UnityEngine;

namespace LastResort.Data
{
    /// <summary>
    /// Melhoria permanente do corpo (fatia 4.1b): comprada entre tentativas com a moeda, vale desde o começo de toda tentativa,
    /// somada às melhorias da tentativa. Tem vários níveis; cada nível comprado aplica de novo os modificadores.
    /// Todos os números (preços, ganhos) ficam no asset, ajustáveis sem mexer no código.
    /// </summary>
    [CreateAssetMenu(menuName = "LastResort/Melhoria do corpo", fileName = "MelhoriaCorpo")]
    public sealed class BodyUpgradeData : ScriptableObject
    {
        [Tooltip("Identificador gravado no save; não mude depois de lançado.")]
        public string id = "";
        public string displayName = "Melhoria do corpo";
        [TextArea] public string description = "";
        [Tooltip("Preço de cada nível, em ordem. O tamanho da lista é o nível máximo.")]
        public int[] costs = { 20, 40, 70 };
        [Tooltip("O que cada nível comprado muda (aplicado uma vez por nível).")]
        public UpgradeModifier[] modifiersPerLevel = new UpgradeModifier[0];

        public int MaxLevel => costs != null ? costs.Length : 0;
    }
}
