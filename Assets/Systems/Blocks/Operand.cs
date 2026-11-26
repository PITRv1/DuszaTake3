using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DuszaTake3.Blocks
{
    public partial class Operand : ObservableObject
    {
        public bool IdentOnly { get; init; }

        [ObservableProperty]
        public partial string Text { get; set; } = "";

        [ObservableProperty]
        public partial bool IsValid { get; set; } = true;

        partial void OnTextChanged(string value) {
            if (value.Length == 0) IsValid = true;
            else IsValid = IdentOnly ? BlockRules.IsValidIdent(value) : BlockRules.IsValidOperand(value);
        }

        public string ToToken() => Text.Length == 0 ? "null" : Text;
    }
}
