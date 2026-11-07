using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using Avalonia.Controls;
using Avalonia.Metal;

namespace DuszaTake3;

public class SimpleBlockChain
{
    public List<SimpleBlockChain> Children = new();

    public ItemsControl BlockData;

    public int HierarchyNumber = 0;

    public SimpleBlockChain(string line, int hierarchyNumber)
    {
        HierarchyNumber = hierarchyNumber;
        BlockData = UIInterpreter.MatchCodeToBlock(line);
    }

    public SimpleBlockChain(string line, int hierarchyNumber, List<SimpleBlockChain> children)
    {
        HierarchyNumber = hierarchyNumber;
        Children = children.ToList();

        BlockData = UIInterpreter.MatchCodeToBlock(line);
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

            BlockData.Items.Add(item.BlockData);
        }
    }

    public void AddChild(string newChild, int? hierarchyNumber)
    {
        if (hierarchyNumber == null) hierarchyNumber = HierarchyNumber + 1;
        Children.Add(new SimpleBlockChain(newChild, (int)hierarchyNumber));
        RegisterChildren();
    }

    public void AddChild(SimpleBlockChain newElement)
    {
        Children.Add(newElement);
        RegisterChildren();
    }
}