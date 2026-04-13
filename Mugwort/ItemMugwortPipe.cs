using System;
using System.Text;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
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
                if (slot.Itemstack.Collectible.Code.Path.Contains("groundmugwort-")) mugwortSlot = slot;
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

                string offhandPath = offhand?.Itemstack?.Collectible.Code.Path ?? "";

                if (offhandPath.Contains("matchstick") || offhandPath.Contains("-lit"))
                {
                    if (offhandPath.Contains("-lit"))
                        byEntity.ReceiveDamage(new DamageSource() { Source = EnumDamageSource.Internal, Type = EnumDamageType.Fire }, 1f);
                    else
                    {
                        offhand.TakeOut(1);
                        offhand.MarkDirty();
                    }

                    stack.Attributes.SetBool("isLit", true);
                    stack.Attributes.SetInt("durability", stack.Collectible.GetMaxDurability(stack));
                    slot.MarkDirty();
                    byEntity.World.PlaySoundAt(new AssetLocation("sounds/effect/ignite"), byEntity);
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


            if (byEntity.World.Side == EnumAppSide.Client && secondsUsed > 0.5f)
            {
                Vec3d mouthPos = byEntity.Pos.XYZ.Add(byEntity.LocalEyePos).Add(byEntity.SidedPos.GetViewVector().ToVec3d().Mul(0.4));

                SimpleParticleProperties smoke = new SimpleParticleProperties(
                    1, 2,
                    ColorUtil.ToRgba(80, 180, 180, 180),
                    mouthPos,
                    mouthPos.AddCopy(0.1, 0.1, 0.1),
                    new Vec3f(-0.05f, 0.1f, -0.05f),
                    new Vec3f(0.05f, 0.25f, 0.05f),
                    lifeLength: 2.5f,
                    gravityEffect: -0.03f,
                    minSize: 0.1f,
                    maxSize: 0.3f,
                    model: EnumParticleModel.Quad
                    );

                smoke.OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -1f);
                smoke.SizeEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, 0.05f);
                smoke.SelfPropelled = true;

                byEntity.World.SpawnParticles(smoke);
            }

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

                    UpdateBurnLogic(slot, byEntity, 3);
                }
            }
            return true;
        }

        public override void OnHeldInteractStop(float secondsUsed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel)
        {
            base.OnHeldInteractStop(secondsUsed, slot, byEntity, blockSel, entitySel);

            ItemStack stack = slot.Itemstack;
            if (!stack.Attributes.GetBool("isLit")) return;

            if (byEntity.World.Side == EnumAppSide.Client && secondsUsed > 0.5f)
            {
                Vec3d mouthPos = byEntity.Pos.XYZ.Add(byEntity.LocalEyePos).Add(byEntity.SidedPos.GetViewVector().ToVec3d().Mul(0.4));

                SimpleParticleProperties smoke = new SimpleParticleProperties(
                    1, 2,
                    ColorUtil.ToRgba(80, 180, 180, 180),
                    mouthPos,
                    mouthPos.AddCopy(0.1, 0.1, 0.1),
                    new Vec3f(-0.05f, 0.1f, -0.05f),
                    new Vec3f(0.05f, 0.25f, 0.05f),
                    lifeLength: 2.5f,
                    gravityEffect: -0.03f,
                    minSize: 0.1f,
                    maxSize: 0.3f,
                    model: EnumParticleModel.Quad
                    );

                smoke.OpacityEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, -1f);
                smoke.SizeEvolve = EvolvingNatFloat.create(EnumTransformFunction.LINEAR, 0.05f);
                smoke.SelfPropelled = true;

                byEntity.World.SpawnParticles(smoke);
            }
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

        private void UpdateBurnLogic(ItemSlot slot, EntityAgent byEntity, int burnt = 1)
        {
            if (byEntity.World.Side == EnumAppSide.Server)
            {
                ItemStack stack = slot.Itemstack;

                int burn = stack.Collectible.GetRemainingDurability(stack);

                if (burn - burnt <= 0)
                {
                    FinishSmoking(slot, byEntity);
                    return;
                }

                stack.Collectible.DamageItem(byEntity.World, byEntity, slot, burnt);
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
