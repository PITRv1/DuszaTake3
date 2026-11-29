using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using MineScript;

namespace DuszaTake3.Blocks
{
    public class StepBlock : BlockNode
    {
        public ValueExpr Arg { get; }
        public override BlockKind Kind => BlockKind.Step;
        public override string Header => "step forward " + Arg.ToText();

        public StepBlock(ValueExpr? arg = null) {
            Arg = arg ?? new ValueExpr();
            Arg.AllowNegative = false;
        }

        public override BlockNode Clone() => new StepBlock(Arg.Clone());
    }

    public class TurnBlock : BlockNode
    {
        public ValueExpr Arg { get; }
        public override BlockKind Kind => BlockKind.Turn;
        public override string Header => "turn by " + Arg.ToText();

        public TurnBlock(ValueExpr? arg = null) {
            Arg = arg ?? new ValueExpr();
            Arg.AllowNegative = false;
        }

        public override BlockNode Clone() => new TurnBlock(Arg.Clone());
    }

    public class PrintBlock : BlockNode
    {
        public ValueExpr Arg { get; }
        public override BlockKind Kind => BlockKind.Print;
        public override string Header => "print " + Arg.ToText();

        public PrintBlock(ValueExpr? arg = null) {
            Arg = arg ?? new ValueExpr();
        }

        public override BlockNode Clone() => new PrintBlock(Arg.Clone());
    }

    public class DrillBlock : BlockNode
    {
        public Operand Arg { get; } = new() { DrillOnly = true };
        public override BlockKind Kind => BlockKind.Drill;
        public override string Header => "drill forward " + Arg.ToToken();

        public int DrillIndex {
            get {
                if (Arg.Text == ((int)DrillType.Rock).ToString()) return 0;
                if (Arg.Text == ((int)DrillType.Gold).ToString()) return 1;
                return -1;
            }
            set {
                if (value == 0) Arg.Text = ((int)DrillType.Rock).ToString();
                else if (value == 1) Arg.Text = ((int)DrillType.Gold).ToString();
            }
        }

        public DrillBlock(string arg = "1") {
            Arg.Text = arg;
        }

        public override BlockNode Clone() => new DrillBlock(Arg.Text);
    }

    public class PlaceBlock : BlockNode
    {
        public override BlockKind Kind => BlockKind.Place;
        public override string Header => "place support";
        public override BlockNode Clone() => new PlaceBlock();
    }

    public class ChangeBatteryBlock : BlockNode
    {
        public override BlockKind Kind => BlockKind.ChangeBattery;
        public override string Header => "change battery";
        public override BlockNode Clone() => new ChangeBatteryBlock();
    }

    public class MineBlock : BlockNode
    {
        public override BlockKind Kind => BlockKind.Mine;
        public override string Header => "mine here";
        public override BlockNode Clone() => new MineBlock();
    }

    public class SetBlock : BlockNode
    {
        public Operand Target { get; } = new() { IdentOnly = true };
        public ValueExpr Value { get; }
        public override BlockKind Kind => BlockKind.Set;
        public override string Header => "set " + Target.ToToken() + " to " + Value.ToText();

        public SetBlock(string target = "", ValueExpr? value = null) {
            Target.Text = target;
            Value = value ?? new ValueExpr();
            Value.AcceptsCall = true;
        }

        public override BlockNode Clone() => new SetBlock(Target.Text, Value.Clone());
    }

    public class ListAddBlock : BlockNode
    {
        public Operand Item { get; } = new();
        public Operand List { get; } = new() { IdentOnly = true };
        public override BlockKind Kind => BlockKind.ListAdd;
        public override string Header => "add " + Item.ToToken() + " to " + List.ToToken();

        public ListAddBlock(string item = "", string list = "") {
            Item.Text = item;
            List.Text = list;
        }

        public override BlockNode Clone() => new ListAddBlock(Item.Text, List.Text);
    }

    public class ListRemoveBlock : BlockNode
    {
        public Operand Item { get; } = new();
        public Operand List { get; } = new() { IdentOnly = true };
        public override BlockKind Kind => BlockKind.ListRemove;
        public override string Header => "remove " + Item.ToToken() + " from " + List.ToToken();

        public ListRemoveBlock(string item = "", string list = "") {
            Item.Text = item;
            List.Text = list;
        }

        public override BlockNode Clone() => new ListRemoveBlock(Item.Text, List.Text);
    }

    public class ListRemoveAtBlock : BlockNode
    {
        public Operand Index { get; } = new();
        public Operand List { get; } = new() { IdentOnly = true };
        public override BlockKind Kind => BlockKind.ListRemoveAt;
        public override string Header => "removeAt " + Index.ToToken() + " from " + List.ToToken();

        public ListRemoveAtBlock(string index = "", string list = "") {
            Index.Text = index;
            List.Text = list;
        }

        public override BlockNode Clone() => new ListRemoveAtBlock(Index.Text, List.Text);
    }

    public class ListInsertBlock : BlockNode
    {
        public Operand Item { get; } = new();
        public Operand Index { get; } = new();
        public Operand List { get; } = new() { IdentOnly = true };
        public override BlockKind Kind => BlockKind.ListInsert;
        public override string Header => "insert " + Item.ToToken() + " at " + Index.ToToken() + " in " + List.ToToken();

        public ListInsertBlock(string item = "", string index = "", string list = "") {
            Item.Text = item;
            Index.Text = index;
            List.Text = list;
        }

        public override BlockNode Clone() => new ListInsertBlock(Item.Text, Index.Text, List.Text);
    }

