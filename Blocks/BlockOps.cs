using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DuszaTake3.Blocks
{
    public static class BlockOps
    {
        public static bool Move(BlockNode node, BlockSlot target, int index) {
            if (!BlockRules.CanInsert(target, node)) return false;

            BlockSlot? old = node.ParentSlot;

            if (old != null) {
                int oldIndex = old.Items.IndexOf(node);
                old.Items.RemoveAt(oldIndex);
                if (old == target && oldIndex < index) index--;
            }

            if (index > target.Items.Count) index = target.Items.Count;

            target.Items.Insert(index, node);
            node.ParentSlot = target;
            return true;
        }

        public static void Remove(BlockNode node) {
            node.ParentSlot?.Items.Remove(node);
            node.ParentSlot = null;
        }
    }
}
