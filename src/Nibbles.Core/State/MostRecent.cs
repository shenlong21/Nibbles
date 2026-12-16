namespace Nibbles.Core.State;

/// <summary>A list of what was used lately: newest first, each item once (by the comparer), at most a number of them.
/// What a "lately used" list of anything is made from (files, copies, later folders and searches).</summary>
public class MostRecent<T>(int most, IEqualityComparer<T> comparer)
{
    private readonly List<T> items = [];

    /// <summary>The most the list holds; the oldest go first.</summary>
    public int Most { get; } = most;

    /// <summary>What is held, the newest first.</summary>
    public IReadOnlyList<T> Items => items;

    /// <summary>Puts an item first, taking the one the comparer calls the same from where it was.</summary>
    public void Use(T item)
    {
        items.RemoveAll(held => comparer.Equals(held, item));
        items.Insert(0, item);
        Trim();
    }

    /// <summary>Takes an item away; true when it was there.</summary>
    public bool Remove(T item) => items.RemoveAll(held => comparer.Equals(held, item)) > 0;

    /// <summary>Takes away every item the test accepts; the count taken.</summary>
    public int RemoveWhere(Func<T, bool> test) => items.RemoveAll(held => test(held));

    /// <summary>Puts <paramref name="to"/> where <paramref name="from"/> was, keeping its place; where <paramref name="to"/>
    /// is already held, the earlier of the two places is kept. True when <paramref name="from"/> was there.</summary>
    public bool Replace(T from, T to)
    {
        int at = items.FindIndex(held => comparer.Equals(held, from));
        if (at < 0)
        {
            return false;
        }
        int other = items.FindIndex(held => comparer.Equals(held, to));
        if (other < 0 || other == at)
        {
            items[at] = to;
        }
        else if (other < at)
        {
            items[other] = to;
            items.RemoveAt(at);
        }
        else
        {
            items[at] = to;
            items.RemoveAt(other);
        }
        return true;
    }

    /// <summary>Puts an item last, when it is not held and there is room; true when it was.</summary>
    public bool Append(T item)
    {
        if (items.Count >= Most || items.Any(held => comparer.Equals(held, item)))
        {
            return false;
        }
        items.Add(item);
        return true;
    }

    /// <summary>Empties the list.</summary>
    public void Clear() => items.Clear();

    private void Trim()
    {
        if (items.Count > Most)
        {
            items.RemoveRange(Most, items.Count - Most);
        }
    }
}
