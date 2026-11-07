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
    E_TOO_LONG,
    E_ELSE_WITHOUT_IF,
}

public abstract class MineScriptError  : Exception
{
    public M_ERROR ErrorCode { get; }
};

public class E_TYPE_MISMATCH : MineScriptError{ public M_ERROR ErrorCode { get; } = M_ERROR.E_TYPE_MISMATCH; }
public class E_UNINITIALIZED : MineScriptError{ public M_ERROR ErrorCode { get; } = M_ERROR.E_UNINITIALIZED; }
public class E_NON_BOOL_CONDITION : MineScriptError{ public M_ERROR ErrorCode { get; }  = M_ERROR.E_NON_BOOL_CONDITION; }
public class E_BAD_OPERAND : MineScriptError{ public M_ERROR ErrorCode { get; }  = M_ERROR.E_BAD_OPERAND; }
public class E_BEDROCK_HIT : MineScriptError{ public M_ERROR ErrorCode { get; }  = M_ERROR.E_BEDROCK_HIT; }
public class E_NO_GOLD : MineScriptError{ public M_ERROR ErrorCode { get; }  = M_ERROR.E_NO_GOLD; }
public class E_BAD_ARG : MineScriptError{ public M_ERROR ErrorCode { get; }  = M_ERROR.E_BAD_ARG; }
public class E_NO_ERROR : MineScriptError{ public M_ERROR ErrorCode { get; } = M_ERROR.E_NO_ERROR; }
public class E_TOO_LONG : MineScriptError{ public M_ERROR ErrorCode { get; } = M_ERROR.E_TOO_LONG; }
public class E_ELSE_WITHOUT_IF : MineScriptError{ public M_ERROR ErrorCode { get; } = M_ERROR.E_ELSE_WITHOUT_IF; }
