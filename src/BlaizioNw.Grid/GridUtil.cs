using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace BlaizioNw.Grid;

/// <summary>Equality by reference, so a recomputed value always notifies.</summary>
internal sealed class RefEq<T> : IEqualityComparer<T>
    where T : class
{
    public static readonly RefEq<T> Instance = new();

    public bool Equals(T? x, T? y) => ReferenceEquals(x, y);

    public int GetHashCode(T obj) => RuntimeHelpers.GetHashCode(obj);
}

