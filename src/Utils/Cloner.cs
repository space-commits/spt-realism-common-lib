using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace RealismCommonLib.Utils
{
    public static class Cloner
    {
        public static T ShallowClone<T>(T obj)
        {
            // An interop wrapper only holds a pointer, so cloning the wrapper would give the same game object twice
            if (obj is Il2CppSystem.Object gameObject)
                return (T)(object)gameObject.MemberwiseClone();

            var method = typeof(object).GetMethod(
                "MemberwiseClone",
                BindingFlags.Instance | BindingFlags.NonPublic
            );

            return (T)method.Invoke(obj, null);
        }
    }
}
