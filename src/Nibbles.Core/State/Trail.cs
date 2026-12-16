namespace Nibbles.Core.State;

/// <summary>What was seen, in order, with a place in it: going back and forward through it, as a browser does. Visiting
/// something new drops what lay ahead. The one thing seen twice in a row is held once. What a "back and forward" over
/// anything is made from (a page's folders now).</summary>
public sealed class Trail<T>(IEqualityComparer<T>? comparer = null)
{
    private readonly IEqualityComparer<T> same = comparer ?? EqualityComparer<T>.Default;
    private readonly List<T> seen = [];
    private int at = -1;

    /// <summary>What is in front now; false before anything was visited.</summary>
    public bool TryGetCurrent(out T current)
    {
        current = at >= 0 ? seen[at] : default!;
        return at >= 0;
    }

    /// <summary>What was visited, oldest first, as far forward as it goes.</summary>
    public IReadOnlyList<T> Seen => seen;

    /// <summary>The place of what is in front in <see cref="Seen"/>, or -1.</summary>
    public int Position => at;

    public bool CanGoBack => at > 0;

    public bool CanGoForward => at >= 0 && at < seen.Count - 1;

    /// <summary>Puts something in front, dropping what lay ahead of the place. The same as what is in front changes nothing.</summary>
    public void Visit(T item)
    {
        if (at >= 0 && same.Equals(seen[at], item))
        {
            return;
        }
        if (at < seen.Count - 1)
        {
            seen.RemoveRange(at + 1, seen.Count - at - 1);
        }
        seen.Add(item);
        at = seen.Count - 1;
    }

    /// <summary>Goes one back; false where there is none. What is in front then is <paramref name="item"/>.</summary>
    public bool Back(out T item)
    {
        if (!CanGoBack)
        {
            item = at >= 0 ? seen[at] : default!;
            return false;
        }
        at--;
        item = seen[at];
        return true;
    }

    /// <summary>Goes one forward; false where there is none. What is in front then is <paramref name="item"/>.</summary>
    public bool Forward(out T item)
    {
        if (!CanGoForward)
        {
            item = at >= 0 ? seen[at] : default!;
            return false;
        }
        at++;
        item = seen[at];
        return true;
    }

    /// <summary>Forgets everything.</summary>
    public void Clear()
    {
        seen.Clear();
        at = -1;
    }
}
