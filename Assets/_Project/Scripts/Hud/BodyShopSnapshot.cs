using System.Collections.Generic;
using LastResort.Data;

namespace LastResort.Hud
{
    /// <summary>Uma melhoria do corpo na lista da tela de compra.</summary>
    public sealed class ShopItem
    {
        public string name, price;
        public int level, maxLevel;
        /// <summary>Preço: 0 = máximo, 1 = dá para pagar, 2 = faltam Fragmentos.</summary>
        public int tone;
    }

    /// <summary>Tudo o que a tela de compra do corpo escreve num quadro, pronto (a tela só desenha).</summary>
    public sealed class BodyShopSnapshot
    {
        public readonly List<ShopItem> items = new List<ShopItem>();
        public int selected;
        public string balance = "", detailName = "", detailLevel = "", description = "", buy = "", message = "";
        public UpgradeStat iconStat;
        public bool canBuy;
        public readonly List<ChoiceRow> rows = new List<ChoiceRow>();
    }
}
