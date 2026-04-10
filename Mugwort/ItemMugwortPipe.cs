using System;
using System.Text;
using Vintagestory.API.Common;
using Vintagestory.Common;

namespace Mugwort
{
    public class ItemMugwortPipe : Item
    {
        public override void OnLoaded(ICoreAPI api)
        {
            base.OnLoaded(api);

            if (api.Side == EnumAppSide.Server)
            {
                api.Event.RegisterGameTickListener(OnTick, 1000);
            }
        }

        public override int GetMaxDurability(ItemStack itemstack)
        {
            return base.GetMaxDurability(itemstack);
        }

        public override int GetRemainingDurability(ItemStack itemstack)
        {
            if (!itemstack.Attributes.GetBool("isLit")) return GetMaxDurability(itemstack);
            return itemstack.Attributes.GetInt("durability", GetMaxDurability(itemstack));
        }

        public override void OnCreatedByCrafting(ItemSlot[] allInputSlots, ItemSlot outputSlot, IRecipeBase byRecipe)
        {
            base.OnCreatedByCrafting(allInputSlots, outputSlot, byRecipe);

            ItemSlot pipeSlot = null;
            ItemSlot mugwortSlot = null;

            foreach (var slot in allInputSlots)
            {
                if (slot.Empty) continue;
                if (slot.Itemstack.Collectible.Code.Path.Contains("pipe-")) pipeSlot = slot;
                if (slot.Itemstack.Collectible.Code.Path.Contains("mugwort-")) mugwortSlot = slot;
            }

            if (pipeSlot != null && mugwortSlot != null)
            {
                outputSlot.Itemstack = pipeSlot.Itemstack.Clone();
                outputSlot.Itemstack.StackSize = 1;

                string grade = mugwortSlot.Itemstack.Collectible.Variant["grade"];
                outputSlot.Itemstack.Attributes.SetString("filledGrade", grade);
                outputSlot.Itemstack.Attributes.SetBool("isLit", false);
                outputSlot.MarkDirty();
            }
        }

        public override string GetHeldItemName(ItemStack itemStack)
        {
            string grade = itemStack.Attributes.GetString("filledGrade", null);
            string baseName = base.GetHeldItemName(itemStack);
            return grade != null ? $"{baseName} (Packed)" : $"{baseName} (Empty)";
        }

        public override void GetHeldItemInfo(ItemSlot inSlot, StringBuilder dsc, IWorldAccessor world, bool withDebugInfo)
        {
            base.GetHeldItemInfo(inSlot, dsc, world, withDebugInfo);

            int uses = inSlot.Itemstack.Attributes.GetInt("useCounter", 0);
            string chamber = inSlot.Itemstack.Attributes.GetString("chamber", "iron");
            int maxUses = GetMaxUses(chamber);

            dsc.AppendLine($"Chamber Condition: {uses}/{maxUses} uses");

            string grade = inSlot.Itemstack.Attributes.GetString("filledGrade", null);
            if (grade != null)
                dsc.AppendLine($"Packed: Grade {grade}");

            if (inSlot.Itemstack.Attributes.GetBool("isLit"))
                dsc.AppendLine("<font color=\"orange\">Currently Burning</font>");
        }

        public override void OnHeldInteractStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, bool firstEvent, ref EnumHandHandling handling)
        {
            ItemStack stack = slot.Itemstack;
            string grade = stack.Attributes.GetString("filledGrade");
            bool isLit = stack.Attributes.GetBool("isLit");

            if (grade != null && !isLit)
            {
                ItemSlot offhand = byEntity.LeftHandItemSlot;

                if (offhand?.Itemstack?.Collectible.Code.Path.Contains("-lit") == true)
                {
                    stack.Attributes.SetBool("isLit", true);
                    stack.Attributes.SetInt("durability", stack.Collectible.GetMaxDurability(stack));
                    slot.MarkDirty();
                    byEntity.World.PlaySoundAt(new AssetLocation("game:sounds/effect/ignite"), byEntity);
                }
            }

            if (isLit)
            {
                handling = EnumHandHandling.Handled;
            }
        }

        public override bool OnHeldInteractStep(float secondsUsed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel)
        {
            ItemStack stack = slot.Itemstack;
            if (!stack.Attributes.GetBool("isLit")) return false;

            if (byEntity.World.Side == EnumAppSide.Server && secondsUsed > 1)
            {
                if ((int)secondsUsed != (int)(secondsUsed - 0.016f))
                {
                    string grade = stack.Attributes.GetString("filledGrade");
                    double sanityRestore = GetSanityRate(grade);

                    var sanity = byEntity.WatchedAttributes.GetDouble("temporalStability");

                    if (sanity < 1.0)
                    {
                        byEntity.WatchedAttributes.SetDouble("temporalStability", Math.Min(1.0, sanity + (sanityRestore * 0.5)));
                        byEntity.WatchedAttributes.MarkPathDirty("temporalStability");
                    }
                }
            }
            return true;
        }

        private void OnTick(float dt)
        {
            foreach (IPlayer player in api.World.AllOnlinePlayers)
            {
                EntityAgent entity = player.Entity;
                foreach (IInventory inv in player.InventoryManager.Inventories.Values)
                {
                    if (inv is InventoryPlayerCreative) continue;
                    foreach (ItemSlot slot in inv)
                    {
                        if (slot?.Itemstack?.Collectible == this && slot.Itemstack.Attributes.GetBool("isLit"))
                        {
                            UpdateBurnLogic(slot, entity);
                        }
                    }
                }
            }
        }

        private void UpdateBurnLogic(ItemSlot slot, EntityAgent byEntity)
        {
            if (byEntity.World.Side == EnumAppSide.Server)
            {
                ItemStack stack = slot.Itemstack;

                int burn = stack.Collectible.GetRemainingDurability(stack);

                if (burn - 1 <= 0)
                {
                    FinishSmoking(slot, byEntity);
                    return;
                }

                stack.Collectible.DamageItem(byEntity.World, byEntity, slot);
                slot.MarkDirty();
            }
        }

        private void FinishSmoking(ItemSlot slot, EntityAgent byEntity)
        {
            ItemStack stack = slot.Itemstack;
            stack.Attributes.RemoveAttribute("filledGrade");
            stack.Attributes.SetBool("isLit", false);

            int uses = stack.Attributes.GetInt("useCounter") + 1;
            int maxUses = GetMaxUses(stack.Attributes.GetString("chamber"));

            if (uses >= maxUses)
            {
                slot.Itemstack = null;
                byEntity.World.PlaySoundAt(new AssetLocation("sounds/effect/toolbreak"), byEntity);
            }
            else
            {
                stack.Attributes.SetInt("useCounter", uses);
            }
            slot.MarkDirty();
        }

        private double GetSanityRate(string grade)
        {
            return grade switch
            {
                "1" => 0.05,
                "2" => 0.12,
                "3" => 0.25,
                _ => 0f
            };
        }

        private int GetMaxUses(string material)
        {
            return material switch
            {
                "iron" => 20,
                "meteoriciron" => 30,
                "steel" => 60,
                _ => 50
            };
        }
    }
}
