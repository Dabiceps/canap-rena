using System;
using System.Collections.Generic;
using System.Reflection;
using CanapRena.Core;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// Gets everything ready before the fight, a little per image from the menus on: the programs of the graphics card (a shader met for the first time
    /// stops the game while it is made) and the code of the game (compiled the first time it is run). Never works during a fight.
    /// The list of shaders is Resources/WarmList: made again by the test WarmListTests when an effect or a shader is added. A shader missing from it still works.
    /// </summary>
    public sealed class Warmup : MonoBehaviour
    {
        /// <summary>Part of each image given to it (ms).</summary>
        const double Budget = 4.0;
        static readonly string[] First = { "CanapRena.Gameplay", "CanapRena.Presentation", "CanapRena.MapArt", "CanapRena.UI", "CanapRena.Core", "CanapRena.Match", "CanapRena.AI", "CanapRena.Input", "CanapRena.Level" };

        /// <summary>Is there a fight going on? Then nothing is done.</summary>
        public Func<bool> Fighting;
        public bool ShadersReady { get; private set; }
        public bool CodeReady { get; private set; }

        ShaderVariantCollection _list;
        List<Type> _types;
        MethodInfo[] _methods;
        int _type, _method;
        static bool _codeDone; // compiled code stays for the whole session

        void Start()
        {
            _list = Resources.Load<ShaderVariantCollection>("WarmList");
            ShadersReady = _list == null || _list.isWarmedUp;
#if ENABLE_IL2CPP
            CodeReady = true;
#else
            CodeReady = _codeDone;
#endif
        }

        void Update()
        {
            if (ShadersReady && CodeReady) { enabled = false; return; }
            if (Fighting != null && Fighting()) return;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (!ShadersReady && clock.Elapsed.TotalMilliseconds < Budget) ShadersReady = _list.WarmUpProgressively(1);
            while (!CodeReady && clock.Elapsed.TotalMilliseconds < Budget) CodeReady = _codeDone = !NextMethod();
        }

        // On the main thread: compiling a method can run the static fields of a class, and those of Unity are refused elsewhere.
        bool NextMethod()
        {
            if (_types == null)
            {
                _types = new List<Type>();
                foreach (string name in First)
                    foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
                        if (a.GetName().Name == name)
                            foreach (var t in a.GetTypes()) if (!t.ContainsGenericParameters && !t.IsInterface) _types.Add(t);
                return true;
            }
            if (_methods == null || _method >= _methods.Length)
            {
                if (_type >= _types.Count) { _types = null; _methods = null; return false; }
                _methods = _types[_type++].GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
                _method = 0;
                return true;
            }
            var m = _methods[_method++];
            if (m.IsAbstract || m.ContainsGenericParameters || (m.GetMethodImplementationFlags() & (MethodImplAttributes.InternalCall | MethodImplAttributes.Runtime)) != 0 || (m.Attributes & MethodAttributes.PinvokeImpl) != 0) return true;
            try { m.MethodHandle.GetFunctionPointer(); }
            catch (Exception) { } // it will be compiled the first time it is run, as before
            return true;
        }
    }
}
