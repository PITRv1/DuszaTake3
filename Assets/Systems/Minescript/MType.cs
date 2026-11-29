using System;

namespace MineScript
{
    public enum MType
    {
        Boolean,
        Number,
        String,
        List
    }

    public static class MTypeConverter
    {
        public static TypeCode ToTypeCode(MType type)
        {
            return type switch
            {
                MType.Boolean => TypeCode.Boolean,
                MType.Number => TypeCode.Int32,
                MType.String => TypeCode.String,
            };
        }

        public static MType FromTypeCode(TypeCode type)
        {
            return type switch
            {
                TypeCode.Boolean => MType.Boolean,
                TypeCode.Int32 => MType.Number,
                TypeCode.String => MType.String
            };
        }

        public static MType FromString(string s)
        {
            if (int.TryParse(s, out int _))
            {
                return MType.Number;
            }
            else if (bool.TryParse(s, out bool _))
            {
                return MType.Boolean;
            }
            else
            {
                return MType.String;
            }
        }
    }
}
