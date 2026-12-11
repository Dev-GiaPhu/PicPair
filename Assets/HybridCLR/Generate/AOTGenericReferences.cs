using System.Collections.Generic;
public class AOTGenericReferences : UnityEngine.MonoBehaviour
{

    // {{ AOT assemblies
    public static readonly IReadOnlyList<string> PatchedAOTAssemblyList = new List<string>
    {
        "System.Core.dll",
        "UnityEngine.CoreModule.dll",
        "UnityEngine.JSONSerializeModule.dll",
        "mscorlib.dll",
    };
    // }}

    // {{ constraint implement type
    // }} 

    // {{ AOT generic types
    // System.Action<PicPair.Core.Cell>
    // System.Action<PicPair.Core.M3Cell>
    // System.Action<PicPair.Core.M3Fall>
    // System.Action<PicPair.Core.M3Piece>
    // System.Action<PicPair.Core.TileMove>
    // System.Action<System.ValueTuple<PicPair.Core.Cell,PicPair.Core.Cell>>
    // System.Action<System.ValueTuple<PicPair.Core.M3Cell,PicPair.Core.M3Piece>>
    // System.Action<System.ValueTuple<PicPair.Core.M3Cell,int>>
    // System.Action<System.ValueTuple<int,int,int>>
    // System.Action<System.ValueTuple<int,int>>
    // System.Action<System.ValueTuple<int,object,object>>
    // System.Action<System.ValueTuple<object,PicPair.Core.Cell>>
    // System.Action<System.ValueTuple<object,float>>
    // System.Action<byte>
    // System.Action<float>
    // System.Action<int>
    // System.Action<object,byte>
    // System.Action<object,int>
    // System.Action<object,object,object>
    // System.Action<object,object>
    // System.Action<object>
    // System.Collections.Generic.ArraySortHelper<PicPair.Core.Cell>
    // System.Collections.Generic.ArraySortHelper<PicPair.Core.M3Cell>
    // System.Collections.Generic.ArraySortHelper<PicPair.Core.M3Fall>
    // System.Collections.Generic.ArraySortHelper<PicPair.Core.M3Piece>
    // System.Collections.Generic.ArraySortHelper<PicPair.Core.TileMove>
    // System.Collections.Generic.ArraySortHelper<System.ValueTuple<PicPair.Core.Cell,PicPair.Core.Cell>>
    // System.Collections.Generic.ArraySortHelper<System.ValueTuple<PicPair.Core.M3Cell,PicPair.Core.M3Piece>>
    // System.Collections.Generic.ArraySortHelper<System.ValueTuple<PicPair.Core.M3Cell,int>>
    // System.Collections.Generic.ArraySortHelper<System.ValueTuple<int,int,int>>
    // System.Collections.Generic.ArraySortHelper<System.ValueTuple<int,int>>
    // System.Collections.Generic.ArraySortHelper<System.ValueTuple<int,object,object>>
    // System.Collections.Generic.ArraySortHelper<System.ValueTuple<object,PicPair.Core.Cell>>
    // System.Collections.Generic.ArraySortHelper<System.ValueTuple<object,float>>
    // System.Collections.Generic.ArraySortHelper<int>
    // System.Collections.Generic.ArraySortHelper<object>
    // System.Collections.Generic.Comparer<PicPair.Core.Cell>
    // System.Collections.Generic.Comparer<PicPair.Core.M3Cell>
    // System.Collections.Generic.Comparer<PicPair.Core.M3Fall>
    // System.Collections.Generic.Comparer<PicPair.Core.M3Piece>
    // System.Collections.Generic.Comparer<PicPair.Core.TileMove>
    // System.Collections.Generic.Comparer<System.ValueTuple<PicPair.Core.Cell,PicPair.Core.Cell>>
    // System.Collections.Generic.Comparer<System.ValueTuple<PicPair.Core.M3Cell,PicPair.Core.M3Piece>>
    // System.Collections.Generic.Comparer<System.ValueTuple<PicPair.Core.M3Cell,int>>
    // System.Collections.Generic.Comparer<System.ValueTuple<int,int,int>>
    // System.Collections.Generic.Comparer<System.ValueTuple<int,int>>
    // System.Collections.Generic.Comparer<System.ValueTuple<int,object,object>>
    // System.Collections.Generic.Comparer<System.ValueTuple<object,PicPair.Core.Cell>>
    // System.Collections.Generic.Comparer<System.ValueTuple<object,float>>
    // System.Collections.Generic.Comparer<UnityEngine.Color>
    // System.Collections.Generic.Comparer<float>
    // System.Collections.Generic.Comparer<int>
    // System.Collections.Generic.Comparer<object>
    // System.Collections.Generic.Dictionary.Enumerator<PicPair.Core.Cell,object>
    // System.Collections.Generic.Dictionary.Enumerator<PicPair.Core.M3Cell,PicPair.Core.M3Piece>
    // System.Collections.Generic.Dictionary.Enumerator<UnityEngine.Color,object>
    // System.Collections.Generic.Dictionary.Enumerator<int,int>
    // System.Collections.Generic.Dictionary.Enumerator<int,object>
    // System.Collections.Generic.Dictionary.Enumerator<object,System.ValueTuple<object,object>>
    // System.Collections.Generic.Dictionary.Enumerator<object,object>
    // System.Collections.Generic.Dictionary.KeyCollection.Enumerator<PicPair.Core.Cell,object>
    // System.Collections.Generic.Dictionary.KeyCollection.Enumerator<PicPair.Core.M3Cell,PicPair.Core.M3Piece>
    // System.Collections.Generic.Dictionary.KeyCollection.Enumerator<UnityEngine.Color,object>
    // System.Collections.Generic.Dictionary.KeyCollection.Enumerator<int,int>
    // System.Collections.Generic.Dictionary.KeyCollection.Enumerator<int,object>
    // System.Collections.Generic.Dictionary.KeyCollection.Enumerator<object,System.ValueTuple<object,object>>
    // System.Collections.Generic.Dictionary.KeyCollection.Enumerator<object,object>
    // System.Collections.Generic.Dictionary.KeyCollection<PicPair.Core.Cell,object>
    // System.Collections.Generic.Dictionary.KeyCollection<PicPair.Core.M3Cell,PicPair.Core.M3Piece>
    // System.Collections.Generic.Dictionary.KeyCollection<UnityEngine.Color,object>
    // System.Collections.Generic.Dictionary.KeyCollection<int,int>
    // System.Collections.Generic.Dictionary.KeyCollection<int,object>
    // System.Collections.Generic.Dictionary.KeyCollection<object,System.ValueTuple<object,object>>
    // System.Collections.Generic.Dictionary.KeyCollection<object,object>
    // System.Collections.Generic.Dictionary.ValueCollection.Enumerator<PicPair.Core.Cell,object>
    // System.Collections.Generic.Dictionary.ValueCollection.Enumerator<PicPair.Core.M3Cell,PicPair.Core.M3Piece>
    // System.Collections.Generic.Dictionary.ValueCollection.Enumerator<UnityEngine.Color,object>
    // System.Collections.Generic.Dictionary.ValueCollection.Enumerator<int,int>
    // System.Collections.Generic.Dictionary.ValueCollection.Enumerator<int,object>
    // System.Collections.Generic.Dictionary.ValueCollection.Enumerator<object,System.ValueTuple<object,object>>
    // System.Collections.Generic.Dictionary.ValueCollection.Enumerator<object,object>
    // System.Collections.Generic.Dictionary.ValueCollection<PicPair.Core.Cell,object>
    // System.Collections.Generic.Dictionary.ValueCollection<PicPair.Core.M3Cell,PicPair.Core.M3Piece>
    // System.Collections.Generic.Dictionary.ValueCollection<UnityEngine.Color,object>
    // System.Collections.Generic.Dictionary.ValueCollection<int,int>
    // System.Collections.Generic.Dictionary.ValueCollection<int,object>
    // System.Collections.Generic.Dictionary.ValueCollection<object,System.ValueTuple<object,object>>
    // System.Collections.Generic.Dictionary.ValueCollection<object,object>
    // System.Collections.Generic.Dictionary<PicPair.Core.Cell,object>
    // System.Collections.Generic.Dictionary<PicPair.Core.M3Cell,PicPair.Core.M3Piece>
    // System.Collections.Generic.Dictionary<UnityEngine.Color,object>
    // System.Collections.Generic.Dictionary<int,int>
    // System.Collections.Generic.Dictionary<int,object>
    // System.Collections.Generic.Dictionary<object,System.ValueTuple<object,object>>
    // System.Collections.Generic.Dictionary<object,object>
    // System.Collections.Generic.EqualityComparer<PicPair.Core.Cell>
    // System.Collections.Generic.EqualityComparer<PicPair.Core.M3Cell>
    // System.Collections.Generic.EqualityComparer<PicPair.Core.M3Piece>
    // System.Collections.Generic.EqualityComparer<System.ValueTuple<object,object>>
    // System.Collections.Generic.EqualityComparer<UnityEngine.Color>
    // System.Collections.Generic.EqualityComparer<float>
    // System.Collections.Generic.EqualityComparer<int>
    // System.Collections.Generic.EqualityComparer<object>
    // System.Collections.Generic.HashSet.Enumerator<PicPair.Core.M3Cell>
    // System.Collections.Generic.HashSet.Enumerator<int>
    // System.Collections.Generic.HashSet.Enumerator<object>
    // System.Collections.Generic.HashSet<PicPair.Core.M3Cell>
    // System.Collections.Generic.HashSet<int>
    // System.Collections.Generic.HashSet<object>
    // System.Collections.Generic.HashSetEqualityComparer<PicPair.Core.M3Cell>
    // System.Collections.Generic.HashSetEqualityComparer<int>
    // System.Collections.Generic.HashSetEqualityComparer<object>
    // System.Collections.Generic.ICollection<PicPair.Core.Cell>
    // System.Collections.Generic.ICollection<PicPair.Core.M3Cell>
    // System.Collections.Generic.ICollection<PicPair.Core.M3Fall>
    // System.Collections.Generic.ICollection<PicPair.Core.M3Piece>
    // System.Collections.Generic.ICollection<PicPair.Core.TileMove>
    // System.Collections.Generic.ICollection<System.Collections.Generic.KeyValuePair<PicPair.Core.Cell,object>>
    // System.Collections.Generic.ICollection<System.Collections.Generic.KeyValuePair<PicPair.Core.M3Cell,PicPair.Core.M3Piece>>
    // System.Collections.Generic.ICollection<System.Collections.Generic.KeyValuePair<UnityEngine.Color,object>>
    // System.Collections.Generic.ICollection<System.Collections.Generic.KeyValuePair<int,int>>
    // System.Collections.Generic.ICollection<System.Collections.Generic.KeyValuePair<int,object>>
    // System.Collections.Generic.ICollection<System.Collections.Generic.KeyValuePair<object,System.ValueTuple<object,object>>>
    // System.Collections.Generic.ICollection<System.Collections.Generic.KeyValuePair<object,object>>
    // System.Collections.Generic.ICollection<System.ValueTuple<PicPair.Core.Cell,PicPair.Core.Cell>>
    // System.Collections.Generic.ICollection<System.ValueTuple<PicPair.Core.M3Cell,PicPair.Core.M3Piece>>
    // System.Collections.Generic.ICollection<System.ValueTuple<PicPair.Core.M3Cell,int>>
    // System.Collections.Generic.ICollection<System.ValueTuple<int,int,int>>
    // System.Collections.Generic.ICollection<System.ValueTuple<int,int>>
    // System.Collections.Generic.ICollection<System.ValueTuple<int,object,object>>
    // System.Collections.Generic.ICollection<System.ValueTuple<object,PicPair.Core.Cell>>
    // System.Collections.Generic.ICollection<System.ValueTuple<object,float>>
    // System.Collections.Generic.ICollection<int>
    // System.Collections.Generic.ICollection<object>
    // System.Collections.Generic.IComparer<PicPair.Core.Cell>
    // System.Collections.Generic.IComparer<PicPair.Core.M3Cell>
    // System.Collections.Generic.IComparer<PicPair.Core.M3Fall>
    // System.Collections.Generic.IComparer<PicPair.Core.M3Piece>
    // System.Collections.Generic.IComparer<PicPair.Core.TileMove>
    // System.Collections.Generic.IComparer<System.ValueTuple<PicPair.Core.Cell,PicPair.Core.Cell>>
    // System.Collections.Generic.IComparer<System.ValueTuple<PicPair.Core.M3Cell,PicPair.Core.M3Piece>>
    // System.Collections.Generic.IComparer<System.ValueTuple<PicPair.Core.M3Cell,int>>
    // System.Collections.Generic.IComparer<System.ValueTuple<int,int,int>>
    // System.Collections.Generic.IComparer<System.ValueTuple<int,int>>
    // System.Collections.Generic.IComparer<System.ValueTuple<int,object,object>>
    // System.Collections.Generic.IComparer<System.ValueTuple<object,PicPair.Core.Cell>>
    // System.Collections.Generic.IComparer<System.ValueTuple<object,float>>
    // System.Collections.Generic.IComparer<int>
    // System.Collections.Generic.IComparer<object>
    // System.Collections.Generic.IEnumerable<PicPair.Core.Cell>
    // System.Collections.Generic.IEnumerable<PicPair.Core.M3Cell>
    // System.Collections.Generic.IEnumerable<PicPair.Core.M3Fall>
    // System.Collections.Generic.IEnumerable<PicPair.Core.M3Piece>
    // System.Collections.Generic.IEnumerable<PicPair.Core.TileMove>
    // System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<PicPair.Core.Cell,object>>
    // System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<PicPair.Core.M3Cell,PicPair.Core.M3Piece>>
    // System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<UnityEngine.Color,object>>
    // System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<int,int>>
    // System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<int,object>>
    // System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<object,System.ValueTuple<object,object>>>
    // System.Collections.Generic.IEnumerable<System.Collections.Generic.KeyValuePair<object,object>>
    // System.Collections.Generic.IEnumerable<System.ValueTuple<PicPair.Core.Cell,PicPair.Core.Cell>>
    // System.Collections.Generic.IEnumerable<System.ValueTuple<PicPair.Core.M3Cell,PicPair.Core.M3Piece>>
    // System.Collections.Generic.IEnumerable<System.ValueTuple<PicPair.Core.M3Cell,int>>
    // System.Collections.Generic.IEnumerable<System.ValueTuple<int,int,int>>
    // System.Collections.Generic.IEnumerable<System.ValueTuple<int,int>>
    // System.Collections.Generic.IEnumerable<System.ValueTuple<int,object,object>>
    // System.Collections.Generic.IEnumerable<System.ValueTuple<object,PicPair.Core.Cell>>
    // System.Collections.Generic.IEnumerable<System.ValueTuple<object,float>>
    // System.Collections.Generic.IEnumerable<int>
    // System.Collections.Generic.IEnumerable<object>
    // System.Collections.Generic.IEnumerator<PicPair.Core.Cell>
    // System.Collections.Generic.IEnumerator<PicPair.Core.M3Cell>
    // System.Collections.Generic.IEnumerator<PicPair.Core.M3Fall>
    // System.Collections.Generic.IEnumerator<PicPair.Core.M3Piece>
    // System.Collections.Generic.IEnumerator<PicPair.Core.TileMove>
    // System.Collections.Generic.IEnumerator<System.Collections.Generic.KeyValuePair<PicPair.Core.Cell,object>>
    // System.Collections.Generic.IEnumerator<System.Collections.Generic.KeyValuePair<PicPair.Core.M3Cell,PicPair.Core.M3Piece>>
    // System.Collections.Generic.IEnumerator<System.Collections.Generic.KeyValuePair<UnityEngine.Color,object>>
    // System.Collections.Generic.IEnumerator<System.Collections.Generic.KeyValuePair<int,int>>
    // System.Collections.Generic.IEnumerator<System.Collections.Generic.KeyValuePair<int,object>>
    // System.Collections.Generic.IEnumerator<System.Collections.Generic.KeyValuePair<object,System.ValueTuple<object,object>>>
    // System.Collections.Generic.IEnumerator<System.Collections.Generic.KeyValuePair<object,object>>
    // System.Collections.Generic.IEnumerator<System.ValueTuple<PicPair.Core.Cell,PicPair.Core.Cell>>
    // System.Collections.Generic.IEnumerator<System.ValueTuple<PicPair.Core.M3Cell,PicPair.Core.M3Piece>>
    // System.Collections.Generic.IEnumerator<System.ValueTuple<PicPair.Core.M3Cell,int>>
    // System.Collections.Generic.IEnumerator<System.ValueTuple<int,int,int>>
    // System.Collections.Generic.IEnumerator<System.ValueTuple<int,int>>
    // System.Collections.Generic.IEnumerator<System.ValueTuple<int,object,object>>
    // System.Collections.Generic.IEnumerator<System.ValueTuple<object,PicPair.Core.Cell>>
    // System.Collections.Generic.IEnumerator<System.ValueTuple<object,float>>
    // System.Collections.Generic.IEnumerator<int>
    // System.Collections.Generic.IEnumerator<object>
    // System.Collections.Generic.IEqualityComparer<PicPair.Core.Cell>
    // System.Collections.Generic.IEqualityComparer<PicPair.Core.M3Cell>
    // System.Collections.Generic.IEqualityComparer<UnityEngine.Color>
    // System.Collections.Generic.IEqualityComparer<int>
    // System.Collections.Generic.IEqualityComparer<object>
    // System.Collections.Generic.IList<PicPair.Core.Cell>
    // System.Collections.Generic.IList<PicPair.Core.M3Cell>
    // System.Collections.Generic.IList<PicPair.Core.M3Fall>
    // System.Collections.Generic.IList<PicPair.Core.M3Piece>
    // System.Collections.Generic.IList<PicPair.Core.TileMove>
    // System.Collections.Generic.IList<System.ValueTuple<PicPair.Core.Cell,PicPair.Core.Cell>>
    // System.Collections.Generic.IList<System.ValueTuple<PicPair.Core.M3Cell,PicPair.Core.M3Piece>>
    // System.Collections.Generic.IList<System.ValueTuple<PicPair.Core.M3Cell,int>>
    // System.Collections.Generic.IList<System.ValueTuple<int,int,int>>
    // System.Collections.Generic.IList<System.ValueTuple<int,int>>
    // System.Collections.Generic.IList<System.ValueTuple<int,object,object>>
    // System.Collections.Generic.IList<System.ValueTuple<object,PicPair.Core.Cell>>
    // System.Collections.Generic.IList<System.ValueTuple<object,float>>
    // System.Collections.Generic.IList<int>
    // System.Collections.Generic.IList<object>
    // System.Collections.Generic.IReadOnlyCollection<object>
    // System.Collections.Generic.IReadOnlyList<object>
    // System.Collections.Generic.KeyValuePair<PicPair.Core.Cell,object>
    // System.Collections.Generic.KeyValuePair<PicPair.Core.M3Cell,PicPair.Core.M3Piece>
    // System.Collections.Generic.KeyValuePair<UnityEngine.Color,object>
    // System.Collections.Generic.KeyValuePair<int,int>
    // System.Collections.Generic.KeyValuePair<int,object>
    // System.Collections.Generic.KeyValuePair<object,System.ValueTuple<object,object>>
    // System.Collections.Generic.KeyValuePair<object,object>
    // System.Collections.Generic.List.Enumerator<PicPair.Core.Cell>
    // System.Collections.Generic.List.Enumerator<PicPair.Core.M3Cell>
    // System.Collections.Generic.List.Enumerator<PicPair.Core.M3Fall>
    // System.Collections.Generic.List.Enumerator<PicPair.Core.M3Piece>
    // System.Collections.Generic.List.Enumerator<PicPair.Core.TileMove>
    // System.Collections.Generic.List.Enumerator<System.ValueTuple<PicPair.Core.Cell,PicPair.Core.Cell>>
    // System.Collections.Generic.List.Enumerator<System.ValueTuple<PicPair.Core.M3Cell,PicPair.Core.M3Piece>>
    // System.Collections.Generic.List.Enumerator<System.ValueTuple<PicPair.Core.M3Cell,int>>
    // System.Collections.Generic.List.Enumerator<System.ValueTuple<int,int,int>>
    // System.Collections.Generic.List.Enumerator<System.ValueTuple<int,int>>
    // System.Collections.Generic.List.Enumerator<System.ValueTuple<int,object,object>>
    // System.Collections.Generic.List.Enumerator<System.ValueTuple<object,PicPair.Core.Cell>>
    // System.Collections.Generic.List.Enumerator<System.ValueTuple<object,float>>
    // System.Collections.Generic.List.Enumerator<int>
    // System.Collections.Generic.List.Enumerator<object>
    // System.Collections.Generic.List<PicPair.Core.Cell>
    // System.Collections.Generic.List<PicPair.Core.M3Cell>
    // System.Collections.Generic.List<PicPair.Core.M3Fall>
    // System.Collections.Generic.List<PicPair.Core.M3Piece>
    // System.Collections.Generic.List<PicPair.Core.TileMove>
    // System.Collections.Generic.List<System.ValueTuple<PicPair.Core.Cell,PicPair.Core.Cell>>
    // System.Collections.Generic.List<System.ValueTuple<PicPair.Core.M3Cell,PicPair.Core.M3Piece>>
    // System.Collections.Generic.List<System.ValueTuple<PicPair.Core.M3Cell,int>>
    // System.Collections.Generic.List<System.ValueTuple<int,int,int>>
    // System.Collections.Generic.List<System.ValueTuple<int,int>>
    // System.Collections.Generic.List<System.ValueTuple<int,object,object>>
    // System.Collections.Generic.List<System.ValueTuple<object,PicPair.Core.Cell>>
    // System.Collections.Generic.List<System.ValueTuple<object,float>>
    // System.Collections.Generic.List<int>
    // System.Collections.Generic.List<object>
    // System.Collections.Generic.ObjectComparer<PicPair.Core.Cell>
    // System.Collections.Generic.ObjectComparer<PicPair.Core.M3Cell>
    // System.Collections.Generic.ObjectComparer<PicPair.Core.M3Fall>
    // System.Collections.Generic.ObjectComparer<PicPair.Core.M3Piece>
    // System.Collections.Generic.ObjectComparer<PicPair.Core.TileMove>
    // System.Collections.Generic.ObjectComparer<System.ValueTuple<PicPair.Core.Cell,PicPair.Core.Cell>>
    // System.Collections.Generic.ObjectComparer<System.ValueTuple<PicPair.Core.M3Cell,PicPair.Core.M3Piece>>
    // System.Collections.Generic.ObjectComparer<System.ValueTuple<PicPair.Core.M3Cell,int>>
    // System.Collections.Generic.ObjectComparer<System.ValueTuple<int,int,int>>
    // System.Collections.Generic.ObjectComparer<System.ValueTuple<int,int>>
    // System.Collections.Generic.ObjectComparer<System.ValueTuple<int,object,object>>
    // System.Collections.Generic.ObjectComparer<System.ValueTuple<object,PicPair.Core.Cell>>
    // System.Collections.Generic.ObjectComparer<System.ValueTuple<object,float>>
    // System.Collections.Generic.ObjectComparer<UnityEngine.Color>
    // System.Collections.Generic.ObjectComparer<float>
    // System.Collections.Generic.ObjectComparer<int>
    // System.Collections.Generic.ObjectComparer<object>
    // System.Collections.Generic.ObjectEqualityComparer<PicPair.Core.Cell>
    // System.Collections.Generic.ObjectEqualityComparer<PicPair.Core.M3Cell>
    // System.Collections.Generic.ObjectEqualityComparer<PicPair.Core.M3Piece>
    // System.Collections.Generic.ObjectEqualityComparer<System.ValueTuple<object,object>>
    // System.Collections.Generic.ObjectEqualityComparer<UnityEngine.Color>
    // System.Collections.Generic.ObjectEqualityComparer<float>
    // System.Collections.Generic.ObjectEqualityComparer<int>
    // System.Collections.Generic.ObjectEqualityComparer<object>
    // System.Collections.Generic.Queue.Enumerator<PicPair.Core.M3Cell>
    // System.Collections.Generic.Queue<PicPair.Core.M3Cell>
    // System.Collections.Generic.Stack.Enumerator<PicPair.Core.M3Cell>
    // System.Collections.Generic.Stack.Enumerator<object>
    // System.Collections.Generic.Stack<PicPair.Core.M3Cell>
    // System.Collections.Generic.Stack<object>
    // System.Collections.ObjectModel.ReadOnlyCollection<PicPair.Core.Cell>
    // System.Collections.ObjectModel.ReadOnlyCollection<PicPair.Core.M3Cell>
    // System.Collections.ObjectModel.ReadOnlyCollection<PicPair.Core.M3Fall>
    // System.Collections.ObjectModel.ReadOnlyCollection<PicPair.Core.M3Piece>
    // System.Collections.ObjectModel.ReadOnlyCollection<PicPair.Core.TileMove>
    // System.Collections.ObjectModel.ReadOnlyCollection<System.ValueTuple<PicPair.Core.Cell,PicPair.Core.Cell>>
    // System.Collections.ObjectModel.ReadOnlyCollection<System.ValueTuple<PicPair.Core.M3Cell,PicPair.Core.M3Piece>>
    // System.Collections.ObjectModel.ReadOnlyCollection<System.ValueTuple<PicPair.Core.M3Cell,int>>
    // System.Collections.ObjectModel.ReadOnlyCollection<System.ValueTuple<int,int,int>>
    // System.Collections.ObjectModel.ReadOnlyCollection<System.ValueTuple<int,int>>
    // System.Collections.ObjectModel.ReadOnlyCollection<System.ValueTuple<int,object,object>>
    // System.Collections.ObjectModel.ReadOnlyCollection<System.ValueTuple<object,PicPair.Core.Cell>>
    // System.Collections.ObjectModel.ReadOnlyCollection<System.ValueTuple<object,float>>
    // System.Collections.ObjectModel.ReadOnlyCollection<int>
    // System.Collections.ObjectModel.ReadOnlyCollection<object>
    // System.Comparison<PicPair.Core.Cell>
    // System.Comparison<PicPair.Core.M3Cell>
    // System.Comparison<PicPair.Core.M3Fall>
    // System.Comparison<PicPair.Core.M3Piece>
    // System.Comparison<PicPair.Core.TileMove>
    // System.Comparison<System.ValueTuple<PicPair.Core.Cell,PicPair.Core.Cell>>
    // System.Comparison<System.ValueTuple<PicPair.Core.M3Cell,PicPair.Core.M3Piece>>
    // System.Comparison<System.ValueTuple<PicPair.Core.M3Cell,int>>
    // System.Comparison<System.ValueTuple<int,int,int>>
    // System.Comparison<System.ValueTuple<int,int>>
    // System.Comparison<System.ValueTuple<int,object,object>>
    // System.Comparison<System.ValueTuple<object,PicPair.Core.Cell>>
    // System.Comparison<System.ValueTuple<object,float>>
    // System.Comparison<int>
    // System.Comparison<object>
    // System.Func<float,float>
    // System.Func<object,byte>
    // System.Func<object,object>
    // System.Func<object>
    // System.IEquatable<PicPair.Core.Cell>
    // System.IEquatable<PicPair.Core.M3Cell>
    // System.IEquatable<PicPair.Core.M3Piece>
    // System.Nullable<PicPair.Core.Cell>
    // System.Nullable<PicPair.Core.M3Cell>
    // System.Nullable<System.ValueTuple<PicPair.Core.M3Cell,PicPair.Core.M3Cell>>
    // System.Nullable<System.ValueTuple<object,object>>
    // System.Nullable<UnityEngine.Color>
    // System.Nullable<UnityEngine.Vector2>
    // System.Predicate<PicPair.Core.Cell>
    // System.Predicate<PicPair.Core.M3Cell>
    // System.Predicate<PicPair.Core.M3Fall>
    // System.Predicate<PicPair.Core.M3Piece>
    // System.Predicate<PicPair.Core.TileMove>
    // System.Predicate<System.ValueTuple<PicPair.Core.Cell,PicPair.Core.Cell>>
    // System.Predicate<System.ValueTuple<PicPair.Core.M3Cell,PicPair.Core.M3Piece>>
    // System.Predicate<System.ValueTuple<PicPair.Core.M3Cell,int>>
    // System.Predicate<System.ValueTuple<int,int,int>>
    // System.Predicate<System.ValueTuple<int,int>>
    // System.Predicate<System.ValueTuple<int,object,object>>
    // System.Predicate<System.ValueTuple<object,PicPair.Core.Cell>>
    // System.Predicate<System.ValueTuple<object,float>>
    // System.Predicate<int>
    // System.Predicate<object>
    // System.Runtime.CompilerServices.ConfiguredTaskAwaitable.ConfiguredTaskAwaiter<object>
    // System.Runtime.CompilerServices.ConfiguredTaskAwaitable<object>
    // System.Runtime.CompilerServices.TaskAwaiter<object>
    // System.Threading.Tasks.ContinuationTaskFromResultTask<object>
    // System.Threading.Tasks.Task<object>
    // System.Threading.Tasks.TaskFactory<object>
    // System.ValueTuple<PicPair.Core.Cell,PicPair.Core.Cell>
    // System.ValueTuple<PicPair.Core.M3Cell,PicPair.Core.M3Cell>
    // System.ValueTuple<PicPair.Core.M3Cell,PicPair.Core.M3Piece>
    // System.ValueTuple<PicPair.Core.M3Cell,int>
    // System.ValueTuple<float,UnityEngine.Color>
    // System.ValueTuple<int,int,int>
    // System.ValueTuple<int,int>
    // System.ValueTuple<int,object,object>
    // System.ValueTuple<int,object>
    // System.ValueTuple<object,PicPair.Core.Cell>
    // System.ValueTuple<object,float>
    // System.ValueTuple<object,int>
    // System.ValueTuple<object,object>
    // UnityEngine.Events.InvokableCall<UnityEngine.Vector2>
    // UnityEngine.Events.InvokableCall<object>
    // UnityEngine.Events.UnityAction<UnityEngine.Vector2>
    // UnityEngine.Events.UnityAction<object>
    // UnityEngine.Events.UnityEvent<UnityEngine.Vector2>
    // UnityEngine.Events.UnityEvent<object>
    // }}

