using CommunityToolkit.Mvvm.ComponentModel;

namespace DuszaTake3.Blocks
{
    public partial class Operand : ObservableObject
    {
        public bool IdentOnly { get; init; }
        public bool DrillOnly { get; init; }

        private bool _allowNegative = true;

        public bool AllowNegative {
            get => _allowNegative;
            set {
                if (_allowNegative == value) return;

                _allowNegative = value;
                Validate();
            }
        }

        [ObservableProperty]
        public partial string Text { get; set; } = "";

        [ObservableProperty]
        public partial bool IsValid { get; set; } = true;

        partial void OnTextChanged(string value) {
            Validate();
        }

        private void Validate() {
            if (Text.Length == 0) IsValid = true;
            else if (DrillOnly) IsValid = BlockRules.IsValidDrill(Text);
            else IsValid = IdentOnly ? BlockRules.IsValidIdent(Text) : BlockRules.IsValidOperand(Text, AllowNegative);
        }

        public string ToToken() => Text.Length == 0 ? "null" : Text;
    }
}
