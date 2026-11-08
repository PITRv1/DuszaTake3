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
    E_BAD_INPUT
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
