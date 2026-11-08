using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Input;

namespace DuszaTake3;

public class SimpleStringChain
{
    public List<SimpleStringChain> Children = new();
    public int HierarchyNumber = 0;
    private string StringData = "";


    public SimpleStringChain(string line, int hierarchyNumber = 0)
    {
        HierarchyNumber = hierarchyNumber;
        StringData = line;
    }

    public void AddChild(SimpleStringChain newElement)
    {
        newElement.HierarchyNumber = HierarchyNumber+1;
        Children.Add(newElement);
        newElement.UpdateChildrenHierarchyNumber();
    }

    private void UpdateChildrenHierarchyNumber()
    {
        foreach (var item in Children)
        {
            item.HierarchyNumber = HierarchyNumber+1;
            item.UpdateChildrenHierarchyNumber();
        }
    }

    public override string ToString()
    {
        string returnData = "";

        for (int i = 0; i < HierarchyNumber; i++) returnData += " ";

        return returnData+StringData;
    }

    public static string TurnChainToString(SimpleStringChain simpleStringChain)
    {
        List<string> data = ToStringRecursive(simpleStringChain).Split("\n").ToList();
        int length = data.Count;

        data.RemoveAll(string.IsNullOrWhiteSpace);

        return string.Join("\n",data);
    }

    private static string ToStringRecursive(SimpleStringChain simpleStringChain)
    {
        if (simpleStringChain.Children.Count == 0)
        {
            return simpleStringChain.ToString()+"\n";
        }

        string data = simpleStringChain.ToString()+"\n";

        foreach (var item in simpleStringChain.Children)
        {
            data += ToStringRecursive(item);
        }

        return data;
    }
}