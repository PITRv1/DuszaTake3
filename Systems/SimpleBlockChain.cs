using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;

namespace DuszaTake3;

public class SimpleBlockChain
{
    public List<SimpleBlockChain> Children = new();

    public SimpleBlockChain? Parent;

    public StackPanel BlockData;

    public int HierarchyNumber = 0;

    public SimpleBlockChain(string line, int hierarchyNumber)
    {
        HierarchyNumber = hierarchyNumber;
        BlockData = UIHelper.MatchCodeToBlock(line);
    }

    public SimpleBlockChain(string line, int hierarchyNumber, List<SimpleBlockChain> children)
    {
        HierarchyNumber = hierarchyNumber;
        Children = children.ToList();

        BlockData = UIHelper.MatchCodeToBlock(line);
        RegisterChildren();
    }

    private void RegisterChildren()
    {
        foreach (var item in Children)
        {
            var parent = item.BlockData.Parent;

            if (parent is StackPanel)
            {
                (parent as StackPanel)?.Children.Remove(item.BlockData);
            } else if (parent is ItemsControl)
            {
                (parent as ItemsControl)?.Items.Remove(item.BlockData);
            }

            BlockData.Children.Add(item.BlockData);
        }
    }

    public void AddChild(SimpleBlockChain newElement)
    {
        Children.Add(newElement);
        newElement.Parent = this;
        RegisterChildren();
    }
}