using System;

namespace MineScript;

public enum MineScriptErrorCode
{
    E_TYPE_MISMATCH,        // DIFFERENT TYPE AFTER SET
    E_UNINITIALIZED,        // USING UNINITIALIZED VAR
    E_NON_BOOL_CONDITION,   // NOT BOOL AFTER IF OR WHILE
    E_BAD_OPERAND,          // +/-/* not int or logisch operands not bool or equal checking diff types
    E_BEDROCK_HIT,          // off the map or hit wall
    E_NO_GOLD,              // mined where there isn't gold
    E_BAD_ARG,              // zum Beispiel isThere 10, that don't exist
    E_NO_ERROR,             // finished well
    E_TOO_LONG,             // meguntam a kommentelest
    E_ELSE_WITHOUT_IF,
    E_BAD_INPUT,
    E_NO_WALL,
    E_DRILL_USE_AFTER_BREAKING,
    E_CANNOT_BREAK,
    E_WRONG_DRILL,
    E_CANNOT_MINE,
    E_SUPPORT_ALREADY_EXISTS,
    E_CAVE_IN,
    E_NO_ENERGY,
    E_NO_BATTERIES,
    E_OUT_OF_RANGE,
    E_LIST_DOES_NOT_CONTAIN,
    E_UNDEFINED_FUNCTION,
    E_WRONG_ARG_COUNT,
    E_NO_RETURN_VALUE
}

public abstract class MineScriptError : Exception
{
    public MineScriptErrorCode ErrorCode { get; }
    protected MineScriptError(MineScriptErrorCode code) { ErrorCode = code; }
}

public class TypeMismatchError          : MineScriptError { public TypeMismatchError()          : base(MineScriptErrorCode.E_TYPE_MISMATCH) {} }
public class UninitializedVariableError : MineScriptError { public UninitializedVariableError() : base(MineScriptErrorCode.E_UNINITIALIZED) {} }
public class NonBooleanConditionError   : MineScriptError { public NonBooleanConditionError()   : base(MineScriptErrorCode.E_NON_BOOL_CONDITION) {} }
public class BadOperandError            : MineScriptError { public BadOperandError()            : base(MineScriptErrorCode.E_BAD_OPERAND) {} }
public class BedrockHitError            : MineScriptError { public BedrockHitError()            : base(MineScriptErrorCode.E_BEDROCK_HIT) {} }
public class NoGoldError                : MineScriptError { public NoGoldError()                : base(MineScriptErrorCode.E_NO_GOLD) {} }
public class BadArgumentError           : MineScriptError { public BadArgumentError()           : base(MineScriptErrorCode.E_BAD_ARG) {} }
public class BadInputError              : MineScriptError { public BadInputError()              : base(MineScriptErrorCode.E_BAD_INPUT) {} }
public class NoWallError                : MineScriptError { public NoWallError()                : base(MineScriptErrorCode.E_NO_WALL) {} }
public class DrillBrokeError            : MineScriptError { public DrillBrokeError()            : base(MineScriptErrorCode.E_DRILL_USE_AFTER_BREAKING) {} }
public class WrongDrillError            : MineScriptError { public WrongDrillError()            : base(MineScriptErrorCode.E_WRONG_DRILL) {} }
public class CannotBreakError           : MineScriptError { public CannotBreakError()           : base(MineScriptErrorCode.E_CANNOT_BREAK) {} }
public class CannotMineError            : MineScriptError { public CannotMineError()            : base(MineScriptErrorCode.E_CANNOT_MINE) {} }
public class SupportAlreadyExistsError  : MineScriptError { public SupportAlreadyExistsError()  : base(MineScriptErrorCode.E_SUPPORT_ALREADY_EXISTS) {} }
public class CaveInError                : MineScriptError { public CaveInError()                : base(MineScriptErrorCode.E_CAVE_IN) {} }
public class NoEnergyError              : MineScriptError { public NoEnergyError()              : base(MineScriptErrorCode.E_NO_ENERGY) {} }
public class NoBatteriesError           : MineScriptError { public NoBatteriesError()           : base(MineScriptErrorCode.E_NO_BATTERIES) {} }
public class OutOfRangeError            : MineScriptError { public OutOfRangeError()            : base(MineScriptErrorCode.E_OUT_OF_RANGE) {} }
public class ListItemMissingError       : MineScriptError { public ListItemMissingError()       : base(MineScriptErrorCode.E_LIST_DOES_NOT_CONTAIN) {} }
public class UndefinedFunctionError     : MineScriptError { public UndefinedFunctionError()     : base(MineScriptErrorCode.E_UNDEFINED_FUNCTION) {} }
public class WrongArgumentCountError    : MineScriptError { public WrongArgumentCountError()    : base(MineScriptErrorCode.E_WRONG_ARG_COUNT) {} }
public class NoReturnValueError         : MineScriptError { public NoReturnValueError()         : base(MineScriptErrorCode.E_NO_RETURN_VALUE) {} }
