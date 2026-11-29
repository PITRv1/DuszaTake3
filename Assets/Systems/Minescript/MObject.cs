using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace MineScript
{
    public class MObject
    {
        private MType _type;
        private object _value;
        
        public static bool operator <=(MObject left, MObject right)
        {
            if (right.GetValueType() != left.GetValueType())
                throw new BadOperandError();
            
            switch (right._type)
            {
                // case MType.Boolean:
                //     MObject<bool> right = new MObject<bool>(MType.Boolean, (bool)o_right.GetValue());
                //     
                //     break;
                case MType.String:
                    break;
                case MType.Number:
                    return (int)left.GetValue() <= (int)right.GetValue();
            }

            throw new BadOperandError();
        }
        public static bool operator >=(MObject left, MObject right) 
        {
            if (right.GetValueType() != left.GetValueType())
                throw new BadOperandError();
            
            switch (right._type)
            {
                // case MType.Boolean:
                //     MObject<bool> right = new MObject<bool>(MType.Boolean, (bool)o_right.GetValue());
                //     
                //     break;
                case MType.String:
                    break;
                case MType.Number:
                    return (int)left.GetValue() >= (int)right.GetValue();
            }
            throw new BadOperandError();
        }
        public static bool operator >(MObject left, MObject right) 
        {
            if (right.GetValueType() != left.GetValueType())
                throw new BadOperandError();
            
            switch (right._type)
            {
                // case MType.Boolean:
                //     MObject<bool> right = new MObject<bool>(MType.Boolean, (bool)o_right.GetValue());
                //     
                //     break;
                case MType.String:
                    break;
                case MType.Number:
                    return (int)left.GetValue() > (int)right.GetValue();
            }
            throw new BadOperandError();
        }
        public static bool operator <(MObject left, MObject right) 
        {
            if (right.GetValueType() != left.GetValueType())
                throw new BadOperandError();
            
            switch (right._type)
            {
                // case MType.Boolean:
                //     MObject<bool> right = new MObject<bool>(MType.Boolean, (bool)o_right.GetValue());
                //     
                //     break;
                case MType.String:
                    break;
                case MType.Number:
                    return (int)left.GetValue() < (int)right.GetValue();
            }
            throw new BadOperandError();
        }
        public static MObject operator &(MObject left, MObject right) 
        {
            if (right.GetValueType() != left.GetValueType())
                throw new BadOperandError();
            
            switch (right._type)
            {
                case MType.Boolean:
                    return new MObject((bool)left.GetValue() && (bool)right.GetValue());
                // case MType.String:
                //     break;
                // case MType.Number:
                //     return (int)left.GetValue() < (int)right.GetValue();
            }
            throw new BadOperandError();
        }
        public static MObject operator |(MObject left, MObject right) 
        {
            if (right.GetValueType() != left.GetValueType())
                throw new BadOperandError();
            
            switch (right._type)
            {
                case MType.Boolean:
                    return new MObject((bool)left.GetValue() || (bool)right.GetValue());
                // case MType.String:
                //     break;
                // case MType.Number:
                //     return (int)left.GetValue() < (int)right.GetValue();
            }
            throw new BadOperandError();
        }
        public static bool operator true(MObject obj)
        {
            if (obj._type == MType.Boolean)
            {
                return (bool)obj.GetValue();
            }
            return false;
        }
        public static bool operator false(MObject obj)
        {
            if (obj._type == MType.Boolean)
            {
                return !(bool)obj.GetValue();
            }
            return true;
        }
        public static bool operator ==(MObject left, MObject right) 
        {
            if (right.GetValueType() != left.GetValueType())
                throw new BadOperandError();
            
            switch (right._type)
            {
                case MType.Boolean:
                    return (bool)left.GetValue() ==  (bool)right.GetValue();
                case MType.String:
                    break;
                case MType.Number:
                    return (int)left.GetValue() == (int)right.GetValue();
                 case MType.List:
                     var leftList = (List<MObject>)left.GetValue();
                     var rightList = (List<MObject>)right.GetValue();
                     if (leftList.Count != rightList.Count) return false;
                     for (int i = 0; i < leftList.Count; i++)
                     {
                         if (leftList[i].GetValueType() != rightList[i].GetValueType()) return false;
                         if (leftList[i] !=  rightList[i]) return false;
                     }

                     return true;
            }
            throw new BadOperandError();
        }
        public static bool operator !=(MObject left, MObject right) 
        {
            if (right.GetValueType() != left.GetValueType())
                throw new BadOperandError();
            
            switch (right._type)
            {
                case MType.Boolean:
                    return  (bool)left.GetValue() != (bool)right.GetValue();
                case MType.String:
                    break;
                case MType.Number:
                    return (int)left.GetValue() != (int)right.GetValue();
                case MType.List:
                    var leftList = (List<MObject>)left.GetValue();
                    var rightList = (List<MObject>)right.GetValue();
                    if (leftList.Count != rightList.Count) return true;
                    for (int i = 0; i < leftList.Count; i++)
                    {
                         if (leftList[i].GetValueType() != rightList[i].GetValueType()) return true;
                        if (leftList[i] !=  rightList[i]) return true;
                    }

                    return false;
            }
            throw new BadOperandError();
        }
        
        public static bool operator !(MObject obj)
        {
            if (obj.GetValueType() != MType.Boolean) throw new BadOperandError();
            return !(bool)obj.GetValue();
        }
        
        public static int operator *(MObject left, MObject right)
        {
            if (left.GetValueType() != MType.Number) throw new BadOperandError();
            if (right.GetValueType() != MType.Number) throw new BadOperandError();
            return (int)left.GetValue() * (int)right.GetValue();
        }
        
        public static int operator +(MObject left, MObject right)
        {
            if (left.GetValueType() != MType.Number) throw new BadOperandError();
            if (right.GetValueType() != MType.Number) throw new BadOperandError();
            return (int)left.GetValue() + (int)right.GetValue();
        }
        
        public static int operator -(MObject left, MObject right)
        {
            if (left.GetValueType() != MType.Number) throw new BadOperandError();
            if (right.GetValueType() != MType.Number) throw new BadOperandError();
            return (int)left.GetValue() - (int)right.GetValue();
        }

        // public static MObject STRING_TO_OBJECT(string s)
        // {
        //     
        //     return MTypeConverter.FromString(s) switch
        //     {
        //         MType.Boolean => new MObject(bool.Parse(s)),
        //         MType.Number => new MObject(int.Parse(s)),
        //         MType.String => new MObject(s)
        //     };
        // }

        public object GetValue()
        {
            return _value;
        }

        public void SetValue(object value)
        {
            _value = value;
        }

        public MType GetValueType()
        {
            return _type;
        }

        public MObject(object value)
        {
            switch (Type.GetTypeCode(value.GetType()))
            {
                case TypeCode.Int32:
                    _type = MType.Number;
                    break;
                case TypeCode.Boolean:
                    _type = MType.Boolean;
                    break;
                case TypeCode.String:
                    _type = MType.String;
                    break;
            }
            _value = value;
        }
        
        public MObject(string type)
        {
            switch (type)
            {
                case "list":
                    _value = new List<MObject>();
                    _type = MType.List;
                    break;
                default:
                    throw new BadArgumentError();
            }
            
        }

        public override string ToString()
        {
            if (_type == MType.List)
            {
                return "[" + string.Join(", ", ((List<MObject>)_value).Select(x => x.ToString()).ToArray()) + "]";
            }
            return _value.ToString().ToLower();
        }
    }
}