    public class ListReplaceBlock : BlockNode
    {
        public Operand Index { get; } = new();
        public Operand List { get; } = new() { IdentOnly = true };
        public Operand Item { get; } = new();
        public override BlockKind Kind => BlockKind.ListReplace;
        public override string Header => "replace " + Index.ToToken() + " in " + List.ToToken() + " with " + Item.ToToken();

        public ListReplaceBlock(string index = "", string list = "", string item = "") {
            Index.Text = index;
            List.Text = list;
            Item.Text = item;
        }

        public override BlockNode Clone() => new ListReplaceBlock(Index.Text, List.Text, Item.Text);
    }

    public partial class IfBlock : BlockNode
    {
        private readonly BlockSlot[] _thenOnly;
        private readonly BlockSlot[] _both;

        public ValueExpr Condition { get; }
        public BlockSlot Then { get; }
        public BlockSlot Else { get; }

        [ObservableProperty]
        public partial bool HasElse { get; set; }

        public override BlockKind Kind => BlockKind.If;
        public override string Header => "if " + Condition.ToText();
        public override IReadOnlyList<BlockSlot> Slots => HasElse ? _both : _thenOnly;

        public IfBlock(ValueExpr? condition = null, bool hasElse = false) {
            Condition = condition ?? new ValueExpr();
            HasElse = hasElse;
            Then = new BlockSlot("Then", this);
            Else = new BlockSlot("Else", this);
            _thenOnly = new[] { Then };
            _both = new[] { Then, Else };
        }

        public override BlockNode Clone() {
            var copy = new IfBlock(Condition.Clone(), HasElse);
            CloneInto(Then, copy.Then);
            CloneInto(Else, copy.Else);
            return copy;
        }
    }

    public class WhileBlock : BlockNode
    {
        private readonly BlockSlot[] _slots;

        public ValueExpr Condition { get; }
        public BlockSlot Body { get; }

        public override BlockKind Kind => BlockKind.While;
        public override string Header => "while " + Condition.ToText();
        public override IReadOnlyList<BlockSlot> Slots => _slots;

        public WhileBlock(ValueExpr? condition = null) {
            Condition = condition ?? new ValueExpr();
            Body = new BlockSlot("Body", this);
            _slots = new[] { Body };
        }

        public override BlockNode Clone() {
            var copy = new WhileBlock(Condition.Clone());
            CloneInto(Body, copy.Body);
            return copy;
        }
    }

    public class ExprBlock : BlockNode
    {
        private readonly string _header;

        public ValueExpr Value { get; }
        public override BlockKind Kind => BlockKind.Expression;
        public override string Header => _header;

        public ExprBlock(string header, ValueExpr value) {
            _header = header;
            Value = value;
        }

        public override BlockNode Clone() => new ExprBlock(_header, Value.Clone());
    }

    public class ListBlock : ExprBlock
    {
        public override BlockKind Kind => BlockKind.List;
        public override string Header => "list";

        public ListBlock() : base("list", new ValueExpr { Kind = ValueKind.List }) { }

        public override BlockNode Clone() => new ListBlock();
    }

    public class ArgumentBlock : ExprBlock
    {
        public override BlockKind Kind => BlockKind.Argument;
        public override string Header => Value.Leaf.Text;

        public ArgumentBlock(string name = "") : base("argument", ValueExpr.Raw(name)) { }

        public override BlockNode Clone() => new ArgumentBlock(Value.Leaf.Text);
    }

    public class FunctionBlock : BlockNode
    {
        private readonly BlockSlot[] _slots;

        public Operand Name { get; } = new() { IdentOnly = true };
        public BlockSlot Arguments { get; }
        public BlockSlot Body { get; }
        public ValueExpr Return { get; set; } = new();

        public override BlockKind Kind => BlockKind.Function;
        public override IReadOnlyList<BlockSlot> Slots => _slots;

        public override string Header {
            get {
                string header = "func " + Name.ToToken();

                foreach (BlockNode argument in Arguments.Items) header += " " + argument.Header;
                return header;
            }
        }

        public FunctionBlock(string name = "", string[]? arguments = null) {
            Name.Text = name;
            Arguments = new BlockSlot("Arguments", this, true, true);
            Body = new BlockSlot("Body", this);
            _slots = new[] { Body };

            if (arguments == null) return;
            foreach (string argument in arguments) Arguments.Append(new ArgumentBlock(argument));
        }

        public override BlockNode Clone() {
            var copy = new FunctionBlock(Name.Text);
            foreach (BlockNode argument in Arguments.Items) copy.Arguments.Append(argument.Clone());
            CloneInto(Body, copy.Body);
            copy.Return = Return.Clone();
            return copy;
        }
    }

    public class CallBlock : BlockNode
    {
        private readonly BlockSlot[] _slots = [];

        public Operand Name { get; } = new() { IdentOnly = true };
        public BlockSlot Arguments { get; }
        public ValueExpr? Expression { get; set; }

        public override BlockKind Kind => BlockKind.Call;
        public override IReadOnlyList<BlockSlot> Slots => _slots;

        public override string Header {
            get {
                string header = "call " + Name.ToToken();

                foreach (BlockNode argument in Arguments.Items) header += " " + argument.Header;
                return header;
            }
        }

        public CallBlock(string name = "", string[]? arguments = null) {
            Name.Text = name;
            Arguments = new BlockSlot("Arguments", this, true, true);

            if (arguments == null) return;
            foreach (string argument in arguments) Arguments.Append(new ArgumentBlock(argument));
        }

        public override BlockNode Clone() {
            var copy = new CallBlock(Name.Text);
            foreach (BlockNode argument in Arguments.Items) copy.Arguments.Append(argument.Clone());
            return copy;
        }
    }
}
