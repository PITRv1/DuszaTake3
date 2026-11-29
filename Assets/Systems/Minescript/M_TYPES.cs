using System;
using System.Collections.Generic;
using System.Text;

namespace Minescript
{
    public enum M_TYPES
    {
        M_BOOLEAN_LIT,
        M_IDENT,
        M_NUMBER,
        M_LIST,
        M_STRING
    }
    
    public static class M_TYPES_CONVERTER
    {
        public static TypeCode M_TYPES_TO_TYPECODE(M_TYPES type)
        {
            return type switch
            {
                M_TYPES.M_BOOLEAN_LIT => TypeCode.Boolean,
                M_TYPES.M_NUMBER => TypeCode.Int32,
                M_TYPES.M_STRING => TypeCode.String,
            };
        }

        public static M_TYPES TYPECODE_TO_M_TYPES(TypeCode type)
        {
            return type switch
            {
                TypeCode.Boolean => M_TYPES.M_BOOLEAN_LIT,
                TypeCode.Int32 => M_TYPES.M_NUMBER,
                TypeCode.String => M_TYPES.M_STRING
            };
        }

        public static M_TYPES STRING_TO_MTYPES(string s)
        {
            if (int.TryParse(s, out int i))
            {
                return M_TYPES.M_NUMBER;
            }
            else if (bool.TryParse(s, out bool b))
            {
                return M_TYPES.M_BOOLEAN_LIT;
            }
            else
            {
                return M_TYPES.M_STRING;
            }
        }
    }
}
