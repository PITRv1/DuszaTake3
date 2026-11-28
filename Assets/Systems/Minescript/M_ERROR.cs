using System;

namespace Minescript;

public enum M_ERROR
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
    public M_ERROR ErrorCode { get; }
    protected MineScriptError(M_ERROR code) { ErrorCode = code; }
}

public class E_TYPE_MISMATCH     : MineScriptError { public E_TYPE_MISMATCH()     : base(M_ERROR.E_TYPE_MISMATCH) {} }
public class E_UNINITIALIZED     : MineScriptError { public E_UNINITIALIZED()     : base(M_ERROR.E_UNINITIALIZED) {} }
public class E_NON_BOOL_CONDITION: MineScriptError { public E_NON_BOOL_CONDITION(): base(M_ERROR.E_NON_BOOL_CONDITION) {} }
public class E_BAD_OPERAND       : MineScriptError { public E_BAD_OPERAND()       : base(M_ERROR.E_BAD_OPERAND) {} }
public class E_BEDROCK_HIT       : MineScriptError { public E_BEDROCK_HIT()       : base(M_ERROR.E_BEDROCK_HIT) {} }
public class E_NO_GOLD           : MineScriptError { public E_NO_GOLD()           : base(M_ERROR.E_NO_GOLD) {} }
public class E_BAD_ARG           : MineScriptError { public E_BAD_ARG()           : base(M_ERROR.E_BAD_ARG) {} }
public class E_BAD_INPUT         : MineScriptError { public E_BAD_INPUT()         : base(M_ERROR.E_BAD_INPUT) {} }
public class E_NO_WALL           : MineScriptError { public E_NO_WALL()           : base(M_ERROR.E_NO_WALL) {} }
public class E_DRILL_USE_AFTER_BREAKING           : MineScriptError { public E_DRILL_USE_AFTER_BREAKING()           : base(M_ERROR.E_DRILL_USE_AFTER_BREAKING) {} }
public class E_WRONG_DRILL         : MineScriptError { public E_WRONG_DRILL()         : base(M_ERROR.E_WRONG_DRILL) {} }
public class E_CANNOT_BREAK         : MineScriptError { public E_CANNOT_BREAK()         : base(M_ERROR.E_CANNOT_BREAK) {} }
public class E_CANNOT_MINE         : MineScriptError { public E_CANNOT_MINE()         : base(M_ERROR.E_CANNOT_MINE) {} }
public class E_SUPPORT_ALREADY_EXISTS : MineScriptError { public E_SUPPORT_ALREADY_EXISTS()         : base(M_ERROR.E_SUPPORT_ALREADY_EXISTS) {} }
public class E_CAVE_IN : MineScriptError { public E_CAVE_IN()         : base(M_ERROR.E_CAVE_IN) {} }
public class E_NO_ENERGY : MineScriptError { public E_NO_ENERGY()         : base(M_ERROR.E_NO_ENERGY) {} }
public class E_NO_BATTERIES : MineScriptError { public E_NO_BATTERIES()         : base(M_ERROR.E_NO_BATTERIES) {} }
public class E_OUT_OF_RANGE : MineScriptError { public E_OUT_OF_RANGE()         : base(M_ERROR.E_OUT_OF_RANGE) {} }
public class E_LIST_DOES_NOT_CONTAIN : MineScriptError { public E_LIST_DOES_NOT_CONTAIN()         : base(M_ERROR.E_LIST_DOES_NOT_CONTAIN) {} }
public class E_UNDEFINED_FUNCTION : MineScriptError { public E_UNDEFINED_FUNCTION() : base(M_ERROR.E_UNDEFINED_FUNCTION) {} }
public class E_WRONG_ARG_COUNT    : MineScriptError { public E_WRONG_ARG_COUNT()    : base(M_ERROR.E_WRONG_ARG_COUNT) {} }
public class E_NO_RETURN_VALUE    : MineScriptError { public E_NO_RETURN_VALUE()    : base(M_ERROR.E_NO_RETURN_VALUE) {} }
