using Vintagestory.API.Common;

namespace Mugwort
{
    public class MugwortModSystem : ModSystem
    {
        public override void Start(ICoreAPI api)
        {
            base.Start(api);

            api.RegisterItemClass("ItemMugwortSeed", typeof(ItemMugwortSeed));
            api.RegisterBlockClass("BlockCropMugwort", typeof(BlockCropMugwort));
            api.RegisterItemClass("ItemMugwortBuds", typeof(ItemMugwortBuds));
            api.RegisterItemClass("ItemMugwortPipe", typeof(ItemMugwortPipe));
        }
    }
}
