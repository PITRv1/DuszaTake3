using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DuszaTake3.Blocks
{
    public class StepBlock : BlockNode
    {
        public Operand Arg { get; } = new();
        public override BlockKind Kind => BlockKind.Step;
        public override string Header => "step forward " + Arg.ToToken();
        public StepBlock(string arg = "1") { Arg.Text = arg; }
        public override BlockNode Clone() => new StepBlock(Arg.Text);
    }

    public class TurnBlock : BlockNode
    {
        public Operand Arg { get; } = new();
        public override BlockKind Kind => BlockKind.Turn;
        public override string Header => "turn by " + Arg.ToToken();
        public TurnBlock(string arg = "1") { Arg.Text = arg; }
        public override BlockNode Clone() => new TurnBlock(Arg.Text);
    }

    public class PrintBlock : BlockNode
    {
        public Operand Arg { get; } = new();
        public override BlockKind Kind => BlockKind.Print;
        public override string Header => "print " + Arg.ToToken();
        public PrintBlock(string arg = "") { Arg.Text = arg; }
        public override BlockNode Clone() => new PrintBlock(Arg.Text);
    }

    public class ChangeBlock : BlockNode
    {
        public Operand Arg { get; } = new();
        public override BlockKind Kind => BlockKind.Change;
        public override string Header => "change drill " + Arg.ToToken();
        public ChangeBlock(string arg = "") { Arg.Text = arg; }
        public override BlockNode Clone() => new ChangeBlock(Arg.Text);
    }

    public class DrillBlock : BlockNode
    {
        public override BlockKind Kind => BlockKind.Drill;
        public override string Header => "drill forward";
        public override BlockNode Clone() => new DrillBlock();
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

        public Operand Condition { get; } = new();
        public BlockSlot Then { get; }
        public BlockSlot Else { get; }

        [ObservableProperty]
        public partial bool HasElse { get; set; }

        public override BlockKind Kind => BlockKind.If;
        public override string Header => "if " + Condition.ToToken();
        public override IReadOnlyList<BlockSlot> Slots => HasElse ? _both : _thenOnly;

        public IfBlock(string condition = "", bool hasElse = false) {
            Condition.Text = condition;
            HasElse = hasElse;
            Then = new BlockSlot("Then", this);
            Else = new BlockSlot("Else", this);
            _thenOnly = new[] { Then };
            _both = new[] { Then, Else };
        }

        public override BlockNode Clone() {
            var copy = new IfBlock(Condition.Text, HasElse);
            CloneInto(Then, copy.Then);
            CloneInto(Else, copy.Else);
            return copy;
        }
    }

    public class WhileBlock : BlockNode
    {
        private readonly BlockSlot[] _slots;

        public Operand Condition { get; } = new();
        public BlockSlot Body { get; }

        public override BlockKind Kind => BlockKind.While;
        public override string Header => "while " + Condition.ToToken();
        public override IReadOnlyList<BlockSlot> Slots => _slots;

        public WhileBlock(string condition = "") {
            Condition.Text = condition;
            Body = new BlockSlot("Body", this);
            _slots = new[] { Body };
        }

        public override BlockNode Clone() {
            var copy = new WhileBlock(Condition.Text);
            CloneInto(Body, copy.Body);
            return copy;
        }
    }
}