    public void RefMethods()
    {
        // object[] System.Array.Empty<object>()
        // object System.Array.Find<object>(object[],System.Predicate<object>)
        // int System.Array.IndexOf<object>(object[],object)
        // int System.Array.IndexOfImpl<object>(object[],object,int,int)
        // System.Void System.Array.Sort<object>(object[],System.Collections.Generic.IComparer<object>)
        // System.Void System.Array.Sort<object>(object[],int,int,System.Collections.Generic.IComparer<object>)
        // object& System.Runtime.CompilerServices.Unsafe.As<object,object>(object&)
        // System.Void* System.Runtime.CompilerServices.Unsafe.AsPointer<object>(object&)
        // System.Threading.Tasks.Task<object> System.Threading.Tasks.Task.Run<object>(System.Func<object>)
        // object UnityEngine.Component.GetComponent<object>()
        // object UnityEngine.Component.GetComponentInChildren<object>()
        // object[] UnityEngine.Component.GetComponentsInChildren<object>()
        // object[] UnityEngine.Component.GetComponentsInChildren<object>(bool)
        // bool UnityEngine.Component.TryGetComponent<object>(object&)
        // object UnityEngine.GameObject.AddComponent<object>()
        // object[] UnityEngine.GameObject.GetComponentsInChildren<object>(bool)
        // bool UnityEngine.GameObject.TryGetComponent<object>(object&)
        // object UnityEngine.JsonUtility.FromJson<object>(string)
        // object UnityEngine.Object.FindFirstObjectByType<object>()
        // object[] UnityEngine.Resources.ConvertObjects<object>(UnityEngine.Object[])
        // object UnityEngine.Resources.Load<object>(string)
        // object[] UnityEngine.Resources.LoadAll<object>(string)
    }
}
