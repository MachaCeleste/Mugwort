using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace Mugwort
{
    public class ItemMugwortBuds : Item
    {
        public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
        {
            base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);

            string grade = inSlot.Itemstack.Collectible.Variant["grade"];
            if (grade != null)
                dsc.AppendLine(Lang.Get("Mugwort Grade: {0}", grade));
        }
    }
}
