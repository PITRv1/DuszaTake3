using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DuszaTake3.Blocks
{
    public static class BlockOps
    {
        public static bool Move(BlockNode node, BlockSlot target, int index) {
            int insert = InsertIndex(node, target, index);
            if (!BlockRules.CanInsert(target, node, insert)) return false;

            BlockSlot? old = node.ParentSlot;

            if (old != null) old.Items.RemoveAt(old.Items.IndexOf(node));
            if (node is CallBlock call) call.Expression?.ClearCall();

            if (insert > target.Items.Count) insert = target.Items.Count;

            target.Items.Insert(insert, node);
            node.ParentSlot = target;
            return true;
        }

        public static int InsertIndex(BlockNode node, BlockSlot target, int index) {
            int oldIndex = node.ParentSlot == target ? target.Items.IndexOf(node) : -1;
            return oldIndex >= 0 && oldIndex < index ? index - 1 : index;
        }

        public static bool Insert(BlockNode node, BlockSlot target, int index) {
            if (index < 0) index = 0;
            if (index > target.Items.Count) index = target.Items.Count;
            if (!BlockRules.CanInsert(target, node, index)) return false;

            target.Items.Insert(index, node);
            node.ParentSlot = target;
            return true;
        }

        public static void Remove(BlockNode node) {
            node.ParentSlot?.Items.Remove(node);
            node.ParentSlot = null;
            if (node is CallBlock call) call.Expression?.ClearCall();
        }
    }
}
