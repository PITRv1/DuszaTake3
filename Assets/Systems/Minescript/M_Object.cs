// using System;
// using System.Collections.Generic;
// using System.Text;
//

// Dani's AI renamed all my stuff so yeah, thanks big AI
// I'm going insane
// What is programming about anymore

// namespace Minescript
// {
//     public class M_Object
//     {
//         private M_TYPES _type;
//         private object _value;
//         
//         public static bool operator <=(M_Object left, M_Object right)
//         {
//             if (right.GetObjectType() != left.GetObjectType())
//                 throw new E_BAD_OPERAND();
//             
//             switch (right._type)
//             {
//                 // case M_TYPES.M_BOOLEAN_LIT:
//                 //     M_Object<bool> right = new M_Object<bool>(M_TYPES.M_BOOLEAN_LIT, (bool)o_right.GetValue());
//                 //     
//                 //     break;
//                 case M_TYPES.M_IDENT:
//                     break;
//                 case M_TYPES.M_NUMBER:
//                     return (int)left.GetValue() <= (int)right.GetValue();
//             }
//
//             throw new E_BAD_OPERAND();
//         }
//         public static bool operator >=(M_Object left, M_Object right) 
//         {
//             if (right.GetObjectType() != left.GetObjectType())
//                 throw new E_BAD_OPERAND();
//             
//             switch (right._type)
//             {
//                 // case M_TYPES.M_BOOLEAN_LIT:
//                 //     M_Object<bool> right = new M_Object<bool>(M_TYPES.M_BOOLEAN_LIT, (bool)o_right.GetValue());
//                 //     
//                 //     break;
//                 case M_TYPES.M_IDENT:
//                     break;
//                 case M_TYPES.M_NUMBER:
//                     return (int)left.GetValue() >= (int)right.GetValue();
//             }
//             throw new E_BAD_OPERAND();
//         }
//         public static bool operator >(M_Object left, M_Object right) 
//         {
//             if (right.GetObjectType() != left.GetObjectType())
//                 throw new E_BAD_OPERAND();
//             
//             switch (right._type)
//             {
//                 // case M_TYPES.M_BOOLEAN_LIT:
//                 //     M_Object<bool> right = new M_Object<bool>(M_TYPES.M_BOOLEAN_LIT, (bool)o_right.GetValue());
//                 //     
//                 //     break;
//                 case M_TYPES.M_IDENT:
//                     break;
//                 case M_TYPES.M_NUMBER:
//                     return (int)left.GetValue() > (int)right.GetValue();
//             }
//             throw new E_BAD_OPERAND();
//         }
//         public static bool operator <(M_Object left, M_Object right) 
//         {
//             if (right.GetObjectType() != left.GetObjectType())
//                 throw new E_BAD_OPERAND();
//             
//             switch (right._type)
//             {
//                 // case M_TYPES.M_BOOLEAN_LIT:
//                 //     M_Object<bool> right = new M_Object<bool>(M_TYPES.M_BOOLEAN_LIT, (bool)o_right.GetValue());
//                 //     
//                 //     break;
//                 case M_TYPES.M_IDENT:
//                     break;
//                 case M_TYPES.M_NUMBER:
//                     return (int)left.GetValue() < (int)right.GetValue();
//             }
//             throw new E_BAD_OPERAND();
//         }
//         public static M_Object operator &(M_Object left, M_Object right) 
//         {
//             if (right.GetObjectType() != left.GetObjectType())
//                 throw new E_BAD_OPERAND();
//             
//             switch (right._type)
//             {
//                 case M_TYPES.M_BOOLEAN_LIT:
//                     return new M_Object((bool)left.GetValue() && (bool)right.GetValue());
//                 // case M_TYPES.M_IDENT:
//                 //     break;
//                 // case M_TYPES.M_NUMBER:
//                 //     return (int)left.GetValue() < (int)right.GetValue();
//             }
//             throw new E_BAD_OPERAND();
//         }
//         public static M_Object operator |(M_Object left, M_Object right) 
//         {
//             if (right.GetObjectType() != left.GetObjectType())
//                 throw new E_BAD_OPERAND();
//             
//             switch (right._type)
//             {
//                 case M_TYPES.M_BOOLEAN_LIT:
//                     return new M_Object((bool)left.GetValue() || (bool)right.GetValue());
//                 // case M_TYPES.M_IDENT:
//                 //     break;
//                 // case M_TYPES.M_NUMBER:
//                 //     return (int)left.GetValue() < (int)right.GetValue();
//             }
//             throw new E_BAD_OPERAND();
//         }
//         public static bool operator true(M_Object obj)
//         {
//             if (obj._type == M_TYPES.M_BOOLEAN_LIT)
//             {
//                 return (bool)obj.GetValue();
//             }
//             return false;
//         }
//         public static bool operator false(M_Object obj)
//         {
//             if (obj._type == M_TYPES.M_BOOLEAN_LIT)
//             {
//                 return !(bool)obj.GetValue();
//             }
//             return true;
//         }
//         public static bool operator ==(M_Object left, M_Object right) 
//         {
//             if (right.GetObjectType() != left.GetObjectType())
//                 throw new E_BAD_OPERAND();
//             
//             switch (right._type)
//             {
//                 case M_TYPES.M_BOOLEAN_LIT:
//                     return (bool)left.GetValue() ==  (bool)right.GetValue();
//                 case M_TYPES.M_IDENT:
//                     break;
//                 case M_TYPES.M_NUMBER:
//                     return (int)left.GetValue() == (int)right.GetValue();
//                 case M_TYPES.M_LIST:
//                     var leftList = (List<M_Object>)left.GetValue();
//                     var rightList = (List<M_Object>)right.GetValue();
//                     if (leftList.Count != rightList.Count) return false;
//                     for (int i = 0; i < leftList.Count; i++)
//                     {
//                         if (leftList[i] !=  rightList[i]) return false;
//                     }
//
//                     return true;
//             }
//             throw new E_BAD_OPERAND();
//         }
//         public static bool operator !=(M_Object left, M_Object right) 
//         {
//             if (right.GetObjectType() != left.GetObjectType())
//                 throw new E_BAD_OPERAND();
//             
//             switch (right._type)
//             {
//                 case M_TYPES.M_BOOLEAN_LIT:
//                     return  (bool)left.GetValue() != (bool)right.GetValue();
//                 case M_TYPES.M_IDENT:
//                     break;
//                 case M_TYPES.M_NUMBER:
//                     return (int)left.GetValue() != (int)right.GetValue();
//                 case M_TYPES.M_LIST:
//                     var leftList = (List<M_Object>)left.GetValue();
//                     var rightList = (List<M_Object>)right.GetValue();
//                     if (leftList.Count != rightList.Count) return true;
//                     for (int i = 0; i < leftList.Count; i++)
//                     {
//                         if (leftList[i] != rightList[i]) return true;
//                     }
//                     return false;
//             }
//             throw new E_BAD_OPERAND();
//         }
//         
//         public static bool operator !(M_Object obj)
//         {
//             if (obj.GetObjectType() != M_TYPES.M_BOOLEAN_LIT) throw new E_BAD_OPERAND();
//             return !(bool)obj.GetValue();
//         }
//         
//         public static int operator *(M_Object left, M_Object right)
//         {
//             if (left.GetObjectType() != M_TYPES.M_NUMBER) throw new E_BAD_OPERAND();
//             if (right.GetObjectType() != M_TYPES.M_NUMBER) throw new E_BAD_OPERAND();
//             return (int)left.GetValue() * (int)right.GetValue();
//         }
//         
//         public static int operator +(M_Object left, M_Object right)
//         {
//             if (left.GetObjectType() != M_TYPES.M_NUMBER) throw new E_BAD_OPERAND();
//             if (right.GetObjectType() != M_TYPES.M_NUMBER) throw new E_BAD_OPERAND();
//             return (int)left.GetValue() + (int)right.GetValue();
//         }
//         
//         public static int operator -(M_Object left, M_Object right)
//         {
//             if (left.GetObjectType() != M_TYPES.M_NUMBER) throw new E_BAD_OPERAND();
//             if (right.GetObjectType() != M_TYPES.M_NUMBER) throw new E_BAD_OPERAND();
//             return (int)left.GetValue() - (int)right.GetValue();
//         }
//
//         // public static M_Object STRING_TO_OBJECT(string s)
//         // {
//         //     
//         //     return M_TYPES_CONVERTER.STRING_TO_MTYPES(s) switch
//         //     {
//         //         M_TYPES.M_BOOLEAN_LIT => new M_Object(bool.Parse(s)),
//         //         M_TYPES.M_NUMBER => new M_Object(int.Parse(s)),
//         //         M_TYPES.M_IDENT => new M_Object(s)
//         //     };
//         // }
//
//         public object GetValue()
//         {
//             return _value;
//         }
//
//         public void SetValue(object value)
//         {
//             _value = value;
//         }
//
//         public M_TYPES GetObjectType()
//         {
//             return _type;
//         }
//
//         public M_Object(object value)
//         {
//             switch (Type.GetTypeCode(value.GetType()))
//             {
//                 case TypeCode.Int32:
//                     _type = M_TYPES.M_NUMBER;
//                     break;
//                 case TypeCode.Boolean:
//                     _type = M_TYPES.M_BOOLEAN_LIT;
//                     break;
//                 case TypeCode.String:
//                     _type = M_TYPES.M_IDENT;
//                     break;
//             }
//             _value = value;
//         }
//         
//         public M_Object(string type)
//         {
//             switch (type)
//             {
//                 case "list":
//                     _value = new List<M_Object>();
//                     _type = M_TYPES.M_LIST;
//                     break;
//                 default:
//                     throw new E_BAD_ARG();
//             }
//             
//         }
//
//         public override string ToString()
//         {
//             return _value.ToString().ToLower();
//         }
//     }
// }
