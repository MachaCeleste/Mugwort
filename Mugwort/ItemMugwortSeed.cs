using System.Text;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.GameContent;

namespace Mugwort
{
    public class ItemMugwortSeed : ItemPlantableSeed
    {
        public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
        {
            base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);
            string grade = inSlot.Itemstack.Collectible.Variant["grade"];
            if (grade != null)
                dsc.AppendLine(Lang.Get("Mugwort Grade: {0}", grade));
        }

        public override void OnHeldInteractStart(ItemSlot itemslot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, bool firstEvent, ref EnumHandHandling handHandling)
        {
            if (blockSel == null)
            {
                base.OnHeldInteractStart(itemslot, byEntity, blockSel, entitySel, firstEvent, ref handHandling);
                return;
            }
            BlockPos position = blockSel.Position;
            string text = itemslot.Itemstack.Collectible.Variant["type"];
            if (text != "mugwort")
            {
                base.OnHeldInteractStart(itemslot, byEntity, blockSel, entitySel, firstEvent, ref handHandling);
                return;
            }
            string grade = itemslot.Itemstack.Collectible.Variant["grade"];
            BlockEntity blockEntity = byEntity.World.BlockAccessor.GetBlockEntity(position);
            if (blockEntity is BlockEntityFarmland)
            {
                Block block = byEntity.World.GetBlock(CodeWithPath($"crop-{text}-{grade}-1"));
                if (block == null) return;

                IPlayer player = null;
                if (byEntity is EntityPlayer)
                {
                    player = byEntity.World.PlayerByUid(((EntityPlayer)byEntity).PlayerUID);
                }

                bool num = ((BlockEntityFarmland)blockEntity).TryPlant(block, itemslot, byEntity, blockSel);
                if (num)
                {
                    byEntity.World.PlaySoundAt(new AssetLocation("sounds/block/plant"), position, 0.4375, player);
                    ((byEntity as EntityPlayer)?.Player as IClientPlayer)?.TriggerFpAnimation(EnumHandInteract.HeldItemInteract);
                    if (player == null || player.WorldData?.CurrentGameMode != EnumGameMode.Creative)
                    {
                        itemslot.TakeOut(1);
                        itemslot.MarkDirty();
                    }
                }

                if (num)
                {
                    handHandling = EnumHandHandling.PreventDefault;
                }
            }
            else
            {
                base.OnHeldInteractStart(itemslot, byEntity, blockSel, entitySel, firstEvent, ref handHandling);
            }
        }
    }
}
