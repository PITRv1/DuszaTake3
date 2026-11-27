using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using Minescript;

namespace DuszaTake3.Blocks
{
    public class StepBlock : BlockNode
    {
        public ValueExpr Arg { get; }
        public override BlockKind Kind => BlockKind.Step;
        public override string Header => "step forward " + Arg.ToText();

        public StepBlock(ValueExpr? arg = null) {
            Arg = arg ?? new ValueExpr();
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
                if (Arg.Text == ((int)DRILL_TYPES.WALL_DRILL).ToString()) return 0;
                if (Arg.Text == ((int)DRILL_TYPES.GOLD_DRILL).ToString()) return 1;
                return -1;
            }
            set {
                if (value == 0) Arg.Text = ((int)DRILL_TYPES.WALL_DRILL).ToString();
                else if (value == 1) Arg.Text = ((int)DRILL_TYPES.GOLD_DRILL).ToString();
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
        }

        public override BlockNode Clone() => new SetBlock(Target.Text, Value.Clone());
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
}
