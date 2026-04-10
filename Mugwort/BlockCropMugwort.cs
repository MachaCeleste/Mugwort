using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace Mugwort
{
    public class BlockCropMugwort : BlockCrop
    {
        public override string GetPlacedBlockInfo(IWorldAccessor world, BlockPos pos, IPlayer forPlayer)
        {
            string info = base.GetPlacedBlockInfo(world, pos, forPlayer);

            Block block = world.BlockAccessor.GetBlock(pos);
            string grade = block.Variant["grade"];

            info += $"\n {Lang.Get("Mugwort Grade: {0}", grade)}";

            return info;
        }
    }
}
