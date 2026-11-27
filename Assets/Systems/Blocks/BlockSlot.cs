using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DuszaTake3.Blocks
{
    public partial class BlockSlot : ObservableObject
    {
        public string Name { get; }
        public BlockNode? Owner { get; }
        public bool ArgumentsOnly { get; }
        public bool Horizontal { get; }
        public ObservableCollection<BlockNode> Items { get; } = new();

        [ObservableProperty]
        public partial bool DropAtEnd { get; set; }

        public BlockSlot(string name, BlockNode? owner, bool argumentsOnly = false, bool horizontal = false) {
            Name = name;
            Owner = owner;
            ArgumentsOnly = argumentsOnly;
            Horizontal = horizontal;
        }

        public int Depth() {
            int depth = 0;
            BlockNode? owner = Owner;

            while (owner != null) {
                depth++;
                owner = owner.ParentSlot?.Owner;
            }

            return depth;
        }

        internal void Append(BlockNode node) {
            Items.Add(node);
            node.ParentSlot = this;
        }
    }
}
